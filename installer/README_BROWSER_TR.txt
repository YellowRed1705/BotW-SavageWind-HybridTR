HybridTR Browser Installer — Test Build

Bu test sürümü eski WinForms arayüzü yerine yerel tarayıcı arayüzünü kullanır. Kurulum, yedekleme, doğrulama ve geri alma işlemleri mevcut C# installer engine üzerinden yürütülür.

KULLANIM
1. ZIP dosyasını tamamen bir klasöre çıkarın.
2. Kök klasörde yalnızca 00 Hibrit Yamayı Kur.bat ve HybridTR klasörü bulunur.
3. 00 Hibrit Yamayı Kur.bat dosyasına çift tıklayın.
4. Yerel sunucu yalnızca 127.0.0.1 üzerinde rastgele bir portta açılır ve varsayılan tarayıcıda arayüzü başlatır.
5. Oyun klasörünü otomatik bulun veya savagewind.exe dosyasını seçin.

GÜNCELLEME VE GERİ DÖNÜŞ
Arayüzdeki Güncellemeleri kontrol et düğmesi, yalnızca bu GitHub deposunun resmi Beta Release alanında yayımlanmış tarayıcı paketlerini kontrol eder. İndirme öncesi tam Release asset yolu doğrulanır ve SHA-256 denetimi yapılır. Güncelleme uygulanırken mevcut uygulama dosyaları HybridTR\Data\Backups\PreviousVersions altında saklanır. Önceki uygulama sürümüne dön düğmesi bu yedekten geri yükleme yapar.

Bu ilk test paketi GitHub Actions doğrulama artifact'idir; henüz resmi Release değildir. Bu nedenle kendi kendine güncelleme kontrolünde tarayıcı paketini içeren daha yeni bir Beta yayımlanana kadar uyumlu güncelleme bulunmaması beklenir.

Güvenlik: Yerel sunucu yalnızca 127.0.0.1 üzerinde dinler. Her açılışta rastgele oturum anahtarı oluşturur. Sunucu genel amaçlı komut veya PowerShell çalıştırma API'si sunmaz. Oyun dosyaları dağıtım paketine eklenmez.

Gerçek oyun klasöründe kurulum/geri alma, Windows DPI ölçekleri, Windows kullanıcı izinleri ve varsayılan tarayıcı davranışı ayrıca doğrulanmalıdır.
