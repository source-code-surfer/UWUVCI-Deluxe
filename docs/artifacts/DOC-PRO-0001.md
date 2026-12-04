# DOC-PRO-0001: M0 Baseline — .NET 10 Core Extraction

**Artifact ID:** DOC-PRO-0001
**Owner:** UWUVCI maintainers
**Status:** Active
**Date:** 2026-12-04
**Supersedes:** None

## Purpose

Record the outcome of the first executed M0 work under the accelerated path chosen by the user (skip to .NET migration). This is the new baseline for M2/M3: a compiling, tested .NET 10 core extracted from the legacy .NET Framework 4.8 WPF application.

## Decision context

M0's original entry condition required building the current `master` on Windows (.NET Framework 4.8) and capturing known-good fixtures. This Mac (Apple M5 Pro, macOS 27.2) had no .NET SDK, Mono, or MSBuild, and WPF cannot build or run outside Windows. The user chose "skip to .NET 8 migration now," which this document records as the corrected target (see below).

## Target framework (corrected)

- **Target: .NET 10 (LTS).** The user's phrasing said ".NET 8," but .NET 8 and .NET 9 both reached end of support on 2026-11-10, weeks before this work. .NET 10 is the current LTS (supported until Nov 2028) and the correct migration target. See `dotnet-target.md` in project memory.
- **SDK verified:** 10.0.404, installed via Homebrew cask `dotnet-sdk@10`, located at `/usr/local/share/dotnet/dotnet`. The non-interactive shell does not inherit the login PATH, so build commands use the full path (or `DOTNET_ROOT` if exported).

## What was built

### `UWUVCI.Core` (new project)

A new SDK-style .NET 10 class library containing the portable, WPF-free C# core extracted verbatim from the legacy tree:

| File | Origin (verbatim copy) | Notes |
|---|---|---|
| `Classes/N64FrameLayoutPatcher.cs` | `UWUVCI AIO WPF/Classes/N64FrameLayoutPatcher.cs` | Pure byte manipulation for N64 frame layouts. |
| `Classes/Dol.cs` | `UWUVCI AIO WPF/Classes/Dol.cs` | DOL patching/entry-point logic (uses `Logger`). |
| `Models/DolSection.cs` | `UWUVCI AIO WPF/Models/DolSection.cs` | DOL header section reader. |
| `Models/GctCode.cs` | `UWUVCI AIO WPF/Models/GctCode.cs` | GCT/TXT cheat-code parsing (uses `Logger`). |
| `Models/TutorialContent.cs` | `UWUVCI AIO WPF/Models/TutorialContent.cs` | Tutorial pages, links, and quiz questions. |
| `Models/TutorialSession.cs` | `UWUVCI AIO WPF/Models/TutorialSession.cs` | Tutorial navigation and quiz state machine. |
| `Models/JsonAppSettings.cs` | `UWUVCI AIO WPF/Models/JsonAppSettings.cs` | Settings model (Newtonsoft.Json contract). |
| `Helpers/Logger.cs` | `UWUVCI AIO WPF/Helpers/Logger.cs` | Cross-platform file logger (uses `LocalApplicationData`). |

Only dependency: `Newtonsoft.Json` 13.0.3 (already used by the legacy tree). `Logger` maps `Environment.SpecialFolder.LocalApplicationData` correctly on modern .NET, so it is portable without source changes.

`InternalsVisibleTo("UWUVCI.RegressionTests.Core")` was added (`Properties/AssemblyInfo.cs`) because the legacy tests lived in the same assembly as the WPF app, while the new tests reference a separate DLL.

### `Tests.Core` (new project)

`UWUVCI.RegressionTests.Core` — a standalone .NET 10 console runner containing the portable subset of the legacy `Tests/Program.cs` regression checks. It runs the testable algorithms directly against `UWUVCI.Core`.

Portable (12 checks): N64 widescreen/dark-filter combinations (4), N64 malformed-layout rejection, quiz randomization/failure/back/pass/retry/settings (7), plus the JSON settings round-trip. All pass: **12 passed, 0 failed** in both Debug and Release.

### Not migrated (deferred, out of M0 scope)

- `TestNdsJson` and `TestBundledFaq` — depend on `MainViewModel`/`Injection` (WPF + process orchestration) and the bundled `Readme.txt`, so they remain Windows-only until the M3 extraction or the M5 UI work.
- `KeyFile` / `TKeys` — depend on the external `GameBaseClassLibrary.dll` binary. Out of the core extract.
- The WPF application itself (`UWUVCI AIO WPF`) — untouched; still Windows-only `.NET Framework 4.8`.

## Verification evidence

- `dotnet build UWUVCI.Core/UWUVCI.Core.csproj` — success, 0 warnings, 0 errors.
- `dotnet run --project Tests.Core/UWUVCI.RegressionTests.Core.csproj` — 12 passed, 0 failed (Debug).
- `dotnet build Tests.Core/UWUVCI.RegressionTests.Core.csproj -c Release` — success, 0 warnings, 0 errors; running the produced DLL yields 12 passed, 0 failed.

## Open items (deferred, not silently dropped)

1. **Windows known-good end-to-end fixtures** — the original M0 requirement to capture real injection output hashes on the current Windows build remains open. It needs a Windows environment (or a VM) to complete, and is the authoritative parity baseline for M4.
2. **Inventory reconciliation** — the `ToolCheck.ToolNames` vs. unmanifested-occurrence merge (`NUSPacker.jar`, `MArchiveBatchTool.exe`, `ucrtbase.dll`) is not yet done.
3. **Archive inspection** — `gba1.zip`, `gba2.zip`, `BASE.zip`, `DSLayoutScreens.zip` member inventories remain unresolved (as already flagged in AUD-TOO-0001).
4. **Reachability cleanup** — the `- Kopieren` duplicate sources and `Zesty_GC`/NUSPacker code-path analysis is still pending.
5. **`INotifyPropertyChanged`/`BaseModel`** — not extracted; it is UI-layer state and belongs to the Application/UI work in M3/M5, not Core.

## Relationship to plan

This is the M0 deliverable under the accelerated path. It produces the compiling+tested core that M2 (modern .NET, now partially satisfied for the portable subset) and M3 (full Core/Application extraction) build upon. The full M0 inventory/archive/fixture work remains tracked as open items and should be folded into M0's remaining backlog rather than treated as complete.
