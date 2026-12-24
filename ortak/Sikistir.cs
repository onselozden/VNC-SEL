using System;
using System.IO;

namespace VncSel
{
    // Kesintisiz zlib akışı üretir (sabit Huffman + LZ77, her çağrı sonunda sync flush)
    unsafe class Sikistirici
    {
        bool basladi; ulong bit; int nbit; readonly int[] tablo = new int[1 << 14];
        static readonly ushort[] LK = new ushort[288]; static readonly byte[] LB = new byte[288]; static readonly byte[] DK = new byte[32];
        static readonly byte[] UzKod = new byte[259]; static readonly int[] UzTaban = { 3,4,5,6,7,8,9,10,11,13,15,17,19,23,27,31,35,43,51,59,67,83,99,115,131,163,195,227,258 };
        static readonly byte[] UzEk = { 0,0,0,0,0,0,0,0,1,1,1,1,2,2,2,2,3,3,3,3,4,4,4,4,5,5,5,5,0 };
        static readonly int[] MeTaban = { 1,2,3,4,5,7,9,13,17,25,33,49,65,97,129,193,257,385,513,769,1025,1537,2049,3073,4097,6145,8193,12289,16385,24577 };
        static readonly byte[] MeEk = { 0,0,0,0,1,1,2,2,3,3,4,4,5,5,6,6,7,7,8,8,9,9,10,10,11,11,12,12,13,13 };
        static readonly byte[] MeKod = new byte[32769];
        static int Ters(int v, int n) { int r = 0; for (int i = 0; i < n; i++) { r = (r << 1) | (v & 1); v >>= 1; } return r; }
        static Sikistirici()
        {
            for (int i = 0; i < 288; i++)
            {
                int k, n; if (i < 144) { k = 0x30 + i; n = 8; } else if (i < 256) { k = 0x190 + i - 144; n = 9; } else if (i < 280) { k = i - 256; n = 7; } else { k = 0xC0 + i - 280; n = 8; }
                LK[i] = (ushort)Ters(k, n); LB[i] = (byte)n;
            }
            for (int i = 0; i < 32; i++) DK[i] = (byte)Ters(i, 5);
            for (int c = 0; c < 29; c++) for (int l = UzTaban[c]; l <= (c == 28 ? 258 : UzTaban[c + 1] - 1) && l < 259; l++) UzKod[l] = (byte)c;
            UzKod[258] = 28;
            for (int c = 0; c < 30; c++) for (int l = MeTaban[c]; l <= (c == 29 ? 32768 : MeTaban[c + 1] - 1); l++) MeKod[l] = (byte)c;
        }
        void Bit(byte* o, ref int p, int v, int n)
        {
            bit |= (ulong)(uint)v << nbit; nbit += n;
            while (nbit >= 8) { o[p++] = (byte)bit; bit >>= 8; nbit -= 8; }
        }
        public void Yaz(byte[] veri, int n, Yazici c)
        {
            c.Yer(n + n / 7 + 64); bit = 0; nbit = 0;
            if (!basladi) { c.U8(0x78).U8(0x01); basladi = true; }
            Array.Clear(tablo, 0, tablo.Length);
            fixed (byte* s = veri) fixed (byte* o = c.B) fixed (int* h = tablo)
            {
                int p = c.N, i = 0; Bit(o, ref p, 2, 3);
                while (i < n)
                {
                    if (i + 4 <= n)
                    {
                        uint v = *(uint*)(s + i); uint k = (v * 2654435761u) >> 18;
                        int a = h[k] - 1; h[k] = i + 1;
                        if (a >= 0 && i - a <= 32768 && *(uint*)(s + a) == v)
                        {
                            int l = 4, m = Math.Min(258, n - i);
                            while (l < m && s[a + l] == s[i + l]) l++;
                            int uk = UzKod[l], d = i - a, mk = MeKod[d];
                            Bit(o, ref p, LK[257 + uk], LB[257 + uk]); if (UzEk[uk] > 0) Bit(o, ref p, l - UzTaban[uk], UzEk[uk]);
                            Bit(o, ref p, DK[mk], 5); if (MeEk[mk] > 0) Bit(o, ref p, d - MeTaban[mk], MeEk[mk]);
                            i += l; continue;
                        }
                    }
                    Bit(o, ref p, LK[s[i]], LB[s[i]]); i++;
                }
                Bit(o, ref p, LK[256], LB[256]);
                Bit(o, ref p, 0, 3); if (nbit > 0) Bit(o, ref p, 0, 8 - nbit);
                o[p++] = 0; o[p++] = 0; o[p++] = 0xFF; o[p++] = 0xFF; c.N = p;
            }
        }
    }

