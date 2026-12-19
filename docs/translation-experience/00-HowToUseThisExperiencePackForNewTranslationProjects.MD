# HowToUseThisExperiencePackForNewTranslationProjects

**Amaç:** BOTW – Savage Wind HybridTR projesinde edinilen deneyimi, yeni bir oyunun çeviri/yerelleştirme projesine kontrollü ve tekrar kullanılabilir biçimde aktarmak.

**Temel ilke:** Bu paket bir oyun yaması veya hazır çeviri değildir. Yeni projede nasıl çalışacağımızı anlatan yöntem, güvenlik kuralları, QA yaklaşımı, şablonlar ve BOTW vaka çalışmasıdır.

---

## 1. Bundan sonra çalışma şeklimiz

### Paketi açınca izlenecek dosya sırası

1. `00-HowToUseThisExperiencePackForNewTranslationProjects.MD` — kullanım rehberi.
2. `01-MASTER-PROMPT.md` — ana çalışma talimatı.
3. `02-START-HERE.md` — paket tanıtımı ve dosya haritası.
4. `03-UNIVERSAL-WORKFLOW.md` — proje aşamaları.
5. `04-LOCALIZATION-AND-TERMINOLOGY.md` — dil ve terim sistemi.
6. `05-ENGINEERING-AND-SAFETY.md` — patch, kurulum ve güvenlik.
7. `06-QA-AND-RELEASE.md` — test ve yayın kapıları.
8. `07-BOTW-CASE-STUDY.md` — BOTW projesinden tarihsel örnekler.
9. `08-SOURCE-REGISTER-AND-LIMITATIONS.md` — kaynak kapsamı ve sınırlar.
10. `09-TEMPLATES/` — yeni oyuna kopyalanacak şablonlar.


Yeni bir oyuna başladığımızda her şeyi sıfırdan keşfetmeyeceğiz. Savage Wind projesinde öğrendiğimiz iyi yöntemleri başlangıç standardı olarak kullanacağız. Ancak yeni oyunun kaynak dosyalarını, formatını, mod yükleyicisini, lisansını ve dil ihtiyaçlarını ayrıca inceleyeceğiz.

Her projede aynı ana sıra izlenecek:

1. **Deneyim paketini yükle ve oku.** Asistan çalışma metodolojisini, kuralları ve şablonları öğrenir.
2. **Yeni oyunun kaynaklarını tanıt.** Oyun dosyaları, mevcut çeviri/mod, kaynak depo, oyun sürümü ve teknik bilgiler verilir.
3. **Salt-okunur inceleme yap.** Dosyalar değiştirilmeden envanter, format, lisans, riskler ve mevcut durum çıkarılır.
4. **Proje kararlarını sabitle.** Hangi metinlerin çevrileceği, hangilerinin korunacağı ve kapsam açıkça kaydedilir.
5. **Terim ve çeviri sistemini kur.** Bağlamlı sözlük, yazım/üslup kuralları ve gerekiyorsa biçimbilim kuralları hazırlanır.
6. **Kontrollü patch üret.** Önce dry-run/diff; sonra yalnızca onaylanan ve tam eşleşen kayıtları uygula.
7. **Katmanlı QA yap.** Statik doğrulama, build, kurulum, Windows ve oyun içi kontroller birbirinden ayrı raporlanır.
8. **Paketle ve yayımla.** Lisans, atıf, yedekleme, geri alma, manifest ve SHA-256 doğrulanır.
9. **Checkpoint oluştur.** Proje yeni bir sohbete veya başka bir çalışma oturumuna eksiksiz devredilebilir halde bırakılır.

**Kısacası:** Önce anla. Sonra kararları sabitle. Dar kapsamlı değiştir. Her şeyi doğrula. Geri alınabilir teslim et.

## 2. Paketteki dosyaları hangi sırayla kullanacağız?

Deneyim ZIP'ini yeni projenin başlangıç sohbetine yükle. Paketin içindeki belgelerin görevleri şöyledir:

