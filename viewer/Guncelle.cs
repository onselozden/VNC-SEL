using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace VncSel
{
    // Kurulum, kaldırma ve kendini güncelleme. Programa özel olan yalnızca bu sabitler.
    static class Kurulum
    {
        public const string Ad = "VNC-SEL Viewer", Exe = "VNC-SEL-Viewer.exe", KisaYol = "VNC-SEL Viewer.lnk", Klasoru = "VNC-SEL Viewer", KaldirK = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\VNC-SEL-Viewer";
        public static string Klasor { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", Klasoru); } }
        public static string Hedef { get { return Path.Combine(Klasor, Exe); } }
        public static string Ben { get { return Process.GetCurrentProcess().MainModule.FileName; } }
        static string[] Kisayollar { get { return new[] { Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), KisaYol), Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), KisaYol) }; } }
        public static Version Coz(string s) { Version v; return Version.TryParse((s ?? "").Trim(), out v) ? new Version(v.Major, v.Minor) : null; }
        public static Version DosyaSurumu(string f) { try { if (!File.Exists(f)) return null; var v = FileVersionInfo.GetVersionInfo(f); return v.FileMajorPart + v.FileMinorPart > 0 ? new Version(v.FileMajorPart, v.FileMinorPart) : null; } catch (Exception) { return null; } }

        [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint h, bool m, int id);
        [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern bool QueryFullProcessImageNameW(IntPtr h, int f, System.Text.StringBuilder s, ref int n);
        static string Yolu(int id) { var h = OpenProcess(0x1000, false, id); if (h == IntPtr.Zero) return ""; try { int n = 1024; var s = new System.Text.StringBuilder(n); return QueryFullProcessImageNameW(h, 0, s, ref n) ? s.ToString() : ""; } finally { CloseHandle(h); } }
        static Process[] Calisanlar()
        {
            var l = new System.Collections.Generic.List<Process>(); int ben = Process.GetCurrentProcess().Id;
            foreach (var p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(Exe))) if (p.Id != ben && string.Equals(Yolu(p.Id), Hedef, StringComparison.OrdinalIgnoreCase)) l.Add(p);
            return l.ToArray();
        }
        public static bool Acik { get { return Calisanlar().Length > 0; } }
        static void Kapat() { foreach (var p in Calisanlar()) try { if (!p.WaitForExit(200)) { p.CloseMainWindow(); if (!p.WaitForExit(5000)) p.Kill(); p.WaitForExit(3000); } } catch (Exception) { } }

        // Kopyalar, kısayolları ve Program Ekle/Kaldır kaydını yazar. Ayarlara ve listeye dokunmaz.
        public static void Kur()
        {
            var ben = Ben; Program.KurmadanOnce(Path.GetDirectoryName(ben)); Kapat(); Directory.CreateDirectory(Klasor); bool ilk = !File.Exists(Hedef);
            for (int i = 0; ; i++) try { File.Copy(ben, Hedef, true); break; } catch (Exception e) { if (i >= 20 || !(e is IOException || e is UnauthorizedAccessException)) throw; Thread.Sleep(250); } // kapanan program dosyayı biraz geç bırakabilir
            var l = Kisayollar; for (int i = 0; i < l.Length; i++) if (ilk || i > 0 || File.Exists(l[i])) Kisayol.Yap(l[i], Hedef); // masaüstünden silinen kısayol güncellemede geri gelmez
            using (var k = Registry.CurrentUser.CreateSubKey(KaldirK)) { k.SetValue("DisplayName", Ad); k.SetValue("DisplayVersion", Surum.No); k.SetValue("Publisher", "Önsel Özden"); k.SetValue("DisplayIcon", Hedef); k.SetValue("UninstallString", "\"" + Hedef + "\" --kaldir"); k.SetValue("NoModify", 1); k.SetValue("NoRepair", 1); }
            Program.KurduktanSonra();
        }
        public static void Ac() { Process.Start(new ProcessStartInfo(Hedef) { UseShellExecute = false }); }
        public static void Kaldir()
        {
            if (!Mesaj.Sor(Ad + " kaldırılsın mı?")) return; Kapat(); foreach (var l in Kisayollar) try { File.Delete(l); } catch (Exception) { }
            try { Registry.CurrentUser.DeleteSubKeyTree(KaldirK, false); } catch (Exception) { }
            try { if (string.Equals(Ben, Hedef, StringComparison.OrdinalIgnoreCase)) File.Move(Hedef, Path.Combine(Path.GetTempPath(), Klasoru + "-" + DateTime.Now.Ticks + ".tmp")); Directory.Delete(Klasor, true); } catch (Exception e) { Program.HataYaz(e); }
            Mesaj.Bilgi("Kaldırıldı.");
        }
        // true: iş bitti, program açılmasın
        public static bool Basla(string[] a)
        {
            var komut = a.Length > 0 ? a[0] : ""; if (komut == "--kaldir") { Kaldir(); return true; }
            if (string.Equals(Ben, Hedef, StringComparison.OrdinalIgnoreCase)) { Guncelleme.Temizle(); return false; }
            if (komut == "--guncelle")
            {
                try { Kur(); Ac(); } catch (Exception e) { Program.HataYaz(e); Mesaj.Hata("Güncellenemedi:\n" + e.Message); if (File.Exists(Hedef)) try { Ac(); } catch (Exception) { } }
                return true;
            }
            // kurulu değilse ya da eskiyse sormadan kurar ve açar; Viewer açıkken bağlantılar kopacağı için pencere çıkar
            var k = DosyaSurumu(Hedef); if (!File.Exists(Hedef) || ((k == null || k.CompareTo(Coz(Surum.No)) < 0) && !Acik))
            {
                try { Kur(); Ac(); } catch (Exception e) { Program.HataYaz(e); Mesaj.Hata("Kurulamadı:\n" + e.Message); }
                return true;
            }
            Application.Run(new KurForm()); return true;
        }
    }

    // Exe kurulu olmadığı yerden açılınca çıkan pencere
    class KurForm : TemelForm
    {
        readonly Label durum;
        public KurForm() : base(Kurulum.Ad, 420, 268, true)
        {
            var t = Tema.Simdi; MinimizeBox = true; var ben = Kurulum.Coz(Surum.No); var k = Kurulum.DosyaSurumu(Kurulum.Hedef); bool var_ = File.Exists(Kurulum.Hedef); int f = !var_ ? 1 : k == null ? 1 : ben.CompareTo(k); var o = ContentAlignment.MiddleCenter;
            Controls.Add(new PictureBox { Image = Logo.Al(), SizeMode = PictureBoxSizeMode.Zoom, Size = new Size(Ui.O(72), Ui.O(72)), Location = new Point(Ui.O(174), Ui.O(18)) });
            Controls.Add(Ui.Yazi(Kurulum.Ad, 14, true, t.Yazi, 0, 96, 420, 30, o));
            durum = Ui.Yazi(!var_ ? "Sürüm " + Surum.No + ", bu bilgisayarda kurulu değil" : f > 0 ? "Kurulu: " + (k == null ? "eski sürüm" : k.ToString()) + "    Yeni: " + Surum.No : f == 0 ? "Sürüm " + Surum.No + " kurulu" : "Kurulu sürüm daha yeni: " + k + "    Bu dosya: " + Surum.No, 10, false, t.Soluk, 10, 126, 400, 24, o); Controls.Add(durum);
            if (var_ && Kurulum.Acik && f != 0) Controls.Add(Ui.Yazi("Program açık. Kurulurken kapanır, açık bağlantılar kesilir.", 9, false, t.Hata, 10, 150, 400, 22, o));
            var ana = Ui.Buton(!var_ ? "Kur" : f > 0 ? "Güncelle" : "Aç", 110, 176, 200, 40); if (var_ && f <= 0) ana.Click += (s, e) => { try { Kurulum.Ac(); Close(); } catch (Exception x) { Mesaj.Hata(x.Message); } }; else ana.Click += (s, e) => Kur(); Controls.Add(ana); AcceptButton = ana;
            if (!var_) return; var iki = Ui.Buton(f > 0 ? "Aç" : f == 0 ? "Yeniden kur" : "Bu sürümü kur", 110, 224, 116, 30, false); if (f > 0) iki.Click += (s, e) => { try { Kurulum.Ac(); Close(); } catch (Exception x) { Mesaj.Hata(x.Message); } }; else iki.Click += (s, e) => Kur(); Controls.Add(iki);
            var kal = Ui.Buton("Kaldır", 234, 224, 76, 30, false); kal.Click += (s, e) => { Kurulum.Kaldir(); if (!File.Exists(Kurulum.Hedef)) Close(); }; Controls.Add(kal);
        }
        void Kur()
        {
            foreach (Control c in Controls) if (c is Button) c.Enabled = false; durum.Text = "Kuruluyor..."; Refresh();
            try { Kurulum.Kur(); Kurulum.Ac(); Close(); }
            catch (Exception e) { Program.HataYaz(e); Mesaj.Hata("Kurulamadı:\n" + e.Message); foreach (Control c in Controls) if (c is Button) c.Enabled = true; durum.Text = "Kurulamadı"; }
        }
    }

    // Yeni sürümü kendisi arar, bulunca pencerenin altında Güncelle düğmesi çıkar
    static class Guncelleme
    {
        const string Kok = "https://onselozden.github.io/indir/vnc-sel/", Zip = "VNC-SEL.zip"; // surum.txt: 1. satır sürüm, 2. satır zip'in SHA-256'sı
        static string Gecici { get { return Path.Combine(Path.GetTempPath(), Kurulum.Klasoru + "-guncelle"); } }
        public static string Yeni; static string ozet; static bool suruyor; static Form form; static Control liste; static Func<int> bagli; static Action kapat; static Label yazi; static YuvarlakButon dugme;
        public static void Temizle() { new Thread(() => { Thread.Sleep(4000); try { if (Directory.Exists(Gecici)) Directory.Delete(Gecici, true); } catch (Exception) { } }) { IsBackground = true }.Start(); }
        static WebClient Istemci() { try { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | (SecurityProtocolType)12288; } catch (Exception) { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; } var w = new WebClient(); w.Headers[HttpRequestHeader.UserAgent] = Kurulum.Klasoru + "/" + Surum.No; w.CachePolicy = new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore); try { if (w.Proxy != null) w.Proxy.Credentials = CredentialCache.DefaultCredentials; } catch (Exception) { } return w; }
        public static string Neden(Exception e)
        {
            var w = e as WebException; if (w == null) return e.Message; var h = w.Response as HttpWebResponse; if (h != null) return "GitHub yanıtı: " + (int)h.StatusCode;
            switch (w.Status) { case WebExceptionStatus.NameResolutionFailure: return "İnternet yok ya da DNS adresi bulamıyor."; case WebExceptionStatus.TrustFailure: case WebExceptionStatus.SecureChannelFailure: return "Güvenli bağlantı kurulamadı. Bilgisayarın saatini ve antivirüsün HTTPS taramasını kontrol et."; case WebExceptionStatus.Timeout: return "Bağlantı zaman aşımına uğradı."; }
            return "Bağlantı kurulamadı: " + (w.InnerException ?? w).Message;
        }
        static string SurumOku() { for (int i = 0; ; i++) try { using (var w = Istemci()) return w.DownloadString(Kok + "surum.txt?t=" + DateTime.UtcNow.Ticks); } catch (WebException) { if (i >= 2) throw; Thread.Sleep(1500); } }
        static bool Bak()
        {
            var s = SurumOku().Split('\n'); var v = Kurulum.Coz(s[0]); var o = s.Length > 1 ? s[1].Trim().ToLowerInvariant() : "";
            if (v == null || o.Length != 64) throw new IOException("Sürüm bilgisi okunamadı."); if (v.CompareTo(Kurulum.Coz(Surum.No)) <= 0) return false; ozet = o; Yeni = v.ToString(); return true;
        }
        static void Arayuzde(Action a) { try { form.BeginInvoke(a); } catch (InvalidOperationException) { } }
        // Açılışta ve açık kaldıkça 6 saatte bir bakar; internet yoksa sessiz kalır
        public static void Baslat(Form f, Func<int> bagliSayisi, Action kapatici)
        {
            form = f; bagli = bagliSayisi; kapat = kapatici; new Thread(() => { Thread.Sleep(1500); for (;;) { try { if (!suruyor && Bak()) Arayuzde(() => Cubuk(liste)); } catch (Exception) { } Thread.Sleep(6 * 3600 * 1000); } }) { IsBackground = true }.Start();
        }
        public static void ElleBak()
        {
            if (suruyor) return; new Thread(() => { try { bool v = Bak(); Arayuzde(() => { if (v) { Cubuk(liste); Uygula(); } else Mesaj.Bilgi("Güncelleme yok. En yeni sürümü kullanıyorsun: " + Surum.No); }); } catch (Exception e) { Program.HataYaz(e); var n = Neden(e); Arayuzde(() => Mesaj.Hata("Güncellemeye bakılamadı.\n\n" + n)); } }) { IsBackground = true }.Start();
        }
        // Listenin altına güncelleme çubuğunu koyar; pencere yeniden kurulunca da çağrılır
        public static void Cubuk(Control l)
        {
            liste = l; if (Yeni == null || l == null || l.IsDisposed) return; var ff = l.FindForm(); if (ff == null) return; if (ff.WindowState == FormWindowState.Minimized) { EventHandler h = null; h = (x, y) => { if (ff.WindowState == FormWindowState.Minimized) return; ff.Resize -= h; ff.BeginInvoke((Action)(() => Cubuk(liste))); }; ff.Resize += h; return; } if (yazi != null && !yazi.IsDisposed && yazi.FindForm() == ff) { if (!suruyor) yazi.Text = "Yeni sürüm var: " + Yeni; return; }
            var t = Tema.Simdi; var f = ff; int en = (int)(f.ClientSize.Width / Ui.S) - 36, ust = (int)(f.ClientSize.Height / Ui.S) - 62; l.Height -= Ui.O(58); var k = new KartPanel(18, ust, en, 50) { Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right };
            yazi = Ui.Yazi(suruyor ? "İndiriliyor..." : "Yeni sürüm var: " + Yeni, 10, true, t.Yazi, 16, 8, en - 150, 34); yazi.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right; k.Controls.Add(yazi);
            dugme = Ui.Buton("Güncelle", en - 118, 8, 108, 34); dugme.Anchor = AnchorStyles.Top | AnchorStyles.Right; dugme.Enabled = !suruyor; dugme.Click += (s, e) => Uygula(); k.Controls.Add(dugme); f.Controls.Add(k); k.BringToFront();
        }
        static void Yaz(string s) { if (yazi != null && !yazi.IsDisposed) yazi.Text = s; }
        static void Uygula()
        {
            if (suruyor || Yeni == null) return; if (bagli() > 0 && !Mesaj.Sor("Açık bağlantılar kapanacak. Güncellensin mi?")) return;
            suruyor = true; dugme.Enabled = false; Yaz("İndiriliyor..."); var w = Istemci(); int son = -1;
            w.DownloadProgressChanged += (s, e) => { int y = e.ProgressPercentage; if (y != son) { son = y; Arayuzde(() => { if (suruyor) Yaz("İndiriliyor... %" + y); }); } };
            w.DownloadDataCompleted += (s, e) => Arayuzde(() => { w.Dispose(); try { if (e.Error != null) throw e.Error; Yaz("Kuruluyor..."); var x = Hazirla(e.Result); Process.Start(new ProcessStartInfo(x, "--guncelle") { UseShellExecute = false }); kapat(); } catch (Exception h) { Program.HataYaz(h); suruyor = false; dugme.Enabled = true; Yaz("Yeni sürüm var: " + Yeni); ThreadPool.QueueUserWorkItem(q => { try { Bak(); } catch (Exception) { } }); Mesaj.Hata("Güncellenemedi, biraz sonra yeniden dene:\n" + Neden(h)); } });
            w.DownloadDataAsync(new Uri(Kok + Zip + "?s=" + ozet.Substring(0, 12)));
        }
        // Özeti tutmayan ya da daha yeni olmayan dosya çalıştırılmaz
        static string Hazirla(byte[] b)
        {
            string o; using (var h = SHA256.Create()) o = BitConverter.ToString(h.ComputeHash(b)).Replace("-", "").ToLowerInvariant(); if (o != ozet) throw new IOException("İnen dosya doğrulanamadı.");
            if (Directory.Exists(Gecici)) Directory.Delete(Gecici, true); Directory.CreateDirectory(Gecici); var y = Path.Combine(Gecici, Kurulum.Exe);
            using (var z = new ZipArchive(new MemoryStream(b), ZipArchiveMode.Read)) { ZipArchiveEntry g = null; foreach (var x in z.Entries) if (string.Equals(x.Name, Kurulum.Exe, StringComparison.OrdinalIgnoreCase)) g = x; if (g == null) throw new IOException("Zip içinde " + Kurulum.Exe + " yok."); using (var i = g.Open()) using (var c = File.Create(y)) i.CopyTo(c); }
            var v = Kurulum.DosyaSurumu(y); if (v == null || v.CompareTo(Kurulum.Coz(Surum.No)) <= 0) throw new IOException("İnen sürüm daha yeni değil."); return y;
        }
    }
}
