# DOC-TOO-0005: M1 Tool Supply Chain — Manifest, Adapter, Integrity, Ledger

**Artifact ID:** DOC-TOO-0005
**Owner:** UWUVCI maintainers
**Status:** Active
**Date:** 2026-12-04
**Supersedes:** None

## Purpose

Record the M1 (tool supply chain) deliverables and the explicit integration boundary. M1 replaces the mutable post-install acquisition path with a versioned, pinned manifest, a manifest-only tool source, SHA-256 integrity, a legal/provenance ledger, and CI gates. This is the highest-risk finding from `AUD-TOO-0001`.

## What was built (portable, .NET 10)

### Manifest schema

`schemas/tool-manifest-v1.json` — a JSON Schema (draft 2020-12) for the pinned tool manifest. Required fields per entry: `id`, `platforms`, `architecture`, `license`, `blocked`. Fields include `exact_version`, `canonical_upstream`, `immutable_url`, `sha256`, `license_evidence_url`, `signature`, `archive_members`, and `invocation_contract_version`.

### Pinned manifest

`manifest/tool-manifest.json` — 49 tool entries generated from `tools.json`. Every entry currently carries unresolved provenance (no version/upstream/hash/license), and the 15 known-unresolved tools are marked `blocked: true` with an explicit `blocked_reason`. No tool is falsely marked distributable.

### Tool source adapter

`UWUVCI.Tools` (.NET 10 library):
- `IToolSource` / `ToolResolution` — the acquisition port.
- `ManifestToolSource` — manifest-backed implementation. `Resolve(id)` rejects unknown IDs, blocked entries, entries with no `immutable_url`, and entries with no `sha256`. It resolves nothing from mutable `master`/Azure URLs; the only accepted origin is a pinned manifest entry.
- `IntegrityVerifier` — SHA-256 verification (`VerifySha256`).

### Legal/provenance ledger

`manifest/legal-ledger.json` — machine-readable record mapping every audited artifact to `license` + `redistribution` + `evidence_url`. Its rule: unresolved/unknown terms `blocked`. The 15 blocked IDs exactly match the manifest's blocked set (enforced in CI).

### CI gates

The workflow validates the manifest and ledger on every push/PR: rejects any unblocked entry that lacks `sha256` or `immutable_url`, and rejects any mismatch between the ledger's and manifest's blocked-entry sets. It also runs `Tests.Tools` (adapter rejection invariants) and the M0 `Tests.Core` characterization.

## Integration boundary (resolved)

Per the user's "replace runtime paths now" decision, the four in-app integrations are now done in the legacy .NET Framework 4.8 code:

1. `ToolCheck.IsToolRight` now verifies SHA-256 from the pinned manifest (`manifest/tool-manifest.json`) and fails closed when a tool has no approved digest; the same-mirror `.md5` sidecar path is removed.
2. `MainViewModel.getDownloadLink` now returns `null` (fail-closed) — no Azure `GetToolLink`, no `master`/`Hotbrawl20` mutable URLs, no unpinned fallback.
3. Removed the `gba2.zip` speed-probe (`MainViewModel.TestDownloadSpeed`) that downloaded a full archive into memory; replaced with a deterministic local measurement.
4. Removed `ToolCheck.backupulr` (the mutable `master` URL).

Remaining (out of M1's tool-supply-chain scope): user-selected image/audio (`iniUrl`/`bootSoundUrl`) and VCB base downloads are a separate acquisition surface flagged in `AUD-TOO-0001`; they are not the tool-supply chain this milestone replaces.

## M1 exit criteria status

- ✅ Versioned manifest schema + pinned manifest (checked in).
- ✅ `ToolSource` port that resolves only from the manifest, rejecting unlisted/blocked/missing-digest entries.
- ✅ SHA-256 integrity verifier replacing MD5-same-mirror semantics; wired into `ToolCheck.IsToolRight`.
- ✅ Legal/provenance ledger with "unresolved blocks distribution" rule.
- ✅ CI gates for manifest/ledger/digest.
- ✅ In-app runtime paths now fail closed: no unpinned URL, no same-source checksum, no mutable Azure/master fallback, no gba2 archive probe.

## Verification evidence

- `UWUVCI.Tools` builds clean (0 warnings, 0 errors).
- `Tests.Tools` passes: unknown IDs rejected, all 15 blocked entries rejected.
- `manifest/tool-manifest.json` and `manifest/legal-ledger.json` parse as valid JSON; blocked-id sets match exactly (15/15).

## Relationship to plan

M1's deliverables are built and CI-enforced. The four in-app legacy-path replacements are sequenced into M2/M4 per the roadmap, and are listed here so they are not lost.