| Dosya | Ne zaman kullanılır? |
|---|---|
| `00-HowToUseThisExperiencePackForNewTranslationProjects.MD` | Bu rehberdir. Yeni projede paketi nasıl yükleyeceğimizi ve kullanacağımızı açıklar. |
| `01-MASTER-PROMPT.md` | Projenin tamamında asistanın rolünü, değişmez kurallarını ve çalışma şeklini belirler. Rehberden sonra okunacak ana talimattır. |
| `02-START-HERE.md` | Paketin kısa tanıtımı ve içerik haritasıdır. |
| `03-UNIVERSAL-WORKFLOW.md` | Projenin keşiften yayına kadar hangi sırayla ilerleyeceğini belirler. |
| `04-LOCALIZATION-AND-TERMINOLOGY.md` | Dil politikası, terim keşfi, sözlük, bağlam, biçimbilim ve metin güvenliği için kullanılır. |
| `05-ENGINEERING-AND-SAFETY.md` | Kaynak bütünlüğü, patch mimarisi, mod katmanları, kurulum, yedekleme, geri alma ve updater tasarımında kullanılır. |
| `06-QA-AND-RELEASE.md` | Test seviyeleri, kanıt sınıfları ve yayın kapıları için kullanılır. |
| `07-BOTW-CASE-STUDY.md` | Savage Wind projesinden alınmış somut örnekler, kararlar, hatalar ve derslerdir. Yeni oyuna kopyalanacak bir kural listesi değildir. |
| `08-SOURCE-REGISTER-AND-LIMITATIONS.md` | Deneyim paketinin hangi kaynaklara dayandığını ve hangi sınırları olduğunu açıklar. |

`templates/` klasöründeki şablonlar yeni oyun için kopyalanıp proje klasörüne alınır. Orijinal deneyim paketini yeni projenin çalışma dosyası gibi kullanmayız; onu değişmeden saklarız.

## 3. İlk sohbeti nasıl başlatacağız?

### Adım 1 — Deneyim paketini yükle

Yeni bir ChatGPT sohbeti veya proje alanı aç. Yeniden sıralanmış `BOTW-SavageWind-HybridTR-Master-Experience-Pack-v1.0.zip` dosyasını yükle. ZIP içeriği doğrudan okunamıyorsa arşivi bilgisayarında açıp önce `00-HowToUseThisExperiencePackForNewTranslationProjects.MD`, ardından `01-MASTER-PROMPT.md` ve ilgili destek belgelerini ayrıca yükle.

Ayrıca bağımsız `BOTW-SavageWind-HybridTR-01-MASTER-PROMPT.md` dosyasını yüklemek zorunlu değildir; aynı ana prompt zaten ZIP'in içinde bulunur. İstersen hızlı erişim için ayrıca da ekleyebilirsin.

### Adım 2 — Aşağıdaki başlangıç mesajını gönder

Bu mesajı yeni projenin ilk talimatı olarak kullan:

