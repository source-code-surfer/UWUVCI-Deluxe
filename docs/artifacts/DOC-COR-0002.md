# DOC-COR-0002: M3 Completion and M4 Prerequisites

**Artifact ID:** DOC-COR-0002
**Owner:** UWUVCI maintainers
**Status:** Active
**Date:** 2026-12-05
**Supersedes:** None

## Purpose

Record that M3's export criterion is met (`Core` and `Application` reference no UI/Windows namespace), summarize what was extracted, and list the two planned `M4` prerequisites that were deliberately left out of M3.

## M3 exit criterion verdict

- **Core + Application reference no UI framework or Windows-only namespace** — ✅ **Met.** Verified: 0 matches for `System.Windows`, `System.Drawing`, `PresentationFramework`, `ProcessStartInfo`, `MessageBox` across `UWUVCI.Core` and `UWUVCI.Application`.
- **Port contracts frozen enough for M4** — ✅ **Met.** 14 contracts in `UWUVCI.Application/Ports`: `IFileSystem`, `IToolRunner`, `IDialogService`, `IDownloader`, `IClock`, `IEnvironment`, `ISettingsProvider`, `IDecryptRunner`, `IProgressReporter`, `IPackageRunner`, `IDownloadProvider`, `IArchive`, `IJsonConfigStore`, `IInjectionConfigReader`.

## Extracted Application operations (20)

`InjectionOperations` (17): `ExtractBase`, `Clean`, `Loadiine`, `Packing`, `Download`, `RunTool`, `InjectRom`, `RPXCompOrDecomp`, `NDS`, `GBA`, `MSX`, `CopyBase`, `ApplyCustomSettings`, `ApplyIniSettings`, `TG16`, `NESSNES`.

`FileSystemOperations` (3): `DeleteDirectory`, `CopyDirectory`, and the recursive-dir traversal helper.

These are the port-only, CI-green seams that M4 builds against.

## Deliberately not extracted (M4 prerequisite)

`InjectionService.WII` and `InjectionService.GC` remain in the WPF shell. Reason: both require **interactive stdin** tool execution (`wii-vmc.exe`, classic-controller/tic patchers write lines with staged `Thread.Sleep`), plus WPF `XmlDocument` edits and `DeflickerDitheringRemover`/`GctPatch`. The current `IToolRunner` is non-interactive, so a correct extraction needs:

1. `IInteractiveToolRunner` (stdin writes + staged wait support), and
2. ports for XML-edit and DOL `Deflicker`/`GctPatch` helpers.

These are added in M4 once the per-tool contracts from the M0 invocation capture and the native/replacement decisions are known, not speculatively now.

## Next milestone

M4 (tool adapters and portability). The M3 seam is proven and green; M4 uses it to implement `IToolRunner`/`IDownloader`/`IArchive` on Windows, Linux, and macOS, and to resolve the blocked tool manifest entries.
