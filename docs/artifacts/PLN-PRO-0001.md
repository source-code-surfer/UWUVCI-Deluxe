# PLN-PRO-0001: Cross-Platform Development Roadmap

**Artifact ID:** PLN-PRO-0001
**Owner:** UWUVCI maintainers
**Status:** Draft
**Date:** 2026-12-04
**Supersedes:** None

## Purpose

This plan sequences the work decided in [ADR-PRO-0001](ADR-PRO-0001.md) and gated by [AUD-PRO-0001](AUD-PRO-0001.md) and [AUD-TOO-0001](AUD-TOO-0001.md). It is a development roadmap, not a decision or support claim. Platform support may be claimed per workflow only after the applicable validation gates pass.

The roadmap is organized as milestones and workstreams, not dates. Each milestone has an entry condition, exit criteria, and a definition of done. Ordering reduces risk: prove behavior before restructuring, restructure before migrating, migrate before qualifying platforms, and qualify Linux before macOS.

## Guiding principles

1. **Prove before move.** Characterization tests pin current output before any extraction or migration changes it.
2. **Extract before migrate.** Separate portable behavior from platform coupling inside the shrinking WPF shell first; do not migrate tangled code.
3. **Front-load supply-chain integrity.** Replace the mutable tool acquisition path early, before more wrappers depend on it.
4. **One architecture, per-workflow support.** Keep the Core/Application/Adapter boundary from ADR-PRO-0001; never claim a workflow is supported without its parity fixture passing.
5. **Linux first, then macOS.** Linux exposes case sensitivity and native-tool issues with fewer unresolved packaging constraints.
6. **Native code only when evidenced.** C++ or Rust components require a documented need and a narrow interop boundary.

## Milestone map

```mermaid
flowchart TB
    M0[M0 Baseline and characterization]
    M1[M1 Tool supply chain]
    M2[M2 .NET migration shell]
    M3[M3 Core and Application extraction]
    M4[M4 Tool adapters and portability]
    M5[M5 Cross-platform UI]
    M6[M6 Linux qualification]
    M7[M7 macOS qualification]

    M0 --> M1
    M0 --> M2
    M1 --> M4
    M2 --> M3
    M3 --> M4
    M4 --> M5
    M4 --> M6
    M5 --> M6
    M6 --> M7
```

Milestones M1 and M2 run in parallel after the baseline exists. M4 consumes M1, M2, and M3. M6 and M7 re-run the same fixtures and adapter contracts on their respective target hosts.

---

## M0 — Baseline and characterization

**Entry:** current `master` builds on Windows (.NET Framework 4.8) and known-good fixtures are capturable.

Capture reference states before changing structure or runtime. This milestone de-risks every later conversion.

### Deliverables and definition of done

- **Inventory reconciliation.** Merge the `ToolCheck.ToolNames` manifest with the unmanifested occurrences flagged in AUD-TOO-0001 (`NUSPacker.jar`, `MArchiveBatchTool.exe`, `ucrtbase.dll`). Produce a single machine-readable inventory with logical ID, filename, purpose, and owning workflow. Reconcile filename-case variants across manifest and call sites.
- **Archive inspection.** Inspect the GBA archives (`gba1.zip`, `gba2.zip`), `BASE.zip`, and `DSLayoutScreens.zip`; record exact members, purposes, licenses, and SHA-256/hashes. Ship this as the archive-member inventory that AUD-TOO-0001 leaves unresolved.
- **Characterization fixtures.** Capture, for each console workflow, a representative "known-good" input and the expected output artifacts and hashes on the current Windows build. Record invocation arguments, working directory, environment, standard streams, and exit behavior for every external tool call in `Injection.cs`.
- **Reachability cleanup.** Confirm which `- Kopieren` duplicate sources, `Zesty_GC`, and NUSPacker code paths are live. Document reachability; remove dead code only in a follow-up PR that has the characterization suite as a safety net.

### Exit criteria

- One checked-in inventory file covers every external artifact and archive member with provenance status (resolved or explicit unknown).
- Characterization fixtures run green on the current Windows build and are wired into CI.
- Invocation harness exists for capturing tool contracts before and after replacement.

---

## M1 — Tool supply chain

**Entry:** M0 inventory reconciliation is complete.

