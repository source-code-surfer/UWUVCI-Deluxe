# Wii/GameCube Extraction Plan (M4 close-out)

**Artifact ID:** `DOC-COR-0004`
**Owner:** UWUVCI maintainers
**Status:** Active
**Date:** 2026-12-06
**Supersedes:** DOC-COR-0002 (M3 completion note)

## Purpose

Extract the M3-deferred Wii/GameCube logic from the WPF `Injection.cs` into the cross-platform `UWUVCI.Application` (behind ports), and pin the remaining Wii/GC external tools (`wit`, `wstrt`, `wii-vmc`, `GetExtTypePatcher`, `c2w_patcher`) as external-spawn native tools. This closes M4's last mandatory-workflow gap and gives M5 a stable Application surface.

## Dependency map (verified against current `Injection.cs`, 2129 lines)

Wii/GC entry points and what they touch:

| Method | Lines | Depends on |
| --- | --- | --- |
| `WiiForwarder` | 402–434 | `BASE.zip`, `forwarder.dol`, `title.txt`, `SharedWitAndNFS2ISO2NFS` |
| `SharedWitAndNFS2ISO2NFS` | 435–556 | `wit.exe`, `nfs2iso2nfs.exe`, meta.xml `reserved_flag2`, `mvm` |
| `WiiHomebrew` | 557–577 | `wit.exe` (`copy --iso`), `PatchDol`, `nfs2iso2nfs` |
| `PatchDol` | 578–647 | DOL binary read/patch, `wstrt.exe` |
| `GctPatch` | 648–664 | `wit.exe` (GCT patch args) |
| `WII` | 665–933 | orchestrates the above + `wii-vmc.exe` (interactive stdin) + `GetExtTypePatcher.exe` |
| `ConvertToIso` / `ConvertToNKit` | 934–970 | `ConvertToISO.exe`/`ConvertToNKit.exe` (legacy NKit) |
| `GC` / `Zesty_GC` | 971–1368 | same `wit`/`nfs2iso2nfs`/DOL/`wii-vmc` surface + meta.xml + `PatchDol` |

Cross-cutting couplings to resolve in the cut:

1. **Two `MainViewModel`s** — field `mvvm` (assigned via `Inject`) vs parameter `mvm`. They must collapse to the single `ctx` progress/settings surface.
2. **`MacLinuxHelper`** — already dispatches `wit` on non-Windows; replace with the unified `IToolRunner` + manifest-resolved native binary.
3. **Direct `Process`** — `wit`, `nfs2iso2nfs`, `wii-vmc`, `GetExtTypePatcher`, `c2w_patcher`; all become `IToolRunner` invocations via the manifest.
4. **Interactive stdin tools** (`wii-vmc`, `GetExtTypePatcher`) — need a port abstraction for prompt/response, or a documented "no interactive tools on headless" seam.
5. **`XmlDocument` meta.xml edits** — already parallel to `IJsonConfigStore`; a small `IXmlConfigStore` port, or reuse existing XML helpers.
6. **DOL patching** — extract `Dol` byte transforms (already partially in Core) vs `PatchDol`/`GetExtTypePatcher` behavior.
7. **`wav2btsnd`** — a WAV→`btsnd` packer (audio, not Wii-specific); separate from `sox` replacement already done.

## Cut plan (one share at a time, green each)

1. **`IXmlConfigStore` port** (meta.xml `reserved_flag2`/title/group edits) — pure, independent.
2. **`wit`/`wstrt` external-spawn** — manifest pin (`wit`, `wstrt` with per-platform native URLs) + `IToolRunner` resolution.
3. **`SharedWitAndNFS2ISO2NFS`** → `InjectionOperations.WiiPrepareBase(ctx, ...)`, collapsing `mvm`/`mvvm`, using `IToolRunner`.
4. **`PatchDol` + DOL helpers** → `InjectionOperations`/Core.
5. **`WiiForwarder`, `WiiHomebrew`** → thin `InjectionOperations` orchestration.
6. **`WII`, `GC`, `Zesty_GC`** → `InjectionOperations` methods, with `wii-vmc`/`GetExtTypePatcher`/`c2w_patcher` behind a prompt port (deferred interactive tools documented).

