using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Numerics;
using System.Text;
using System.Threading;

namespace VncSel
{
    class Imlec { public int W, H, X, Y; public byte[] Bgra; public byte[] Maske; }

    abstract unsafe class EkranKaynak : IDisposable
    {
        public int W, H; public uint* Bits;
        public abstract bool Yakala();
        public abstract bool ImlecDegisti(out Imlec i);
        public abstract void Dispose();
        public static Func<EkranKaynak> Olustur;
    }
    interface IGirdi
    {
        void Fare(int x, int y, int dugme, int w, int h);
        void Tus(uint keysym, int kod, bool bas);
        void Birak();
    }

    class SunucuAyar
    {
        public byte[] Acik; // yalnızca açık anahtar; bununla bağlanılamaz
        public static Func<SunucuAyar> Oku;
    }

    class Sunucu
    {
        TcpListener din; UdpClient kesif; volatile bool dur; public int Kapi { get; private set; }
        readonly List<Oturum> oturumlar = new List<Oturum>();
        class Deneme { public int N; public DateTime Yasak, Son; }
        readonly Dictionary<string, Deneme> denemeler = new Dictionary<string, Deneme>();
        public Func<IGirdi> GirdiYap; public Action Degisti = () => { }; public Action<string> PanoYaz = s => { };
        public Func<string> Kullanici = () => "", Kimligi = () => "|"; public static Action<string> Gunluk = s => { };

        public void Baslat(int ilk, int son)
        {
            for (int k = ilk; ; k++)
            {
                try { var d = new TcpListener(IPAddress.Any, k); d.Server.ExclusiveAddressUse = true; d.Start(); din = d; Kapi = k; break; }
                catch (SocketException) { if (k >= son) throw; }
            }
            new Thread(Dinle) { IsBackground = true }.Start();
            new Thread(Kesif) { IsBackground = true }.Start();
        }
        public void Durdur() { dur = true; try { din.Stop(); } catch { } try { kesif.Close(); } catch { } lock (oturumlar) foreach (var o in oturumlar.ToArray()) o.Kapat(); }

        void Dinle()
        {
            while (!dur)
            {
                try
                {
                    var c = din.AcceptTcpClient(); var ip = ((IPEndPoint)c.Client.RemoteEndPoint).Address;
                    int n; lock (oturumlar) n = oturumlar.Count;
                    if (!Agda.Icte(ip) || Yasakli(ip.ToString()) || n >= 12) { c.Close(); continue; }
                    var o = new Oturum(this, c, ip.ToString()); lock (oturumlar) oturumlar.Add(o);
                    new Thread(() => { try { o.Calis(); } catch (Exception e) { Gunluk(o.Ip + ": " + e.Message); } finally { o.Kapat(); lock (oturumlar) oturumlar.Remove(o); Degisti(); } }) { IsBackground = true }.Start();
                }
                catch (Exception) { if (!dur) Thread.Sleep(200); }
            }
        }
        void Kesif()
        {
            while (!dur)
            {
                try
                {
                    kesif = new UdpClient(new IPEndPoint(IPAddress.Any, Agda.KesifKapi));
                    while (!dur)
                    {
                        var u = new IPEndPoint(IPAddress.Any, 0); byte[] v;
                        try { v = kesif.Receive(ref u); } catch (SocketException) { if (dur) return; Thread.Sleep(20); continue; }
                        if (v.Length != 6 || Encoding.ASCII.GetString(v) != "VSEL?1" || !Agda.Icte(u.Address)) continue;
                        var y = Encoding.UTF8.GetBytes("VSEL!1|" + Environment.MachineName + "|" + Kullanici().Replace("|", "") + "|" + Kapi + "|" + Surum.No + "|" + Kimligi());
                        try { kesif.Send(y, y.Length, u); } catch (SocketException) { }
                    }
                }
                catch (Exception) { if (!dur) Thread.Sleep(3000); }
            }
        }

