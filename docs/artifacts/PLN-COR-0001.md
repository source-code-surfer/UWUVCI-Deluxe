# PLN-COR-0001: M3 Core/Application Extraction Plan

**Artifact ID:** PLN-COR-0001
**Owner:** UWUVCI maintainers
**Status:** Active
**Date:** 2026-12-04
**Supersedes:** None

## Purpose

This is the dependency-first map produced for M3. It classifies the members of `Injection.cs` (2615 lines) and `MainViewModel.cs` (3308 lines) into the ADR's three layers — Core, Application, and Platform-adapter — and sequences their extraction. It does **not** yet move code; it is the plan that the migration executes against.

## Method

Static method inventory + dependency classification. No WPF/Windows reference in Core is permitted; Application may reference Core and ports but not WPF/Windows; platform-specific code stays behind adapters or in the WPF shell during migration.

## Layer definitions (from ADR-PRO-0001)

- **Core** — deterministic models/algorithms, no UI/process/platform/OS references.
- **Application** — use cases, progress, cancellation, validation, error results; depends on Core + ports.
- **Platform adapter** — `IFileSystem`, `IToolRunner`, `IDialogService`, `IDownloader`, `IClock`, `IEnvironment` implementations.

---

## Injection.cs classification

| Member | Layer | Reason |
|---|---|---|
| `fiind(byte[], byte[], int)` | **Core** | Pure byte search; no platform. |
| `PokePatch(string)` | **Core** (after `IFileSystem`) | Byte patch logic; wraps file I/O in a port. |
| `FormatBytes(long)` | **Core** | Pure. |
| `ByteArrayToString(byte[])` | **Core** | Pure. |
| `ToHex(this string)` | **Core** | Pure extension. |
| `ReadFileFromBin(byte[], string)` | **Application** (via `IFileSystem`) | Output path writes. |
| `DeleteDirectory`, `DirectoryCopy` | **Application** (via `IFileSystem`) | Filesystem orchestration. |
| `ExtractBase`, `CopyBase`, `GetRomNameFromZip`, `RecompressRom`, `ReplaceRomWithInjected` | **Application** (via `IFileSystem`) | Archive/file orchestration. |
| `Packing`, `Download`, `Loadiine` | **Application** (via `IFileSystem` + `IDownloader`) | Use-case orchestration. |
| `Inject`, `RunSpecificInjection`, per-console `WII`/`GC`/`N64`/`NDS`/`GBA`/`NES`+`SNES`/`TG16`/`MSX` | **Application** | Use-case orchestration; must call `IToolRunner`, `IFileSystem`, `IDialogService`. |
| `RunProcess` | **Application** via **`IToolRunner`** | Process -> adapter. |
| `Images`, `PrepareImageDirectory`, `HandleImage`, `HandleDrcImage`, `ConvertTvImageToDrc`, `VerifyAndInjectImages`, `MoveProcessedImages`, `CopyAndConvertImage`, `RemoveHeader` | **Core** (image conversion algorithms) + **Application** (file orchestration) | Split pure conversion from I/O. |
| `PatchDol`, `GctPatch`, `WiiForwarder`, `SharedWitAndNFS2ISO2NFS`, `WiiHomebrew`, `Zesty_GC` | **Application** | Orchestration + tool calls. |
| `SendKey`, `tick`, `timer_Tick` | **Platform/UI** | WPF `DispatcherTimer`/`user32`/`Keys`; stays in WPF or behind `IDialogService`/adapter. |
| `IsNativeWindows` | **Platform** | `MacLinuxHelper` platform detection; use `IEnvironment`. |
| static fields `tempPath`/`baseRomPath`/`imgPath`/`toolsPath` | **Application config** | Injected via `IEnvironment`/`IFileSystem`. |
| `gameCode`/`mvvm` statics | **Application state** | Should become instance state or injected context. |

## MainViewModel.cs classification (high-level)

`MainViewModel` is ~70% **WPF/UI + orchestration glue** and ~30% extractable **Application/Core logic**. This confirms it must be decomposed, not moved wholesale.

- **Extractable to Core (pure):** `GetDeterministicHashCode`, `GetMd5Hash` (2), `ConvertByteArrayToHexString`, `ByteArrayToString`, `getCodeOfNumbers`, `getInternalWIIGCNName` (pure string/naming), `CheckTime` (pure DateTime policy).
- **Extractable to Application (depends on Core + ports):** `UpdateTools`/`UpdateBases`/`DownloadBase`/`DownloadTool`/`getDownloadLink` (manifest/`IDownloader`/`IToolRunner`), `Pack`/`runInjectThread`/`Inject`, `CheckForInternetConnection` (+ no-internet messaging via `IDialogService`), `GetFilePath`/`ValidatePathsStillExist`/`EnsureDirectoryExists`, `RemoteFileExists`.
- **Stays in WPF shell (UI/adapters):** `OpenDialog`, `ShowMessage`, `ShowDownloadWaitDialog`, `ShowNoInternetConnectionMessage`, `setThing`/`setMW`/`setOwner` (Pages), image-getters with WPF image parsing (`getBootIMG*`), `PromptUserForFolderSelection`/`CommonOpenFileDialog`/`WindowsAPICodePack`, `ImportConfig`/`GetConsoleOfConfig` (BinaryFormatter — replace in M3), `PlaySound` (NAudio), `RestartIntoBypass`.
- **Must move behind `IDialogService`/`IEnvironment`:** `MessageBox.Show` call sites, `CommonOpenFileDialog`, folder pickers, `user32`/registry/WMI access, WPF `MessageBox = System.Windows.MessageBox`.

## Extraction sequence

1. **Freeze ports** (`IFileSystem`, `IToolRunner`, `IDialogService`, `IDownloader`, `IClock`, `IEnvironment`) — see `DOC-UWP-0002`.
2. **Move pure Core utilities** first (zero-risk): `fiind`, `FormatBytes`, `ByteArrayToString`, `ToHex`, `GetMd5Hash`, `ConvertByteArrayToHexString`, `getCodeOfNumbers`, `getInternalWIIGCNName`, `CheckTime`, `GetDeterministicHashCode`.
3. **Move Application file/archive orchestration** with `IFileSystem`/`IDownloader`: `DeleteDirectory`, `DirectoryCopy`, `ExtractBase`, `CopyBase`, archive helpers, `Download`/`Packing`/`Loadiine`.
4. **Introduce `IToolRunner`** at `RunProcess` boundary; wire per-console use cases to it.
5. **Decompose `Injection`/`MainViewModel`** remaining members incrementally, keeping the WPF build green after each step.

## Risks and notes

- `Inject.cs`'s `User32`/`DispatcherTimer`/`Forms.Keys` and `MainViewModel`'s WPF/WindowsAPICodePack/NAudio/`BinaryFormatter` are the highest-coupling points; they gate the "no WPF/Windows in Core" exit criterion.
- `BinaryFormatter` is both a security and a platform concern; replace during M3 (not just `NoWarn`).
- Local DLLs (`GameBaseClassLibrary.dll`, `WiiUDownloaderLibrary.dll`) are referenced across both files; they are platform-agnostic data types in some cases and cannot move to Core until their assemblies are migrated.
- This is a multi-session refactor; each step above is committed and green before the next.
