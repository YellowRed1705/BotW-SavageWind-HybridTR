# QA, Evidence & Release Gate

## 1. Evidence classification

Bir raporda şu etiketleri kullan:

- `STATIC_PASS` — validator, parse, schema, diff ve statik kontroller geçti.
- `UNIT_PASS` — unit testler geçti.
- `BUILD_PASS` — belirtilen gerçek ortam/SDK üzerinde derleme başarılı.
- `ISOLATED_INSTALL_PASS` — shadow/fake game root üzerinde install/check/restore başarılı.
- `NATIVE_WINDOWS_PASS` — gerçek Windows runtime/PowerShell/installer testi başarılı.
- `LIVE_INSTALL_PASS` — kullanıcının gerçek oyun kurulumunda post-install kontrolü başarılı.
- `GAMEPLAY_PASS` — kullanıcı ilgili içeriği oyunda görsel olarak kontrol edip onayladı.
- `RELEASE_ASSET_PASS` — gerçek GitHub release tag/asset/checksum doğrulandı.
- `NOT_TESTED` / `UNVERIFIED` — henüz kanıt yok.

Bir alt seviye, üst seviyeyi otomatik kanıtlamaz. Static PASS gameplay PASS değildir. Fake root restore, gerçek oyun restore değildir. CI build, gerçek Windows kullanıcı ortamında açılış kanıtı değildir.

## 2. Localization QA

### Source integrity
- [ ] Kaynak dosya sayısı exact.
- [ ] JSON/XML/CSV parse errors yok.
- [ ] Labels/keys, duplicate ve order kaydı var.
- [ ] Source English text değişmemiş.
- [ ] Yalnızca allowlist değişiklikleri uygulanmış.
- [ ] Tree SHA manifest yeniden üretilebilir.

### Translation quality
- [ ] Hikâye doğal ve bağlama uygun.
- [ ] Karakter sesleri/tonları tutarlı.
- [ ] Sen/siz veya formal/informal address tutarlı.
- [ ] Canonical terimler doğru.
- [ ] Onaysız terim/biçimbilim uygulanmamış.
- [ ] Terim başka bağlamdaki normal kelimeyi bozmadı.
- [ ] Item/food composite fields eksiksiz.
- [ ] Staff roll/credits/legal text korunuyor.
- [ ] Quest hints ve gameplay instructions korunuyor.

### Format integrity
- [ ] Placeholder/token count aynı.
- [ ] Tag identity ve gereken yerde order aynı.
- [ ] Satır sonları/escaped characters korunuyor.
- [ ] Font-safe karakter kontrolü geçti.
- [ ] String length/line wrapping kontrol edildi.
- [ ] No broken glyphs / visible control tags.

### Regression
- [ ] Positive glossary tests.
- [ ] Negative normal-language tests.
- [ ] Forbidden old forms scan.
- [ ] Unchanged-file hash check.
- [ ] Patch is idempotent or refuses reapply safely.
- [ ] Rebuild from immutable baseline gives same output hashes.

## 3. Install / restore QA

- [ ] Installer detects valid game root.
- [ ] Multiple candidate roots shown and user can select.
- [ ] Manual exe selection works.
- [ ] Game version compatibility checked.
- [ ] No writes during preflight.
- [ ] Backup manifest written and verified.
- [ ] Mod order changes only the intended entry.
- [ ] Existing unrelated mods remain intact.
- [ ] Font/provider fallback works.
- [ ] Install second time is safe/idempotent.
- [ ] Restore prior state succeeds.
- [ ] Original config bytes restore exactly.
- [ ] Unknown files/mods left untouched.
- [ ] Failed install preserves current installation.
- [ ] Temp staging cleaned only after success/failure safely.

## 4. Gameplay QA

Prepare a checklist tailored to actual game features. Minimum categories:

- title/menu/settings
- dialogue/cutscene/subtitle
- main quest/side quest/objective
- inventory/item/weapon/armor/food/effect
- map/location/fast travel/marker
- codex/bestiary/compendium
- tutorials/loading tips
- special UI / DLC / expansion menus
- font and special characters
- controller prompts/button icons
- text box line wraps/clipping/overlap
- special features requiring story progression or unlocks

Mark an item only if it was visibly observed. If inaccessible due progress, mark `NOT TESTED / DEFERRED` with reason; do not pressure user to advance the game just for a QA report.

## 5. Windows/GUI QA

- [ ] Actual release build made on Windows.
- [ ] EXE launches by double-click.
- [ ] Startup exception shown as dialog, not silent exit.
- [ ] Startup log path readable and writable.
- [ ] Controls visible at common DPI settings.
- [ ] Dropdown popup does not clip.
- [ ] App does not spawn unwanted console.
- [ ] Install and restore flows click-only.
- [ ] Progress UI responsive/cancellable.
- [ ] User can copy log path and open support folder.

## 6. Release package validation

- [ ] Release payload contains no proprietary game files.
- [ ] All licenses and attribution notices included.
- [ ] Installer payload manifest generated.
- [ ] Source commit and compiler binary pinned.
- [ ] SHA256 sidecar exists and matches EXE.
- [ ] GUI EXE subsystem / target architecture verified.
- [ ] ZIP CRC/extraction tested where ZIP is used.
- [ ] Fresh empty folder install tested.
- [ ] README matches actual current release features.
- [ ] Supported platforms/versions explicit.
- [ ] Known limitations explicit.
- [ ] Release notes brief, natural and accurate.
- [ ] Tag and prerelease state confirmed after publication.
- [ ] Asset names, sizes, hashes verified after upload.

## 7. Release Gate: do not publish if

- source commit cannot be identified
- source license/permission unclear
- changed records exceed approved scope
- tag/placeholder integrity failure exists
- game files are accidentally included in payload
- build/installer validation fails
- backup/restore is untested where it is a claimed feature
- release notes overstate unsupported platforms
- user-facing README contradicts current installer
- uploaded asset hash cannot be verified

## 8. Reporting template

Her milestone sonunda kısa rapor:

| Alan | Sonuç |
|---|---|
| Yapılan | ... |
| Statik QA | PASS / FAIL / NOT TESTED |
| Build/Windows | PASS / FAIL / NOT TESTED |
| Install/restore | PASS / FAIL / NOT TESTED |
| Gameplay | PASS / FAIL / NOT TESTED |
| Kalan risk | ... |
| Sıradaki tek adım | ... |

Doğrulama seviyelerini tek bir “başarılı” rozeti altında birleştirme.