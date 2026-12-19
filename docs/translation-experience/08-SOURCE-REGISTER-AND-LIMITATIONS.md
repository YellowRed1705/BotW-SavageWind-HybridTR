# Source Register & Scope Notes

## 1. User-provided files reviewed

- `BOTW-Hybrid-Localization-RC3-MASTER-HANDOFF-NEW-CHAT(2).zip` — project handoff package.
- `Hybrid_Game_Localization_MASTER_PROMPT(1).md` — earlier general master prompt.
- `Paketleme-hazırlıgı-2026-12-19(1).md` — packaging/publisher and user-facing release conversation.
- `Planlama-Yol-Haritası-2026-12-19(1).md` — hybrid translation / task roadmap conversation.
- `Proje-Incelemesi-2026-12-19(1).md` — project review and task continuation conversation.
- `Prompt-yazma-2026-12-19(1).md` — installer decisions and UI preferences.
- `Samimi-Cevap-Yazımı-2026-12-19(1).md` — upstream maintainer communication preferences.
- `SAVAGE_WIND_FINAL_MASTER_PROMPT(3).md` — installer/publisher final prompt.

Previously available source files and recovered records also used:

- Planlama Yol Haritası — ExportPal export, 1,787 captured messages, with an older-history scan marker.
- project README, changelog, decisions, roadmap, known issues, package info, install/check record, current QA status and task reports.
- V4/V5/V6/V6.1/V6.2 editorial/manifest/gameplay records.
- `FINAL-QA-REPORT.md`, source backup/continuity rule and prior master prompt.

## 2. Handoff ZIP inventory

The 63 MB ZIP had **12,177 entries** and approximately **229.5 MB** uncompressed data. Its visible distribution included:

- 11,736 `PATCHES/` entries
- 127 `QA-LOGS/`
- 81 `DEVELOPER-TOOLS/`
- 25 `TERM-DISCOVERY/`
- 21 `MASTER-GLOSSARY/`
- 17 `INVENTORY/`
- 17 `NEW-CHAT-HANDOFF/`
- 9 `EVIDENCE/`
- 9 `MORPHOLOGY-STANDARD/`
- 5 `BASELINE-RC2/`
- 4 `TERMINOLOGY-ENGINE/`

The largest files are large JSONL corpus snapshots and full patch candidate corpora. Those were not copied into this reusable pack: they are BOTW-specific project source/evidence, not required to start a different game. The handoff summaries, manifests, reports and key case-study facts are summarized in this package.

## 3. GitHub repository inspected

`https://github.com/YellowRed1705/BotW-SavageWind-HybridTR`

Observed repository metadata and files on 19 Dec 2026:

- public fork, parent `YusufAlisan53/BotW-SavageWind-Turkce`
- default branch `main`
- observed latest release `v0.1.0-beta.6`
- release assets `BotW-SavageWind-HybridTR-Setup.exe` and `SHA256.txt`
- project info and installer docs: Windows Savage Wind standalone only; SWMM+ / UKMM export removed from the current Beta installer
- .NET 10 WinForms single-file installer, build script, updater, publisher and source/payload validation
- PR #1 was observed open/unmerged at the inspection snapshot; future work must re-check current state.

## 4. Important evidence boundaries

- User-confirmed gameplay checks are represented as user-reported gameplay results, not independently reproduced by this assistant.
- Beta6 release notes explicitly stated that real Windows build/launch remained to be confirmed on the user's computer; do not silently upgrade this to `NATIVE_WINDOWS_PASS`.
- PR #1's proposed Windows CI was on an unmerged branch at the snapshot; it was not part of `main` at that inspection point.
- A prior generated master prompt was treated as a source for decisions, not as proof that its every recommendation was implemented.
- Historical documents contain superseded status text. Current GitHub release data and the latest dated handoff sections take precedence only for their specific date and scope.

## 5. What this pack intentionally excludes

- Full game data, ROM/ROMFS, Nintendo packs and proprietary assets.
- The 12,177-entry handoff ZIP and its bulky BOTW candidate corpora.
- Full old chat exports and duplicate README/release-note variants.
- Compiled Windows installer executable and GitHub authentication/session data.
- Any user credentials, tokens or machine-specific private paths.

These exclusions keep the experience pack portable, small and safer to upload to a new project chat. The original BOTW project backup should remain archived separately for restoration or forensic reference.