Replace the post-install mutable acquisition path with a versioned, pinned manifest before any cross-platform work builds on it. This is the highest-risk finding in AUD-TOO-0001 and blocks trustworthy packaging and portability.

### Deliverables and definition of done

- **Manifest schema.** Define a checked-in versioned manifest (logical ID, exact version, platform, architecture, canonical upstream, immutable URL, license ID plus evidence, SHA-256 or stronger digest, optional signature, archive-member list, and invocation-contract version).
- **Acquisition adapter.** Introduce a `ToolSource` port that resolves tools from the manifest only. Reject artifacts and origins absent from the manifest.
- **Integrity.** Replace the same-mirror MD5 sidecar check with manifest digests and, where available, publisher signatures. Remove the mutable Azure/mirror fallback and `master`-branch URLs.
- **Probe removal.** Remove or replace the `gba2.zip` speed-probe that downloads a full mutable archive into memory.
- **Legal ledger.** Record authoritative license and redistribution evidence for every shipped/downloaded artifact; unresolved terms block distribution.

### Exit criteria

- Runtime repair accepts only pinned manifest entries from approved origins.
- No code path downloads from an unpinned URL or same-source checksum for integrity.
- Manifest and legal ledger are in CI; a missing or mismatched digest fails the build.

---

## M2 — .NET migration shell

**Entry:** M0 baseline fixtures are green.

Move the current code to a supported modern cross-platform .NET target without yet forcing the Core/Application split. This removes the .NET Framework 4.8 constraint and the bootstrapper/install preview that depends on it.

### Deliverables and definition of done

- **Target selection.** Document the chosen modern .NET target and its supported OS/arch matrix.
- **Project migration.** Migrate `.csproj` script/SDK to the chosen target; update `packages.config`/PackageReference and third-party references where a cross-platform-compatible equivalent or version exists.
- **Windows regression.** Keep the Windows build green against the M0 characterization suite; treat output-hash drift as a bug to explain or fix.
- **Stub adapters.** Where a Windows-only API is called but not yet extracted, isolate it behind a minimal adapter so the code compiles while the old behavior is preserved.
- **Windows packaging.** Maintain a working Windows installer path (retire `.NET Framework 4.8.1` bootstrapping) without claiming Linux/macOS support from it.

### Exit criteria

- Windows build runs on the modern .NET target and passes characterization fixtures.
- No `.NET Framework 4.8` bootstrapper dependency remains in the Windows packaging path.
- Compile-time boundaries identify remaining platform-specific code for M3.

---

## M3 — Core and Application extraction

**Entry:** M2 modern .NET build is green on Windows.

Apply the ADR-PRO-0001 boundaries to the migrated code. Move deterministic domain behavior into Core and use-case orchestration into Application, keeping platform and tool access behind ports.

### Deliverables and definition of done

- **Core.** Deterministic models and algorithms (binary inspection, patching, format conversion implemented in managed code, injection planning). No UI, process, platform-detection, or OS-specific references.
- **Application.** Use cases, progress, cancellation, validation, error results. Depends only on Core and ports for files, tools, dialogs, downloads, clocks, and environment.
- **Ports.** Define the explicit interfaces (`IFileSystem`, `IToolRunner`, `IDialogService`, `IDownloader`, `IClock`, `IEnvironment`) named in AUD-TOO-0001's adapters.
- **Decomposition.** Split `Injection.cs` and `MainViewModel.cs` along the identified seams (algorithm vs. orchestration vs. WPF/Windows interop).
- **Tests.** Unit-test Core algorithms directly; test Application use cases against in-memory port fakes.

### Exit criteria

- Core and Application projects reference no UI framework or Windows-only namespace.
- Characterization fixtures still pass when run through the extracted Application + current Windows adapters.
- Port contracts are frozen enough for M4 to implement against.

---

## M4 — Tool adapters and portability

**Entry:** M1 manifest, M3 ports, and characterization fixtures are in place.

Implement the tool adapters and drive the external-tool portability work. This is where "other tools need to be ported" gets scheduled against concrete evidence, not filenames.

### Workstream A — Porting and replacement (highest value first)

