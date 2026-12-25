using System;
using System.IO;
using System.Numerics;
using System.Reflection;

namespace VncSel
{
    // Uzun sabit şifre programa gömülüdür: özel yarısı yalnızca Viewer'da, açık yarısı Server'da. Hiçbir yerde sorulmaz.
    static class Ozel
    {
        public const byte Tip = 220; static readonly byte[] Etiket = Kripto.Metin("VNC-SEL ozel kimlik v1");
        // karsi: Server için açık anahtar, Viewer için Server'ın geçici anahtarı; us: Server için geçici, Viewer için gömülü özel anahtar
        public static byte[] Kimlik(byte[] karsi, BigInteger us) { return Kripto.Hmac(Etiket, Kripto.OrtakSir(karsi, us)); }
        // Kurulum dosyasının yanındaki k.txt: varsa gömülü şifre yerine kuranın kendi anahtarı kullanılır. Yoksa ya da boşsa null
        public const string KAd = "k.txt"; public const int KEnAz = 12;
        public static string KOku(string klasor)
        {
            var f = Path.Combine(klasor, KAd); if (!File.Exists(f)) return null; var s = File.ReadAllText(f, System.Text.Encoding.UTF8).Trim(); if (s == "") return null;
            if (s.Length < KEnAz) throw new IOException("k.txt içindeki key en az " + KEnAz + " karakter olmalı. Kurulum yapılmadı."); return s;
        }
        // Key'i değiştir penceresi. Vazgeçilirse null, keysiz seçilirse "" döner
        public static string KSor(System.Windows.Forms.IWin32Window w, string aciklama, string keysiz)
        {
            var v = ""; for (;;) using (var f = new ParolaForm("Key'i değiştir", aciklama, false))
            {
                f.K.Ic.UseSystemPasswordChar = false; f.K.Text = v; if (f.ShowDialog(w) != System.Windows.Forms.DialogResult.OK) return null; v = f.K.Text.Trim();
                if (v == "") { if (Mesaj.Sor(keysiz)) return ""; } else if (v.Length < KEnAz) Mesaj.Hata("Key en az " + KEnAz + " karakter olmalı."); else return v;
            }
        }
        public static BigInteger AnahtarUs(string s)
        {
            var k = Kripto.ParolaAnahtari(s, Kripto.Metin("VNC-SEL k.txt v1"), 100000); byte[] a = Kripto.Hmac(k, Kripto.Metin("us-1")), b = Kripto.Hmac(k, Kripto.Metin("us-2"));
            var le = new byte[41]; Array.Copy(a, le, 32); Array.Copy(b, 0, le, 32, 8); le[0] &= 0xFE; le[39] |= 0x80; return new BigInteger(le);
        }
        public static byte[] Kaynak(string ad) { using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(ad)) { var b = new byte[s.Length]; new Kanal(s).Oku(b, 0, b.Length); return b; } }
    }
}
