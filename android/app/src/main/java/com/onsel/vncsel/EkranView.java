package com.onsel.vncsel;

import android.content.Context;
import android.graphics.*;
import android.os.*;
import android.text.InputType;
import android.view.*;
import android.view.inputmethod.*;

/** Karşı ekran: çizim, dokunma, klavye */
class EkranView extends View {
    interface Tuslar { void yazi(String s); void tus(int ks); void ham(int ks, boolean bas); }
    volatile Istemci ist; volatile Bitmap resim; Bitmap imlec; int ix, iy; boolean dokunma; Tuslar tuslar;
    float imX, imY; private float olcek = 1, kx, ky; private boolean sigdir = true; private int tamW, tamH; private final Paint f = new Paint(Paint.FILTER_BITMAP_FLAG), n = new Paint(); private final Handler h = new Handler(Looper.getMainLooper());
    private final int kay = ViewConfiguration.get(getContext()).getScaledTouchSlop();

    EkranView(Context c) { super(c); setFocusable(true); setFocusableInTouchMode(true); if (Build.VERSION.SDK_INT >= 26) setDefaultFocusHighlightEnabled(false); }

    // ---- görünüm ----
    /** Klavye açıkken görüntü küçülmez: ölçek klavyesiz alana göre hesaplanır */
    void alan(int w, int hh) { if (w == tamW && hh == tamH) return; tamW = w; tamH = hh; yerles(); }
    float sigan() { Bitmap b = resim; return b == null || tamW == 0 ? 1 : Math.min((float) tamW / b.getWidth(), (float) tamH / b.getHeight()); }
    void yeniResim(Bitmap b) { boolean ayni = resim != null && resim.getWidth() == b.getWidth() && resim.getHeight() == b.getHeight(); resim = b; if (!ayni) { imX = b.getWidth() / 2f; imY = b.getHeight() / 2f; sigdir = true; } yerles(); }
    void oran(float o) { sigdir = o == 0; if (!sigdir) { olcek = Math.max(sigan(), o); kx = getWidth() / 2f - imX * olcek; ky = getHeight() / 2f - imY * olcek; } yerles(); }
    boolean sigdirMi() { return sigdir; }
    private void yerles() { if (sigdir) olcek = sigan(); else olcek = Math.max(sigan(), olcek); izle(); }
    private void sinirla() { Bitmap b = resim; if (b == null) return; float w = b.getWidth() * olcek, hh = b.getHeight() * olcek; kx = w <= getWidth() ? (getWidth() - w) / 2 : Math.min(0, Math.max(getWidth() - w, kx)); ky = hh <= getHeight() ? (getHeight() - hh) / 2 : Math.min(0, Math.max(getHeight() - hh, ky)); invalidate(); }
    /** İmleci görünür alanda tut */
    private void izle() { float px = getWidth() * .2f, py = getHeight() * .2f, x = kx + imX * olcek, y = ky + imY * olcek; if (x < px) kx += px - x; else if (x > getWidth() - px) kx -= x - (getWidth() - px); if (y < py) ky += py - y; else if (y > getHeight() - py) ky -= y - (getHeight() - py); sinirla(); }
    @Override protected void onSizeChanged(int w, int hh, int a, int b) { yerles(); }
    void cizildi(int x, int y, int w, int hh) { postInvalidateOnAnimation(); }
    @Override protected void onDraw(Canvas c) {
        Bitmap b = resim; if (b == null) return; c.save(); c.translate(kx, ky); c.scale(olcek, olcek); f.setFilterBitmap(olcek != 1); c.drawBitmap(b, 0, 0, f); c.restore();
        Bitmap i = imlec; if (i != null) { float o = Math.max(olcek, getResources().getDisplayMetrics().density * .55f); c.save(); c.translate(kx + imX * olcek, ky + imY * olcek); c.scale(o, o); c.drawBitmap(i, -ix, -iy, f); c.restore(); }
    }

