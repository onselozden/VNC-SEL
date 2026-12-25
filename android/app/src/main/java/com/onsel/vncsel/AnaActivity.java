package com.onsel.vncsel;

import android.app.*;
import android.content.*;
import android.graphics.*;
import android.os.*;
import android.text.InputType;
import android.view.*;
import android.widget.*;
import java.net.SocketException;
import java.util.*;

public class AnaActivity extends Activity {
    private final Handler h = new Handler(Looper.getMainLooper()); private Kesif kesif; private LinearLayout liste; private TextView alt; private long basla;
    private final Runnable saniye = new Runnable() { @Override public void run() { ciz(); h.postDelayed(this, 3000); } };

    @Override protected void onCreate(Bundle b) { super.onCreate(b); Pc.yukle(this); String k = oku("key"); Ozel.koy(k, oku("keyEski")); kur(); if (k.isEmpty()) keySor("", null, null); }
    private String oku(String ad) { return Pc.Gizle.ac(Ui.ayar(this).getString(ad, "")); }
    /** Key bir kere yazılır, telefonun anahtar deposuyla şifrelenip saklanır */
    private void keySor(String ilk, String hata, Runnable sonra) {
        Ui.yazSor(this, "Key'i değiştir", hata != null ? hata : "k.txt'ye yazdığın keyin aynısını yaz (en az " + Ozel.EN_AZ + " karakter). Bir kere yazman yeterli.", ilk, InputType.TYPE_CLASS_TEXT | InputType.TYPE_TEXT_FLAG_NO_SUGGESTIONS | InputType.TYPE_TEXT_VARIATION_VISIBLE_PASSWORD, s -> {
            String k = Ozel.kirp(s); if (k.length() < Ozel.EN_AZ) { keySor(s, "Key en az " + Ozel.EN_AZ + " karakter olmalı.", sonra); return; } String simdi = oku("key"), eski = simdi.isEmpty() || simdi.equals(k) ? oku("keyEski") : simdi, g = Pc.Gizle.kapa(k);
            Ozel.koy(k, eski); Ui.ayar(this).edit().putString("key", g).putString("keyEski", Pc.Gizle.kapa(eski)).apply(); if (g.isEmpty()) Ui.bilgi(this, "Key bu telefonda saklanamadı, her açılışta sorulacak."); else if (sonra == null) Ui.bilgi(this, "Key kaydedildi."); if (sonra != null) sonra.run();
        });
    }
    private void kur() {
        Ui.tema(this); Window w = getWindow(); w.setStatusBarColor(Ui.zemin); w.setNavigationBarColor(Ui.zemin); int f = 0; if (!Ui.koyu) { f = View.SYSTEM_UI_FLAG_LIGHT_STATUS_BAR; if (Build.VERSION.SDK_INT >= 26) f |= View.SYSTEM_UI_FLAG_LIGHT_NAVIGATION_BAR; else w.setNavigationBarColor(0xFF14181F); } w.getDecorView().setSystemUiVisibility(f);
        LinearLayout k = new LinearLayout(this); k.setOrientation(LinearLayout.VERTICAL); k.setBackgroundColor(Ui.zemin); int p = Ui.dp(this, 16);
        LinearLayout ust = new LinearLayout(this); ust.setGravity(Gravity.CENTER_VERTICAL); ust.setPadding(p, Ui.dp(this, 12), Ui.dp(this, 6), Ui.dp(this, 8)); ImageView i = new ImageView(this); i.setImageResource(R.drawable.logo); ust.addView(i, Ui.dp(this, 44), Ui.dp(this, 44));
        LinearLayout ya = new LinearLayout(this); ya.setOrientation(LinearLayout.VERTICAL); ya.setPadding(Ui.dp(this, 12), 0, 0, 0); ya.addView(Ui.yazi(this, "VNC-SEL Viewer", 20, Ui.yazi, true)); alt = Ui.yazi(this, "", 13, Ui.soluk, false); ya.addView(alt); ust.addView(ya, new LinearLayout.LayoutParams(0, -2, 1));
        ust.addView(new Simge(this, 0, "Yenile", () -> { if (kesif != null) kesif.simdi = true; basla = SystemClock.elapsedRealtime(); ciz(); }), Ui.dp(this, 48), Ui.dp(this, 48)); ust.addView(new Simge(this, 1, "Menü", this::menu), Ui.dp(this, 48), Ui.dp(this, 48)); k.addView(ust);
        ScrollView s = new ScrollView(this); s.setClipToPadding(false); s.setPadding(p, Ui.dp(this, 4), p, p); liste = new LinearLayout(this); liste.setOrientation(LinearLayout.VERTICAL); s.addView(liste); k.addView(s, new LinearLayout.LayoutParams(-1, 0, 1));
        LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(-1, -2); lp.setMargins(p, Ui.dp(this, 6), p, p); k.addView(Ui.buton(this, "IP ile bağlan", true, this::ipSor), lp); setContentView(k); ciz();
    }
    @Override protected void onResume() {
        super.onResume(); basla = SystemClock.elapsedRealtime();
        try { kesif = new Kesif((ip, a) -> h.post(() -> { if (Pc.goruldu(ip, a)) { Pc.kaydet(this); ciz(); } })); } catch (SocketException e) { kesif = null; } ipler(); h.post(saniye);
    }
    @Override protected void onPause() { super.onPause(); h.removeCallbacks(saniye); if (kesif != null) kesif.kapat(); kesif = null; Pc.kaydet(this); }
    @Override public void onConfigurationChanged(android.content.res.Configuration c) { super.onConfigurationChanged(c); kur(); }
    private int saat() { return Ui.ayar(this).getInt("saat", 24); }
    private void ipler() { if (kesif == null) return; String[] s = new String[Pc.L.size()]; for (int i = 0; i < s.length; i++) s[i] = Pc.L.get(i).ip; kesif.ipler = s; kesif.ekAglar = Ui.ayar(this).getString("ekag", ""); }

