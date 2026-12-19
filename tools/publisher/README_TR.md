# Tek tıkla GitHub yayını

Windows'ta **Run-Publisher.cmd** dosyasını çalıştır. Araç gerçek fork'u oluşturur veya doğrular, kaynakları gönderir, tek EXE'yi derler, SHA-256 üretir ve Beta Release'i yayımlar.

İlk kullanımda GitHub hesabına tarayıcı üzerinden bir kez giriş yapman gerekir. Eksik Git, GitHub CLI veya .NET 10 SDK, WinGet ile kurulur.

Bir işlem başarısız olursa araç hangi aşamada durduğunu bildirir; var olan tag ve Release'leri silmez veya değiştirmez.


### Giris ve fork remote duzeltmesi

Publisher kayitli GitHub CLI oturumunu kullanir; her calistirmada zorunlu giris acmaz. Hedef fork dogrudan klonlanir ve `origin` hedef fork, `upstream` kaynak depo olacak sekilde dogrulanir. Onceki calistirmadan kalan bilinen yanlis remote adresleri guvenli sekilde duzeltilir.