## Definition of done

- Wii/GC logic lives in `UWUVCI.Application` (or Core for pure byte transforms), no direct `Process`/`MacLinuxHelper`/WPF types.
- `wit`/`wstrt` manifest entries unblocked with pinned per-platform native binaries + GPL external-spawn.
- `UWUVCI.MacOS.slnx` build + `Tests.Tools` green; characterization fixtures green.

## Not in scope (this slice)

- The cross-platform UI (M5).
- `psb`/MArchive (blocked on per-title archive seed).
- Interactive GUI tools (`INICreator`, `NintendontConfig`) — architectural cleanup, separate.

## Progress (2026-12-06)
- Cut 1 DONE (24173ed): IXmlConfigStore port + adapter + InjectionContext wiring.
- Cut 3 (in progress): extracted `WriteMetaReservedFlag2`, `BuildNfs2Iso2NfsArgs`, `BuildWitCopyArgs`, `BuildWitExtractArgs` into `InjectionOperations` and wired `SharedWitAndNFS2ISO2NFS` (8bc75bc, 4695c1f).
- Cut 4 DONE (7d4b562): extracted `BuildWstrtPatchArgs`; the DOL/GCT logic was already in Core (`Dol`, `GctCode`).
- REMAINING: the WPF-coupled `Process`/`IsNativeWindows`/`MacLinuxHelper`/`ProcessWindowStyle` and dual `mvm`/`mvvm` collapse for `SharedWitAndNFS2ISO2NFS` tail + `WiiForwarder`/`WiiHomebrew` (cut 5) + `WII`/`GC`/`Zesty_GC` with interactive stdin tools (cut 6). These are Windows-CI-verifiable only (WPF won't build on macOS).
- Cut 6 progress (2026-12-06): added `IInteractiveToolRunner` port + WPF adapter (ea67bc4); migrated `wii-vmc` (55654f0) and `GetExtTypePatcher` (494c562) off direct Process/stdin onto that port.
- Cut 3 DONE (7788d5e): `SharedWitAndNFS2ISO2NFS` now runs `wit` (copy+extract) and `nfs2iso2nfs` via `InjectionOperations.RunWitCopy`/`RunWitExtract`/`RunNfs2Iso2Nfs`; no direct Process/ProcessWindowStyle in that method. Remaining direct Process/MacLinuxHelper is concentrated in `WII` (642-906), `GC`, `Zesty_GC`, plus `sox`, `ConvertToIso`, image tools, `c2w_patcher`.

## Cut 5 + 6 status (2026-12-06)
- Cut 5 DONE (d5d8c92, bc87e05): `WiiForwarder`/`WiiHomebrew` are thin WPF shells over `InjectionOperations.WiiForwarderPrepare`/`WiiHomebrewPrepare` (shared `PrepareWiiBase`).
- Cut 6 DONE for the live build surface: `WII` fully migrated (wit/nfs2iso2nfs/meta.xml -> ports, 8022e7d); `wii-vmc` + `GetExtTypePatcher` behind `IInteractiveToolRunner` (55654f0, 494c562); generic `RunWit` helper (2610184). `c2w_patcher` lives only in `WiiConfig.xaml.cs` which is NOT compiled (not in the csproj); documented, not migrated.
- `GC`/`Zesty_GC`'s own Process blocks are `ConvertToIso`/`ConvertToNKit` (legacy NKit, deferred) — their `wit`/`nfs2iso2nfs` work is inside the already-migrated `SharedWitAndNFS2ISO2NFS`.
- Still TODO (not part of cuts 3-6): `sox` invocation line ~318, and the legacy NKit `ConvertToIso`/`ConvertToNKit` Process blocks; plus the cut-2 `wit`/`wstrt` manifest pin (canonical host unreachable).
