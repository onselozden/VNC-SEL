# VNC-SEL

<img src="assets/Server/logo.png" width="96"> <img src="assets/Viewer/logo.png" width="96">

Aynı ağdaki Windows bilgisayarları uzaktan yönetmek için iki parçalı program. **Server** yönetilecek bilgisayara, **Viewer** kendi bilgisayarına kurulur. Hazırlayan: Önsel Özden

**İndir:** https://onselozden.github.io

## Server
- Çift tıklayınca sormadan kurulur ya da güncellenir (yalnızca UAC onayı), Windows servisi olarak açılışta başlar
- Parola yoktur, bağlantıyı **key** açar (aşağıda)
- Kilit ekranında, UAC penceresinde ve oturum açılmadan da çalışacak şekilde yazıldı
- Yalnızca iç ağdan bağlantı kabul eder, art arda yanlış keyde o bilgisayarı bir süre engeller
- Saatin yanındaki simge IP'yi gösterir, biri bağlanınca haber verir; sağ tıkla bağlantı kesilir

## Key (k.txt)
- Kurmadan önce programların yanındaki `k.txt` dosyasına kendi keyinizi yazın (en az 12 karakter), Server ve Viewer aynı keyi kullanır
- Sonradan iki programda da **Key'i değiştir** ile değiştirilir
- Server keyin kendisini değil, yalnızca açık yarısını saklar
- `k.txt` boşsa Server keysiz kurulur: aynı ağda Viewer'ı olan herkes bağlanabilir

## Viewer
- Ağdaki açık bilgisayarları ad, kullanıcı ve IP ile kendisi listeler; başka ağlar eklenebilir
- Favoriler en üstte durur; kapanan bilgisayar 12 veya 24 saat sonra listeden silinir
- Bilgisayarı anakart kimliğinden, olmazsa MAC adresinden, olmazsa adından tanır (format sonrası da)
- Çerçevesiz kontrol penceresi; ince siyah kenardan oran bozulmadan boyutlandırılır
- Sağdaki kutular: Ctrl+Alt+Del, Oran (Sığdır, %100, %75, %50, tam ekran), Kalite (Hızlı, Otomatik, Kayıpsız), Taşı, Küçült, Kapat
- İki yönde dosya, klasör ve metin kopyala-yapıştır; sürükle-bırak ile karşının masaüstüne gönderme
- Aynı anda birden çok bağlantı; hepsi görev çubuğunda tek simge altında toplanır, ana pencere kapansa da sürer
- Bağlantı koparsa kendisi yeniden bağlanır

## Android Viewer
- Ağdaki bilgisayarları telefonda listeler; favori, ad verme, IP ile bağlanma, başka ağ ekleme
- Fare (parmakla imleç) ya da dokunma; iki parmakla yakınlaştırma ve kaydırma, basılı tutunca sağ tık
- Kutular: Ctrl+Alt+Del, Klavye, Fare/Dokunma, Oran, Kalite, Kapat. Klavyede Esc, Tab, Ctrl, Alt, oklar, F1-F12
- Metin kopyala-yapıştır iki yönde; bağlantı koparsa yeniden bağlanır. Android 7 ve üstü
- Dosya aktarımı yok, keysiz kurulan Server'a bağlanmaz

## Windows 7 Server
- `VNC-SEL-Server-Win7.exe`: Windows 7'nin .NET 3.5'iyle çalışır, 32 ve 64 bit aynı exe

## Ortak
- Şifreli bağlantı: 2048 bit DH, AES-256, HMAC-SHA256
- Tema: Windows ile aynı (varsayılan), Beyaz, Siyah
- Windows 10 / 11, ek kurulum gerekmez (.NET Framework 4.5+)

## Sürümler
- **3.2** Viewer masaüstü kısayolunu her kurulumda ve güncellemede oluşturur. Server değişmedi
- **3.1** Kur penceresi kalktı: Server ve Viewer çift tıklayınca doğrudan kurulur
- **3.0** Sesle yazma programı (F8 gibi kısayolu olan) bağlantı penceresi açıkken de çalışır: tuş karşıya gitmez, yazı karşıda imlecin olduğu yere yapışır. Server değişmedi
- **2.9** Güncelleme bağlantısı yeniden dener, sorun olursa nedenini yazar
- **2.8** Server ve Viewer: Kur / Güncelle / Kaldır penceresi, yeni sürümü kendisi bulur ve tek düğmeyle günceller (Windows 7 Server elle güncellenir). Viewer: bağlantılar görev çubuğunda tek simge altında toplanır, logodaki imleç turuncu. Android 2.6'da kaldı
- **2.6** Standart parola kaldırıldı; Android Viewer key düzenine geçti
- **2.5** Karşıdan buraya kopyalama ve sürükleme
- **2.4** k.txt keyi, Key'i değiştir, yeniden çizilen düğmeler
- **2.3** Pencere dışından tutup boyutlandırma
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

Keysiz kurulumda kullanılan gömülü anahtar çifti depoda yoktur; `derle.sh` yoksa yenisini üretir. Kendi derlediğiniz keysiz Server ile yayındaki Viewer bu yüzden birbirine bağlanmaz, k.txt keyiyle bağlanır.

APK: `android` klasöründe `gradle assembleRelease` ya da GitHub'da **Actions > APK**. Bu APK deneme anahtarıyla imzalanır.

## Lisans
MIT
