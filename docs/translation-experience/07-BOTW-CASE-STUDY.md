# BOTW / Savage Wind HybridTR — Case Study & Proven Lessons

**Snapshot date:** 19 December 2026  
**Purpose:** This is a historical case study. It preserves real decisions and outcomes so future projects can reuse the methods, while preventing BOTW-specific rules from leaking into unrelated games.

---

## 1. Project origin and user goal

The project began as a personal hybrid-language preference for *The Legend of Zelda: Breath of the Wild* running through Savage Wind Recomp:

- narrative, story dialogue, subtitles and most explanatory prose stay Turkish;
- item/weapon/armor/ability/creature/location and other named game terms keep their canonical English names or explicitly approved hybrid forms;
- the base Turkish translation remains available as a fallback layer;
- the user can choose between hybrid Turkish, original full Turkish and original English without manually replacing files.

The original translator/developer, Yusuf Talha Alişan, reviewed the initial experiment and explicitly said the work could be published as a separate fork or project. He did not want a second profile merged into his upstream repository, partly because multiple platform/mod installation options already confused users. The hybrid work therefore became a separate fork/project.

The important general lesson: **respect upstream maintainer boundaries; an approved independent fork is not a mandate to change their primary repository.**

## 2. Upstream maintainer feedback — five critical findings

The upstream maintainer identified concrete weaknesses in the first prototype:

1. A dictionary regex could alter ordinary Turkish prose, e.g. “buzul çağı”, “kadim bir malzeme” or “ahıra”.
2. Turkish case/possessive suffixes were being copied directly after English terms, producing unnatural forms such as `Goron City'ni`, `Kakariko Village'ne`, `Master Sword'ı`, `Zora's Domain'na`.
3. ActorType logic looked only at `_Name`; `CookResult` `_BaseName` was missed, while effect prefixes could turn meal names into mixed-language strings.
4. Resetting all `StaticMsg` content to English also removed staff-roll translator credits and Turkish Shrine puzzle hint subtitles.
5. SWMM+ users could have the original Turkish font provider disabled; additionally, build temporary files should be cleaned safely.

These were not treated as five isolated string fixes. They became architecture-level requirements: exact-scope patching, field graph analysis, contextual morphology, exact exceptions and font-provider compatibility.

## 3. Source and baseline facts

The translation source was pinned to:

- Repository: `YusufAlisan53/BotW-SavageWind-Turkce`
- Tag: `v1.3.0`
- Commit: `06654862829f7b9947f6dcbea3aed3cd5b1b75f9`
- Base corpus: **1,060 JSON files**, **8 categories**, **28,002 records**
- Immutable source corpus SHA-256: `84a64ab00c0ca48ac6498760b25ef0299d343bfff99f8c14f1298116d8af2380`
- Protected RC2 ordered baseline SHA-256: `15e99e37527a0145ef7418a4cb4db44488874695ed26d4395b6562970e4d7393`

The source package and translation files were not edited in place. A separate patched candidate tree was created. The original baseline, tree manifests and decision registers were retained.

## 4. Translation work — milestones and metrics

| Task | What was done | Recorded evidence |
|---|---|---|
| Task01 | RC2 immutable baseline and source commit pinning | Baseline hashes/manifests |
| Task02 | Full corpus inventory | 1,060 JSON · 8 categories · 28,002 records |
| Task03 | Inductive terminology discovery | 2,011 name-field candidates with source rows; discovery validator 48/48 |
| Task04 | Master glossary and term families | 1,741 glossary entries · 35 term-family rules · 85-item review queue; validator 63/63 |
| Task05 | Turkish suffix/plural/morphology standard | 24 rules · 12 suffix-slot references · 1,741-row registry · 13 exact approvals · 30 regression examples · 15 open morphology decisions; validator 56/56 |
| Task06 | Safe terminology engine | 168 exact record/full-field rules · 24 blocked contexts · dry-run; validator 63/63 |
| Task07 | Controlled corpus application | 168 edits in 20 files; 1,040 files byte-identical; validator 25/25 |
| Task08 | Automated regression QA | Regression suite 32/32; independent validator 20/20; path-safety and rollback checks |
| Task09 | Contextual editorial/runtime/gameplay fixes | V4/V5/V6 lineage, exact approvals, Memories/DLC exceptions and gameplay checks |

