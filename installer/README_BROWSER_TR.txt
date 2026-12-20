HybridTR Browser Installer

Bu paket, Savage Wind Hibrit Türkçe Yama uygulamasının yerel tarayıcı arayüzlü Windows sürümüdür. Kurulum, yedekleme, doğrulama ve geri alma işlemlerini mevcut C# kurulum motoru yürütür.

TEK TIKLA BAŞLAT
1. ZIP dosyasını tamamen bir klasöre çıkarın.
2. Kök klasördeki "00 Hibrit Yamayı Kur.bat" dosyasına çift tıklayın.
3. Uygulama Edge veya Chrome üzerinde ayrı bir uygulama penceresinde açılır.
4. Savage Wind oyun klasörünü otomatik buldurun veya savagewind.exe dosyasını elle seçin.
5. Oyun menü dilini belirleyin ve "YAMAYI KUR" düğmesine basın.

Paket kökünde yalnızca "00 Hibrit Yamayı Kur.bat" ve "HybridTR" klasörü bulunur. HybridTR.Server.exe dosyasını doğrudan çalıştırmanız gerekmez.

ARAYÜZ VE İŞLEM TAKİBİ
Uygulama ana ekranında Savage Wind Hibrit Türkçe Yama panoramik başlığı kullanılır. Oyun arama işlemi önce kayıtlı konumları ve RecompLauncher kitaplığını kontrol eder; geçerli kurulum bulunduğunda geniş disk taramasını durdurur. İşlem sırasında güncel adım, ayrıntılı günlük ve animasyonlu ilerleme çubuğu gösterilir.
Arayüz dili Türkçe / English olarak değiştirilebilir. Oyun menü dili ayrıca Türkçe / İngilizce seçilir. Kurulum ve geri alma işlemlerinde gerçek işlem yüzdesi ve mevcut adım gösterilir. Yüzde bilgisi sağlamayan işlemler için yanıltıcı bir ilerleme yüzdesi gösterilmez; hareketli bekleme çubuğu kullanılır. Ayrıntılı işlem kayıtları isteğe bağlı olarak açılır.

GÜNCELLEME VE GERİ DÖNÜŞ
Güncelleme kontrolü yalnızca bu GitHub deposunun resmi Beta Release dosyalarını kabul eder. İndirme öncesi Release asset yolu doğrulanır ve SHA-256 denetimi yapılır. Güncelleme uygulanırken mevcut uygulama dosyaları yedeklenir. Gelişmiş seçenekler altındaki "Önceki uygulama sürümüne dön" seçeneği bu yedeği kullanır.

KAPATMA
Yama kurulumu başarıyla tamamlandığında sağ üstteki Kapat düğmesi vurgulanır. Bu düğmeye basıldığında uygulamanın açtığı ayrı tarayıcı penceresi kapatılır ve yerel C# sunucusu otomatik olarak durdurulur. Kullanıcının Görev Yöneticisi'nden ayrıca işlem sonlandırması gerekmez.

GÜVENLİK
Yerel sunucu yalnızca 127.0.0.1 üzerinde rastgele bir portta dinler. Her açılışta ayrı oturum anahtarı oluşturulur. Genel ağa açılmaz ve genel amaçlı komut / PowerShell çalıştırma API'si sunmaz.

ÖNEMLİ
Bu bir Beta sürümüdür. GitHub Actions testleri arayüz derlemesini, kurulum motoru regresyonlarını, yerel sunucu oturum doğrulamasını, düzgün kapanmasını ve paket yapısını denetler. Gerçek Savage Wind oyun klasöründe kurulum ve geri alma işlemleri ayrıca kullanıcı bilgisayarında doğrulanmalıdır. İlk denemeyi mümkünse oyun klasörünün bir kopyasında yapın.

Oyun dosyaları, oyun arşivleri ve telifli oyun içerikleri dağıtım paketine eklenmez.