    // Kesintisiz zlib akışını çözer
    unsafe class Acici
    {
        bool basladi; byte[] cik = new byte[1 << 18]; int dolu; // çıktının başında son 32K tutulur
        byte[] g; int gp, gn; uint bit; int nbit;
        static readonly int[] LT = { 3,4,5,6,7,8,9,10,11,13,15,17,19,23,27,31,35,43,51,59,67,83,99,115,131,163,195,227,258 };
        static readonly byte[] LE = { 0,0,0,0,0,0,0,0,1,1,1,1,2,2,2,2,3,3,3,3,4,4,4,4,5,5,5,5,0 };
        static readonly int[] DT = { 1,2,3,4,5,7,9,13,17,25,33,49,65,97,129,193,257,385,513,769,1025,1537,2049,3073,4097,6145,8193,12289,16385,24577 };
        static readonly byte[] DE = { 0,0,0,0,1,1,2,2,3,3,4,4,5,5,6,6,7,7,8,8,9,9,10,10,11,11,12,12,13,13 };
        static readonly byte[] SI = { 16,17,18,0,8,7,9,6,10,5,11,4,12,3,13,2,14,1,15 };
        class Agac { public ushort[] T = new ushort[1 << 15]; public int EnUzun; }
        readonly Agac la = new Agac(), da = new Agac(), ca = new Agac(); static Agac sl, sd;

        static void Kur(Agac a, byte[] uz, int o, int n)
        {
            var say = new int[16]; int en = 0; for (int i = 0; i < n; i++) { say[uz[o + i]]++; if (uz[o + i] > en) en = uz[o + i]; }
            a.EnUzun = en = Math.Max(en, 1); say[0] = 0; var son = new int[17]; int k = 0;
            for (int b = 1; b <= 15; b++) { k = (k + say[b - 1]) << 1; son[b] = k; }
            Array.Clear(a.T, 0, 1 << en);
            for (int i = 0; i < n; i++)
            {
                int l = uz[o + i]; if (l == 0) continue; int c = son[l]++, r = 0;
                for (int j = 0; j < l; j++) { r = (r << 1) | (c & 1); c >>= 1; }
                if (r >= 1 << l) throw new IOException("zlib");
                for (; r < 1 << en; r += 1 << l) a.T[r] = (ushort)((i << 4) | l);
            }
        }
        void Doldur() { while (nbit <= 24 && gp < gn) { bit |= (uint)g[gp++] << nbit; nbit += 8; } }
        int Al(int n) { if (n == 0) return 0; Doldur(); if (nbit < n) throw new IOException("zlib eksik"); int v = (int)(bit & ((1u << n) - 1)); bit >>= n; nbit -= n; return v; }
        int Sembol(Agac a) { if (nbit < 16) Doldur(); int e = a.T[bit & ((1u << a.EnUzun) - 1)], l = e & 15; if (l == 0 || l > nbit) throw new IOException("zlib kod"); bit >>= l; nbit -= l; return e >> 4; }
        void Yer(int n) { if (dolu + n > cik.Length) Array.Resize(ref cik, Math.Max(cik.Length * 2, dolu + n)); }

