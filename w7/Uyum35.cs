// Windows 7'nin içindeki .NET 3.5'te bulunmayan parçaların karşılıkları (yalnızca Windows 7 Server derlemesinde)
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32;

namespace System.Numerics
{
    // Yalnızca DH için gereken işaretsiz büyük sayı (Montgomery üs alma)
    struct BigInteger
    {
        uint[] d; // küçükten büyüğe
        uint[] D { get { return d ?? new uint[0]; } }
        static uint[] Kis(uint[] a) { int n = a.Length; while (n > 0 && a[n - 1] == 0) n--; if (n == a.Length) return a; var r = new uint[n]; Array.Copy(a, r, n); return r; }
        BigInteger(uint[] a) { d = Kis(a); }
        public BigInteger(byte[] le) { var r = new uint[(le.Length + 3) / 4]; for (int i = 0; i < le.Length; i++) r[i / 4] |= (uint)le[i] << (8 * (i % 4)); d = Kis(r); }
        public static BigInteger Parse(string s, System.Globalization.NumberStyles n)
        {
            if (s.Length % 2 != 0) s = "0" + s; var b = new byte[s.Length / 2]; for (int i = 0; i < b.Length; i++) b[b.Length - 1 - i] = Convert.ToByte(s.Substring(i * 2, 2), 16); return new BigInteger(b);
        }
        public byte[] ToByteArray() { var a = D; var r = new byte[a.Length * 4 + 1]; for (int i = 0; i < a.Length * 4; i++) r[i] = (byte)(a[i / 4] >> (8 * (i % 4))); return r; }
        public static implicit operator BigInteger(int v) { return new BigInteger(new[] { (uint)v }); }
        static int Kiyas(uint[] a, uint[] b) { if (a.Length != b.Length) return a.Length < b.Length ? -1 : 1; for (int i = a.Length - 1; i >= 0; i--) if (a[i] != b[i]) return a[i] < b[i] ? -1 : 1; return 0; }
        public static bool operator <=(BigInteger a, BigInteger b) { return Kiyas(a.D, b.D) <= 0; }
        public static bool operator >=(BigInteger a, BigInteger b) { return Kiyas(a.D, b.D) >= 0; }
        static void Cikar(uint[] a, uint[] b) { long f = 0; for (int i = 0; i < a.Length; i++) { f += (long)a[i] - (i < b.Length ? b[i] : 0); a[i] = (uint)f; f >>= 32; } }
        public static BigInteger operator -(BigInteger a, BigInteger b) { var r = (uint[])a.D.Clone(); Cikar(r, b.D); return new BigInteger(r); }

        // a*b*R^-1 mod m (n sözcük)
        static uint[] Mont(uint[] a, uint[] b, uint[] m, uint k)
        {
            int n = m.Length; var t = new uint[n + 2];
            for (int i = 0; i < n; i++)
            {
                ulong c = 0, ai = a[i]; for (int j = 0; j < n; j++) { ulong v = ai * b[j] + t[j] + c; t[j] = (uint)v; c = v >> 32; }
                ulong u = (ulong)t[n] + c; t[n] = (uint)u; t[n + 1] = (uint)(u >> 32);
                uint q = unchecked(t[0] * k); ulong w = (ulong)q * m[0] + t[0]; c = w >> 32;
                for (int j = 1; j < n; j++) { w = (ulong)q * m[j] + t[j] + c; t[j - 1] = (uint)w; c = w >> 32; }
                u = (ulong)t[n] + c; t[n - 1] = (uint)u; t[n] = t[n + 1] + (uint)(u >> 32);
            }
            bool buyuk = t[n] != 0; if (!buyuk) { buyuk = true; for (int i = n - 1; i >= 0; i--) if (t[i] != m[i]) { buyuk = t[i] > m[i]; break; } }
            if (buyuk) { var x = new uint[n + 1]; Array.Copy(t, x, n + 1); Cikar(x, m); t = x; }
            var r = new uint[n]; Array.Copy(t, r, n); return r;
        }
        // m tek sayı ve taban < m olmalı
        public static BigInteger ModPow(BigInteger taban, BigInteger us, BigInteger mod)
        {
            var m = mod.D; int n = m.Length; uint k = 1; unchecked { for (int i = 0; i < 5; i++) k *= 2 - m[0] * k; k = 0 - k; }
            // R^2 mod m: 1'i 64n kez ikiye katla
            var r2 = new uint[n]; r2[0] = 1;
            for (int i = 0; i < 64 * n; i++)
            {
                uint el = 0; for (int j = 0; j < n; j++) { uint y = r2[j] >> 31; r2[j] = r2[j] << 1 | el; el = y; }
                bool b = el != 0; if (!b) { b = true; for (int j = n - 1; j >= 0; j--) if (r2[j] != m[j]) { b = r2[j] > m[j]; break; } } if (b) Cikar(r2, m);
            }
            var t = new uint[n]; Array.Copy(taban.D, t, taban.D.Length); t = Mont(t, r2, m, k); var bir = new uint[n]; bir[0] = 1; var s = Mont(bir, r2, m, k); var e = us.D;
            for (int i = e.Length * 32 - 1; i >= 0; i--) { s = Mont(s, s, m, k); var c = Mont(s, t, m, k); if ((e[i / 32] >> (i % 32) & 1) != 0) s = c; }
            return new BigInteger(Mont(s, bir, m, k));
        }
    }
}

namespace System.Collections.Concurrent
{
    class ConcurrentDictionary<K, V>
    {
        readonly Dictionary<K, V> d = new Dictionary<K, V>();
        public bool TryGetValue(K k, out V v) { lock (d) return d.TryGetValue(k, out v); }
        public bool TryAdd(K k, V v) { lock (d) { if (d.ContainsKey(k)) return false; d.Add(k, v); return true; } }
        public bool TryRemove(K k, out V v) { lock (d) { if (!d.TryGetValue(k, out v)) return false; d.Remove(k); return true; } }
    }
    class BlockingCollection<T>
    {
        readonly Queue<T> q = new Queue<T>();
        public int Count { get { lock (q) return q.Count; } }
        public void Add(T x) { lock (q) { q.Enqueue(x); Monitor.Pulse(q); } }
        public bool TryTake(out T x, int ms)
        {
            int bas = Environment.TickCount; lock (q) { while (q.Count == 0) { int kal = ms - (Environment.TickCount - bas); if (kal <= 0 || !Monitor.Wait(q, kal)) { if (q.Count > 0) break; x = default(T); return false; } } x = q.Dequeue(); return true; }
        }
    }
}

namespace VncSel
{
    static class Uyum
    {
        public static void DeleteSubKeyTree(this RegistryKey r, string ad, bool hata) { using (var k = r.OpenSubKey(ad)) if (k == null) return; r.DeleteSubKeyTree(ad); }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode, EntryPoint = "SHGetFolderPathW")] static extern int SHGetFolderPath(IntPtr h, int c, IntPtr t, uint f, System.Text.StringBuilder s);
        public static string OrtakProgramlar { get { var s = new System.Text.StringBuilder(300); return SHGetFolderPath(IntPtr.Zero, 0x17, IntPtr.Zero, 0, s) == 0 ? s.ToString() : ""; } }
    }
}
