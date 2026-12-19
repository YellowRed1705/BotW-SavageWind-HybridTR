# New Game Localization — QA Checklist

> Adapt this checklist to the actual game. Remove irrelevant categories, add game-specific screens and preserve `NOT TESTED` rather than guessing.

## A. Static source and patch integrity

- [ ] Source file count matches baseline.
- [ ] All files parse successfully.
- [ ] Record/label/key count matches expected values.
- [ ] No duplicate/missing labels unless documented.
- [ ] Only approved files/records changed.
- [ ] Unchanged files are byte-identical where required.
- [ ] Tree SHA-256 manifest validates.
- [ ] Source English strings and keys are preserved where required.
- [ ] Patch is reproducible from immutable baseline.

## B. Localization content

- [ ] Story/narrative text is natural and context-appropriate.
- [ ] Character voice and tone are consistent.
- [ ] Formal/informal address is consistent.
- [ ] Canonical names and terms match approved glossary.
- [ ] No ordinary text was accidentally changed by terminology rules.
- [ ] Item/weapon/armor names are correct.
- [ ] Food/effect/composite names are consistent.
- [ ] Quest titles, objectives and descriptions follow policy.
- [ ] Map/location/bestiary/codex content follows policy.
- [ ] Credits and legal text are preserved.
- [ ] Unapproved forms remain untouched.

## C. Format / font / UI

- [ ] Placeholder count and identity match.
- [ ] Tag order/nesting preserved or semantically proven safe.
- [ ] Line breaks and escaped characters preserved.
- [ ] Font glyphs display correctly.
- [ ] No tofu/missing/replacement characters.
- [ ] No visible control tags.
- [ ] No clipping, overlap or malformed wrapping.
- [ ] Menu and dialog controls remain functional.

## D. Build / installation

- [ ] Build uses pinned compiler/source versions.
- [ ] Build is repeatable and output hashes recorded.
- [ ] Game root/version validation works.
- [ ] Automatic game detection works.
- [ ] Manual executable selection works.
- [ ] Required local game files are present.
- [ ] Source payload validation passes before file changes.
- [ ] Backup and manifest creation succeeds.
- [ ] Mod priority/fallback behaves as intended.
- [ ] Install post-check passes.
- [ ] Reinstall behavior is safe.
- [ ] Restore/rollback passes.
- [ ] Existing unrelated mods/configuration remain unchanged.

## E. Gameplay smoke tests

- [ ] Main menu/settings
- [ ] Story dialogue/cutscenes
- [ ] Main quest / side quest
- [ ] Inventory/items/equipment
- [ ] Food/effects/crafting
- [ ] Map/location/fast travel
- [ ] Bestiary/codex/journal
- [ ] Tutorials/loading tips
- [ ] DLC/expansion UI if applicable
- [ ] Font and special characters
- [ ] Controller prompts
- [ ] Long text/wrapping/clipping

## F. Result record

| Test | Result (PASS/FAIL/NOT TESTED) | Evidence | Notes |
|---|---|---|---|
| | NOT TESTED | | |

## G. Evidence classification

- Static QA: `STATIC_PASS` / `FAIL`
- Unit tests: `UNIT_PASS` / `FAIL`
- Build: `BUILD_PASS` / `FAIL` / `NOT_TESTED`
- Isolated install: `ISOLATED_INSTALL_PASS` / `FAIL` / `NOT_TESTED`
- Native Windows: `NATIVE_WINDOWS_PASS` / `FAIL` / `NOT_TESTED`
- Live install: `LIVE_INSTALL_PASS` / `FAIL` / `NOT_TESTED`
- Gameplay: `GAMEPLAY_PASS` / `FAIL` / `NOT_TESTED`
