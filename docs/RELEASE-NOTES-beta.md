## Beta v0.1.0-beta.3

Beta 2'de de görülen arayüz taşması ve metin kesilmesi için ana pencere yerleşimi yeniden düzenlendi.

- Sabit yükseklikli sayfa satırları kaldırıldı; bölümler içeriklerinin tercih edilen yüksekliğine göre büyür.
- Pencere daraldığında düğmeler satır kaydırır; sayfa dikey kaydırma kullanır ve yatay kaydırma üretmez.
- Kart başlıkları ayrı bir tablo satırında, içerikler ayrı gövdede tutulur.
- Oyun yolu, kurulum türü, tercihler ve işlem günlüğü yeniden hizalandı.
- .NET 10 WinForms DPI ayarı tek noktadan `ApplicationHighDpiMode=PerMonitorV2` ile yönetilir; manifest/API çakışması kaldırıldı.
- Kurulum, geri alma, oyun başlatma, mod dışa aktarma ve güncelleme iş mantığı değiştirilmedi.

Orijinal Türkçe çeviri için Yusuf Talha Alişan'a emeği için teşekkür ederiz. Bazı oyun terimleri ve özel isimler yapay zekâ desteğiyle İngilizce asıllarına döndürülmüştür.

**Test notu:** Bu sürüm kaynak düzeyinde düzenlendi; Windows üzerinde gerçek EXE derlemesi ve 100% / 125% / 150% / 200% ölçek testleri gereklidir.
