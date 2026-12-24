using System;
using System.IO;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;

namespace VncSel
{
    // VNC-SEL güvenli bağlantısı: DH (2048 bit) + parola kanıtı + AES-256 / HMAC-SHA256
    static class Kripto
    {
        public const byte GuvenlikTipi = 219;
        public const int Tur = 60000;
        static readonly BigInteger P = BigInteger.Parse("0ffffffffffffffffc90fdaa22168c234c4c6628b80dc1cd129024e088a67cc74020bbea63b139b22514a08798e3404ddef9519b3cd3a431b302b0a6df25f14374fe1356d6d51c245e485b576625e7ec6f44c42e9a637ed6b0bff5cb6f406b7edee386bfb5a899fa5ae9f24117c4b1fe649286651ece45b3dc2007cb8a163bf0598da48361c55d39a69163fa8fd24cf5f83655d23dca3ad961c62f356208552bb9ed529077096966d670c354e4abc9804f1746c08ca18217c32905e462e36ce3be39e772c180e86039b2783a2ec07a28fb5c55df06f4c52c9de2bcbf6955817183995497cea956ae515d2261898fa051015728e5a8aacaa68ffffffffffffffff", System.Globalization.NumberStyles.HexNumber);

        public static byte[] Rastgele(int n) { var b = new byte[n]; using (var r = RandomNumberGenerator.Create()) r.GetBytes(b); return b; }
        public static byte[] ParolaAnahtari(string parola, byte[] tuz, int tur)
        {
            using (var k = new Rfc2898DeriveBytes(Encoding.UTF8.GetBytes(parola), tuz, tur)) return k.GetBytes(32);
        }
        public static BigInteger GizliUs() { var b = new byte[41]; Array.Copy(Rastgele(40), b, 40); return new BigInteger(b); }
        static byte[] Bayt(BigInteger v)
        {
            var le = v.ToByteArray(); var r = new byte[256];
            for (int i = 0; i < le.Length && i < 256; i++) r[255 - i] = le[i];
            return r;
        }
        static BigInteger Sayi(byte[] be)
        {
            var le = new byte[be.Length + 1];
            for (int i = 0; i < be.Length; i++) le[be.Length - 1 - i] = be[i];
            return new BigInteger(le);
        }
        public static byte[] Acik(BigInteger us) { return Bayt(BigInteger.ModPow(2, us, P)); }
        public static byte[] OrtakSir(byte[] karsi, BigInteger us)
        {
            var k = Sayi(karsi);
            if (k <= 1 || k >= P - 1) throw new IOException("Geçersiz anahtar");
            return Bayt(BigInteger.ModPow(k, us, P));
        }
        public static byte[] Birlestir(params byte[][] p)
        {
            using (var m = new MemoryStream()) { foreach (var b in p) m.Write(b, 0, b.Length); return m.ToArray(); }
        }
        public static byte[] Hmac(byte[] anahtar, params byte[][] p) { using (var h = new HMACSHA256(anahtar)) return h.ComputeHash(Birlestir(p)); }
        public static byte[] Metin(string s) { return Encoding.ASCII.GetBytes(s); }
        public static bool Esit(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            int f = 0; for (int i = 0; i < a.Length; i++) f |= a[i] ^ b[i];
            return f == 0;
        }

        // Klasik VNC parolası (yalnızca başka VNC programlarına izin verilirse)
        public static byte[] VncDes(string parola, byte[] soru)
        {
            var k = new byte[8]; var pb = Encoding.GetEncoding(28591).GetBytes(parola);
            for (int i = 0; i < 8; i++)
            {
                int b = i < pb.Length ? pb[i] : 0, r = 0;
                for (int j = 0; j < 8; j++) if ((b & (1 << j)) != 0) r |= 128 >> j;
                k[i] = (byte)r;
            }
            return DesEcb.Sifrele(k, soru);
        }
    }