> Yüklediğim **BOTW-SavageWind-HybridTR Master Experience Pack** dosyasını bu yeni oyun yerelleştirme projesinin çalışma metodolojisi olarak kullan. Önce paketin içindeki bütün belgeleri ve şablonları incele; yalnızca kullanım rehberi ve başlangıç dosyasına bakarak geçme. `01-01-MASTER-PROMPT.md`, evrensel iş akışı, yerelleştirme/terminoloji, mühendislik-güvenlik ve QA-release kurallarını birlikte uygula.
>
> Bu paketten yöntemleri ve güvenlik standartlarını devral; fakat BOTW/Savage Wind'e özgü oyun terimlerini, metin kararlarını, dosya yollarını, kaynak hash'lerini, label ID'lerini, loader davranışlarını, mod önceliklerini, installer kodunu veya platform desteğini yeni oyuna otomatik taşıma. Bunları ancak yeni oyunun kaynaklarında ayrıca doğrulanırsa kullan.
>
> İlk aşamada yalnızca **salt-okunur keşif** yap. Yeni oyunun sağladığım dosyalarını ve belgelerini incele; kaynak envanterini, dosya formatlarını, mevcut çeviri durumunu, kaynak sürümünü, lisans/izin durumunu, teknik bağımlılıkları, belirsizlikleri ve riskleri raporla. Orijinal dosyaları değiştirme, patch uygulama, kurulum yapma, mod sırasını değiştirme veya GitHub'da yayınlama.
>
> Ardından `09-TEMPLATES/01-PROJECT-INTAKE.md` ve `09-TEMPLATES/02-DECISION-LOG.md` esas alınarak bu oyuna özel proje özeti, açık kararlar ve aşamalı yol haritası hazırla. Bilinmeyenleri `UNKNOWN` olarak işaretle; tahminleri doğrulanmış bilgi gibi sunma. Kritik kararlar için benden onay almadan ilerleme.

### Adım 3 — Yeni oyunun dosyalarını ver

İlk inceleme için mümkün olduğunca şu kaynakları yükle veya bağlantılarını paylaş:

- Oyunun adı, sürümü/build numarası, hedef platformu.
- Mevcut çeviri/mod ZIP'i veya kaynak dosyaları.
- Varsa upstream GitHub deposu, tag/release ve kaynak çevirmenin bilgisi.
- Oyunun kullandığı mod yükleyici/mod yöneticisi ve kurulum yöntemi hakkında bildiklerin.
- Hedef dil ve istediğin yerelleştirme profili.
- Varsa ekran görüntüleri, oyun içi örnekler, teknik dokümanlar ve mevcut hata raporları.

Kaynaklar çok büyükse önce arşiv envanteri ve kritik dokümanlarla başla. Büyük oyun arşivlerini veya oyun dosyalarını gereksiz yere dağıtım paketine ekleme. Şifre, erişim token'ı, kişisel hesap bilgisi gibi gizli verileri yükleme.

## 4. İlk analizde neleri tamamlamış olacağız?

Asistan henüz çeviri değiştirmeden aşağıdakileri çıkarmalıdır:

### A. Proje kimliği ve kaynak kökeni

- Oyun, edition, build ve platform.
- Kaynak dil ve hedef dil(ler).
- Upstream çeviri/mod kaynağı, repo, tag ve commit.
- Kaynak arşivinin SHA-256 değeri.
- Orijinal çevirmen/yazar, lisans, izin ve atıf koşulları.
- Hangi dosyaların proje kaynağı, hangilerinin oyun verisi veya derleme girdisi olduğu.

### B. Teknik keşif

- ZIP/arşiv içindeki dosya sayısı ve toplam açılmış boyut.
- Dosya uzantıları, klasör yapısı ve en büyük dosyalar.
- JSON/XML/CSV/PO/MSBT veya oyuna özgü formatların şeması.
- Kayıt, label, key ve kategori sayıları.
- Placeholder, tag, encoding, font ve satır uzunluğu kısıtları.
- Mod yükleme sırası, fallback ve oyunun gerçek kaynak dosya davranışı.

README tek başına teknik kanıt sayılmaz. Mümkün olduğunda kaynak kod, gerçek dosya örnekleri, resmi doküman veya kontrollü test ile doğrulama yapılır.

### C. Baseline ve güvenlik

Orijinal kaynaklar değiştirilemez bir baseline olarak saklanır. Dosya yolları, boyutları ve SHA-256 değerleri manifest haline getirilir. Patch çalışmaları bu baseline'dan üretilen ayrı bir candidate klasöründe yapılır. Kaynak üzerine yazılmaz.

### D. İlk teslim

İlk analiz sonunda şu dört çıktı hazır olmalı:

