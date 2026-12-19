# Engineering, Installer & Safety Playbook

## 1. Source code and patch architecture

- Source compiler/packer davranışını incelemeden kendi writer'ını üretme.
- Orijinal compiler varsa onu sabitle ve mümkünse kullan.
- Her build'de input version, compiler hash, schema version ve output hash kaydı tut.
- Source archive, game data ve installer payload birbirinden ayrı tutulmalı.
- User-owned game data yerelde build input olabilir; dağıtım payload'ına gömülmemeli.
- Output dosyasının compiler roundtrip testi ve parse testi olmalı.

## 2. Payload separation

Üç ayrı katman oluştur:

1. **Source archive / provenance:** upstream zip, kaynak lisans, orijinal source ve metadata.
2. **Build payload:** yerelleştirme metinleri, patch data, font/metadata, compiler ve installer için gereken legal assets.
3. **End-user payload:** yalnızca son kullanıcı için yasal olarak dağıtılabilen text/source, tools ve gerekli mod metadata. Game packs veya proprietary game files yok.

Payload manifestinde path, size, SHA-256, version/source commit ve asset class olmalı. Build öncesi gamepack/nested archive taraması yap.

## 3. Source and payload validation

- Source tag/commit SHA sabit olmalı.
- Expected file/record count exact kontrol edilmeli.
- JSON schema ve `entries` field check edilmeli.
- Upstream compiler binary'si varsa SHA/Git blob ile sabitlenmeli.
- Payload archive açılmalı ve manifestle karşılaştırılmalı.
- `Bootup_*.pack` veya başka oyun arşivi bulunursa build durmalı.
- Nested `.zip/.7z/.rar` ve istemeden eklenmiş installer source archive kontrol edilmeli.

## 4. Installer platform decision

Tek EXE her zaman zorunlu doğru cevap değildir. Şu koşulları kıyasla:

- hedef işletim sistemi
- GUI framework
- self-contained runtime
- file size
- code signing
- dependencies
- update strategy
- admin permissions
- uninstall model

BOTW deneyiminde .NET 10 Windows Forms, self-contained single-file, win-x64 GUI installer kullanıldı. Bu yeni projede sadece Windows masaüstü hedefleniyorsa iyi bir seçenek olabilir; ancak platforma göre yeniden değerlendir.

## 5. Game detection

Akıllı bulucu için öncelik:

1. launcher'ın kendi library/config JSON'u
2. Windows App Paths veya kayıtlı executable path
3. kullanıcı/ortak Start Menu ve Desktop shortcuts
4. Steam/Epic/GOG veya platformun library metadata'sı
5. sık kullanılan game/install klasörleri
6. bounded directory search
7. manual executable selection

Her candidate doğrulama fonksiyonundan geçmeli. Sadece `game.exe` dosyasının var olması yeterli değildir; gerçek extracted data, version file, required pack veya manifest de aranmalı. Birden fazla aday bulunursa puanlı liste göster ve kullanıcıya seçtir.

Tüm diskleri sınırsız tarama. Arama derinliği, directory count, skip list ve cancellation sağla. Reparse point/symlink izleme ve sistem klasörlerini dolaşma.

## 6. Install transaction

Önerilen akış:

1. Verify game root + version.
2. Verify source payload + legal notices.
3. Verify required files and fonts.
4. Build outputs into unique temp directory.
5. Hash/parse/size validation.
6. Prepare backup of only owned/affected files and exact config bytes.
7. Stage on target volume.
8. Atomically deploy where possible.
9. Update load-order/config minimally; preserve unrelated entries.
10. Post-install verification.
11. Write install state and backup manifest.

Başarısız preflight sırasında backup veya live file değişikliği olmamalı. Deployment başarısız olursa previous state geri yüklenmeli ve restore sonucu test edilmeli.

## 7. Config file care

`mods.txt`, launcher settings, XML/INI/JSON config gibi dosyalarda:

- original existed? yes/no
- raw bytes backup
- encoding/BOM
- newline style
- comments/order
- unknown keys
- user changes

