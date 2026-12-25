using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;

namespace VncSel
{
    class DosyaKaydi { public bool Klasor; public long Boy, Zaman; public string Ad, Yol; }
    class Teklif { public uint Id; public int Hedef, Sayi; public long Toplam; public string Ilk = ""; } // Hedef: 0 pano, 1 masaüstü

    // Tek bağlantı üzerinden iki yönlü dosya aktarımı. Alan taraf parça parça ister, böylece ekran ve klavye takılmaz.
    class Aktarim
    {
        public const int MESAJ = 210, KOD = 0x5653444F, Parca = 256 * 1024;
        const int TEKLIF = 1, LISTEISTE = 2, LISTE = 3, OKU = 4, VERI = 5, BITTI = 6, SURUKLE = 7;
        readonly Action<byte[]> yolla; volatile bool kapali; int sonId;
        public Func<IDisposable> Kimlik = () => null; public Action<Teklif> TeklifGeldi = t => { }; public Action<uint, bool, string> BittiGeldi = (i, o, s) => { }; public Action<uint, long> Okundu = (i, n) => { };
        class Sahip { public List<DosyaKaydi> L; public volatile bool Iptal; public long Okunan; }
        readonly Dictionary<uint, Sahip> sahip = new Dictionary<uint, Sahip>(); readonly List<uint> sahipSira = new List<uint>();
        readonly ConcurrentDictionary<uint, BlockingCollection<byte[]>> bekleyen = new ConcurrentDictionary<uint, BlockingCollection<byte[]>>();
        readonly BlockingCollection<Action> isler = new BlockingCollection<Action>(); FileStream acik; uint acikId; int acikNo;

        public Aktarim(Action<byte[]> y) { yolla = y; new Thread(Isci) { IsBackground = true }.Start(); }
        public void Kapat() { kapali = true; try { isler.Add(() => { }); } catch { } }
        void Isci() { while (!kapali) { Action a; if (!isler.TryTake(out a, 5000)) { AcikKapat(); continue; } try { a(); } catch (Exception) { } } AcikKapat(); }
        void AcikKapat() { if (acik != null) { acik.Dispose(); acik = null; } }
        static Yazici Bas(int alt) { return new Yazici { B = new byte[256] }.U8(MESAJ).U8(alt).U16(0).S32(0); }
        static Yazici S64(Yazici y, long v) { return y.S32((int)(v >> 32)).S32((int)v); }
        void Gonder(Yazici y) { int n = y.N - 8; y.B[4] = (byte)(n >> 24); y.B[5] = (byte)(n >> 16); y.B[6] = (byte)(n >> 8); y.B[7] = (byte)n; if (!kapali) yolla(y.Al()); }

        class Okur
        {
            readonly byte[] b; public int P; public Okur(byte[] x, int p) { b = x; P = p; }
            void Var(int n) { if (n < 0 || P + n > b.Length) throw new IOException("Bozuk veri"); }
            public int U8() { Var(1); return b[P++]; } public int U16() { Var(2); P += 2; return b[P - 2] << 8 | b[P - 1]; }
            public int S32() { Var(4); P += 4; return b[P - 4] << 24 | b[P - 3] << 16 | b[P - 2] << 8 | b[P - 1]; }
            public long S64() { long a = S32(); return a << 32 | (uint)S32(); }
            public string Metin() { int n = U16(); Var(n); P += n; return Encoding.UTF8.GetString(b, P - n, n); }
            public int Kalan { get { return b.Length - P; } }
        }
        static void Metin(Yazici y, string s) { var m = Encoding.UTF8.GetBytes(s); if (m.Length > 65000) m = new byte[0]; y.U16(m.Length).Bayt(m); }

