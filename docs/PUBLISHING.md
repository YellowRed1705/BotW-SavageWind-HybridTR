# Tek tıkla yayınlama

Windows'ta `tools/publisher/Run-Publisher.cmd` dosyasını çalıştır. Araç GitHub oturumunu kontrol eder; kaynak depoyu hesabında gerçek fork olarak doğrular; proje kaynaklarını gönderir; tek dosyalı Windows installer'ı derler; SHA-256 dosyasını üretir ve Beta Release'i açar.

İlk kullanımda tarayıcı üzerinden bir kez GitHub girişi gerekir. Eksik Git, GitHub CLI ve .NET 10 SDK WinGet ile kurulur.

## Güvenlik kontrolleri

- Mevcut ve farklı bir depo değiştirilmez.
- Yayımlanmış Release tag'lerine ve dosyalarına dokunulmaz.
- Yarım kalmış, henüz Release'e dönüşmemiş tag yalnızca mevcut `main` commit'inin atasıysa güvenli biçimde ileri taşınabilir.
- Oyun paketleri ve iç içe kaynak arşivleri dağıtım payload'ına giremez.
- Orijinal kaynak sürümü ve derleyici binary'si sabit upstream kimlikleriyle doğrulanır.
- EXE ve SHA-256 dosyası Release oluşturulmadan önce karşılaştırılır; yayın sonrası tag, prerelease durumu ve dosyalar yeniden doğrulanır.

Herhangi bir doğrulama başarısız olursa yayın durur. Var olan bir Release veya onun varlıkları otomatik olarak değiştirilmez.

## Otomatik kalite kontrolü

`.github/workflows/ci.yml` iki platformlu QA çalıştırır:

- Ubuntu: BotwTr xUnit birim testleri.
- Windows: kaynak payload doğrulaması, installer derlemesi, rollback regression testleri, EXE türü/mimarisi ve SHA-256 kontrolü.

CI çıktısı doğrulanmış EXE ve checksum dosyasını kısa süreli artifact olarak saklar; kendiliğinden Release yayımlamaz.

**Mevcut beta:** `v0.1.0-beta.6`

Beta 6'nın kaynak düzeyindeki son düzeltmeleri ve gerçek Windows/oyun ortamı testleri ayrı değerlendirilmelidir. CI'nin başarılı olması oyun içi QA'nın tamamlandığı anlamına gelmez.