        public bool Yasakli(string ip) { lock (denemeler) { Deneme d; return denemeler.TryGetValue(ip, out d) && d.Yasak > DateTime.UtcNow; } }
        public void DenemeSonucu(string ip, bool ok)
        {
            lock (denemeler)
            {
                if (ok) { denemeler.Remove(ip); return; }
                Deneme d; if (!denemeler.TryGetValue(ip, out d) || d.Son < DateTime.UtcNow.AddMinutes(-10)) denemeler[ip] = d = new Deneme();
                d.Son = DateTime.UtcNow; if (++d.N >= 8) { d.Yasak = DateTime.UtcNow.AddMinutes(5); d.N = 0; }
            }
        }
        // Bağlananları çıkarır; Viewer kendisi yeniden bağlanmasın diye 5 dakika almaz
        public void Kes()
        {
            Oturum[] l; lock (oturumlar) l = oturumlar.ToArray(); lock (denemeler) foreach (var o in l) denemeler[o.Ip] = new Deneme { Son = DateTime.UtcNow, Yasak = DateTime.UtcNow.AddMinutes(5) };
            foreach (var o in l) o.Kapat();
        }
        public string[] Bagli() { var l = new List<string>(); lock (oturumlar) foreach (var o in oturumlar) if (o.Hazir) l.Add(o.Ip); return l.ToArray(); }
        public Func<IDisposable> Kimlik = () => null; public Action Surukle = () => { }; public Func<string> AlimKlasoru, Masaustu; public Action<List<string>, string> PanoDosya = (l, k) => { }; int dosyaSira;
        public void DosyaBildir(string[] yollar)
        {
            int no = Interlocked.Increment(ref dosyaSira); if (Bagli().Length == 0) return;
            new Thread(() => { try { List<DosyaKaydi> l; using (Kimlik()) l = Aktarim.Listele(yollar, () => dur || no != dosyaSira); if (l.Count == 0 || no != dosyaSira) return; Oturum[] o; lock (oturumlar) o = oturumlar.ToArray(); foreach (var x in o) if (x.Hazir) try { x.DosyaBildir(l); } catch { } } catch (OperationCanceledException) { } catch (Exception e) { Gunluk("Dosya listesi: " + e.Message); } }) { IsBackground = true }.Start();
        }
        public void PanoGonder(string s) { Oturum[] l; lock (oturumlar) l = oturumlar.ToArray(); foreach (var o in l) if (o.Hazir) try { o.PanoGonder(s); } catch { } }
    }

    unsafe class Oturum
    {
        public const int ZRLE = 16, HAM = 0, JPEG = 0x44424A50, BOYUT = -223, IMLEC = -239, TUSKOD = -258;
        readonly Sunucu sun; readonly TcpClient tcp; public readonly string Ip; Kanal k; Stream akis; Aktarim dosya; volatile bool dosyaVar; bool dosyaDendi;
        volatile bool kapali; public volatile bool Hazir; readonly object yazKilit = new object(), dur = new object();
        PikselBicimi bicim = new PikselBicimi(); bool zrle, jpeg, boyut, imlec, tuskod, tuskodDendi; int kalite = 80;
        readonly AutoResetEvent istek = new AutoResetEvent(false); volatile bool tam = true, imlecYenile = true; long sonGirdi;
        IGirdi girdi; readonly Sikistirici sik = new Sikistirici(); int ilanW, ilanH;

        public Oturum(Sunucu s, TcpClient c, string ip) { sun = s; tcp = c; Ip = ip; c.NoDelay = true; c.SendTimeout = 20000; c.ReceiveTimeout = 15000; c.SendBufferSize = 1 << 18; }
        public void Kapat() { kapali = true; istek.Set(); if (dosya != null) dosya.Kapat(); try { tcp.Close(); } catch { } }

