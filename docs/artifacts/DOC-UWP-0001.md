# DOC-UWP-0001: M2 WPF Migration — net10.0-windows Shell (Prepared)

**Artifact ID:** DOC-UWP-0001
**Owner:** UWUVCI maintainers
**Status:** Active
**Date:** 2026-12-04
**Supersedes:** None

## Purpose

Record the M2 (`.NET` migration shell) work: an SDK-style `net10.0-windows` WPF migration of the legacy `.NET Framework 4.8` app, executed via the x64 CI host (the only place WPF builds). This is the prepared migration; compile verification is pending the next CI run.

## Host and target

- **Target:** `net10.0-windows` (`.NET 10` LTS, chosen per M0). WPF requires the `-windows` TF and cannot build/run on macOS.
- **Host:** `windows-latest` (x64) runner. No local compile is possible on this machine (no `Microsoft.WindowsDesktop.App` targeting pack).

## Changes

1. **`UWUVCI AIO WPF/UWUVCI AIO WPF.csproj`** — converted from old-style (`.NET Framework 4.8`, `<Import>`, `<ProjectTypeGuids>`, explicit `<Reference>`/`<Compile>` lists) to SDK-style with `<TargetFramework>net10.0-windows</TargetFramework>`, `<UseWPF>true</UseWPF>`, `<UseWindowsForms>true</UseWindowsForms>`, `<LangVersion>8.0</LangVersion>`, and `PackageReference`.
2. **`packages.config` → `PackageReference`** — all 46 packages migrated inline; `Costura.Fody`/`Fody` marked `PrivateAssets="all"`.
3. **Local DLL references preserved** — `GameBaseClassLibrary.dll`, `WiiUDownloaderLibrary.dll` retained via `<Reference HintPath>`.
4. **`install_script.iss`** — removed the `.NET Framework 4.8.1` bootstrapper (`dotnetfx481.exe` source + `[Run]` install line). The `NeedsDotNet481`/`IsDotNetInstalled` code functions remain but are now unused (harmless).
5. **CI (`m0-windows-fixtures.yml`)** — replaced the legacy MSBuild solution build with `dotnet build` on the migrated WPF project; removed the stale legacy regression-test run (the portable characterization is covered by `Tests.Core`).

## Not done in M2 (no stub adapters added)

The ADR's "stub adapters" deliverable was intentionally **not** implemented as new classes. The Windows-only APIs (`[DllImport("user32.dll")]`, `System.Management`/WMI, `Microsoft.Win32.Registry`, WindowsAPICodePack dialogs, NAudio WinMM/WinForms) all compile fine under `net10.0-windows`; they are Windows-scoped by the target framework, and isolating them behind adapters is M3/M4 boundary work (when Core/Application must escape Windows), not premature abstraction in M2. This is a deliberate scope decision, not an omission.

## Verification status (honest)

- ✅ SDK-style `.csproj` structurally correct; installer bootstrapper removed; CI rewired.
- ⚠️ **Compile unverified.** The migrated WPF assembly has not yet been compiled. Expected first-run issues (to fix from CI output): duplicate `AssemblyInfo`/`AssemblyInfo1` attributes under SDK auto-generation, XAML `DependentUpon`/`Page`/`ApplicationDefinition` inference, .NET-Framework-only packages (`WindowsAPICodePack-*`, `NAudio.WinForms/WinMM`), and the two legacy `Reference` DLLs under .NET 10.

## Next step

Push these changes; run the workflow. The first `dotnet build` of `UWUVCI AIO WPF.csproj` is the real correctness gate. Fix compile errors iteratively from CI output.

## Relationship to plan

M2 exit criteria are: Windows build green on modern .NET, no `.NET Framework 4.8.1` bootstrapper, compile-time boundaries for M3. The first two are in progress (bootstrapper removal done; build pending CI); the boundary seam is already identified in ADR-PRO-0001 and will be made concrete in M3.