        // ---- gönderen taraf ----
        public static List<DosyaKaydi> Listele(IEnumerable<string> yollar, Func<bool> iptal)
        {
            var l = new List<DosyaKaydi>(); var adlar = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var y0 in yollar)
            {
                var y = y0.TrimEnd('\\', '/'); var ad = Path.GetFileName(y); if (string.IsNullOrEmpty(ad) || ad.EndsWith(":")) continue;
                var temel = ad; for (int i = 2; !adlar.Add(ad); i++) ad = Path.GetFileNameWithoutExtension(temel) + " (" + i + ")" + Path.GetExtension(temel);
                if (Directory.Exists(y)) Gez(new DirectoryInfo(y), ad, l, iptal); else { var f = new FileInfo(y); if (f.Exists) l.Add(Kayit(f, ad)); }
            }
            return l;
        }
        static DosyaKaydi Kayit(FileInfo f, string ad) { return new DosyaKaydi { Ad = ad, Yol = f.FullName, Boy = f.Length, Zaman = f.LastWriteTimeUtc.Ticks }; }
        static void Gez(DirectoryInfo d, string ad, List<DosyaKaydi> l, Func<bool> iptal)
        {
            l.Add(new DosyaKaydi { Klasor = true, Ad = ad, Yol = d.FullName, Zaman = d.LastWriteTimeUtc.Ticks }); if (l.Count > 200000) throw new IOException("Çok fazla dosya var");
            if (iptal()) throw new OperationCanceledException();
            FileSystemInfo[] ic; try { ic = d.GetFileSystemInfos(); } catch (UnauthorizedAccessException) { return; } catch (IOException) { return; }
            foreach (var i in ic) { var a = ad + "\\" + i.Name; var k = i as DirectoryInfo; if (k != null) { if ((k.Attributes & FileAttributes.ReparsePoint) == 0) Gez(k, a, l, iptal); } else try { l.Add(Kayit((FileInfo)i, a)); } catch (IOException) { } }
        }
        public static long Topla(List<DosyaKaydi> l) { long t = 0; foreach (var k in l) t += k.Boy; return t; }
        public static int DosyaSay(List<DosyaKaydi> l) { int n = 0; foreach (var k in l) if (!k.Klasor) n++; return n; }

        public uint TeklifEt(List<DosyaKaydi> l, int hedef)
        {
            uint id = (uint)Interlocked.Increment(ref sonId); lock (sahip) { sahip[id] = new Sahip { L = l }; sahipSira.Add(id); if (sahipSira.Count > 6) { sahip.Remove(sahipSira[0]); sahipSira.RemoveAt(0); } }
            var y = Bas(TEKLIF).S32((int)id).U8(hedef).S32(DosyaSay(l)); S64(y, Topla(l)); Metin(y, l.Count > 0 ? l[0].Ad : ""); Gonder(y); return id;
        }
        public Action SurukleGeldi = () => { }; public void SurukleIste() { Gonder(Bas(SURUKLE)); } // Viewer: fare basılıyken pencerenin dışına çıkıldı
        public void IptalEt(uint id) { lock (sahip) { Sahip s; if (sahip.TryGetValue(id, out s)) s.Iptal = true; } }
        Sahip Bul(uint id) { lock (sahip) { Sahip s; return sahip.TryGetValue(id, out s) && !s.Iptal ? s : null; } }

        void ListeVer(uint id)
        {
            var s = Bul(id); var y = Bas(LISTE).S32((int)id).U8(s == null ? 0 : 1); if (s != null) { y.S32(s.L.Count); foreach (var k in s.L) { y.U8(k.Klasor ? 1 : 0); S64(y, k.Boy); S64(y, k.Zaman); Metin(y, k.Ad); } } Gonder(y);
        }
        void ParcaVer(uint id, int no, long yer, int n)
        {
            var s = Bul(id); var y = Bas(VERI).S32((int)id).S32(no); S64(y, yer); int durum = s == null ? 2 : 1; byte[] b = null; int o = 0;
            if (s != null && no >= 0 && no < s.L.Count && !s.L[no].Klasor && n > 0 && n <= Parca) try
                {
                    if (acik == null || acikId != id || acikNo != no) { AcikKapat(); using (Kimlik()) acik = new FileStream(s.L[no].Yol, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 65536, FileOptions.SequentialScan); acikId = id; acikNo = no; }
                    if (acik.Position != yer) acik.Position = yer; b = new byte[n]; while (o < n) { int r = acik.Read(b, o, n - o); if (r <= 0) break; o += r; } durum = o == n ? 0 : 1;
                    if (yer + n >= s.L[no].Boy) AcikKapat();
                }
                catch (Exception) { AcikKapat(); durum = 1; }
            y.U8(durum); if (durum == 0) y.Bayt(b, 0, o); Gonder(y); if (s != null) Okundu(id, Interlocked.Add(ref s.Okunan, n));
        }

