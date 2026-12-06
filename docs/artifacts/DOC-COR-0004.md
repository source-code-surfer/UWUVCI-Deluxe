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
