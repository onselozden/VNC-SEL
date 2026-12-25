using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace VncSel
{
    // Bu bilgisayarın panosu; bütün bağlantı pencereleri ortak kullanır
    static class Pano
    {
        public static string Metin; public static string[] Dosyalar; public static int Sira; public static Action Degisti = () => { }; static WinPano p; public static string SonKok;
        public static readonly string Kok = Path.Combine(Path.GetTempPath(), "VNC-SEL");
        public static void Baslat(Control ui)
        {
            Action<Action> U = a => { try { ui.BeginInvoke(a); } catch (InvalidOperationException) { } }; new Thread(() => Aktarim.Temizle(Kok, null)) { IsBackground = true }.Start(); if (!Wv.Windows) return;
            Action ac = () => { if (p != null) return; p = new WinPano { MetinGeldi = t => U(() => Yeni(t, null)), DosyaGeldi = d => U(() => Yeni(null, d)) }; p.Baslat(); }; if (ui.IsHandleCreated) ac(); else ui.HandleCreated += (s, e) => ac();
        }
        public static void Yeni(string m, string[] d) { Metin = m; Dosyalar = d; Sira++; Degisti(); }
        public static void MetinKoy(string s) { Metin = s; Dosyalar = null; Sira++; if (p != null) p.MetinKoy(s); }
        public static void DosyaKoy(List<string> l) { Metin = null; Dosyalar = l.ToArray(); Sira++; if (p != null) p.DosyaKoy(l); else Console.WriteLine("YERELPANO " + string.Join(";", Dosyalar)); }
    }

    // Tıklanınca odağı çalmayan, kenarları yumuşak (saydam) küçük pencere
    abstract class UstForm : Form
    {
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)] struct PT { public int x, y; }
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential, Pack = 1)] struct BF { public byte op, fl, alfa, fmt; }
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr d, ref PT p, ref PT b, IntPtr s, ref PT k, int r, ref BF f, int bayrak);
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr d);
        [System.Runtime.InteropServices.DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr d);
        [System.Runtime.InteropServices.DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr d);
        [System.Runtime.InteropServices.DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr d, IntPtr o);
        public static readonly Color Koyu = Color.FromArgb(244, 24, 29, 38), Kenar = Color.FromArgb(46, 255, 255, 255), Mavi = Color.FromArgb(10, 92, 255), Beyaz = Color.FromArgb(240, 243, 248), Soluk = Color.FromArgb(165, 174, 188);
        public static int Pay { get { return Ui.O(8); } } // gölge payı
        protected UstForm() { FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; AutoScaleMode = AutoScaleMode.None; MinimumSize = new Size(1, 1); if (!Wv.Windows) SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= 0x08000000 | 0x80 | 0x80000; return c; } }
        protected override void WndProc(ref Message m) { if (m.Msg == 0x21) { m.Result = (IntPtr)3; return; } base.WndProc(ref m); }
        protected override void OnVisibleChanged(EventArgs e) { base.OnVisibleChanged(e); if (Visible) Tazele(); }
        protected abstract void Ciz(Graphics g);
        static void Hazir(Graphics g) { g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit; }
        public void Tazele()
        {
            if (!IsHandleCreated) return; if (!Wv.Windows) { Invalidate(); return; }
            using (var b = new Bitmap(Width, Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb))
            {
                using (var g = Graphics.FromImage(b)) { Hazir(g); Ciz(g); }
                IntPtr e = GetDC(IntPtr.Zero), d = CreateCompatibleDC(e), h = b.GetHbitmap(Color.FromArgb(0)), es = SelectObject(d, h);
                try { var p = new PT { x = Left, y = Top }; var k = new PT { x = Width, y = Height }; var o = new PT(); var f = new BF { alfa = 255, fmt = 1 }; UpdateLayeredWindow(Handle, e, ref p, ref k, d, ref o, 0, ref f, 2); }
                finally { SelectObject(d, es); Wv.DeleteObject(h); DeleteDC(d); ReleaseDC(IntPtr.Zero, e); }
            }
        }
        protected override void OnPaint(PaintEventArgs e) { if (Wv.Windows) return; e.Graphics.Clear(Color.FromArgb(58, 66, 80)); Hazir(e.Graphics); Ciz(e.Graphics); }
        // Gölgeli, yuvarlak köşeli zemin
        public static void Zemin(Graphics g, RectangleF r, float rad, Color ust, Color alt)
        {
            for (int i = 6; i >= 1; i--) { var q = RectangleF.Inflate(r, i * 0.9f * Ui.S, i * 0.9f * Ui.S); q.Y += 1.5f * Ui.S; using (var p = Ui.Yuvarlak(q, rad + i * 0.9f * Ui.S)) using (var f = new SolidBrush(Color.FromArgb(11, 0, 0, 0))) g.FillPath(f, p); }
            using (var p = Ui.Yuvarlak(r, rad)) using (var f = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2), ust, alt, 90f)) g.FillPath(f, p);
            var c = RectangleF.Inflate(r, -0.5f, -0.5f); using (var p = Ui.Yuvarlak(c, rad)) using (var k = new Pen(Kenar)) g.DrawPath(k, p);
        }
        public static void Yazi(Graphics g, string s, string font, float px, FontStyle st, Color c, RectangleF r, StringAlignment ya = StringAlignment.Center)
        {
            var po = g.PixelOffsetMode; g.PixelOffsetMode = PixelOffsetMode.None; r = new RectangleF((float)Math.Round(r.X), (float)Math.Round(r.Y), (float)Math.Round(r.Width), (float)Math.Round(r.Height));
            using (var f = new Font(font, (float)Math.Round(px * Ui.S), st, GraphicsUnit.Pixel)) using (var b = new SolidBrush(c)) using (var o = new StringFormat(StringFormat.GenericTypographic) { Alignment = ya, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap }) g.DrawString(s, f, b, r, o); g.PixelOffsetMode = po;
        }
    }

    // Pencerenin sağında, dışarıda duran kutular
    class Kutular : UstForm
    {
        public const int CAD = 0, ORAN = 1, KALITE = 2, TASI = 3, KUCULT = 4, KAPAT = 5; const int N = 6; static readonly string[] Ad = { "Ctrl+Alt+Del", "Oran", "Kalite", "Taşı", "Küçült", "Kapat" }; readonly ToolTip ipucu = new ToolTip { ShowAlways = true, InitialDelay = 350 };
        public Action<int> Basildi = i => { }; public Action<int, int> Tasindi = (x, y) => { }; int ust = -1, basili = -1, acik = -1; Point son; public static int En { get { return Ui.O(42); } } static int By { get { return Ui.O(34); } } static int Ara { get { return Ui.O(4); } }
        public static int Boyu { get { return N * By + (N - 1) * Ara; } }
        public Kutular() { Size = new Size(En + 2 * Pay, Boyu + 2 * Pay); }
        public int Acik { set { acik = value; Tazele(); } }
        public static Rectangle Yer(int i) { return new Rectangle(Pay, Pay + i * (By + Ara), En, By); }
        int Bul(Point p) { for (int i = 0; i < N; i++) if (Yer(i).Contains(p)) return i; return -1; }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (basili == TASI) { var s = Cursor.Position; if (s != son) { int dx = s.X - son.X, dy = s.Y - son.Y; son = s; Tasindi(dx, dy); } return; }
            int y = Bul(e.Location); if (y == ust) return; ust = y; Cursor = y == TASI ? Cursors.SizeAll : y < 0 ? Cursors.Default : Cursors.Hand; ipucu.SetToolTip(this, y < 0 ? "" : Ad[y]); Tazele();
        }
        protected override void OnMouseLeave(EventArgs e) { ust = -1; Tazele(); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button != MouseButtons.Left) return; basili = Bul(e.Location); son = Cursor.Position; Capture = true; Tazele(); }
        protected override void OnMouseUp(MouseEventArgs e) { int b = basili; basili = -1; Capture = false; Tazele(); if (b >= 0 && b != TASI && Bul(e.Location) == b) Basildi(b); }
        protected override void Ciz(Graphics g)
        {
            for (int i = 0; i < N; i++)
            {
                RectangleF r = Yer(i); bool u = i == ust || i == acik, b = i == basili; Color a = Color.FromArgb(244, 34, 40, 52), z = Koyu, m = Beyaz;
                if (u || b) { bool k = i == KAPAT; a = k ? Color.FromArgb(226, 58, 58) : Color.FromArgb(38, 112, 255); z = k ? Color.FromArgb(200, 36, 36) : Mavi; if (b) a = z; m = Color.White; }
                Zemin(g, r, 8 * Ui.S, a, z); if (i == CAD) Tuslar(g, Yer(i), b); else Simge(g, i, Yer(i), m);
            }
        }
        // Küçük boy için çizildi: bütün ölçüler tam piksele oturur, sonradan küçültme yok
        static void Tuslar(Graphics g, Rectangle r, bool basik)
        {
            int h = Ui.O(13), a = Ui.O(2), w1 = Ui.O(20), w2 = Ui.O(16), x = r.X + (r.Width - w1 - w2 - a) / 2, y = r.Y + (r.Height - 2 * h - a) / 2 + (basik ? 1 : 0);
            Tus(g, "Ctrl", new Rectangle(x, y, w1, h)); Tus(g, "Alt", new Rectangle(x + w1 + a, y, w2, h)); Tus(g, "Del", new Rectangle(x, y + h + a, w1 + a + w2, h));
        }
        static void Tus(Graphics g, string y, Rectangle r)
        {
            int k = Math.Max(1, Ui.O(1)); using (var p = Ui.Yuvarlak(r, 3 * Ui.S)) using (var f = new SolidBrush(Color.FromArgb(142, 152, 168))) g.FillPath(f, p);
            r.Height -= k; using (var p = Ui.Yuvarlak(r, 3 * Ui.S)) using (var f = new SolidBrush(Color.FromArgb(242, 245, 249))) g.FillPath(f, p);
            Yazi(g, y, "Segoe UI", 9, FontStyle.Bold, Color.FromArgb(20, 24, 31), new RectangleF(r.X - 2, r.Y, r.Width + 4, r.Height));
        }
        static void Simge(Graphics g, int i, Rectangle r, Color renk)
        {
            int k = Math.Max(1, (int)Math.Round(1.5 * Ui.S)); float t = k % 2 == 0 ? 0 : 0.5f, x = r.X + r.Width / 2 + t, y = r.Y + r.Height / 2 + t; Func<int, int> O = Ui.O;
            using (var p = new Pen(renk, k) { LineJoin = LineJoin.Miter }) using (var f = new SolidBrush(renk))
            {
                if (i == ORAN) foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) g.DrawLines(p, new[] { new PointF(x + a * O(3), y + b * O(6)), new PointF(x + a * O(8), y + b * O(6)), new PointF(x + a * O(8), y + b * O(2)) });
                else if (i == KALITE)
                {
                    using (var q = Ui.Yuvarlak(new RectangleF(x - O(8), y - O(6), 2 * O(8), 2 * O(6)), 2 * Ui.S)) g.DrawPath(p, q); g.FillEllipse(f, x + O(2), y - O(4), O(3), O(3));
                    g.FillPolygon(f, new[] { new PointF(x - O(7), y + O(5)), new PointF(x - O(3), y - O(1)), new PointF(x + O(1), y + O(3)), new PointF(x + O(3), y + O(1)), new PointF(x + O(7), y + O(5)) });
                }
                else if (i == TASI)
                {
                    g.DrawLine(p, x - O(6), y, x + O(6), y); g.DrawLine(p, x, y - O(6), x, y + O(6)); float u = O(9), v = O(5), e = O(4);
                    foreach (int a in new[] { -1, 1 }) { g.FillPolygon(f, new[] { new PointF(x + a * u, y), new PointF(x + a * v, y - e), new PointF(x + a * v, y + e) }); g.FillPolygon(f, new[] { new PointF(x, y + a * u), new PointF(x - e, y + a * v), new PointF(x + e, y + a * v) }); }
                }
                else if (i == KUCULT) g.DrawLine(p, x - O(6), y + O(3), x + O(6), y + O(3));
                else { p.StartCap = p.EndCap = LineCap.Round; g.DrawLine(p, x - O(5), y - O(5), x + O(5), y + O(5)); g.DrawLine(p, x + O(5), y - O(5), x - O(5), y + O(5)); }
            }
        }
    }

    // Kutunun yanına açılan seçim listesi
    class Acilir : UstForm
    {
        string[] satir = new string[0]; int secili = -1, ust = -1; Action<int> sec; public Action Kapandi = () => { }; static int Sy { get { return Ui.O(36); } } static int Ic { get { return Ui.O(6); } } readonly System.Windows.Forms.Timer t = new System.Windows.Forms.Timer { Interval = 100 }; bool basiliydi = true;
        public Acilir() { Cursor = Cursors.Hand; t.Tick += (s, e) => { bool b = MouseButtons != MouseButtons.None; if (b && !basiliydi && !Bounds.Contains(Cursor.Position)) Kapa(); basiliydi = b; }; }
        public void Ac(Form sahip, string[] l, int s, Rectangle kutu, Action<int> f)
        {
            satir = l; secili = s; sec = f; ust = -1; Size = new Size(Ui.O(150) + 2 * Pay, l.Length * Sy + 2 * Ic + 2 * Pay); var ek = Screen.FromRectangle(kutu).Bounds; int x = kutu.Left - Width - Ui.O(2) + Pay, y = Math.Min(kutu.Top - Pay, ek.Bottom - Height); if (x < ek.Left) x = kutu.Right; Location = new Point(x, y); basiliydi = true; t.Start(); if (!Visible) Show(sahip); else Tazele();
        }
        public void Kapa() { if (!Visible) return; t.Stop(); Hide(); Kapandi(); }
        Rectangle Yer(int i) { return new Rectangle(Pay + Ic, Pay + Ic + i * Sy, Width - 2 * Pay - 2 * Ic, Sy); }
        int Bul(Point p) { for (int i = 0; i < satir.Length; i++) if (Yer(i).Contains(p)) return i; return -1; }
        protected override void OnMouseMove(MouseEventArgs e) { int y = Bul(e.Location); if (y != ust) { ust = y; Tazele(); } }
        protected override void OnMouseLeave(EventArgs e) { ust = -1; Tazele(); }
        protected override void OnMouseUp(MouseEventArgs e) { int i = Bul(e.Location); if (i < 0) return; Kapa(); sec(i); }
        protected override void Ciz(Graphics g)
        {
            Zemin(g, new RectangleF(Pay, Pay, Width - 2 * Pay, Height - 2 * Pay), 13 * Ui.S, Color.FromArgb(250, 34, 40, 52), Color.FromArgb(250, 24, 29, 38));
            for (int i = 0; i < satir.Length; i++)
            {
                RectangleF r = Yer(i); if (i == ust) using (var p = Ui.Yuvarlak(RectangleF.Inflate(r, 0, -1), 8 * Ui.S)) using (var f = new SolidBrush(Mavi)) g.FillPath(f, p);
                if (i == secili) using (var f = new SolidBrush(i == ust ? Color.White : Color.FromArgb(70, 135, 255))) g.FillEllipse(f, r.X + 11 * Ui.S, r.Y + r.Height / 2 - 3.5f * Ui.S, 7 * Ui.S, 7 * Ui.S);
                Yazi(g, satir[i], "Segoe UI", 13.5f, i == secili ? FontStyle.Bold : FontStyle.Regular, i == ust ? Color.White : Beyaz, new RectangleF(r.X + 28 * Ui.S, r.Y, r.Width - 32 * Ui.S, r.Height), StringAlignment.Near);
            }
        }
    }

    // Dosya aktarım göstergesi (pencerenin alt ortasında)
    class AktarimForm : UstForm
    {
        string yazi = ""; double oran = -1; string dugme; Action tik, iptal; Rectangle rD, rX; int ust; readonly System.Windows.Forms.Timer t = new System.Windows.Forms.Timer(); public Action Yerlestir = () => { };
        public AktarimForm() { Size = new Size(Ui.O(430) + 2 * Pay, Ui.O(56) + 2 * Pay); t.Tick += (s, e) => { t.Stop(); Hide(); }; }
        public void Goster(Form sahip, string y, double o, string d, Action tk, Action ip, int sure)
        {
            yazi = y; oran = o; dugme = d; tik = tk; iptal = ip; t.Stop(); if (sure > 0) { t.Interval = sure; t.Start(); } int h = Height, x = Width - Pay - Ui.O(42); rX = new Rectangle(x, (h - Ui.O(30)) / 2, Ui.O(30), Ui.O(30)); rD = d == null ? Rectangle.Empty : new Rectangle(x - Ui.O(94), (h - Ui.O(34)) / 2, Ui.O(86), Ui.O(34)); if (!Visible) { if (sahip.WindowState != FormWindowState.Minimized) { Yerlestir(); Show(sahip); } } else Tazele();
        }
        public void Kapa() { t.Stop(); Hide(); }
        protected override void OnMouseMove(MouseEventArgs e) { int y = rX.Contains(e.Location) ? 2 : rD.Contains(e.Location) ? 1 : 0; if (y != ust) { ust = y; Cursor = y > 0 ? Cursors.Hand : Cursors.Default; Tazele(); } }
        protected override void OnMouseLeave(EventArgs e) { ust = 0; Tazele(); }
        protected override void OnMouseUp(MouseEventArgs e) { if (rX.Contains(e.Location)) { var a = iptal; Kapa(); if (a != null) a(); } else if (rD.Contains(e.Location)) { var a = tik; if (a != null) a(); } }
        protected override void Ciz(Graphics g)
        {
            var z = new RectangleF(Pay, Pay, Width - 2 * Pay, Height - 2 * Pay); Zemin(g, z, 14 * Ui.S, Color.FromArgb(250, 34, 40, 52), Color.FromArgb(250, 24, 29, 38)); float s = Ui.S, x = z.X + 18 * s, sag = (rD.IsEmpty ? rX.X : rD.X) - 10 * s; bool c = oran >= 0;
            Yazi(g, yazi, "Segoe UI", 13f, FontStyle.Regular, Beyaz, new RectangleF(x, z.Y + (c ? 8 * s : 0), sag - x, c ? 24 * s : z.Height), StringAlignment.Near);
            if (c) { Yazi(g, "%" + (int)(Math.Min(1, oran) * 100), "Segoe UI", 12f, FontStyle.Regular, Soluk, new RectangleF(sag - 44 * s, z.Y + 8 * s, 44 * s, 24 * s), StringAlignment.Far); var r = new RectangleF(x, z.Y + 37 * s, sag - x, 6 * s); using (var p = Ui.Yuvarlak(r, 3 * s)) using (var f = new SolidBrush(Color.FromArgb(60, 255, 255, 255))) g.FillPath(f, p); r.Width = (float)(r.Width * Math.Min(1, oran)); if (r.Width > r.Height) using (var p = Ui.Yuvarlak(r, 3 * s)) using (var f = new SolidBrush(Color.FromArgb(38, 112, 255))) g.FillPath(f, p); }
            if (!rD.IsEmpty) { using (var p = Ui.Yuvarlak(rD, 9 * s)) using (var f = new SolidBrush(ust == 1 ? Color.FromArgb(48, 122, 255) : Mavi)) g.FillPath(f, p); Yazi(g, dugme, "Segoe UI", 13f, FontStyle.Bold, Color.White, rD); }
            if (ust == 2) using (var p = Ui.Yuvarlak(rX, 8 * s)) using (var f = new SolidBrush(Color.FromArgb(50, 255, 255, 255))) g.FillPath(f, p); using (var k = new Pen(ust == 2 ? Color.White : Soluk, 1.6f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round }) { float q = 4.5f * s, cx = rX.X + rX.Width / 2f, cy = rX.Y + rX.Height / 2f; g.DrawLine(k, cx - q, cy - q, cx + q, cy + q); g.DrawLine(k, cx + q, cy - q, cx - q, cy + q); }
        }
    }

    // Her bağlantı görev çubuğunda ana pencereden ayrı dursun
    static class GorevCubugu
    {
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)] struct PK { public Guid f; public uint pid; }
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)] struct PV { public ushort vt, r1, r2, r3; public IntPtr p, p2; }
        [System.Runtime.InteropServices.ComImport, System.Runtime.InteropServices.Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), System.Runtime.InteropServices.InterfaceType(System.Runtime.InteropServices.ComInterfaceType.InterfaceIsIUnknown)]
        interface IDepo { void Sayi(out uint n); void Sirada(uint i, out PK k); void Al(ref PK k, out PV v); void Koy(ref PK k, ref PV v); void Yaz(); }
        [System.Runtime.InteropServices.DllImport("shell32.dll")] static extern int SHGetPropertyStoreForWindow(IntPtr h, ref Guid g, out IDepo d);
        public static void Ayir(IntPtr h, string kimlik)
        {
            if (!Wv.Windows) return; try
            {
                var g = typeof(IDepo).GUID; IDepo d; if (SHGetPropertyStoreForWindow(h, ref g, out d) != 0) return; var k = new PK { f = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), pid = 5 };
                var v = new PV(); if (kimlik != null) { v.vt = 31; v.p = System.Runtime.InteropServices.Marshal.StringToCoTaskMemUni(kimlik); } d.Koy(ref k, ref v); d.Yaz(); if (v.p != IntPtr.Zero) System.Runtime.InteropServices.Marshal.FreeCoTaskMem(v.p); System.Runtime.InteropServices.Marshal.ReleaseComObject(d);
            }
            catch (Exception) { }
        }
    }

    // Pencerenin dışını saran görünmez şerit: ince çizgiyi tam tutturmak gerekmeden kenardan boyutlandırılır
    class TutmaSerit : Form
    {
        public static int En { get { return Ui.O(8); } } public Action Basla = () => { }, Bitti = () => { }; public Action<int, int, int> Cek = (k, x, y) => { }; int kenar; Point ilk;
        public TutmaSerit() { FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; AutoScaleMode = AutoScaleMode.None; BackColor = Color.Black; Opacity = 0.006; }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams { get { var p = base.CreateParams; p.ExStyle |= 0x08000000 | 0x80; return p; } }
        public void Sar(Rectangle r) { int e = En; Bounds = Rectangle.Inflate(r, e, e); var b = new Region(new Rectangle(0, 0, r.Width + 2 * e, r.Height + 2 * e)); b.Exclude(new Rectangle(e, e, r.Width, r.Height)); var es = Region; Region = b; if (es != null) es.Dispose(); }
        int Kenar(Point p) { int u = Ui.O(26); bool sol = p.X < u, sag = p.X >= Width - u, ust = p.Y < u, alt = p.Y >= Height - u; return ust && sol ? 4 : ust && sag ? 5 : alt && sol ? 7 : alt && sag ? 8 : p.X < En ? 1 : p.X >= Width - En ? 2 : p.Y < En ? 3 : 6; }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button != MouseButtons.Left) return; kenar = Kenar(e.Location); ilk = Cursor.Position; Capture = true; Basla(); }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (kenar != 0) { var s = Cursor.Position; Cek(kenar, s.X - ilk.X, s.Y - ilk.Y); return; } int k = Kenar(e.Location);
            Cursor = k < 3 ? Cursors.SizeWE : k == 3 || k == 6 ? Cursors.SizeNS : k == 4 || k == 8 ? Cursors.SizeNWSE : Cursors.SizeNESW;
        }
        void Son() { if (kenar == 0) return; kenar = 0; Bitti(); }
        protected override void OnMouseUp(MouseEventArgs e) { Capture = false; Son(); }
        protected override void OnMouseCaptureChanged(EventArgs e) { base.OnMouseCaptureChanged(e); if (!Capture) Son(); }
    }

    class Oturum : Form
    {
        readonly TutmaSerit serit = new TutmaSerit(); Rectangle cekIlk;
        void SeritYer() { if (kapali || !serit.IsHandleCreated) return; bool g = !tam && WindowState == FormWindowState.Normal; if (g) serit.Sar(Bounds); if (serit.Visible != g) { if (g) serit.Show(this); else serit.Hide(); } }
        void Cek(int k, int dx, int dy)
        {
            var b = cekIlk; var r = new RECT { L = b.Left, T = b.Top, R = b.Right, B = b.Bottom }; if (k == 1 || k == 4 || k == 7) r.L += dx; if (k == 2 || k == 5 || k == 8) r.R += dx; if (k >= 3 && k <= 5) r.T += dy; if (k >= 6) r.B += dy;
            if (c != null && c.W > 0) OranKoru(ref r, k, c.W, c.H); Bounds = Rectangle.FromLTRB(r.L, r.T, r.R, r.B); Update();
        }
        void BoyutBitti() { boyutluyor = false; if (c != null && !tam && Size != ilkBoy) { ekran.Olcek = 0; oran = (Width - 2.0 * Cizgi) / c.W; Ayar.Yaz("Oran", ((int)Math.Round(oran * 100)).ToString()); } Yerlestir(); KutuYer(); }
        static int gorevNo; protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); GorevCubugu.Ayir(Handle, "Onsel.VNC-SEL.Baglanti." + Interlocked.Increment(ref gorevNo)); }
        protected override void OnFormClosed(FormClosedEventArgs e) { if (IsHandleCreated) GorevCubugu.Ayir(Handle, null); base.OnFormClosed(e); }
        const long Kendiliginden = 100L << 20; // bu boya kadar dosyalar sormadan gider/gelir
        readonly Kayitli pc; readonly EkranKutu ekran = new EkranKutu(); readonly Panel alan = new Panel(); readonly Label bilgi; readonly Kutular kutu = new Kutular(); readonly AktarimForm gost = new AktarimForm(); volatile bool kapali; Istemci c; int kalite, boyW, boyH; double oran; bool tam; Rectangle eskiYer; readonly Acilir liste = new Acilir(); static int Cizgi { get { return Ui.O(3); } } // kenardaki ince siyah tutma çizgisi
        public Oturum(Kayitli k)
        {
            pc = k; int.TryParse(Ayar.Oku("Goruntu", "1"), out kalite); AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.None; Text = k.Baslik + " - VNC-SEL"; Icon = Logo.Ikon(); BackColor = Color.Black; Padding = new Padding(Cizgi); MinimumSize = new Size(Ui.O(240), Ui.O(120)); Font = new Font("Segoe UI", 9.5f); StartPosition = FormStartPosition.Manual; liste.Kapandi = () => { kutu.Acik = -1; }; int or; int.TryParse(Ayar.Oku("Oran", "0"), out or); oran = or / 100.0;
            var ca = Screen.FromPoint(Cursor.Position).WorkingArea; var b0 = new Size(Math.Min(ca.Width, Ui.O(720)), Math.Min(ca.Height, Ui.O(405))); Bounds = new Rectangle(new Point(ca.X + (ca.Width - b0.Width) / 2, ca.Y + (ca.Height - b0.Height) / 2), b0);
            bilgi = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Color.White, BackColor = Color.FromArgb(20, 24, 31), Font = new Font("Segoe UI", 13f), Text = k.Baslik + "\nBağlanıyor..." };
            alan.Dock = DockStyle.Fill; alan.Controls.Add(ekran); Controls.Add(bilgi); Controls.Add(alan); bilgi.BringToFront();
            ekran.TamEkran = () => TamEkran(!tam); ekran.Yapistir = YapistirBasildi; ekran.FareOynadi = p => { if (tam) KutuGoster(p); };
            Action<string[]> birak = y => { if (c == null) return; if (!c.DosyaVar) { Not("Karşıdaki Server dosya almıyor, yenisini kur", 5000); return; } if (y != null && y.Length > 0) Hazirla(y, 1); };
            ekran.Disari = () => { if (c == null || !c.DosyaVar || tam) return; cekBas = Environment.TickCount | 1; c.Dosya.SurukleIste(); };
            if (EkranKutu.Yonetici) ekran.Birakildi = birak; // yönetici olarak açıldıysa Windows normal sürüklemeyi engeller
            else { ekran.AllowDrop = true; ekran.DragEnter += (s, e) => e.Effect = c != null && !disariBirakiliyor && e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None; ekran.DragOver += (s, e) => e.Effect = c != null && !disariBirakiliyor && e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None; ekran.DragDrop += (s, e) => birak(e.Data.GetData(DataFormats.FileDrop) as string[]); }
            ekran.Tiklandi = () => { liste.Kapa(); sonAcik = -1; }; Deactivate += (s, e) => { if (!liste.Bounds.Contains(Cursor.Position)) liste.Kapa(); }; kutu.Basildi = Basildi; kutu.Tasindi = (x, y) => { if (!tam) Location = new Point(Left + x, Top + y); }; gost.Yerlestir = GostYer; LocationChanged += (s, e) => { KutuYer(); SeritYer(); }; SizeChanged += (s, e) => { KutuYer(); Yerlestir(); SeritYer(); };
            serit.Basla = () => { Activate(); cekIlk = Bounds; ilkBoy = Size; boyutluyor = true; }; serit.Cek = Cek; serit.Bitti = BoyutBitti;
            Shown += (s, e) => { KutuYer(); serit.Sar(Bounds); serit.Show(this); kutu.Show(this); new Thread(Dongu) { IsBackground = true }.Start(); }; FormClosing += (s, e) => { kapali = true; panoSaat.Stop(); Pano.Degisti -= PanoYolla; if (c != null) c.Dispose(); };
            Deactivate += (s, e) => etkin = false; panoSaat.Tick += (s, e) => PanoYolla(); panoSaat.Start(); Activated += (s, e) => { etkin = true; if (!bilgi.Visible) ekran.Focus(); PanoYolla(); }; Pano.Degisti += PanoYolla;
        }
        protected override CreateParams CreateParams { get { var p = base.CreateParams; p.Style |= 0x20000 | 0x80000; return p; } } // görev çubuğundan küçültülebilsin

        // ---- kutular ----
        void Basildi(int i)
        {
            if (i != Kutular.ORAN && i != Kutular.KALITE) { liste.Kapa(); sonAcik = -1; }
            if (i == Kutular.CAD) { CtrlAltDel(); ekran.Focus(); } else if (i == Kutular.KUCULT) { ekran.HepsiniBirak(); WindowState = FormWindowState.Minimized; } else if (i == Kutular.KAPAT) Close();
            else
            {
                if (liste.Visible) { liste.Kapa(); if (sonAcik == i) { sonAcik = -1; return; } } sonAcik = i; kutu.Acik = i; var yer = kutu.RectangleToScreen(Kutular.Yer(i));
                if (i == Kutular.KALITE) liste.Ac(this, new[] { "Hızlı", "Otomatik", "Kayıpsız" }, kalite, yer, v => { kalite = v; Ayar.Yaz("Goruntu", v.ToString()); if (c != null) { c.Kalite = v; c.Kodlar(); c.Iste(false); } ekran.Focus(); });
                else liste.Ac(this, new[] { "Sığdır", "%100", "%75", "%50", "Tam ekran" }, tam ? 4 : Array.IndexOf(Oranlar, (int)Math.Round(oran * 100)), yer, v => { if (v == 4) { TamEkran(!tam); return; } oran = Oranlar[v] / 100.0; Ayar.Yaz("Oran", Oranlar[v].ToString()); if (tam) TamEkran(false); else Boyutla(); });
            }
        }
        static readonly int[] Oranlar = { 0, 100, 75, 50 }; int sonAcik = -1;

        // ---- kenardan boyutlandırma, oran sabit ----
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x84 && !tam && WindowState == FormWindowState.Normal)
            {
                long l = m.LParam.ToInt64(); int x = (short)(l & 0xFFFF) - Left, y = (short)((l >> 16) & 0xFFFF) - Top, k = Cizgi, u = Ui.O(18); if (x < k || y < k || x >= Width - k || y >= Height - k)
                { bool sol = x < u, sag = x >= Width - u, ust = y < u, alt = y >= Height - u; int h = ust && sol ? 13 : ust && sag ? 14 : alt && sol ? 16 : alt && sag ? 17 : x < k ? 10 : x >= Width - k ? 11 : y < k ? 12 : 15; m.Result = (IntPtr)h; return; }
            }
            if (m.Msg == 0x214 && c != null && c.W > 0)
            {
                var r = (RECT)System.Runtime.InteropServices.Marshal.PtrToStructure(m.LParam, typeof(RECT)); OranKoru(ref r, m.WParam.ToInt32(), c.W, c.H); System.Runtime.InteropServices.Marshal.StructureToPtr(r, m.LParam, false); m.Result = (IntPtr)1; return;
            }
            if (m.Msg == 0x231) { boyutluyor = true; ilkBoy = Size; } // boyutlandırma / taşıma başladı
            base.WndProc(ref m); if (m.Msg == 0x232) BoyutBitti();
        }
        bool boyutluyor; Size ilkBoy;
        void OranKoru(ref RECT r, int kenar, int rw, int rh)
        {
            int p = 2 * Cizgi, w = r.R - r.L - p, h = r.B - r.T - p; bool dik = kenar == 3 || kenar == 6; if (dik) w = (int)Math.Round((double)h * rw / rh);
            w = Math.Max(MinimumSize.Width, Math.Max(w, (int)Math.Ceiling((double)MinimumSize.Height * rw / rh))); h = (int)Math.Round((double)w * rh / rw);
            if (kenar == 1 || kenar == 4 || kenar == 7) r.L = r.R - w - p; else r.R = r.L + w + p; if (kenar == 3 || kenar == 4 || kenar == 5) r.T = r.B - h - p; else r.B = r.T + h + p;
        }
        void KutuYer()
        {
            if (WindowState == FormWindowState.Minimized) return; liste.Kapa(); int pay = UstForm.Pay, en = Kutular.En, by = Kutular.Boyu, y = Top + (Height - by) / 2, x = Right + Ui.O(8); var ek = Screen.FromControl(this).Bounds; y = Math.Max(ek.Top + Ui.O(4), Math.Min(y, ek.Bottom - by - Ui.O(4))); bool sigar = false;
            if (!tam) foreach (var s in Screen.AllScreens) { var k = Rectangle.Intersect(s.Bounds, new Rectangle(x, y, en, by)); if (k.Width >= en && k.Height >= by) sigar = true; }
            if (!sigar) x = Math.Min(Right, ek.Right) - en - Ui.O(8); kutu.Location = new Point(x - pay, y - pay); if (gost.Visible) GostYer(); // dışarıda yer yoksa kenarın içinde durur
        }
        void KutuGoster(Point p) { if (liste.Visible) return; var s = ekran.PointToScreen(p); bool dikey = s.Y >= kutu.Top - Ui.O(20) && s.Y <= kutu.Bottom + Ui.O(20); if (!kutu.Visible) { if (dikey && s.X >= Right - 2) { KutuYer(); kutu.Show(this); } } else if (s.X < kutu.Left - Ui.O(24) || !dikey) kutu.Hide(); }
        void GostYer() { gost.Location = new Point(Left + (Width - gost.Width) / 2, Bottom - gost.Height - Ui.O(10)); }
        void CtrlAltDel() { if (c == null) return; c.Tus(0x1D, 0xFFE3, true); c.Tus(0x38, 0xFFE9, true); c.Tus(0xD3, 0xFFFF, true); c.Tus(0xD3, 0xFFFF, false); c.Tus(0x38, 0xFFE9, false); c.Tus(0x1D, 0xFFE3, false); }

        // ---- pencere boyu: karşının ekranı kadar, çerçevesiz ----
        void Boyutla()
        {
            if (c == null || tam || WindowState == FormWindowState.Minimized) return; var ca = Screen.FromControl(this).WorkingArea; int cz = 2 * Cizgi, pay = Kutular.En + Ui.O(16), enW = ca.Width - pay - cz, enH = ca.Height - cz; double fit = Math.Min(enW * 0.96 / c.W, enH * 0.94 / c.H), o = oran > 0 ? oran : Math.Min(1, fit); if (oran > 0 && Array.IndexOf(Oranlar, (int)Math.Round(oran * 100)) < 0) o = Math.Min(o, Math.Min((double)enW / c.W, (double)enH / c.H)); // elle verilen boy ekrana sığdırılır
            int w = (int)Math.Round(c.W * o) + cz, h = (int)Math.Round(c.H * o) + cz; bool sigar = w <= ca.Width && h <= ca.Height; ekran.Olcek = sigar ? 0 : o; w = Math.Min(w, ca.Width); h = Math.Min(h, ca.Height); int genis = w + pay <= ca.Width ? w + pay : w;
            Bounds = new Rectangle(ca.X + (ca.Width - genis) / 2, ca.Y + (ca.Height - h) / 2, w, h); Yerlestir(); KutuYer(); ekran.Focus();
        }
        void Yerlestir()
        {
            if (c == null || ekran.Olcek <= 0) { alan.AutoScroll = false; ekran.Bounds = new Rectangle(Point.Empty, alan.ClientSize); }
            else { int w = (int)Math.Round(c.W * ekran.Olcek), h = (int)Math.Round(c.H * ekran.Olcek); alan.AutoScroll = true; ekran.Bounds = new Rectangle(alan.AutoScrollPosition.X, alan.AutoScrollPosition.Y, Math.Max(w, alan.ClientSize.Width), Math.Max(h, alan.ClientSize.Height)); }
            ekran.Invalidate();
        }
        void UzakBoyut() { if (c == null) return; if (c.W != boyW || c.H != boyH) { boyW = c.W; boyH = c.H; Boyutla(); } Yerlestir(); }
        void TamEkran(bool ac)
        {
            if (ac == tam) return; ekran.HepsiniBirak(); if (ac) eskiYer = Bounds; tam = ac; Padding = new Padding(ac ? 0 : Cizgi); ekran.Yakala = ac; ekran.Olcek = 0; liste.Kapa();
            if (ac) { kutu.Hide(); Bounds = Screen.FromControl(this).Bounds; } else { Bounds = eskiYer; Boyutla(); if (!kutu.Visible) kutu.Show(this); }
            Yerlestir(); KutuYer(); SeritYer(); ekran.Focus();
        }

        // ---- pano ve dosyalar ----
        bool etkin; readonly System.Windows.Forms.Timer panoSaat = new System.Windows.Forms.Timer { Interval = 300 };
        int panoSira = -1, hazirNo; List<DosyaKaydi> bekleyen; bool yapistir; uint giden; bool gidenVar; Istemci gidenC; long gidenTop; int gidenSay; volatile int inen;
        void PanoYolla()
        {
            if (kapali || c == null || !etkin || panoSira == Pano.Sira) return; panoSira = Pano.Sira; if (Pano.Metin != null) { bekleyen = null; hazirNo++; c.Pano(Pano.Metin); } else if (Pano.Dosyalar != null && c.DosyaVar) Hazirla(Pano.Dosyalar, 0);
        }
        void Hazirla(string[] yollar, int hedef)
        {
            int no = ++hazirNo; bekleyen = null; hazirlaniyor = hedef == 0; new Thread(() =>
            {
                List<DosyaKaydi> l = null; string h = null; try { l = Aktarim.Listele(yollar, () => kapali || no != hazirNo); } catch (OperationCanceledException) { return; } catch (Exception e) { h = e.Message; }
                Ui_(() => { if (no != hazirNo) return; hazirlaniyor = false; if (h != null) { yapistir = false; Not("Dosyalar okunamadı: " + h, 5000); return; } if (l.Count == 0) { yapistir = false; return; } if (hedef == 1 || yapistir || Aktarim.Topla(l) <= Kendiliginden) Yolla(l, hedef); else { bekleyen = l; gost.Goster(this, Ozet(Aktarim.DosyaSay(l), Aktarim.Topla(l)) + " kopyalandı", -1, "Gönder", () => { if (bekleyen != null) Yolla(bekleyen, 0); }, null, 12000); } });
            }) { IsBackground = true }.Start();
        }
        bool hazirlaniyor; static string Ozet(int n, long b) { return n + " dosya, " + Aktarim.BoyYaz(b); }
        void Not(string s, int ms) { gost.Goster(this, s, -1, null, null, null, ms); }
        void Yolla(List<DosyaKaydi> l, int hedef)
        {
            bekleyen = null; if (c == null || !c.DosyaVar) return; if (gidenVar && gidenC != null) gidenC.Dosya.IptalEt(giden); gidenC = c; gidenTop = Math.Max(1, Aktarim.Topla(l)); gidenSay = Aktarim.DosyaSay(l); gidenVar = true; gidenHedef = hedef; giden = c.Dosya.TeklifEt(l, hedef); sonCiz = 0; if (gidenTop > 5 << 20 || hedef == 1) GidenCiz(0);
        }
        int gidenHedef; int sonCiz;
        void GidenCiz(long n) { var ci = gidenC; var id = giden; gost.Goster(this, "Gönderiliyor: " + Ozet(gidenSay, gidenTop), (double)n / gidenTop, null, null, () => { yapistir = false; if (ci != null) ci.Dosya.IptalEt(id); }, 0); }
        bool YapistirBasildi()
        {   // Ctrl+V: pano henüz karşıya gitmediyse önce gönder, bitince yapıştır
            if (c == null || !c.DosyaVar) return false; if (hazirlaniyor) { yapistir = true; return true; } if (bekleyen != null) { yapistir = true; Yolla(bekleyen, 0); return true; } if (gidenVar && gidenHedef == 0) { yapistir = true; return true; } return false;
        }
        void DosyaBagla(Istemci i)
        {
            i.Dosya.Okundu = (id, n) => { int t = Environment.TickCount; if (t - sonCiz < 80) return; sonCiz = t; Ui_(() => { if (gidenVar && id == giden && i == gidenC && gost.Visible) GidenCiz(n); }); };
            i.Dosya.BittiGeldi = (id, ok, s) => Ui_(() =>
            {
                if (!gidenVar || id != giden || i != gidenC) return; gidenVar = false; bool y = yapistir; yapistir = false; if (!ok) { Not(s == "İptal edildi" ? s : "Gönderilemedi: " + s, 5000); return; }
                if (s != "") Not(s, 5000); else if (gidenHedef == 1) Not("Karşının masaüstüne kondu", 3000); else if (gidenTop > 5 << 20 && !y) Not("Gönderildi, karşıda yapıştırabilirsin", 4000); else gost.Kapa();
                if (y && etkin) { c.Tus(0x1D, 0xFFE3, true); c.Tus(0x2F, 0x76, true); c.Tus(0x2F, 0x76, false); c.Tus(0x1D, 0xFFE3, false); }
            });
            i.Dosya.TeklifGeldi = t => Ui_(() => { if (i != c || t.Sayi < 0) return; inen++; if (cekBas != 0 && Environment.TickCount - cekBas < 5000) { cekBas = 0; ekran.FareBirak(); Indir(i, t, true); return; } cekBas = 0; if (t.Toplam <= Kendiliginden) Indir(i, t); else gost.Goster(this, "Karşıda " + Ozet(t.Sayi, t.Toplam) + " kopyalandı", -1, "İndir", () => Indir(i, t), null, 20000); });
        }
        int cekBas; bool disariBirakiliyor;
        // Karşıdan sürüklenen dosyalar indi: fare hâlâ basılıysa bırakılan yere, bırakıldıysa masaüstüne
        void DisariVer(List<string> ust)
        {
            if (MouseButtons == MouseButtons.Left)
            {
                gost.Kapa(); disariBirakiliyor = true; DragDropEffects s; try { ekran.Capture = false; s = ekran.DoDragDrop(new DataObject(DataFormats.FileDrop, ust.ToArray()), DragDropEffects.Copy); } finally { disariBirakiliyor = false; }
                if (s != DragDropEffects.None) Not("Kopyalandı", 2500); return;
            }
            Not("Masaüstüne konuyor...", 0); new Thread(() =>
            {
                string h = null; try { var m = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory); foreach (var y in ust) { var ad = Path.GetFileName(y); bool k = Directory.Exists(y); var hd = Path.Combine(m, ad); for (int j = 2; File.Exists(hd) || Directory.Exists(hd); j++) hd = Path.Combine(m, k ? ad + " (" + j + ")" : Path.GetFileNameWithoutExtension(ad) + " (" + j + ")" + Path.GetExtension(ad)); Kopyala(y, hd, k); } } catch (Exception e) { h = e.Message; }
                Ui_(() => Not(h == null ? "Masaüstüne kondu" : "Masaüstüne konamadı: " + h, h == null ? 3000 : 5000));
            }) { IsBackground = true }.Start();
        }
        static void Kopyala(string a, string b, bool klasor) { if (!klasor) { File.Copy(a, b); return; } Directory.CreateDirectory(b); foreach (var f in Directory.GetFiles(a)) File.Copy(f, Path.Combine(b, Path.GetFileName(f))); foreach (var k in Directory.GetDirectories(a)) Kopyala(k, Path.Combine(b, Path.GetFileName(k)), true); }
        void Indir(Istemci i, Teklif t, bool disari = false)
        {
            int no = ++inen; bool iptal = false; bool ciz = t.Toplam > 5 << 20; Action<long> goster = n => gost.Goster(this, "İndiriliyor: " + Ozet(t.Sayi, t.Toplam), (double)n / Math.Max(1, t.Toplam), null, null, () => iptal = true, 0); if (ciz) goster(0); else gost.Kapa();
            new Thread(() =>
            {
                try
                {
                    Aktarim.Temizle(Pano.Kok, Pano.SonKok); var kok = Path.Combine(Pano.Kok, Guid.NewGuid().ToString("N")); Directory.CreateDirectory(kok); List<string> ust; int at, son = 0; i.Dosya.Indir(t, kok, () => null, n => { int z = Environment.TickCount; if (!ciz || z - son < 80) return; son = z; Ui_(() => { if (no == inen && !iptal) goster(n); }); }, () => kapali || iptal || no != inen, out ust, out at);
                    Ui_(() => { if (no != inen || ust.Count == 0) return; Pano.SonKok = kok; if (disari) { DisariVer(ust); return; } Pano.DosyaKoy(ust); panoSira = Pano.Sira; if (at > 0) Not(at + " dosya alınamadı, diğerleri hazır", 5000); else Not("Hazır, istediğin yere yapıştırabilirsin", 3000); });
                }
                catch (OperationCanceledException) { if (iptal) Ui_(() => Not("İptal edildi", 2500)); }
                catch (Exception e) { Ui_(() => Not("İndirilemedi: " + e.Message, 5000)); }
            }) { IsBackground = true }.Start();
        }

        // ---- bağlantı ----
        void Ui_(Action a) { if (kapali) return; try { BeginInvoke((Action)(() => { if (!kapali) a(); })); } catch (InvalidOperationException) { } }
        void Yaz(string s) { Ui_(() => { bilgi.Text = pc.Baslik + "\n" + s; bilgi.Visible = true; bilgi.BringToFront(); }); }
        void Dongu()
        {
            var denenecek = new List<string>(); if (!string.IsNullOrEmpty(pc.Parola)) denenecek.Add(pc.Parola); var st = Ayarlar.StandartParola; if (st != "" && !denenecek.Contains(st)) denenecek.Add(st); if (denenecek.Count == 0) denenecek.Add(null); // parola bilinmiyor: sorulacak
            bool baglandi = false, sakla = false; int kopma = 0, sira = 0, anahtar = 0; System.Numerics.BigInteger[] anahtarlar = null;
            while (!kapali)
            {
                var i = new Istemci { Kalite = kalite, Us = (anahtarlar = anahtarlar ?? OzelSifre.Hepsi)[anahtar] };
                try
                {
                    int port = pc.Port > 0 ? pc.Port : Kesif.PortSor(pc.Ip); i.Cizildi = r => Ui_(() => ekran.Kirlet(r)); i.Boyutlandi = () => Ui_(UzakBoyut); i.PanoGeldi = s => Ui_(() => { if (s == Pano.Metin || s == "") return; Pano.MetinKoy(s); panoSira = Pano.Sira; }); i.ImlecGeldi = (w, h, x, y, p, m) => Ui_(() => ekran.Imlec(w, h, x, y, p, m)); DosyaBagla(i);
                    i.DosyaHazir = () => Ui_(() => { if (i == c) { panoSira = Pano.Dosyalar != null ? -1 : panoSira; PanoYolla(); } });
                    i.Baglan(pc.Ip, port, denenecek[sira]); baglandi = true; kopma = 0; var iyi = denenecek[sira]; denenecek.Clear(); denenecek.Add(iyi); sira = 0; if (sakla) { pc.Parola = iyi; sakla = false; } Ui_(() => Liste.Kaydet(pc));
                    var i2 = i; Ui_(() => { c = i2; ekran.C = i2; bilgi.Visible = false; UzakBoyut(); ekran.Focus(); panoSira = -1; PanoYolla(); Text = pc.Baslik + " (" + pc.Ip + ") - VNC-SEL" + (i2.Guvenli ? "" : " - şifresiz bağlantı"); });
                    i.Calis();
                }
                catch (AnahtarHatasi e) { i.Dispose(); if (++anahtar < anahtarlar.Length) continue; Yaz(e.Message); return; }
                catch (ParolaHatasi)
                {
                    if (++sira < denenecek.Count) { i.Dispose(); continue; }
                    string p = null; bool h = false; try { Invoke((Action)(() => { using (var f = new ParolaForm(pc.Baslik, "Bu bilgisayarın parolası", true)) if (f.ShowDialog(this) == DialogResult.OK) { p = f.K.Text; h = f.Hatirla.Checked; } })); } catch (InvalidOperationException) { return; }
                    if (p == null) { Ui_(Close); return; } denenecek.Clear(); denenecek.Add(p); sira = 0; sakla = h; Yaz("Bağlanıyor..."); i.Dispose(); continue;
                }
                catch (Exception e)
                {
                    if (kapali) return; if (!baglandi) { Yaz(e is EndOfStreamException ? "Karşı taraf bağlantıyı kapattı.\nÇok yanlış parola denendiyse 5 dakika bekle." : e.Message + "\n\nBilgisayar açık mı, Server kurulu mu?"); i.Dispose(); return; }
                    if (++kopma > 40) { Yaz("Bağlantı koptu."); i.Dispose(); return; }
                }
                i.Dispose(); if (kapali) return; Ui_(() => { gidenVar = yapistir = hazirlaniyor = false; bekleyen = null; hazirNo++; gost.Kapa(); }); Yaz("Bağlantı koptu, yeniden bağlanılıyor..."); Thread.Sleep(1200);
            }
        }
    }
}
