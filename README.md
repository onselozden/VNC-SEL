# VNC-SEL

<img src="assets/Server/logo.png" width="96"> <img src="assets/Viewer/logo.png" width="96">

Aynı ağdaki Windows bilgisayarları uzaktan yönetmek için iki parçalı program. **Server** yönetilecek bilgisayara, **Viewer** kendi bilgisayarına kurulur. Hazırlayan: Önsel Özden

**İndir:** https://onselozden.github.io (exe'ler `indir/` klasöründe de var)

## Server
- Soru sormadan kurulur (yalnızca UAC onayı), Windows servisi olarak açılışta başlar
- İlk parola **1**. Yanına `parola.txt` konursa onunla kurulur. Kurduktan sonra değiştirin
- Ayarlar ve kaldırma parolayla açılır
- Kilit ekranında, UAC penceresinde ve oturum açılmadan da çalışacak şekilde yazıldı
- Yalnızca iç ağdan bağlantı kabul eder, 8 yanlış parolada o bilgisayarı 5 dakika engeller
- Saatin yanındaki simge IP'yi gösterir, biri bağlanınca haber verir

## Viewer
- Ağdaki açık bilgisayarları ad, kullanıcı ve IP ile kendisi listeler; başka ağlar eklenebilir
- Favoriler en üstte durur; kapanan bilgisayar 12 veya 24 saat sonra listeden silinir
- Bilgisayarı anakart kimliğinden, olmazsa MAC adresinden, olmazsa adından tanır (format sonrası da)
- Çerçevesiz kontrol penceresi; ince siyah kenardan oran bozulmadan boyutlandırılır
- Sağdaki kutular: Ctrl+Alt+Del, Oran (Sığdır, %100, %75, %50, tam ekran), Kalite (Hızlı, Otomatik, Kayıpsız), Taşı, Küçült, Kapat
- İki yönde dosya, klasör ve metin kopyala-yapıştır; sürükle-bırak ile karşının masaüstüne gönderme
- Aynı anda birden çok bağlantı; her biri görev çubuğunda ayrı durur, ana pencere kapansa da sürer
- Bağlantı koparsa kendisi yeniden bağlanır
- Klasik parolalı başka VNC sunucularına da IP yazarak bağlanabilir (bu bağlantılar şifresizdir)

## Android Viewer
- Ağdaki bilgisayarları telefonda listeler; favori, ad verme, IP ile bağlanma, başka ağ ekleme
- Fare (parmakla imleç) ya da dokunma; iki parmakla yakınlaştırma ve kaydırma, basılı tutunca sağ tık
- Kutular: Ctrl+Alt+Del, Klavye, Fare/Dokunma, Oran, Kalite, Kapat. Klavyede Esc, Tab, Ctrl, Alt, oklar, F1-F12
- Metin kopyala-yapıştır iki yönde; bağlantı koparsa yeniden bağlanır. Android 7 ve üstü
- Dosya aktarımı henüz yok

## Windows 7 Server
- `VNC-SEL-Server-Win7.exe`: Windows 7'nin .NET 3.5'iyle çalışır, 32 ve 64 bit aynı exe

## Ortak
- Şifreli bağlantı: 2048 bit DH, AES-256, HMAC-SHA256
- Tema: Windows ile aynı (varsayılan), Beyaz, Siyah
- Windows 10 / 11, ek kurulum gerekmez (.NET Framework 4.5+)

## Sürümler
- **2.0** Android Viewer, Windows 7 Server
- **1.9** Bilgisayarı anakart ve MAC adresinden tanıma
- **1.8** Kapanan bilgisayar 12/24 saat sonra listeden silinir
- **1.7** Ana pencere bağlantılardan bağımsız, görev çubuğunda ayrı
- **1.6** Küçültüp geri getirince bozulma düzeltildi
- **1.5** Windows temasına uyma, favori yalnızca sağ tıktan
- **1.4** Favoriler
- **1.3** Yeni kutular, kenardan boyutlandırma
- **1.2** Viewer'ın açılmama hatası düzeltildi
- **1.1** Dosya aktarımı, çerçevesiz pencere
- **1.0** İlk sürüm

## Derleme
Linux'ta `mono-mcs` ve `binutils-mingw-w64-x86-64` ile: `git clone https://github.com/mono/reference-assemblies ../reference-assemblies && bash derle.sh`

APK: `main` dalına gönderilince GitHub Actions derler, `apk-cikti` dalına koyar. O APK deneme anahtarıyla imzalıdır; `indir/` klasöründeki asıl anahtarla imzalanır.

## Lisans
MIT