### Task07 result

The application stage did not “rewrite all files”. It applied 168 exact approved edits to 20 files and preserved the other 1,040 JSON files byte-for-byte. This is one of the strongest reusable practices from the project: report changed files and unchanged files separately.

### Glossary / morphology discipline

The project created a large source-linked glossary, term-family rules, exact approved forms and an explicit pending review queue. Not every discovered form became an approved rule. Eighteen morphology forms remained unapproved in the later V6 editorial checkpoint; they were intentionally not applied.

## 5. Task09 contextual evolution

QuestLog descriptions required more than mechanical substitutions. The project prepared V4 and V5 rewrite candidates, then V6 as a user-approved exact editorial revision.

- V4: 62 records across 32 files were contextually rewritten/reviewed.
- V5: two additional Calamity-related contextual rewrites; cumulative 64 records across 33 files.
- V6: the user explicitly approved Q1–Q7 only. Only those seven exact changes were applied; unselected items and pending morphology decisions remained untouched.
- V6 integrity review: 1,060 JSON files and 28,002 record identities/order preserved; only two JSON files differed from V5; source English strings, labels, JSON keys and entry order remained unchanged; control tags and line widths checked.

**Lesson:** If a user approves Q1–Q7, do not interpret it as approval for Q8–Q20. Store the exact approved text and the exact scope.

## 6. Tag-order diagnostics — do not fix warnings blindly

The compiler reported 158 tag-order differences. A source-level identity audit established:

- 158/158 record identities matched exactly;
- 154 were EventFlowMsg and 4 DemoMsg;
- English and Turkish tag multisets were identical;
- only order differed;
- no missing/extra tag was found;
- the relevant validator/review passed 10/10.

The project did not reorder tags merely to reduce a warning count. The general lesson: classify a diagnostic by semantic impact before editing data. A warning may be a real defect, harmless normalization, or a false positive; prove which one.

## 7. Exact Layout/Static exceptions discovered through gameplay

### Memories

A broad LayoutMsg policy caused Memories descriptions to revert to English. The user found this in the game. The root cause was the category-level English default suppressing Turkish source text. V6.1 added a narrow exception for exactly 23 `PauseMenu_00` labels `0100–0122`.

The other generic LayoutMsg/UI records stayed under their existing policy. User-reported in-game result: 23/23 Memories descriptions rendered in Turkish.

### Downloaded DLC descriptions

The Downloaded DLC menu exposed another case where descriptions should be Turkish but titles/canonical game terms should remain as they were. V6.2 introduced exactly ten description exceptions in `LayoutMsg/DLCWindow_00` labels:

`0002, 0005, 0008, 0011, 0014, 0017, 0020, 0023, 0026, 0029`.

DLC headings and unrelated LayoutMsg/UI text were not changed. Canonical names such as `Expansion Pass`, `Majora's Mask`, `Korok Mask`, `Travel Medallion`, `Hero's Path`, `Master Mode`, `Master Sword`, `Great Deku Tree`, `Sheikah Slate` and relevant stable/location terms were preserved according to the approved profile. `Ancient Saddle` / `Ancient Bridle` used the already accepted hybrid wording `Kadim Eyer` / `Kadim Dizgin`.

The user later confirmed that all ten DLC descriptions appeared correctly in Turkish in the game.

### Staff roll and puzzle hints

A blanket StaticMsg reset had earlier caused the original translator credit and puzzle-hint subtitles to revert to English. The lesson is to keep credits and player-facing hints as exact record exceptions, rather than resetting a whole category indiscriminately.

