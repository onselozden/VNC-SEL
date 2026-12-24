using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace VncSel
{
    // Windows panosunu izler; metin ve dosya listesi okur/yazar. Kendi koyduğunu geri bildirmez.
    class WinPano
    {
        [DllImport("user32.dll")] static extern uint GetClipboardSequenceNumber();
        [DllImport("user32.dll")] static extern bool OpenClipboard(IntPtr h);
        [DllImport("user32.dll")] static extern bool CloseClipboard();
        [DllImport("user32.dll")] static extern bool EmptyClipboard();
        [DllImport("user32.dll")] static extern bool IsClipboardFormatAvailable(uint f);
        [DllImport("user32.dll")] static extern IntPtr GetClipboardOwner();
        [DllImport("user32.dll")] static extern IntPtr GetClipboardData(uint f);
        [DllImport("user32.dll")] static extern IntPtr SetClipboardData(uint f, IntPtr h);
        [DllImport("shell32.dll", EntryPoint = "DragQueryFileW", CharSet = CharSet.Unicode)] static extern uint DragQueryFile(IntPtr h, uint i, StringBuilder s, uint n);
        [DllImport("kernel32.dll")] static extern IntPtr GlobalAlloc(uint f, UIntPtr n);
        [DllImport("kernel32.dll")] static extern IntPtr GlobalLock(IntPtr h);
        [DllImport("kernel32.dll")] static extern bool GlobalUnlock(IntPtr h);
        [DllImport("kernel32.dll")] static extern UIntPtr GlobalSize(IntPtr h);
        [DllImport("user32.dll", EntryPoint = "CreateWindowExW", CharSet = CharSet.Unicode)] static extern IntPtr CreateWindowEx(uint ex, string c, string ad, uint st, int x, int y, int w, int h, IntPtr ana, IntPtr m, IntPtr i, IntPtr p);
        [StructLayout(LayoutKind.Sequential)] public struct MSG { public IntPtr hwnd; public uint message; public IntPtr wParam, lParam; public uint time; public int x, y; }
        [DllImport("user32.dll", EntryPoint = "PeekMessageW")] static extern bool PeekMessage(out MSG m, IntPtr h, uint a, uint b, uint r);
        [DllImport("user32.dll", EntryPoint = "DispatchMessageW")] static extern IntPtr DispatchMessage(ref MSG m);
        [DllImport("user32.dll")] static extern uint MsgWaitForMultipleObjects(uint n, IntPtr[] h, bool hepsi, uint ms, uint maske);

        const uint METIN = 13, DOSYA = 15; readonly AutoResetEvent uyan = new AutoResetEvent(false); readonly object kilit = new object(); byte[] yaz; uint yazTur; string sonMetin;
        public Action<string> MetinGeldi = s => { }; public Action<string[]> DosyaGeldi = s => { };
        public void Baslat() { new Thread(Dongu) { IsBackground = true, Name = "pano" }.Start(); }
        public void MetinKoy(string s) { if (s.IndexOf('\0') >= 0) s = s.Replace("\0", ""); lock (kilit) { yaz = Encoding.Unicode.GetBytes(s + "\0"); yazTur = METIN; sonMetin = s; } uyan.Set(); }
        public void DosyaKoy(IEnumerable<string> yollar)
        {
            var b = new List<byte>(new byte[] { 20, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0 }); // DROPFILES
            foreach (var y in yollar) b.AddRange(Encoding.Unicode.GetBytes(y + "\0")); b.Add(0); b.Add(0); lock (kilit) { yaz = b.ToArray(); yazTur = DOSYA; } uyan.Set();
        }
        void Dongu()
        {
            var h = CreateWindowEx(0, "STATIC", "VNC-SEL Pano", 0, 0, 0, 0, 0, (IntPtr)(-3), IntPtr.Zero, IntPtr.Zero, IntPtr.Zero); uint sira = GetClipboardSequenceNumber(); bool ilk = true; var bek = new[] { uyan.SafeWaitHandle.DangerousGetHandle() };
            for (;;)
            {
                MsgWaitForMultipleObjects(1, bek, false, 200, 0x1CFF); MSG m; while (PeekMessage(out m, IntPtr.Zero, 0, 0, 1)) DispatchMessage(ref m);
                try
                {
                    byte[] y; uint t; lock (kilit) { y = yaz; t = yazTur; }
                    if (y != null) { if (Koy(h, t, y)) { lock (kilit) if (yaz == y) yaz = null; sira = GetClipboardSequenceNumber(); } else Thread.Sleep(30); continue; }
                    uint s = GetClipboardSequenceNumber(); if (s == sira && !ilk) continue; if (GetClipboardOwner() == h) { sira = s; continue; }
                    string metin; string[] dosya; if (!Al(h, out metin, out dosya)) continue; sira = s; bool ilkti = ilk; ilk = false;
                    if (dosya != null) { if (dosya.Length > 0) DosyaGeldi(dosya); } else if (!string.IsNullOrEmpty(metin) && (ilkti || metin != sonMetin)) { sonMetin = metin; MetinGeldi(metin); }
                }
                catch (Exception) { }
            }
        }
        static bool Al(IntPtr h, out string t, out string[] d)
        {
            t = null; d = null; if (!OpenClipboard(h)) return false;
            try
            {
                if (IsClipboardFormatAvailable(DOSYA))
                {
                    var g = GetClipboardData(DOSYA); if (g == IntPtr.Zero) return true; uint n = DragQueryFile(g, 0xFFFFFFFF, null, 0); var l = new List<string>();
                    for (uint i = 0; i < n && i < 10000; i++) { uint k = DragQueryFile(g, i, null, 0); var s = new StringBuilder((int)k + 1); if (DragQueryFile(g, i, s, k + 1) > 0) l.Add(s.ToString()); } d = l.ToArray(); return true;
                }
                var x = GetClipboardData(METIN); if (x == IntPtr.Zero) return true; var p = GlobalLock(x); if (p == IntPtr.Zero) return true;
                int u = (int)Math.Min(2097152, (long)GlobalSize(x).ToUInt64()) / 2; t = Marshal.PtrToStringUni(p, u); GlobalUnlock(x); int z = t.IndexOf('\0'); if (z >= 0) t = t.Substring(0, z); return true;
            }
            finally { CloseClipboard(); }
        }
        static bool Koy(IntPtr h, uint tur, byte[] b)
        {
            if (!OpenClipboard(h)) return false;
            try { EmptyClipboard(); var g = GlobalAlloc(2, (UIntPtr)(uint)b.Length); if (g == IntPtr.Zero) return true; var p = GlobalLock(g); Marshal.Copy(b, 0, p, b.Length); GlobalUnlock(g); SetClipboardData(tur, g); return true; }
            finally { CloseClipboard(); }
        }
    }
}
