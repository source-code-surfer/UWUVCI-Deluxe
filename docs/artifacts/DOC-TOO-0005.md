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

## Integration boundary (explicit)

M1 builds and tests the **supply-chain infrastructure** as portable .NET 10 artifacts. It does **not** yet perform the in-app replacement of the legacy `ToolCheck`/`MainViewModel` download path, because that code is still `.NET Framework 4.8` WPF (migrated in M2 and bound through adapters in M4). Concretely, the still-open integrations are:

1. Replace `ToolCheck.IsToolRight` (same-mirror MD5 sidecar) with `IntegrityVerifier.VerifySha256` against the manifest digest.
2. Replace `MainViewModel`'s Azure/`master` URL resolution with `ManifestToolSource.Resolve`.
3. Remove the `gba2.zip` speed-probe (`MainViewModel.cs:2331`) that downloads a full archive into memory.
4. Remove the mutable fallback URL in `ToolCheck.backupulr` and the `.md5` download.

Those four belong to M2/M4 because they touch the legacy Windows-only surface; the M1 artifacts are the contracts those integrations will consume.

## M1 exit criteria status

- ✅ Versioned manifest schema + pinned manifest (checked in).
- ✅ `ToolSource` port that resolves only from the manifest, rejecting unlisted/blocked/missing-digest entries.
- ✅ SHA-256 integrity verifier replacing MD5-same-mirror semantics (as a portable capability; in-app wiring deferred to M4).
- ✅ Legal/provenance ledger with "unresolved blocks distribution" rule.
- ✅ CI gates for manifest/ledger/digest.
- ⚠️ The in-app runtime still uses the legacy mutable path until M2/M4 integration; this is a documented boundary, not a silent gap.

## Verification evidence

- `UWUVCI.Tools` builds clean (0 warnings, 0 errors).
- `Tests.Tools` passes: unknown IDs rejected, all 15 blocked entries rejected.
- `manifest/tool-manifest.json` and `manifest/legal-ledger.json` parse as valid JSON; blocked-id sets match exactly (15/15).

## Relationship to plan

M1's deliverables are built and CI-enforced. The four in-app legacy-path replacements are sequenced into M2/M4 per the roadmap, and are listed here so they are not lost.