    // ---- dokunma ----
    private float bx, by, sx, sy, uzak, ox, oy, teker, cifX, cifY; private long basla, sonDokun; private int enCok, dugme; private boolean oynadi, uzunOldu, surukle; private int iki; // 0 belirsiz, 1 yakınlaş, 2 kaydır
    private final Runnable uzun = () -> { uzunOldu = true; performHapticFeedback(HapticFeedbackConstants.LONG_PRESS); if (dokunma) git(bx, by); tikla(4); };
    // Çift dokunup sürükleme: Windows basışı ilk tıkla birleştirip çift tık saymasın diye tuşa, çift tık süresi (500 ms) geçince ilk noktada basılır
    private static final int CIFT = 560; private boolean tut, birakildi; private long sonTik; private float tx, ty;
    private final Runnable basTut = () -> { if (!tut) return; tut = false; Istemci i = ist; if (i != null) i.fare((int) tx, (int) ty, 1); dugme = 1; yolla(1); if (birakildi) { birakildi = false; dugme = 0; yolla(0); } };
    private void git(float x, float y) { konum((x - kx) / olcek, (y - ky) / olcek); }
    private void konum(float x, float y) { Bitmap b = resim; if (b == null) return; imX = Math.max(0, Math.min(b.getWidth() - 1, x)); imY = Math.max(0, Math.min(b.getHeight() - 1, y)); invalidate(); yolla(dugme); }
    private void yolla(int d) { if (tut) return; Istemci i = ist; if (i != null) i.fare((int) imX, (int) imY, d); }
    void tikla(int d) { yolla(d); yolla(0); }

    @Override public boolean onTouchEvent(MotionEvent e) {
        int a = e.getActionMasked(), say = e.getPointerCount();
        if (e.isFromSource(InputDevice.SOURCE_MOUSE) && fareyle(e)) return true;
        if (a == MotionEvent.ACTION_DOWN) {
            if (tut) { h.removeCallbacks(basTut); basTut.run(); } basla = e.getEventTime(); bx = sx = e.getX(); by = sy = e.getY(); enCok = 1; oynadi = uzunOldu = surukle = false; iki = 0; teker = 0;
            if (basla - sonDokun < 320 && Math.hypot(bx - cifX, by - cifY) < kay * 5) { surukle = tut = true; birakildi = false; if (dokunma && Math.hypot(bx - cifX, by - cifY) >= kay * 2) git(bx, by); tx = imX; ty = imY; h.postAtTime(basTut, sonTik + CIFT); } else h.postDelayed(uzun, 480);
        } else if (a == MotionEvent.ACTION_POINTER_DOWN) {
            h.removeCallbacks(uzun); enCok = Math.max(enCok, say); if (surukle) { surukle = false; h.removeCallbacks(basTut); if (tut) tut = false; else { dugme = 0; yolla(0); } } if (say == 2) { uzak = aralik(e); ox = (e.getX(0) + e.getX(1)) / 2; oy = (e.getY(0) + e.getY(1)) / 2; }
        } else if (a == MotionEvent.ACTION_MOVE) {
            if (uzunOldu) return true;
            if (say >= 2) {
                float u = aralik(e), mx = (e.getX(0) + e.getX(1)) / 2, my = (e.getY(0) + e.getY(1)) / 2;
                if (iki == 0) { if (Math.abs(u - uzak) > kay * 1.5f) iki = 1; else if (Math.hypot(mx - ox, my - oy) > kay) iki = 2; else return true; oynadi = true; uzak = u; ox = mx; oy = my; }
                if (iki == 1) { float y = Math.max(sigan(), Math.min(Math.max(4, sigan() * 4), olcek * u / Math.max(1, uzak))); kx = mx - (ox - kx) * y / olcek; ky = my - (oy - ky) * y / olcek; olcek = y; sigdir = y <= sigan() * 1.01f; sinirla(); uzak = u; }
                else { teker += my - oy; float adim = 28 * getResources().getDisplayMetrics().density; while (Math.abs(teker) >= adim) { if (teker > 0) { tikla(8); teker -= adim; } else { tikla(16); teker += adim; } } }
                ox = mx; oy = my;
            } else if (enCok == 1) {
                float dx = e.getX() - sx, dy = e.getY() - sy; if (!oynadi) { if (Math.hypot(e.getX() - bx, e.getY() - by) < kay) return true; oynadi = true; h.removeCallbacks(uzun); }
                if (dokunma) { if (surukle) git(e.getX(), e.getY()); else if (olcek > sigan() * 1.01f) { kx += dx; ky += dy; sinirla(); } else git(e.getX(), e.getY()); }
                else { float d = getResources().getDisplayMetrics().density, hiz = (float) Math.hypot(dx, dy) / d, k = (hiz < 2 ? .8f : hiz < 8 ? 1.3f : 2f) / Math.max(olcek, .01f); konum(imX + dx * k, imY + dy * k); izle(); }
            }
            sx = e.getX(); sy = e.getY();
        } else if (a == MotionEvent.ACTION_UP || a == MotionEvent.ACTION_CANCEL) {
            h.removeCallbacks(uzun); boolean kisa = e.getEventTime() - basla < 300;
            if (surukle) { sonDokun = 0; if (!tut) { dugme = 0; yolla(0); } else if (oynadi) birakildi = true; else { h.removeCallbacks(basTut); tut = false; if (a == MotionEvent.ACTION_UP) tikla(1); } }
            else if (a == MotionEvent.ACTION_UP && !oynadi && !uzunOldu && enCok == 1) { if (dokunma) git(bx, by); tikla(1); sonTik = SystemClock.uptimeMillis(); sonDokun = e.getEventTime(); cifX = bx; cifY = by; }
            else if (a == MotionEvent.ACTION_UP && !oynadi && enCok == 2 && kisa) { if (dokunma) git(ox, oy); tikla(4); performHapticFeedback(HapticFeedbackConstants.VIRTUAL_KEY); }
            surukle = false; performClick();
        }
        return true;
    }
    @Override public boolean performClick() { return super.performClick(); }
    private static float aralik(MotionEvent e) { return (float) Math.hypot(e.getX(0) - e.getX(1), e.getY(0) - e.getY(1)); }
    // Telefona takılı gerçek fare
    private boolean fareyle(MotionEvent e) { int b = e.getButtonState(), a = e.getActionMasked(); dugme = a == MotionEvent.ACTION_UP || a == MotionEvent.ACTION_CANCEL ? 0 : (b & 1) | ((b & 4) != 0 ? 2 : 0) | ((b & 2) != 0 ? 4 : 0); git(e.getX(), e.getY()); return true; }
    @Override public boolean onHoverEvent(MotionEvent e) { if (e.isFromSource(InputDevice.SOURCE_MOUSE)) { git(e.getX(), e.getY()); return true; } return super.onHoverEvent(e); }
    @Override public boolean onGenericMotionEvent(MotionEvent e) { if (e.getActionMasked() == MotionEvent.ACTION_SCROLL) { tikla(e.getAxisValue(MotionEvent.AXIS_VSCROLL) > 0 ? 8 : 16); return true; } if (e.isFromSource(InputDevice.SOURCE_MOUSE) && (e.getActionMasked() == MotionEvent.ACTION_BUTTON_PRESS || e.getActionMasked() == MotionEvent.ACTION_BUTTON_RELEASE)) return fareyle(e); return super.onGenericMotionEvent(e); }
    @Override public PointerIcon onResolvePointerIcon(MotionEvent e, int i) { return PointerIcon.getSystemIcon(getContext(), PointerIcon.TYPE_NULL); }

