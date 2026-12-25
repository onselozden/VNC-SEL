package com.onsel.vncsel;

import java.io.*;
import java.math.BigInteger;
import java.net.*;
import java.nio.charset.StandardCharsets;
import java.security.MessageDigest;
import java.security.SecureRandom;
import java.util.ArrayDeque;
import java.util.Arrays;
import java.util.zip.Inflater;
import javax.crypto.Cipher;
import javax.crypto.Mac;
import javax.crypto.spec.IvParameterSpec;
import javax.crypto.spec.SecretKeySpec;

/** VNC-SEL Server bağlantısı: 2048 bit DH + key kanıtı + AES-256 / HMAC-SHA256, ZRLE ve JPEG. Android'e bağlı değildir. */
class Istemci {
    interface Olay {
        void boyut(int w, int h);
        void cizildi(int x, int y, int w, int h);
        void imlec(int w, int h, int x, int y, int[] p);
        void pano(String s);
        /** ARGB, tam w*h; çözülemezse null */
        int[] jpeg(byte[] b, int w, int h);
    }
    static class AnahtarHatasi extends IOException { AnahtarHatasi() { super("Bu Server başka bir key ile kurulmuş.\nMenüden Key'i değiştir'e basıp onun keyini yaz."); } }

    static final int JPEG = 0x44424A50;
    static final BigInteger P = new BigInteger("ffffffffffffffffc90fdaa22168c234c4c6628b80dc1cd129024e088a67cc74020bbea63b139b22514a08798e3404ddef9519b3cd3a431b302b0a6df25f14374fe1356d6d51c245e485b576625e7ec6f44c42e9a637ed6b0bff5cb6f406b7edee386bfb5a899fa5ae9f24117c4b1fe649286651ece45b3dc2007cb8a163bf0598da48361c55d39a69163fa8fd24cf5f83655d23dca3ad961c62f356208552bb9ed529077096966d670c354e4abc9804f1746c08ca18217c32905e462e36ce3be39e772c180e86039b2783a2ec07a28fb5c55df06f4c52c9de2bcbf6955817183995497cea956ae515d2261898fa051015728e5a8aacaa68ffffffffffffffff", 16);
    static final SecureRandom RND = new SecureRandom();

    final Olay olay;
    volatile boolean kapali, dur;
    volatile int kalite = 1; // 0 hızlı, 1 otomatik, 2 kayıpsız
    String ad = "";
    int W, H;
    int[] resim = new int[0];
    private final Socket tcp = new Socket();
    private InputStream gir;
    private OutputStream cik;
    private Sifre sifre;
    private final ArrayDeque<byte[]> kuyruk = new ArrayDeque<>();
    private final Inflater acici = new Inflater();
    private boolean bekleyenIstek;

    Istemci(Olay o) { olay = o; }