        // Dönen: çıktı dizisi; bas = yeni verinin başladığı yer, uzunluk = bayt sayısı
        public byte[] Coz(byte[] giris, int n, out int bas, out int uzunluk)
        {
            if (dolu > 32768) { Buffer.BlockCopy(cik, dolu - 32768, cik, 0, 32768); dolu = 32768; }
            bas = dolu; g = giris; gp = 0; gn = n; bit = 0; nbit = 0;
            if (!basladi) { gp = 2; basladi = true; }
            while (gp < gn || nbit >= 10)
            {
                Al(1); int tip = Al(2);
                if (tip == 0)
                {
                    int at = nbit & 7; bit >>= at; nbit -= at; int len = Al(16); Al(16); Yer(len);
                    while (len > 0 && nbit >= 8) { cik[dolu++] = (byte)bit; bit >>= 8; nbit -= 8; len--; }
                    if (gp + len > gn) throw new IOException("zlib");
                    Buffer.BlockCopy(g, gp, cik, dolu, len); gp += len; dolu += len; continue;
                }
                Agac L, D;
                if (tip == 1)
                {
                    if (sl == null)
                    {
                        var u = new byte[288]; for (int i = 0; i < 288; i++) u[i] = (byte)(i < 144 ? 8 : i < 256 ? 9 : i < 280 ? 7 : 8);
                        var x = new Agac(); Kur(x, u, 0, 288); for (int i = 0; i < 32; i++) u[i] = 5; var y = new Agac(); Kur(y, u, 0, 32); sd = y; sl = x;
                    }
                    L = sl; D = sd;
                }
                else if (tip == 2)
                {
                    int hl = Al(5) + 257, hd = Al(5) + 1, hc = Al(4) + 4; var u = new byte[320 + 138]; var cu = new byte[19];
                    for (int i = 0; i < hc; i++) cu[SI[i]] = (byte)Al(3);
                    Kur(ca, cu, 0, 19);
                    for (int i = 0; i < hl + hd;)
                    {
                        int s = Sembol(ca); if (s < 16) { u[i++] = (byte)s; continue; }
                        int v = 0, t; if (s == 16) { if (i == 0) throw new IOException("zlib"); v = u[i - 1]; t = 3 + Al(2); } else if (s == 17) t = 3 + Al(3); else t = 11 + Al(7);
                        while (t-- > 0) u[i++] = (byte)v;
                    }
                    Kur(la, u, 0, hl); Kur(da, u, hl, hd); L = la; D = da;
                }
                else throw new IOException("zlib");
                for (;;)
                {
                    int s = Sembol(L);
                    if (s < 256) { if (dolu >= cik.Length) Yer(1); cik[dolu++] = (byte)s; continue; }
                    if (s == 256) break;
                    s -= 257; if (s > 28) throw new IOException("zlib");
                    int len = LT[s] + Al(LE[s]); int ds = Sembol(D); if (ds > 29) throw new IOException("zlib");
                    int d = DT[ds] + Al(DE[ds]); if (d > dolu) throw new IOException("zlib");
                    Yer(len); int q = dolu - d; for (int i = 0; i < len; i++) cik[dolu++] = cik[q++];
                }
            }
            uzunluk = dolu - bas; return cik;
        }
    }