| Tool / dependency | Owning workflows | Porting path | Gate |
|---|---|---|---|
| `N64Converter.exe` | N64 | Bind Java `n64RomConverter` to audited source; prove output parity | Word-for-byte/semantic parity fixture |
| `psb.exe` | GBA/GB/GBC | Bind to source-available `inject_gba_C`; resolve provenance/license/build | Build on target + parity fixture |
| `png2tga.exe` / `tga2png.exe` / `jpg2tga.exe` / `bmp2tga.exe` / `tga_verify.exe` | Shared image | Select native-capable replacements (e.g. managed or ImageMagick/other audited), compare bytes/semantics | Accepted-output parity |
| `sox.exe` | Shared audio | Native SoX or managed audio conversion; prove accepted output | Accepted-output parity |
| `wit.exe` | Wii/GameCube | Use upstream native WIT packages; adapt commands + working directory | Target-host parity |
| `wstrt.exe` | Wii | Upstream Linux/Intel-macOS packages; adapt + verify | Target-host parity |
| Legacy NKit (`ConvertToISO.exe`, `ConvertToNKit.exe`, `NKit.dll`) | Wii/GameCube | Replace with current NKit, adapting command/output; legacy format limits recorded | Target-host parity |
| `INICreator.exe` / `NintendontConfig.exe` | Config/console setup | Capture generated-format contract; reimplement managed or bind native | Format-equivalence test |
| `nfs2iso2nfs.exe` | **Wii/GameCube WUP (blocker)** | Source-build on target or implement managed replacement; upstream native release unproven | Target-host build + parity |
| `wii-vmc.exe` | Wii | Source-build on target or managed replacement; resolve packaging | Build + parity |
| `wglp.exe` | Wii/GameCube | Source/license/native route unresolved; source-build or replacement | Build + parity |
| `GetExtTypePatcher.exe` / `c2w_patcher.exe` | Wii | Resolve source/license; source-build or managed | Build + parity |
| `RetroInject.exe` / `wiiurpxtool.exe` / `ChangeAspectRatio.exe` | **NES/SNES (blocker)** | Resolve source/license or replace end-to-end | Source/replacement + parity |
| `BuildPcePkg.exe` / `BuildTurboCdPcePkg.exe` | **TurboGrafx (blocker)** | Resolve source/license or replace end-to-end | Source/replacement + parity |
| `MArchiveBatchTool.exe` / `ucrtbase.dll` | GBA archive members | Inspect members; bind to source or replace archive extraction | Member inventory + parity |
| `CNUS_Packer` / `NUSPacker.jar` | Shared packaging | Resolve license/runtime; package on modern .NET; NUSPacker inactive unless reachability changes | Package parity |
| `FreeImage.dll` + Cygwin DLLs | Legacy runtime | Eliminate via native/replacement tooling; do not carry Windows runtime | No residual Cygwin/Win runtime |

Note: the term "port" here means either porting the external tool to a native target build, replacing it with an audited native equivalent, or reimplementing its behavior in managed code. The choice per artifact is a separate, evidence-backed decision recorded per artifact (a `PLN-TOO-*` or `AUD-TOO-*` follow-up), not assumed from filenames.

### Workstream B — Adapter implementation

- Implement `IToolRunner` per platform (Windows, Linux, macOS) with command mapping, environment, working directory, exit-code, and stream capture conforming to the manifests.
- Implement file-system and path adapters; fix all case-sensitivity mismatches found in M0.
- Implement download/clock/environment adapters against the M1 manifest.

### Exit criteria

- Every external tool has an explicit disposition: native build, replacement, managed reimplementation, or open blocker with a ticket.
- Mandatory blocker tools (`nfs2iso2nfs`, NES/SNES, TurboGrafx) have a known source/replacement path before Linux can be declared.
- Adapter contract fixtures record arguments, env, cwd, inputs, outputs, streams, and exit behavior for each tool.

---

## M5 — Cross-platform UI

**Entry:** Application use cases are stable behind ports (M3) and a representative flow can be exercised.

Select and implement the cross-platform UI. Framework choice is a separate decision record; Avalonia is a candidate, not a committed choice.

### Deliverables and definition of done

- **UI evaluation.** Evaluate candidates against a representative user flow, packaging needs, accessibility, project health, and verified platform behavior. Record the choice as an `ADR-UIX-*`.
- **UI implementation.** Rebind Application use cases to the new UI without moving injection algorithms or external-tool calls into view code.
- **Parity.** Achieve feature parity for the primary workflows; retire the WPF shell and Windows-specific dialogs.
- **No leakage.** Static analysis/CI guard: no UI project references external tool invocation or platform APIs.

