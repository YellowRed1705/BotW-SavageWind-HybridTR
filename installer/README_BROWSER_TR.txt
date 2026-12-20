HybridTR Browser Installer

Bu paket, Savage Wind Hibrit Türkçe Yama uygulamasının yerel tarayıcı arayüzlü Windows sürümüdür. Kurulum, yedekleme, doğrulama ve geri alma işlemlerini mevcut C# kurulum motoru yürütür.

TEK TIKLA BAŞLAT
1. ZIP dosyasını tamamen bir klasöre çıkarın.
2. Kök klasördeki "00 Hibrit Yamayı Kur.bat" dosyasına çift tıklayın.
3. Uygulama varsayılan tarayıcınızda açılır.
4. Savage Wind oyun klasörünü otomatik buldurun veya savagewind.exe dosyasını elle seçin.
5. Oyun menü dilini belirleyin ve "YAMAYI KUR" düğmesine basın.

Paket kökünde yalnızca "00 Hibrit Yamayı Kur.bat" ve "HybridTR" klasörü bulunur. HybridTR.Server.exe dosyasını doğrudan çalıştırmanız gerekmez.

ARAYÜZ VE İŞLEM TAKİBİ
Arayüz dili Türkçe / English olarak değiştirilebilir. Oyun menü dili ayrıca Türkçe / İngilizce seçilir. Kurulum ve geri alma işlemlerinde gerçek işlem yüzdesi ve mevcut adım gösterilir. Yüzde bilgisi sağlamayan işlemler için yanıltıcı bir ilerleme yüzdesi gösterilmez; hareketli bekleme çubuğu kullanılır. Ayrıntılı işlem kayıtları isteğe bağlı olarak açılır.

GÜNCELLEME VE GERİ DÖNÜŞ
Güncelleme kontrolü yalnızca bu GitHub deposunun resmi Beta Release dosyalarını kabul eder. İndirme öncesi Release asset yolu doğrulanır ve SHA-256 denetimi yapılır. Güncelleme uygulanırken mevcut uygulama dosyaları yedeklenir. Gelişmiş seçenekler altındaki "Önceki uygulama sürümüne dön" seçeneği bu yedeği kullanır.

GÜVENLİK
Yerel sunucu yalnızca 127.0.0.1 üzerinde rastgele bir portta dinler. Her açılışta ayrı oturum anahtarı oluşturulur. Genel ağa açılmaz ve genel amaçlı komut / PowerShell çalıştırma API'si sunmaz.

ÖNEMLİ
Bu bir Beta sürümüdür. GitHub Actions testleri arayüz derlemesini, kurulum motoru regresyonlarını, yerel sunucu oturum doğrulamasını, düzgün kapanmasını ve paket yapısını denetler. Gerçek Savage Wind oyun klasöründe kurulum ve geri alma işlemleri ayrıca kullanıcı bilgisayarında doğrulanmalıdır. İlk denemeyi mümkünse oyun klasörünün bir kopyasında yapın.

Oyun dosyaları, oyun arşivleri ve telifli oyun içerikleri dağıtım paketine eklenmez.
