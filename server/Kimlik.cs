using System;
using System.Collections.Generic;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace VncSel
{
    // PC'yi adından bağımsız tanımak için: anakart kimliğinin özeti + ağ kartı MAC adresleri ("özet|mac,mac")
    static class PcKimlik
    {
        [DllImport("kernel32.dll", SetLastError = true)] static extern uint GetSystemFirmwareTable(uint s, uint id, byte[] b, uint n);
        static string ozet, son = "|"; static int zaman; static readonly object kilit = new object();
        public static string Ver()
        {
            lock (kilit)
            {
                if (ozet != null && Environment.TickCount - zaman < 60000) return son;
                if (ozet == null) try { uint n = GetSystemFirmwareTable(0x52534D42, 0, null, 0); var b = new byte[n]; ozet = n > 8 && GetSystemFirmwareTable(0x52534D42, 0, b, n) == n ? Ozet(b) : ""; } catch { ozet = ""; }
                zaman = Environment.TickCount; return son = ozet + "|" + Maclar();
            }
        }
        // SMBIOS tablosundan sistem UUID'si; boşsa ya da üreticinin doldurmadığı ortak değerse anakart seri numarası
        public static string Ozet(byte[] b)
        {
            string uuid = "", seri = "";
            for (int i = 8; i + 4 <= b.Length;)
            {
                int tip = b[i], len = b[i + 1]; if (len < 4 || i + len > b.Length) break; int m = i + len; var yazi = new List<string>();
                while (m < b.Length) { int e = m; while (e < b.Length && b[e] != 0) e++; if (e == m) { m = yazi.Count == 0 ? m + 2 : m + 1; break; } yazi.Add(Encoding.ASCII.GetString(b, m, e - m)); m = e + 1; }
                if (tip == 1 && len >= 0x18) { var u = new byte[16]; Array.Copy(b, i + 8, u, 0, 16); uuid = BitConverter.ToString(u).Replace("-", ""); }
                if (tip == 2 && len >= 8 && b[i + 7] > 0 && b[i + 7] <= yazi.Count) seri = ((b[i + 4] > 0 && b[i + 4] <= yazi.Count ? yazi[b[i + 4] - 1] : "") + "/" + yazi[b[i + 7] - 1].Trim()).ToUpperInvariant();
                if (tip == 127) break; i = m;
            }
            var ham = UuidGecerli(uuid) ? "U" + uuid : SeriGecerli(seri) ? "S" + seri : ""; if (ham == "") return "";
            using (var h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes("VNC-SEL" + ham)), 0, 12).Replace("-", "");
        }
        static bool UuidGecerli(string u)
        {
            if (u.Length != 32 || u.StartsWith("00020003000400050006000700080009")) return false; int f = new HashSet<char>(u).Count; return f > 4 && !u.EndsWith("0000000000000000") && !u.Contains("0400050006000700080009");
        }
        static bool SeriGecerli(string s)
        {
            int i = s.LastIndexOf('/'); var n = i < 0 ? "" : s.Substring(i + 1); if (n.Length < 6 || new HashSet<char>(n).Count < 4) return false;
            foreach (var k in new[] { "FILLED", "DEFAULT", "O.E.M", "OEM", "SERIAL", "NONE", "123456", "NOT ", "N/A" }) if (n.Contains(k)) return false; return true;
        }
        static string Maclar()
        {
            var l = new List<string>(); try
            {
                foreach (var n in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (n.NetworkInterfaceType != NetworkInterfaceType.Ethernet && n.NetworkInterfaceType != NetworkInterfaceType.GigabitEthernet && n.NetworkInterfaceType != NetworkInterfaceType.Wireless80211) continue;
                    var a = n.GetPhysicalAddress().GetAddressBytes(); if (a.Length != 6 || (a[0] & 2) != 0) continue; var s = BitConverter.ToString(a).Replace("-", "");
                    if (s == "000000000000" || s.StartsWith("005056") || s.StartsWith("000C29") || s.StartsWith("00155D") || s.StartsWith("080027") || s.StartsWith("00FF") || l.Contains(s)) continue; // sanal kartlar
                    l.Add(s); if (l.Count == 6) break;
                }
            }
            catch { }
            return string.Join(",", l.ToArray());
        }
    }
}
