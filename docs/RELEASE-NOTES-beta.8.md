# v0.1.0-beta.8

Bu sürüm, tarayıcı tabanlı kurulum arayüzünü ve oyun bulma deneyimini geliştirir.

## Yenilikler
- Uygulama ana ekranına büyük, panoramik Savage Wind Hibrit Türkçe Yama üst başlık görseli eklendi.
- Oyun bulma işlemi artık arka planda çalışır; tarama aşaması, güncel işlem ve ilerleme göstergesi canlı olarak görüntülenir.
- Önceden doğrulanmış oyun klasörü ilk sırada kontrol edilir. RecompLauncher kayıtları, Windows kısayolları ve bilinen oyun klasörleri önceliklendirilir.
- Derin klasör taraması sınırlandırıldı; geçerli SavageWind kurulumu bulunduğunda gereksiz tarama durdurulur. Çıkarılabilir disklerde bekleme yaşanmaması için bu diskler otomatik taramaya dahil edilmez.
- Kurulum ve oyun arama işlemleri için daha akıcı, renk geçişli ve animasyonlu ilerleme çubuğu eklendi.
- Yama kurulumu tamamlandığında sağ üstteki Kapat düğmesi vurgulanır ve kullanıcı bu düğmeye yönlendirilir.
- Edge / Chrome uygulama penceresi ayrı bir profil ile açılır. Kapatma işlemi uygulamanın penceresini ve yerel C# sunucusunu birlikte sonlandırır; kullanıcının normal tarayıcı oturumu etkilenmez.
- Browser Installer QA testlerine panoramik görselin sunulması ve asenkron oyun tarama sonucunun doğrulanması eklendi.

## Korunan özellikler
- Mevcut C# kurulum motoru, yedekleme ve geri alma davranışı korunur.
- Yerel sunucu yalnızca 127.0.0.1 üzerinde ve oturum anahtarıyla çalışır.
- Windows paket yapısı tek BAT başlatıcısı ve HybridTR klasöründen oluşur.

Orijinal Türkçe çeviri ve emeği için Yusuf Talha Alişan'a teşekkür ederiz. Bazı oyun terimleri ve özel isimlerin İngilizce asıllarına döndürülmesinde yapay zekâ desteğinden yararlanılmıştır.

**Test notu:** Bu sürümün Browser Installer QA iş akışı Windows üzerinde başarıyla tamamlandı. Gerçek Savage Wind oyun klasöründe kurulum ve geri alma doğrulaması ayrıca yapılmalıdır.
