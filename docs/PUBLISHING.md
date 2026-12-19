# Tek tıkla yayınlama

Windows'ta `tools/publisher/Run-Publisher.cmd` dosyasını çalıştır. Araç GitHub oturumunu kontrol eder; kaynak depoyu gerçek fork olarak hesabında hazırlar; proje kaynaklarını gönderir; tek dosyalı installer'ı derler; SHA-256 dosyasını üretir ve Beta Release'i açar.

İlk kullanımda tarayıcı üzerinden bir kez GitHub girişi gerekir. Eksik Git, GitHub CLI ve .NET 10 SDK WinGet ile kurulur.

Araç mevcut ve farklı bir depoyu değiştirmez. Yayımlanmış Release tag ve dosyalarına dokunmaz. Kesintili bir denemeden kalmış, henüz Release'e dönüşmemiş tag yalnızca güncel main commit'inin atasıysa güvenli şekilde ileri taşınabilir. Bir doğrulama başarısız olursa işlem durur.


Release kontrolü, mevcut olmayan Release durumunu hata saymayan GitHub CLI API listelemesiyle yapılır. Yayın sonrası tag, prerelease durumu ve EXE/SHA256 dosyaları tekrar doğrulanır.




Beta 5 targets Savage Wind standalone installations only. SWMM+ / UKMM export has been removed from the Windows application.


Beta 5 UI profile: full-width responsive page, two compact owner-drawn dark language selectors on one row, medium rectangular buttons, and a collapsed technical log.
