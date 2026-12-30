using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace VncSel
{
    static class Wv
    {
        [DllImport("gdi32.dll")] public static extern int SetStretchBltMode(IntPtr d, int m);
        [DllImport("gdi32.dll")] public static extern bool SetBrushOrgEx(IntPtr d, int x, int y, IntPtr p);
        [StructLayout(LayoutKind.Sequential)] public struct BASLIK { public int Size, Width, Height; public short Planes, BitCount; public int a, b, c, d, e, f, g; }
        [DllImport("gdi32.dll")] public static extern int StretchDIBits(IntPtr d, int x, int y, int w, int h, int sx, int sy, int sw, int sh, IntPtr bits, ref BASLIK b, uint u, uint rop);
        [DllImport("user32.dll")] public static extern int ToUnicode(uint vk, uint sc, byte[] st, [Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int n, uint f);
        public delegate IntPtr Kanca(int n, IntPtr w, IntPtr l);
        [DllImport("user32.dll", EntryPoint = "SetWindowsHookExW", SetLastError = true)] public static extern IntPtr SetWindowsHookEx(int id, Kanca k, IntPtr m, uint t);
        [DllImport("user32.dll")] public static extern bool UnhookWindowsHookEx(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr CallNextHookEx(IntPtr h, int n, IntPtr w, IntPtr l);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr GetModuleHandle(string s);
        [StructLayout(LayoutKind.Sequential)] public struct ICONINFO { public int fIcon, x, y; public IntPtr maske, renk; }
        [DllImport("user32.dll")] public static extern bool GetIconInfo(IntPtr h, out ICONINFO i);
        [DllImport("user32.dll")] public static extern IntPtr CreateIconIndirect(ref ICONINFO i);
        [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr h);
        [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr h);
        public static readonly bool Windows = Environment.OSVersion.Platform == PlatformID.Win32NT;
    }

    unsafe class EkranKutu : Control
    {
        public Istemci C; public double Olcek; public bool Yakala; public Func<bool> Yapistir = () => false; int dugme; readonly Dictionary<int, uint> basili = new Dictionary<int, uint>(); Wv.Kanca kanca; IntPtr kancaH; public Action TamEkran = () => { }; public Action<Point> FareOynadi = p => { }; Cursor uzakImlec; IntPtr imlecH;
        public EkranKutu() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.Opaque | ControlStyles.Selectable, true); SetStyle(ControlStyles.OptimizedDoubleBuffer, false); TabStop = true; ImeMode = ImeMode.Disable; }
        public Rectangle Alan()
        {
            var c = C; if (c == null || c.W == 0) return Rectangle.Empty; int w = c.W, h = c.H;
            double o = Olcek > 0 ? Olcek : Math.Min((double)Width / w, (double)Height / h); if (Olcek <= 0 && Math.Abs(w * o - w) < 3 && Math.Abs(h * o - h) < 3) o = 1; w = Math.Max(1, (int)Math.Round(w * o)); h = Math.Max(1, (int)Math.Round(h * o));
            return new Rectangle(Math.Max(0, (Width - w) / 2), Math.Max(0, (Height - h) / 2), w, h);
        }
        public void Kirlet(Rectangle r)
        {
            var c = C; var a = Alan(); if (c == null || a.IsEmpty) return; double sx = (double)a.Width / c.W, sy = (double)a.Height / c.H; int x = a.X + (int)(r.X * sx) - 2, y = a.Y + (int)(r.Y * sy) - 2; Invalidate(new Rectangle(x, y, (int)(r.Width * sx) + 5, (int)(r.Height * sy) + 5));
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; var a = Alan(); var c = C; if (a.IsEmpty) { g.Clear(Color.FromArgb(20, 24, 31)); return; }
            using (var bol = new Region(ClientRectangle)) { bol.Exclude(a); using (var f = new SolidBrush(Color.FromArgb(20, 24, 31))) g.FillRegion(f, bol); }
            lock (c.Kilit) fixed (uint* p = c.Resim)
            {
                if (Wv.Windows)
                {
                    var clip = g.VisibleClipBounds; var dc = g.GetHdc(); // GDI+ kırpması Hdc'ye geçmez; WM_PAINT bölgesi geçerlidir
                    var b = new Wv.BASLIK { Size = 40, Width = c.W, Height = -c.H, Planes = 1, BitCount = 32 }; Wv.SetStretchBltMode(dc, a.Width == c.W && a.Height == c.H ? 3 : 4); Wv.SetBrushOrgEx(dc, 0, 0, IntPtr.Zero); Wv.StretchDIBits(dc, a.X, a.Y, a.Width, a.Height, 0, 0, c.W, c.H, (IntPtr)p, ref b, 0, 0x00CC0020); g.ReleaseHdc(dc);
                }
                else using (var b = new Bitmap(c.W, c.H, c.W * 4, PixelFormat.Format32bppRgb, (IntPtr)p)) { g.InterpolationMode = InterpolationMode.Bilinear; g.DrawImage(b, a); }
            }
        }
        protected override void OnResize(EventArgs e) { Invalidate(); base.OnResize(e); }

        void Yolla(Point p, int d) { var c = C; var a = Alan(); if (c == null || a.IsEmpty) return; int x = Math.Max(0, Math.Min(c.W - 1, (int)((long)(p.X - a.X) * c.W / a.Width))), y = Math.Max(0, Math.Min(c.H - 1, (int)((long)(p.Y - a.Y) * c.H / a.Height))); c.Fare(x, y, d); }
        static int D(MouseButtons b) { return b == MouseButtons.Left ? 1 : b == MouseButtons.Middle ? 2 : b == MouseButtons.Right ? 4 : 0; }
        Point sonP; protected override void OnMouseMove(MouseEventArgs e) { FareOynadi(e.Location); if (e.Location == sonP) return; sonP = e.Location; Yolla(e.Location, dugme); if (dugme == 1 && !cekildi && !Rectangle.Inflate(ClientRectangle, 10, 10).Contains(e.Location)) { cekildi = true; Disari(); } }
        public Action Tiklandi = () => { }; protected override void OnMouseDown(MouseEventArgs e) { Focus(); Tiklandi(); dugme |= D(e.Button); cekildi = false; Yolla(e.Location, dugme); }
        // Dosya sürüklerken pencerenin dışına çıkıldı
        public Action Disari = () => { }; bool cekildi; public void FareBirak() { if (dugme == 0) return; dugme = 0; Yolla(sonP, 0); }
        protected override void OnMouseUp(MouseEventArgs e) { dugme &= ~D(e.Button); Yolla(e.Location, dugme); }
        int teker; protected override void OnMouseWheel(MouseEventArgs e) { teker += e.Delta; while (Math.Abs(teker) >= 120) { int b = teker > 0 ? 8 : 16; teker -= Math.Sign(teker) * 120; Yolla(e.Location, dugme | b); Yolla(e.Location, dugme); } }

        // ---- yönetici olarak açıkken sürükle-bırak ----
        public static readonly bool Yonetici = YoneticiMi(); public Action<string[]> Birakildi;
        static bool YoneticiMi() { try { using (var k = System.Security.Principal.WindowsIdentity.GetCurrent()) return Wv.Windows && new System.Security.Principal.WindowsPrincipal(k).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator); } catch { return false; } }
        [DllImport("shell32.dll")] static extern void DragAcceptFiles(IntPtr h, bool a);
        [DllImport("shell32.dll")] static extern void DragFinish(IntPtr d);
        [DllImport("shell32.dll", EntryPoint = "DragQueryFileW", CharSet = CharSet.Unicode)] static extern uint DragQueryFile(IntPtr d, uint i, StringBuilder s, uint n);
        [DllImport("user32.dll")] static extern bool ChangeWindowMessageFilterEx(IntPtr h, uint m, uint a, IntPtr p);
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); if (Birakildi == null || !Wv.Windows) return; try { foreach (uint m in new uint[] { 0x233, 0x4A, 0x49 }) ChangeWindowMessageFilterEx(Handle, m, 1, IntPtr.Zero); } catch { } DragAcceptFiles(Handle, true); }
        void BirakAl(IntPtr d) { var l = new List<string>(); try { uint n = DragQueryFile(d, 0xFFFFFFFF, null, 0); for (uint i = 0; i < n; i++) { var s = new StringBuilder((int)DragQueryFile(d, i, null, 0) + 1); DragQueryFile(d, i, s, (uint)s.Capacity); l.Add(s.ToString()); } } finally { DragFinish(d); } if (Birakildi != null) Birakildi(l.ToArray()); }

        // ---- klavye ----
        public override bool PreProcessMessage(ref Message m) { return false; }
        protected override void WndProc(ref Message m)
        {
            if (Wv.Windows && (m.Msg == 0x100 || m.Msg == 0x101 || m.Msg == 0x104 || m.Msg == 0x105))
            {
                long l = m.LParam.ToInt64(); int vk = (int)m.WParam.ToInt64(), sc = (int)(l >> 16) & 0xFF; bool bas = m.Msg == 0x100 || m.Msg == 0x104; if ((int)YerelTus.GetMessageExtraInfo().ToInt64() == YerelTus.Isaret) { m.Result = IntPtr.Zero; return; } if (sc == 0 && vk != 0xE7) { Sira.Ekle(vk, bas); m.Result = IntPtr.Zero; return; }
                if (vk == 0x2C && !bas) Tus(vk, 0x37, true, true); Tus(vk, sc, (l & (1 << 24)) != 0, bas); m.Result = IntPtr.Zero; return;
            }
            if (m.Msg == 0x233) { BirakAl(m.WParam); m.Result = IntPtr.Zero; return; }
            if (m.Msg == 0x102 || m.Msg == 0x106) return; base.WndProc(ref m);
        }
        bool Basili(int kod) { return basili.ContainsKey(kod); }
        public void Tus(int vk, int sc, bool uz, bool bas)
        {
            if (vk == 0xE7 || sc == 0) return; int kod = vk == 0x13 ? 0xC6 : vk == 0x90 ? 0x45 : vk == 0x2C ? 0xB7 : (sc & 0x7F) | (uz && vk != 0x10 && vk != 0xA0 && vk != 0xA1 ? 0x80 : 0);
            if (kod == 0x1C && bas && (Basili(0x1D) || Basili(0x9D)) && Basili(0x38)) { TamEkran(); return; } // Ctrl+Alt+Enter
            if (C == null) return; uint ks; if (vk == 0x56 && bas && !Basili(kod) && (Basili(0x1D) || Basili(0x9D)) && !Basili(0x38) && !Basili(0xB8) && !Basili(0x2A) && !Basili(0x36) && Yapistir()) return; // Ctrl+V: önce dosyalar gitsin
            if (bas) { if (!basili.TryGetValue(kod, out ks)) ks = Keysym(vk, sc, uz); basili[kod] = ks; } else { if (!basili.TryGetValue(kod, out ks)) return; basili.Remove(kod); }
            C.Tus(kod, ks, bas);
        }
        public void HepsiniBirak() { foreach (var t in new List<KeyValuePair<int, uint>>(basili)) if (C != null) C.Tus(t.Key, t.Value, false); basili.Clear(); if (dugme != 0) { dugme = 0; Yolla(sonP, 0); } }
        uint Keysym(int vk, int sc, bool uz)
        {
            if (vk >= 0x70 && vk <= 0x7B) return (uint)(0xFFBE + vk - 0x70); if (vk >= 0x60 && vk <= 0x69) return (uint)(0xFFB0 + vk - 0x60);
            switch (vk)
            {
                case 8: return 0xFF08; case 9: return 0xFF09; case 13: return uz ? 0xFF8Du : 0xFF0Du; case 0x13: return 0xFF13; case 0x91: return 0xFF14; case 0x1B: return 0xFF1B; case 0x10: case 0xA0: case 0xA1: return 0xFFE1; case 0x11: case 0xA2: case 0xA3: return uz ? 0xFFE4u : 0xFFE3u; case 0x12: case 0xA4: case 0xA5: return uz ? 0xFFEAu : 0xFFE9u; case 0x14: return 0xFFE5; case 0x90: return 0xFF7F;
                case 0x5B: return 0xFFEB; case 0x5C: return 0xFFEC; case 0x5D: return 0xFF67; case 0x24: return 0xFF50; case 0x25: return 0xFF51; case 0x26: return 0xFF52; case 0x27: return 0xFF53; case 0x28: return 0xFF54; case 0x21: return 0xFF55; case 0x22: return 0xFF56; case 0x23: return 0xFF57; case 0x2D: return 0xFF63; case 0x2E: return 0xFFFF; case 0x2C: return 0xFF61; case 0x6A: return 0xFFAA; case 0x6B: return 0xFFAB; case 0x6D: return 0xFFAD; case 0x6E: return 0xFFAE; case 0x6F: return 0xFFAF;
            }
            var st = new byte[256]; bool ctrl = Basili(0x1D) || Basili(0x9D), altgr = Basili(0xB8); if (Basili(0x2A) || Basili(0x36)) st[0x10] = 0x80; if (Control.IsKeyLocked(Keys.CapsLock)) st[0x14] = 1; if (altgr) { st[0x11] = 0x80; st[0x12] = 0x80; }
            var s = new StringBuilder(8); int n = Wv.ToUnicode((uint)vk, (uint)sc, st, s, 8, 4); if (n < 0) return 0; if (n == 0 || s.Length == 0) return 0; uint c = s[0]; if (c < 32 && ctrl) return 0; return c < 0x100 ? c : 0x01000000 | c;
        }
        [StructLayout(LayoutKind.Sequential)] struct KB { public int vk, sc, f, t; public IntPtr e; }
        readonly Dictionary<int, int> yerel = new Dictionary<int, int>(); TusSirasi sira; TusSirasi Sira { get { return sira ?? (sira = new TusSirasi((vk, bas) => Tus(vk, YerelTus.Kod(vk), YerelTus.Uzun(vk), bas))); } }
        IntPtr KancaIs(int n, IntPtr w, IntPtr l)
        {
            if (n == 0 && Yakala && Focused)
            {
                var b = (KB)Marshal.PtrToStructure(l, typeof(KB)); int m = w.ToInt32(); bool bas = m == 0x100 || m == 0x104; if (b.sc == 0x21D) return (IntPtr)1; if ((int)b.e.ToInt64() == YerelTus.Isaret) return IntPtr.Zero;
                if ((b.f & 0x10) != 0 && b.sc == 0 && b.vk != 0xE7) { Sira.Ekle(b.vk, bas); return (IntPtr)1; }
                int y; if (!bas) { if (yerel.TryGetValue(b.vk, out y)) { yerel.Remove(b.vk); return (IntPtr)(y - 1); } }
                else
                {
                    if (yerel.TryGetValue(b.vk, out y)) return (IntPtr)(y - 1); // basılı tutuluyor
                    bool ct = Basili(0x1D) || Basili(0x9D), al = Basili(0x38), sh = Basili(0x2A) || Basili(0x36);
                    if (!Basili(0xB8) && (y = YerelTus.Bak(b.vk, ct, al, sh, Basili(0xDB) || Basili(0xDC))) != 0) { yerel[b.vk] = y; int vk = b.vk; if (y == 2) BeginInvoke((Action)(() => YerelTus.Birlikte(vk, ct, al, sh))); return (IntPtr)(y - 1); }
                }
                if ((b.f & 0x10) == 0 || b.sc != 0) { Tus(b.vk, b.sc & 0xFF, (b.f & 1) != 0, bas); return (IntPtr)1; }
            }
            return Wv.CallNextHookEx(kancaH, n, w, l);
        }
        protected override void OnGotFocus(EventArgs e) { if (Wv.Windows && kancaH == IntPtr.Zero) { kanca = KancaIs; kancaH = Wv.SetWindowsHookEx(13, kanca, Wv.GetModuleHandle(null), 0); } base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { KancaKapat(); yerel.Clear(); if (sira != null) sira.Sil(); HepsiniBirak(); base.OnLostFocus(e); }
        void KancaKapat() { if (kancaH != IntPtr.Zero) { Wv.UnhookWindowsHookEx(kancaH); kancaH = IntPtr.Zero; } }
        protected override void Dispose(bool d) { KancaKapat(); if (d) ImlecSil(); base.Dispose(d); }

        void ImlecSil() { Cursor = Cursors.Default; if (uzakImlec != null) { uzakImlec.Dispose(); uzakImlec = null; } if (imlecH != IntPtr.Zero) { Wv.DestroyIcon(imlecH); imlecH = IntPtr.Zero; } }
        public void Imlec(int w, int h, int x, int y, byte[] p, byte[] m)
        {
            if (!Wv.Windows) return; ImlecSil(); if (w == 0 || h == 0) return; int st = (w + 7) / 8, dolu = 0;
            using (var b = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            {
                var d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb); for (int i = 0; i < w * h; i++) { bool v = (m[i / w * st + i % w / 8] & (128 >> (i % w % 8))) != 0; if (v) dolu++; ((uint*)d.Scan0)[i] = v ? (uint)(p[i * 4] | p[i * 4 + 1] << 8 | p[i * 4 + 2] << 16) | 0xFF000000 : 0; } b.UnlockBits(d);
                if (dolu == 0) return; var ic = b.GetHicon(); Wv.ICONINFO ii; if (Wv.GetIconInfo(ic, out ii)) { ii.fIcon = 0; ii.x = x; ii.y = y; imlecH = Wv.CreateIconIndirect(ref ii); Wv.DeleteObject(ii.maske); Wv.DeleteObject(ii.renk); } Wv.DestroyIcon(ic);
            }
            if (imlecH != IntPtr.Zero) { uzakImlec = new Cursor(imlecH); Cursor = uzakImlec; }
        }
    }
}