    private String imza = "";
    private void ciz() {
        ArrayList<Pc> l = new ArrayList<>(); int acik = 0; for (Pc p : Pc.L) if (p.gorunur(saat())) { l.add(p); if (p.aktif()) acik++; }
        Collections.sort(l, (a, b) -> a.favori != b.favori ? (a.favori ? -1 : 1) : a.aktif() != b.aktif() ? (a.aktif() ? -1 : 1) : a.baslik().compareToIgnoreCase(b.baslik()));
        boolean arar = SystemClock.elapsedRealtime() - basla < 4000; alt.setText(acik > 0 ? acik + " bilgisayar açık" : arar ? "Ağ taranıyor…" : "Açık bilgisayar bulunamadı");
        StringBuilder z = new StringBuilder().append(liste.hashCode()).append(arar); for (Pc p : l) z.append(p.hashCode()).append(p.baslik()).append(p.ip).append(p.kul).append(p.favori).append(p.aktif()); if (z.toString().equals(imza)) return; imza = z.toString(); liste.removeAllViews(); ipler();
        if (l.isEmpty()) { TextView t = Ui.yazi(this, arar ? "Ağ taranıyor…" : "Telefon, bilgisayarlarla aynı Wi-Fi ağında olmalı.\nBilgisayarda VNC-SEL Server kurulu olmalı.", 15, Ui.soluk, false); t.setGravity(Gravity.CENTER); t.setPadding(0, Ui.dp(this, 70), 0, 0); liste.addView(t, new LinearLayout.LayoutParams(-1, -2)); }
        for (Pc p : l) { LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(-1, -2); lp.bottomMargin = Ui.dp(this, 10); liste.addView(satir(p), lp); }
    }
    private View satir(Pc p) {
        LinearLayout s = new LinearLayout(this); s.setGravity(Gravity.CENTER_VERTICAL); int k = Ui.dp(this, 14); s.setPadding(k, k, k, k); s.setBackground(Ui.basilir(Ui.yuvarlak(Ui.kart, Ui.dp(this, 16), Ui.dp(this, 1), Ui.kenar), Ui.dp(this, 16)));
        View n = new View(this); n.setBackground(Ui.yuvarlak(p.aktif() ? Ui.basari : Ui.kenar, Ui.dp(this, 6), 0, 0)); s.addView(n, Ui.dp(this, 12), Ui.dp(this, 12));
        LinearLayout y = new LinearLayout(this); y.setOrientation(LinearLayout.VERTICAL); y.setPadding(k, 0, 0, 0); TextView t = Ui.yazi(this, p.baslik(), 17, p.aktif() ? Ui.yazi : Ui.soluk, true); t.setSingleLine(true); t.setEllipsize(android.text.TextUtils.TruncateAt.END); y.addView(t);
        String a = p.ip + (p.kul.isEmpty() ? "" : "  ·  " + p.kul) + (p.takma.isEmpty() || p.ad.isEmpty() ? "" : "  ·  " + p.ad) + (p.aktif() ? "" : "  ·  kapalı"); t = Ui.yazi(this, a, 14, Ui.soluk, false); t.setSingleLine(true); t.setEllipsize(android.text.TextUtils.TruncateAt.END); y.addView(t); s.addView(y, new LinearLayout.LayoutParams(0, -2, 1));
        if (p.favori) s.addView(new Simge(this, 2, null, null), Ui.dp(this, 28), Ui.dp(this, 28)); s.setOnClickListener(v -> baglan(p)); s.setOnLongClickListener(v -> { pcMenu(p); return true; }); return s;
    }
    private void baglan(Pc p) { if (Ozel.adet() == 0) { keySor("", null, () -> baglan(p)); return; } if (!Pc.L.contains(p)) Pc.L.add(p); Pc.kaydet(this); EkranActivity.pc = p; startActivity(new Intent(this, EkranActivity.class)); }
    private void pcMenu(Pc p) {
        Ui.secim(this, p.baslik(), new String[]{"Bağlan", p.favori ? "Favorilerden çıkar" : "Favorilere ekle", "Ad ver", "Listeden sil"}, -1, i -> {
            if (i == 0) baglan(p); else if (i == 1) { p.favori = !p.favori; bitti(); } else if (i == 2) Ui.yazSor(this, "Ad ver", "Boş bırakırsan bilgisayarın kendi adı görünür.", p.takma, Ui.METIN, s -> { p.takma = s.trim(); bitti(); });
            else { Pc.L.remove(p); bitti(); }
        });
    }
    private void bitti() { Pc.kaydet(this); ciz(); }
    private void ipSor() {
        Ui.yazSor(this, "IP ile bağlan", "Örnek: 10.20.24.50", "", InputType.TYPE_CLASS_PHONE, s -> {
            String[] a = s.trim().split(":"); Integer ip = Kesif.sayi(a[0]); if (ip == null) { Ui.bilgi(this, "IP adresi yanlış yazılmış."); return; } if (!Kesif.icte(ip)) { Ui.bilgi(this, "VNC-SEL yalnızca iç ağdaki bilgisayarlara bağlanır."); return; }
            String adres = a[0].trim(); for (Pc p : Pc.L) if (p.ip.equals(adres) && a.length == 1) { baglan(p); return; } Pc p = new Pc(); p.ip = adres; p.elle = true; p.port = 0; if (a.length > 1) try { p.port = Integer.parseInt(a[1]); } catch (NumberFormatException ignored) { } baglan(p);
        });
    }
    private void menu() {
        Ui.secim(this, "Ayarlar", new String[]{"Tema", "Başka ağ ekle", "Key'i değiştir", "Kapanan bilgisayar süresi", "Hakkında"}, -1, i -> {
            SharedPreferences a = Ui.ayar(this);
            if (i == 0) Ui.secim(this, "Tema", new String[]{"Telefon ile aynı", "Beyaz (açık)", "Siyah (koyu)"}, a.getInt("tema", 0), s -> { a.edit().putInt("tema", s).apply(); imza = ""; kur(); });
            else if (i == 1) Ui.yazSor(this, "Başka ağ ekle", "Örnek: 172.20.20.0/24\nBirden çoksa virgülle ayır.", a.getString("ekag", ""), Ui.METIN, s -> { for (String x : s.trim().split("[,; ]+")) if (!x.isEmpty() && Kesif.agCoz(x) == null) { Ui.bilgi(this, "Ağ yanlış yazılmış: " + x); return; } a.edit().putString("ekag", s.trim()).apply(); ipler(); if (kesif != null) kesif.simdi = true; });
            else if (i == 2) keySor("", null, null);
            else if (i == 3) Ui.secim(this, "Kapanan bilgisayar listede kalsın", new String[]{"12 saat", "24 saat"}, saat() == 12 ? 0 : 1, s -> { a.edit().putInt("saat", s == 0 ? 12 : 24).apply(); ciz(); });
            else Ui.hakkinda(this);
        });
    }