    class PikselBicimi
    {
        public int Bpp = 32, Derinlik = 24, RM = 255, GM = 255, BM = 255, RK = 16, GK = 8, BK = 0; public bool Buyuk;
        public bool Dogal { get { return Bpp == 32 && !Buyuk && RM == 255 && GM == 255 && BM == 255 && RK == 16 && GK == 8 && BK == 0; } }
        public int Bayt { get { return Bpp / 8; } }
        // ZRLE'de 32 bit renkler 3 bayt gider
        public bool UcBayt { get { return Bpp == 32 && Derinlik <= 24 && (Dusuk || Yuksek); } }
        bool Dusuk { get { return Tepe(RM, RK) <= 24 && Tepe(GM, GK) <= 24 && Tepe(BM, BK) <= 24; } }
        bool Yuksek { get { return RK >= 8 && GK >= 8 && BK >= 8; } }
        static int Tepe(int m, int k) { int n = 0; while (m > 0) { n++; m >>= 1; } return n + k; }
        public void Yaz(uint p, Yazici y, bool c)
        {
            uint v = (uint)(((((p >> 16) & 255) * RM + 127) / 255) << RK | ((((p >> 8) & 255) * GM + 127) / 255) << GK | (((p & 255) * BM + 127) / 255) << BK);
            int n = Bayt, a = 0, b = n;
            if (c && UcBayt) { if (Dusuk) b = 3; else a = 1; }
            if (Buyuk) for (int i = b - 1; i >= a; i--) y.U8((int)(v >> (8 * i)) & 255);
            else for (int i = a; i < b; i++) y.U8((int)(v >> (8 * i)) & 255);
        }
        public byte[] Paket()
        {
            return new Yazici().U8(Bpp).U8(Derinlik).U8(Buyuk ? 1 : 0).U8(1).U16(RM).U16(GM).U16(BM).U8(RK).U8(GK).U8(BK).U8(0).U8(0).U8(0).Al();
        }
        public static PikselBicimi Coz(byte[] b)
        {
            return new PikselBicimi { Bpp = b[0], Derinlik = b[1], Buyuk = b[2] != 0, RM = b[4] << 8 | b[5], GM = b[6] << 8 | b[7], BM = b[8] << 8 | b[9], RK = b[10], GK = b[11], BK = b[12] };
        }
    }

    // 64x64 karo kodlayıcı (ZRLE)
    unsafe class Karo
    {
        public readonly uint[] Palet = new uint[128]; public int Renk, Kosu;
        readonly uint[] anah = new uint[512]; readonly short[] sira = new short[512];
        public void Incele(uint* p, int adim, int w, int h)
        {
            Renk = 0; Kosu = 0; uint son = 0; bool ilk = true;
            for (int i = 0; i < 512; i++) sira[i] = -1;
            for (int y = 0; y < h; y++, p += adim)
                for (int x = 0; x < w; x++)
                {
                    uint v = p[x] & 0xFFFFFF; if (!ilk && v == son) continue; ilk = false; son = v; Kosu++;
                    if (Renk > 127) continue;
                    uint k = (v * 2654435761u) >> 23; while (sira[k] >= 0 && anah[k] != v) k = (k + 1) & 511;
                    if (sira[k] < 0) { if (Renk == 127) { Renk = 128; continue; } anah[k] = v; sira[k] = (short)Renk; Palet[Renk++] = v; }
                }
        }
        public bool Foto(int w, int h) { return Renk > 127 && Kosu * 3 > w * h; }
        int Bul(uint v) { uint k = (v * 2654435761u) >> 23; while (anah[k] != v || sira[k] < 0) k = (k + 1) & 511; return sira[k]; }
        static void Uzunluk(Yazici y, int n) { n--; while (n >= 255) { y.U8(255); n -= 255; } y.U8(n); }
        public void Zrle(uint* p, int adim, int w, int h, PikselBicimi f, Yazici y)
        {
            Incele(p, adim, w, h); int cp = f.UcBayt ? 3 : f.Bayt; bool dogal = f.Dogal;
            if (Renk == 1) { y.U8(1); f.Yaz(Palet[0], y, true); return; }
            int ham = w * h * cp, duz = Kosu * (cp + 1), pal = Renk < 128 ? Renk * cp + Kosu * 2 : int.MaxValue;
            int bpp = Renk <= 2 ? 1 : Renk <= 4 ? 2 : 4, pak = Renk <= 16 ? Renk * cp + (w * bpp + 7) / 8 * h : int.MaxValue;
            int en = Math.Min(Math.Min(ham, duz), Math.Min(pal, pak));
            if (en == pak)
            {
                y.U8(Renk); for (int i = 0; i < Renk; i++) f.Yaz(Palet[i], y, true);
                for (int r = 0; r < h; r++, p += adim)
                {
                    int b = 0, n = 0; for (int x = 0; x < w; x++) { b = (b << bpp) | Bul(p[x] & 0xFFFFFF); n += bpp; if (n == 8) { y.U8(b); b = 0; n = 0; } }
                    if (n > 0) y.U8(b << (8 - n));
                }
            }
            else if (en == ham)
            {
                y.U8(0);
                if (dogal) { y.Yer(ham); fixed (byte* o0 = &y.B[y.N]) { byte* o = o0; for (int r = 0; r < h; r++, p += adim) for (int x = 0; x < w; x++) { uint v = p[x]; *o++ = (byte)v; *o++ = (byte)(v >> 8); *o++ = (byte)(v >> 16); } } y.N += ham; }
                else for (int r = 0; r < h; r++, p += adim) for (int x = 0; x < w; x++) f.Yaz(p[x], y, true);
            }
            else
            {
                bool palet = en == pal; if (palet) { y.U8(128 + Renk); for (int i = 0; i < Renk; i++) f.Yaz(Palet[i], y, true); } else y.U8(128);
                uint son = p[0] & 0xFFFFFF; int n = 0;
                for (int r = 0; r < h; r++, p += adim) for (int x = 0; x < w; x++) { uint v = p[x] & 0xFFFFFF; if (v == son) { n++; continue; } Kos(y, f, palet, son, n); son = v; n = 1; }
                Kos(y, f, palet, son, n);
            }
        }
        void Kos(Yazici y, PikselBicimi f, bool palet, uint v, int n)
        {
            if (!palet) { f.Yaz(v, y, true); Uzunluk(y, n); return; }
            int i = Bul(v); if (n == 1) y.U8(i); else { y.U8(i | 128); Uzunluk(y, n); }
        }

