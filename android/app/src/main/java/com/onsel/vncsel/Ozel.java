package com.onsel.vncsel;

import java.io.IOException;
import java.math.BigInteger;
import java.util.Arrays;

/** k.txt'deki keyden üretilen özel anahtar. Windows'taki Ozel.AnahtarUs ile birebir aynı. Android'e bağlı değildir. */
class Ozel {
    static final int TIP = 220, EN_AZ = 12;
    private static String[] key = {}; private static BigInteger[] us = {};

    /** Baştaki sondaki boşluklar ve dosya başı işareti atılır (C# Trim gibi) */
    static String kirp(String s) { int a = 0, b = s.length(); while (a < b && bos(s.charAt(a))) a++; while (b > a && bos(s.charAt(b - 1))) b--; return s.substring(a, b); }
    private static boolean bos(char c) { return Character.isWhitespace(c) || Character.isSpaceChar(c) || c == '\uFEFF' || c == '\u0085'; }
    /** Önce şimdiki, sonra eski key denenir: keyi henüz değişmemiş Server'lara bağlanmaya devam edilir */
    static synchronized void koy(String simdi, String eski) { key = simdi.isEmpty() ? new String[0] : eski.isEmpty() || eski.equals(simdi) ? new String[]{simdi} : new String[]{simdi, eski}; us = new BigInteger[key.length]; }
    static synchronized int adet() { return key.length; }
    /** Pano her zaman açık olduğu için key karşı bilgisayara gitmesin */
    static synchronized boolean icerir(String s) { for (String k : key) if (s.contains(k)) return true; return false; }
    static BigInteger uret(String s) throws IOException {
        byte[] k = Istemci.parolaAnahtari(s, Istemci.metin("VNC-SEL k.txt v1"), 100000), le = Arrays.copyOf(Istemci.birlestir(Istemci.hmac(k, Istemci.metin("us-1")), Istemci.hmac(k, Istemci.metin("us-2"))), 40), be = new byte[40];
        le[0] &= (byte) 0xFE; le[39] |= (byte) 0x80; for (int i = 0; i < 40; i++) be[i] = le[39 - i]; return new BigInteger(1, be);
    }
    static synchronized BigInteger us(int i) throws IOException { if (i >= key.length) throw new IOException("Önce menüden keyini yaz"); if (us[i] == null) us[i] = uret(key[i]); return us[i]; }
    static byte[] kimlik(BigInteger karsi, BigInteger us) throws IOException { return Istemci.hmac(Istemci.metin("VNC-SEL ozel kimlik v1"), Istemci.sayi256(karsi.modPow(us, Istemci.P))); }
}
