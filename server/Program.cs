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
            if (!Yonetici) return Yukselt(e, kurulu);
            try
            {
                if (e == "--kaldir") { if (!ParolaSor()) return 1; if (!Mesaj.Sor("VNC-SEL Server bu bilgisayardan kaldırılsın mı?")) return 1; Kurulum.Sok(); Mesaj.Bilgi("Kaldırıldı."); return 0; }
                if (!kurulu || !Kurulum.ServisVar) { Kurulum.Kur(); return 0; } // sessiz kurulum / güncelleme
                if (ParolaSor()) Application.Run(new AyarForm()); return 0;
            }
            catch (Exception x) { Gunluk.Yaz("HATA " + x); Mesaj.Hata("İşlem tamamlanamadı:\n" + x.Message); return 2; }
        }

        static int Yukselt(string arg, bool kurulu)
        {
            var yol = Ben; string gecici = null;
            if (!kurulu)
            {   // ağ sürücüsünden (Z: gibi) çalıştırılırsa yönetici oturumu o sürücüyü göremez: önce geçici klasöre al
                try { gecici = Path.Combine(Path.GetTempPath(), "VNC-SEL-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(gecici); yol = Path.Combine(gecici, Kurulum.Exe); File.Copy(Ben, yol, true); var p = Path.Combine(Path.GetDirectoryName(Ben), "parola.txt"); if (File.Exists(p)) File.Copy(p, Path.Combine(gecici, "parola.txt"), true); } catch { yol = Ben; }
            }
            try { using (var p = Process.Start(new ProcessStartInfo(yol, arg) { UseShellExecute = true, Verb = "runas" })) { if (kurulu) return 0; p.WaitForExit(); return p.ExitCode; } }
            catch (System.ComponentModel.Win32Exception) { return 1; }
            finally { if (gecici != null) try { Directory.Delete(gecici, true); } catch { } }
        }
        static bool ParolaSor()
        {
            for (int i = 0; i < 5; i++) using (var f = new ParolaForm("VNC-SEL Server", i == 0 ? "Ayarlar için parola" : "Parola yanlış, tekrar dene", false)) { if (f.ShowDialog() != DialogResult.OK) return false; if (Kayit.ParolaDogru(f.K.Text)) { return true; } Thread.Sleep(600); }
            return false;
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
            n.Icon = Logo.Ikon(); var m = new ContextMenuStrip(); m.Items.Add("Ayarlar", null, (s, e) => Ac()); m.Items.Add("Hakkında", null, (s, e) => { using (var f = new HakkindaForm("VNC-SEL Server") { StartPosition = FormStartPosition.CenterScreen }) f.ShowDialog(); }); MenuRenk.Boya(m);
            n.ContextMenuStrip = m; n.DoubleClick += (s, e) => Ac(); n.Visible = true; t.Tick += (s, e) => Bak(); t.Start(); Bak();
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

    class AyarForm : TemelForm
    {
        readonly System.Windows.Forms.Timer z = new System.Windows.Forms.Timer { Interval = 1500 }; Label durum;
        public AyarForm() : base("VNC-SEL Server", 460, 436, true) { MinimizeBox = true; Kur(); z.Tick += (s, e) => Durum(); z.Start(); }
        void Durum() { var b = Kayit.Al(@"\Durum", "Bagli") as string ?? ""; durum.Text = b == "" ? "● Çalışıyor, bağlantı bekliyor" : "● Bağlı: " + b; }
        void Kur()
        {
            SuspendLayout(); while (Controls.Count > 0) Controls[0].Dispose(); var t = Tema.Simdi; BackColor = t.Zemin;
            Controls.Add(new PictureBox { Image = Logo.Al(), SizeMode = PictureBoxSizeMode.Zoom, Size = new Size(Ui.O(48), Ui.O(48)), Location = new Point(Ui.O(20), Ui.O(42)) });
            Controls.Add(Ui.Yazi(Environment.MachineName, 14, true, t.Yazi, 80, 40, 360, 28)); Controls.Add(Ui.Yazi("IP: " + Program.IpListe() + "   Port: " + (Kayit.Al(@"\Durum", "Port") ?? "5900"), 9.5f, false, t.Soluk, 80, 68, 360, 22));
            durum = Ui.Yazi("", 9.5f, true, t.Basari, 20, 100, 420, 24); Controls.Add(durum); Durum();
            var p = new KartPanel(20, 132, 420, 148); p.Controls.Add(Ui.Yazi("Parolayı değiştir", 10.5f, true, t.Yazi, 16, 10, 300, 24)); var a = new Kutu(16, 42, 188, 36, true, "Yeni parola"); var b = new Kutu(216, 42, 188, 36, true, "Yeni parola (tekrar)"); p.Controls.Add(a); p.Controls.Add(b);
            var kay = Ui.Buton("Parolayı Kaydet", 16, 94, 140, 36); p.Controls.Add(kay); Controls.Add(p);
            var o = new KartPanel(20, 292, 420, 68); var si = new Anahtar { Acik = !"0".Equals(Kayit.Al("", "Simge") as string), Location = new Point(Ui.O(364), Ui.O(22)) };
            o.Controls.Add(Ui.Yazi("Saatin yanında simge göster", 10, true, t.Yazi, 16, 10, 330, 22)); o.Controls.Add(Ui.Yazi("Bağlanan olunca haber verir.", 9, false, t.Soluk, 16, 32, 330, 20)); o.Controls.Add(si); Controls.Add(o);
            var son = Ui.Buton("Programı Kaldır", 20, 378, 140, 36, false); Controls.Add(son); var kap = Ui.Buton("Kapat", 330, 378, 110, 36); Controls.Add(kap); kap.Click += (s, e) => Close();
            kay.Click += (s, e) => { if (a.Text == "") { Mesaj.Hata("Yeni parolayı yaz."); return; } if (a.Text != b.Text) { Mesaj.Hata("Parolalar aynı değil."); return; } Kayit.ParolaKoy(a.Text); a.Text = b.Text = ""; Mesaj.Bilgi("Parola değişti."); };
            si.Degisti += (s, e) => { Kayit.Koy("", "Simge", si.Acik ? "1" : "0"); if (si.Acik) Mesaj.Bilgi("Simge bir sonraki oturum açılışında görünür."); };
            son.Click += (s, e) => { if (!Mesaj.Sor("VNC-SEL Server bu bilgisayardan kaldırılsın mı?")) return; Kurulum.Sok(); Mesaj.Bilgi("Kaldırıldı."); Close(); };
            var m = UstMenu.Yap(this, "VNC-SEL Server", Kur); Controls.Add(m); MainMenuStrip = m; ResumeLayout();
        }
    }
}