    /** Çizilmiş küçük simge: 0 yenile, 1 menü, 2 yıldız */
    static class Simge extends View {
        final int tur; final Paint p = new Paint(1);
        Simge(Context c, int t, String ad, Runnable r) { super(c); tur = t; if (ad != null) setContentDescription(ad); if (r != null) { setBackground(Ui.basilir(null, Ui.dp(c, 24))); setOnClickListener(v -> r.run()); } }
        @Override protected void onDraw(Canvas c) {
            float m = getWidth() / 2f, b = Ui.dp(getContext(), 1); p.setColor(Ui.yazi); p.setStrokeWidth(2 * b); p.setStrokeCap(Paint.Cap.ROUND); p.setStyle(Paint.Style.STROKE);
            if (tur == 0) { c.drawArc(m - 8 * b, m - 8 * b, m + 8 * b, m + 8 * b, -40, 290, false, p); Path q = new Path(); float x = m + 6.5f * b, y = m - 5 * b; q.moveTo(x + 2.5f * b, y - 5 * b); q.lineTo(x + 1.5f * b, y + 1.5f * b); q.lineTo(x - 5 * b, y); c.drawPath(q, p); }
            else if (tur == 1) { p.setStyle(Paint.Style.FILL); for (int i = -1; i < 2; i++) c.drawCircle(m, m + i * 6.5f * b, 2 * b, p); }
            else { p.setStyle(Paint.Style.FILL); p.setColor(0xFFFFB400); Path q = new Path(); for (int i = 0; i < 10; i++) { double a = Math.PI * i / 5 - Math.PI / 2; float r = (i % 2 == 0 ? 10 : 4.2f) * b; if (i == 0) q.moveTo(m, m - r); else q.lineTo(m + (float) Math.cos(a) * r, m + (float) Math.sin(a) * r); } q.close(); c.drawPath(q, p); }
        }
    }
}
