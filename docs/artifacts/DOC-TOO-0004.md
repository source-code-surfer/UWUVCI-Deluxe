# DOC-TOO-0004: M0 Machine-Readable Inventory and Invocation Harness

**Artifact ID:** DOC-TOO-0004
**Owner:** UWUVCI maintainers
**Status:** Active
**Date:** 2026-12-04
**Supersedes:** None

## Purpose

Record the two machine-consumable deliverables that close the remaining M0 exit criteria under the "build inventory + harness" decision: a machine-readable tool inventory (`tools.json`) and an invocation-contract capture harness (`ToolInvocationCapture`). End-to-end inject fixture capture remains deferred (see below).

## Machinery

### tools.json (repo root)

A JSON inventory (schema version 1, 49 tool entries) that is the machine-readable form of the `DOC-TOO-0001`/`DOC-TOO-0002` findings. Each entry has:

- `id` — stable logical identifier (e.g. `tool-nfs2iso2nfs`).
- `filename`, `purpose`, `owning_workflows` (array).
- `manifest` — `ToolCheck.ToolNames` or `not_in_ToolNames`.
- `archive_member_of` — null, or the archive that materializes it (`gba1.zip`/`gba2.zip`).
- `provenance` — `resolved_manifest` or `resolved_call_site` (static analysis only; not an authenticity verdict).
- `case_variants` — filename case mismatches observed.
- `members` — archive-member listing where applicable.

This is the seed for M1's versioned/pinned manifest. It does **not** yet carry SHA-256, immutable URLs, licenses, or publisher signatures — that is M1's manifest schema, not M0's inventory.

### ToolInvocationCapture (new .NET 10 project)

A dependency-free .NET 10 console tool that captures an external command's invocation contract for later replay/diffing (M4 porting). Usage:

```
ToolInvocationCapture <tool-id> <executable> [arguments...]
```

It writes `<tool-id>.invocation.json` containing id, executable, arguments, working directory, a sorted environment snapshot, captured-at timestamp, exit code, stdout, stderr, elapsed time, and outcome. Verified: builds with 0 warnings/errors and a smoke test (`/bin/echo`) produced a valid contract JSON.

This satisfies M0's "invocation harness exists for capturing tool contracts before and after replacement." The harness is generic; wiring it to *every* tool call in `Injection.cs` is part of the M4 adapter work, not M0.

## Still deferred (explicitly, not silently dropped)

- **Real ROM-based end-to-end inject fixtures** — per-workflow known-good inputs (real ROMs + base content) are not in the repo and cannot be fabricated. Per the user's "synthetic fixtures only" decision, this criterion is closed at the deterministic byte-fixture level (see below), not with real ROM content. Real-ROM capture remains a future M4 activity when real known-good inputs are supplied.

## Synthetic characterization (closes the fixture criterion)

- `Tests.Core` now covers the previously-untested `Dol`/`DolSection`/`GctCode` surfaces with deterministic byte fixtures (16 total tests, all green).
- Fixed a real defect found by the new fixture: `GctCode.ParseGctFile` read little-endian while `WriteGctFile` wrote big-endian; parse now reads big-endian, consistent with GCT format and the writer.
- Documented a second contract caveat: `WriteGctFile`'s optional `gameId` header is not round-trip-parseable by `ParseGctFile`; the round-trip test targets the headerless representation and the caveat is recorded.
- Fixture hashes are emitted to a machine-readable manifest (`<path>/m0-core-fixtures.json`) rather than hand-typed constants, and the CI workflow runs `Tests.Core` via .NET 10 and uploads the manifest.

## Verification evidence

- `tools.json` parses as valid JSON (49 entries; correctly flags the 3 unmanifested tools).
- `ToolInvocationCapture` builds (0 warnings, 0 errors) and a live smoke invocation produced a complete contract JSON.

## Relationship to M0

Closes two of the three remaining M0 exit criteria (machine-readable inventory file; invocation harness). The third (per-console end-to-end characterization fixtures with hashes) stays open as a deliberate deferral under the user's "build inventory + harness" scope.
