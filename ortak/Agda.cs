using System.Net;
using System.Net.Sockets;

namespace VncSel
{
    static class Agda
    {
        public const int Kapi = 5900, KesifKapi = 5899;
        public static bool Icte(IPAddress a)
        {
#if !NET35
            if (a.IsIPv4MappedToIPv6) a = a.MapToIPv4();
#endif
            if (a.AddressFamily != AddressFamily.InterNetwork) return IPAddress.IsLoopback(a);
            var b = a.GetAddressBytes();
            return b[0] == 10 || b[0] == 127 || (b[0] == 172 && b[1] >= 16 && b[1] < 32) || (b[0] == 192 && b[1] == 168) || (b[0] == 169 && b[1] == 254);
        }
    }
}
