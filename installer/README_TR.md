# BotW-SavageWind-HybridTR

**The Legend of Zelda: Breath of the Wild – Savage Wind Hybrid Türkçe Yama**

Bu beta yalnızca **Windows Savage Wind standalone** kurulumunu destekler. SWMM+ / UKMM dışa aktarım arayüzü ve kodu mevcut kapsamın dışındadır.

## Akıllı Savage Wind bulucu

Bulucu adayları şu kaynaklardan toplar:

1. RecompLauncher `%APPDATA%\com.recomplauncher.app\library.json`: varsayılan `library_dir`, ek `library_dirs` ve kayıtlı oyunların `path` / `exe` bilgileri.
2. Windows kayıt defterindeki `App Paths\savagewind.exe` kayıtları.
3. Kullanıcının ve ortak Masaüstü / Başlat Menüsü kısayolları.
4. `C:\Recomp Library`, diğer Recomp Library yolları, kullanıcı klasörleri ve yaygın `Games`, `Game`, `Emulation`, `Portable`, `Downloads`, `Tools`, `XboxGames` dizinleri.
5. Varsayılan Steam kurulumları, kayıt defterinde belirtilen Steam konumları ve `libraryfolders.vdf` içindeki ek Steam kitaplıkları.

Tüm diskleri baştan sona taramaz. Arama derinlik ve klasör sayısıyla sınırlandırılır; Windows sistem klasörleri ve bağlantı noktaları atlanır. Her aday `savagewind.exe`, `extracted\exefs\main`, `extracted\romfs\Pack\Bootup_EUen.pack` ve `ResourceSizeTable.product.srsizetable` ile doğrulanır. Birden fazla geçerli kurulum bulunursa puanlanmış adaylar kullanıcıya sunulur.

## Arayüz — Beta 6

- Antrasit zemin, zümrüt yüzeyler ve ölçülü altın vurgular.
- Ana yerleşim pencerenin kullanılabilir genişliğini doldurur; içerik sığmadığında dikey kaydırma açılır.
- SavageWind arayüz dili ve kurulum aracı dili birbirinden bağımsız seçilebilir.
- SavageWind arayüz dili `SAVAGEWIND_MENU_LANG` Windows kullanıcı ortam değişkeniyle ayarlanır; aynı Windows hesabındaki diğer Savage Wind kurulumlarını da etkileyen ortak bir tercihtir.
- Dil seçicileri koyu temada okunaklıdır; düğmeler orta boy dikdörtgen biçimindedir.
- Ayrıntılı teknik günlük kapalı başlar, düğmeyle açılır ve hata durumunda otomatik gösterilir.
- Özgün, altın “B” BOTW temalı simge EXE'ye ve Başlat Menüsü kısayoluna gömülüdür.
- Açılış veya beklenmeyen UI hataları sessizce kapanmak yerine hata penceresi ve tanılama kaydı üretir.

## Kurulum işlevleri

- Orijinal Türkçe ve Hibrit Türkçe modlarını Savage Wind klasörüne kurar; iki mod da kendi Türkçe fontlarını taşır.
- Önceki mod klasörlerini, `mods.txt` dosyasını ve SavageWind arayüz dili tercihlerini yedekler.
- Her Savage Wind oyun klasörünün kurulum / geri alma kaydı ayrı tutulur; başka bir kurulumun kaydı kullanılmaz.
- Beta 6'nın eski tekil kayıt dosyası, yalnızca kayıtlı oyun klasörü seçilen klasörle eşleşiyorsa güvenli biçimde yeni konuma taşınır.
- Hibrit modu `mods.txt` içinde en yüksek önceliğe alır; diğer mod kayıtlarını korur.
- Son kurulumu geri alma / önceki modları geri yükleme seçeneği sunar.
- Geri alma, önceki `mods.txt` dosyasının tamamını bayt düzeyinde geri yükleyerek satır sırasını, yorumları, kodlamayı ve satır sonlarını korur.
- Kurulumdan sonra Başlat Menüsü kısayolu oluşturur ve Oyunu Başlat düğmesi sunar.

## Derleme, test ve güncelleme

Windows üzerinde .NET 10 SDK gerekir. Publisher bu SDK'yı WinGet ile kurabilir. Son kullanıcı EXE'si self-contained, tek dosya ve çevrimdışı kurulum içindir. Uygulama açılışta beta güncellemesini kontrol eder; indirilen EXE hem Release SHA-256 değeri hem GitHub asset digest bilgisiyle doğrulanır.

GitHub Actions kalite kontrolü:
- BotwTr birim testleri Ubuntu üzerinde çalışır.
- Installer rollback regression testleri Windows üzerinde çalışır.
- Windows runner gerçek tek dosyalı GUI EXE'sini derler ve PE mimarisi, GUI subsystem ve SHA-256 değerini kontrol eder.
- Derlenmiş doğrulama paketi CI artifact olarak saklanır; otomatik olarak Release'e yayımlanmaz.

**Mevcut beta sürümü:** `v0.1.0-beta.6`

Gerçek oyun kurulumu, farklı DPI ölçekleri ve farklı mod kombinasyonları için son kullanıcı testi ayrıca gereklidir.