    // ---- yardımcılar ----
    static byte[] rastgele(int n) { byte[] b = new byte[n]; RND.nextBytes(b); return b; }
    static byte[] birlestir(byte[]... p) { int n = 0; for (byte[] b : p) n += b.length; byte[] r = new byte[n]; int o = 0; for (byte[] b : p) { System.arraycopy(b, 0, r, o, b.length); o += b.length; } return r; }
    static byte[] metin(String s) { return s.getBytes(StandardCharsets.US_ASCII); }
    static byte[] hmac(byte[] k, byte[]... p) throws IOException { try { Mac m = Mac.getInstance("HmacSHA256"); m.init(new SecretKeySpec(k, "HmacSHA256")); for (byte[] b : p) m.update(b); return m.doFinal(); } catch (java.security.GeneralSecurityException e) { throw new IOException("Şifreleme", e); } }
    static byte[] sayi256(BigInteger v) { byte[] b = v.toByteArray(), r = new byte[256]; int n = Math.min(256, b.length); System.arraycopy(b, b.length - n, r, 256 - n, n); return r; }
    /** PBKDF2-HMAC-SHA1, C# Rfc2898DeriveBytes ile aynı */
    static byte[] parolaAnahtari(String parola, byte[] tuz, int tur) throws IOException {
        try {
            byte[] pb = parola.getBytes(StandardCharsets.UTF_8); Mac m = Mac.getInstance("HmacSHA1");
            m.init(new SecretKeySpec(pb.length == 0 ? new byte[1] : pb, "HmacSHA1")); byte[] r = new byte[32], u = new byte[20], t = new byte[20];
            for (int blok = 1, o = 0; o < 32; blok++, o += 20) {
                m.update(tuz); m.update(new byte[]{0, 0, 0, (byte) blok}); m.doFinal(u, 0); System.arraycopy(u, 0, t, 0, 20);
                for (int i = 1; i < tur; i++) { m.update(u); m.doFinal(u, 0); for (int j = 0; j < 20; j++) t[j] ^= u[j]; }
                System.arraycopy(t, 0, r, o, Math.min(20, 32 - o));
            }
            return r;
        } catch (java.security.GeneralSecurityException e) { throw new IOException("Şifreleme", e); }
    }
    static class Yaz extends ByteArrayOutputStream {
        Yaz u8(int v) { write(v); return this; }
        Yaz u16(int v) { write(v >> 8); write(v); return this; }
        Yaz s32(int v) { write(v >> 24); write(v >> 16); write(v >> 8); write(v); return this; }
        Yaz b(byte[] v) { write(v, 0, v.length); return this; }
    }
    private void tam(InputStream s, byte[] b, int o, int n) throws IOException { while (n > 0) { int r = s.read(b, o, n); if (r <= 0) throw new EOFException("Bağlantı koptu"); o += r; n -= r; } }
    private byte[] oku(int n) throws IOException { byte[] b = new byte[n]; tam(gir, b, 0, n); return b; }
    private int u8() throws IOException { int v = gir.read(); if (v < 0) throw new EOFException("Bağlantı koptu"); return v; }
    private int u16() throws IOException { int a = u8(); return a << 8 | u8(); }
    private int s32() throws IOException { int a = u16(); return a << 16 | u16(); }

    /** Çerçeve: boy(4) iv(16) aes-cbc mac(16) */
    private class Sifre extends InputStream {
        final InputStream ag; final byte[] gA, gM, aA, aM; long gS, aS; byte[] g = new byte[0]; int yer;
        Sifre(InputStream s, byte[] ana) throws IOException { ag = s; aA = hmac(ana, metin("s2c-enc")); aM = hmac(ana, metin("s2c-mac")); gA = hmac(ana, metin("c2s-enc")); gM = hmac(ana, metin("c2s-mac")); }
        byte[] sira(long s) { byte[] b = new byte[8]; for (int i = 0; i < 8; i++) b[i] = (byte) (s >>> (8 * i)); return b; }
        byte[] aes(int yon, byte[] k, byte[] iv, byte[] v, int o, int n) throws IOException { try { Cipher c = Cipher.getInstance("AES/CBC/PKCS5Padding"); c.init(yon, new SecretKeySpec(k, "AES"), new IvParameterSpec(iv)); return c.doFinal(v, o, n); } catch (java.security.GeneralSecurityException e) { throw new IOException("Şifreleme", e); } }
        byte[] kapa(byte[] v) throws IOException {
            Yaz y = new Yaz();
            for (int o = 0; o < v.length; o += 1 << 20) { byte[] iv = rastgele(16), c = aes(Cipher.ENCRYPT_MODE, gA, iv, v, o, Math.min(1 << 20, v.length - o)); byte[] bas = new Yaz().s32(c.length).b(iv).toByteArray(); y.b(bas).b(c).write(hmac(gM, sira(gS++), bas, c), 0, 16); }
            return y.toByteArray();
        }
        private void doldur() throws IOException {
            byte[] bas = new byte[20]; tam(ag, bas, 0, 20); int n = (bas[0] & 255) << 24 | (bas[1] & 255) << 16 | (bas[2] & 255) << 8 | bas[3] & 255; if (n <= 0 || n > (1 << 20) + 32) throw new IOException("Bozuk veri");
            byte[] c = new byte[n], mac = new byte[16]; tam(ag, c, 0, n); tam(ag, mac, 0, 16);
            if (!MessageDigest.isEqual(Arrays.copyOf(hmac(aM, sira(aS++), bas, c), 16), mac)) throw new IOException("Veri doğrulanamadı");
            g = aes(Cipher.DECRYPT_MODE, aA, Arrays.copyOfRange(bas, 4, 20), c, 0, n); yer = 0;
        }
        @Override public int read() throws IOException { while (yer >= g.length) doldur(); return g[yer++] & 255; }
        @Override public int read(byte[] b, int o, int n) throws IOException { if (n == 0) return 0; while (yer >= g.length) doldur(); int m = Math.min(n, g.length - yer); System.arraycopy(g, yer, b, o, m); yer += m; return m; }
    }
    private void ham(byte[] b) throws IOException { cik.write(sifre != null ? sifre.kapa(b) : b); cik.flush(); }