korunmalı. Yeniden serialize edilecekse önce formatın yorum/ordering kaybı üretip üretmediğini test et. En güvenli restore, raw byte snapshot'tır.

BOTW installer'da `mods.txt` restore, UTF-8 BOM/CRLF/comments/order dahil byte-for-byte test edildi. Bu yeni projelere aktarılabilir bir kalite standardıdır.

## 8. Reparse points and path validation

- Root path canonicalize et.
- Path traversal (`..`) engelle.
- Symlink/junction/reparse point'i gerektiğinde reddet.
- Expected backup root'un target root altına ait olduğunu doğrula.
- Yedek path'i metadata'dan gelişigüzel kabul etme.
- Backup manifest hashes doğrulanmadan geri yükleme yapma.
- Existing target files'ı backup doğrulaması olmadan silme.

## 9. Rollback and uninstall

- Backup manifest: original existence, old hash, path, file owner, backup path.
- New files: created by product marker or install manifest; only these can be removed by uninstall.
- Preexisting files: restore original exactly.
- Unknown third-party mod: untouched.
- Restore error: preserve current state separately and report exact failure.
- Restore UI must show target game path and a confirmation summary.
- Never offer a false “clean uninstall” if game cache/state remains.

## 10. Update safety

BOTW Beta6 updater lessons:

- GitHub source owner/repo pinned.
- Only exact release asset names and canonical HTTPS URLs accepted.
- Version pattern validated.
- Both GitHub asset digest and SHA256 sidecar checked where available.
- Download has maximum size and cancellation/timeout.
- New EXE staged and copied to same volume before replacement.
- Current EXE copied to backup and hash verified.
- Running app closed and process waited for.
- New EXE hash rechecked after placement.
- If failure, prior binary restored and relaunched.
- No automatic admin prompt if folder is not writable; present a clear explanation.

## 11. UI lessons from Beta 1–6

Actual problem evolution:

- Beta1–3: combo boxes/dropdowns clipped; some text invisible due white-on-white and poor layout. Repeated small styling tweaks did not solve root layout/painting problems.
- Beta4: substantial redesign improved visible layout.
- Beta5: user-selected ultra-minimal dark style with full-width layout, compact selectors on one row, medium rectangular controls and collapsed technical log.
- Beta5 regression: installer could fail to open because a TableLayoutPanel had `RowCount=1` while a second control was added. The fix declared a second row explicitly.
- Beta6: startup and WinForms exception handlers now show an error dialog and write startup diagnostics instead of silently closing.

Transferable lessons:

- When controls clip repeatedly, redesign layout/constraints rather than patching colors.
- Test actual owner-drawn control states, dropdown popup, selected state and hover/focus, not only main form screenshot.
- Every added UI child needs a correct parent layout row/column.
- Launch the actual Release EXE on target Windows; compile success is not enough.
- Add global exception capture, diagnostic log and helpful error UI.

## 12. UI acceptance checklist

- [ ] Main window resizes without clipping.
- [ ] Dropdown popup fully visible and readable.
- [ ] Text/background contrast meets accessibility expectations.
- [ ] Turkish characters render correctly.
- [ ] Font-size/DPI scaling tested.
- [ ] Disabled/focused/hover/selected controls are distinct.
- [ ] Long paths wrap/ellipsize safely and can be copied.
- [ ] Logs remain hidden until requested, except on error.
- [ ] Main action is obvious; destructive action requires confirmation.
- [ ] Keyboard navigation and screen reader labels considered.
- [ ] App startup, unexpected exceptions and update failures reported.

## 13. Publisher and GitHub safe operations

- GitHub CLI auth persistent; use `gh auth status`, do not initiate browser login every run.
- Use GitHub CLI credential helper setup rather than storing tokens in repo.
- Verify logged-in owner before fork/push.
- Verify target repo is the expected fork before changes.
- Do not modify wrong repo or published tags/assets.
- For new repo, check if repo already exists and whether it is expected source fork.
- If build fails, stop before release creation.
- Release after build: compare tag, prerelease state, asset names, hashes and uploaded binary size.
- Release workflow must not claim local game test if only a CI artifact was built.