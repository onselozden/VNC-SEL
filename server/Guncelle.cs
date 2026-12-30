using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
#if !NET35
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Threading;
#endif

namespace VncSel
{
    static class SurumBak
    {
        public static Version Coz(string s) { try { var v = new Version((s ?? "").Trim()); return new Version(v.Major, v.Minor); } catch (Exception) { return null; } }
        public static Version Dosya(string f) { try { if (!File.Exists(f)) return null; var v = FileVersionInfo.GetVersionInfo(f); return v.FileMajorPart + v.FileMinorPart > 0 ? new Version(v.FileMajorPart, v.FileMinorPart) : null; } catch (Exception) { return null; } }
    }

    // Exe kurulu olmadığı yerden açılınca çıkan pencere. Yönetici onayı düğmeye basınca istenir
    class KurForm : TemelForm
    {
        readonly Label durum;
        public KurForm() : base("VNC-SEL Server", 420, 268, true)
        {
            var t = Tema.Simdi; MinimizeBox = true; var ben = SurumBak.Coz(Surum.No); var k = SurumBak.Dosya(Kurulum.Hedef); bool var_ = File.Exists(Kurulum.Hedef) && Kurulum.ServisVar; int f = !var_ || k == null ? 1 : ben.CompareTo(k); var o = ContentAlignment.MiddleCenter;
            Controls.Add(new PictureBox { Image = Logo.Al(), SizeMode = PictureBoxSizeMode.Zoom, Size = new Size(Ui.O(72), Ui.O(72)), Location = new Point(Ui.O(174), Ui.O(18)) }); Controls.Add(Ui.Yazi("VNC-SEL Server", 14, true, t.Yazi, 0, 96, 420, 30, o));
            durum = Ui.Yazi(!var_ ? "Sürüm " + Surum.No + ", bu bilgisayarda kurulu değil" : f > 0 ? "Kurulu: " + (k == null ? "eski sürüm" : k.ToString()) + "    Yeni: " + Surum.No : f == 0 ? "Sürüm " + Surum.No + " kurulu" : "Kurulu sürüm daha yeni: " + k + "    Bu dosya: " + Surum.No, 10, false, t.Soluk, 10, 126, 400, 24, o); Controls.Add(durum);
            if (var_ && f != 0 && !string.IsNullOrEmpty(Kayit.Al(@"\Durum", "Bagli") as string)) Controls.Add(Ui.Yazi("Bağlı olan var. Kurulurken bağlantı kısa süre kesilir.", 9, false, t.Hata, 10, 150, 400, 22, o));
            var ana = Ui.Buton(!var_ ? "Kur" : f > 0 ? "Güncelle" : "Aç", 110, 176, 200, 40); if (var_ && f <= 0) ana.Click += (s, e) => Ac(""); else ana.Click += (s, e) => Kur(); Controls.Add(ana); AcceptButton = ana;
            if (!var_) return; var iki = Ui.Buton(f > 0 ? "Aç" : f == 0 ? "Yeniden kur" : "Bu sürümü kur", 110, 224, 116, 30, false); if (f > 0) iki.Click += (s, e) => Ac(""); else iki.Click += (s, e) => Kur(); Controls.Add(iki);
            var kal = Ui.Buton("Kaldır", 234, 224, 76, 30, false); kal.Click += (s, e) => Ac("--kaldir"); Controls.Add(kal);
        }
        void Ac(string arg) { try { Process.Start(new ProcessStartInfo(Kurulum.Hedef, arg) { UseShellExecute = true }); Close(); } catch (Exception e) { Mesaj.Hata(e.Message); } }
        void Kur()
        {
            foreach (Control c in Controls) if (c is Button) c.Enabled = false; var eski = durum.Text; durum.Text = "Kuruluyor..."; Refresh(); int r = Program.Yukselt("--kur", false); if (r == 0) { Ac(""); return; }
            foreach (Control c in Controls) if (c is Button) c.Enabled = true; durum.Text = r == 1 ? eski : "Kurulamadı"; Activate();
        }
    }

#if !NET35
    // Durum ekranı açılınca yeni sürüme bakar; varsa altta Güncelle düğmesi çıkar. Windows 7 sürümünde yoktur (.NET 3.5 GitHub'a bağlanamaz)
    static class Guncelleme
    {
        const string Kok = "https://onselozden.github.io/indir/vnc-sel/", Zip = "VNC-SEL.zip"; // surum.txt: 1. satır sürüm, 2. satır zip'in SHA-256'sı
        public static string Yeni; static string ozet; public static bool Suruyor;
        static WebClient Istemci() { try { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | (SecurityProtocolType)12288; } catch (Exception) { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; } var w = new WebClient(); w.Headers[HttpRequestHeader.UserAgent] = "VNC-SEL Server/" + Surum.No; w.CachePolicy = new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore); try { if (w.Proxy != null) w.Proxy.Credentials = CredentialCache.DefaultCredentials; } catch (Exception) { } return w; }
        public static string Neden(Exception e)
        {
            var w = e as WebException; if (w == null) return e.Message; var h = w.Response as HttpWebResponse; if (h != null) return "GitHub yanıtı: " + (int)h.StatusCode;
            switch (w.Status) { case WebExceptionStatus.NameResolutionFailure: return "İnternet yok ya da DNS adresi bulamıyor."; case WebExceptionStatus.TrustFailure: case WebExceptionStatus.SecureChannelFailure: return "Güvenli bağlantı kurulamadı. Bilgisayarın saatini ve antivirüsün HTTPS taramasını kontrol et."; case WebExceptionStatus.Timeout: return "Bağlantı zaman aşımına uğradı."; }
            return "Bağlantı kurulamadı: " + (w.InnerException ?? w).Message;
        }
        static string SurumOku() { for (int i = 0; ; i++) try { using (var w = Istemci()) return w.DownloadString(Kok + "surum.txt?t=" + DateTime.UtcNow.Ticks); } catch (WebException) { if (i >= 2) throw; Thread.Sleep(1500); } }
        public static bool Bak()
        {
            var s = SurumOku().Split('\n'); var v = SurumBak.Coz(s[0]); var o = s.Length > 1 ? s[1].Trim().ToLowerInvariant() : "";
            if (v == null || o.Length != 64) throw new IOException("Sürüm bilgisi okunamadı."); if (v.CompareTo(SurumBak.Coz(Surum.No)) <= 0) return false; ozet = o; Yeni = v.ToString(); return true;
        }
        // Ayrı iş parçacığında indirir. bitti(null): kurulum başladı ya da yönetici onayı verilmedi, bitti(yazı): hata
        public static void Uygula(Action<string> yaz, Action<string> bitti)
        {
            Suruyor = true; new Thread(() =>
            {
                string hata = null; try
                {
                    byte[] b; using (var w = Istemci()) b = w.DownloadData(Kok + Zip + "?s=" + ozet.Substring(0, 12)); yaz("Kuruluyor..."); var x = Hazirla(b);
                    try { using (var p = Process.Start(new ProcessStartInfo(x, "--guncelle") { UseShellExecute = true, Verb = "runas" })) p.WaitForExit(); } catch (System.ComponentModel.Win32Exception) { }
                }
                catch (Exception e) { hata = Neden(e); try { Bak(); } catch (Exception) { } }
                Suruyor = false; bitti(hata);
            }) { IsBackground = true }.Start();
        }
        // Özeti tutmayan ya da daha yeni olmayan dosya çalıştırılmaz
        static string Hazirla(byte[] b)
        {
            string o; using (var h = SHA256.Create()) o = BitConverter.ToString(h.ComputeHash(b)).Replace("-", "").ToLowerInvariant(); if (o != ozet) throw new IOException("İnen dosya doğrulanamadı.");
            var g = Path.Combine(Path.GetTempPath(), "VNC-SEL-Server-guncelle"); if (Directory.Exists(g)) Directory.Delete(g, true); Directory.CreateDirectory(g); var y = Path.Combine(g, Kurulum.Exe);
            using (var z = new ZipArchive(new MemoryStream(b), ZipArchiveMode.Read)) { ZipArchiveEntry d = null; foreach (var x in z.Entries) if (string.Equals(x.Name, Kurulum.Exe, StringComparison.OrdinalIgnoreCase)) d = x; if (d == null) throw new IOException("Zip içinde " + Kurulum.Exe + " yok."); using (var i = d.Open()) using (var c = File.Create(y)) i.CopyTo(c); }
            var v = SurumBak.Dosya(y); if (v == null || v.CompareTo(SurumBak.Coz(Surum.No)) <= 0) throw new IOException("İnen sürüm daha yeni değil."); return y;
        }
    }
#endif
}