1. **Project Intake:** yeni oyunun bilinen ve bilinmeyen tüm temel bilgileri.
2. **Discovery Report:** dosya envanteri, formatlar, kaynak/lisans ve teknik bulgular.
3. **Risk Register:** risk, kanıt ihtiyacı, etki ve mevcut durum.
4. **Roadmap:** bağımlılıkları belli, küçük iş paketlerine ayrılmış plan.

Bu aşama bitmeden çeviri veya toplu metin düzenlemesine başlamayız.

## 5. Çeviri politikasını ve terim sözlüğünü nasıl kuracağız?

Önce oyunun hangi metin sınıflarına sahip olduğunu belirleriz. Gerekmeyen kategorileri kaldırır, yeni kategorileri ekleriz. Örnek kategoriler:

- Hikâye ve anlatı metinleri.
- Karakter diyalogları ve altyazılar.
- Ana/yan görev adları, hedefleri, açıklamaları ve ipuçları.
- Eşya, silah, zırh, tarif ve üretim metinleri.
- Karakter, düşman, yaratık ve boss adları.
- Mekân, bölge ve harita adları.
- Yetenekler, mekanikler ve durum etkileri.
- Menü, HUD, sistem mesajları ve tutorial metinleri.
- Credits, staff roll ve yasal bildirimler.

Her kategori için karar açıkça yazılır: çevrilecek, kaynak dilde korunacak, hibrit kullanılacak veya inceleme bekleyecek. “İsimler İngilizce kalsın” gibi genel bir ifadeyi gerçek kaynak şemasını görmeden otomatik patch kuralına dönüştürmeyiz.

Terim sözlüğünde her kayıt mümkün olduğunca kaynak bağlamı, dosya/label, kategori, hedef karşılık, statü ve karar ID'si taşır. Statüler birbirinden ayrılır:

- `APPROVED`: açıkça onaylanmış.
- `PROPOSAL`: önerilmiş, henüz onaylanmamış.
- `NEEDS_REVIEW`: bağlam/editoryal kontrol bekliyor.
- `BLOCKED`: kullanılmaması gereken form.

Otomatik terim keşfi aday üretir; tek başına onay anlamına gelmez. Geniş regex araması keşif ve QA için kullanılabilir, fakat uygulama aşaması yalnızca kesin dosya/kategori/record/label ve beklenen kaynak metniyle sınırlanır. Normal kelime çakışmaları, özel isimlerin ek alması, birleşik/generated label'lar ve tag/placeholder yapısı ayrıca test edilir.

## 6. Patch uygularken izleyeceğimiz yöntem

Bir patch işlemi doğrudan kaynak dosyaya yazmaz. Önce dry-run raporu çıkarır:

- Hangi dosya ve kayıt değişecek?
- Eski ve yeni metin tam olarak ne?
- Hangi onaylı karar/sözlük maddesi uygulanıyor?
- Kaynak dosya hash'i ve beklenen önceki metin eşleşiyor mu?
- Kaç kayıt değişmesi bekleniyor ve kaç kayıt bulundu?
- İstenmeyen yan etkileri yakalayacak negatif testler neler?

Beklenen kayıt sayısı veya kaynak önkoşulu eşleşmiyorsa patch durur. Onaylanmış allowlist dışındaki kayıtlar değişmeden kalır. Uygulama tamamlandığında önce/sonra diff, değişen dosya listesi, değişmeyen dosyaların hash kontrolü ve tekrar üretim bilgisi saklanır.

Yeni bir karar eskisini değiştiriyorsa eski kayıt silinmez; `SUPERSEDED` olarak işaretlenir ve yeni karar ID'sine bağlanır.

## 7. QA: “çalışıyor” demek için hangi kanıta ihtiyacımız var?

Testler ayrı seviyelerde raporlanır. Bir alt seviye, üst seviyeyi kanıtlamaz.