        // ---- gelen mesajlar (okuma dizisinden çağrılır, beklemez) ----
        public void Geldi(int alt, byte[] p)
        {
            var o = new Okur(p, 0);
            switch (alt)
            {
                case TEKLIF: { var t = new Teklif { Id = (uint)o.S32(), Hedef = o.U8(), Sayi = o.S32(), Toplam = o.S64(), Ilk = o.Metin() }; TeklifGeldi(t); break; }
                case LISTEISTE: { uint id = (uint)o.S32(); isler.Add(() => ListeVer(id)); break; }
                case OKU: { if (isler.Count > 4096) throw new IOException("Çok fazla istek"); uint id = (uint)o.S32(); int no = o.S32(); long yer = o.S64(); int n = o.S32(); isler.Add(() => ParcaVer(id, no, yer, n)); break; }
                case LISTE: case VERI: { uint id = (uint)o.S32(); BlockingCollection<byte[]> k; if (bekleyen.TryGetValue(id, out k)) k.Add(p); break; }
                case SURUKLE: SurukleGeldi(); break;
                case BITTI: { uint id = (uint)o.S32(); bool ok = o.U8() != 0; var s = o.Metin(); lock (sahip) { sahip.Remove(id); sahipSira.Remove(id); } BittiGeldi(id, ok, s); break; }
            }
        }

        // ---- alan taraf ----
        public void Bitti(uint id, bool ok, string s) { var y = Bas(BITTI).S32((int)id).U8(ok ? 1 : 0); Metin(y, s); Gonder(y); }
        public static bool AdGuvenli(string ad)
        {
            if (string.IsNullOrEmpty(ad) || ad.Length > 32000) return false;
            foreach (var p in ad.Split('\\')) { if (p.Trim(' ', '.') == "" || p.IndexOfAny(new[] { '/', ':', '*', '?', '"', '<', '>', '|' }) >= 0) return false; foreach (var c in p) if (c < 32) return false; }
            return true;
        }
        static string Yol(string kok, string ad) { foreach (var p in ad.Split('\\')) kok = Path.Combine(kok, p); return kok; }
        class Istek { public int No; public long Yer; public int N; }