    // .NET'in DES sınıfı "zayıf" anahtarları reddettiği için küçük bir DES
    static class DesEcb
    {
        static readonly byte[] IP = { 58,50,42,34,26,18,10,2,60,52,44,36,28,20,12,4,62,54,46,38,30,22,14,6,64,56,48,40,32,24,16,8,57,49,41,33,25,17,9,1,59,51,43,35,27,19,11,3,61,53,45,37,29,21,13,5,63,55,47,39,31,23,15,7 };
        static readonly byte[] FP = { 40,8,48,16,56,24,64,32,39,7,47,15,55,23,63,31,38,6,46,14,54,22,62,30,37,5,45,13,53,21,61,29,36,4,44,12,52,20,60,28,35,3,43,11,51,19,59,27,34,2,42,10,50,18,58,26,33,1,41,9,49,17,57,25 };
        static readonly byte[] EB = { 32,1,2,3,4,5,4,5,6,7,8,9,8,9,10,11,12,13,12,13,14,15,16,17,16,17,18,19,20,21,20,21,22,23,24,25,24,25,26,27,28,29,28,29,30,31,32,1 };
        static readonly byte[] PB = { 16,7,20,21,29,12,28,17,1,15,23,26,5,18,31,10,2,8,24,14,32,27,3,9,19,13,30,6,22,11,4,25 };
        static readonly byte[] PC1 = { 57,49,41,33,25,17,9,1,58,50,42,34,26,18,10,2,59,51,43,35,27,19,11,3,60,52,44,36,63,55,47,39,31,23,15,7,62,54,46,38,30,22,14,6,61,53,45,37,29,21,13,5,28,20,12,4 };
        static readonly byte[] PC2 = { 14,17,11,24,1,5,3,28,15,6,21,10,23,19,12,4,26,8,16,7,27,20,13,2,41,52,31,37,47,55,30,40,51,45,33,48,44,49,39,56,34,53,46,42,50,36,29,32 };
        static readonly byte[] Kay = { 1,1,2,2,2,2,2,2,1,2,2,2,2,2,2,1 };
        static readonly byte[][] SB = {
            new byte[]{14,4,13,1,2,15,11,8,3,10,6,12,5,9,0,7,0,15,7,4,14,2,13,1,10,6,12,11,9,5,3,8,4,1,14,8,13,6,2,11,15,12,9,7,3,10,5,0,15,12,8,2,4,9,1,7,5,11,3,14,10,0,6,13},
            new byte[]{15,1,8,14,6,11,3,4,9,7,2,13,12,0,5,10,3,13,4,7,15,2,8,14,12,0,1,10,6,9,11,5,0,14,7,11,10,4,13,1,5,8,12,6,9,3,2,15,13,8,10,1,3,15,4,2,11,6,7,12,0,5,14,9},
            new byte[]{10,0,9,14,6,3,15,5,1,13,12,7,11,4,2,8,13,7,0,9,3,4,6,10,2,8,5,14,12,11,15,1,13,6,4,9,8,15,3,0,11,1,2,12,5,10,14,7,1,10,13,0,6,9,8,7,4,15,14,3,11,5,2,12},
            new byte[]{7,13,14,3,0,6,9,10,1,2,8,5,11,12,4,15,13,8,11,5,6,15,0,3,4,7,2,12,1,10,14,9,10,6,9,0,12,11,7,13,15,1,3,14,5,2,8,4,3,15,0,6,10,1,13,8,9,4,5,11,12,7,2,14},
            new byte[]{2,12,4,1,7,10,11,6,8,5,3,15,13,0,14,9,14,11,2,12,4,7,13,1,5,0,15,10,3,9,8,6,4,2,1,11,10,13,7,8,15,9,12,5,6,3,0,14,11,8,12,7,1,14,2,13,6,15,0,9,10,4,5,3},
            new byte[]{12,1,10,15,9,2,6,8,0,13,3,4,14,7,5,11,10,15,4,2,7,12,9,5,6,1,13,14,0,11,3,8,9,14,15,5,2,8,12,3,7,0,4,10,1,13,11,6,4,3,2,12,9,5,15,10,11,14,1,7,6,0,8,13},
            new byte[]{4,11,2,14,15,0,8,13,3,12,9,7,5,10,6,1,13,0,11,7,4,9,1,10,14,3,5,12,2,15,8,6,1,4,11,13,12,3,7,14,10,15,6,8,0,5,9,2,6,11,13,8,1,4,10,7,9,5,0,15,14,2,3,12},
            new byte[]{13,2,8,4,6,15,11,1,10,9,3,14,5,0,12,7,1,15,13,8,10,3,7,4,12,5,6,11,0,14,9,2,7,11,4,1,9,12,14,2,0,6,10,13,15,3,5,8,2,1,14,7,4,10,8,13,15,12,9,0,3,5,6,11} };
        static ulong Perm(ulong v, int gen, byte[] t) { ulong r = 0; foreach (var b in t) r = (r << 1) | ((v >> (gen - b)) & 1); return r; }
        public static byte[] Sifrele(byte[] k, byte[] veri)
        {
            ulong kv = 0; foreach (var b in k) kv = (kv << 8) | b;
            ulong cd = Perm(kv, 64, PC1); uint c = (uint)(cd >> 28) & 0xFFFFFFF, d = (uint)cd & 0xFFFFFFF;
            var alt = new ulong[16];
            for (int i = 0; i < 16; i++)
            {
                for (int j = 0; j < Kay[i]; j++) { c = ((c << 1) | (c >> 27)) & 0xFFFFFFF; d = ((d << 1) | (d >> 27)) & 0xFFFFFFF; }
                alt[i] = Perm(((ulong)c << 28) | d, 56, PC2);
            }
            var r = new byte[veri.Length];
            for (int o = 0; o + 8 <= veri.Length; o += 8)
            {
                ulong v = 0; for (int i = 0; i < 8; i++) v = (v << 8) | veri[o + i];
                v = Perm(v, 64, IP); uint L = (uint)(v >> 32), R = (uint)v;
                for (int i = 0; i < 16; i++)
                {
                    ulong x = Perm(R, 32, EB) ^ alt[i]; uint f = 0;
                    for (int s = 0; s < 8; s++)
                    {
                        int b = (int)(x >> (42 - 6 * s)) & 63;
                        f = (f << 4) | SB[s][((b & 32) | ((b & 1) << 4)) | ((b >> 1) & 15)];
                    }
                    uint y = L ^ (uint)Perm(f, 32, PB); L = R; R = y;
                }
                v = Perm(((ulong)R << 32) | L, 64, FP);
                for (int i = 7; i >= 0; i--) { r[o + i] = (byte)v; v >>= 8; }
            }
            return r;
        }
    }

