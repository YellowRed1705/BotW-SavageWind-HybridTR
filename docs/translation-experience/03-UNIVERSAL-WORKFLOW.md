# Universal Workflow — Oyun Yerelleştirme Proje Metodolojisi

Bu belge yeni oyunlarda uygulanacak proje yönetim akışıdır. `01-MASTER-PROMPT.md` ile birlikte kullanılır.

## A. Giriş / Scope

İlk konuşmada şu bilgileri topla veya yüklenen dosyalardan çıkar:

- Oyun adı, edition/build/patch, platform ve mod framework
- Kaynak dil ve hedef dil(ler)
- Orijinal çeviri var mı; kaynak repo/zip/tag/commit nedir?
- Hibrit profilin amacı: neler çevrilecek, neler canonical kalacak?
- Hangi mod yöneticisi/loader ve hangi platform dağıtım hedefi?
- Kullanıcı için beklenen deneyim: manuel dosya patch'i, mod zip'i, GUI installer veya updater?
- İzin, lisans, attribution ve redistribution sınırları

Eksik bilgi varsa kaynak dosyalardan araştır; yalnızca kritik kararda kullanıcıya sor.

## B. Read-only discovery

1. ZIP central directory'yi oku; giriş sayısı, toplam açılmış boyut, dosya türleri ve en büyük dosyaları çıkar.
2. Arşivi güvenli bir geçici klasöre aç; path traversal, symlink, nested archive ve beklenmeyen executable kontrolü yap.
3. README ve dokümanları oku ama bunları kaynak dosya yerine koyma.
4. Temsilî JSON/XML/CSV/string/resource dosyalarını parse edip schema çıkar.
5. Tüm kaynak dosyaların envanterini üret.
6. Oyunun gerçek mod yükleme ve priority mekanizmasını kaynak kod, doküman veya kontrollü test ile doğrula.
7. Baseline hash manifestini üret.
8. Kısa bulgu, risk ve plan raporu sun; henüz hiçbir şeyi değiştirme.

## C. Decision freeze

Bir karar kaydı oluştur. Her madde:

- ID
- konu
- önerilen karar
- alternatifler
- neden/kanıt
- kullanıcı statüsü
- hangi dosya/field'i etkiler
- onay tarihi

Status: `USER_APPROVED`, `SOURCE_CONFIRMED`, `PROJECT_POLICY`, `PROPOSAL_ONLY`, `NEEDS_REVIEW`, `BLOCKED`, `SUPERSEDED`.

Onaylı kararı sessizce değiştirme. Daha iyi teknik yöntem bulursan önce etkisini göster ve onay iste.

## D. Source Inventory & Baseline

- Bütün dosyaların relative path'leri
- Dosya boyutları, SHA-256
- JSON kayıt/label/key sayısı
- kategori bazlı satır ve kelime sayısı
- duplicate/missing key
- source language/target language
- tag/placeholder örnekleri
- dosya sırası ve entry order

Original baseline'i hiçbir zaman üzerine yazma. İlerleme her zaman yeni bir candidate tree'de yürüsün.

## E. Terminology and linguistic design

1. Terim adaylarını tüm corpus'tan keşfet.
2. Tüm kullanım örneklerini kaynak bağlamıyla göster.
3. Her terimi class/status ile kaydet.
4. Türkçe morphology ve suffix davranışını ayrı analiz et.
5. User approval gerektiren örnekleri tek tek kısa şekilde sun.
6. Pending queue ile approved glossary'yi ayır.
7. Category-level default ve exact exception'ları açıkça tanımla.

## F. Patch planning

Patch motoru başlamadan önce dry-run üretmeli:

- hangi dosya değişecek
- hangi label/key değişecek
- önceki ve yeni metin
- hangi glossary/decision ID uygulandı
- hangi source precondition ve hash kontrol edildi
- başka hangi kayıtlar etkilenebilir

Beklenen sayı ve gerçek sayı uyuşmazsa patch durur.

## G. Controlled apply

- Patch yalnızca allowlist'e yazmalı.
- Unknown field/label değişmeden kalmalı.
- Output source baseline'dan üretilmeli; önceki candidate üzerine zincirleme manuel hotfix ekleme.
- Her patch set için parent ID, diff ve manifest sakla.
- Rollback, önceki tree'yi tekrar kopyalamak yerine immutable baseline ve patch lineage ile tekrar üretilebilir olmalı.

## H. QA Ladder

| Seviye | Test | Kanıt |
|---|---|---|
| 1 | Parse/format | parser log, schema validator |
| 2 | Exact diff | changed file/record list, byte/hash report |
| 3 | Localization | glossary, forbidden terms, morphology, line width |
| 4 | Build/roundtrip | native compiler logs, output hash |
| 5 | Isolated install | fake root install/check/restore |
| 6 | Native Windows | PowerShell/runtime/installer build test |
| 7 | Gameplay | actual in-game UI check and user evidence |
| 8 | Release | release asset hash/tag verification |

Her aşama bir öncekinin yerini almaz; hepsi gerektiği yerde ayrı kanıt sağlar.

## I. User acceptance

Kullanıcıya büyük test planı yerine aktif kontrol maddeleri ver:

- En kritik ekranlar önce
- Text clipping/glyph/placeholder/canonical names
- menu, quest, dialogue, item, map, font, settings
- Her maddenin PASS/FAIL/NOT TESTED seçimi
- Hata varsa ekran görüntüsü ve görev/label bilgisi

Kullanıcının erişemediği bölüm için test PASS talep etme. Progress/game state kısıtını kabul edip erişilebilir alternatifi seç.

## J. Packaging and release

- Fresh-folder extraction
- Tek ZIP veya tek installer hedefi
- Kullanıcı için ilk çalıştırma dosyası `01-` numarasıyla kökte
- Kaynak code build ve end-user installer payload ayrı
- Proprietary game assets yok
- SHA-256 ve package manifest
- README install/restore/troubleshooting
- License/attribution
- Release notes kısa ve gerçeğe uygun
- Tag/asset/hash publication verify

## K. Checkpoint and handoff

Her checkpoint'te:

- current state
- authoritative decisions
- completed work
- pending tasks
- blocked items
- exact next step
- source and output hashes
- validation evidence
- how to reproduce build
- how to rollback

Yeni sohbet, sadece en son ZIP ve bu devir dosyasından projeyi anlayabilmeli.