### Exit criteria

- New UI drives the same Application use cases on Windows with characterization fixtures green.
- The chosen UI framework has an accepted ADR.
- WPF is no longer required to run the application.

---

## M6 — Linux qualification

**Entry:** M4 adapters exist and M5 UI runs on Linux (or a representative CLI/headless path is exercised before UI parity).

Run the full validation gate set on Linux. Linux is the first complete native target.

### Deliverables and definition of done

- **Workflow gates.** NDS and MSX first (no external host subprocess); then N64; then shared media/packaging; then Wii/GameCube once NFS conversion is resolved; then GBA; then NES/SNES/TurboGrafx when unblocked.
- **Parity.** Run every advertised workflow through target-host fixtures: one valid input and one expected failure each.
- **Filesystem.** Run from a case-sensitive filesystem and paths with spaces/non-ASCII; fix remaining case/path assumptions.
- **Packaging.** Install, launch, repair tools, run workflows, and uninstall via the native Linux package without Wine/VM/helper handoff.
- **Architecture.** Qualify the advertised processor architecture(s).

### Exit criteria

- All applicable gates pass on Linux for the workflows claimed. Support is claimed **per workflow**, never as a blanket platform statement.

---

## M7 — macOS qualification

**Entry:** Linux qualification fixtures are green and the same adapter contracts are implemented for macOS.

Reuse M6 fixtures and gates on macOS, adding signing/notarization and architecture coverage.

### Deliverables and definition of done

- **Architecture.** Qualify Intel and Apple Silicon separately; Intel results do not imply Apple Silicon.
- **Tool coverage.** Resolve Apple Silicon-native status for each tool; WIT/`wstrt`/current NKit have candidates but must be verified locally.
- **Packaging.** Signed/notarized native macOS package; install, launch, repair, run, uninstall without Wine/VM/helper.
- **Parity.** Same fixtures as Linux; add macOS-specific accepted-output checks where formats differ.

### Exit criteria

- All applicable gates pass on the advertised macOS architectures for the workflows claimed.

---

## Cross-cutting workstreams

These run alongside milestones and are pulled into relevant exit criteria.

- **CI inventory and gate suite.** Archive-member inventory, manifest digests, adapter contracts, and parity fixtures run in CI. A missing/mismatched digest or an unmanifested artifact fails.
- **Legal and provenance ledger.** Every artifact has license/redistribution evidence before it ships; unknown terms block distribution.
- **Case-sensitivity hardening.** Adopt case-sensitive-fixture coverage early and keep it in CI, not as a late one-off.
- **Roadmap maintenance.** As blockers resolve or scope changes, update this plan and record per-tool decisions as `PLN-TOO-*` / `ADR-*` artifacts rather than mutating the accepted ADR.

## Dependencies and critical path

The critical path is `M0 -> M1 -> M3 -> M4 -> M6 -> M7`, with M2 as a parallel pre-condition for M3 and M5 parallel to M4 (consuming M3 contracts). Nothing downstream can promise full platform support until M4 resolves the mandatory blockers.

- **Blocker (Wii/GameCube WUP):** `nfs2iso2nfs` — source-build or managed replacement required.
- **Blocker (NES/SNES):** `RetroInject`, `wiiurpxtool`, `ChangeAspectRatio` — source/replacement required.
- **Blocker (TurboGrafx):** `BuildPcePkg`, `BuildTurboCdPcePkg` — source/replacement required.
- **Gate (GBA):** archive-member provenance and `psb.exe`/MArchive binding.
- **Gate (shared):** media conversion, packaging, and acquisition integrity.

## Non-goals

- This roadmap does not commit to dates, staffing, or release promises.
- It does not select the final UI framework (a separate ADR does).
- It does not claim any platform is supported today; support is earned per workflow via the gates.
- It does not mandate C++/Rust by default; native code is allowed only where evidenced.

## Revision plan

This document is `Draft` until the roadmap is accepted by maintainers. Status changes to `Active` on acceptance. Scheduling or scope changes requiring a new decision record supersede the relevant section; the accepted ADR-PRO-0001 boundaries and audit gate remain intact.
