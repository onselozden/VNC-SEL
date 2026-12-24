package com.onsel.vncsel;

import android.app.*;
import android.content.*;
import android.content.res.Configuration;
import android.graphics.*;
import android.os.*;
import android.view.*;
import android.view.inputmethod.InputMethodManager;
import android.widget.*;
import java.io.IOException;

public class EkranActivity extends Activity implements EkranView.Tuslar {
    static Pc pc;
    private final Handler h = new Handler(Looper.getMainLooper()); private volatile Istemci ist; private EkranView ev; private FrameLayout kok; private LinearLayout ana, kutular, tusSatiri; private View kaydir, tusKap; private TextView durum; private int kalite; private volatile boolean bitti; private boolean onde, ilkOldu; private String sonPano = ""; private int klavye; private volatile int nesil;
    private ClipboardManager pano; private final ClipboardManager.OnPrimaryClipChangedListener panoDinle = this::panoBak;

    @Override protected void onCreate(Bundle b) {
        super.onCreate(b); if (pc == null) { finish(); return; } Ui.tema(this); kalite = Ui.ayar(this).getInt("kalite", 1); pano = (ClipboardManager) getSystemService(CLIPBOARD_SERVICE);
        Window w = getWindow(); w.addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON); w.setStatusBarColor(0); w.setNavigationBarColor(0); if (Build.VERSION.SDK_INT >= 28) { WindowManager.LayoutParams lp = w.getAttributes(); lp.layoutInDisplayCutoutMode = WindowManager.LayoutParams.LAYOUT_IN_DISPLAY_CUTOUT_MODE_SHORT_EDGES; w.setAttributes(lp); }
        ev = new EkranView(this); ev.tuslar = this; ev.dokunma = Ui.ayar(this).getBoolean("dokunma", false); kok = new FrameLayout(this); kok.setBackgroundColor(0xFF0B0E13); ana = new LinearLayout(this); kok.addView(ana, new FrameLayout.LayoutParams(-1, -1));
        kutulariYap(); tuslariYap(); durum = Ui.yazi(this, "", 16, 0xFFEBEEF3, true); durum.setGravity(Gravity.CENTER); durum.setBackground(Ui.yuvarlak(0xE6202530, Ui.dp(this, 16), 0, 0)); durum.setPadding(Ui.dp(this, 22), Ui.dp(this, 14), Ui.dp(this, 22), Ui.dp(this, 14)); kok.addView(durum, new FrameLayout.LayoutParams(-2, -2, Gravity.CENTER)); setContentView(kok); diz(); tamEkran();
        kok.setOnApplyWindowInsetsListener((v, i) -> { int alt, sol = 0, sag = 0, ust = 0; if (Build.VERSION.SDK_INT >= 28 && i.getDisplayCutout() != null) { sol = i.getDisplayCutout().getSafeInsetLeft(); sag = i.getDisplayCutout().getSafeInsetRight(); ust = i.getDisplayCutout().getSafeInsetTop(); } if (Build.VERSION.SDK_INT >= 30) alt = i.isVisible(WindowInsets.Type.ime()) ? i.getInsets(WindowInsets.Type.ime()).bottom : 0; else { alt = i.getSystemWindowInsetBottom(); if (alt < Ui.dp(this, 120)) alt = 0; } boolean kap = klavye > 0 && alt == 0; klavye = alt; ana.setPadding(sol, ust, sag, alt); tusKap.setVisibility(alt > 0 && hasWindowFocus() ? View.VISIBLE : View.GONE); if (kap) { birak(); tamEkran(); } return i; });
        ana.addOnLayoutChangeListener((v, a, c, d, e, f, g, j, k) -> alanVer()); baslat();
    }
    @SuppressWarnings("deprecation") private void tamEkran() {
        if (Build.VERSION.SDK_INT >= 30) { getWindow().setDecorFitsSystemWindows(false); WindowInsetsController c = getWindow().getInsetsController(); if (c != null) { c.setSystemBarsBehavior(WindowInsetsController.BEHAVIOR_SHOW_TRANSIENT_BARS_BY_SWIPE); c.hide(WindowInsets.Type.systemBars()); } }
        else getWindow().getDecorView().setSystemUiVisibility(View.SYSTEM_UI_FLAG_IMMERSIVE_STICKY | View.SYSTEM_UI_FLAG_FULLSCREEN | View.SYSTEM_UI_FLAG_HIDE_NAVIGATION | View.SYSTEM_UI_FLAG_LAYOUT_STABLE | View.SYSTEM_UI_FLAG_LAYOUT_FULLSCREEN | View.SYSTEM_UI_FLAG_LAYOUT_HIDE_NAVIGATION);
    }
    private boolean yatay() { return getResources().getConfiguration().orientation == Configuration.ORIENTATION_LANDSCAPE; }
    /** Yatayda kutular sağda, dikeyde altta; görüntünün üstüne binmez */
    private void diz() {
        boolean y = yatay(); ana.removeAllViews(); ana.setOrientation(LinearLayout.VERTICAL); if (tusKap.getParent() != null) ((ViewGroup) tusKap.getParent()).removeView(tusKap); if (ev.getParent() != null) ((ViewGroup) ev.getParent()).removeView(ev); if (kutular.getParent() != null) ((ViewGroup) kutular.getParent()).removeView(kutular);
        LinearLayout g = new LinearLayout(this); g.setOrientation(y ? LinearLayout.HORIZONTAL : LinearLayout.VERTICAL); g.addView(ev, y ? new LinearLayout.LayoutParams(0, -1, 1) : new LinearLayout.LayoutParams(-1, 0, 1));
        kutular.setOrientation(y ? LinearLayout.VERTICAL : LinearLayout.HORIZONTAL); kutular.setGravity(Gravity.CENTER); int a = Ui.dp(this, 5); kutular.setPadding(a, a, a, a);
        FrameLayout k; if (y) { ScrollView s = new ScrollView(this); s.setFillViewport(true); s.setVerticalScrollBarEnabled(false); k = s; } else { HorizontalScrollView s = new HorizontalScrollView(this); s.setFillViewport(true); s.setHorizontalScrollBarEnabled(false); k = s; } k.addView(kutular, y ? new FrameLayout.LayoutParams(-2, -1) : new FrameLayout.LayoutParams(-1, -2)); kaydir = k; g.addView(k, y ? new LinearLayout.LayoutParams(-2, -1) : new LinearLayout.LayoutParams(-1, -2));
        ana.addView(g, new LinearLayout.LayoutParams(-1, 0, 1)); ana.addView(tusKap, new LinearLayout.LayoutParams(-1, -2)); ev.requestFocus();
    }
    private void alanVer() { int w = ana.getWidth() - ana.getPaddingLeft() - ana.getPaddingRight(), hh = ana.getHeight() - ana.getPaddingTop(); if (yatay()) w -= kaydir.getWidth(); else hh -= kaydir.getHeight(); if (w > 0 && hh > 0) ev.alan(w, hh); }
    @Override public void onConfigurationChanged(Configuration c) { super.onConfigurationChanged(c); diz(); tamEkran(); }

    // ---- kutular ----
    private void kutulariYap() {
        kutular = new LinearLayout(this); String[] ad = {"Ctrl+Alt+Del", "Klavye", ev.dokunma ? "Dokunma" : "Fare", "Oran", "Kalite", "Kapat"};
        for (int i = 0; i < 6; i++) { Kutu k = new Kutu(this, i); k.setContentDescription(ad[i]); int n = i; k.setOnClickListener(v -> bas(n, k)); LinearLayout.LayoutParams p = new LinearLayout.LayoutParams(Ui.dp(this, 50), Ui.dp(this, 46)); int a = Ui.dp(this, 3); p.setMargins(a, a, a, a); kutular.addView(k, p); }
    }
    private void bas(int n, Kutu k) {
        SharedPreferences.Editor a = Ui.ayar(this).edit();
        if (n == 0) { Istemci i = ist; if (i != null) { for (int s : new int[]{0xFFE3, 0xFFE9, 0xFFFF}) i.tus(s, true); for (int s : new int[]{0xFFFF, 0xFFE9, 0xFFE3}) i.tus(s, false); } }
        else if (n == 1) { InputMethodManager m = (InputMethodManager) getSystemService(INPUT_METHOD_SERVICE); if (klavye > 0) m.hideSoftInputFromWindow(ev.getWindowToken(), 0); else { ev.requestFocus(); m.showSoftInput(ev, 0); } }
        else if (n == 2) Ui.secim(this, "Parmakla kontrol", new String[]{"Fare: parmağını kaydır, imleç gitsin", "Dokunma: bastığın yere tıklasın"}, ev.dokunma ? 1 : 0, s -> { ev.dokunma = s == 1; a.putBoolean("dokunma", ev.dokunma).apply(); k.setContentDescription(ev.dokunma ? "Dokunma" : "Fare"); k.invalidate(); });
        else if (n == 3) Ui.secim(this, "Oran", new String[]{"Sığdır", "%50", "%75", "%100", "%200"}, ev.sigdirMi() ? 0 : -1, s -> ev.oran(new float[]{0, .5f, .75f, 1, 2}[s]));
        else if (n == 4) Ui.secim(this, "Kalite", new String[]{"Hızlı", "Otomatik", "Kayıpsız"}, kalite, s -> { kalite = s; a.putInt("kalite", s).apply(); Istemci i = ist; if (i != null) { i.kalite = s; i.kodlar(); i.iste(false); } });
        else finish();
    }
    private class Kutu extends View {
        final int tur; final Paint p = new Paint(1); Kutu(Context c, int t) { super(c); tur = t; float r = Ui.dp(c, 11); setBackground(Ui.basilir(Ui.yuvarlak(Ui.koyu ? 0xFF272C36 : 0xFFFFFFFF, r, Ui.dp(c, 1), Ui.koyu ? 0xFF434B59 : 0xFFD0D5DD), r)); }
        @Override protected void onDraw(Canvas c) {
            float b = Ui.dp(getContext(), 10) / 10f, x = getWidth() / 2f, y = getHeight() / 2f; int renk = Ui.koyu ? 0xFFF2F4F8 : 0xFF14181F; p.setColor(renk); p.setStyle(Paint.Style.STROKE); p.setStrokeWidth(1.7f * b); p.setStrokeCap(Paint.Cap.ROUND); p.setStrokeJoin(Paint.Join.ROUND); p.setTextAlign(Paint.Align.CENTER);
            if (tur == 0) { String[] s = {"Ctrl", "Alt", "Del"}; float[][] q = {{-20.5f, -17, -.8f, -1.2f}, {.8f, -17, 20.5f, -1.2f}, {-20.5f, 1.2f, 20.5f, 17}}; for (int i = 0; i < 3; i++) { p.setStyle(Paint.Style.STROKE); p.setStrokeWidth(1.1f * b); c.drawRoundRect(x + q[i][0] * b, y + q[i][1] * b, x + q[i][2] * b, y + q[i][3] * b, 3.2f * b, 3.2f * b, p); p.setStyle(Paint.Style.FILL); p.setTypeface(Typeface.DEFAULT_BOLD); p.setTextSize(8.6f * b); c.drawText(s[i], x + (q[i][0] + q[i][2]) / 2 * b, y + ((q[i][1] + q[i][3]) / 2 + 3) * b, p); } }
            else if (tur == 1) { c.drawRoundRect(x - 13 * b, y - 8.5f * b, x + 13 * b, y + 8.5f * b, 3 * b, 3 * b, p); p.setStyle(Paint.Style.FILL); for (int j = 0; j < 2; j++) for (int i = -2; i < 3; i++) c.drawCircle(x + i * 4.6f * b, y + (-4 + j * 4) * b, 1.1f * b, p); p.setStyle(Paint.Style.STROKE); c.drawLine(x - 5 * b, y + 4.6f * b, x + 5 * b, y + 4.6f * b, p); }
            else if (tur == 2 && !ev.dokunma) { c.drawRoundRect(x - 7.5f * b, y - 12 * b, x + 7.5f * b, y + 12 * b, 7.5f * b, 7.5f * b, p); c.drawLine(x, y - 7.5f * b, x, y - 3 * b, p); }
            else if (tur == 2) { Path q = new Path(); q.moveTo(x - 3 * b, y + 3 * b); q.lineTo(x - 3 * b, y - 8 * b); q.arcTo(x - 3 * b, y - 10.5f * b, x + 2 * b, y - 5.5f * b, 180, 180, false); q.lineTo(x + 2 * b, y - 1 * b); q.lineTo(x + 7 * b, y); q.quadTo(x + 9 * b, y + .6f * b, x + 8.6f * b, y + 3 * b); q.lineTo(x + 7 * b, y + 11.5f * b); q.lineTo(x - 2 * b, y + 11.5f * b); q.lineTo(x - 8 * b, y + 4.5f * b); q.quadTo(x - 6 * b, y + 1 * b, x - 3 * b, y + 3 * b); c.drawPath(q, p); }
            else if (tur == 3) { for (int i = -1; i < 2; i += 2) for (int j = -1; j < 2; j += 2) { float ux = x + i * 11 * b, uy = y + j * 9.5f * b; c.drawLine(x + i * 4 * b, y + j * 3.2f * b, ux, uy, p); c.drawLine(ux, uy, ux - i * 6 * b, uy, p); c.drawLine(ux, uy, ux, uy - j * 6 * b, p); } }
            else if (tur == 4) { c.drawRoundRect(x - 13 * b, y - 10 * b, x + 13 * b, y + 10 * b, 3 * b, 3 * b, p); c.drawCircle(x + 5.5f * b, y - 4 * b, 2.1f * b, p); Path q = new Path(); q.moveTo(x - 13 * b, y + 6 * b); q.lineTo(x - 5 * b, y - 2 * b); q.lineTo(x + 6.5f * b, y + 10 * b); q.moveTo(x + 2 * b, y + 5 * b); q.lineTo(x + 6 * b, y + 1.5f * b); q.lineTo(x + 13 * b, y + 7 * b); c.drawPath(q, p); }
            else { p.setStrokeWidth(2 * b); c.drawLine(x - 7.5f * b, y - 7.5f * b, x + 7.5f * b, y + 7.5f * b, p); c.drawLine(x + 7.5f * b, y - 7.5f * b, x - 7.5f * b, y + 7.5f * b, p); }
        }
    }

    // ---- telefonda olmayan tuşlar ----
    private final int[] KS = {0xFF1B, 0xFF09, 0xFFE3, 0xFFE9, 0xFFE1, 0xFFFF, 0xFF51, 0xFF52, 0xFF54, 0xFF53, 0xFF50, 0xFF57, 0xFF55, 0xFF56}; private final boolean[] tutulu = new boolean[14]; private TextView[] tb;
    private void tuslariYap() {
        String[] ad = {"Esc", "Tab", "Ctrl", "Alt", "Shift", "Del", "←", "↑", "↓", "→", "Home", "End", "PgUp", "PgDn"}; tusSatiri = new LinearLayout(this); int a = Ui.dp(this, 3); tusSatiri.setPadding(a, a, a, a); tb = new TextView[14];
        for (int i = 0; i < 26; i++) {
            int n = i; TextView t = Ui.yazi(this, i < 14 ? ad[i] : "F" + (i - 13), 14, Ui.yazi, true); t.setGravity(Gravity.CENTER); t.setMinWidth(Ui.dp(this, 44)); t.setPadding(Ui.dp(this, 10), 0, Ui.dp(this, 10), 0); if (i < 14) tb[i] = t; tusRenk(t, false);
            t.setOnClickListener(v -> { if (n >= 2 && n <= 4) { tutulu[n] = !tutulu[n]; tusRenk(t, tutulu[n]); ham(KS[n], tutulu[n]); } else tus(n < 14 ? KS[n] : 0xFFBE + n - 14); }); LinearLayout.LayoutParams p = new LinearLayout.LayoutParams(-2, Ui.dp(this, 38)); p.setMargins(a, a, a, a); tusSatiri.addView(t, p);
        }
        HorizontalScrollView s = new HorizontalScrollView(this); s.setHorizontalScrollBarEnabled(false); s.setBackgroundColor(Ui.zemin); s.addView(tusSatiri); s.setVisibility(View.GONE); tusKap = s;
    }
    private void tusRenk(TextView t, boolean basili) { float r = Ui.dp(this, 10); t.setTextColor(basili ? -1 : Ui.yazi); t.setBackground(Ui.basilir(Ui.yuvarlak(basili ? Ui.vurgu : Ui.kart, r, Ui.dp(this, 1), basili ? Ui.vurgu : Ui.kenar), r)); }
    /** Ctrl/Alt/Shift tek tuşluktur: sonraki tuştan sonra bırakılır */
    private void birak() { for (int i = 2; i <= 4; i++) if (tutulu[i]) { tutulu[i] = false; tusRenk(tb[i], false); ham(KS[i], false); } }
    @Override public void ham(int ks, boolean b) { Istemci i = ist; if (i != null) i.tus(ks, b); }
    @Override public void tus(int ks) { ham(ks, true); ham(ks, false); birak(); }
    @Override public void yazi(String s) { for (int i = 0; i < s.length(); ) { int c = s.codePointAt(i); i += Character.charCount(c); if (c == '\n') tus(0xFF0D); else if (c == '\t') tus(0xFF09); else if (c >= 32) tus(EkranView.simge(c)); } }

    // ---- bağlantı ----
    private void yaz(String s) { h.post(() -> { durum.setText(s == null ? "" : s); durum.setVisibility(s == null ? View.GONE : View.VISIBLE); }); }
    private void baslat() { int n = ++nesil; Pc p = pc; String kayitli = p.parola, st = Pc.Gizle.ac(Ui.ayar(this).getString("standart", "")), standart = st.isEmpty() ? "1" : st; new Thread(() -> dongu(n, p, kayitli.isEmpty() ? standart : kayitli)).start(); }
    private void dongu(int n, Pc p, String parola) {
        for (int deneme = 0; !bitti && n == nesil; deneme++) {
            Istemci i = new Istemci(olay); i.kalite = kalite; try {
                yaz(ilkOldu ? "Yeniden bağlanıyor…" : p.baslik() + "\nBağlanıyor…"); int sor = p.port <= 0 || ilkOldu || deneme > 0 ? Kesif.portSor(p.ip) : 0, port = sor > 0 ? sor : p.port > 0 ? p.port : 5900; i.baglan(p.ip, port, parola); if (bitti || n != nesil) { i.kapat(); return; }
                ist = i; ev.ist = i; i.duraklat(!onde); ilkOldu = true; deneme = 0; yaz(null); h.post(() -> { p.son = System.currentTimeMillis(); p.port = port; Pc.kaydet(this); panoBak(); }); i.calis();
            } catch (Istemci.ParolaHatasi e) { h.post(() -> parolaSor(p)); return; }
            catch (IOException | RuntimeException e) { if (bitti || n != nesil) return; if (!ilkOldu && deneme == 0) continue; if (!ilkOldu) { String m = e.getMessage() == null ? "Bağlanılamadı" : e.getMessage(); h.post(() -> hataGoster(m)); return; } }
            finally { i.kapat(); if (ist == i) { ist = null; ev.ist = null; } }
            if (!bitti && n == nesil) { yaz("Bağlantı koptu\nYeniden bağlanıyor…"); Kesif.uyu(Math.min(5000, 700 + deneme * 700)); }
        }
    }
    private void parolaSor(Pc p) {
        if (bitti || isFinishing()) return; yaz(null); EditText e = Ui.kutu(this, "Parola", Ui.PAROLA); boolean[] ok = {false}; Runnable git = () -> { ok[0] = true; p.parola = e.getText().toString(); baslat(); };
        Dialog d = Ui.pencere(this, p.baslik() + " parolası", e, "Bağlan", git); e.setImeOptions(android.view.inputmethod.EditorInfo.IME_ACTION_DONE); e.setOnEditorActionListener((v, i, k) -> { git.run(); d.dismiss(); return true; }); d.setOnDismissListener(x -> { if (!ok[0]) finish(); else tamEkran(); }); d.getWindow().setSoftInputMode(WindowManager.LayoutParams.SOFT_INPUT_STATE_VISIBLE); d.show(); e.requestFocus();
    }
    private void hataGoster(String s) { if (bitti || isFinishing()) return; yaz(null); boolean[] ok = {false}; Dialog d = Ui.pencere(this, pc.baslik(), Ui.yazi(this, s, 16, Ui.yazi, false), "Yeniden dene", () -> { ok[0] = true; baslat(); }); d.setOnDismissListener(x -> { if (!ok[0]) finish(); }); d.show(); }

    private final Istemci.Olay olay = new Istemci.Olay() {
        Bitmap b;
        @Override public void boyut(int w, int hh) { Bitmap y = Bitmap.createBitmap(w, hh, Bitmap.Config.ARGB_8888); y.setHasAlpha(false); y.eraseColor(0xFF000000); b = y; h.post(() -> ev.yeniResim(y)); }
        @Override public void cizildi(int x, int y, int w, int hh) { Istemci i = ist; if (i == null || i.W != b.getWidth() || i.H != b.getHeight()) return; b.setPixels(i.resim, y * i.W + x, i.W, x, y, w, hh); ev.cizildi(x, y, w, hh); }
        @Override public void imlec(int w, int hh, int x, int y, int[] p) { Bitmap m = w > 0 && hh > 0 ? Bitmap.createBitmap(p, w, hh, Bitmap.Config.ARGB_8888) : null; h.post(() -> { ev.imlec = m; ev.ix = x; ev.iy = y; ev.invalidate(); }); }
        @Override public void pano(String s) { h.post(() -> { if (s.isEmpty() || s.equals(sonPano)) return; sonPano = s; try { pano.setPrimaryClip(ClipData.newPlainText("VNC-SEL", s)); } catch (RuntimeException ignored) { } }); }
        @Override public int[] jpeg(byte[] v, int w, int hh) { Bitmap m = BitmapFactory.decodeByteArray(v, 0, v.length); if (m == null || m.getWidth() != w || m.getHeight() != hh) return null; int[] r = new int[w * hh]; m.getPixels(r, 0, w, 0, 0, w, hh); m.recycle(); return r; }
    };

    // ---- pano: her zaman açık ----
    private void panoBak() { Istemci i = ist; if (i == null || !hasWindowFocus()) return; try { ClipData c = pano.getPrimaryClip(); if (c == null || c.getItemCount() == 0) return; CharSequence t = c.getItemAt(0).getText(); if (t == null || t.length() == 0 || t.toString().equals(sonPano)) return; sonPano = t.toString(); i.panoYolla(sonPano); } catch (RuntimeException ignored) { } }
    @Override public void onWindowFocusChanged(boolean f) { super.onWindowFocusChanged(f); if (f) { if (klavye == 0) tamEkran(); panoBak(); } }
    @Override protected void onStart() { super.onStart(); if (pano != null) pano.addPrimaryClipChangedListener(panoDinle); onde = true; Istemci i = ist; if (i != null) i.duraklat(false); }
    @Override protected void onStop() { super.onStop(); if (pano != null) pano.removePrimaryClipChangedListener(panoDinle); onde = false; Istemci i = ist; if (i != null) i.duraklat(true); }
    @Override protected void onDestroy() { super.onDestroy(); bitti = true; Istemci i = ist; if (i != null) new Thread(i::kapat).start(); }
    @SuppressWarnings("deprecation") @Override public void onBackPressed() { Ui.pencere(this, null, Ui.yazi(this, "Bağlantı kapatılsın mı?", 16, Ui.yazi, false), "Kapat", this::finish).show(); }
}
