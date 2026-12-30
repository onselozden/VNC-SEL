using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace VncSel
{
    // Bu bilgisayardaki sesle yazma programı bağlantı penceresi açıkken de çalışsın:
    // kısayolu (F8 gibi) karşıya gitmez, yapıştırdığı yazı karşıya düzgün gider
    static class YerelTus
    {
        [DllImport("user32.dll", SetLastError = true)] static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
        [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);
        [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte sc, uint f, UIntPtr x);
        [DllImport("user32.dll", EntryPoint = "MapVirtualKeyW")] static extern uint MapVirtualKey(uint k, uint t);
        [DllImport("user32.dll")] public static extern IntPtr GetMessageExtraInfo();
        public const int Isaret = 0x53454C31; // kendi bastığımız tuşlar
        const uint ALT = 1, CTRL = 2, SHIFT = 4;
        // Kısayolu bizden başka bir program almışsa Windows ikinci kez vermez
        static bool Alinmis(uint mod, int vk) { if (RegisterHotKey(IntPtr.Zero, 0x5E1, mod | 0x4000, (uint)vk)) { UnregisterHotKey(IntPtr.Zero, 0x5E1); return false; } return Marshal.GetLastWin32Error() == 1409; }
        // 0: karşıya gider, 1: tek tuş burada kalır, 2: Ctrl/Alt/Shift ile birlikte burada kalır
        public static int Bak(int vk, bool ctrl, bool alt, bool shift, bool win)
        {
            if (win) return 0; uint m = (ctrl ? CTRL : 0) | (alt ? ALT : 0) | (shift ? SHIFT : 0);
            if (m == 0) return ((vk >= 0x70 && vk <= 0x7A) || vk == 0x13 || vk == 0x91 || vk == 0x1B) && Alinmis(0, vk) ? 1 : 0;
            return ((m == (CTRL | ALT) && (vk == 0x20 || vk == 0x48)) || (m == (CTRL | SHIFT) && vk == 0x20)) && Alinmis(m, vk) ? 2 : 0;
        }
        public static byte Kod(int vk) { return (byte)MapVirtualKey((uint)vk, 0); }
        public static bool Uzun(int vk) { return (vk >= 0x21 && vk <= 0x28) || vk == 0x2D || vk == 0x2E || vk == 0x5B || vk == 0x5C || vk == 0xA3 || vk == 0xA5; }
        public static void Bas(int vk, bool bas, int isaret) { keybd_event((byte)vk, Kod(vk), (Uzun(vk) ? 1u : 0) | (bas ? 0 : 2u), (UIntPtr)(uint)isaret); }
        public static void Birlikte(int vk, bool ctrl, bool alt, bool shift)
        {
            var l = new List<int>(); if (ctrl) l.Add(0x11); if (alt) l.Add(0x12); if (shift) l.Add(0x10); l.Add(vk);
            foreach (var k in l) Bas(k, true, Isaret); for (int i = l.Count - 1; i >= 0; i--) Bas(l[i], false, Isaret);
        }
    }

    // Programların bastığı tuşlar (yapıştırma): önce pano karşıya ulaşsın diye biraz bekletilir, sırası bozulmaz
    class TusSirasi
    {
        readonly List<int> l = new List<int>(); readonly Timer t = new Timer { Interval = 450 }; readonly Action<int, bool> bas;
        public TusSirasi(Action<int, bool> b) { bas = b; t.Tick += (s, e) => { t.Stop(); var d = l.ToArray(); l.Clear(); foreach (var x in d) bas(x & 0xFFFF, x >= 0x10000); }; }
        public void Ekle(int vk, bool basildi) { l.Add(vk | (basildi ? 0x10000 : 0)); if (!t.Enabled) t.Start(); }
        public void Sil() { t.Stop(); l.Clear(); }
    }
}