| Kanıt etiketi | Ne kanıtlar? |
|---|---|
| `STATIC_PASS` | Parse, schema, diff, placeholder ve statik kontroller geçti. |
| `UNIT_PASS` | İlgili otomatik/birim testler geçti. |
| `BUILD_PASS` | Belirtilen derleme ortamında build başarılı. |
| `ISOLATED_INSTALL_PASS` | Sahte/izole oyun kökünde kurulum ve geri alma testi geçti. |
| `NATIVE_WINDOWS_PASS` | Gerçek Windows ortamında uygulama/installer testi geçti. |
| `LIVE_INSTALL_PASS` | Kullanıcının gerçek oyun kurulumunda kurulum sonrası kontroller geçti. |
| `GAMEPLAY_PASS` | İlgili metin veya ekran gerçek oyunda gözlemlendi ve doğrulandı. |
| `RELEASE_ASSET_PASS` | Yayınlanan tag, dosya ve checksum doğrulandı. |
| `NOT_TESTED` | Test yapılmadı veya kanıt henüz yok. |

Örneğin JSON validator'ının geçmesi oyunda metnin doğru göründüğünü kanıtlamaz. Build'in başarılı olması Windows'ta installer'ın açıldığını kanıtlamaz. ZIP'in açılması oyuna kurulabildiğini kanıtlamaz. Erişilemeyen oyun bölümleri `NOT_TESTED` olarak kalır.

Yeni oyun için `09-TEMPLATES/04-QA-CHECKLIST.md` kopyalanır ve gerçek oyun özelliklerine göre uyarlanır. Testler yalnızca olumlu örnekleri değil, yanlışlıkla değişmemesi gereken normal kelimeleri, kredileri, ipuçlarını, placeholder'ları ve alakasız UI metinlerini de kapsar.

## 8. Installer, mod ve yayınlama nasıl ele alınacak?

Kurulum aracı geliştirmeye hemen başlamayız. Önce oyunun mod yükleyicisi, dosya önceliği, fallback mekanizması, font sistemi, oyun sürümü ve kullanıcı verisi davranışı kanıtlanır. Patch ZIP'i, mod klasörü, GUI installer veya updater arasından en uygun dağıtım yolu seçilir. Tek EXE her proje için otomatik doğru çözüm değildir.

Kurulum tasarımında temel şartlarımız:

- Kurulum öncesi oyun kökü ve sürüm doğrulaması.
- Yazma işleminden önce preflight ve yedek.
- Yalnızca projenin yönettiği dosyalara müdahale.
- Mevcut ve üçüncü taraf modları koruma.
- SHA-256 manifesti ve kaynak sürüm bilgisi.
- Başarısız kurulumda geri alma.
- İstenmeyen oyun verisi veya proprietary game asset dağıtmama.
- Uninstall sırasında yalnızca uygulamanın oluşturduğu dosyaları kaldırma.

Yayın öncesinde `09-TEMPLATES/05-RELEASE-CHECKLIST.md` uygulanır. Lisans ve atıf, desteklenen oyun sürümleri, temiz klasör testi, payload içeriği, kurulum/restore, SHA-256, README, release notes ve yayınlanan asset tekrar doğrulanır. Test edilmemiş platform veya özellik destekleniyor gibi yazılmaz.

## 9. Proje ilerledikçe dosyaları nasıl yöneteceğiz?

Her yeni oyun için deneyim paketinden ayrı bir proje çalışma klasörü oluştur. Örnek düzen:

```text
NewGame-Localization/
├── 00-PROJECT-INTAKE/
│   ├── PROJECT-INTAKE.md
│   ├── DECISION-LOG.md
│   └── RISK-REGISTER.md
├── 01-SOURCES-AND-MANIFESTS/
│   ├── SOURCE-REGISTER.md
│   └── SHA256SUMS.txt
├── 02-TERMINOLOGY/
│   ├── TERMINOLOGY-GLOSSARY.json
│   └── STYLE-GUIDE.md
├── 03-PATCHES/
│   ├── DRY-RUN/
│   ├── APPROVED/
│   └── CANDIDATES/
├── 04-QA/
│   ├── QA-CHECKLIST.md
│   └── EVIDENCE/
├── 05-BUILD-AND-INSTALLER/
├── 06-RELEASE/
│   ├── RELEASE-CHECKLIST.md
│   └── CHANGELOG.md
└── 07-CHECKPOINTS/
    └── CURRENT-HANDOFF.md
```