    void baglan(String ip, int port, BigInteger key) throws IOException {
        try { tcp.setTcpNoDelay(true); tcp.setReceiveBufferSize(1 << 19); tcp.connect(new InetSocketAddress(ip, port), 5000); } catch (IOException e) { throw new IOException("Bilgisayara ulaşılamadı"); }
        tcp.setSoTimeout(15000); gir = new BufferedInputStream(tcp.getInputStream(), 1 << 16); cik = tcp.getOutputStream();
        if (!new String(oku(12), StandardCharsets.US_ASCII).startsWith("RFB 003.")) throw new IOException("VNC-SEL Server değil"); ham(metin("RFB 003.008\n"));
        int n = u8(); if (n == 0) throw new IOException("Sunucu reddetti"); boolean eski = false, var = false; for (byte t : oku(n)) if ((t & 255) == 219) eski = true; else if ((t & 255) == Ozel.TIP) var = true; if (!var) throw new IOException(eski ? "Bu bilgisayarda eski VNC-SEL Server var. Yenisini kur." : "Bu bilgisayarda VNC-SEL Server yok"); ham(new byte[]{(byte) Ozel.TIP});
        byte[] bas = oku(292);
        BigInteger A = new BigInteger(1, Arrays.copyOfRange(bas, 36, 292)); if (A.compareTo(BigInteger.ONE) <= 0 || A.compareTo(P.subtract(BigInteger.ONE)) >= 0) throw new IOException("Geçersiz anahtar");
        BigInteger us = new BigInteger(1, rastgele(40)); byte[] z = sayi256(A.modPow(us, P)), an = Ozel.kimlik(A, key), ist = birlestir(rastgele(16), sayi256(BigInteger.valueOf(2).modPow(us, P)));
        ham(birlestir(ist, hmac(an, metin("istemci"), z, bas, ist)));
        if (s32() != 0) throw new AnahtarHatasi();
        if (!MessageDigest.isEqual(oku(32), hmac(an, metin("sunucu"), z, bas, ist))) throw new IOException("Sunucu doğrulanamadı");
        Sifre s = new Sifre(gir, hmac(an, metin("oturum"), z, bas, ist)); sifre = s; gir = s;
        ham(new byte[]{1}); int w = u16(), h = u16(); oku(16); int na = s32(); if (na < 0 || na > 65536) throw new IOException("Bozuk veri"); ad = new String(oku(na), StandardCharsets.UTF_8); boyut(w, h); tcp.setSoTimeout(0); tcp.setKeepAlive(true);
        ham(new byte[]{0, 0, 0, 0, 32, 24, 0, 1, 0, (byte) 255, 0, (byte) 255, 0, (byte) 255, 16, 8, 0, 0, 0, 0});
        kodlar(); iste(false); Thread t = new Thread(this::yazan, "yazan"); t.setDaemon(true); t.start();
    }
    private void yazan() {
        try { while (!kapali) { Yaz y = new Yaz(); synchronized (kuyruk) { while (kuyruk.isEmpty()) { if (kapali) return; kuyruk.wait(1000); } while (!kuyruk.isEmpty() && y.size() < 60000) y.b(kuyruk.poll()); } ham(y.toByteArray()); } } catch (IOException | InterruptedException e) { kapat(); }
    }
    void yolla(byte[] b) { synchronized (kuyruk) { if (kapali || (kuyruk.size() > 5000 && b[0] == 5)) return; kuyruk.add(b); kuyruk.notify(); } }
    void kodlar() { int[] l = kalite == 2 ? new int[]{16, 1, 0, -223, -239} : kalite == 0 ? new int[]{JPEG, 16, 1, 0, -223, -239, -32} : new int[]{JPEG, 16, 1, 0, -223, -239}; Yaz y = new Yaz().u8(2).u8(0).u16(l.length); for (int e : l) y.s32(e); yolla(y.toByteArray()); }
    void iste(boolean artimli) { yolla(new Yaz().u8(3).u8(artimli ? 1 : 0).u16(0).u16(0).u16(W).u16(H).toByteArray()); }
    void fare(int x, int y, int d) { yolla(new Yaz().u8(5).u8(d).u16(x).u16(y).toByteArray()); }
    void tus(int ks, boolean bas) { yolla(new Yaz().u8(4).u8(bas ? 1 : 0).u16(0).s32(ks).toByteArray()); }
    void panoYolla(String s) { if (s.length() > 1 << 20 || Ozel.icerir(s)) return; byte[] b = s.replace("\r\n", "\n").replace("\n", "\r\n").getBytes(StandardCharsets.UTF_8); yolla(new Yaz().u8(200).u8(0).u8(0).u8(0).s32(b.length).b(b).toByteArray()); }
    /** Uygulama arkadayken ekran istenmez */
    synchronized void duraklat(boolean d) { dur = d; if (!d && bekleyenIstek) { bekleyenIstek = false; iste(true); } }
    private synchronized void sonraki(boolean artimli) { if (dur) bekleyenIstek = true; else iste(artimli); }