        // Çözücü (doğal 32 bit biçim). Dönen: yeni okuma yeri
        public static int Coz(byte[] b, int o, int son, uint* p, int adim, int w, int h)
        {
            if (o >= son) throw new IOException("ZRLE"); int t = b[o++];
            Func<uint> cp = () => { if (o + 3 > son) throw new IOException("ZRLE"); uint v = (uint)(b[o] | b[o + 1] << 8 | b[o + 2] << 16) | 0xFF000000; o += 3; return v; };
            if (t == 0)
            {
                if (o + w * h * 3 > son) throw new IOException("ZRLE");
                fixed (byte* s0 = b) { byte* s = s0 + o; for (int y = 0; y < h; y++, p += adim) for (int x = 0; x < w; x++, s += 3) p[x] = (uint)(s[0] | s[1] << 8 | s[2] << 16) | 0xFF000000; }
                return o + w * h * 3;
            }
            if (t == 1) { uint v = cp(); for (int y = 0; y < h; y++, p += adim) for (int x = 0; x < w; x++) p[x] = v; return o; }
            if (t <= 16)
            {
                var pl = new uint[16]; for (int i = 0; i < t; i++) pl[i] = cp(); int bpp = t <= 2 ? 1 : t <= 4 ? 2 : 4, m = (1 << bpp) - 1;
                if (o + (w * bpp + 7) / 8 * h > son) throw new IOException("ZRLE");
                for (int y = 0; y < h; y++, p += adim) { int n = 0, v = 0; for (int x = 0; x < w; x++) { if (n == 0) { v = b[o++]; n = 8; } n -= bpp; p[x] = pl[(v >> n) & m]; } }
                return o;
            }
            if (t < 128 || t == 129) throw new IOException("ZRLE");
            uint[] q = null; if (t > 128) { q = new uint[128]; for (int i = 0; i < t - 128; i++) q[i] = cp(); }
            int top = w * h, k = 0, cx = 0;
            while (k < top)
            {
                uint v; int n = 1; bool uz = true;
                if (q == null) v = cp(); else { if (o >= son) throw new IOException("ZRLE"); int i = b[o++]; uz = i >= 128; v = q[i & 127]; }
                if (uz) { int e; do { if (o >= son) throw new IOException("ZRLE"); e = b[o++]; n += e; } while (e == 255); }
                if (k + n > top) throw new IOException("ZRLE"); k += n;
                while (n-- > 0) { p[cx++] = v; if (cx == w) { cx = 0; p += adim; } }
            }
            return o;
        }
    }
}
