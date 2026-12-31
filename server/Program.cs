using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Security.Principal;
using System.ServiceProcess;
using System.Threading;
using System.Windows.Forms;

namespace VncSel
{
    static class Program
    {
        static bool Yonetici { get { using (var k = WindowsIdentity.GetCurrent()) return new WindowsPrincipal(k).IsInRole(WindowsBuiltInRole.Administrator); } }
        static string Ben { get { return Process.GetCurrentProcess().MainModule.FileName; } }

        [STAThread]
        static int Main(string[] a)
        {
            string e = a.Length > 0 ? a[0].ToLowerInvariant() : "";
            if (e == "--servis") { ServiceBase.Run(new VncServis()); return 0; }
            if (e == "--ajan") { Ajan.Calis(); return 0; }
            Ui.Baslat();
            if (e == "--simge") { bool y; using (new Mutex(true, @"Local\VNCSEL_Simge", out y)) if (y) Application.Run(new Simge()); return 0; }
            bool kurulu = string.Equals(Ben, Kurulum.Hedef, StringComparison.OrdinalIgnoreCase);
            try
            {
                if (e == "--kaldir") { if (!Yonetici) return Yukselt(e, kurulu); if (!Mesaj.Sor("VNC-SEL Server bu bilgisayardan kaldırılsın mı?")) return 1; Kurulum.Sok(); Mesaj.Bilgi("Kaldırıldı."); return 0; }
                if (e == "--key")
                {
                    if (!Yonetici) return Yukselt(e, kurulu); var nk = Ozel.KSor(null, "Yeni key (en az 12 karakter). Viewer'a da aynısını yaz.", "Key boş. Program keysiz çalışacak, aynı ağda VNC-SEL Viewer'ı olan herkes bağlanabilir. Emin misiniz?"); if (nk == null) return 1;
                    Kayit.Koy("", "Acik", nk == "" ? null : Kripto.Acik(Ozel.AnahtarUs(nk))); Mesaj.Bilgi(nk == "" ? "Program artık keysiz." : "Key değişti. Viewer'da da aynı keyi yaz."); return 0;
                }
                if (kurulu && Kurulum.ServisVar) { Application.Run(new DurumForm()); return 0; } // şifre ve yönetici onayı gerekmez
                if (!kurulu && e != "--kur" && e != "--guncelle") { if (KurForm.Gerek) { Application.Run(new KurForm()); return 0; } e = "--kur"; } // kurulu değilse ya da eskiyse çift tıklayınca sormadan kurar
                if (!Yonetici) return Yukselt(e, kurulu);
                if (!kurulu && Ozel.KOku(Path.GetDirectoryName(Ben)) == null && Kayit.Al("", "Acik") == null && !Kurulum.ServisVar && !Mesaj.Sor("k.txt boş ya da programın yanında değil. Program keysiz kurulacak, emin misiniz?\n\nKeysiz kurulursa aynı ağda VNC-SEL Viewer'ı olan herkes bu bilgisayara bağlanabilir.\n\nKendi keyini kullanmak için Hayır'a bas. Zip'i bir klasöre çıkar, k.txt'nin içine keyini yaz ve oradan kur.")) return 1;
                Kurulum.Kur(); if (e == "--guncelle") Mesaj.Bilgi("VNC-SEL Server " + Surum.No + " sürümüne güncellendi."); return 0; // --kur: penceresiz kurulum
            }
            catch (Exception x) { Gunluk.Yaz("HATA " + x); Mesaj.Hata("İşlem tamamlanamadı:\n" + x.Message); return 2; }
        }

