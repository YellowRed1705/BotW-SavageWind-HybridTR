# BotW-SavageWind-HybridTR

**The Legend of Zelda: Breath of the Wild – Savage Wind Hybrid Türkçe Yama**

Bu klasör, tek dosyalık Windows kurulum uygulamasının kaynak projesidir.

## Derleme

Windows üzerinde .NET 10 SDK ve internet bağlantısı gerekir. `Build\Build.bat` çalıştırıldığında:

1. Onaylı orijinal v1.3.0 Türkçe metin kaynakları sabit GitHub etiketinden alınır.
2. Orijinal ve hibrit Türkçe kaynakları, iki modun fontları, lisans/atıf dosyaları ve doğrulama manifestleri tek payload içinde hazırlanır.
3. Resmî `BotwTr` derleyicisi Git blob SHA-1 ile doğrulanır.
4. Uygulama self-contained, tek Windows EXE olarak `dist` klasörüne yayımlanır.

**Son kullanıcı EXE'si çevrimdışı kurulum için hazırlanır.** Son kullanıcıdan ayrı bir font, arşiv, script veya .NET Runtime indirmesi istenmez.

## Oyun dosyaları

EXE içine oyun paketleri eklenmez. Orijinal Türkçe ve hibrit Bootup dosyaları, kurulum sırasında kullanıcının kendi SavageWind kurulumundaki `extracted\romfs\Pack\Bootup_EUen.pack` ve varsa `Bootup_USen.pack` dosyalarından üretilir. Böylece dağıtım paketi oyun dosyası içermez.

## Kurulum uygulaması

- Standalone SavageWind klasörünü bulur veya kullanıcıdan `savagewind.exe` seçmesini ister.
- Orijinal Türkçe ve Hibrit Türkçe modlarını ayrı ayrı hazırlar; ikisi de kendi Türkçe fontlarını taşır.
- Önceden bulunan iki mod klasörünü, `mods.txt` dosyasını ve SavageWind arayüz dilini yedekler.
- Hibrit modu `mods.txt` içinde en yüksek önceliğe alır; diğer mod kayıtlarını korur.
- Son kurulumu geri alma / önceki modları geri yükleme seçeneği sunar.
- Kurulumdan sonra Başlat Menüsü kısayolu oluşturur ve Oyunu Başlat düğmesi sunar.
- SWMM+ / UKMM için iki mod klasörünü ayrı ayrı dışa aktarır. İçe aktarma ve Deploy işlemi mod yöneticisinde yapılır.
- Oyun klasörü, mod listesi, uygulama dili, dışa aktarım klasörü ve SavageWind arayüz dili tercihlerini hatırlar.

## Derleme sınırı

Bu kaynak projesi Windows üzerinde .NET 10 SDK ile derlenmelidir. Mevcut çalışma ortamında Windows ve .NET SDK bulunmadığı için bu teslimatta gerçek EXE derlemesi veya Windows oyun kurulumu testi yapılmadı. Bu nedenle kaynak uygulama hazırdır; final EXE henüz doğrulanmış bir çıktı olarak sunulmuyor.
## Güncelleme

- Uygulama açıldığında Beta sürümünü kontrol eder; internet yoksa kurulum ve mevcut modlar etkilenmez.
- **Güncellemeleri kontrol et** düğmesiyle manuel kontrol yapılabilir.
- Yeni sürümün tam EXE paketi indirilir; GitHub Release SHA-256 bilgisi ve `SHA256.txt` karşılaştırılır.
- Mevcut uygulama dosyası ve daha önce kurulmuş Türkçe modlar, güncelleme öncesinde yedeklenir.
- Güncelleme onayı verilmeden veya indirme doğrulanmadan hiçbir dosya değiştirilmez.
- EXE'nin bulunduğu klasöre yazma izni yoksa yönetici izni otomatik istenmez; işlem durdurulur ve neden açıklanır.
- Güncelleme başarısız olursa eski uygulama geri yüklenir.

Güncelleme kanalı: **Beta** (`vX.Y.Z-beta.N`).


### Giris ve fork remote duzeltmesi

Publisher kayitli GitHub CLI oturumunu kullanir; her calistirmada zorunlu giris acmaz. Hedef fork dogrudan klonlanir ve `origin` hedef fork, `upstream` kaynak depo olacak sekilde dogrulanir. Onceki calistirmadan kalan bilinen yanlis remote adresleri guvenli sekilde duzeltilir.

## Arayüz ve ekran ölçeği

Uygulama Windows Per-Monitor V2 DPI farkındalığıyla açılır. Kart başlıkları için ayrı alan kullanılır; dar pencerelerde düğme ve tercih satırları kayar. Arayüzü yeniden boyutlandırırken içeriklerin kesilmemesi hedeflenir.

## Beta 3 arayüz notu

Ana pencere içerik tabanlı otomatik yükseklik kullanır. Ekran alanı daraldığında sayfa dikey kaydırılır; metin ve düğmeler kesilmemelidir. .NET 10 yüksek DPI desteği proje özelliğinden PerMonitorV2 olarak etkinleştirilir.
