# PLN-COR-0002: Workflow A — External Tool Handling Priority Order

**Artifact ID:** PLN-COR-0002
**Owner:** UWUVCI maintainers
**Status:** Active
**Date:** 2026-12-05
**Supersedes:** None

## Purpose

Priority order for resolving the 49 blocked external tools in M4 Workflow A, one at a time. Ordering is by risk-to-platform-support and cross-workflow leverage, not by filename. "Resolve" for each tool means choosing exactly one of: **native build**, **audited replacement**, **managed reimplementation**, or **explicit documented blocker** — recorded per tool and proven by a parity/invocation fixture.

## Ranking criteria

1. Mandatory blockers (from `PLN-PRO-0001`) come first: no Linux/macOS support can be claimed for their workflow without them.
2. Shared cross-workflow media/audio tools come next (highest leverage).
3. Console-specific ported tools follow, ordered by workflow count and existing native candidates.
4. Data/non-executable archives are handled as evidence work, not porting.
5. Anything whose only blocker is "unresolved provenance/license" is deferred until an authoritative source is identified — no fabrication.

## Priority order

### Tier 1 — Mandatory blockers (unblock workflows)

1. `nfs2iso2nfs.exe` — Wii/GameCube WUP. Source exists; source-build or managed replacement. Gates Wii/GameCube entirely.
2. `RetroInject.exe` — NES/SNES. No authoritative source; resolve or replace end-to-end. Gates NES/SNES.
3. `wiiurpxtool.exe` — NES/SNES RPX. No established source; source-build or replace. Gates NES/SNES.
4. `ChangeAspectRatio.exe` — NES/SNES optional. Same source/replacement path as RetroInject.
5. `BuildPcePkg.exe` — TurboGrafx. No source; source-build or replace. Gates TurboGrafx.
6. `BuildTurboCdPcePkg.exe` — TurboGrafx CD. Same path.

### Tier 2 — Shared cross-workflow leverage

7. `png2tga.exe` / `tga2png.exe` / `jpg2tga.exe` / `bmp2tga.exe` / `tga_verify.exe` — image conversion (all workflows). Native replacement; parity on accepted output.
8. `sox.exe` — audio conversion (all workflows). Native SoX or managed equivalent.

### Tier 3 — Console-specific ported tools

9. `N64Converter.exe` — N64. Bind to `n64RomConverter` audited source; parity fixture.
10. `psb.exe` + `MArchiveBatchTool.exe` + `ucrtbase.dll` — GBA. `psb` source-available; MArchive archived binary; GBA dark-filter depends on both.
11. `wit.exe` / `wstrt.exe` — Wii/GameCube. Upstream native packages; adapt + verify.
12. Legacy NKit (`ConvertToISO.exe`, `ConvertToNKit.exe`, `NKit.dll`) — replace with current NKit; record legacy format limits.
13. `wii-vmc.exe` — Wii. Source-build or managed; resolve packaging.
14. `c2w_patcher.exe` — Wii. Same source/license path as wii-vmc.
15. `GetExtTypePatcher.exe` — Wii. Source/license; source-build or managed.
16. `wglp.exe` — Wii/GameCube. Executable-only; source-build or replacement.
17. `INICreator.exe` / `NintendontConfig.exe` — config/console setup. Capture generated format; reimplement managed or bind native.
18. `CNUS_PACKER` / `NUSPacker.jar` — shared packaging. Resolve license/runtime; package on modern .NET. Note NUSPacker is 32-bit-only inert on 64-bit.

### Tier 4 — Data / non-executable (evidence, not porting)

19. `BASE.zip` — Wii U base template. Inventory-only (already done in `DOC-TOO-0002`).
20. `DSLayoutScreens.zip` — NDS layout data. Inventory-only (already done); fix duplicated ` - Copy.png`.
21. `goomba.gba` / `nintendont*.dol` / fonts / `blank.ini` — target-console payloads/data. License/provenance ledger entries, not ports.
22. `FreeImage.dll` + Cygwin DLLs — legacy runtime. Eliminate via native replacement; never carry Windows runtime.

## How each is handled (one-by-one discipline)

For the currently-selected tool, the sequence is:
1. Record the decision (native/replace/reimplement/blocked) as a `PLN-TOO-*` or `AUD-TOO-*` follow-up with evidence.
2. Resolve provenance/license; if unresolved, mark it a documented blocker and move on (no fabrication).
3. Implement the chosen path.
4. Prove it with a parity fixture (`Tests.Tools`/`ToolInvocationCapture`) and update the manifest `blocked`/`sha256`/`immutable_url` once a real digest exists.

## Current starting point

Begin **Tier 1, item 1 — `nfs2iso2nfs.exe`**, since it is the highest-value mandatory blocker (Wii/GameCube WUP) and has an existing source candidate, so it is the item most likely to move from "blocked" to "resolved" with real evidence.
