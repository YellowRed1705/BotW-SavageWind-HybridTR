# 02. Adım — Windows Kurulum Uygulaması

## Hazırlananlar

- Türkçe varsayılan, İngilizce arayüz seçeneği olan Windows Forms uygulaması.
- Tek dosya, self-contained Windows EXE yayın ayarları.
- Orijinal Türkçe ve Hibrit Türkçe kaynakları ile EU/US fontlarını EXE içine gömme altyapısı.
- İlk kurulumda orijinal v1.3.0 çeviri kaynaklarını sabit commit'ten alıp hash manifesti oluşturma.
- Resmî `BotwTr.dll` derleyicisini Git blob SHA-1 ile doğrulayıp EXE içine gömme.
- Kullanıcının yerel EUen ve varsa USen oyun paketlerinden iki bağımsız mod üretme.
- Standalone kurulum, mod önceliği, mevcut modlar/`mods.txt`/SavageWind arayüz dili yedeği ve geri alma.
- Yedek klasörleri ve `mods.txt` için SHA-256 kontrolü.
- SWMM+ / UKMM için iki modun ayrı ayrı dışa aktarılması; içe aktarma ve Deploy kullanıcı tarafından mod yöneticisinde yapılır.
- Başlat Menüsü kısayolu ve Oyunu Başlat düğmesi.
- Gömülü payload için yol güvenliği, dosya sayısı, boyut ve SHA-256 doğrulaması.

## Oyun dosyaları

Nintendo oyun paketleri EXE'ye veya kaynak payload'a eklenmez. Orijinal ve hibrit Bootup paketleri, kullanıcının kendi yerel `Bootup_EUen.pack` ve varsa `Bootup_USen.pack` dosyalarından kurulum sırasında hazırlanır. Orijinal kaynak JSON'ları, hibrit JSON'ları, fontlar ve derleyici tek EXE içinde bulunur. Son kullanıcı kurulumunda internet gerekmez.

## Doğrulamalar

- 1. adım kaynak ZIP'i CRC kontrolü: PASS.
- Payload manifesti: 1.076 dosyanın boyut ve SHA-256 kontrolü PASS.
- Manifest dışı dosya: 0.
- Dağıtım payload'ında `Bootup_*.pack`: 0.
- Orijinal ve hibrit modlarda EU/US fontları ayrı ayrı mevcut: PASS.
- İki modun fontları byte-identical: PASS.
- Hibrit çeviri JSON dosyası: 1.060.
- C# kaynak delimiter / string statik kontrolü: PASS.
- PowerShell kaynak lexer kontrolü: PASS.
- `.csproj` ve uygulama manifesti XML kontrolü: PASS.

## Test sınırı

Bu çalışma ortamında Windows, PowerShell ve .NET 10 SDK bulunmadığı için gerçek EXE derlemesi ve Windows üzerinde çalışma/kurulum testi yapılamadı. Dolayısıyla teslimat, derlemeye hazır kaynak projedir; doğrulanmış bir EXE değildir. `Build\\Build.bat`, Windows üzerinde .NET 10 SDK ile tek EXE üretir. SWMM+ / UKMM mod yöneticisine otomatik import/Deploy yapılmaz; iki mod ayrı dışa aktarılır ve kullanıcı mod yöneticisinden içe aktarıp Deploy eder.

## Final QA düzeltmeleri

- Hibrit Bootup paketleri, önce orijinal Türkçe çeviri uygulanmış yerel oyun paketleri üzerinden üretilir. Hibrit profilde İngilizce kalması gereken satırlar bu tabana İngilizce kaynak metni açıkça yazar.
- Orijinal ve hibrit modların ResourceSizeTable dosyaları ayrı ayrı korunur; EU/US derlemelerinde boyut güncellemeleri kümülatif uygulanır.
- Önceki kurulum kaydı yedeklenir ve geri alma zincirinde korunur.


## Güncel kapsam notu

Bu rapor önceki proje aşamasının tarihsel kaydıdır. Güncel Beta 5 Windows uygulamasında SWMM+ / UKMM dışa aktarım arayüzü ve uygulama kodu kaldırılmıştır; yalnızca Savage Wind standalone kurulumu desteklenir. Beta 5 arayüzü tam genişlikli, iki dil menüsü aynı satırda ve ayrıntılı günlük kapalı başlayacak şekilde yeniden tasarlanmıştır.