    private void boyut(int w, int h) throws IOException { if (w <= 0 || h <= 0 || (long) w * h > 40000000) throw new IOException("Geçersiz ekran boyutu"); W = w; H = h; resim = new int[w * h]; olay.boyut(w, h); }
    void calis() throws IOException {
        while (!kapali) {
            int m = u8();
            if (m == 0) guncelle();
            else if (m == 1) { u8(); u16(); oku(u16() * 6); }
            else if (m == 200 || m == 3) { oku(3); int n = s32(); if (n < 0 || n > 8 << 20) throw new IOException("Bozuk veri"); String s = new String(oku(n), m == 200 ? StandardCharsets.UTF_8 : StandardCharsets.ISO_8859_1); olay.pano(s.replace("\r\n", "\n")); }
            else if (m == 210) { u8(); u16(); int n = s32(); if (n < 0 || n > 64 << 20) throw new IOException("Bozuk veri"); oku(n); }
            else if (m != 2) throw new IOException("Bilinmeyen mesaj " + m);
        }
    }
    private void guncelle() throws IOException {
        u8(); int n = u16(), x0 = Integer.MAX_VALUE, y0 = x0, x1 = 0, y1 = 0; boolean yeni = false;
        for (int i = 0; i < n; i++) {
            int x = u16(), y = u16(), w = u16(), h = u16(), e = s32();
            if (e == -223) { boyut(w, h); yeni = true; continue; }
            if (e == -239) { if (w > 1024 || h > 1024) throw new IOException("Bozuk veri"); imlec(x, y, w, h); continue; }
            if (e == -258) continue;
            if (x + w > W || y + h > H) throw new IOException("Bozuk veri"); if (w == 0 || h == 0) continue;
            if (e == 0) { byte[] b = new byte[w * 4]; for (int yy = 0; yy < h; yy++) { tam(gir, b, 0, b.length); int q = (y + yy) * W + x; for (int k = 0; k < b.length; k += 4) resim[q++] = 0xFF000000 | (b[k + 2] & 255) << 16 | (b[k + 1] & 255) << 8 | b[k] & 255; } }
            else if (e == 1) { int sx = u16(), sy = u16(); if (sx + w > W || sy + h > H) throw new IOException("Bozuk veri"); for (int q = 0; q < h; q++) { int yy = sy < y ? h - 1 - q : q; System.arraycopy(resim, (sy + yy) * W + sx, resim, (y + yy) * W + x, w); } }
            else if (e == 16) zrle(x, y, w, h);
            else if (e == JPEG) { int l = s32(); if (l < 0 || l > 50 << 20) throw new IOException("Bozuk veri"); int[] p = olay.jpeg(oku(l), w, h); if (p == null) throw new IOException("Bozuk veri"); for (int yy = 0; yy < h; yy++) System.arraycopy(p, yy * w, resim, (y + yy) * W + x, w); }
            else throw new IOException("Bilinmeyen kodlama " + e);
            x0 = Math.min(x0, x); y0 = Math.min(y0, y); x1 = Math.max(x1, x + w); y1 = Math.max(y1, y + h);
        }
        if (x1 > x0) olay.cizildi(x0, y0, x1 - x0, y1 - y0); // önce çiz, sonra yenisini iste
        sonraki(!yeni);
    }
    private void imlec(int x, int y, int w, int h) throws IOException {
        byte[] p = oku(w * h * 4), m = oku((w + 7) / 8 * h); int[] r = new int[w * h];
        for (int i = 0; i < r.length; i++) if ((m[i / w * ((w + 7) / 8) + i % w / 8] & 128 >> i % w % 8) != 0) r[i] = 0xFF000000 | (p[i * 4 + 2] & 255) << 16 | (p[i * 4 + 1] & 255) << 8 | p[i * 4] & 255;
        olay.imlec(w, h, x, y, r);
    }

