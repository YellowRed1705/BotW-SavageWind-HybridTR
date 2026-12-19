# Translation Experience & Knowledge Base

This directory preserves the reusable localization, engineering, QA, packaging, and release experience gained while building the **BOTW – Savage Wind HybridTR** project.

It is intended for three audiences:

- **Project maintainers** who want to reuse proven workflows on future game-localization projects.
- **Contributors and other developers** who want to understand the methods, safeguards, and lessons learned.
- **AI assistants** that are given this repository URL and need a structured, source-grounded project knowledge base to study before helping with a new localization project.

> **Important:** This is a methodology and case-study archive, not a ready-to-install patch. Universal practices are reusable; BOTW/Savage Wind-specific IDs, terminology decisions, file paths, hashes, game behavior, mod-loader assumptions, and installer details are historical case data and must not be copied to another game without fresh verification.

## Start here

1. **[00 – How to use this experience pack for new translation projects](00-HowToUseThisExperiencePackForNewTranslationProjects.MD)** — start here. Explains how to apply this knowledge to a new game project.
2. **[01 – Master Prompt](01-MASTER-PROMPT.md)** — the operating instructions for an AI localization and engineering partner.
3. **[02 – Start Here](02-START-HERE.md)** — short overview and document map.
4. **[03 – Universal Workflow](03-UNIVERSAL-WORKFLOW.md)** — discovery-to-release workflow.
5. **[04 – Localization and Terminology](04-LOCALIZATION-AND-TERMINOLOGY.md)** — language policy, contextual glossary, morphology, and text integrity.
6. **[05 – Engineering and Safety](05-ENGINEERING-AND-SAFETY.md)** — patching, backups, rollback, installer/updater, and safe handling.
7. **[06 – QA and Release](06-QA-AND-RELEASE.md)** — test layers, evidence, and release gates.
8. **[07 – BOTW Case Study](07-BOTW-CASE-STUDY.md)** — the project-specific history, decisions, metrics, failures, and lessons.
9. **[08 – Source Register and Limitations](08-SOURCE-REGISTER-AND-LIMITATIONS.md)** — what was examined and what the archive does not claim.
10. **[09 – Templates](09-TEMPLATES/)** — reusable project intake, decision log, glossary, QA, release, issue, and changelog templates.
11. **[10 – README and File Index](10-README-AND-FILE-INDEX.md)** — full file map and reading order.
12. **[11 – SHA-256 manifest](11-SHA256SUMS.txt)** — file-integrity verification list.

## Recommended use by an AI assistant

When provided with this repository URL, an AI assistant should:

1. Read this document and the numbered documents in order, beginning with `00` and `01`.
2. Treat the repository as the source of truth for the documented BOTW/Savage Wind experience, while distinguishing facts, user-confirmed outcomes, historical snapshots, and unverified items.
3. Reuse general methods only after checking that they fit the new game's actual file formats, tools, licenses, runtime, and mod-loader behavior.
4. Never treat the BOTW case study as a generic configuration. Verify all game-specific information against the new project's sources.
5. Begin a new project with read-only inventory and risk analysis. Do not modify source files, install a patch, or publish anything until the user has authorized that work.
6. Record new-project-specific decisions and evidence using the templates in `09-TEMPLATES/`.

A repository URL alone does not grant access to private assets, local files, game installations, or third-party services. The assistant must state when required evidence is absent and must not claim to have tested anything it has not tested.


## Scope and provenance

The case study documents the Savage Wind HybridTR workflow and observations captured during the project. This is a maintained knowledge base, not a guarantee that every current project setting or release remains unchanged. For current installer behavior, compatibility, and releases, consult the repository's current source code, `PROJECT-INFO.json`, and GitHub Releases.


## Integrity

The numbered files are individually covered by `11-SHA256SUMS.txt`. After editing any covered file, regenerate the manifest and verify it before committing.