        public void Calis()
        {
            akis = tcp.GetStream(); k = new Kanal(akis);
            Gonder(Kripto.Metin("RFB 003.008\n"));
            var sv = Encoding.ASCII.GetString(k.Oku(12)); if (!sv.StartsWith("RFB 003.")) return;
            int alt; int.TryParse(sv.Substring(8, 3), out alt); if (alt < 7) return;
            var ay = SunucuAyar.Oku(); if (ay == null || ay.Acik == null) return;
            Gonder(new byte[] { 1, Ozel.Tip }); // yalnızca özel Viewer bağlanabilir
            if (k.U8() != Ozel.Tip) return; bool ok; byte[] ana, kanit;
            {
                var us = Kripto.GizliUs(); var an = Ozel.Kimlik(ay.Acik, us); var bas = new Yazici().Bayt(new byte[16]).S32(0).Bayt(Kripto.Rastgele(16)).Bayt(Kripto.Acik(us)).Al();
                Gonder(bas); var ist = k.Oku(16 + 256); var mac = k.Oku(32);
                var acik = new byte[256]; Array.Copy(ist, 16, acik, 0, 256); var z = Kripto.OrtakSir(acik, us);
                ok = Kripto.Esit(mac, Kripto.Hmac(an, Kripto.Metin("istemci"), z, bas, ist));
                kanit = Kripto.Hmac(an, Kripto.Metin("sunucu"), z, bas, ist); ana = Kripto.Hmac(an, Kripto.Metin("oturum"), z, bas, ist);
            }
            sun.DenemeSonucu(Ip, ok);
            if (!ok)
            {
                Thread.Sleep(700); var y = new Yazici().S32(1); if (alt >= 8) { var m = Kripto.Metin("Ozel sifre farkli"); y.S32(m.Length).Bayt(m); }
                Gonder(y.Al()); Thread.Sleep(200); return;
            }
            Gonder(new Yazici().S32(0).Al());
            Gonder(kanit); akis = new SifreliAkis(tcp.GetStream(), ana, true); k = new Kanal(akis);
            k.U8(); // paylaşımlı

            using (var ek = EkranKaynak.Olustur())
            {
                for (int i = 0; !ek.Yakala() || ek.W == 0; i++) { if (i > 100 || kapali) return; Thread.Sleep(100); }
                ilanW = ek.W; ilanH = ek.H;
            }
            var ad = Encoding.UTF8.GetBytes(Environment.MachineName);
            Gonder(new Yazici().U16(ilanW).U16(ilanH).Bayt(bicim.Paket()).S32(ad.Length).Bayt(ad).Al());
            tcp.ReceiveTimeout = 0; try { tcp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.KeepAlive, true); } catch { }
            dosya = new Aktarim(Gonder) { Kimlik = sun.Kimlik }; dosya.TeklifGeldi = t => new Thread(() => DosyaAl(t)) { IsBackground = true }.Start();
            dosya.SurukleGeldi = () => new Thread(() => { try { sun.Surukle(); } catch (Exception e) { Sunucu.Gunluk("Sürükleme: " + e.Message); } }) { IsBackground = true }.Start();
            girdi = sun.GirdiYap(); Hazir = true; sun.Degisti();
            var g = new Thread(() => { try { Gonderici(); } catch (Exception e) { if (!kapali) Sunucu.Gunluk("gönderim: " + e.Message); } finally { Kapat(); } }) { IsBackground = true }; g.Start();
            try { Okuyucu(); } finally { Hazir = false; Kapat(); girdi.Birak(); g.Join(5000); }
        }

        void Gonder(byte[] b) { Gonder(b, b.Length); }
        void Gonder(byte[] b, int n) { lock (yazKilit) { akis.Write(b, 0, n); akis.Flush(); } }
        public void PanoGonder(string s)
        {
            if (s.Length > 1 << 20) return; var b = Encoding.UTF8.GetBytes(s);
            Gonder(new Yazici().U8(200).U8(0).U8(0).U8(0).S32(b.Length).Bayt(b).Al());
        }

