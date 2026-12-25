using System;
using System.IO;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;

namespace VncSel
{
    // Bu bilgisayarda kopyalananı kullanıcının kendi oturumundaki simge işlemi okur, borudan ekran işlemine verir.
    static class PanoKopru
    {
        const int EnFazla = 8 << 20; static string Ad(int oturum) { return "VNCSEL_Pano_" + oturum; }
        static int Oturum { get { return System.Diagnostics.Process.GetCurrentProcess().SessionId; } }

        // ---- simge işlemi: okur ve yollar ----
        public static void Baslat() { new WinPano { MetinGeldi = s => Yolla(1, s), DosyaGeldi = d => Yolla(2, string.Join("\n", d)) }.Baslat(); }
        static void Yolla(byte tur, string s)
        {
            var b = Encoding.UTF8.GetBytes(s); if (b.Length > EnFazla) return;
            try { using (var p = new NamedPipeClientStream(".", Ad(Oturum), PipeDirection.Out)) { p.Connect(2000); p.Write(new Yazici().U8(tur).S32(b.Length).Al(), 0, 5); p.Write(b, 0, b.Length); p.Flush(); p.WaitForPipeDrain(); } } catch (Exception) { }
        }

        // ---- ekran işlemi: alır ----
        public static void Dinle(Action<string> metin, Action<string[]> dosya)
        {
            new Thread(() =>
            {
                int hata = 0; for (;;) try
                {
                    var g = new PipeSecurity(); g.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null), PipeAccessRights.FullControl, AccessControlType.Allow));
                    g.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.InteractiveSid, null), PipeAccessRights.ReadWrite | PipeAccessRights.CreateNewInstance, AccessControlType.Allow));
                    using (var p = new NamedPipeServerStream(Ad(Oturum), PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.None, 65536, 0, g)) for (;;)
                    {
                        p.WaitForConnection();
                        try { var k = new Kanal(p); int tur = k.U8(), n = k.S32(); if (n > 0 && n <= EnFazla) { var s = Encoding.UTF8.GetString(k.Oku(n)); if (tur == 1) metin(s); else if (tur == 2) dosya(s.Split('\n')); } }
                        catch (IOException) { } p.Disconnect();
                    }
                }
                catch (Exception e) { if (hata++ < 5) Gunluk.Yaz("Pano borusu: " + e.Message); Thread.Sleep(2000); }
            }) { IsBackground = true }.Start();
        }
    }
}