    // ---- ZRLE ----
    private byte[] z = new byte[1 << 18]; private int zo, zn;
    private void zrle(int X, int Y, int w, int h) throws IOException {
        int l = s32(); if (l < 0 || l > 200 << 20) throw new IOException("Bozuk veri"); acici.setInput(oku(l)); zo = zn = 0;
        try { for (;;) { if (zn == z.length) z = Arrays.copyOf(z, z.length * 2); int r = acici.inflate(z, zn, z.length - zn); if (r == 0) { if (acici.needsInput()) break; throw new IOException("Bozuk veri"); } zn += r; } } catch (java.util.zip.DataFormatException e) { throw new IOException("Bozuk veri"); }
        for (int yy = 0; yy < h; yy += 64) for (int xx = 0; xx < w; xx += 64) karo((Y + yy) * W + X + xx, Math.min(64, w - xx), Math.min(64, h - yy));
    }
    private int cp() throws IOException { if (zo + 3 > zn) throw new IOException("ZRLE"); int v = 0xFF000000 | (z[zo + 2] & 255) << 16 | (z[zo + 1] & 255) << 8 | z[zo] & 255; zo += 3; return v; }
    private int zb() throws IOException { if (zo >= zn) throw new IOException("ZRLE"); return z[zo++] & 255; }
    private final int[] pal = new int[128];
    private void karo(int p, int w, int h) throws IOException {
        int t = zb(); int[] r = resim;
        if (t == 0) { for (int y = 0; y < h; y++, p += W) for (int x = 0; x < w; x++) r[p + x] = cp(); return; }
        if (t == 1) { int v = cp(); for (int y = 0; y < h; y++, p += W) Arrays.fill(r, p, p + w, v); return; }
        if (t <= 16) { for (int i = 0; i < t; i++) pal[i] = cp(); int bpp = t <= 2 ? 1 : t <= 4 ? 2 : 4, m = (1 << bpp) - 1; for (int y = 0; y < h; y++, p += W) { int n = 0, v = 0; for (int x = 0; x < w; x++) { if (n == 0) { v = zb(); n = 8; } n -= bpp; r[p + x] = pal[v >> n & m]; } } return; }
        if (t < 128 || t == 129) throw new IOException("ZRLE"); boolean pl = t > 128; for (int i = 0; i < t - 128; i++) pal[i] = cp();
        int top = w * h, k = 0, cx = 0;
        while (k < top) {
            int v, n = 1; boolean uz = true; if (pl) { int i = zb(); uz = i >= 128; v = pal[i & 127]; } else v = cp();
            if (uz) { int e; do { e = zb(); n += e; } while (e == 255); } if (k + n > top) throw new IOException("ZRLE"); k += n;
            while (n > 0) { int s = Math.min(n, w - cx); Arrays.fill(r, p + cx, p + cx + s, v); n -= s; cx += s; if (cx == w) { cx = 0; p += W; } }
        }
    }
    void kapat() { kapali = true; try { tcp.close(); } catch (IOException ignored) { } synchronized (kuyruk) { kuyruk.notifyAll(); } }
}