        // Bu bilgisayarda kopyalanan dosyaları bağlı Viewer'a bildirir
        public void DosyaBildir(List<DosyaKaydi> l) { if (dosyaVar) dosya.TeklifEt(l, 0); }
        // Viewer'dan gelen dosyaları alır: panoya ya da masaüstüne
        void DosyaAl(Teklif t)
        {
            try
            {
                List<string> ust; int at; bool masa = t.Hedef == 1; string kok = masa ? sun.Masaustu() : sun.AlimKlasoru(); Func<IDisposable> bos = () => null;
                dosya.Indir(t, kok, masa ? sun.Kimlik : bos, x => { }, () => kapali, out ust, out at); if (!masa && ust.Count > 0) sun.PanoDosya(ust, kok);
                Sunucu.Gunluk(Ip + ": " + t.Sayi + " dosya alındı, " + Aktarim.BoyYaz(t.Toplam) + (at > 0 ? ", alınamayan " + at : "")); dosya.Bitti(t.Id, ust.Count > 0, at > 0 ? at + " dosya gönderilemedi" : "");
            }
            catch (OperationCanceledException) { try { dosya.Bitti(t.Id, false, "İptal edildi"); } catch { } }
            catch (Exception e) { Sunucu.Gunluk(Ip + ": dosya alınamadı: " + e.Message); try { dosya.Bitti(t.Id, false, e.Message); } catch { } }
        }

        void Okuyucu()
        {
            while (!kapali)
            {
                int m = k.U8();
                switch (m)
                {
                    case 0: { k.Oku(3); var p = PikselBicimi.Coz(k.Oku(16)); if (p.Bpp != 8 && p.Bpp != 16 && p.Bpp != 32) throw new IOException("Renk biçimi"); lock (dur) bicim = p; tam = true; break; }
                    case 2:
                        {
                            k.U8(); int n = k.U16(); bool z = false, j = false, b = false, im = false, t = false, dv = false; int q = 80;
                            for (int i = 0; i < n; i++) { int e = k.S32(); if (e == ZRLE) z = true; else if (e == JPEG) j = true; else if (e == Aktarim.KOD) dv = true; else if (e == BOYUT) b = true; else if (e == IMLEC) im = true; else if (e == TUSKOD) t = true; else if (e >= -32 && e <= -23) q = 35 + (e + 32) * 6; }
                            lock (dur) { zrle = z; jpeg = j; boyut = b; imlec = im; tuskod = t; kalite = q; dosyaVar = dv; } imlecYenile = true; break;
                        }
                    case 3: { int art = k.U8(); k.Oku(8); if (art == 0) tam = true; istek.Set(); break; }
                    case 4: { int bas = k.U8(); k.U16(); uint ks = k.U32(); Interlocked.Exchange(ref sonGirdi, Environment.TickCount); girdi.Tus(ks, 0, bas != 0); break; }
                    case 5: { int d = k.U8(), x = k.U16(), y = k.U16(); Interlocked.Exchange(ref sonGirdi, Environment.TickCount); girdi.Fare(x, y, d, ilanW, ilanH); break; }
                    case 6: { k.Oku(3); int n = k.S32(); if (n < 0 || n > 4 << 20) throw new IOException("Pano"); sun.PanoYaz(Encoding.GetEncoding(28591).GetString(k.Oku(n)).Replace("\r\n", "\n").Replace("\n", "\r\n")); break; }
                    case 200: { k.Oku(3); int n = k.S32(); if (n < 0 || n > 4 << 20) throw new IOException("Pano"); sun.PanoYaz(Encoding.UTF8.GetString(k.Oku(n))); break; }
                    case Aktarim.MESAJ: { int alt = k.U8(); k.U16(); int n = k.S32(); if (n < 0 || n > 64 << 20) throw new IOException("Dosya"); dosya.Geldi(alt, k.Oku(n)); break; }
                    case 255:
                        { int alt = k.U8(); if (alt != 0) throw new IOException("Bilinmeyen mesaj"); int bas = k.U16(); uint ks = k.U32(); int kod = k.S32(); Interlocked.Exchange(ref sonGirdi, Environment.TickCount); girdi.Tus(ks, kod, bas != 0); break; }
                    default: throw new IOException("Bilinmeyen mesaj " + m);
                }
            }
        }

