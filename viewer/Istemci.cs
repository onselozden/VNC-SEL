using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace VncSel
{
    class ParolaHatasi : Exception { public ParolaHatasi(string m) : base(m) { } }

    unsafe class Istemci : IDisposable
    {
        const int JPEG = 0x44424A50; TcpClient tcp; Kanal k; Stream akis; volatile bool kapali; public bool Guvenli, TusKodu; public string Ad = "";
        public int W, H; public uint[] Resim; public readonly object Kilit = new object(); readonly Acici ac = new Acici();
        readonly Queue<byte[]> kuyruk = new Queue<byte[]>(); public System.Numerics.BigInteger Us; public int Kalite = 1; // 0 hızlı, 1 otomatik, 2 kayıpsız
        public Action<Rectangle> Cizildi = r => { }; public Action Boyutlandi = () => { }; public Action<int, int, int, int, byte[], byte[]> ImlecGeldi = (w, h, x, y, p, m) => { }; public Action<string> PanoGeldi = s => { };
        public long GelenBayt; public readonly Aktarim Dosya; public volatile bool DosyaVar; public Action DosyaHazir = () => { };
        public Istemci() { Dosya = new Aktarim(Yolla); }

        public void Baglan(string ip, int port, string parola)
        {
            tcp = new TcpClient { NoDelay = true, ReceiveBufferSize = 1 << 19 }; var ar = tcp.BeginConnect(ip, port, null, null);
            if (!ar.AsyncWaitHandle.WaitOne(5000)) { tcp.Close(); throw new IOException("Bilgisayara ulaşılamadı"); }
            try { tcp.EndConnect(ar); } catch (SocketException) { throw new IOException("Bilgisayara ulaşılamadı"); }
            tcp.ReceiveTimeout = 15000; akis = tcp.GetStream(); k = new Kanal(akis);
            var v = Encoding.ASCII.GetString(k.Oku(12)); if (!v.StartsWith("RFB ")) throw new IOException("VNC sunucusu değil");
            int alt; int.TryParse(v.Substring(8, 3), out alt); alt = alt >= 8 ? 8 : alt >= 7 ? 7 : 3; Ham(Kripto.Metin("RFB 003.00" + alt + "\n"));
            int tip = 0;
            if (alt == 3) { tip = k.S32(); if (tip == 0) throw new IOException(Neden()); }
            else
            {
                int n = k.U8(); if (n == 0) throw new IOException(Neden()); var l = k.Oku(n);
                foreach (var t in new[] { Ozel.Tip, Kripto.GuvenlikTipi, (byte)2, (byte)1 }) if (Array.IndexOf(l, t) >= 0) { tip = t; break; }
                if (tip == 0) throw new IOException("Bu sunucunun parola türü desteklenmiyor"); Ham(new[] { (byte)tip });
            }
            byte[] ana = null, bekle = null; bool ozel = tip == Ozel.Tip; if (parola == null && tip != 1 && !ozel) throw new ParolaHatasi("Parola gerekli");
            if (tip == Kripto.GuvenlikTipi || ozel)
            {
                var bas = k.Oku(16 + 4 + 16 + 256); var tuz = new byte[16]; Array.Copy(bas, tuz, 16); int tur = bas[16] << 24 | bas[17] << 16 | bas[18] << 8 | bas[19]; if (!ozel && (tur < 10000 || tur > 2000000)) throw new IOException("Geçersiz sunucu");
                var A = new byte[256]; Array.Copy(bas, 36, A, 0, 256); var us = Kripto.GizliUs(); var z = Kripto.OrtakSir(A, us); var an = ozel ? Ozel.Kimlik(A, Us) : Kripto.ParolaAnahtari(parola, tuz, tur);
                var ist = Kripto.Birlestir(Kripto.Rastgele(16), Kripto.Acik(us)); Ham(Kripto.Birlestir(ist, Kripto.Hmac(an, Kripto.Metin("istemci"), z, bas, ist)));
                ana = Kripto.Hmac(an, Kripto.Metin("oturum"), z, bas, ist); bekle = Kripto.Hmac(an, Kripto.Metin("sunucu"), z, bas, ist);
            }
            else if (tip == 2) Ham(Kripto.VncDes(parola, k.Oku(16)));
            else if (tip != 1) throw new IOException("Bu sunucunun parola türü desteklenmiyor");
            if (tip != 1 || alt >= 8) if (k.S32() != 0) { if (ozel) throw new AnahtarHatasi(); throw new ParolaHatasi("Parola yanlış"); }
            if (tip == Kripto.GuvenlikTipi || ozel) { if (!Kripto.Esit(k.Oku(32), bekle)) throw new IOException("Sunucu doğrulanamadı"); akis = new SifreliAkis(tcp.GetStream(), ana, false); k = new Kanal(akis); Guvenli = true; }
            Ham(new byte[] { 1 }); int w = k.U16(), h = k.U16(); k.Oku(16); int na = k.S32(); if (na < 0 || na > 65536) throw new IOException("Bozuk veri"); Ad = Encoding.UTF8.GetString(k.Oku(na)); Boyut(w, h); tcp.ReceiveTimeout = 0;
            try { tcp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.KeepAlive, true); } catch { }
            Ham(Kripto.Birlestir(new byte[] { 0, 0, 0, 0 }, new PikselBicimi().Paket()));
            Kodlar(); new Thread(Yazan) { IsBackground = true }.Start(); Iste(false);
        }
        string Neden() { int n = k.S32(); return n > 0 && n < 10000 ? Encoding.UTF8.GetString(k.Oku(n)) : "Sunucu reddetti"; }
        void Ham(byte[] b) { akis.Write(b, 0, b.Length); akis.Flush(); }
        public void Yolla(byte[] b) { lock (kuyruk) { if (kapali || (kuyruk.Count > 5000 && b[0] == 5)) return; kuyruk.Enqueue(b); Monitor.Pulse(kuyruk); } }
        void Yazan()
        {
            try { while (!kapali) { byte[] b; lock (kuyruk) { while (kuyruk.Count == 0) { if (kapali) return; Monitor.Wait(kuyruk, 1000); } b = kuyruk.Dequeue(); while (kuyruk.Count > 0 && b.Length < 60000) b = Kripto.Birlestir(b, kuyruk.Dequeue()); } Ham(b); } } catch { Dispose(); }
        }
        public void Kodlar()
        {
            var l = new List<int>(); if (Kalite != 2 && Guvenli) l.Add(JPEG); if (Guvenli) l.Add(Aktarim.KOD); l.AddRange(new[] { 16, 1, 0, -223, -239, -258 }); if (Kalite == 0) l.Add(-32); // kalite 35
            var y = new Yazici().U8(2).U8(0).U16(l.Count); foreach (var e in l) y.S32(e); Yolla(y.Al());
        }
        public void Iste(bool artimli) { Yolla(new Yazici().U8(3).U8(artimli ? 1 : 0).U16(0).U16(0).U16(W).U16(H).Al()); }
        public void Fare(int x, int y, int d) { Yolla(new Yazici().U8(5).U8(d).U16(x).U16(y).Al()); }
        public void Tus(int kod, uint ks, bool bas) { if (TusKodu) Yolla(new Yazici().U8(255).U8(0).U16(bas ? 1 : 0).S32((int)ks).S32(kod).Al()); else if (ks != 0) Yolla(new Yazici().U8(4).U8(bas ? 1 : 0).U16(0).S32((int)ks).Al()); }
        public void Pano(string s) { if (s.Length > 1 << 20) return; var b = Guvenli ? Encoding.UTF8.GetBytes(s) : Encoding.GetEncoding(28591).GetBytes(s.Replace("\r\n", "\n")); Yolla(new Yazici().U8(Guvenli ? 200 : 6).U8(0).U8(0).U8(0).S32(b.Length).Bayt(b).Al()); }
        void Boyut(int w, int h) { if (w <= 0 || h <= 0 || (long)w * h > 100000000) throw new IOException("Geçersiz ekran boyutu"); lock (Kilit) { W = w; H = h; Resim = new uint[w * h]; } }

        public void Calis()
        {
            while (!kapali)
            {
                int m = k.U8();
                if (m == 0) Guncelle();
                else if (m == 1) { k.U8(); k.U16(); k.Oku(k.U16() * 6); }
                else if (m == 2) { }
                else if (m == 3 || (m == 200 && Guvenli)) { k.Oku(3); int n = k.S32(); if (n < 0 || n > 8 << 20) throw new IOException("Bozuk veri"); var b = k.Oku(n); PanoGeldi(m == 200 ? Encoding.UTF8.GetString(b) : Encoding.GetEncoding(28591).GetString(b).Replace("\r\n", "\n").Replace("\n", "\r\n")); }
                else if (m == Aktarim.MESAJ && Guvenli) { int alt = k.U8(); k.U16(); int n = k.S32(); if (n < 0 || n > 64 << 20) throw new IOException("Bozuk veri"); Dosya.Geldi(alt, k.Oku(n)); }
                else throw new IOException("Bilinmeyen mesaj " + m);
            }
        }
        void Guncelle()
        {
            k.U8(); int n = k.U16(); var alan = Rectangle.Empty; bool yeni = false;
            for (int i = 0; i < n; i++)
            {
                int x = k.U16(), y = k.U16(), w = k.U16(), h = k.U16(), e = k.S32();
                if (e == -223) { Boyut(w, h); yeni = true; Boyutlandi(); continue; }
                if (e == -239) { if (w > 1024 || h > 1024) throw new IOException("Bozuk veri"); var p = k.Oku(w * h * 4); var mk = k.Oku((w + 7) / 8 * h); ImlecGeldi(w, h, x, y, p, mk); continue; }
                if (e == -258) { TusKodu = true; continue; } if (e == Aktarim.KOD) { DosyaVar = true; DosyaHazir(); continue; }
                if (x + w > W || y + h > H) throw new IOException("Bozuk veri"); if (w == 0 || h == 0) continue;
                fixed (uint* r = Resim)
                {
                    if (e == 0) { var b = new byte[w * 4]; for (int yy = 0; yy < h; yy++) { k.Oku(b, 0, b.Length); GelenBayt += b.Length; fixed (byte* s = b) for (int xx = 0; xx < w; xx++) r[(y + yy) * W + x + xx] = ((uint*)s)[xx] | 0xFF000000; } }
                    else if (e == 1)
                    {
                        int sx = k.U16(), sy = k.U16(); if (sx + w > W || sy + h > H) throw new IOException("Bozuk veri"); var t = new uint[w];
                        for (int q = 0; q < h; q++) { int yy = sy < y ? h - 1 - q : q; fixed (uint* tt = t) { for (int xx = 0; xx < w; xx++) tt[xx] = r[(sy + yy) * W + sx + xx]; for (int xx = 0; xx < w; xx++) r[(y + yy) * W + x + xx] = tt[xx]; } }
                    }
                    else if (e == 16)
                    {
                        int l = k.S32(); if (l < 0 || l > 200 << 20) throw new IOException("Bozuk veri"); var b = k.Oku(l); GelenBayt += l; int o, u; var c = ac.Coz(b, l, out o, out u); int son = o + u;
                        for (int yy = 0; yy < h; yy += 64) for (int xx = 0; xx < w; xx += 64) o = Karo.Coz(c, o, son, r + (y + yy) * W + x + xx, W, Math.Min(64, w - xx), Math.Min(64, h - yy));
                    }
                    else if (e == JPEG)
                    {
                        int l = k.S32(); if (l < 0 || l > 50 << 20) throw new IOException("Bozuk veri"); GelenBayt += l;
                        using (var ms = new MemoryStream(k.Oku(l))) using (var bm = new Bitmap(ms))
                        {
                            if (bm.Width != w || bm.Height != h) throw new IOException("Bozuk veri"); var d = bm.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
                            for (int yy = 0; yy < h; yy++) { byte* s = (byte*)d.Scan0 + yy * d.Stride; uint* q = r + (y + yy) * W + x; for (int xx = 0; xx < w; xx++, s += 3) q[xx] = (uint)(s[0] | s[1] << 8 | s[2] << 16) | 0xFF000000; }
                            bm.UnlockBits(d);
                        }
                    }
                    else throw new IOException("Bilinmeyen kodlama " + e);
                }
                var a = new Rectangle(x, y, w, h); alan = alan.IsEmpty ? a : Rectangle.Union(alan, a);
            }
            Iste(!yeni); if (!alan.IsEmpty) Cizildi(alan);
        }
        public void Dispose() { kapali = true; Dosya.Kapat(); try { tcp.Close(); } catch { } lock (kuyruk) Monitor.PulseAll(kuyruk); }
    }
}
