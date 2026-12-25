using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace VncSel
{
    static unsafe class Wn
    {
        [DllImport("user32.dll")] public static extern int GetSystemMetrics(int i);
        [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr h, IntPtr d);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr d);
        [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr d);
        [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr o);
        [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr d, IntPtr o);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateDIBSection(IntPtr d, ref BITMAPINFO b, uint kul, out IntPtr bits, IntPtr s, uint o);
        [DllImport("gdi32.dll", SetLastError = true)] public static extern bool BitBlt(IntPtr d, int x, int y, int w, int h, IntPtr s, int sx, int sy, uint rop);
        [DllImport("gdi32.dll")] public static extern bool GdiFlush();
        [StructLayout(LayoutKind.Sequential)] public struct BITMAPINFO { public int Size, Width, Height; public short Planes, BitCount; public int Compression, SizeImage, XPels, YPels, ClrUsed, ClrImportant; public int c0; }
        [StructLayout(LayoutKind.Sequential)] public struct CURSORINFO { public int cbSize, flags; public IntPtr hCursor; public int x, y; }
        [StructLayout(LayoutKind.Sequential)] public struct ICONINFO { public int fIcon, xHotspot, yHotspot; public IntPtr hbmMask, hbmColor; }
        [StructLayout(LayoutKind.Sequential)] public struct BITMAP { public int bmType, bmWidth, bmHeight, bmWidthBytes; public short bmPlanes, bmBitsPixel; public IntPtr bmBits; }
        [DllImport("user32.dll")] public static extern bool GetCursorInfo(ref CURSORINFO c);
        [DllImport("user32.dll")] public static extern IntPtr CopyIcon(IntPtr h);
        [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr h);
        [DllImport("user32.dll")] public static extern bool GetIconInfo(IntPtr h, out ICONINFO i);
        [DllImport("gdi32.dll", EntryPoint = "GetObjectW")] public static extern int GetObject(IntPtr h, int n, out BITMAP b);
        [DllImport("user32.dll")] public static extern bool DrawIconEx(IntPtr d, int x, int y, IntPtr i, int w, int h, uint s, IntPtr f, uint bayrak);

        [DllImport("user32.dll", SetLastError = true)] public static extern IntPtr OpenInputDesktop(uint f, bool inh, uint erisim);
        [DllImport("user32.dll", SetLastError = true)] public static extern bool SetThreadDesktop(IntPtr h);
        [DllImport("user32.dll")] public static extern bool CloseDesktop(IntPtr h);
        [DllImport("user32.dll", EntryPoint = "GetUserObjectInformationW", CharSet = CharSet.Unicode)] public static extern bool GetUserObjectInformation(IntPtr h, int i, StringBuilder s, int n, out int gerek);

        [StructLayout(LayoutKind.Sequential)] public struct INPUT { public uint type; public BIRLIK u; }
        [StructLayout(LayoutKind.Explicit)] public struct BIRLIK { [FieldOffset(0)] public MOUSEINPUT mi; [FieldOffset(0)] public KEYBDINPUT ki; }
        [StructLayout(LayoutKind.Sequential)] public struct MOUSEINPUT { public int dx, dy; public int mouseData; public uint dwFlags, time; public IntPtr dwExtraInfo; }
        [StructLayout(LayoutKind.Sequential)] public struct KEYBDINPUT { public ushort wVk, wScan; public uint dwFlags, time; public IntPtr dwExtraInfo; }
        [DllImport("user32.dll", SetLastError = true)] public static extern uint SendInput(uint n, INPUT[] i, int boy);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern short VkKeyScan(char c);
        [DllImport("user32.dll")] public static extern uint MapVirtualKey(uint c, uint t);


        [DllImport("kernel32.dll")] public static extern uint WTSGetActiveConsoleSessionId();
        [DllImport("wtsapi32.dll", SetLastError = true)] public static extern bool WTSQueryUserToken(uint s, out IntPtr t);
        [DllImport("wtsapi32.dll", EntryPoint = "WTSQuerySessionInformationW")] public static extern bool WTSQuerySessionInformation(IntPtr s, uint id, int sinif, out IntPtr p, out int n);
        [DllImport("wtsapi32.dll")] public static extern void WTSFreeMemory(IntPtr p);
        [DllImport("advapi32.dll", SetLastError = true)] public static extern bool OpenProcessToken(IntPtr p, uint e, out IntPtr t);
        [DllImport("advapi32.dll", SetLastError = true)] public static extern bool DuplicateTokenEx(IntPtr t, uint e, IntPtr a, int sev, int tip, out IntPtr y);
        [DllImport("advapi32.dll", SetLastError = true)] public static extern bool SetTokenInformation(IntPtr t, int s, ref uint v, int n);
        [DllImport("kernel32.dll")] public static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll")] public static extern IntPtr GetCurrentProcess();
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] public struct STARTUPINFO { public int cb; public string r, desktop, title; public int x, y, xs, ys, xc, yc, fa, flags; public short show, cr2; public IntPtr r2, hi, ho, he; }
        [StructLayout(LayoutKind.Sequential)] public struct PROCESS_INFORMATION { public IntPtr hProcess, hThread; public int pid, tid; }
        [DllImport("advapi32.dll", EntryPoint = "CreateProcessAsUserW", CharSet = CharSet.Unicode, SetLastError = true)] public static extern bool CreateProcessAsUser(IntPtr t, string app, StringBuilder cmd, IntPtr a, IntPtr b, bool inh, uint f, IntPtr env, string dir, ref STARTUPINFO si, out PROCESS_INFORMATION pi);
        [DllImport("userenv.dll")] public static extern bool CreateEnvironmentBlock(out IntPtr e, IntPtr t, bool inh);
        [DllImport("userenv.dll")] public static extern bool DestroyEnvironmentBlock(IntPtr e);
        [DllImport("sas.dll")] public static extern void SendSAS(bool kullanici);

        [DllImport("shell32.dll")] static extern int SHGetKnownFolderPath(ref Guid g, uint f, IntPtr t, out IntPtr p);
        [DllImport("ole32.dll")] static extern void CoTaskMemFree(IntPtr p);
        // Oturumdaki kullanıcının kimliğiyle iş yapar (ağ sürücüleri ve masaüstü için)
        public static T KullaniciIle<T>(uint sid, Func<System.Security.Principal.WindowsIdentity, T> f)
        {
            IntPtr t; if (!WTSQueryUserToken(sid, out t)) throw new System.IO.IOException("Karşıda oturum açık değil"); try { using (var k = new System.Security.Principal.WindowsIdentity(t)) return f(k); } finally { CloseHandle(t); }
        }
        public static string Masaustu(uint sid) { return KullaniciIle(sid, k => { var g = new Guid("B4BFCC3A-DB2C-424C-B029-7FE99A87C641"); IntPtr p; if (SHGetKnownFolderPath(ref g, 0, k.Token, out p) != 0) throw new System.IO.IOException("Masaüstü bulunamadı"); var s = Marshal.PtrToStringUni(p); CoTaskMemFree(p); return s; }); }

        [DllImport("user32.dll", EntryPoint = "FindWindowExW", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr a, IntPtr b, string sinif, string ad);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        // Gezgin'de dosya sürüklenirken bu sınıftan görünür bir pencere olur
        public static bool DosyaSurukleniyor() { var h = IntPtr.Zero; while ((h = FindWindowEx(IntPtr.Zero, h, "SysDragImage", null)) != IntPtr.Zero) if (IsWindowVisible(h)) return true; return false; }
        public static string OturumKullanici(uint sid) { IntPtr p; int n; if (!WTSQuerySessionInformation(IntPtr.Zero, sid, 5, out p, out n)) return ""; var s = Marshal.PtrToStringUni(p); WTSFreeMemory(p); return s ?? ""; }
        // Aero kapalıyken (Windows 7 temel tema) saydam pencereler ancak CAPTUREBLT ile görünür
        [DllImport("dwmapi.dll")] static extern int DwmIsCompositionEnabled(out int v);
        public static uint KopyaTuru { get { try { int v; if (DwmIsCompositionEnabled(out v) == 0 && v != 0) return 0x00CC0020; } catch { } return 0x40CC0020; } }
        public static string MasaAdi(IntPtr h) { var s = new StringBuilder(256); int n; return GetUserObjectInformation(h, 2, s, 512, out n) ? s.ToString() : ""; }

        // Kilit ekranı / UAC masaüstüne geçiş. Değiştiyse true
        public static bool MasayaGec(ref IntPtr simdi, ref string ad)
        {
            var h = OpenInputDesktop(0, false, 0x02000000); if (h == IntPtr.Zero) return false;
            var y = MasaAdi(h); if (y == ad) { CloseDesktop(h); return false; }
            if (!SetThreadDesktop(h)) { CloseDesktop(h); return false; }
            if (simdi != IntPtr.Zero) CloseDesktop(simdi); simdi = h; ad = y; return true;
        }
    }

    unsafe class GdiEkran : EkranKaynak
    {
        IntPtr masa, dc, mem, bmp, eski; string masaAd = ""; int X, Y; IntPtr sonImlec = (IntPtr)(-1); int sonMasaBak = -10000; uint kopya = 0x00CC0020;
        void Birak() { if (mem != IntPtr.Zero) { Wn.SelectObject(mem, eski); Wn.DeleteDC(mem); Wn.DeleteObject(bmp); mem = bmp = IntPtr.Zero; Bits = null; } if (dc != IntPtr.Zero) { Wn.ReleaseDC(IntPtr.Zero, dc); dc = IntPtr.Zero; } }
        public override bool Yakala()
        {
            int t = Environment.TickCount;
            if (t - sonMasaBak > 150) { sonMasaBak = t; kopya = Wn.KopyaTuru; var h = Wn.OpenInputDesktop(0, false, 0x02000000); if (h != IntPtr.Zero) { bool fark = Wn.MasaAdi(h) != masaAd; Wn.CloseDesktop(h); if (fark) { Birak(); Wn.MasayaGec(ref masa, ref masaAd); } } }
            int x = Wn.GetSystemMetrics(76), y = Wn.GetSystemMetrics(77), w = Wn.GetSystemMetrics(78), hh = Wn.GetSystemMetrics(79); if (w <= 0 || hh <= 0) return false;
            if (dc == IntPtr.Zero || w != base.W || hh != H || x != X || y != Y)
            {
                Birak(); dc = Wn.GetDC(IntPtr.Zero); if (dc == IntPtr.Zero) return false; mem = Wn.CreateCompatibleDC(dc);
                var bi = new Wn.BITMAPINFO { Size = 40, Width = w, Height = -hh, Planes = 1, BitCount = 32 }; IntPtr p; bmp = Wn.CreateDIBSection(dc, ref bi, 0, out p, IntPtr.Zero, 0);
                if (bmp == IntPtr.Zero) { Wn.DeleteDC(mem); mem = IntPtr.Zero; Birak(); return false; }
                eski = Wn.SelectObject(mem, bmp); Bits = (uint*)p; base.W = w; H = hh; X = x; Y = y;
            }
            if (!Wn.BitBlt(mem, 0, 0, w, hh, dc, x, y, kopya)) { sonMasaBak = -10000; Birak(); return false; }
            Wn.GdiFlush(); return true;
        }
        public override bool ImlecDegisti(out Imlec i)
        {
            i = null; var c = new Wn.CURSORINFO { cbSize = Marshal.SizeOf(typeof(Wn.CURSORINFO)) }; if (!Wn.GetCursorInfo(ref c)) { i = son; return false; }
            var h = c.flags == 1 ? c.hCursor : IntPtr.Zero; if (h == sonImlec) { i = son; return false; }
            sonImlec = h; i = son = h == IntPtr.Zero ? new Imlec { Bgra = new byte[4], Maske = new byte[0] } : Ciz(h) ?? son; return true;
        }
        Imlec son;
        Imlec Ciz(IntPtr hc)
        {
            var ik = Wn.CopyIcon(hc); if (ik == IntPtr.Zero) return null; IntPtr m = IntPtr.Zero;
            try
            {
                Wn.ICONINFO ii; if (!Wn.GetIconInfo(ik, out ii)) return null; Wn.BITMAP b; Wn.GetObject(ii.hbmMask, Marshal.SizeOf(typeof(Wn.BITMAP)), out b);
                int w = b.bmWidth, h = ii.hbmColor == IntPtr.Zero ? b.bmHeight / 2 : b.bmHeight; Wn.DeleteObject(ii.hbmMask); if (ii.hbmColor != IntPtr.Zero) Wn.DeleteObject(ii.hbmColor);
                if (w <= 0 || h <= 0 || w > 256 || h > 256) return null;
                m = Wn.CreateCompatibleDC(IntPtr.Zero); var bi = new Wn.BITMAPINFO { Size = 40, Width = w, Height = -h, Planes = 1, BitCount = 32 }; IntPtr p; var bm = Wn.CreateDIBSection(m, ref bi, 0, out p, IntPtr.Zero, 0); if (bm == IntPtr.Zero) return null;
                var es = Wn.SelectObject(m, bm); int n = w * h; var s = new uint[n]; uint* q = (uint*)p;
                for (int i = 0; i < n; i++) q[i] = 0; Wn.DrawIconEx(m, 0, 0, ik, w, h, 0, IntPtr.Zero, 3); Wn.GdiFlush(); for (int i = 0; i < n; i++) s[i] = q[i] & 0xFFFFFF;
                for (int i = 0; i < n; i++) q[i] = 0xFFFFFF; Wn.DrawIconEx(m, 0, 0, ik, w, h, 0, IntPtr.Zero, 3); Wn.GdiFlush();
                int st = (w + 7) / 8; var r = new Imlec { W = w, H = h, X = Math.Min(ii.xHotspot, w - 1), Y = Math.Min(ii.yHotspot, h - 1), Bgra = new byte[n * 4], Maske = new byte[st * h] };
                for (int i = 0; i < n; i++)
                {
                    int a = 255 - ((int)((q[i] >> 8) & 255) - (int)((s[i] >> 8) & 255)); if (a < 110) continue; if (a > 255) a = 255;
                    r.Maske[i / w * st + i % w / 8] |= (byte)(128 >> (i % w % 8)); uint siyah = s[i]; if (a == 255 && s[i] == 0xFFFFFF && (q[i] & 0xFFFFFF) == 0) siyah = 0;
                    for (int k = 0; k < 3; k++) r.Bgra[i * 4 + k] = (byte)Math.Min(255, ((siyah >> (8 * k)) & 255) * 255 / a);
                }
                Wn.SelectObject(m, es); Wn.DeleteObject(bm); return r;
            }
            finally { if (m != IntPtr.Zero) Wn.DeleteDC(m); Wn.DestroyIcon(ik); }
        }
        public override void Dispose() { Birak(); }
    }

    class WinGirdi : IGirdi
    {
        IntPtr masa; string masaAd = ""; int dugme; readonly System.Collections.Generic.Dictionary<string, Wn.INPUT> basili = new System.Collections.Generic.Dictionary<string, Wn.INPUT>(); bool ctrl, alt, shift, win;
        public static Action Sas = () => { };
        void Yolla(params Wn.INPUT[] i)
        {
            Wn.MasayaGec(ref masa, ref masaAd); int boy = Marshal.SizeOf(typeof(Wn.INPUT));
            if (Wn.SendInput((uint)i.Length, i, boy) == 0) { Thread.Sleep(20); Wn.MasayaGec(ref masa, ref masaAd); Wn.SendInput((uint)i.Length, i, boy); }
        }
        static Wn.INPUT F(int x, int y, int veri, uint b) { var i = new Wn.INPUT { type = 0 }; i.u.mi = new Wn.MOUSEINPUT { dx = x, dy = y, mouseData = veri, dwFlags = b }; return i; }
        static Wn.INPUT T(int vk, int sc, uint b) { var i = new Wn.INPUT { type = 1 }; i.u.ki = new Wn.KEYBDINPUT { wVk = (ushort)vk, wScan = (ushort)sc, dwFlags = b }; return i; }
        public void Fare(int x, int y, int d, int w, int h)
        {
            Yolla(F((int)((x * 65536L + 32768) / Math.Max(1, w)), (int)((y * 65536L + 32768) / Math.Max(1, h)), 0, 0x8000 | 0x4000 | 1));
            int f = d ^ dugme; bool ters = Wn.GetSystemMetrics(23) != 0; uint sol = ters ? 8u : 2u, sag = ters ? 2u : 8u;
            if ((f & 1) != 0) Yolla(F(0, 0, 0, (d & 1) != 0 ? sol : sol * 2)); if ((f & 2) != 0) Yolla(F(0, 0, 0, (d & 2) != 0 ? 0x20u : 0x40u)); if ((f & 4) != 0) Yolla(F(0, 0, 0, (d & 4) != 0 ? sag : sag * 2));
            if ((f & 8) != 0 && (d & 8) != 0) Yolla(F(0, 0, 120, 0x800)); if ((f & 16) != 0 && (d & 16) != 0) Yolla(F(0, 0, -120, 0x800));
            if ((f & 32) != 0 && (d & 32) != 0) Yolla(F(0, 0, -120, 0x1000)); if ((f & 64) != 0 && (d & 64) != 0) Yolla(F(0, 0, 120, 0x1000)); dugme = d;
        }
        public void SolBirak() { Yolla(F(0, 0, 0, Wn.GetSystemMetrics(23) != 0 ? 0x10u : 4u)); }
        public void Birak()
        {
            foreach (var i in new System.Collections.Generic.List<Wn.INPUT>(basili.Values)) { var j = i; j.u.ki.dwFlags |= 2; Yolla(j); } basili.Clear();
            if ((dugme & 1) != 0) Yolla(F(0, 0, 0, 4)); if ((dugme & 2) != 0) Yolla(F(0, 0, 0, 0x40)); if ((dugme & 4) != 0) Yolla(F(0, 0, 0, 0x10)); dugme = 0; if (masa != IntPtr.Zero) { Wn.CloseDesktop(masa); masa = IntPtr.Zero; }
        }
        void Bas(string ad, Wn.INPUT i, bool bas) { if (bas) basili[ad] = i; else { basili.Remove(ad); i.u.ki.dwFlags |= 2; } Yolla(i); }
        void Durum(int vk, bool bas) { if (vk == 0x11) ctrl = bas; else if (vk == 0x12) alt = bas; else if (vk == 0x10) shift = bas; else if (vk == 0x5B) win = bas; }

        public void Tus(uint ks, int kod, bool bas)
        {
            if (kod > 0 && kod < 256)
            {   // fiziksel tuş kodu
                bool uz = (kod & 0x80) != 0; int s = kod & 0x7F; if (s == 0x1D) Durum(0x11, bas); else if (s == 0x38) Durum(0x12, bas);
                if (s == 0x53 && ctrl && alt) { if (bas) Sas(); return; }
                if (kod == 0xC6) Bas("k" + kod, T(0x13, 0x45, 0), bas); else if (kod == 0x45) Bas("k" + kod, T(0x90, 0x45, 1), bas); else if (kod == 0xB7) Bas("k" + kod, T(0x2C, 0x37, 1), bas);
                else Bas("k" + kod, T(0, s, 8u | (uz ? 1u : 0u)), bas); return;
            }
            bool ek; int vk = Vk(ks, out ek); string ad = "s" + ks;
            if (vk == 0x2E && ctrl && alt) { if (bas) Sas(); return; }
            if (vk != 0) { Durum(vk == 0xA3 || vk == 0xA2 ? 0x11 : vk == 0xA4 || vk == 0xA5 ? 0x12 : vk, bas); Bas(ad, T(vk, (int)Wn.MapVirtualKey((uint)vk, 0), ek ? 1u : 0u), bas); return; }
            int cp = ks < 0x100 ? (int)ks : (ks & 0xFF000000) == 0x01000000 ? (int)(ks & 0xFFFFFF) : Eski(ks); if (cp < 32) return;
            if ((ctrl || alt || win) && cp < 0x10000) { short v = Wn.VkKeyScan((char)cp); if (v != -1) { int k = v & 255; Bas(ad, T(k, (int)Wn.MapVirtualKey((uint)k, 0), 0), bas); return; } }
            if (cp >= 0x10000) { if (bas) foreach (var c in char.ConvertFromUtf32(cp)) Yolla(T(0, c, 4), T(0, c, 6)); return; }
            Bas(ad, T(0, cp, 4), bas);
        }
        static int Eski(uint k) { switch (k) { case 0x2AB: return 'Ğ'; case 0x2BB: return 'ğ'; case 0x2A9: return 'İ'; case 0x2B9: return 'ı'; case 0x1AA: return 'Ş'; case 0x1BA: return 'ş'; case 0x20AC: return '€'; } return 0; }
        static int Vk(uint k, out bool ek)
        {
            ek = false; if (k >= 0xFFBE && k <= 0xFFD5) return (int)(0x70 + k - 0xFFBE); if (k >= 0xFFB0 && k <= 0xFFB9) return (int)(0x60 + k - 0xFFB0);
            switch (k)
            {
                case 0xFF08: return 8; case 0xFF09: return 9; case 0xFE20: return 9; case 0xFF0D: return 13; case 0xFF8D: ek = true; return 13; case 0xFF13: return 0x13; case 0xFF14: return 0x91; case 0xFF1B: return 0x1B;
                case 0xFFE1: case 0xFFE2: return 0x10; case 0xFFE3: return 0xA2; case 0xFFE4: ek = true; return 0xA3; case 0xFFE9: case 0xFFE7: return 0xA4; case 0xFFEA: case 0xFE03: case 0xFF7E: ek = true; return 0xA5; case 0xFFE5: return 0x14; case 0xFF7F: ek = true; return 0x90; case 0xFFEB: ek = true; return 0x5B; case 0xFFEC: ek = true; return 0x5C;
                case 0xFFAA: return 0x6A; case 0xFFAB: return 0x6B; case 0xFFAD: return 0x6D; case 0xFFAE: case 0xFFAC: return 0x6E; case 0xFFAF: ek = true; return 0x6F;
            }
            ek = true;
            switch (k) { case 0xFF50: return 0x24; case 0xFF51: return 0x25; case 0xFF52: return 0x26; case 0xFF53: return 0x27; case 0xFF54: return 0x28; case 0xFF55: return 0x21; case 0xFF56: return 0x22; case 0xFF57: return 0x23; case 0xFF63: return 0x2D; case 0xFFFF: return 0x2E; case 0xFF67: return 0x5D; case 0xFF61: return 0x2C; }
            ek = false; return 0;
        }
    }
}