## 8. V6.2 manifest failure — root cause and correction

The first V6.2 install attempt stopped at `ActorType/ArmorHead.json` with a message that the source commit in the V6 hash manifest had changed.

Root cause:

- The candidate tree manifest contained only `file,size_bytes,sha256`.
- The installer required a fourth `source_commit` column and compared every row with the pinned upstream commit.
- The missing column caused a fail-closed preflight stop.

Impact:

- The failure occurred before backup creation and before live mod/`mods.txt` replacement.
- V6.1 remained untouched.
- No rollback was needed because no live write had occurred.

Correction:

- regenerated all 1,060 manifest rows with the exact pinned `source_commit`;
- updated the context manifest to bind the corrected tree manifest SHA-256;
- strengthened the validator and checkpoint builder;
- improved the error message to state that live mod and config remained untouched.

Final V6.2 run record:

- source hash verification: 1,060/1,060;
- 23 Memories descriptions preserved as Turkish;
- 10 DLC description exceptions preserved as Turkish;
- EUen and USen builds completed;
- standalone install completed;
- post-install check 9/9 PASS;
- user gameplay check for DLC descriptions: 10/10 visually confirmed.

**Lesson:** A manifest is part of the installer contract. Test required columns, schema, provenance and hash binding before any backup or live deployment.

## 9. Earlier delivery/QA friction

The multi-stage RC3 process surfaced repeated operational issues:

- Users received separate or complex file sets and became confused.
- The user explicitly requested one complete ZIP every time, not instructions requiring an old folder or manual patch migration.
- A first ZIP checkpoint had to be rebuilt with run scripts ordered alphabetically/numerically in the root so the next action was obvious.
- The user repeatedly had to deal with CMD prompts such as typing `INSTALL V6.2`; that was rejected in favor of click-based UI.
- The user had limited time and game progress; inaccessible DLC/gameplay tasks should not block unrelated checks or force unnecessary progression.

Transferable lessons:

- Deliver one self-contained ZIP, no separate hotfix.
- Put action scripts at root with numeric names in actual execution order.
- Do not ask the user to type secret/manual confirmation text into a console; provide a clear GUI confirmation.
- Plan gameplay checks around what the player can currently access.
- Keep progress reports brief, visual and action-oriented.

## 10. Installer and GitHub product — live repository snapshot (19 Dec 2026)

Repository: `https://github.com/YellowRed1705/BotW-SavageWind-HybridTR`  
It is a public fork of `YusufAlisan53/BotW-SavageWind-Turkce`, default branch `main`.

### Current published release

- Latest observed release: `v0.1.0-beta.6`
- Release channel: beta / prerelease
- Published: 19 Dec 2026
- Assets observed: `BotW-SavageWind-HybridTR-Setup.exe` (58,653,627 bytes) and `SHA256.txt`.
- Release note says the Preferences TableLayoutPanel row-count startup defect was fixed and fatal/unexpected startup errors now produce a dialog and diagnostics log.
- The release note explicitly says actual Windows build and launch still require user-PC verification. Do not claim a successful Beta6 runtime launch solely from the source-level fix.

### Repository root structure observed

`.github/`, `LICENSE`, `PROJECT-INFO.json`, `README.md`, `araclar/`, `ceviri_raporu.md`, `docs/`, `installer/`, `kurulum.bat`, `metin/`, `sozluk/`, `tools/`.

Important source files:

- `installer/App/Program.cs` — WinForms application and installer engine.
- `installer/App/UpdateService.cs` — release discovery, asset trust, download, hash checking and update staging.
- `installer/App/Updater/Apply-Update.ps1` — update application helper.
- `installer/Build/Build-Windows.ps1` — source/payload verification and self-contained EXE build.
- `tools/publisher/Publish-Project.ps1` — fork/source sync/build/release publisher.
- `.github/workflows/ci.yml` — on the observed `main`, Ubuntu BotwTr xUnit unit test workflow.
- `sozluk/glossary.json` and style guides — BOTW-specific lexical/editorial resources.

