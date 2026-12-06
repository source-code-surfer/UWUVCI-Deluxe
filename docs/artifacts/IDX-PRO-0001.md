# Project Artifact Registry

**Artifact ID:** `IDX-PRO-0001`  
**Owner:** Project maintainers  
**Status:** Active  
**Date:** 2026-12-04  
**Supersedes:** None

## ID format

Every registered artifact uses `AAA-SUB-XXXX`:

- `AAA` is the three-letter artifact type code.
- `SUB` is the three-letter subsystem code.
- `XXXX` is a four-digit sequence starting at `0001`.

Numbers are allocated independently for each type and subsystem pair. For example, `ADR-PRO-0001` and `ADR-UIX-0001` are separate sequences. Allocate the next unused number in that pair, keep leading zeroes, and never reuse an ID, even if its artifact is withdrawn, rejected, or deleted.

## Artifact type codes

| Code | Artifact type |
| --- | --- |
| `IDX` | Index or registry |
| `ADR` | Architecture decision |
| `AUD` | Audit |
| `PLN` | Plan |
| `DOC` | Documentation |
| `RES` | Research |

Add new type codes here before assigning them. Codes must be unique, three uppercase letters, and describe a distinct artifact class.

## Subsystem codes

| Code | Scope |
| --- | --- |
| `PRO` | Project-wide |
| `TOO` | Tooling |
| `UIX` | User interface and experience |
| `COR` | Core application |
| `PKG` | Packaging and distribution |
| `NDS` | Nintendo DS |
| `N64` | Nintendo 64 |
| `GBA` | Game Boy Advance |
| `NES` | Nintendo Entertainment System |
| `SNE` | Super Nintendo Entertainment System |
| `TGF` | TurboGrafx |
| `MSX` | MSX |
| `WII` | Wii |
| `GCN` | Nintendo GameCube |

Add new subsystem codes here before assigning them. Use `PRO` only when an artifact applies across the project rather than to one subsystem.

## Lifecycle statuses

| Status | Meaning |
| --- | --- |
| `Draft` | In progress and not yet accepted |
| `Accepted` | Approved architecture decision |
| `Active` | Current and approved for use |
| `Superseded` | Replaced by another registered artifact |
| `Deprecated` | Retained for reference but no longer recommended |
| `Rejected` | Considered but not accepted |
| `Withdrawn` | Removed from consideration by its owner |

## Required metadata

Each artifact must begin with these fields:

```markdown
**Artifact ID:** `AAA-SUB-XXXX`  
**Owner:** Name, role, or team  
**Status:** Draft | Accepted | Active | Superseded | Deprecated | Rejected | Withdrawn  
**Date:** YYYY-MM-DD  
**Supersedes:** Artifact ID or None
```

When an artifact is replaced, set its status to `Superseded`, identify the replacement in its body, and set the replacement's `Supersedes` field to the old ID.

## Allocation procedure

1. Choose a registered artifact type and subsystem code.
2. Find the highest number already assigned to that exact type and subsystem pair.
3. Assign the next number, or `0001` if the pair has no artifacts.
4. Add the artifact to the registry before sharing or merging it.
5. Never renumber an allocated artifact or reuse its ID.

## Registered artifacts

| ID | Title | Status | Link |
| --- | --- | --- | --- |
| `IDX-PRO-0001` | Project Artifact Registry | Active | This document |
| `ADR-PRO-0001` | Preserve the C# Core Behind Cross-Platform Boundaries | Accepted | [ADR-PRO-0001.md](ADR-PRO-0001.md) |
| `AUD-PRO-0001` | Native macOS and Linux Feasibility Assessment | Active | [AUD-PRO-0001.md](AUD-PRO-0001.md) |
| `AUD-TOO-0001` | External-Tool and Runtime-Download Portability Audit | Active | [AUD-TOO-0001.md](AUD-TOO-0001.md) |
| `PLN-PRO-0001` | Cross-Platform Development Roadmap | Draft | [PLN-PRO-0001.md](PLN-PRO-0001.md) |
| `DOC-PRO-0001` | M0 Baseline — .NET 10 Core Extraction | Active | [DOC-PRO-0001.md](DOC-PRO-0001.md) |
| `DOC-TOO-0001` | M0 Tool Inventory Reconciliation | Active | [DOC-TOO-0001.md](DOC-TOO-0001.md) |
| `DOC-TOO-0002` | M0 Archive Content Inventory | Active | [DOC-TOO-0002.md](DOC-TOO-0002.md) |
| `DOC-TOO-0003` | M0 Reachability Cleanup | Active | [DOC-TOO-0003.md](DOC-TOO-0003.md) |
| `DOC-TOO-0004` | M0 Machine-Readable Inventory and Invocation Harness | Active | [DOC-TOO-0004.md](DOC-TOO-0004.md) |
| `DOC-TOO-0005` | M1 Tool Supply Chain — Manifest, Adapter, Integrity, Ledger | Active | [DOC-TOO-0005.md](DOC-TOO-0005.md) |
| `DOC-UWP-0001` | M2 WPF Migration — net10.0-windows Shell (Prepared) | Active | [DOC-UWP-0001.md](DOC-UWP-0001.md) |
| `PLN-COR-0001` | M3 Core/Application Extraction Plan | Active | [PLN-COR-0001.md](PLN-COR-0001.md) |
| `DOC-COR-0001` | M3 Extraction Approach — Static Ports vs Instance Context | Draft | [DOC-COR-0001.md](DOC-COR-0001.md) |
| `DOC-COR-0002` | M3 Completion and M4 Prerequisites | Active | [DOC-COR-0002.md](DOC-COR-0002.md) |
| `DOC-COR-0003` | PSB / MArchive Codec — Reimplementation Plan | Active | [DOC-COR-0003.md](DOC-COR-0003.md) |
| `DOC-COR-0004` | Wii/GameCube Extraction Plan (M4 close-out) | Active | [DOC-COR-0004.md](DOC-COR-0004.md) |
| `DOC-COR-0005` | Roadmap Revision: M5 becomes Functional CLI First | Active | [DOC-COR-0005.md](DOC-COR-0005.md) |
| `DOC-TOO-0009` | Per-Console Test Fixture Requirements | Active | [DOC-TOO-0009.md](DOC-TOO-0009.md) |
| `DOC-TOO-0010` | The `uwuvci` CLI | Active | [DOC-TOO-0010.md](DOC-TOO-0010.md) |
| `DOC-SEC-0001` | Tool vs Base Acquisition Model | Active | [DOC-SEC-0001.md](DOC-SEC-0001.md) |
| `DOC-PRO-0002` | Cross-Platform Wii U Base Downloader and Decryptor | Active | [DOC-PRO-0002.md](DOC-PRO-0002.md) |
| `DOC-PRO-0003` | Building on macOS | Active | [DOC-PRO-0003.md](DOC-PRO-0003.md) |
| `DOC-TOO-0006` | Running NES/SNES parity on Windows | Active | [DOC-TOO-0006.md](DOC-TOO-0006.md) |
| `DOC-TOO-0007` | M4 Tier 2 — Shared Image/Audio Converters | Active | [DOC-TOO-0007.md](DOC-TOO-0007.md) |
| `DOC-TOO-0008` | M4 Tier 3 — N64Converter | Active | [DOC-TOO-0008.md](DOC-TOO-0008.md) |
| `PLN-COR-0002` | Workflow A — External Tool Handling Priority Order | Active | [PLN-COR-0002.md](PLN-COR-0002.md) |
