# DOC-TOO-0001: M0 Tool Inventory Reconciliation

**Artifact ID:** DOC-TOO-0001
**Owner:** UWUVCI maintainers
**Status:** Active
**Date:** 2026-12-04
**Supersedes:** None

## Purpose

Record the M0 tool-inventory reconciliation. It compares the manifest declared in `ToolCheck.ToolNames` against every other artifact occurrence and launch site observed in the repository, exposing unmanifested tools, archive-expanded members, and filename-case mismatches. This is a static-source reconciliation on the Mac; it does **not** imply any target-host execution or portability verdict (those remain gated by `AUD-TOO-0001`).

## Source of truth

- Manifest: `UWUVCI AIO WPF/Classes/ToolCheck.cs:15-64` (`ToolCheck.ToolNames` array).
- Process-launch sites: `Processor.Start`, `new Process`, and `RunProcess` across `Classes/Injection.cs`, `UI/*`, and `Models/MainViewModel.cs`.
- Artifact string references: a repository-wide grep for `.exe/.jar/.dll/.zip/.dol/.gba/.ini/.tga/.png/.ttf/.otf/.iso` names.

## Reconciliation result

### 1. Unmanifested tools (present in code but absent from `ToolCheck.ToolNames`)

| Artifact | Where referenced | Disposition |
|---|---|---|
| `NUSPacker.jar` | `MainViewModel.cs:604` | Added to `ToolNames` **only when the OS is 32-bit** (`!Environment.Is64BitOperatingSystem`). Not active on 64-bit; 32-bit-only runtime addition. |
| `MArchiveBatchTool.exe` | `Injection.cs:1866+`, `ToolCheck.cs:139` | Extracted from `gba1.zip`/`gba2.zip` when missing; invoked by GBA dark-filter-off path. Not in manifest directly. |
| `ucrtbase.dll` | `ToolCheck.cs:139` | Extracted from GBA archives; presence-checked but not in manifest. |

### 2. Filename case variants (material on case-sensitive filesystems)

| Canonical manifest entry | Call-site variant(s) found |
|---|---|
| `BuildTurboCdPcePkg.exe` | `BuildTurboCDPcePkg.exe` (differs in `CD`) |
| `ConvertToISO.exe` | `ConvertToIso.exe` (case of `ISO`) |
| `RetroInject.exe` | `retroinject.exe` (case) |

These are the execution-failure hazards the audit flagged for Linux/macOS case-sensitive filesystems.

### 3. Archive-expanded members (escape the explicit manifest)

- `gba1.zip` and `gba2.zip` are extracted into `bin\Tools` when `MArchiveBatchTool.exe` or `ucrtbase.dll` is missing (`ToolCheck.cs:137-159`). Their other members are not individually inventoried; they enter the tool directory without a per-member manifest row. This is the GBA-provenance risk from `AUD-TOO-0001` and remains open until archive contents are inspected (see `DOC-TOO-0002`).

### 4. Tool-launch matrix (process call sites, from static grep)

Tool launches observed in `Injection.cs` and UI code map the active workflow dependencies; the full per-workflow mapping is already captured in `AUD-TOO-0001`. This reconciliation adds the concrete call sites (file:line) as traceability evidence. Notable active-launch tools:

- `sox.exe`, `wit.exe`, `nfs2iso2nfs.exe`, `ConvertToISO(ConvertToIso).exe`, `ConvertToNKit.exe`, `wii-vmc.exe`, `wglp.exe` (Wii/GameCube paths).
- `N64Converter.exe` (N64), `psb.exe` + `MArchiveBatchTool.exe` (GBA), `wiiurpxtool.exe`/`retroinject.exe`/`RetroInject.exe`/`ChangeAspectRatio.exe` (NES/SNES), `BuildPcePkg.exe`/`BuildTurboCdPcePkg.exe` (TurboGrafx).
- Shared media: `png2tga.exe`, `tga2png.exe`, `jpg2tga.exe`, `bmp2tga.exe`, `tga_verify.exe`, `sox.exe`.
- Config/utility: `INICreator.exe`, `NintendontConfig.exe`.

## Open items folded into this reconciliation

- Exact GBA archive member inventory (deferred to `DOC-TOO-0002`).
- 32-bit-only `NUSPacker.jar` runtime branch needs a decision: remove, or explicitly model as a conditional dependency.
- Confirm the three file-case mismatches are not deliberate and normalize them (or fix call sites) before any case-sensitive-filesystem target.

## Relationship to M0

This satisfies the M0 "tool-inventory reconciliation" item. It does not execute or validate tools; that is M4/`AUD-TOO-0001` work. The archive inspection and reachability cleanup are separate M0 items handled in sibling documents.
