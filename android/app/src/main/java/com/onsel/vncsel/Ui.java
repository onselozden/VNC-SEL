package com.onsel.vncsel;

import android.app.*;
import android.content.*;
import android.content.res.Configuration;
import android.graphics.*;
import android.graphics.drawable.*;
import android.text.InputType;
import android.util.TypedValue;
import android.view.*;
import android.widget.*;

/** Tema ve ortak görünüm */
class Ui {
    static final String SURUM = "2.6.1";
    static boolean koyu; static int zemin, kart, yazi, soluk, vurgu, kenar, basari, hata;
    static SharedPreferences ayar(Context c) { return c.getSharedPreferences("ayar", 0); }
    static void tema(Context c) {
        int s = ayar(c).getInt("tema", 0); koyu = s == 2 || (s == 0 && (c.getResources().getConfiguration().uiMode & Configuration.UI_MODE_NIGHT_MASK) == Configuration.UI_MODE_NIGHT_YES);
        zemin = koyu ? 0xFF14181F : 0xFFF5F7FA; kart = koyu ? 0xFF20252E : 0xFFFFFFFF; yazi = koyu ? 0xFFEBEEF3 : 0xFF14181F; soluk = koyu ? 0xFF969EAA : 0xFF6E7682; vurgu = koyu ? 0xFF2873FF : 0xFF0A5CFF; kenar = koyu ? 0xFF373E4A : 0xFFDCE0E6; basari = koyu ? 0xFF3CC878 : 0xFF00A050; hata = koyu ? 0xFFFF5A5A : 0xFFC82828;
    }
    static int dp(Context c, float v) { return Math.round(v * c.getResources().getDisplayMetrics().density); }
    static GradientDrawable yuvarlak(int renk, float r, int cizgi, int ck) { GradientDrawable g = new GradientDrawable(); g.setColor(renk); g.setCornerRadius(r); if (cizgi > 0) g.setStroke(cizgi, ck); return g; }
    static Drawable basilir(Drawable d, float r) { return new RippleDrawable(android.content.res.ColorStateList.valueOf(koyu ? 0x33FFFFFF : 0x22000000), d, yuvarlak(-1, r, 0, 0)); }
    static TextView yazi(Context c, String s, float boy, int renk, boolean kalin) { TextView t = new TextView(c); t.setText(s); t.setTextSize(TypedValue.COMPLEX_UNIT_SP, boy); t.setTextColor(renk); if (kalin) t.setTypeface(Typeface.create("sans-serif-medium", 0)); return t; }
    static TextView buton(Context c, String s, boolean dolu, Runnable r) {
        TextView t = yazi(c, s, 15, dolu ? -1 : yazi, true); t.setGravity(Gravity.CENTER); float k = dp(c, 14); t.setBackground(basilir(yuvarlak(dolu ? vurgu : kart, k, dolu ? 0 : dp(c, 1), kenar), k)); t.setMinHeight(dp(c, 48)); t.setPadding(dp(c, 18), 0, dp(c, 18), 0); t.setOnClickListener(v -> r.run()); return t;
    }
    static EditText kutu(Context c, String ipucu, int tur) { EditText e = new EditText(c); e.setHint(ipucu); e.setHintTextColor(soluk); e.setTextColor(yazi); e.setTextSize(16); e.setInputType(tur); e.setSingleLine(true); e.setBackground(yuvarlak(zemin, dp(c, 12), dp(c, 1), kenar)); e.setPadding(dp(c, 14), dp(c, 12), dp(c, 14), dp(c, 12)); return e; }
    static final int PAROLA = InputType.TYPE_CLASS_TEXT | InputType.TYPE_TEXT_VARIATION_PASSWORD, METIN = InputType.TYPE_CLASS_TEXT | InputType.TYPE_TEXT_FLAG_NO_SUGGESTIONS;