### Actual current support scope

`PROJECT-INFO.json` and installer documentation state: **Windows Savage Wind standalone only**. SWMM+ / UKMM export has been removed from the current Beta installer. Earlier SWMM+ / UKMM work and guides are historical context, not current Beta6 product support.

### Current language modes

The product supports three modes:

1. Hybrid Turkish: hybrid mod enabled, original Turkish layer present beneath it.
2. Original Turkish: hybrid disabled; original Turkish translation remains active.
3. Original English: both Turkish mods disabled.

Installer UI language and Savage Wind UI language are separately selectable.

### Build and payload architecture

- Installer is a .NET 10 Windows Forms GUI, `WinExe`, self-contained, single-file, untrimmed publish, `win-x64`.
- The original Turkish source is pinned to tag `v1.3.0` and immutable commit.
- The build verifies the source tree has 1,060 JSON files and records per-file SHA-256 and source commit.
- The compiler DLL is verified by Git blob SHA before embedding.
- Both language layers are built from the user's own local game Bootup packs during installation.
- Build removes original compiled Bootup packs from payload and fails if `Bootup_*.pack` or nested `.zip/.7z/.rar` source/game archives remain.
- The generated installer payload contains localization text/source, font assets, metadata and licenses, not Nintendo game packs.
- `Installer-Payload.zip` and compiler resources are embedded inside the single EXE.

### Game locator

The current installer searches likely installation sources, including:

- RecompLauncher `library.json` (default/additional library paths and game paths)
- Windows App Paths registry entries
- user/common Desktop and Start Menu shortcuts
- Recomp Library locations and common Games/Game/Emulation/Portable folders
- Steam installs and extra Steam `libraryfolders.vdf` paths

Search is bounded rather than an unlimited whole-disk crawl. Candidate must pass validation of `savagewind.exe`, extracted exefs main and required ROMFS data packs/resource size table. Multiple valid candidates are listed and user chooses. Manual EXE selection is supported.

### UI evolution

Beta1–3 suffered repeated clipping and contrast defects, including dropdowns and white text on white backgrounds. A larger structural redesign was required; tiny style changes did not solve the root layout issue. Beta4 improved the layout. Beta5 applied user-selected ultra-minimal style: anthracite, emerald, restrained gold, responsive full-width layout, compact side-by-side language selectors, medium rectangular controls and collapsed logs. A Beta5 preferences-card layout error caused startup failure; Beta6 explicitly allocated a second TableLayoutPanel row and added global exception diagnostics.

### Publisher and update safeguards

- Publisher uses Git, GitHub CLI and .NET 10; checks auth and uses the stored session.
- It verifies the logged-in GitHub account, source repo and target fork parent.
- It avoids overwriting unrelated repositories and published releases/tags.
- It checks payload for game packs/nested archives, pins upstream source and compiler hashes, builds EXE, creates SHA256 sidecar and verifies the release after upload.
- Updater restricts release asset URLs and checks the checksum/asset digest, download size, staged copy and final binary. Previous EXE is backed up for rollback.

## 11. Open PR and documentation drift — important snapshot warning

At the time of the 19 Dec 2026 repository inspection:

- PR #1 `Align project documentation with Beta 6 installer` was open and unmerged.
- It proposed to refresh README with current Beta6 download/support/backup/restore/issue guidance, retire the old root `kurulum.bat` legacy modifying flow so it becomes a non-destructive link to the latest installer, and clearly identify `ceviri_raporu.md` as a historical upstream translation report rather than current installer QA.
- The PR also proposed extending CI with Windows installer build, rollback regression tests and EXE/SHA verification.
- The `main` branch README and root `kurulum.bat` had not yet received those PR changes at inspection time.
- No workflow run result for the PR head commit was returned by the inspection call at that time.

**Future assistants must re-check the live repository before acting.** Do not assume PR #1 is still open, still unmerged, or that its CI is still the current state after this snapshot.