Bu bir başlangıç önerisidir; gerçek oyunun formatına ve araçlarına göre değiştirilir. `templates/` içindeki ilgili dosyaları bu proje klasörüne kopyalarız. Proje kararları ve sözlük burada güncellenir; ana deneyim ZIP'i temiz referans olarak kalır.

Her önemli aşama sonunda bağımsız checkpoint ZIP'i hazırlanır. İçinde yalnızca yeni sohbetin devam etmesi için gereken kaynak manifestleri, proje kararları, sözlük, raporlar, test kanıtları, araç kaynakları ve geçerli çalışma çıktıları bulunur. Büyük oyun dosyaları veya dağıtılması yasak veriler eklenmez. `CURRENT-HANDOFF.md` şu bilgileri taşır:

- Güncel proje ve kaynak sürümü.
- Tamamlanan işler ve kanıt seviyeleri.
- Onaylı kararlar ve açık kararlar.
- Devam eden, bekleyen ve engellenmiş işler.
- Bilinen riskler.
- Sonraki tek mantıklı adım.
- Build'i yeniden üretme ve güvenli rollback yöntemi.
- Checkpoint içeriğinin hash manifesti.

## 10. BOTW deneyiminden neyi alacağız, neyi almayacağız?

### Her projeye aktaracağımız yöntemler

- Kaynağı salt-okunur inceleme ve immutable baseline oluşturma.
- Dosya/label bazlı kesin patch; geniş regex/substring ile toplu değiştirmeme.
- Terimleri bağlamlarıyla inceleme ve onaylı/öneri/bekleyen durumlarını ayırma.
- Türkçe biçimbilim ve özel isim eklerini ayrı kurallarla değerlendirme.
- Placeholder, tag, line break, font ve UI taşması testleri.
- Olumlu testlerle birlikte negatif regresyon testleri.
- Yedekleme, manifest, hash ve geri alma.
- Test seviyelerini dürüstçe ayırma.
- Kullanıcı dostu kurulum, kısa release notes ve eksiksiz checkpoint.

### Yeni oyunda yeniden doğrulanmadan taşımayacağımız şeyler

- BOTW/Savage Wind'e ait terim listeleri ve İngilizce bırakılacak özel adlar.
- BOTW JSON dosya sayıları, label ID'leri, kaynak hash'leri ve patch kayıtları.
- `Bootup` pack, RSTB, RecompLauncher, `savagewind.exe` veya belirli klasör/yol varsayımları.
- BOTW'deki mod katmanları, fallback sırası, font sağlayıcısı ve oyun içi davranışlar.
- Savage Wind için hazırlanmış installer, updater, compiler veya yayın script'leri.
- `.NET 10 WinForms` tek dosya installer seçimi; yeni projenin platformuna göre yeniden karar verilir.
- Eski GitHub repo/release durumu ve geçmişte desteklenmiş platformlar.

BOTW vaka çalışması bir mühendislik ve karar geçmişidir. Örneğin belirli bir oyunda bir tag sıralama uyarısının gerçek hata olmayabileceğini öğretir; bu, başka bir oyunda her tag sırasının önemsiz olduğu anlamına gelmez. Aynı şekilde BOTW'de onaylanan terimler yeni oyunun sözlüğüne otomatik girmez.

## 11. Sık yapılan hatalar ve bizim önlemlerimiz