    // ---- klavye ----
    @Override public boolean onCheckIsTextEditor() { return true; }
    @Override public InputConnection onCreateInputConnection(EditorInfo e) {
        e.inputType = InputType.TYPE_CLASS_TEXT | InputType.TYPE_TEXT_VARIATION_VISIBLE_PASSWORD | InputType.TYPE_TEXT_FLAG_NO_SUGGESTIONS; e.imeOptions = EditorInfo.IME_ACTION_NONE | EditorInfo.IME_FLAG_NO_EXTRACT_UI | EditorInfo.IME_FLAG_NO_FULLSCREEN;
        return new BaseInputConnection(this, false) {
            String ara = ""; // klavyenin henüz kesinleştirmediği yazı
            private void degis(String s) { int o = 0; while (o < ara.length() && o < s.length() && ara.charAt(o) == s.charAt(o)) o++; for (int i = ara.codePointCount(o, ara.length()); i > 0; i--) tuslar.tus(0xFF08); if (s.length() > o) tuslar.yazi(s.substring(o)); }
            @Override public boolean commitText(CharSequence t, int k) { degis(t.toString()); ara = ""; return true; }
            @Override public boolean setComposingText(CharSequence t, int k) { degis(t.toString()); ara = t.toString(); return true; }
            @Override public boolean finishComposingText() { ara = ""; return true; }
            @Override public boolean deleteSurroundingText(int once, int sonra) { ara = ""; for (int i = 0; i < Math.min(once, 200); i++) tuslar.tus(0xFF08); for (int i = 0; i < Math.min(sonra, 200); i++) tuslar.tus(0xFFFF); return true; }
            @Override public boolean deleteSurroundingTextInCodePoints(int o, int s) { return deleteSurroundingText(o, s); }
            @Override public boolean performEditorAction(int a) { tuslar.tus(0xFF0D); return true; }
            @Override public boolean sendKeyEvent(KeyEvent e) { return EkranView.this.dispatchKeyEvent(e); }
        };
    }
    static int ozel(int k) {
        if (k >= KeyEvent.KEYCODE_F1 && k <= KeyEvent.KEYCODE_F12) return 0xFFBE + k - KeyEvent.KEYCODE_F1;
        switch (k) {
            case KeyEvent.KEYCODE_DEL: return 0xFF08; case KeyEvent.KEYCODE_FORWARD_DEL: return 0xFFFF; case KeyEvent.KEYCODE_ENTER: case KeyEvent.KEYCODE_NUMPAD_ENTER: return 0xFF0D; case KeyEvent.KEYCODE_TAB: return 0xFF09; case KeyEvent.KEYCODE_ESCAPE: return 0xFF1B;
            case KeyEvent.KEYCODE_DPAD_LEFT: return 0xFF51; case KeyEvent.KEYCODE_DPAD_UP: return 0xFF52; case KeyEvent.KEYCODE_DPAD_RIGHT: return 0xFF53; case KeyEvent.KEYCODE_DPAD_DOWN: return 0xFF54; case KeyEvent.KEYCODE_MOVE_HOME: return 0xFF50; case KeyEvent.KEYCODE_MOVE_END: return 0xFF57; case KeyEvent.KEYCODE_PAGE_UP: return 0xFF55; case KeyEvent.KEYCODE_PAGE_DOWN: return 0xFF56; case KeyEvent.KEYCODE_INSERT: return 0xFF63;
            case KeyEvent.KEYCODE_SHIFT_LEFT: return 0xFFE1; case KeyEvent.KEYCODE_SHIFT_RIGHT: return 0xFFE2; case KeyEvent.KEYCODE_CTRL_LEFT: return 0xFFE3; case KeyEvent.KEYCODE_CTRL_RIGHT: return 0xFFE4; case KeyEvent.KEYCODE_ALT_LEFT: return 0xFFE9; case KeyEvent.KEYCODE_ALT_RIGHT: return 0xFFEA; case KeyEvent.KEYCODE_META_LEFT: return 0xFFEB; case KeyEvent.KEYCODE_CAPS_LOCK: return 0xFFE5;
        }
        return 0;
    }
    static int simge(int cp) { return cp < 0x100 ? cp : 0x01000000 | cp; }
    @Override public boolean onKeyDown(int k, KeyEvent e) { return tusOldu(k, e, true) || super.onKeyDown(k, e); }
    @Override public boolean onKeyUp(int k, KeyEvent e) { return tusOldu(k, e, false) || super.onKeyUp(k, e); }
    @Override public boolean onKeyMultiple(int k, int n, KeyEvent e) { if (k == KeyEvent.KEYCODE_UNKNOWN && e.getCharacters() != null) { tuslar.yazi(e.getCharacters()); return true; } return super.onKeyMultiple(k, n, e); }
    private boolean tusOldu(int k, KeyEvent e, boolean bas) {
        if (k == KeyEvent.KEYCODE_BACK || k == KeyEvent.KEYCODE_VOLUME_UP || k == KeyEvent.KEYCODE_VOLUME_DOWN || k == KeyEvent.KEYCODE_HOME) return false; int o = ozel(k); boolean degistirici = o >= 0xFFE1 && o <= 0xFFEB;
        if (o != 0) { if (degistirici) tuslar.ham(o, bas); else if (bas) tuslar.tus(o); return true; }
        int m = e.getMetaState(); if (e.isCtrlPressed()) m &= ~(KeyEvent.META_CTRL_MASK | KeyEvent.META_ALT_MASK); int c = e.getUnicodeChar(m) & 0x7FFFFFFF; if (c < 32) return false; if (bas) tuslar.yazi(new String(Character.toChars(c))); return true;
    }
}