        // ---- ekran gönderimi ----
        const int K = 64; uint[] onceki; int ow, oh, kx, ky; byte[] tur; bool[] kayipli; int[] degisim; readonly Karo karo = new Karo();
        static readonly ImageCodecInfo jpg = JpgBul(); static ImageCodecInfo JpgBul() { foreach (var c in ImageCodecInfo.GetImageEncoders()) if (c.FormatID == ImageFormat.Jpeg.Guid) return c; return null; }

        void Gonderici()
        {
            using (var ek = EkranKaynak.Olustur())
            {
                int sonDegisim = Environment.TickCount;
                while (!kapali)
                {
                    if (!istek.WaitOne(1000)) continue;
                    while (!kapali)
                    {
                        int t0 = Environment.TickCount; bool gitti = false;
                        if (ek.Yakala()) gitti = Hazirla(ek);
                        int t1 = Environment.TickCount; if (gitti) sonDegisim = t1;
                        bool bos = t1 - sonDegisim > 2000 && t1 - (int)Interlocked.Read(ref sonGirdi) > 1000;
                        int bekle = (bos ? 120 : 28) - (t1 - t0); if (bekle > 0) Thread.Sleep(bekle); else Thread.Sleep(1);
                        if (gitti) break;
                    }
                }
            }
        }