PR: `https://github.com/YellowRed1705/BotW-SavageWind-HybridTR/pull/1`

## 12. Licensing and attribution observed

The repo `LICENSE` file states:

- Turkish localization text, glossary and guides are licensed under CC BY-NC-SA 4.0, with attribution to Yusuf Talha Alişan and source repository, non-commercial restriction and share-alike requirement.
- `BotwTr` tool code is under MIT with copyright/permission notice.
- Third-party notices are separately in `installer/THIRD-PARTY-NOTICES.md`.

This is a project-specific observation, not a universal license template. Each new game and each included component requires a new audit.

## 13. What not to transfer as a BOTW rule

Do not automatically carry these to another game:

- BOTW's 1,060 JSON file count / 28,002 records.
- BOTW category names and exact field labels.
- BOTW's 1,741-entry glossary or the 168 terminology rules.
- Specific Calamity Ganon / Divine Beast / Shrine / Korok / food terminology decisions.
- BOTW font restrictions or glyph workarounds.
- Savage Wind `mods.txt`, `Bootup_EUen.pack`, `Bootup_USen.pack`, RSTB or RecompLauncher paths.
- Three-mode language toggle architecture unless the new game supports it.
- The current Windows Savage Wind-only Beta6 support scope.

Transfer the method, not the game-specific data.

## 14. BOTW için açıkça onaylanan terim örnekleri (yalnızca tarihsel referans)

Bu liste yeni oyuna uygulanacak sözlük değildir. Yalnızca bu projenin karar disiplinini ve onay ayrımlarını gösterir.

### Canonical olarak korunanlar

- `Calamity Ganon`
- `Divine Beast`
- `Guardian`
- `Guardian Scout`
- `Master Sword`
- `Shrine`
- `Fairy`
- `Great Calamity`
- `Kakariko Village`
- `Zora's Domain`
- `Ancient` (BOTW terimsel kullanımında; her genel kullanım için global dönüşüm izni değildir)

### Kullanıcı tarafından onaylanmış BOTW çoğulları

- `Divine Beastler`
- `Ancient Corelar`
- `Shrinelar` (kullanıcının tercih ettiği biçim; `Shirinelar` değil)
- `Championlar`
- `Guardianlar`
- `Great Fairyler`
- `Lynellar` (`Lyneller` değil)

Sayıdan sonra isim tekil: `Dört Divine Beast`.

### Kullanıcı tarafından onaylanmış dar biçimler

- `Calamity Ganon'ı` (bu exact accusative örneği; her başka hâl ekinin otomatik onayı değildir)
- `Champion'ın Destanı` (yalnızca `Champions' Ballad` başlığı için)
- `Mavi Bokoblin`, `Siyah Bokoblin`, `Gümüş Bokoblin` (tekil exact biçimler; çoğul/hâl zinciri otomatik onaylı değildir)

Önemli karar ilkesi: `Calamity Ganon'ı` onayı, `Calamity Ganon'ın` gibi farklı biçimlere veya tüm terimlere genel suffix üretme yetkisi vermez. Kullanıcı bazı diğer hâl biçimlerini ayrıca konuşmuş olsa bile onaylı karar register'ındaki exact scope esas alınmalıdır.

## 15. EUen/USen dil değiştirme fikrinin iptali

Bir aşamada EUen sürümünü hibrit, USen sürümünü orijinal tam Türkçe yaparak oyuncunun oyun içi dili değiştirmesiyle iki profil arasında geçmesini sağlayan fikir önerildi. Kullanıcı daha sonra bu yaklaşımı açıkça iptal etti. Projede bölge paketleri dil profili seçicisi gibi kullanılmadı; profil ayrımı mod katmanlarıyla yönetildi.

Genel ders: Bir fikir önce önerilmiş olsa bile kullanıcı “iptal” dediyse onu aktif tasarım olarak taşıma. Kararı `SUPERSEDED/CANCELLED` olarak kaydet.