        public static int Yukselt(string arg, bool kurulu)
        {
            var yol = Ben; string gecici = null;
            if (!kurulu)
            {   // ağ sürücüsünden (Z: gibi) çalıştırılırsa yönetici oturumu o sürücüyü göremez: önce geçici klasöre al
                try { gecici = Path.Combine(Path.GetTempPath(), "VNC-SEL-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(gecici); yol = Path.Combine(gecici, Kurulum.Exe); File.Copy(Ben, yol, true); var kd = Path.Combine(Path.GetDirectoryName(Ben), Ozel.KAd); if (File.Exists(kd)) File.Copy(kd, Path.Combine(gecici, Ozel.KAd), true); } catch { yol = Ben; }
            }
            try { using (var p = Process.Start(new ProcessStartInfo(yol, arg) { UseShellExecute = true, Verb = "runas" })) { if (kurulu) return 0; p.WaitForExit(); return p.ExitCode; } }
            catch (System.ComponentModel.Win32Exception) { return 1; }
            finally { if (gecici != null) try { Directory.Delete(gecici, true); } catch { } }
        }
        public static string IpListe()
        {
            var l = new List<string>(); try { foreach (var n in NetworkInterface.GetAllNetworkInterfaces()) if (n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback) foreach (var u in n.GetIPProperties().UnicastAddresses) if (u.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && Agda.Icte(u.Address)) l.Add(u.Address.ToString()); } catch { } return string.Join(", ", l.ToArray());
        }
    }

    class Simge : ApplicationContext
    {
        readonly NotifyIcon n = new NotifyIcon(); readonly System.Windows.Forms.Timer t = new System.Windows.Forms.Timer { Interval = 1500 }; string son = "";
        public Simge()
        {
            n.Icon = Logo.Ikon(); var m = new ContextMenuStrip(); var kes = m.Items.Add("Bağlantıyı kes", null, (s, e) => Ajan.Kes()); m.Opening += (s, e) => kes.Enabled = !string.IsNullOrEmpty(Kayit.Al(@"\Durum", "Bagli") as string); m.Items.Add("Aç", null, (s, e) => Ac()); m.Items.Add("Hakkında", null, (s, e) => { using (var f = new HakkindaForm("VNC-SEL Server") { StartPosition = FormStartPosition.CenterScreen }) f.ShowDialog(); }); MenuRenk.Boya(m);
            n.ContextMenuStrip = m; n.DoubleClick += (s, e) => Ac(); n.Visible = true; PanoKopru.Baslat(); t.Tick += (s, e) => Bak(); t.Start(); Bak();
            if (Ayar.Oku("IlkBildirim", "") != Surum.No) { Ayar.Yaz("IlkBildirim", Surum.No); n.ShowBalloonTip(6000, "VNC-SEL Server kuruldu", Environment.MachineName + "\n" + Program.IpListe(), ToolTipIcon.Info); }
        }
        static void Ac() { try { Process.Start(new ProcessStartInfo(Process.GetCurrentProcess().MainModule.FileName) { UseShellExecute = true }); } catch { } }
        void Bak()
        {
            if ("0".Equals(Kayit.Al("", "Simge") as string)) { n.Visible = false; t.Stop(); ExitThread(); return; }
            var b = Kayit.Al(@"\Durum", "Bagli") as string ?? ""; var y = "VNC-SEL Server\n" + (b == "" ? Program.IpListe() : "Bağlı: " + b); if (y.Length > 62) y = y.Substring(0, 62); if (n.Text != y) n.Text = y;
            if (b != son) { if (b != "") n.ShowBalloonTip(4000, "Uzak bağlantı", b + " bu bilgisayara bağlandı", ToolTipIcon.Info); son = b; }
        }
        protected override void ExitThreadCore() { n.Visible = false; base.ExitThreadCore(); }
    }

    // Çift tıklayınca açılan durum ekranı. Değiştirilebilen bir ayar yoktur.
    class DurumForm : TemelForm
    {
        readonly System.Windows.Forms.Timer z = new System.Windows.Forms.Timer { Interval = 1500 }; Label durum, bagli, ip;
        public DurumForm() : base("VNC-SEL Server", 440, 330, true)
        {
            MinimizeBox = true; Kur(); z.Tick += (s, e) => Yenile(); z.Start();
#if !NET35
            Shown += (s, e) => Ara(false);
#endif
        }
#if !NET35
        Label gYazi; YuvarlakButon gDugme;
        void Arayuzde(Action a) { try { BeginInvoke(a); } catch (InvalidOperationException) { } }
        void Ara(bool elle)
        {
            if (Guncelleme.Suruyor) return; new Thread(() => { try { bool v = Guncelleme.Bak(); Arayuzde(() => { if (v) { if (gYazi == null) Kur(); } else if (elle) Mesaj.Bilgi("Güncelleme yok. En yeni sürümü kullanıyorsun: " + Surum.No); }); } catch (Exception x) { Gunluk.Yaz("Güncelleme: " + x); if (elle) { var n = Guncelleme.Neden(x); Arayuzde(() => Mesaj.Hata("Güncellemeye bakılamadı.\n\n" + n)); } } }) { IsBackground = true }.Start();
        }
        void Cubuk()
        {
            if (Guncelleme.Yeni == null) return; var t = Tema.Simdi; ClientSize = new Size(Ui.O(440), Ui.O(392)); var k = new KartPanel(20, 326, 400, 50); gYazi = Ui.Yazi(Guncelleme.Suruyor ? "İndiriliyor..." : "Yeni sürüm var: " + Guncelleme.Yeni, 10, true, t.Yazi, 16, 8, 250, 34); k.Controls.Add(gYazi);
            gDugme = Ui.Buton("Güncelle", 282, 8, 108, 34); gDugme.Enabled = !Guncelleme.Suruyor; gDugme.Click += (s, e) => Guncelle(); k.Controls.Add(gDugme); Controls.Add(k);
        }
        void Guncelle()
        {
            if (!string.IsNullOrEmpty(Kayit.Al(@"\Durum", "Bagli") as string) && !Mesaj.Sor("Bağlı olan var, bağlantı kısa süre kesilir. Güncellensin mi?")) return; gDugme.Enabled = false; gYazi.Text = "İndiriliyor...";
            Guncelleme.Uygula(s => Arayuzde(() => gYazi.Text = s), h => Arayuzde(() => { gDugme.Enabled = true; gYazi.Text = "Yeni sürüm var: " + Guncelleme.Yeni; if (h != null) Mesaj.Hata("Güncellenemedi, biraz sonra yeniden dene:\n" + h); }));
        }
#endif
        static bool Calisiyor { get { try { using (var s = new ServiceController(VncServis.Ad)) return s.Status == ServiceControllerStatus.Running; } catch { return false; } } }
        void Yenile()
        {
            var t = Tema.Simdi; bool c = Calisiyor; var b = c ? Kayit.Al(@"\Durum", "Bagli") as string ?? "" : ""; durum.Text = c ? "● Çalışıyor" + (Kayit.Al("", "Acik") != null ? "  (kendi keyiyle)" : "  (keysiz)") : "● Servis çalışmıyor"; durum.ForeColor = c ? t.Basari : t.Hata;
            bagli.Text = b == "" ? "Kimse bağlı değil" : b.Replace(", ", "\n"); bagli.ForeColor = b == "" ? t.Soluk : t.Yazi; ip.Text = Program.IpListe().Replace(", ", "\n");
        }
        void Kur()
        {
            SuspendLayout(); while (Controls.Count > 0) Controls[0].Dispose(); var t = Tema.Simdi; BackColor = t.Zemin; var u = ContentAlignment.TopLeft;
            Controls.Add(new PictureBox { Image = Logo.Al(), SizeMode = PictureBoxSizeMode.Zoom, Size = new Size(Ui.O(48), Ui.O(48)), Location = new Point(Ui.O(20), Ui.O(42)) });
            Controls.Add(Ui.Yazi(Environment.MachineName, 14, true, t.Yazi, 80, 40, 340, 28)); durum = Ui.Yazi("", 9.5f, true, t.Basari, 80, 68, 340, 22); Controls.Add(durum);
            var p = new KartPanel(20, 108, 194, 150); p.Controls.Add(Ui.Yazi("IP adresi", 9.5f, false, t.Soluk, 16, 12, 162, 22)); ip = Ui.Yazi("", 11.5f, true, t.Yazi, 16, 38, 170, 102, u); p.Controls.Add(ip); Controls.Add(p);
            var q = new KartPanel(226, 108, 194, 150); q.Controls.Add(Ui.Yazi("Bağlı olanlar", 9.5f, false, t.Soluk, 16, 12, 162, 22)); bagli = Ui.Yazi("", 11.5f, true, t.Yazi, 16, 38, 170, 102, u); q.Controls.Add(bagli); Controls.Add(q);
            var son = Ui.Buton("Kaldır", 20, 274, 104, 38, false); Controls.Add(son); var key = Ui.Buton("Key'i değiştir", 134, 274, 156, 38, false); Controls.Add(key); key.Click += (s, e) => { try { Process.Start(new ProcessStartInfo(Process.GetCurrentProcess().MainModule.FileName, "--key") { UseShellExecute = true, Verb = "runas" }); } catch (System.ComponentModel.Win32Exception) { } }; var kap = Ui.Buton("Kapat", 300, 274, 120, 38); Controls.Add(kap); kap.Click += (s, e) => Close(); Yenile();
            son.Click += (s, e) => { try { Process.Start(new ProcessStartInfo(Process.GetCurrentProcess().MainModule.FileName, "--kaldir") { UseShellExecute = true, Verb = "runas" }); } catch (System.ComponentModel.Win32Exception) { } }; // Windows yönetici onayı ister
            
#if NET35
            var m = UstMenu.Yap(this, "VNC-SEL Server", Kur);
#else
            Cubuk(); var m = UstMenu.Yap(this, "VNC-SEL Server", Kur, new ToolStripMenuItem("Güncelleme ara", null, (s, e) => Ara(true)));
#endif
            Controls.Add(m); MainMenuStrip = m; ResumeLayout();
        }
    }
}