        bool Hazirla(EkranKaynak ek)
        {
            PikselBicimi f; bool z, j, b, im, tk; int q; lock (dur) { f = bicim; z = zrle; j = jpeg; b = boyut; im = imlec; tk = tuskod && !tuskodDendi; q = kalite; }
            var ust = new Yazici { B = new byte[4096] }; int say = 0; int simdi = Environment.TickCount;
            if (ek.W != ilanW || ek.H != ilanH)
            {
                if (!b) throw new IOException("Çözünürlük değişti");
                ilanW = ek.W; ilanH = ek.H; onceki = null; tam = true;
                Gonder(new Yazici().U8(0).U8(0).U16(1).U16(0).U16(0).U16(ek.W).U16(ek.H).S32(BOYUT).Al()); return true;
            }
            int W = ek.W, H = ek.H;
            if (onceki == null || ow != W || oh != H) { onceki = new uint[W * H]; ow = W; oh = H; kx = (W + K - 1) / K; ky = (H + K - 1) / K; tur = new byte[kx * ky]; kayipli = new bool[kx * ky]; degisim = new int[kx * ky]; tam = true; }
            bool hepsi = tam; tam = false; Array.Clear(tur, 0, tur.Length); int kirli = 0;
            fixed (uint* o0 = onceki)
            {
                if (hepsi) { for (int i = 0; i < tur.Length; i++) tur[i] = 1; kirli = tur.Length; for (long i = 0, n = (long)W * H; i < n; i++) o0[i] = ek.Bits[i]; }
                else for (int y = 0; y < H; y++)
                {
                    uint* s = ek.Bits + (long)y * W, o = o0 + (long)y * W; if (Ayni(s, o, W)) continue;
                    int kr = y / K * kx;
                    for (int c = 0; c < kx; c++) { int x = c * K, n = Math.Min(K, W - x); if (Ayni(s + x, o + x, n)) continue; if (tur[kr + c] == 0) { tur[kr + c] = 1; kirli++; } for (int i = x; i < x + n; i++) o[i] = s[i]; }
                }
            }
            Imlec ci; if (im && (ek.ImlecDegisti(out ci) || imlecYenile) && ci != null)
            {
                imlecYenile = false; say++; ust.U16(ci.X).U16(ci.Y).U16(ci.W).U16(ci.H).S32(IMLEC);
                fixed (byte* p0 = ci.Bgra) for (int i = 0; i < ci.W * ci.H; i++) f.Yaz(((uint*)p0)[i], ust, false);
                ust.Bayt(ci.Maske);
            }
            if (dosyaVar && !dosyaDendi) { dosyaDendi = true; say++; ust.U16(0).U16(0).U16(0).U16(0).S32(Aktarim.KOD); }
            if (tk) { tuskodDendi = true; say++; ust.U16(0).U16(0).U16(0).U16(0).S32(TUSKOD); }
            if (kirli > 0) { for (int i = 0; i < tur.Length; i++) if (tur[i] != 0) degisim[i] = simdi; }
            else
            {   // durulan JPEG bölgelerini kayıpsız tazele
                for (int i = 0, n = 0; i < tur.Length && n < 60; i++) if (kayipli[i] && simdi - degisim[i] > 400) { tur[i] = 3; n++; kirli++; }
                if (kirli == 0 && say == 0) return false;
            }
            fixed (uint* p = onceki)
            {
                for (int i = 0; i < tur.Length; i++)
                {
                    if (tur[i] == 0) continue; int x = i % kx * K, y = i / kx * K, w = Math.Min(K, W - x), h = Math.Min(K, H - y);
                    if (tur[i] == 1 && z && j && w >= 16 && h >= 16) { karo.Incele(p + y * W + x, W, w, h); if (karo.Foto(w, h)) tur[i] = 2; }
                    if (tur[i] == 3) tur[i] = 1; kayipli[i] = tur[i] == 2;
                }
                var c = new Yazici(); c.U8(0).U8(0).U16(0).Bayt(ust.B, 0, ust.N); var ham = new Yazici();
                for (int r = 0; r < ky; r++) for (int s = 0; s < kx; s++)
                {
                    byte t = tur[r * kx + s]; if (t == 0) continue;
                    int s2 = s + 1; while (s2 < kx && tur[r * kx + s2] == t) s2++;
                    int r2 = r + 1; for (; r2 < ky; r2++) { bool ay = true; for (int i = s; i < s2; i++) if (tur[r2 * kx + i] != t) { ay = false; break; } if (!ay) break; }
                    for (int i = r; i < r2; i++) for (int m = s; m < s2; m++) tur[i * kx + m] = 0;
                    int x = s * K, y = r * K, w = Math.Min(s2 * K, W) - x, h = Math.Min(r2 * K, H) - y; say++;
                    c.U16(x).U16(y).U16(w).U16(h);
                    if (t == 2) { c.S32(JPEG); var v = Jpeg(p + y * W + x, W, w, h, q); c.S32(v.Length).Bayt(v); }
                    else if (z)
                    {
                        c.S32(ZRLE); ham.N = 0;
                        for (int yy = 0; yy < h; yy += K) for (int xx = 0; xx < w; xx += K) karo.Zrle(p + (y + yy) * W + x + xx, W, Math.Min(K, w - xx), Math.Min(K, h - yy), f, ham);
                        c.S32(0); int yer = c.N; sik.Yaz(ham.B, ham.N, c); int n = c.N - yer; c.B[yer - 4] = (byte)(n >> 24); c.B[yer - 3] = (byte)(n >> 16); c.B[yer - 2] = (byte)(n >> 8); c.B[yer - 1] = (byte)n;
                    }
                    else { c.S32(HAM); for (int yy = 0; yy < h; yy++) for (int xx = 0; xx < w; xx++) f.Yaz(p[(y + yy) * W + x + xx], c, false); }
                }
                c.B[2] = (byte)(say >> 8); c.B[3] = (byte)say; Gonder(c.B, c.N);
            }
            return true;
        }
        static bool Ayni(uint* a, uint* b, int n)
        {
            int i = 0; for (; i + 8 <= n; i += 8) { ulong* x = (ulong*)(a + i), y = (ulong*)(b + i); if (((x[0] ^ y[0]) | (x[1] ^ y[1]) | (x[2] ^ y[2]) | (x[3] ^ y[3])) != 0) return false; }
            for (; i < n; i++) if (a[i] != b[i]) return false; return true;
        }
        static byte[] Jpeg(uint* p, int adim, int w, int h, int q)
        {
            using (var b = new Bitmap(w, h, adim * 4, PixelFormat.Format32bppRgb, (IntPtr)p)) using (var m = new MemoryStream()) using (var ep = new EncoderParameters(1))
            { ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, (long)q); b.Save(m, jpg, ep); return m.ToArray(); }
        }
    }
}
