# The Legend of Zelda: Breath of the Wild – Savage Wind Hybrid Türkçe Yama

Savage Wind PC için orijinal Türkçe çeviriyi ve hibrit düzenlemeyi tek bir Windows kurulum aracında sunan, ücretsiz ve topluluk odaklı bir projedir.

> **Beta yazılımı:** Kurulum aracını kullanmadan önce aşağıdaki destek koşullarını ve yedekleme notlarını okuyun.


## Translation Experience & Knowledge Base

Bu depo, BOTW/Savage Wind yama çalışmasının yanında gelecekteki oyun yerelleştirme projelerinde de kullanılabilecek yeniden kullanılabilir bir deneyim ve yöntem paketi içerir.

**Yeni bir oyun çeviri projesi için başlangıç noktası:** [Translation Experience & Knowledge Base](docs/translation-experience/README.md)

Paket; AI Master Prompt, evrensel iş akışı, terminoloji ve yerelleştirme yöntemleri, mühendislik/güvenlik ilkeleri, QA ve yayın kontrol listeleri, BOTW vaka çalışması ve yeniden kullanılabilir şablonları kapsar. Yeni bir projede önce bu klasörün README dosyasını, ardından 00 ve 01 numaralı belgeleri okuyun.

> Yöntemler yeniden kullanılabilir; BOTW/Savage Wind'e özgü terimler, ID'ler, yollar, hash'ler, mod yükleyici varsayımları ve kurulum ayrıntıları yeni projeye doğrulanmadan aktarılmamalıdır.


## İndir

[**Beta sürümlerini ve kurulum dosyasını aç**](https://github.com/YellowRed1705/BotW-SavageWind-HybridTR/releases)

Release sayfasında `BotW-SavageWind-HybridTR-Setup.exe` ve `SHA256.txt` dosyaları birlikte yayımlanır. İndirdiğiniz EXE'nin SHA-256 değerini, aynı Release içindeki dosyayla karşılaştırın.

## Desteklenen kurulum

- **Windows Savage Wind standalone** kurulumları.
- Oyun klasöründe geçerli `savagewind.exe`, çıkarılmış oyun dosyaları ve gerekli kaynak paketleri bulunmalıdır.
- Kurucu, RecompLauncher kayıtları, Windows kısayolları, kayıt defteri, yaygın oyun klasörleri ve Steam kitaplıklarından sınırlı bir arama yapar. Bütün diskleri baştan sona taramaz.
- Birden fazla geçerli kurulum bulunursa doğru oyun klasörünü listeden seçebilirsiniz; otomatik bulunamazsa `savagewind.exe` dosyasını kendiniz seçebilirsiniz.

**Desteklenmeyenler:** SWMM+ / UKMM dışa aktarımı bu beta kapsamına dahil değildir. Nintendo oyun dosyaları, oyun arşivleri veya derlenmiş oyun paketleri bu depoda ya da kurulum EXE'sinde dağıtılmaz.

## Dil seçenekleri

Kurulum aracı şu seçenekleri sunar:

- **Hibrit Türkçe:** Hibrit düzenleme etkin.
- **Orijinal Türkçe:** Orijinal çeviri etkin, hibrit düzenleme kapalı.
- **İngilizce:** Her iki Türkçe mod da devre dışı.

Savage Wind arayüz dili ile kurulum aracının arayüz dili birbirinden bağımsız seçilebilir.

**Not:** Savage Wind arayüz dili `SAVAGEWIND_MENU_LANG` adlı Windows kullanıcı ortam değişkeniyle ayarlanır. Bu tercih seçili oyun klasörüne değil, mevcut Windows kullanıcı hesabına aittir; aynı hesapta başlatılan diğer Savage Wind kurulumlarını da etkileyebilir. Bir kurulumun geri alınması bu ortak değeri o kurulumdan önceki kayda döndürdüğü için diğer örneklerin menü dili de değişebilir.

## Kurulum

1. [Beta Release listesini](https://github.com/YellowRed1705/BotW-SavageWind-HybridTR/releases) açın.
2. `BotW-SavageWind-HybridTR-Setup.exe` dosyasını indirin.
3. Aynı sürümdeki `SHA256.txt` ile indirdiğiniz dosyanın bütünlüğünü doğrulayın. PowerShell'de `Get-FileHash .\BotW-SavageWind-HybridTR-Setup.exe -Algorithm SHA256` komutuyla yerel hash'i görebilirsiniz.
4. EXE'yi çalıştırın ve bulunan Savage Wind kurulumunu kontrol edin.
5. İstediğiniz dil seçeneğini belirleyip kurulum adımlarını izleyin.

Kurulum aracı kendi paketindeki metin kaynaklarını, sizin bilgisayarınızdaki oyun dosyalarından mod üretmek için kullanır. Oyun paketleri indirme veya dağıtım yoluyla sağlanmaz.

## Yedekleme ve kaldırma

Kurulum aracı değiştireceği mevcut proje modlarını, `mods.txt` ayarını ve Savage Wind arayüz dili tercihlerini yedeklemeyi ve son kurulumu geri almayı destekler. Geri alma işlemini başlatmadan önce ekrandaki hedef oyun yolunu mutlaka kontrol edin.

Oyun klasörünüzdeki yedekleri kendiniz silmediğiniz sürece saklayın. Beklenmeyen bir hata olursa kurulum aracındaki ayrıntılı günlüğü açın. Başlangıç hatası tanılamaları varsayılan olarak şu konuma yazılır:

`%LOCALAPPDATA%\BotW-SavageWind-HybridTR\Logs\startup-errors.log`

## Bilinen sınırlar ve hata bildirimi

- Bu bir beta sürümüdür; farklı Windows ölçeklerinde, oyun kurulumlarında ve mod kombinasyonlarında gerçek kullanıcı testi önemlidir.
- Otomatik oyun bulucu sınırlı arama yapar. Bulamadığı bir kurulumu elle seçebilirsiniz.
- Kurulum veya geri alma sırasında hata oluşursa oyun klasörünü, seçtiğiniz dil modunu ve hata günlüğünü belirterek [GitHub Issues](https://github.com/YellowRed1705/BotW-SavageWind-HybridTR/issues) üzerinden bildirin.
- Sorunu yeniden üretmek için gereken adımları ve varsa ekran görüntüsünü ekleyin. Kişisel dosya yollarınızı paylaşmadan önce kullanıcı adınızı veya özel klasör adlarınızı gizleyin.

## Teşekkür ve kaynak

Orijinal Türkçe çeviri ve emeği için **Yusuf Talha Alişan'a** teşekkür ederim:

https://github.com/YusufAlisan53/BotW-SavageWind-Turkce

Orijinal kaynak sürümü ve lisans bilgileri kurulum paketindeki üçüncü taraf bildirimlerinde belirtilir. Bazı oyun terimleri ve özel isimlerin İngilizce asıllarına döndürülmesinde yapay zekâ desteğinden yararlanılmıştır.

## Lisans

Çeviri metinleri ve türev düzenlemeler, kaynak projede belirtilen **CC BY-NC-SA 4.0** koşulları çerçevesinde paylaşılır. Orijinal `BotwTr` araçları MIT lisanslıdır. Yeni HybridTR installer ve publisher kodu için henüz ayrı bir lisans tanımlanmamıştır; bu kodun MIT kapsamında olduğunu varsaymayın. Ayrıntılar için [lisans ve üçüncü taraf bildirimlerine](installer/THIRD-PARTY-NOTICES.md) bakın.
