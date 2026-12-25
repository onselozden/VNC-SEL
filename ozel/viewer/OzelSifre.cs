using System;
using System.Collections.Generic;
using System.Numerics;

namespace VncSel
{
    class AnahtarHatasi : Exception { public AnahtarHatasi() : base("Bu Server başka bir key ile kurulmuş.\nAna pencerede Key'i değiştir'e basıp onun keyini yaz.") { } }
    static class OzelSifre
    {
        static BigInteger[] hepsi; static readonly object kilit = new object();
        public static string Simdiki { get { return Gizle.Ac(Ayar.Oku("Anahtar", "")); } }
        // Eski key de saklanır: keyi henüz değişmemiş Server'lara bağlanmaya devam edilir
        public static void Kaydet(string k) { lock (kilit) { var e = Simdiki; if (k == e) return; if (e != "") Ayar.Yaz("AnahtarEski", Gizle.Kapa(e)); Ayar.Yaz("Anahtar", Gizle.Kapa(k)); hepsi = null; } }
        static BigInteger Gomulu() { var b = Ozel.Kaynak("ozel.bin"); Array.Resize(ref b, 41); return new BigInteger(b); }
        // Önce k.txt ile gelen anahtar, sonra gömülü olan denenir
        public static BigInteger[] Hepsi { get { lock (kilit) { if (hepsi == null) { var l = new List<BigInteger>(); var k = Simdiki; var e = Gizle.Ac(Ayar.Oku("AnahtarEski", "")); if (k != "") l.Add(Ozel.AnahtarUs(k)); if (e != "" && e != k) l.Add(Ozel.AnahtarUs(e)); l.Add(Gomulu()); hepsi = l.ToArray(); } return hepsi; } } }
    }
}
