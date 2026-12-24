package com.onsel.vncsel;

import android.content.*;
import android.security.keystore.*;
import android.util.Base64;
import java.nio.charset.StandardCharsets;
import java.security.*;
import java.util.*;
import javax.crypto.*;
import javax.crypto.spec.GCMParameterSpec;
import org.json.*;

/** Listedeki bilgisayar. Liste yalnızca ana iş parçacığında kullanılır. */
class Pc {
    String ad = "", takma = "", ip = "", kul = "", parola = "", kimlik = "", mac = ""; int port = 5900; long gorulen, son; boolean favori, elle;
    static final ArrayList<Pc> L = new ArrayList<>(); private static boolean yuklendi;
    static final long SAAT = 3600000L;

    boolean aktif() { return System.currentTimeMillis() - gorulen < 16000; }
    String baslik() { return !takma.isEmpty() ? takma : !ad.isEmpty() ? ad : ip; }
    long sonGorulme() { return Math.max(gorulen, son); }
    boolean gorunur(int saat) { return aktif() || favori || (elle && ad.isEmpty()) || System.currentTimeMillis() - sonGorulme() < saat * SAAT; }

    static void yukle(Context c) {
        if (yuklendi) return; yuklendi = true;
        try { JSONArray a = new JSONArray(c.getSharedPreferences("liste", 0).getString("l", "[]")); for (int i = 0; i < a.length(); i++) { JSONObject o = a.getJSONObject(i); Pc p = new Pc(); p.ad = o.optString("ad"); p.takma = o.optString("takma"); p.ip = o.optString("ip"); p.kul = o.optString("kul"); p.parola = Gizle.ac(o.optString("par")); p.kimlik = o.optString("kimlik"); p.mac = o.optString("mac"); p.port = o.optInt("port", 5900); p.son = o.optLong("son"); p.favori = o.optBoolean("fav"); p.elle = o.optBoolean("elle"); if (p.favori || p.ad.isEmpty() || System.currentTimeMillis() - p.son < 30 * 24 * SAAT) L.add(p); } } catch (JSONException ignored) { }
    }
    static void kaydet(Context c) {
        JSONArray a = new JSONArray(); try { for (Pc p : L) a.put(new JSONObject().put("ad", p.ad).put("takma", p.takma).put("ip", p.ip).put("kul", p.kul).put("par", Gizle.kapa(p.parola)).put("kimlik", p.kimlik).put("mac", p.mac).put("port", p.port).put("son", p.sonGorulme()).put("fav", p.favori).put("elle", p.elle)); } catch (JSONException ignored) { }
        c.getSharedPreferences("liste", 0).edit().putString("l", a.toString()).apply();
    }
    private static boolean ortak(String a, String b) { if (a.isEmpty() || b.isEmpty()) return false; List<String> l = Arrays.asList(a.split(",")); for (String x : b.split(",")) if (!x.isEmpty() && l.contains(x)) return true; return false; }
    private boolean belirsiz(String k) { return kimlik.isEmpty() || k.isEmpty(); }
    /** Aynı bilgisayar mı? Önce anakart, sonra MAC, ikisi de yoksa ad */
    private static Pc bul(String ip, String ad, String kimlik, String mac) {
        if (!kimlik.isEmpty()) { for (Pc x : L) if (x.kimlik.equals(kimlik) && x.ad.equalsIgnoreCase(ad)) return x; for (Pc x : L) if (x.kimlik.equals(kimlik) && (x.ip.equals(ip) || !x.aktif())) return x; }
        for (Pc x : L) if (x.belirsiz(kimlik) && ortak(x.mac, mac) && (x.ip.equals(ip) || !x.aktif() || x.ad.equalsIgnoreCase(ad))) return x;
        for (Pc x : L) if (x.ad.isEmpty() && x.ip.equals(ip)) return x;
        for (Pc x : L) if (x.belirsiz(kimlik) && !x.ad.isEmpty() && x.ad.equalsIgnoreCase(ad) && (x.mac.isEmpty() || mac.isEmpty()) && (x.ip.equals(ip) || !x.aktif())) return x;
        return null;
    }
    /** Liste görünümü değiştiyse true */
    static boolean goruldu(String ip, String[] p) {
        String ad = p[1], kul = p[2], kimlik = p.length > 5 ? p[5] : "", mac = p.length > 6 ? p[6] : ""; Pc k = bul(ip, ad, kimlik, mac); if (k != null && System.currentTimeMillis() - k.gorulen < 9500 && !k.ip.equals(ip) && !kimlik.isEmpty() && k.kimlik.equals(kimlik)) return false; // ikinci ağ kartı
        boolean fark = false; for (Pc x : new ArrayList<>(L)) if (x != k && k != null && x.ad.isEmpty() && x.ip.equals(ip) && x.takma.isEmpty() && !x.favori) { if (k.parola.isEmpty()) k.parola = x.parola; L.remove(x); fark = true; } if (k == null) { k = new Pc(); L.add(k); fark = true; } int port = Integer.parseInt(p[3]); fark |= !k.aktif() || !k.ip.equals(ip) || !k.ad.equals(ad) || !k.kul.equals(kul) || k.port != port;
        k.ip = ip; k.ad = ad; k.kul = kul; k.port = port; if (!kimlik.isEmpty()) k.kimlik = kimlik; if (!mac.isEmpty()) k.mac = mac; k.gorulen = System.currentTimeMillis(); return fark;
    }

    /** Parolalar telefonun anahtar deposuyla şifrelenir */
    static class Gizle {
        private static SecretKey anahtar() throws Exception {
            KeyStore k = KeyStore.getInstance("AndroidKeyStore"); k.load(null); Key a = k.getKey("vncsel", null); if (a != null) return (SecretKey) a;
            KeyGenerator g = KeyGenerator.getInstance(KeyProperties.KEY_ALGORITHM_AES, "AndroidKeyStore"); g.init(new KeyGenParameterSpec.Builder("vncsel", KeyProperties.PURPOSE_ENCRYPT | KeyProperties.PURPOSE_DECRYPT).setBlockModes(KeyProperties.BLOCK_MODE_GCM).setEncryptionPaddings(KeyProperties.ENCRYPTION_PADDING_NONE).build()); return g.generateKey();
        }
        static String kapa(String s) { if (s.isEmpty()) return ""; try { Cipher c = Cipher.getInstance("AES/GCM/NoPadding"); c.init(Cipher.ENCRYPT_MODE, anahtar()); return Base64.encodeToString(Istemci.birlestir(c.getIV(), c.doFinal(s.getBytes(StandardCharsets.UTF_8))), Base64.NO_WRAP); } catch (Exception e) { return ""; } }
        static String ac(String s) { if (s.isEmpty()) return ""; try { byte[] b = Base64.decode(s, 0); Cipher c = Cipher.getInstance("AES/GCM/NoPadding"); c.init(Cipher.DECRYPT_MODE, anahtar(), new GCMParameterSpec(128, b, 0, 12)); return new String(c.doFinal(b, 12, b.length - 12), StandardCharsets.UTF_8); } catch (Exception e) { return ""; } }
    }
}
