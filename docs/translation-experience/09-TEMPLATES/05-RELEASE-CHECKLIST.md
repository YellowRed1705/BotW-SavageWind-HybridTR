# Release Readiness Checklist

## Source and rights

- [ ] Upstream source/tag/commit pinned.
- [ ] Permission/licence and attribution reviewed.
- [ ] Every third-party dependency/tool/font has notice/license.
- [ ] No proprietary game data or user-owned game packs in release payload.

## Product

- [ ] Supported game/platform/version explicitly documented.
- [ ] Installer/patch tested on clean environment.
- [ ] Install/restore/uninstall behavior verified.
- [ ] Mod priority and font fallback verified.
- [ ] GUI opens and controls are readable at target DPI.
- [ ] Updater uses trusted URLs and cryptographic hash validation.

## Build and integrity

- [ ] Source and payload manifests generated.
- [ ] Compiler/tool hashes validated.
- [ ] Build succeeds on target OS.
- [ ] Output EXE/ZIP tested after fresh extraction.
- [ ] SHA-256 sidecar matches actual asset.
- [ ] Final asset is the same binary that was tested.

## Documentation

- [ ] README is concise and matches current reality.
- [ ] Install/restore instructions are clear.
- [ ] Release notes describe only actual changes.
- [ ] Known issues and unsupported platforms are explicit.
- [ ] Original author/translator credited naturally.
- [ ] Feedback/issue instructions included.

## GitHub

- [ ] Correct fork/target repository verified.
- [ ] Correct branch and version tag selected.
- [ ] Published tags/releases are not overwritten.
- [ ] CI status checked and accurately described.
- [ ] Release marked Beta/prerelease if applicable.
- [ ] Uploaded asset names/sizes/hashes verified after publication.

## Post-release

- [ ] Release URL opens.
- [ ] Asset download works.
- [ ] SHA-256 verified from downloaded asset.
- [ ] README download link works.
- [ ] Issues/feedback channel works.
- [ ] New complete ZIP checkpoint and continuation note archived.