## 16. Windows batch encoding ve publisher hataları

### UTF-8 BOM kaynaklı batch hatası

Kullanıcı Windows CMD'de `.bat` dosyasının ilk satırını `∩╗┐@echo off` olarak gördü; Windows `@echo` komutunu tanımadı. Bu, UTF-8 BOM'un batch parser tarafından komutun parçası olarak okunmasıyla ilgiliydi.

Genel ders:

- `.bat/.cmd` encoding biçimini Windows CMD üzerinde gerçek ortamda test et.
- UTF-8 BOM kullanımı batch script'in ilk komutunu bozabilir.
- CRLF satır sonları da hedef ortamda test edilmeli.
- Dosyayı ürettikten sonra ilk bytes/encoding kontrolü ve gerçek `cmd.exe` smoke test yap.
- Windows PowerShell 5.1 ve PowerShell 7 davranışlarını ayrı düşün.

### GitHub CLI tekrar giriş sorunu

Publisher çalışırken kullanıcı GitHub login akışına tekrar tekrar yönlendirildi. Daha sonraki publisher tasarımında:

- önce `gh auth status` ile var olan oturum kontrol edilir;
- yalnızca oturum yoksa `gh auth login --web` çalıştırılır;
- ardından `gh auth setup-git` credential helper ayarlanır;
- geçerli session her yayın çalıştırmasında yeniden refresh/login edilmez.

Genel ders: Auth lifecycle'ı idempotent tut; her çalıştırmada kullanıcıyı login döngüsüne sokma.

### `jq` ve tireli repository adı

Repository adı `BotW-SavageWind-HybridTR` gibi tire içerir. Publisher dinamik repo string'ini jq programına gömmeye çalıştığında PowerShell/native quoting farkları `-` işaretinin jq'da subtraction gibi yorumlanmasına yol açabiliyordu.

Düzeltme prensibi:

- sabit jq expression kullan (`.[].full_name` gibi);
- repo adlarını PowerShell tarafında string karşılaştırmasıyla eşleştir;
- dinamik isimleri jq kod parçasına enjekte etme.

Genel ders: Native CLI argüman quoting'i ve query language interpolation'ı birbirinden ayır; sabit sorgu + yerel parse çoğu zaman daha sağlamdır.

### “Release yok” sonucunu hata gibi ele alma

`gh release view <tag>` release henüz yoksa non-zero exit verebilir. Bu, yeni release oluşturma öncesinde normal bir durumdur. Publisher, complete release listesi alıp hedef tag'in bulunup bulunmadığını PowerShell tarafında karşılaştıracak şekilde iyileştirildi.

Genel ders: “yok” ile “sorgu başarısız” aynı şey değildir. CLI exit code, stdout/stderr ve API response ayrı yorumlanmalı.

## 17. Yayın hedefi ve iletişim tercihleri

- Project short name: `BotW-SavageWind-HybridTR`.
- Long name: `The Legend of Zelda: Breath of the Wild – Savage Wind Hybrid Türkçe Yama`.
- İlk public channel: Beta.
- İlk version family: `v0.1.0-beta.N`.
- Release sayfası Türkçe, kısa, samimi, doğal ve mütevazı olmalı.
- Original translator Yusuf Talha Alişan adı ve upstream linki açıkça verilmeli.
- Kullanıcının bireysel katkısı abartılmamalı; “bazı oyun terimleri ve özel isimleri İngilizce asıllarına döndürdüm” gibi dürüst ve sınırlı açıklama tercih edildi.
- Upstream maintainer'a teşekkür edilirken kullanıcı `ben` diliyle yazılmasını istedi; “biz” dili kullanılmaması tercih edildi.
- Issue/feedback açık tutuldu; PR/issue katkıları zaman buldukça değerlendirileceği doğal bir dille belirtilmeli.

Bu iletişim ilkeleri yeni proje kullanıcısının tercihine göre uyarlanmalıdır.