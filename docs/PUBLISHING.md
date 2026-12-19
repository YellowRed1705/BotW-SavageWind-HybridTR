# Tek tıkla yayınlama

Windows'ta `tools/publisher/Run-Publisher.cmd` dosyasını çalıştır. Araç GitHub oturumunu kontrol eder; kaynak depoyu gerçek fork olarak hesabında hazırlar; proje kaynaklarını gönderir; tek dosyalı installer'ı derler; SHA-256 dosyasını üretir ve Beta Release'i açar.

İlk kullanımda tarayıcı üzerinden bir kez GitHub girişi gerekir. Eksik Git, GitHub CLI ve .NET 10 SDK WinGet ile kurulur.

Araç mevcut ve farklı bir depoyu değiştirmez; var olan tag veya Release'i silmez. Bir doğrulama başarısız olursa işlemi durdurur.