        // Dosyaları kok klasörüne indirir. ust: oluşan en üst dosya/klasörler. atlanan: alınamayan dosya sayısı
        public void Indir(Teklif t, string kok, Func<IDisposable> kimlik, Action<long> ilerleme, Func<bool> iptal, out List<string> ust, out int atlanan)
        {
            ust = new List<string>(); atlanan = 0; var kutu = new BlockingCollection<byte[]>(); if (!bekleyen.TryAdd(t.Id, kutu)) throw new IOException("Aktarım zaten sürüyor");
            FileStream f = null; string fYol = null; var klasorZaman = new List<KeyValuePair<string, long>>();
            try
            {
                Gonder(Bas(LISTEISTE).S32((int)t.Id)); var o = new Okur(Bekle(kutu, iptal), 4); if (o.U8() == 0) throw new IOException("Dosyalar artık yok"); int n = o.S32(); if (n < 0 || n > 200001 || n > o.Kalan / 19) throw new IOException("Bozuk veri");
                var l = new List<DosyaKaydi>(n); var esle = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                using (kimlik()) for (int i = 0; i < n; i++)
                    {
                        var k = new DosyaKaydi { Klasor = o.U8() != 0, Boy = o.S64(), Zaman = o.S64(), Ad = o.Metin() }; if (!AdGuvenli(k.Ad) || k.Boy < 0) throw new IOException("Geçersiz dosya adı"); int c = k.Ad.IndexOf('\\'); var bas = c < 0 ? k.Ad : k.Ad.Substring(0, c); string yeni;
                        if (!esle.TryGetValue(bas, out yeni)) { yeni = bas; for (int j = 2; File.Exists(Path.Combine(kok, yeni)) || Directory.Exists(Path.Combine(kok, yeni)); j++) yeni = k.Klasor ? bas + " (" + j + ")" : Path.GetFileNameWithoutExtension(bas) + " (" + j + ")" + Path.GetExtension(bas); esle[bas] = yeni; ust.Add(Path.Combine(kok, yeni)); }
                        k.Yol = Yol(kok, c < 0 ? yeni : yeni + k.Ad.Substring(c)); l.Add(k);
                        if (k.Klasor) { try { Directory.CreateDirectory(k.Yol); klasorZaman.Add(new KeyValuePair<string, long>(k.Yol, k.Zaman)); } catch (PathTooLongException) { } }
                    }
                var yolda = new Queue<Istek>(); int no = 0; long yer = 0, alinan = 0, yoldaki = 0; int hatali = -1;
                for (;;)
                {
                    while (no < l.Count && yolda.Count < 64 && yoldaki < 8L * Parca)
                    {
                        var k = l[no]; if (k.Klasor || no == hatali) { no++; yer = 0; continue; }
                        int m = (int)Math.Min(Parca, k.Boy - yer); if (m <= 0 && k.Boy > 0) { no++; yer = 0; continue; }
                        if (k.Boy == 0) { try { using (kimlik()) { using (File.Create(k.Yol)) { } Zaman(k); } } catch (Exception e) { if (DiskDolu(e)) throw; atlanan++; } no++; yer = 0; continue; }
                        var y = Bas(OKU).S32((int)t.Id).S32(no); S64(y, yer); Gonder(y.S32(m)); yolda.Enqueue(new Istek { No = no, Yer = yer, N = m }); yoldaki += m; yer += m;
                    }
                    if (yolda.Count == 0) break;
                    var p = Bekle(kutu, iptal); var c2 = new Okur(p, 4); var b = yolda.Dequeue(); yoldaki -= b.N; int no2 = c2.S32(); long yer2 = c2.S64(); int d = c2.U8(); if (no2 != b.No || yer2 != b.Yer) throw new IOException("Bozuk veri"); if (d == 2) throw new OperationCanceledException(); alinan += b.N;
                    if (hatali != b.No)
                    {
                        var k = l[b.No]; try
                        {
                            if (d != 0) throw new EndOfStreamException(); if (c2.Kalan != b.N) throw new IOException("Bozuk veri");
                            if (b.Yer == 0) { using (kimlik()) f = new FileStream(k.Yol, FileMode.CreateNew, FileAccess.Write, FileShare.None, 65536); fYol = k.Yol; }
                            f.Write(p, c2.P, b.N); if (b.Yer + b.N >= k.Boy) { f.Dispose(); f = null; fYol = null; using (kimlik()) Zaman(k); }
                        }
                        catch (Exception e) { if (DiskDolu(e)) throw new IOException("Diskte yer kalmadı"); hatali = b.No; atlanan++; if (f != null) { f.Dispose(); f = null; } if (fYol != null) { using (kimlik()) try { File.Delete(fYol); } catch { } fYol = null; } }
                    }
                    ilerleme(alinan);
                }
                using (kimlik()) for (int i = klasorZaman.Count - 1; i >= 0; i--) try { Directory.SetLastWriteTimeUtc(klasorZaman[i].Key, new DateTime(klasorZaman[i].Value, DateTimeKind.Utc)); } catch { }
            }
            finally { BlockingCollection<byte[]> x; bekleyen.TryRemove(t.Id, out x); if (f != null) f.Dispose(); if (fYol != null) try { using (kimlik()) File.Delete(fYol); } catch { } }
        }
        static bool DiskDolu(Exception e) { int h = System.Runtime.InteropServices.Marshal.GetHRForException(e) & 0xFFFF; return e is IOException && (h == 112 || h == 39); }
        static void Zaman(DosyaKaydi k) { try { File.SetLastWriteTimeUtc(k.Yol, new DateTime(k.Zaman, DateTimeKind.Utc)); } catch { } }
        byte[] Bekle(BlockingCollection<byte[]> k, Func<bool> iptal)
        {
            for (int i = 0; i < 600; i++) { if (kapali) throw new IOException("Bağlantı koptu"); if (iptal()) throw new OperationCanceledException(); byte[] b; if (k.TryTake(out b, 100)) return b; } throw new IOException("Karşı taraf cevap vermiyor");
        }

        public static string BoyYaz(long b) { return b >= 1L << 30 ? (b / 1073741824.0).ToString("0.0") + " GB" : b >= 1 << 20 ? (b / 1048576.0).ToString("0") + " MB" : Math.Max(1, b / 1024) + " KB"; }
        // Geçici aktarım klasöründeki eski kopyaları siler (panoda duran son kopya kalır)
        public static void Temizle(string kok, string kalan)
        {
            try { foreach (var d in new DirectoryInfo(kok).GetDirectories()) if ((d.Attributes & FileAttributes.ReparsePoint) == 0 && d.FullName != kalan && d.CreationTimeUtc < DateTime.UtcNow.AddHours(-3)) try { d.Delete(true); } catch { } } catch { }
        }
    }
}
