using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace VncSel
{
    static class Surum { public const string No = "2.6"; }

    class Tema
    {
        public Color Zemin, Kart, Yazi, Soluk, Vurgu, Kenar, Basari, Hata; public bool Koyu;
        public static readonly Tema Acik = new Tema { Zemin = Color.FromArgb(245, 247, 250), Kart = Color.White, Yazi = Color.FromArgb(20, 24, 31), Soluk = Color.FromArgb(110, 118, 130), Vurgu = Color.FromArgb(10, 92, 255), Kenar = Color.FromArgb(220, 224, 230), Basari = Color.FromArgb(0, 160, 80), Hata = Color.FromArgb(200, 40, 40) };
        public static readonly Tema KoyuT = new Tema { Zemin = Color.FromArgb(20, 24, 31), Kart = Color.FromArgb(32, 37, 46), Yazi = Color.FromArgb(235, 238, 243), Soluk = Color.FromArgb(150, 158, 170), Vurgu = Color.FromArgb(40, 115, 255), Kenar = Color.FromArgb(55, 62, 74), Basari = Color.FromArgb(60, 200, 120), Hata = Color.FromArgb(255, 90, 90), Koyu = true };
        public static string Secim { get { var s = Ayar.Oku("Tema", "Windows"); return s == "Beyaz" || s == "Siyah" ? s : "Windows"; } }
        static bool WindowsKoyu { get { try { using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize")) { var v = k == null ? null : k.GetValue("AppsUseLightTheme"); return v is int && (int)v == 0; } } catch { return false; } } }
        public static Tema Bul() { var s = Secim; return s == "Siyah" || (s == "Windows" && WindowsKoyu) ? KoyuT : Acik; }
        public static Tema Simdi = Bul(); // varsayılan: Windows ne ise o
    }

    static class Ayar
    {
        const string Yol = @"Software\VNC-SEL";
        public static string Oku(string ad, string vars) { try { using (var k = Registry.CurrentUser.OpenSubKey(Yol)) { if (k != null) { var v = k.GetValue(ad) as string; if (v != null) return v; } } } catch { } return vars; }
        public static void Yaz(string ad, string d) { try { using (var k = Registry.CurrentUser.CreateSubKey(Yol)) k.SetValue(ad, d); } catch { } }
    }

    static class Logo
    {
        static Image img;
        public static Image Al() { if (img == null) { var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("logo96.png"); if (s != null) img = Image.FromStream(s); } return img; }
        public static Icon Ikon() { try { var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("logo.ico"); if (s != null) return new Icon(s); } catch { } return SystemIcons.Application; }
    }

    static class Ui
    {
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
        [DllImport("shcore.dll")] static extern int SetProcessDpiAwareness(int v);
        public static float S = 1f;
        public static void DpiAc(bool ekranBasi)
        {
            try { if (!ekranBasi || SetProcessDpiAwareness(2) != 0) SetProcessDPIAware(); } catch { try { SetProcessDPIAware(); } catch { } }
        }
        public static void Baslat()
        {
            DpiAc(false); Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            using (var b = new Bitmap(1, 1)) using (var g = Graphics.FromHwnd(IntPtr.Zero)) S = Math.Max(1f, g.DpiX / 96f);
        }
        public static int O(int v) { return (int)Math.Round(v * S); }
        public static GraphicsPath Yuvarlak(RectangleF r, float rad)
        {
            r.Width = Math.Max(1f, r.Width); r.Height = Math.Max(1f, r.Height); // küçültülmüş pencerede boy sıfıra iner
            var p = new GraphicsPath(); float d = Math.Max(0.5f, Math.Min(rad * 2, Math.Min(r.Width, r.Height)));
            p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p;
        }
        public static Label Yazi(string s, float pt, bool kalin, Color c, int x, int y, int w, int h, ContentAlignment a = ContentAlignment.MiddleLeft)
        {
            return new Label { Text = s, Font = new Font("Segoe UI", pt, kalin ? FontStyle.Bold : FontStyle.Regular), ForeColor = c, BackColor = Color.Transparent, TextAlign = a, Location = new Point(O(x), O(y)), Size = new Size(O(w), O(h)), AutoEllipsis = true };
        }
        public static YuvarlakButon Buton(string s, int x, int y, int w, int h, bool ana = true)
        {
            var t = Tema.Simdi; return new YuvarlakButon { Text = s, Font = new Font("Segoe UI", 9.5f, ana ? FontStyle.Bold : FontStyle.Regular), Zemin = ana ? t.Vurgu : t.Kenar, Yazi = ana ? Color.White : t.Yazi, Location = new Point(O(x), O(y)), Size = new Size(O(w), O(h)) };
        }
    }

    class YuvarlakButon : Button
    {
        public Color Zemin = Color.FromArgb(10, 92, 255), Yazi = Color.White; public int Yaricap = 9; bool ustunde, basili;
        public YuvarlakButon()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0; Cursor = Cursors.Hand;
        }
        protected override void OnMouseEnter(EventArgs e) { ustunde = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { ustunde = basili = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { basili = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { basili = false; Invalidate(); base.OnMouseUp(e); }
        static int T(int v, int d) { return Math.Max(0, Math.Min(255, v + d)); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.Clear(Parent != null ? Parent.BackColor : BackColor); g.SmoothingMode = SmoothingMode.AntiAlias;
            int d = !Enabled ? 0 : basili ? -18 : ustunde ? 14 : 0; var z = Color.FromArgb(T(Zemin.R, d), T(Zemin.G, d), T(Zemin.B, d));
            using (var p = Ui.Yuvarlak(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), Yaricap * Ui.S)) using (var f = new SolidBrush(z)) g.FillPath(f, p);
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, Enabled ? Yazi : Color.Gray, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }

    class Anahtar : Control
    {
        bool deger; public event EventHandler Degisti;
        public bool Acik { get { return deger; } set { if (deger == value) return; deger = value; Invalidate(); if (Degisti != null) Degisti(this, EventArgs.Empty); } }
        public Anahtar() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); Size = new Size(Ui.O(40), Ui.O(23)); Cursor = Cursors.Hand; }
        protected override void OnClick(EventArgs e) { Acik = !Acik; base.OnClick(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.Clear(Parent != null ? Parent.BackColor : BackColor); g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var p = Ui.Yuvarlak(new RectangleF(0, 0, Width - 1, Height - 1), Height / 2f)) using (var f = new SolidBrush(deger ? Tema.Simdi.Vurgu : Color.FromArgb(150, 156, 166))) g.FillPath(f, p);
            float d = Height - 7; g.FillEllipse(Brushes.White, deger ? Width - d - 4 : 3, 3, d, d);
        }
    }

    // Yuvarlak çerçeveli metin kutusu
    class Kutu : Panel
    {
        public readonly TextBox Ic = new TextBox { BorderStyle = BorderStyle.None };
        public Kutu(int x, int y, int w, int h, bool parola = false, string ipucu = null)
        {
            Location = new Point(Ui.O(x), Ui.O(y)); Size = new Size(Ui.O(w), Ui.O(h)); SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Ic.Font = new Font("Segoe UI", 10.5f); Ic.UseSystemPasswordChar = parola; Controls.Add(Ic); Yerles(); Resize += (s, e) => Yerles();
            Ic.GotFocus += (s, e) => Invalidate(); Ic.LostFocus += (s, e) => Invalidate(); Click += (s, e) => Ic.Focus();
            if (ipucu != null) Ic.HandleCreated += (s, e) => { try { SendMessage(Ic.Handle, 0x1501, (IntPtr)1, ipucu); } catch { } };
        }
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, string l);
        void Yerles() { if (Width < Ui.O(30)) return; Ic.SetBounds(Ui.O(11), (Height - Ic.Height) / 2, Width - Ui.O(22), Ic.Height); }
        public override string Text { get { return Ic.Text; } set { Ic.Text = value; } }
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            var t = Tema.Simdi; Ic.BackColor = t.Kart; Ic.ForeColor = t.Yazi; var g = e.Graphics; g.Clear(Parent != null ? Parent.BackColor : t.Zemin); g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var p = Ui.Yuvarlak(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 9 * Ui.S)) { using (var f = new SolidBrush(t.Kart)) g.FillPath(f, p); using (var k = new Pen(Ic.Focused ? t.Vurgu : t.Kenar)) g.DrawPath(k, p); }
        }
    }

    class KartPanel : Panel
    {
        public KartPanel(int x, int y, int w, int h) { Location = new Point(Ui.O(x), Ui.O(y)); Size = new Size(Ui.O(w), Ui.O(h)); BackColor = Tema.Simdi.Kart; SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true); }
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            var t = Tema.Simdi; var g = e.Graphics; g.Clear(Parent != null ? Parent.BackColor : t.Zemin); g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var p = Ui.Yuvarlak(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 12 * Ui.S)) { using (var f = new SolidBrush(t.Kart)) g.FillPath(f, p); using (var k = new Pen(t.Kenar)) g.DrawPath(k, p); }
        }
    }

    class MenuRenk : ProfessionalColorTable
    {
        readonly Tema t = Tema.Simdi; public MenuRenk() { UseSystemColors = false; }
        public override Color MenuStripGradientBegin { get { return t.Kart; } } public override Color MenuStripGradientEnd { get { return t.Kart; } }
        public override Color ToolStripDropDownBackground { get { return t.Kart; } }
        public override Color ImageMarginGradientBegin { get { return t.Kart; } } public override Color ImageMarginGradientMiddle { get { return t.Kart; } } public override Color ImageMarginGradientEnd { get { return t.Kart; } }
        public override Color MenuItemSelected { get { return t.Kenar; } } public override Color MenuItemSelectedGradientBegin { get { return t.Kenar; } } public override Color MenuItemSelectedGradientEnd { get { return t.Kenar; } }
        public override Color MenuItemPressedGradientBegin { get { return t.Kenar; } } public override Color MenuItemPressedGradientEnd { get { return t.Kenar; } }
        public override Color MenuItemBorder { get { return t.Kenar; } } public override Color MenuBorder { get { return t.Kenar; } }
        public override Color CheckBackground { get { return t.Vurgu; } } public override Color CheckSelectedBackground { get { return t.Vurgu; } } public override Color MenuItemPressedGradientMiddle { get { return t.Kenar; } }
        public override Color SeparatorDark { get { return t.Kenar; } } public override Color SeparatorLight { get { return t.Kart; } }
        public static void Boya(ToolStrip m) { m.Renderer = new ToolStripProfessionalRenderer(new MenuRenk()); m.BackColor = Tema.Simdi.Kart; Boya(m.Items); }
        static void Boya(ToolStripItemCollection l) { foreach (ToolStripItem i in l) { i.ForeColor = Tema.Simdi.Yazi; var d = i as ToolStripDropDownItem; if (d != null && d.HasDropDownItems) { d.DropDown.Renderer = new ToolStripProfessionalRenderer(new MenuRenk()); d.DropDown.BackColor = Tema.Simdi.Kart; Boya(d.DropDownItems); } } }
    }

    static class UstMenu
    {
        public static MenuStrip Yap(Form f, string program, Action yenile, params ToolStripItem[] ek)
        {
            var m = new MenuStrip { Font = new Font("Segoe UI", 9.5f), Padding = new Padding(Ui.O(8), Ui.O(3), 0, Ui.O(3)) };
            foreach (var e in ek) m.Items.Add(e);
            var tema = new ToolStripMenuItem("Tema"); foreach (var x in new[] { new[] { "Windows", "Windows ile aynı" }, new[] { "Beyaz", "Beyaz (açık)" }, new[] { "Siyah", "Siyah (koyu)" } })
            { var ad = x[0]; tema.DropDownItems.Add(new ToolStripMenuItem(x[1], null, (o, e) => { Ayar.Yaz("Tema", ad); Tema.Simdi = Tema.Bul(); f.BeginInvoke(yenile); }) { Checked = Tema.Secim == ad }); }
            m.Items.Add(tema); var tf = f as TemelForm; if (tf != null) { tf.TemaYenile = yenile; tf.BaslikRengi(); }
            var h = new ToolStripMenuItem("Hakkında"); h.Click += (o, e) => { using (var x = new HakkindaForm(program)) x.ShowDialog(f); }; m.Items.Add(h);
            MenuRenk.Boya(m); return m;
        }
    }

    class TemelForm : Form
    {
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
        public Action TemaYenile;
        public void BaslikRengi() { if (!IsHandleCreated || Environment.OSVersion.Platform != PlatformID.Win32NT) return; try { int v = Tema.Simdi.Koyu ? 1 : 0; if (DwmSetWindowAttribute(Handle, 20, ref v, 4) != 0) DwmSetWindowAttribute(Handle, 19, ref v, 4); } catch { } }
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); BaslikRengi(); }
        protected override void WndProc(ref Message m)
        {   // Windows teması değişince program açıkken de uyar
            base.WndProc(ref m); if (m.Msg != 0x1A || TemaYenile == null || m.LParam == IntPtr.Zero || Marshal.PtrToStringUni(m.LParam) != "ImmersiveColorSet") return;
            var y = Tema.Bul(); if (y != Tema.Simdi) { Tema.Simdi = y; BeginInvoke(TemaYenile); }
        }
        public TemelForm(string baslik, int w, int h, bool sabit)
        {
            Text = baslik; ClientSize = new Size(Ui.O(w), Ui.O(h)); BackColor = Tema.Simdi.Zemin; ForeColor = Tema.Simdi.Yazi; Font = new Font("Segoe UI", 9.5f); Icon = Logo.Ikon(); AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.CenterScreen; if (sabit) { FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; }
        }
    }

    class HakkindaForm : TemelForm
    {
        public HakkindaForm(string ad) : base("Hakkında", 340, 262, true)
        {
            var t = Tema.Simdi; ShowInTaskbar = false; StartPosition = FormStartPosition.CenterParent; var o = ContentAlignment.MiddleCenter;
            Controls.Add(new PictureBox { Image = Logo.Al(), SizeMode = PictureBoxSizeMode.Zoom, Size = new Size(Ui.O(80), Ui.O(80)), Location = new Point(Ui.O(130), Ui.O(20)) });
            Controls.Add(Ui.Yazi(ad, 13, true, t.Yazi, 0, 108, 340, 28, o)); Controls.Add(Ui.Yazi("Sürüm " + Surum.No, 10, false, t.Soluk, 0, 136, 340, 22, o)); Controls.Add(Ui.Yazi("Hazırlayan: Önsel Özden", 11, true, t.Yazi, 0, 166, 340, 24, o));
            var b = Ui.Buton("Tamam", 120, 210, 100, 34); b.DialogResult = DialogResult.OK; AcceptButton = CancelButton = b; Controls.Add(b);
        }
    }

    class ParolaForm : TemelForm
    {
        public readonly Kutu K; public CheckBox Hatirla;
        public ParolaForm(string baslik, string aciklama, bool hatirla) : base(baslik, 340, hatirla ? 194 : 168, true)
        {
            var t = Tema.Simdi; Controls.Add(Ui.Yazi(aciklama, 10, false, t.Yazi, 20, 14, 300, 40)); K = new Kutu(20, 60, 300, 38, true); Controls.Add(K); int y = 116;
            if (hatirla) { Hatirla = new CheckBox { Text = "Bu bilgisayar için hatırla", Checked = true, AutoSize = true, Location = new Point(Ui.O(22), Ui.O(108)), ForeColor = t.Yazi }; Controls.Add(Hatirla); y = 142; }
            var a = Ui.Buton("Tamam", 220, y, 100, 34); a.DialogResult = DialogResult.OK; var b = Ui.Buton("İptal", 110, y, 100, 34, false); b.DialogResult = DialogResult.Cancel;
            Controls.Add(a); Controls.Add(b); AcceptButton = a; CancelButton = b; Shown += (s, e) => { Activate(); K.Ic.Focus(); };
        }
    }

    static class Mesaj
    {
        public static void Bilgi(string s) { MessageBox.Show(s, "VNC-SEL", MessageBoxButtons.OK, MessageBoxIcon.Information); }
        public static void Hata(string s) { MessageBox.Show(s, "VNC-SEL", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        public static bool Sor(string s) { return MessageBox.Show(s, "VNC-SEL", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes; }
    }
}
