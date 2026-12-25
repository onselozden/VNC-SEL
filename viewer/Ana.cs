using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace VncSel
{
    class Kayitli
    {
        public string PcAd = "", Takma = "", Ip = "", Kullanici = "", Parola = "", Kimlik = "", Mac = ""; public int Port; public DateTime Goruldu, Son; public bool Kayit, Favori;
        // Kapanan PC süre dolunca listeden kendisi gider; favoriler ve elle yazılan yabancı VNC adresleri kalır
        public DateTime SonGorulme { get { return Goruldu > Son ? Goruldu : Son; } }
        public bool Gorunur { get { return Aktif || Favori || (Kayit && PcAd == "") || (DateTime.UtcNow - SonGorulme).TotalHours < Ayarlar.KalmaSaati; } }
        public bool Aktif { get { return (DateTime.UtcNow - Goruldu).TotalSeconds < 14; } }
        public string Baslik { get { return Takma != "" ? Takma : PcAd != "" ? PcAd : Ip; } }
    }
    static class Gizle
    {
        public static string Kapa(string s) { return s == "" ? "" : Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(s), null, DataProtectionScope.CurrentUser)); }
        public static string Ac(string s) { try { return s == "" ? "" : Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(s), null, DataProtectionScope.CurrentUser)); } catch { return ""; } }
    }
    static class Ayarlar
    {
        public static string StandartParola { get { var p = Gizle.Ac(Ayar.Oku("Standart", "")); return p == "" ? "1" : p; /* özel sürüme geçmemiş eski Server'lar için */ } set { Ayar.Yaz("Standart", Gizle.Kapa(value)); } }
        public static int KalmaSaati = Ayar.Oku("Kalma", "24") == "12" ? 12 : 24; // kapanan PC listede kaç saat dursun
        public static string EkAglar { get { return Ayar.Oku("EkAglar", ""); } set { Ayar.Yaz("EkAglar", value); } }
    }
    static class Liste
    {
        public static readonly List<Kayitli> L = new List<Kayitli>(); public static Action Degisti = () => { }; static string Yol { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "VNC-SEL", "liste.txt"); } }
        public static void Yukle() { try { foreach (var s in File.ReadAllLines(Yol, Encoding.UTF8)) { var p = s.Split('\t'); if (p.Length < 6) continue; int po; int.TryParse(p[3], out po); L.Add(new Kayitli { PcAd = p[0], Takma = p[1], Ip = p[2], Port = po, Kullanici = p[4], Parola = Gizle.Ac(p[5]), Favori = p.Length > 6 && p[6] == "1", Son = Tarih(p.Length > 7 ? p[7] : ""), Kimlik = p.Length > 8 ? p[8] : "", Mac = p.Length > 9 ? p[9] : "", Kayit = true }); L.RemoveAll(k => !k.Favori && k.PcAd != "" && k.Son < DateTime.UtcNow.AddDays(-30)); // 30 gün görünmeyenin adı ve parolası da unutulur
            } } catch { } }
        static DateTime Tarih(string s) { long t; return long.TryParse(s, out t) && t > 0 && t < DateTime.MaxValue.Ticks ? new DateTime(t, DateTimeKind.Utc) : DateTime.UtcNow; }
        public static void Yaz() { Diske(); }
        static void Diske() { try { Directory.CreateDirectory(Path.GetDirectoryName(Yol)); var l = new List<string>(); foreach (var k in L) if (k.Kayit || k.PcAd != "") l.Add(string.Join("\t", new[] { k.PcAd, k.Takma, k.Ip, k.Port.ToString(), k.Kullanici, Gizle.Kapa(k.Parola), k.Favori ? "1" : "0", k.SonGorulme.Ticks.ToString(), k.Kimlik, k.Mac })); File.WriteAllLines(Yol + ".yeni", l.ToArray(), Encoding.UTF8); if (File.Exists(Yol)) File.Delete(Yol); File.Move(Yol + ".yeni", Yol); } catch { } }
        public static void Kaydet(Kayitli k) { k.Kayit = true; k.Son = DateTime.UtcNow; if (!L.Contains(k)) L.Add(k); Diske(); Degisti(); }
        public static void Sil(Kayitli k) { L.Remove(k); Diske(); Degisti(); }
        // Aynı PC mi? Önce anakart, sonra MAC, ikisi de bilinmiyorsa PC adı
        static Kayitli Bul(string ip, string ad, string kimlik, string mac)
        {
            Predicate<Kayitli> ayniAd = x => x.PcAd != "" && string.Equals(x.PcAd, ad, StringComparison.OrdinalIgnoreCase); Predicate<Kayitli> bosta = x => x.Ip == ip || !x.Aktif || ayniAd(x); Kayitli k = null;
            if (kimlik != "") k = L.Find(x => x.Kimlik == kimlik && ayniAd(x)) ?? L.Find(x => x.Kimlik == kimlik && bosta(x));
            Predicate<Kayitli> belirsiz = x => x.Kimlik == "" || kimlik == ""; // ikisinin de anakartı biliniyor ve farklıysa ayrı PC'dir
            if (k == null && mac != "") k = L.Find(x => belirsiz(x) && bosta(x) && Ortak(x.Mac, mac));
            if (k == null) { Predicate<Kayitli> adla = x => belirsiz(x) && (x.Mac == "" || mac == "" || Ortak(x.Mac, mac)); k = L.Find(x => adla(x) && ayniAd(x) && x.Ip == ip) ?? L.Find(x => x.Ip == ip && x.PcAd == "") ?? L.Find(x => adla(x) && ayniAd(x) && !x.Aktif); }
            return k;
        }
        static bool Ortak(string a, string b) { if (a == "" || b == "") return false; var l = a.Split(','); foreach (var x in b.Split(',')) if (x != "" && Array.IndexOf(l, x) >= 0) return true; return false; }
        public static void Goruldu(string ip, string ad, string kul, int port, string kimlik, string mac)
        {
            ad = Temiz(ad); kul = Temiz(kul); kimlik = Temiz(kimlik); mac = Temiz(mac); var k = Bul(ip, ad, kimlik, mac);
            if (k != null && k.Aktif && k.Ip != ip && kimlik != "" && k.Kimlik == kimlik) return; // aynı PC'nin ikinci ağ kartı
            if (k == null) { var ayni = L.Find(x => x.Aktif && string.Equals(x.PcAd, ad, StringComparison.OrdinalIgnoreCase) && x.Kullanici == kul && (x.Kimlik == "" || kimlik == "")); if (ayni != null) return; k = new Kayitli(); L.Add(k); }
            bool fark = L.RemoveAll(x => x != k && x.PcAd == "" && x.Ip == ip && x.Takma == "" && !x.Favori) > 0 || !k.Aktif || k.Ip != ip || k.Kullanici != kul || k.Port != port || k.PcAd != ad; bool yaz = k.Kayit && (k.Ip != ip || k.PcAd != ad || (kimlik != "" && k.Kimlik != kimlik)); k.PcAd = ad; k.Ip = ip; k.Kullanici = kul; k.Port = port; if (kimlik != "") k.Kimlik = kimlik; if (mac != "") k.Mac = mac; k.Goruldu = DateTime.UtcNow; if (yaz) Diske(); if (fark) Degisti();
        }
        static string Temiz(string s) { return s.Replace("\t", " ").Replace("\n", " ").Replace("\r", " "); }
    }

    // Ağdaki VNC-SEL Server'ları bulur
    class Kesif
    {
        static readonly byte[] Soru = Encoding.ASCII.GetBytes("VSEL?1"); UdpClient u; readonly Action<string, string[]> bulundu; int tur; public volatile bool Simdi;
        public Kesif(Action<string, string[]> b) { bulundu = b; u = Ac(); new Thread(Dinle) { IsBackground = true }.Start(); new Thread(Sor) { IsBackground = true }.Start(); }
        static UdpClient Ac() { var c = new UdpClient(new IPEndPoint(IPAddress.Any, 0)) { EnableBroadcast = true }; if (Wv.Windows) try { c.Client.IOControl(-1744830452, new byte[4], null); } catch { } return c; }
        void Dinle() { for (;;) try { var e = new IPEndPoint(IPAddress.Any, 0); var p = Coz(u.Receive(ref e)); if (p != null) bulundu(e.Address.ToString(), p); } catch (Exception) { Thread.Sleep(50); } }
        static string[] Coz(byte[] b) { if (b.Length > 1000) return null; var p = Encoding.UTF8.GetString(b).Split('|'); int x; return p.Length >= 4 && p[0] == "VSEL!1" && int.TryParse(p[3], out x) && x > 0 && x < 65536 ? p : null; }
        void Yolla(IPAddress a) { try { u.Send(Soru, Soru.Length, new IPEndPoint(a, Agda.KesifKapi)); } catch { } }
        static uint S(IPAddress a) { var b = a.GetAddressBytes(); return (uint)(b[0] << 24 | b[1] << 16 | b[2] << 8 | b[3]); }
        static IPAddress I(uint v) { return new IPAddress(new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v }); }
        void Tara(uint ag, uint maske) { uint n = ~maske; if (n > 1023) { maske = 0xFFFFFF00; ag &= maske; n = 255; } int c = 0; for (uint i = 1; i < n; i++) { Yolla(I((ag & maske) | i)); if (++c % 32 == 0) Thread.Sleep(15); } }
        void Sor()
        {
            for (;;)
            {
                try
                {
                    bool tara = tur++ % 8 == 0 || Simdi; Simdi = false; Yolla(IPAddress.Broadcast);
                    foreach (var n in NetworkInterface.GetAllNetworkInterfaces()) if (n.OperationalStatus == OperationalStatus.Up) foreach (var a in n.GetIPProperties().UnicastAddresses)
                        if (a.Address.AddressFamily == AddressFamily.InterNetwork && Agda.Icte(a.Address) && !IPAddress.IsLoopback(a.Address)) { uint m = a.IPv4Mask == null ? 0xFFFFFF00 : S(a.IPv4Mask); if (m == 0) m = 0xFFFFFF00; Yolla(I(S(a.Address) | ~m)); Yolla(a.Address); if (tara) Tara(S(a.Address), m); }
                    string[] ipler; lock (Liste.L) ipler = Liste.L.ConvertAll(x => x.Ip).ToArray(); foreach (var s in ipler) { IPAddress a; if (IPAddress.TryParse(s, out a)) Yolla(a); }
                    if (tara) foreach (var s in Ayarlar.EkAglar.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries)) { uint ag, m; if (AgCoz(s, out ag, out m)) Tara(ag, m); }
                }
                catch (Exception) { }
                for (int i = 0; i < 40 && !Simdi; i++) Thread.Sleep(100);
            }
        }
        public static bool AgCoz(string s, out uint ag, out uint m)
        {   // 172.20.20.0/24, 172.20.20.0 veya 172.20.20
            ag = m = 0; int on = 24; var p = s.Trim().Split('/'); if (p.Length == 2 && (!int.TryParse(p[1], out on) || on < 16 || on > 32)) return false; var a = p[0].TrimEnd('.', '*', 'x'); while (a.Split('.').Length < 4) a += ".0"; IPAddress i; if (!IPAddress.TryParse(a, out i) || !Agda.Icte(i)) return false; m = on == 32 ? 0xFFFFFFFF : ~(0xFFFFFFFFu >> on); ag = S(i) & m; return true;
        }
        public static int PortSor(string ip) { try { using (var c = Ac()) { c.Client.ReceiveTimeout = 700; IPAddress a; if (!IPAddress.TryParse(ip, out a)) return Agda.Kapi; c.Send(Soru, Soru.Length, new IPEndPoint(a, Agda.KesifKapi)); var e = new IPEndPoint(IPAddress.Any, 0); var p = Coz(c.Receive(ref e)); if (p != null) return int.Parse(p[3]); } } catch { } return Agda.Kapi; }
    }

    class PcListe : ListBox
    {
        public PcListe() { DrawMode = DrawMode.OwnerDrawFixed; BorderStyle = BorderStyle.None; ItemHeight = Ui.O(66); IntegralHeight = false; SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true); }
        static void Yildiz(Graphics g, float cx, float cy, float r, Color c)
        {
            var p = new PointF[10]; for (int i = 0; i < 10; i++) { double a = -Math.PI / 2 + i * Math.PI / 5; float q = i % 2 == 0 ? r : r * 0.45f; p[i] = new PointF(cx + (float)Math.Cos(a) * q, cy + (float)Math.Sin(a) * q); }
            using (var k = new Pen(c, 1.6f * Ui.S) { LineJoin = LineJoin.Round }) { using (var f = new SolidBrush(c)) g.FillPolygon(f, p); g.DrawPolygon(k, p); }
        }
        protected override void OnSelectedIndexChanged(EventArgs e) { Invalidate(); base.OnSelectedIndexChanged(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var t = Tema.Simdi; var g = e.Graphics; g.Clear(t.Zemin); g.SmoothingMode = SmoothingMode.AntiAlias;
            if (Items.Count == 0) { TextRenderer.DrawText(g, "Ağda açık bilgisayar aranıyor...\nBulunamazsa yukarıya IP yazıp bağlanabilirsin.", Font, ClientRectangle, t.Soluk, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter); return; }
            for (int i = Math.Max(0, TopIndex); i < Items.Count; i++)
            {
                var r = GetItemRectangle(i); if (r.Top > Height) break; if (!e.ClipRectangle.IntersectsWith(r)) continue; var k = (Kayitli)Items[i]; bool sec = SelectedIndex == i; r = new Rectangle(r.X + 1, r.Y + 1, r.Width - Ui.O(4), r.Height - Ui.O(8));
                using (var p = Ui.Yuvarlak(r, 11 * Ui.S)) { using (var f = new SolidBrush(t.Kart)) g.FillPath(f, p); using (var kl = new Pen(sec ? t.Vurgu : t.Kenar, sec ? 2 : 1)) g.DrawPath(kl, p); }
                int d = Ui.O(11); using (var f = new SolidBrush(k.Aktif ? t.Basari : Color.FromArgb(140, 146, 156))) g.FillEllipse(f, r.X + Ui.O(16), r.Y + (r.Height - d) / 2, d, d);
                if (k.Favori) { Yildiz(g, r.Right - Ui.O(23), r.Y + r.Height / 2f + Ui.O(1), 8.5f * Ui.S, Color.FromArgb(255, 178, 0)); r.Width -= Ui.O(30); } // yalnızca işaret, tıklanmaz
                int x = r.X + Ui.O(42), sag = Ui.O(130); var fl = TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter; string alt = k.Takma != "" && k.PcAd != "" ? k.PcAd + (k.Kullanici != "" ? "  •  " + k.Kullanici : "") : k.Kullanici != "" ? "Kullanıcı: " + k.Kullanici : k.Aktif ? "Oturum açık değil" : "Kapalı";
                using (var b = new Font("Segoe UI", 11f, FontStyle.Bold)) TextRenderer.DrawText(g, k.Baslik, b, new Rectangle(x, r.Y + Ui.O(6), r.Right - sag - x, Ui.O(24)), t.Yazi, fl); TextRenderer.DrawText(g, alt, Font, new Rectangle(x, r.Y + Ui.O(30), r.Right - sag - x, Ui.O(20)), t.Soluk, fl);
                TextRenderer.DrawText(g, k.Ip, Font, new Rectangle(r.Right - sag, r.Y + Ui.O(8), sag - Ui.O(14), Ui.O(20)), t.Yazi, fl | TextFormatFlags.Right); TextRenderer.DrawText(g, k.Aktif ? "Açık" : "Kapalı", Font, new Rectangle(r.Right - sag, r.Y + Ui.O(30), sag - Ui.O(14), Ui.O(20)), k.Aktif ? t.Basari : t.Soluk, fl | TextFormatFlags.Right);
            }
        }
    }

    class AnaForm : TemelForm
    {
        PcListe liste; Kutu ara; Label say; Kesif kesif; public static AnaForm Tek; readonly System.Windows.Forms.Timer z = new System.Windows.Forms.Timer { Interval = 2000 }; string sonImza = "";
        public AnaForm() : base("VNC-SEL Viewer", 560, 600, false)
        {
            MinimumSize = new Size(Ui.O(460), Ui.O(400)); lock (Liste.L) Liste.Yukle(); Kur(); Liste.Degisti = () => Doldur();
            Tek = this; Pano.Baslat(this); Shown += (s, e) => { kesif = new Kesif((ip, p) => { try { BeginInvoke((Action)(() => { lock (Liste.L) Liste.Goruldu(ip, p[1], p[2], int.Parse(p[3]), p.Length > 5 ? p[5] : "", p.Length > 6 ? p[6] : ""); })); } catch (InvalidOperationException) { } }); z.Start(); }; int tik = 0; z.Tick += (s, e) => { Doldur(); if (++tik % 150 == 0) lock (Liste.L) Liste.Yaz(); };
        }
        void Kur()
        {
            SuspendLayout(); while (Controls.Count > 0) Controls[0].Dispose(); var t = Tema.Simdi; BackColor = t.Zemin; int G = ClientSize.Width, sag = (int)(G / Ui.S);
            Controls.Add(new PictureBox { Image = Logo.Al(), SizeMode = PictureBoxSizeMode.Zoom, Size = new Size(Ui.O(46), Ui.O(46)), Location = new Point(Ui.O(18), Ui.O(42)) }); Controls.Add(Ui.Yazi("VNC-SEL", 15, true, t.Yazi, 74, 40, 300, 28)); say = Ui.Yazi("", 9.5f, false, t.Soluk, 75, 67, 300, 20); Controls.Add(say);
            ara = new Kutu(18, 102, sag - 36 - 214, 38, false, "PC adı ara veya IP yaz") { Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right }; Controls.Add(ara);
            var b = Ui.Buton("Bağlan", sag - 18 - 206, 102, 100, 38); b.Anchor = AnchorStyles.Top | AnchorStyles.Right; b.Click += (s, e) => AraBaglan(); Controls.Add(b); var y = Ui.Buton("Yenile", sag - 18 - 98, 102, 98, 38, false); y.Anchor = b.Anchor; y.Click += (s, e) => { if (kesif != null) kesif.Simdi = true; }; Controls.Add(y);
            liste = new PcListe { Location = new Point(Ui.O(18), Ui.O(154)), Size = new Size(G - Ui.O(32), ClientSize.Height - Ui.O(166)), Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right, BackColor = t.Zemin, Font = new Font("Segoe UI", 9.5f) }; Controls.Add(liste);
            ara.Ic.TextChanged += (s, e) => Doldur(); ara.Ic.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; AraBaglan(); } }; liste.DoubleClick += (s, e) => { if (liste.SelectedItem != null) Baglan((Kayitli)liste.SelectedItem); }; liste.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter && liste.SelectedItem != null) Baglan((Kayitli)liste.SelectedItem); };
            var m = new ContextMenuStrip(); Action<string, Action<Kayitli>> M = (ad, a) => m.Items.Add(ad, null, (s, e) => { var k = liste.SelectedItem as Kayitli; if (k != null) a(k); }); M("Bağlan", Baglan); var mf = m.Items.Add("Favorilere ekle", null, (s, e) => { var k = liste.SelectedItem as Kayitli; if (k != null) Favori(k); }); m.Opening += (s, e) => { var k = liste.SelectedItem as Kayitli; mf.Text = k != null && k.Favori ? "Favorilerden çıkar" : "Favorilere ekle"; }; M("Adını değiştir", k => { var s = Sor("Görünen ad", "Örnek: Muhasebe - Ayşe", k.Takma, false); if (s != null) { k.Takma = s.Replace("\t", " ").Trim(); Liste.Kaydet(k); } }); M("Listeden sil", k => Liste.Sil(k)); MenuRenk.Boya(m);
            liste.MouseDown += (s, e) => { if (e.Button != MouseButtons.Right) return; int i = liste.IndexFromPoint(e.Location); if (i < 0 || i >= liste.Items.Count) return; liste.SelectedIndex = i; m.Show(liste, e.Location); };
            var ay = new ToolStripMenuItem("Ayarlar");
            ay.DropDownItems.Add("Diğer ağlar", null, (s, e) => { var p = Sor("Diğer ağlar", "Aranacak başka ağlar (örnek: 172.20.20.0/24)", Ayarlar.EkAglar, false); if (p == null) return; foreach (var x in p.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries)) { uint q, w; if (!Kesif.AgCoz(x, out q, out w)) { Mesaj.Hata("Bu ağ anlaşılamadı: " + x); return; } } Ayarlar.EkAglar = p; if (kesif != null) kesif.Simdi = true; });
            var kl = new ToolStripMenuItem("Kapalı PC listede kalsın"); foreach (var sa in new[] { 12, 24 }) { int v = sa; kl.DropDownItems.Add(new ToolStripMenuItem(v + " saat", null, (s, e) => { Ayarlar.KalmaSaati = v; Ayar.Yaz("Kalma", v.ToString()); foreach (ToolStripMenuItem x in kl.DropDownItems) x.Checked = x.Text == v + " saat"; Doldur(); }) { Checked = Ayarlar.KalmaSaati == v }); } ay.DropDownItems.Add(kl);
            var u = UstMenu.Yap(this, "VNC-SEL Viewer", Kur, ay, new ToolStripMenuItem("Key'i değiştir", null, (s, e) => { var nk = Ozel.KSor(this, "Yeni key (en az 12 karakter). Server'dakiyle aynı olmalı.", "Key boş. Yalnızca keysiz kurulan Server'lara bağlanılacak. Emin misiniz?"); if (nk == null) return; OzelSifre.Kaydet(nk); Mesaj.Bilgi(nk == "" ? "Key kaldırıldı." : "Key kaydedildi."); })); Controls.Add(u); MainMenuStrip = u; ResumeLayout(); sonImza = ""; Doldur();
        }
        string Sor(string bas, string acik, string v, bool parola) { using (var f = new ParolaForm(bas, acik, false)) { f.K.Ic.UseSystemPasswordChar = parola; f.K.Text = v; return f.ShowDialog(this) == DialogResult.OK ? f.K.Text : null; } }
        void Doldur()
        {
            var l = new List<Kayitli>(); var q = ara.Text.Trim(); int acik = 0; lock (Liste.L) foreach (var k in Liste.L) { if (k.Aktif) acik++; if (!k.Gorunur) continue; if (q == "" || (k.Baslik + " " + k.PcAd + " " + k.Ip + " " + k.Kullanici).IndexOf(q, StringComparison.CurrentCultureIgnoreCase) >= 0) l.Add(k); }
            l.Sort((a, b) => a.Favori != b.Favori ? (a.Favori ? -1 : 1) : a.Aktif != b.Aktif ? (a.Aktif ? -1 : 1) : string.Compare(a.Baslik, b.Baslik, StringComparison.CurrentCultureIgnoreCase)); say.Text = "Ağda " + acik + " bilgisayar açık"; var im = new StringBuilder(); foreach (var k in l) im.Append(k.Baslik + k.PcAd + k.Ip + k.Kullanici + k.Aktif + k.Favori + "|"); if (im.ToString() == sonImza && l.Count == liste.Items.Count) return; sonImza = im.ToString();
            var sec = liste.SelectedItem; int ust = liste.TopIndex; liste.BeginUpdate(); liste.Items.Clear(); foreach (var k in l) liste.Items.Add(k); if (sec != null && l.Contains((Kayitli)sec)) liste.SelectedItem = sec; if (ust > 0 && ust < l.Count) liste.TopIndex = ust; liste.EndUpdate(); liste.Invalidate();
        }
        void AraBaglan()
        {
            var q = ara.Text.Trim(); if (q == "" ) { if (liste.SelectedItem != null) Baglan((Kayitli)liste.SelectedItem); return; }
            Kayitli k; lock (Liste.L) k = Liste.L.Find(x => x.Ip == q || string.Equals(x.Baslik, q, StringComparison.CurrentCultureIgnoreCase)); if (k == null && liste.Items.Count == 1) k = (Kayitli)liste.Items[0];
            if (k == null) { int port = 0; var h = q; int i = q.LastIndexOf(':'); if (i > 0) { int.TryParse(q.Substring(i + 1), out port); h = q.Substring(0, i); } IPAddress a; if (!IPAddress.TryParse(h, out a) || h.Split('.').Length != 4) { try { h = Array.Find(Dns.GetHostAddresses(h), x => x.AddressFamily == AddressFamily.InterNetwork).ToString(); } catch { Mesaj.Hata("Bilgisayar bulunamadı: " + q); return; } } k = new Kayitli { Ip = h, Port = port, Takma = h == q || i > 0 ? "" : q.Replace("\t", " ") }; }
            Baglan(k);
        }
        void Favori(Kayitli k) { BeginInvoke((Action)(() => { k.Favori = !k.Favori; Liste.Kaydet(k); })); } // tıklama bitince listeyi yenile
        void Baglan(Kayitli k) { var o = new Oturum(k); o.FormClosed += (s, e) => { if (gizli && !BagliVar(o)) Close(); }; o.Show(); } // ana pencere gizliyse son bağlantıyla program da biter
        bool gizli; static bool BagliVar(Form haric) { foreach (var f in Cast()) if (f is Oturum && f != haric) return true; return false; }
        // Bağlantı açıkken ana pencere kapatılırsa yalnızca gizlenir, bağlantılar sürer
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing && !gizli && BagliVar(null)) { e.Cancel = true; gizli = true; Hide(); return; }
            foreach (var f in new List<Form>(Cast())) if (f is Oturum) f.Close(); Liste.Yaz(); base.OnFormClosing(e);
        }
        public void Goster() { gizli = false; Show(); if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal; Activate(); }
        static IEnumerable<Form> Cast() { foreach (Form f in Application.OpenForms) yield return f; }
    }

    static class Program
    {
        const string Exe = "VNC-SEL-Viewer.exe"; const string KaldirK = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\VNC-SEL-Viewer"; static string Klasor { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "VNC-SEL Viewer"); } }
        // İlk denemede eski adla kurulan sürümü temizler, listeyi taşır
        static void EskiSil()
        {
            try
            {
                foreach (var k in new[] { Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.Programs }) File.Delete(Path.Combine(Environment.GetFolderPath(k), "Dosbil VNC Viewer.lnk"));
                Registry.CurrentUser.DeleteSubKeyTree(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\DosbilVNCViewer", false);
                var u = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData); string e = Path.Combine(u, "Dosbil VNC", "liste.txt"), y = Path.Combine(u, "VNC-SEL", "liste.txt"); if (File.Exists(e) && !File.Exists(y)) { Directory.CreateDirectory(Path.GetDirectoryName(y)); File.Move(e, y); }
                File.Delete(Path.Combine(Path.GetDirectoryName(Klasor), "Dosbil VNC Viewer", "DosbilVNC-Viewer.exe")); Directory.Delete(Path.Combine(Path.GetDirectoryName(Klasor), "Dosbil VNC Viewer"));
            }
            catch { }
        }
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int pid);
        [STAThread]
        static void Main(string[] a)
        {
            AppDomain.CurrentDomain.UnhandledException += (s, e) => HataYaz(e.ExceptionObject);
            try { Calis(a); } catch (Exception e) { HataYaz(e); MessageBox.Show("VNC-SEL Viewer açılamadı:\n" + e.Message + "\n\nAyrıntı: " + HataYol, "VNC-SEL", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }
        static string HataYol { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "VNC-SEL", "hata.txt"); } }
        static void HataYaz(object e) { try { Directory.CreateDirectory(Path.GetDirectoryName(HataYol)); var f = new FileInfo(HataYol); if (f.Exists && f.Length > 300000) f.Delete(); File.AppendAllText(HataYol, DateTime.Now + " " + Surum.No + "\r\n" + e + "\r\n\r\n"); } catch { } if (!Wv.Windows) Console.WriteLine(e); }
        static void Calis(string[] a)
        {
            Ui.Baslat(); Application.ThreadException += (s, e) => HataYaz(e.Exception);
            if (Wv.Windows)
            {
                var ben = Process.GetCurrentProcess().MainModule.FileName; var hedef = Path.Combine(Klasor, Exe); var lnk = new[] { Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "VNC-SEL Viewer.lnk"), Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "VNC-SEL Viewer.lnk") };
                if (a.Length > 0 && a[0] == "--kaldir") { if (!Mesaj.Sor("VNC-SEL Viewer kaldırılsın mı?")) return; foreach (var l in lnk) try { File.Delete(l); } catch { } try { Registry.CurrentUser.DeleteSubKeyTree(KaldirK, false); } catch { } try { File.Move(ben, Path.Combine(Path.GetTempPath(), "VNC-SEL-" + DateTime.Now.Ticks + ".tmp")); Directory.Delete(Klasor, true); } catch { } Mesaj.Bilgi("Kaldırıldı."); return; }
                if (!string.Equals(ben, hedef, StringComparison.OrdinalIgnoreCase))
                {   // sessiz kurulum: kopyala, kısayol koy, kurulu olanı aç
                    try { var kt = Ozel.KOku(Path.GetDirectoryName(ben)); if (kt != null) OzelSifre.Kaydet(kt); } catch (IOException x) { Mesaj.Hata(x.Message); return; }
                    try
                    {
                        Directory.CreateDirectory(Klasor); foreach (var p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(Exe))) try { if (string.Equals(p.MainModule.FileName, hedef, StringComparison.OrdinalIgnoreCase)) { p.CloseMainWindow(); if (!p.WaitForExit(3000)) p.Kill(); p.WaitForExit(2000); } } catch { }
                        File.Copy(ben, hedef, true); foreach (var l in lnk) Kisayol.Yap(l, hedef); EskiSil();
                        using (var k = Registry.CurrentUser.CreateSubKey(KaldirK)) { k.SetValue("DisplayName", "VNC-SEL Viewer"); k.SetValue("DisplayVersion", Surum.No); k.SetValue("Publisher", "Önsel Özden"); k.SetValue("DisplayIcon", hedef); k.SetValue("UninstallString", "\"" + hedef + "\" --kaldir"); k.SetValue("NoModify", 1); k.SetValue("NoRepair", 1); }
                        Process.Start(new ProcessStartInfo(hedef) { UseShellExecute = false }); return;
                    }
                    catch { } // kurulamazsa olduğu yerden çalış
                }
            }
            if (!Wv.Windows) { Application.Run(new AnaForm()); return; }
            bool ilk; using (new Mutex(true, @"Local\VNC-SEL_Viewer", out ilk)) using (var ac = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\VNC-SEL_Viewer_Ac"))
            {   // zaten çalışıyorsa (gizli olsa da) onun ana penceresini öne getir
                if (!ilk) { AllowSetForegroundWindow(-1); ac.Set(); return; }
                var f = new AnaForm(); new Thread(() => { for (;;) { ac.WaitOne(); try { f.BeginInvoke((Action)f.Goster); } catch (InvalidOperationException) { } } }) { IsBackground = true }.Start(); Application.Run(f);
            }
        }
    }
    static class Kisayol { public static void Yap(string lnk, string hedef) { try { dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); dynamic k = sh.CreateShortcut(lnk); k.TargetPath = hedef; k.WorkingDirectory = Path.GetDirectoryName(hedef); k.Save(); } catch { } } }
}
