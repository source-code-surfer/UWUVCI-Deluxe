# Running NES/SNES parity on Windows

**Artifact ID:** `DOC-TOO-0006`
**Owner:** Project maintainers
**Status:** Active
**Date:** 2026-12-05
**Supersedes:** None

## Purpose

Byte-for-byte parity between the reference NES/SNES injector tools (Windows `.exe`) and our managed reimplementations. The reference tools are Windows-only and the RPX is Nintendo-copyrighted base content, so this runs **locally on Windows with your files** — nothing copyrighted is committed to the repo.

## Prerequisites

On a Windows machine:

1. Build our managed code: `dotnet build UWUVCI.Core` and `dotnet build UWUVCI.Parity`.
2. Obtain a **decompressed** NES/SNES RPX (the `code/WUP_XXXX.rpx` from a downloaded base, after `wiiurpxtool.exe -d`). The script also decompresses it for you using the reference tool.
3. A `.nes` ROM to inject.
4. The reference tools directory containing `wiiurpxtool.exe`, `ChangeAspectRatio.exe`, `retroinject.exe` (e.g. from `NicoAICP/UWUVCI-Tools`).

## Run

```powershell
.\uwuvci-parity.ps1 -Rpx <WUP_XXXX.rpx> -Rom <game.nes> -Tools <dir>
# wide aspect ratio instead of default 8:7:
.\uwuvci-parity.ps1 -Rpx <WUP_XXXX.rpx> -Rom <game.nes> -Tools <dir> -Wide
```

## What it compares

| Step | Reference | Ours |
| --- | --- | --- |
| Decompress RPX | `wiiurpxtool.exe -d` | (reference; our ELF shell is pending) |
| Aspect ratio patch | `ChangeAspectRatio.exe rpx [-w]` | `ChangeAspectRatio.Apply` |
| ROM injection | `retroinject.exe rpx rom out` | `RetroInject.Inject` |
| Recompress RPX | `wiiurpxtool.exe -c` | (reference; pending) |

Each step's output is SHA-256 diffed. The script prints `PASS`/`FAIL` per step.

## Known gap

`wiiurpxtool` decompress/compress parity is **not yet implemented**: our `RpxCompression` covers only section-payload deflate/inflate, not the full ELF shell (header rewrite, section relink). The ELF shell (`Rpx.cs`) was previously deleted as unproven because its `Compress`/`Decompress` direction depends on whether input sections are already deflated — a question that needs a real decompressed RPX + the Windows reference exe to settle. Until then, the script uses the reference `wiiurpxtool` for the compress/decompress steps and compares only `RetroInject` and `ChangeAspectRatio`.