    // Çerçeveli şifreli akış. Flush() ile gönderilir.
    class SifreliAkis : Stream
    {
        readonly Stream alt; readonly byte[] gA, gM, aA, aM; ulong gS, aS;
        readonly MemoryStream tampon = new MemoryStream();
        byte[] gelen = new byte[0]; int yer;
        readonly SymmetricAlgorithm aes = new AesCryptoServiceProvider { KeySize = 256, Mode = CipherMode.CBC, Padding = PaddingMode.PKCS7 };
        readonly SymmetricAlgorithm aesO = new AesCryptoServiceProvider { KeySize = 256, Mode = CipherMode.CBC, Padding = PaddingMode.PKCS7 };
        const int EnFazla = 1 << 20;

        public SifreliAkis(Stream alt, byte[] ana, bool sunucu)
        {
            this.alt = alt;
            byte[] sE = Kripto.Hmac(ana, Kripto.Metin("s2c-enc")), sM = Kripto.Hmac(ana, Kripto.Metin("s2c-mac"));
            byte[] cE = Kripto.Hmac(ana, Kripto.Metin("c2s-enc")), cM = Kripto.Hmac(ana, Kripto.Metin("c2s-mac"));
            if (sunucu) { gA = sE; gM = sM; aA = cE; aM = cM; } else { gA = cE; gM = cM; aA = sE; aM = sM; }
        }
        static byte[] Sira(ulong s) { var b = new byte[8]; for (int i = 0; i < 8; i++) b[i] = (byte)(s >> (8 * i)); return b; }