| Yapılmaması gereken | Doğru yaklaşım |
|---|---|
| README'ye bakıp kaynak yapısını varsaymak | Gerçek dosya örneklerini parse et ve tüm envanteri çıkar. |
| İnceleme tamamlanmadan çeviri uygulamak | Önce salt-okunur analiz ve kullanıcı onaylı dil politikası. |
| Geniş regex ile tüm benzer metinleri değiştirmek | Keşifte regex kullanılabilir; uygulamada exact scope ve source precondition kullan. |
| Terim adayını otomatik olarak onaylamak | Bağlam, tüm occurrence'lar ve kullanıcı kararı gerekir. |
| Yalnızca pozitif test yapmak | Yanlışlıkla değişmemesi gereken metinleri de kontrol et. |
| Build geçti diye oyunda çalışıyor demek | Her test seviyesini kendi kanıtıyla raporla. |
| Orijinal kaynak üzerine yazmak | Immutable baseline ve ayrı candidate tree kullan. |
| Kullanıcının modlarını/ayarlarını sıfırlamak | Yalnızca sahip olunan dosyalara müdahale et, byte-exact backup/restore yap. |
| BOTW teknik ayrıntılarını yeni oyuna kopyalamak | Her teknik davranışı yeni oyunun kaynağında doğrula. |
| Büyük iş sonunda yalnızca sohbet özeti bırakmak | Tam, bağımsız ZIP checkpoint ve handoff dosyası üret. |

## 12. Kullanacağımız kısa iş paketi döngüsü

Her iş paketinde şu döngüyü tekrarlayacağız:

1. **Hedef:** Bu iş paketinin tek amacı nedir?
2. **Kapsam:** Hangi dosya, kategori, kayıt ve araçlar etkilenecek?
3. **Önkoşul:** Hangi kaynak hash'i, sürüm veya karar gerekli?
4. **Plan:** Değişiklikten önce beklenen çıktı ve risk nedir?
5. **Dry-run:** Gerçek değişiklik yapmadan beklenen diff'i göster.
6. **Onay:** Gerekli kullanıcı onayını al.
7. **Apply:** Sadece onaylanan exact scope'u uygula.
8. **QA:** Pozitif, negatif, format ve regresyon kontrollerini yap.
9. **Rapor:** Yapılanı, kanıt seviyesini, kalan riski ve sıradaki adımı yaz.
10. **Checkpoint:** Büyük aşamada temiz ve bağımsız ZIP üret.

Bu döngü, çeviri keşfinden installer geliştirmeye ve GitHub release sürecine kadar geçerlidir.

## 13. Yeni proje için tek mesajlık hızlı başlangıç

Her yeni oyunda aşağıdaki kısa talimat da kullanılabilir. Ancak ilk kez çalışırken 3. bölümdeki ayrıntılı başlangıç mesajını tercih et:

> Bu sohbette yüklediğim **Master Experience Pack**'i yeni oyun yerelleştirme projesinin metodolojisi olarak kullan. Tüm paket dosyalarını oku. Evrensel iş akışını, exact patch güvenliğini, karar kaydını, QA kanıt seviyelerini ve checkpoint disiplinini uygula. BOTW'ye özgü kararları veya teknik çözümleri yeni oyuna doğrulamadan taşıma. Önce yalnızca salt-okunur keşif yap; kaynak envanteri, lisans/provenance, format, dil kategorileri, riskler ve yol haritasını çıkar. Ben onay vermeden dosya değiştirme, patch uygulama, kurulum veya yayınlama yapma.

---

## Son söz

Bu paketi her yeni oyunda bir kere yükleyip unutmayacağız. Projenin başında çalışma standardını kurmak, her aşamada doğru belge/şablonu kullanmak ve işi kanıtlarıyla checkpoint'e dönüştürmek için kullanacağız. Yeni projeden öğrendiğimiz **genel ve tekrar kullanılabilir** dersler ileride deneyim paketinin yeni sürümüne eklenebilir; fakat her oyunun kendi kararları, sözlüğü ve teknik gerçekleri ayrı kalır.