    /** Yuvarlak köşeli pencere; tamam null ise tek düğme */
    static Dialog pencere(Activity a, String baslik, View icerik, String tamamYazi, Runnable tamam) {
        Dialog d = new Dialog(a); d.requestWindowFeature(Window.FEATURE_NO_TITLE); LinearLayout l = new LinearLayout(a); l.setOrientation(LinearLayout.VERTICAL); int p = dp(a, 20); l.setPadding(p, p, p, dp(a, 14)); l.setBackground(yuvarlak(kart, dp(a, 22), 0, 0));
        if (baslik != null) l.addView(yazi(a, baslik, 18, yazi, true)); if (icerik != null) { LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(-1, -2, 1); lp.topMargin = dp(a, 14); l.addView(icerik, lp); }
        LinearLayout alt = new LinearLayout(a); alt.setGravity(Gravity.END); LinearLayout.LayoutParams ap = new LinearLayout.LayoutParams(-1, -2); ap.topMargin = dp(a, 18); l.addView(alt, ap);
        alt.addView(buton(a, tamam == null ? "Kapat" : "Vazgeç", false, d::dismiss)); if (tamam != null) { LinearLayout.LayoutParams b = new LinearLayout.LayoutParams(-2, -2); b.leftMargin = dp(a, 10); alt.addView(buton(a, tamamYazi, true, () -> { d.dismiss(); tamam.run(); }), b); }
        d.setContentView(l); Window w = d.getWindow(); w.setBackgroundDrawable(new ColorDrawable(0)); DisplayMetricsGenislik(a, w); w.setSoftInputMode(WindowManager.LayoutParams.SOFT_INPUT_ADJUST_RESIZE); return d;
    }
    private static void DisplayMetricsGenislik(Activity a, Window w) { w.setLayout(Math.min(a.getResources().getDisplayMetrics().widthPixels - dp(a, 32), dp(a, 420)), -2); }
    interface Sec { void sec(int i); }
    static void secim(Activity a, String baslik, String[] s, int secili, Sec f) {
        LinearLayout l = new LinearLayout(a); l.setOrientation(LinearLayout.VERTICAL); ScrollView k = new ScrollView(a); k.addView(l); Dialog d = pencere(a, baslik, k, null, null);
        for (int i = 0; i < s.length; i++) { int n = i; TextView t = yazi(a, s[i], 16, i == secili ? vurgu : yazi, i == secili); t.setGravity(Gravity.CENTER_VERTICAL); t.setMinHeight(dp(a, 48)); t.setPadding(dp(a, 12), 0, dp(a, 12), 0); t.setBackground(basilir(yuvarlak(i == secili ? (koyu ? 0x332873FF : 0x140A5CFF) : 0, dp(a, 12), 0, 0), dp(a, 12))); t.setOnClickListener(v -> { d.dismiss(); f.sec(n); }); l.addView(t, new LinearLayout.LayoutParams(-1, -2)); }
        d.show();
    }
    static void bilgi(Activity a, String s) { pencere(a, null, yazi(a, s, 16, yazi, false), null, null).show(); }
    static void yazSor(Activity a, String baslik, String aciklama, String ilk, int tur, java.util.function.Consumer<String> f) {
        LinearLayout l = new LinearLayout(a); l.setOrientation(LinearLayout.VERTICAL); if (aciklama != null) { TextView t = yazi(a, aciklama, 14, soluk, false); t.setPadding(0, 0, 0, dp(a, 10)); l.addView(t); } EditText e = kutu(a, "", tur); e.setText(ilk); e.setSelection(ilk.length()); l.addView(e, new LinearLayout.LayoutParams(-1, -2));
        Dialog d = pencere(a, baslik, l, "Tamam", () -> f.accept(e.getText().toString())); d.getWindow().setSoftInputMode(WindowManager.LayoutParams.SOFT_INPUT_STATE_VISIBLE | WindowManager.LayoutParams.SOFT_INPUT_ADJUST_RESIZE); e.setImeOptions(android.view.inputmethod.EditorInfo.IME_ACTION_DONE); e.setOnEditorActionListener((v, i, k) -> { d.dismiss(); f.accept(e.getText().toString()); return true; }); d.show(); e.requestFocus();
    }
    static void hakkinda(Activity a) {
        LinearLayout l = new LinearLayout(a); l.setOrientation(LinearLayout.VERTICAL); l.setGravity(Gravity.CENTER_HORIZONTAL); ImageView i = new ImageView(a); i.setImageResource(R.drawable.logo); l.addView(i, dp(a, 84), dp(a, 84));
        TextView t = yazi(a, "VNC-SEL Viewer", 19, yazi, true); t.setPadding(0, dp(a, 12), 0, 0); t.setGravity(Gravity.CENTER); l.addView(t); t = yazi(a, "Sürüm " + SURUM, 15, soluk, false); t.setGravity(Gravity.CENTER); l.addView(t); t = yazi(a, "Hazırlayan: Önsel Özden", 15, yazi, false); t.setPadding(0, dp(a, 12), 0, 0); t.setGravity(Gravity.CENTER); l.addView(t); pencere(a, null, l, null, null).show();
    }
}