        public override void Write(byte[] b, int o, int n) { tampon.Write(b, o, n); }
        public override void Flush()
        {
            if (tampon.Length == 0) return;
            var v = tampon.GetBuffer(); int top = (int)tampon.Length;
            for (int o = 0; o < top; o += EnFazla)
            {
                int n = Math.Min(EnFazla, top - o); var iv = Kripto.Rastgele(16); byte[] c;
                using (var t = aes.CreateEncryptor(gA, iv)) c = t.TransformFinalBlock(v, o, n);
                var bas = new byte[20]; Boy(bas, c.Length); Array.Copy(iv, 0, bas, 4, 16);
                var mac = Kripto.Hmac(gM, Sira(gS++), bas, c);
                alt.Write(bas, 0, 20); alt.Write(c, 0, c.Length); alt.Write(mac, 0, 16);
            }
            tampon.SetLength(0);
            if (tampon.Capacity > 8 << 20) tampon.Capacity = 0;
            alt.Flush();
        }
        static void Boy(byte[] b, int n) { b[0] = (byte)(n >> 24); b[1] = (byte)(n >> 16); b[2] = (byte)(n >> 8); b[3] = (byte)n; }
        void Oku(byte[] b, int n) { int o = 0; while (o < n) { int r = alt.Read(b, o, n - o); if (r <= 0) throw new EndOfStreamException(); o += r; } }
        public override int Read(byte[] b, int o, int n)
        {
            if (yer >= gelen.Length)
            {
                var bas = new byte[20]; Oku(bas, 20);
                int len = (bas[0] << 24) | (bas[1] << 16) | (bas[2] << 8) | bas[3];
                if (len <= 0 || len > EnFazla + 32) throw new IOException("Bozuk veri");
                var c = new byte[len]; Oku(c, len); var mac = new byte[16]; Oku(mac, 16);
                var h = Kripto.Hmac(aM, Sira(aS++), bas, c); Array.Resize(ref h, 16);
                if (!Kripto.Esit(h, mac)) throw new IOException("Veri doğrulanamadı");
                var iv = new byte[16]; Array.Copy(bas, 4, iv, 0, 16);
                using (var t = aesO.CreateDecryptor(aA, iv)) gelen = t.TransformFinalBlock(c, 0, len);
                yer = 0;
            }
            int m = Math.Min(n, gelen.Length - yer); Buffer.BlockCopy(gelen, yer, b, o, m); yer += m; return m;
        }
        public override bool CanRead { get { return true; } }
        public override bool CanSeek { get { return false; } }
        public override bool CanWrite { get { return true; } }
        public override long Length { get { throw new NotSupportedException(); } }
        public override long Position { get { throw new NotSupportedException(); } set { throw new NotSupportedException(); } }
        public override long Seek(long a, SeekOrigin b) { throw new NotSupportedException(); }
        public override void SetLength(long a) { throw new NotSupportedException(); }
    }

    // Büyük-uçlu okuma/yazma
    class Kanal
    {
        public Stream S; readonly byte[] t = new byte[8];
        public Kanal(Stream s) { S = s; }
        public byte[] Oku(int n) { var b = new byte[n]; Oku(b, 0, n); return b; }
        public void Oku(byte[] b, int o, int n) { while (n > 0) { int r = S.Read(b, o, n); if (r <= 0) throw new EndOfStreamException(); o += r; n -= r; } }
        public int U8() { Oku(t, 0, 1); return t[0]; }
        public int U16() { Oku(t, 0, 2); return (t[0] << 8) | t[1]; }
        public int S32() { Oku(t, 0, 4); return (t[0] << 24) | (t[1] << 16) | (t[2] << 8) | t[3]; }
        public uint U32() { return (uint)S32(); }
    }
    class Yazici
    {
        public byte[] B = new byte[65536]; public int N;
        public void Yer(int n) { if (N + n > B.Length) Array.Resize(ref B, Math.Max(B.Length * 2, N + n)); }
        public Yazici U8(int v) { Yer(1); B[N++] = (byte)v; return this; }
        public Yazici U16(int v) { Yer(2); B[N++] = (byte)(v >> 8); B[N++] = (byte)v; return this; }
        public Yazici S32(int v) { Yer(4); B[N++] = (byte)(v >> 24); B[N++] = (byte)(v >> 16); B[N++] = (byte)(v >> 8); B[N++] = (byte)v; return this; }
        public Yazici Bayt(byte[] b) { return Bayt(b, 0, b.Length); }
        public Yazici Bayt(byte[] b, int o, int n) { Yer(n); Buffer.BlockCopy(b, o, B, N, n); N += n; return this; }
        public byte[] Al() { var r = new byte[N]; Buffer.BlockCopy(B, 0, r, 0, N); return r; }
    }
}
