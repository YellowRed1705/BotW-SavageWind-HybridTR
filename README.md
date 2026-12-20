<p align="center">
  <img src="assets/SavageWind_Hybrid_TR_README_Header.webp" alt="Savage Wind Hibrit Türkçe Yama" width="100%">
</p>

# Savage Wind Hibrit Türkçe Yama

The Legend of Zelda: Breath of the Wild – Savage Wind PC sürümü için hazırlanan hibrit Türkçe yama ve Windows kurulum aracı.

**Orijinal Türkçe çeviri:** Yusuf Talha Alişan. Bazı oyun terimleri ve özel isimlerin İngilizce asıllarına döndürülmesinde yapay zekâ desteğinden yararlanılmıştır.

<details>
<summary>Kurulum ve destek bilgileri</summary>

## İndir ve çalıştır

[**Beta sürümlerini aç**](https://github.com/YellowRed1705/BotW-SavageWind-HybridTR/releases)

Tarayıcı arayüzlü sürümde Release sayfasından <code>BotW-SavageWind-HybridTR-Browser.zip</code> dosyasını indirin. ZIP'i tamamen bir klasöre çıkarın ve kökteki **00 Hibrit Yamayı Kur.bat** dosyasına çift tıklayın. Uygulama varsayılan tarayıcınızda açılır.

Klasörün içinde yalnızca başlatıcı BAT dosyası ve <code>HybridTR</code> klasörü bulunur. Sunucu yalnızca <code>127.0.0.1</code> üzerinde çalışır; genel ağa açılmaz.

Release sayfasında ayrıca <code>BotW-SavageWind-HybridTR-Setup.exe</code> ve <code>SHA256.txt</code> dosyaları bulunur. SHA-256 doğrulaması için:

<pre>Get-FileHash .\BotW-SavageWind-HybridTR-Browser.zip -Algorithm SHA256
Get-FileHash .\BotW-SavageWind-HybridTR-Setup.exe -Algorithm SHA256</pre>

## Arayüz

Ana ekranda oyun klasörünü seçin ve büyük **YAMAYI KUR** düğmesini kullanın. Geri yükleme, uygulama güncellemeleri ve önceki sürüme dönme seçenekleri **Gelişmiş seçenekler** altında bulunur.

- Arayüz dili: Türkçe / English.
- Oyun menü dili: Türkçe / İngilizce.
- Oyun klasörü: otomatik bulma veya <code>savagewind.exe</code> dosyasını elle seçme.
- İşlem takibi: gerçek yüzde, adım bilgisi ve isteğe bağlı günlük ayrıntıları.

Yüzde bilgisi bulunmayan kontrollerde sahte rakam gösterilmez; hareketli bekleme çubuğu kullanılır.

## Desteklenen kurulum

Bu beta, Windows üzerinde Savage Wind standalone kurulumunu hedefler. Oyun klasöründe geçerli <code>savagewind.exe</code> ve gerekli çıkarılmış oyun dosyaları bulunmalıdır. Otomatik bulucu sınırlı sayıda kayıtlı ve yaygın konumu kontrol eder; tüm diskleri baştan sona taramaz. Bulamazsa <code>savagewind.exe</code> dosyasını elle seçin.

SWMM+ / UKMM yönetimi bu tarayıcı kurulum sürümünün kapsamına dahil değildir. Oyun arşivleri, Nintendo oyun dosyaları veya derlenmiş oyun paketleri bu depoda ya da kurulum paketinde dağıtılmaz.

## Yedekleme ve geri alma

Kurulum öncesinde değiştirilecek proje dosyaları, modlar ve ayarlar için yedekleme yapılır. Geri yükleme işlemine başlamadan önce arayüzde gösterilen oyun yolunu mutlaka kontrol edin. Oyunun düzgün çalıştığını doğrulamadan yedekleri silmeyin.

Başlangıç hatası tanılamaları varsayılan olarak <code>%LOCALAPPDATA%\BotW-SavageWind-HybridTR\Logs\startup-errors.log</code> konumuna yazılır.

## Test durumu ve hata bildirimi

GitHub Actions arayüz derlemesini, kurulum motoru regresyon testlerini, yerel sunucu oturum doğrulamasını, düzgün kapanmayı ve ZIP paket yapısını kontrol eder. Bu kontroller gerçek bir Savage Wind oyun klasöründe yama kurulduğunu veya oyun içinde test edildiğini göstermez. İlk gerçek kurulumu mümkünse oyun klasörünün bir kopyasında deneyin.

Sorun yaşarsanız yaptığınız işlemi, seçili oyun yolunu ve hata günlüğünü [GitHub Issues](https://github.com/YellowRed1705/BotW-SavageWind-HybridTR/issues) üzerinden paylaşın. Özel dosya yollarını göndermeden önce kişisel klasör adlarını gizleyin.

## Çeviri deneyim paketi

[Translation Experience & Knowledge Base](docs/translation-experience/README.md), gelecekteki oyun yerelleştirme projeleri için yeniden kullanılabilir prompt, iş akışı, QA ve mühendislik yöntemlerini içerir. BOTW/Savage Wind'e özgü terimler, ID'ler, yollar ve teknik varsayımlar yeni projeye ayrıca doğrulanmadan taşınmamalıdır.

## Lisans ve kaynak

Çeviri metinleri ve türev düzenlemeler, kaynak projede belirtilen **CC BY-NC-SA 4.0** koşulları çerçevesinde paylaşılır. Orijinal <code>BotwTr</code> araçları MIT lisanslıdır. Yeni HybridTR kurulum aracı ve yayınlayıcı kodu için ayrıca lisans belirtilmemiştir; bu kodun MIT kapsamında olduğunu varsaymayın. Ayrıntılar için [üçüncü taraf bildirimlerine](installer/THIRD-PARTY-NOTICES.md) bakın.

</details>
