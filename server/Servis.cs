using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.ServiceProcess;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace VncSel
{
    // .NET 3.5 (Windows 7) ve 4.5 derlemelerinin ayrıldığı yerler
    static class Uy
    {
#if NET35
        public static RegistryKey Lm() { return Registry.LocalMachine; } // AnyCPU: 64 bit Windows'ta işlem de 64 bit
        public static string OrtakProgramlar { get { return Uyum.OrtakProgramlar; } }
#else
        public static RegistryKey Lm() { return RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, Environment.Is64BitOperatingSystem ? RegistryView.Registry64 : RegistryView.Default); }
        public static string OrtakProgramlar { get { return Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms); } }
#endif
    }
    class Com
    {
        public readonly object O; Com(object o) { O = o; } public Com(string ad) { O = Activator.CreateInstance(Type.GetTypeFromProgID(ad, true)); }
        object C(string ad, System.Reflection.BindingFlags b, object[] a) { try { return O.GetType().InvokeMember(ad, b, null, O, a); } catch (System.Reflection.TargetInvocationException e) { throw e.InnerException ?? e; } }
        public Com Al(string ad) { return new Com(C(ad, System.Reflection.BindingFlags.GetProperty, null)); }
        public void Ver(string ad, object v) { C(ad, System.Reflection.BindingFlags.SetProperty, new[] { v }); }
        public Com Yap(string ad, params object[] a) { return new Com(C(ad, System.Reflection.BindingFlags.InvokeMethod, a)); }
    }

    static class Kayit
    {
        const string Ana = @"SOFTWARE\VNC-SEL"; static RegistryKey Kok() { return Uy.Lm(); }
        public static object Al(string alt, string ad) { try { using (var r = Kok()) using (var k = r.OpenSubKey(Ana + alt)) return k == null ? null : k.GetValue(ad); } catch { return null; } }
        public static void Koy(string alt, string ad, object v) { using (var r = Kok()) using (var k = r.CreateSubKey(Ana + alt)) { if (v == null) k.DeleteValue(ad, false); else k.SetValue(ad, v); } }
        public static void Sil() { using (var r = Kok()) r.DeleteSubKeyTree(Ana, false); }
        public static SunucuAyar Oku() { return new SunucuAyar { Acik = Al("", "Acik") as byte[] ?? Ozel.Kaynak("acik.bin") }; /* her bağlantıda okunur: key değişince hemen geçerli olur */ }
    }

    static class Gunluk
    {
        public static string Yol = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"VNC-SEL\gunluk.txt"); static readonly object k = new object();
        public static void Yaz(string s) { lock (k) try { Directory.CreateDirectory(Path.GetDirectoryName(Yol)); var f = new FileInfo(Yol); if (f.Exists && f.Length > 500000) File.Delete(Yol); File.AppendAllText(Yol, DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss ") + s + "\r\n"); } catch { } }
    }

    class VncServis : ServiceBase
    {
        public const string Ad = "VNC-SEL"; volatile bool dur; Thread is_; Mutex varlik; readonly string exe = Process.GetCurrentProcess().MainModule.FileName;
        public VncServis() { ServiceName = Ad; CanShutdown = true; }
        protected override void OnStart(string[] a) { bool y; varlik = new Mutex(false, @"Global\VNCSEL_Servis", out y); is_ = new Thread(Dongu) { IsBackground = true }; is_.Start(); }
        protected override void OnStop() { dur = true; if (is_ != null) is_.Join(8000); if (varlik != null) varlik.Close(); }
        protected override void OnShutdown() { OnStop(); }

        void Dongu()
        {
            Process ajan = null; uint ajanOt = uint.MaxValue; string simgeKim = null; int sonBasla = Environment.TickCount - 60000, hata = 0;
            using (var sas = new EventWaitHandle(false, EventResetMode.AutoReset, @"Global\VNCSEL_SAS"))
            {
                while (!dur)
                {
                    try
                    {
                        uint ot = Wn.WTSGetActiveConsoleSessionId(); bool bitti = ajan == null || ajan.HasExited;
                        if (ot != uint.MaxValue && (bitti || ot != ajanOt) && Environment.TickCount - sonBasla > 1500)
                        {
                            Oldur(ajan); sonBasla = Environment.TickCount; ajan = Process.GetProcessById(AjanBaslat(ot)); ajanOt = ot; hata = 0; Gunluk.Yaz("Ekran işlemi başladı, oturum " + ot);
                        }
                        IntPtr t;
                        if (ot != uint.MaxValue && Wn.WTSQueryUserToken(ot, out t))
                        {
                            try { var kim = ot + "|" + Wn.OturumKullanici(ot); if (kim != simgeKim) { simgeKim = kim; if (!"0".Equals(Kayit.Al("", "Simge") as string)) Baslat(t, "--simge", true); } } finally { Wn.CloseHandle(t); }
                        }
                        else simgeKim = null;
                    }
                    catch (Exception e) { if (hata++ < 5) Gunluk.Yaz("Servis: " + e.Message); }
                    if (sas.WaitOne(500)) try { Wn.SendSAS(false); } catch (Exception e) { Gunluk.Yaz("Ctrl+Alt+Del: " + e.Message); }
                }
            }
            Oldur(ajan);
        }
        static void Oldur(Process p) { try { if (p != null && !p.HasExited) { p.Kill(); p.WaitForExit(3000); } } catch { } }
        int AjanBaslat(uint ot)
        {
            IntPtr b, k; if (!Wn.OpenProcessToken(Wn.GetCurrentProcess(), 0xF01FF, out b)) throw new System.ComponentModel.Win32Exception();
            try { if (!Wn.DuplicateTokenEx(b, 0x02000000, IntPtr.Zero, 2, 1, out k)) throw new System.ComponentModel.Win32Exception(); } finally { Wn.CloseHandle(b); }
            try { if (!Wn.SetTokenInformation(k, 12, ref ot, 4)) throw new System.ComponentModel.Win32Exception(); return Baslat(k, "--ajan", false); } finally { Wn.CloseHandle(k); }
        }
        int Baslat(IntPtr t, string arg, bool ortam)
        {
            var si = new Wn.STARTUPINFO { desktop = @"winsta0\default" }; si.cb = Marshal.SizeOf(typeof(Wn.STARTUPINFO)); Wn.PROCESS_INFORMATION pi; IntPtr env = IntPtr.Zero; if (ortam) Wn.CreateEnvironmentBlock(out env, t, false);
            try { if (!Wn.CreateProcessAsUser(t, exe, new StringBuilder("\"" + exe + "\" " + arg), IntPtr.Zero, IntPtr.Zero, false, 0x400, env, Path.GetDirectoryName(exe), ref si, out pi)) throw new System.ComponentModel.Win32Exception(); }
            finally { if (env != IntPtr.Zero) Wn.DestroyEnvironmentBlock(env); }
            Wn.CloseHandle(pi.hThread); Wn.CloseHandle(pi.hProcess); return pi.pid;
        }
    }

    static class Ajan
    {
        const string KesOlay = @"Local\VNCSEL_Kes"; public static void Kes() { try { using (var e = EventWaitHandle.OpenExisting(KesOlay, EventWaitHandleRights.Modify)) e.Set(); } catch (Exception) { Mesaj.Hata("Bağlantı kesilemedi."); } }
        public static void Calis()
        {
            Ui.DpiAc(true); Sunucu.Gunluk = Gunluk.Yaz; AppDomain.CurrentDomain.UnhandledException += (o, e) => Gunluk.Yaz("HATA " + e.ExceptionObject);
            SunucuAyar.Oku = Kayit.Oku; EkranKaynak.Olustur = () => new GdiEkran(); uint ot = (uint)Process.GetCurrentProcess().SessionId;
            WinGirdi.Sas = () => { try { using (var e = EventWaitHandle.OpenExisting(@"Global\VNCSEL_SAS")) e.Set(); } catch { } };
            var s = new Sunucu { GirdiYap = () => new WinGirdi(), Kullanici = () => Wn.OturumKullanici(ot), Kimligi = PcKimlik.Ver }; string sonAlim = null, sonGelen = null, sonGiden = null; int gidenZaman = 0; var pk = new object();
            var alim = Path.Combine(Path.GetDirectoryName(Process.GetCurrentProcess().MainModule.FileName), "Aktarim");
            // Aynı kopyalama iki yerden de (kullanıcı oturumu ve bu işlem) duyulabilir: bir kez gönderilir, Viewer'dan gelen geri yollanmaz
            Func<string, bool> yeniMi = x => { lock (pk) { int z = Environment.TickCount; if (x == sonGelen || (x == sonGiden && z - gidenZaman < 2000)) return false; sonGiden = x; sonGelen = null; gidenZaman = z; return true; } };
            Action<string, string> metinG = (x, k) => { if (!yeniMi("m" + x)) return; if (s.Bagli().Length > 0) Gunluk.Yaz("Pano: metin gönderildi (" + k + ")"); s.PanoGonder(x); };
            Action<string[], string> dosyaG = (x, k) => { foreach (var y in x) if (y.StartsWith(alim + "\\", StringComparison.OrdinalIgnoreCase)) return; if (!yeniMi("d" + string.Join("\n", x))) return; if (s.Bagli().Length > 0) Gunluk.Yaz("Pano: " + x.Length + " dosya bildirildi (" + k + ")"); s.DosyaBildir(x); };
            var p = new WinPano { MetinGeldi = x => metinG(x, "servis"), DosyaGeldi = x => dosyaG(x, "servis") }; PanoKopru.Dinle(x => metinG(x, "kullanıcı"), x => dosyaG(x, "kullanıcı"));
            s.PanoYaz = x => { lock (pk) sonGelen = "m" + x; p.MetinKoy(x); };
            s.Surukle = () =>
            {   // sürüklemeyi iptal et, aynı dosyaları kopyala; gerisi dosya kopyalamayla aynı
                if (!Wn.DosyaSurukleniyor()) return; var g = new WinGirdi(); g.Tus(0xFF1B, 0, true); g.Tus(0xFF1B, 0, false); Thread.Sleep(120); g.SolBirak(); Thread.Sleep(120); lock (pk) { sonGiden = null; sonGelen = null; }
                g.Tus(0, 0x1D, true); g.Tus(0, 0x2E, true); g.Tus(0, 0x2E, false); g.Tus(0, 0x1D, false); g.Birak(); Gunluk.Yaz("Sürükleme: dosyalar dışarı alınıyor");
            };
            s.Kimlik = () => Wn.KullaniciIle(ot, k => (IDisposable)k.Impersonate()); s.Masaustu = () => Wn.Masaustu(ot); s.PanoDosya = (l, k) => { sonAlim = k; p.DosyaKoy(l); };
            s.AlimKlasoru = () =>
            {   // yalnızca SYSTEM, yöneticiler ve oturumdaki kullanıcı okuyabilir
                Aktarim.Temizle(alim, sonAlim); var g = new DirectorySecurity(); g.SetAccessRuleProtection(true, false); var mir = InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit;
                foreach (var w in new[] { WellKnownSidType.LocalSystemSid, WellKnownSidType.BuiltinAdministratorsSid }) g.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(w, null), FileSystemRights.FullControl, mir, PropagationFlags.None, AccessControlType.Allow));
                g.AddAccessRule(new FileSystemAccessRule(Wn.KullaniciIle(ot, k => k.User), FileSystemRights.ReadAndExecute, mir, PropagationFlags.None, AccessControlType.Allow));
                var y = Path.Combine(alim, Guid.NewGuid().ToString("N")); Directory.CreateDirectory(y, g); return y;
            }; p.Baslat(); Aktarim.Temizle(alim, null); int tur = 0;
            s.Degisti = () => { try { var b = string.Join(", ", s.Bagli()); Kayit.Koy(@"\Durum", "Bagli", b); } catch { } };
            for (int i = 0; ; i++) try { s.Baslat(Agda.Kapi, Agda.Kapi + 9); break; } catch (Exception e) { if (i > 20) { Gunluk.Yaz("Port açılamadı: " + e.Message); return; } Thread.Sleep(500); }
            var kg = new EventWaitHandleSecurity(); kg.AddAccessRule(new EventWaitHandleAccessRule(new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null), EventWaitHandleRights.FullControl, AccessControlType.Allow)); kg.AddAccessRule(new EventWaitHandleAccessRule(new SecurityIdentifier(WellKnownSidType.InteractiveSid, null), EventWaitHandleRights.Modify | EventWaitHandleRights.Synchronize, AccessControlType.Allow));
            bool ky; var kes = new EventWaitHandle(false, EventResetMode.AutoReset, KesOlay, out ky, kg); new Thread(() => { for (;;) { kes.WaitOne(); s.Kes(); Gunluk.Yaz("Bağlantı bu bilgisayardan kesildi"); } }) { IsBackground = true }.Start();
            Kayit.Koy(@"\Durum", "Port", s.Kapi.ToString()); s.Degisti(); Gunluk.Yaz("Dinleniyor, port " + s.Kapi);
            for (;;) { Thread.Sleep(2000); if (++tur % 1800 == 0) Aktarim.Temizle(alim, sonAlim); try { using (Mutex.OpenExisting(@"Global\VNCSEL_Servis", MutexRights.Synchronize)) { } } catch (UnauthorizedAccessException) { } catch (WaitHandleCannotBeOpenedException) { return; } }
        }
    }

    static class Kurulum
    {
        public const string Exe = "VNC-SEL-Server.exe", Kaldir = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\VNC-SEL", SasYol = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System";
        public static string Klasor { get { return Path.Combine(Environment.GetEnvironmentVariable("ProgramW6432") ?? Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "VNC-SEL Server"); } }
        public static string Hedef { get { return Path.Combine(Klasor, Exe); } }
        static RegistryKey Lm() { return Uy.Lm(); }
        public static bool ServisVar { get { foreach (var s in ServiceController.GetServices()) if (s.ServiceName == VncServis.Ad) return true; return false; } }

        [DllImport("advapi32.dll", EntryPoint = "OpenSCManagerW", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr OpenSCManager(string m, string d, uint e);
        [DllImport("advapi32.dll", EntryPoint = "CreateServiceW", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr CreateService(IntPtr m, string ad, string gor, uint er, uint tip, uint bas, uint hata, string yol, string g, IntPtr t, string dep, string kul, string par);
        [DllImport("advapi32.dll", EntryPoint = "OpenServiceW", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr OpenService(IntPtr m, string ad, uint e);
        [DllImport("advapi32.dll", SetLastError = true)] static extern bool DeleteService(IntPtr s);
        [DllImport("advapi32.dll")] static extern bool CloseServiceHandle(IntPtr s);
        [StructLayout(LayoutKind.Sequential)] struct EYLEMLER { public int sure; public IntPtr r, c; public int n; public IntPtr e; }
        [DllImport("advapi32.dll", EntryPoint = "ChangeServiceConfig2W", SetLastError = true)] static extern bool ChangeServiceConfig2(IntPtr s, int t, ref EYLEMLER e);

        static void ServisKur()
        {
            var m = OpenSCManager(null, null, 0xF003F); if (m == IntPtr.Zero) throw new System.ComponentModel.Win32Exception();
            try
            {
                var s = OpenService(m, VncServis.Ad, 0xF01FF); if (s == IntPtr.Zero) s = CreateService(m, VncServis.Ad, "VNC-SEL Server", 0xF01FF, 0x10, 2, 1, "\"" + Hedef + "\" --servis", null, IntPtr.Zero, null, null, null);
                if (s == IntPtr.Zero) throw new System.ComponentModel.Win32Exception();
                var a = Marshal.AllocHGlobal(8); Marshal.WriteInt32(a, 0, 1); Marshal.WriteInt32(a, 4, 5000); var e = new EYLEMLER { sure = 86400, n = 1, e = a }; ChangeServiceConfig2(s, 2, ref e); Marshal.FreeHGlobal(a); CloseServiceHandle(s);
            }
            finally { CloseServiceHandle(m); }
        }
        static void ServisSil(string ad) { var m = OpenSCManager(null, null, 0xF003F); if (m == IntPtr.Zero) return; var s = OpenService(m, ad, 0x10000); if (s != IntPtr.Zero) { DeleteService(s); CloseServiceHandle(s); } CloseServiceHandle(m); }
        // İlk denemede eski adla kurulan sürümü temizler
        static void EskiSil()
        {
            const string ad = "DosbilVNC"; bool eski = false; foreach (var x in ServiceController.GetServices()) if (x.ServiceName == ad) eski = true; if (!eski) return;
            try { using (var s = new ServiceController(ad)) if (s.Status != ServiceControllerStatus.Stopped) { s.Stop(); s.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(20)); } } catch { }
            var kl = Path.Combine(Path.GetDirectoryName(Klasor), "Dosbil VNC Server"); foreach (var p in Process.GetProcessesByName("DosbilVNC-Server")) try { if (p.MainModule.FileName.StartsWith(kl + "\\", StringComparison.OrdinalIgnoreCase)) { p.Kill(); p.WaitForExit(5000); } } catch { }
            ServisSil(ad); try { var pol = new Com("HNetCfg.FwPolicy2"); foreach (var a in new[] { "Dosbil VNC Server (TCP)", "Dosbil VNC Server (UDP)" }) pol.Al("Rules").Yap("Remove", a); } catch { }
            try { File.Delete(Path.Combine(Uy.OrtakProgramlar, "Dosbil VNC Server.lnk")); } catch { }
            using (var r = Lm()) { try { using (var k = r.OpenSubKey(@"SOFTWARE\DosbilVNC")) { var e = k == null ? null : k.GetValue("SasEski"); if (e != null) Kayit.Koy("", "SasEski", e); } r.DeleteSubKeyTree(@"SOFTWARE\DosbilVNC", false); r.DeleteSubKeyTree(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\DosbilVNC", false); } catch { } }
            try { File.Delete(Path.Combine(kl, "DosbilVNC-Server.exe")); Directory.Delete(kl); } catch { }
        }
        static void Durdur()
        {
            if (ServisVar) using (var s = new ServiceController(VncServis.Ad)) try { if (s.Status != ServiceControllerStatus.Stopped) { s.Stop(); s.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(20)); } } catch { }
            int ben = Process.GetCurrentProcess().Id; foreach (var p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(Exe))) try { if (p.Id != ben && string.Equals(p.MainModule.FileName, Hedef, StringComparison.OrdinalIgnoreCase)) { p.Kill(); p.WaitForExit(5000); } } catch { }
        }
        static void DuvarSil(Com pol) { foreach (var a in new[] { "VNC-SEL Server (TCP)", "VNC-SEL Server (UDP)" }) try { pol.Al("Rules").Yap("Remove", a); } catch { } }
        static void Duvar(bool ac)
        {
            try
            {
                var pol = new Com("HNetCfg.FwPolicy2"); DuvarSil(pol); if (!ac) return;
                for (int i = 0; i < 2; i++)
                {
                    var r = new Com("HNetCfg.FWRule"); r.Ver("Name", "VNC-SEL Server (" + (i == 0 ? "TCP)" : "UDP)")); r.Ver("ApplicationName", Hedef); r.Ver("Protocol", i == 0 ? 6 : 17); r.Ver("LocalPorts", i == 0 ? "5900-5909" : "5899");
                    r.Ver("RemoteAddresses", "10.0.0.0/8,172.16.0.0/12,192.168.0.0/16,169.254.0.0/16"); r.Ver("Direction", 1); r.Ver("Action", 1); r.Ver("Profiles", 0x7FFFFFFF); r.Ver("Enabled", true); pol.Al("Rules").Yap("Add", r.O);
                }
            }
            catch (Exception e) { Gunluk.Yaz("Güvenlik duvarı: " + e.Message); }
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "DeleteFileW")] static extern bool DeleteFile(string f);
        public static void Kur()
        {
            var ben = Process.GetCurrentProcess().MainModule.FileName; var kt = string.Equals(ben, Hedef, StringComparison.OrdinalIgnoreCase) ? null : Ozel.KOku(Path.GetDirectoryName(ben)); var kAcik = kt == null ? null : Kripto.Acik(Ozel.AnahtarUs(kt)); Durdur(); Directory.CreateDirectory(Klasor);
            if (!string.Equals(ben, Hedef, StringComparison.OrdinalIgnoreCase)) for (int i = 0; ; i++) try { File.Copy(ben, Hedef, true); break; } catch (IOException) { if (i > 10) throw; Thread.Sleep(500); }
            DeleteFile(Hedef + ":Zone.Identifier");
            EskiSil(); using (var r = Lm()) r.DeleteSubKeyTree(@"SOFTWARE\VNC-SEL\Gizli", false); // parolalı sürümün üstüne kurulduysa
            if (kAcik != null) Kayit.Koy("", "Acik", kAcik); /* k.txt yoksa güncellemede eski anahtar kalır */ Kayit.Koy("", "Simge", "1");
            using (var r = Lm())
            {
                using (var k = r.CreateSubKey(SasYol)) { var v = k.GetValue("SoftwareSASGeneration"); int n = v is int ? (int)v : 0; if (n != 1 && n != 3) { Kayit.Koy("", "SasEski", n.ToString()); k.SetValue("SoftwareSASGeneration", n | 1, RegistryValueKind.DWord); } }
                using (var k = r.CreateSubKey(Kaldir)) { k.SetValue("DisplayName", "VNC-SEL Server"); k.SetValue("DisplayVersion", Surum.No); k.SetValue("Publisher", "Önsel Özden"); k.SetValue("DisplayIcon", Hedef); k.SetValue("InstallLocation", Klasor); k.SetValue("UninstallString", "\"" + Hedef + "\" --kaldir"); k.SetValue("NoModify", 1); k.SetValue("NoRepair", 1); }
            }
            Duvar(true); ServisKur(); Kisayol.Yap(Path.Combine(Uy.OrtakProgramlar, "VNC-SEL Server.lnk"), Hedef);
            using (var s = new ServiceController(VncServis.Ad)) { s.Start(); s.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(20)); }
            Gunluk.Yaz("Kuruldu, sürüm " + Surum.No);
        }
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "MoveFileExW")] static extern bool MoveFileEx(string a, string b, int f);
        public static void Sok()
        {
            Durdur(); ServisSil(VncServis.Ad); Duvar(false); try { File.Delete(Path.Combine(Uy.OrtakProgramlar, "VNC-SEL Server.lnk")); } catch { }
            using (var r = Lm()) { var e = Kayit.Al("", "SasEski") as string; if (e != null) using (var k = r.CreateSubKey(SasYol)) { if (e == "0") k.DeleteValue("SoftwareSASGeneration", false); else k.SetValue("SoftwareSASGeneration", int.Parse(e), RegistryValueKind.DWord); } r.DeleteSubKeyTree(Kaldir, false); }
            Kayit.Sil(); try { Directory.Delete(Path.Combine(Klasor, "Aktarim"), true); } catch { } // çalışan exe silinemez: adını değiştir, yeniden başlatmada silinsin
            try { var c = Hedef + "." + DateTime.Now.Ticks + ".sil"; File.Move(Hedef, c); MoveFileEx(c, null, 4); MoveFileEx(Klasor, null, 4); } catch { }
        }
    }

    static class Kisayol
    {
        public static void Yap(string lnk, string hedef) { try { var k = new Com("WScript.Shell").Yap("CreateShortcut", lnk); k.Ver("TargetPath", hedef); k.Ver("WorkingDirectory", Path.GetDirectoryName(hedef)); k.Yap("Save"); } catch { } }
    }
}
