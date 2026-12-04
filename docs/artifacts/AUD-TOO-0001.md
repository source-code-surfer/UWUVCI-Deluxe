# AUD-TOO-0001: External-Tool and Runtime-Download Portability Audit

**Artifact ID:** AUD-TOO-0001  
**Owner:** UWUVCI maintainers  
**Status:** Active  
**Date:** 2026-12-04  
**Supersedes:** None

## Executive verdict

UWUVCI does not yet have verified end-to-end native support on macOS or Linux. Linux is the shorter qualification path. macOS remains plausible, but it needs more replacement or source-build work and separate Apple Silicon validation.

The main constraint is not WPF. It is the external-tool chain downloaded after installation. WIT and `wstrt` have upstream native packages. Current NKit also has native packages, but it is not a drop-in replacement for the legacy commands. Mandatory `nfs2iso2nfs` remains unresolved. The NES/SNES and TurboGrafx builders are major blockers. NDS and MSX launch no active external host subprocess and therefore have the clearest migration path.

No tool or candidate replacement was executed on macOS or Linux for this audit. A native package, public source, or third-party build report is evidence for a candidate, not proof of UWUVCI support.

## Scope and method

This audit fulfills the external-tool gate required by `docs/artifacts/ADR-PRO-0001.md:55-68`. It covers:

* every active entry in `ToolCheck.ToolNames` at `UWUVCI AIO WPF/Classes/ToolCheck.cs:15-63`;
* the archive-produced `MArchiveBatchTool.exe` and `ucrtbase.dll` at `UWUVCI AIO WPF/Classes/ToolCheck.cs:137-159`;
* the separately referenced `NUSPacker.jar`;
* host executables, libraries and runtimes, archives, target-console payloads and data, installer prerequisites, runtime-only downloads, and the historical native helper;
* every console workflow exposed by the application.

The method was repository source review plus upstream and distribution-page review. The two research waves converged after code inventory, workflow tracing, endpoint checks, archive checks, upstream searches, and counter-searches. The Azure API could not be inspected. GBA archive central directories were not inspected. Exact licenses are not inferred where no authoritative evidence was found.

Repository references use `path:line`. External evidence is linked inline. The allowed disposition terms are:

* **Native verified upstream**: an upstream native package is published. It does not mean local execution or workflow parity was verified.
* **Source-build candidate**: source was found, but a supported native release and UWUVCI parity were not established.
* **Replacement candidate**: a different implementation may replace the current artifact, subject to parity and legal review.
* **Windows-only packaged**: the currently acquired package is Windows-oriented. This does not claim the underlying project can only run on Windows.
* **Unknown**: identity, provenance, source, license, platform support, archive membership, or current distribution remains unresolved.
* **Not host-executable**: data or a target-console payload that the desktop host does not execute.

Combinations retain both the known packaging state and the unresolved migration route.

## Acquisition architecture

`ToolCheck` expects `bin\Tools`, enumerates the manifest, and marks absent files for repair (`UWUVCI AIO WPF/Classes/ToolCheck.cs:13-15`, `UWUVCI AIO WPF/Classes/ToolCheck.cs:113-127`). Most payloads are not tracked in this repository or staged by the observed installer. They are acquired after installation, so an installer-only review is not a supply-chain review.

The repair path can accept a nonempty URL returned by an Azure service, then falls back to `https://github.com/Hotbrawl20/UWUVCI-Tools/raw/master/`, now associated with the mutable [NicoAICP/UWUVCI-Tools mirror](https://github.com/NicoAICP/UWUVCI-Tools). The fallback is declared at `UWUVCI AIO WPF/Classes/ToolCheck.cs:13-15`. Integrity checking downloads `<name>.md5` from that same mirror and compares it with the local file (`UWUVCI AIO WPF/Classes/ToolCheck.cs:77-110`). This detects mismatch against the mirror's sidecar. It does not independently authenticate a publisher because payload and digest share one mutable trust source.

`gba1.zip` and `gba2.zip` are special. Presence can trigger extraction when `MArchiveBatchTool.exe` or `ucrtbase.dll` is missing (`UWUVCI AIO WPF/Classes/ToolCheck.cs:137-159`). Archive members therefore escape the explicit manifest. Their exact members and independent provenance remain unknown.

The historical macOS/Linux path is a manual, out-of-process handoff. Failed steps are serialized to `tools.json`, and the user is told to run a separate console helper (`UWUVCI AIO WPF/Helpers/MacLinuxHelper.cs:16-22`, `UWUVCI AIO WPF/Helpers/MacLinuxHelper.cs:23-70`). No helper consumer is present in this repository. Current helper assets and architecture coverage were not established from the [historical releases](https://github.com/stuff-by-3-random-dudes/UWUVCI-AIO-WPF/releases). This is not proof of native application support.

## Occurrence inventory

### Host executables

| Artifact | Purpose or occurrence | macOS disposition | Linux disposition | Evidence and qualification work |
|---|---|---|---|---|
| `N64Converter.exe` | N64 ROM conversion | Windows-only packaged + Replacement candidate | Windows-only packaged + Replacement candidate | Manifest at `ToolCheck.cs:17`; Java [n64RomConverter](https://github.com/masl123/n64RomConverter) is a candidate. Bind exact behavior and compare outputs. |
| `png2tga.exe` | Shared image conversion | Windows-only packaged + Replacement candidate | Windows-only packaged + Replacement candidate | `ToolCheck.cs:18`; exact upstream and output behavior remain unresolved. |
| `psb.exe` | GBA injection processing | Windows-only packaged + Source-build candidate | Windows-only packaged + Source-build candidate | `ToolCheck.cs:19`; traces to source-available `inject_gba_C`, but exact binary provenance, build, license, and parity remain unknown. |
| `RetroInject.exe` | NES/SNES injection | Windows-only packaged + Unknown | Windows-only packaged + Unknown | `ToolCheck.cs:20`; no authoritative source, license, or native route established. Major blocker. |
| `tga_verify.exe` | Shared TGA validation | Windows-only packaged + Replacement candidate + Unknown | Windows-only packaged + Replacement candidate + Unknown | `ToolCheck.cs:21`; contract and replacement parity remain unresolved. |
| `wiiurpxtool.exe` | NES/SNES RPX processing | Windows-only packaged + Unknown | Windows-only packaged + Unknown | `ToolCheck.cs:22`; no established source, license, or native release. Major blocker. |
| `INICreator.exe` | Creates tool configuration | Windows-only packaged + Replacement candidate + Unknown | Windows-only packaged + Replacement candidate + Unknown | `ToolCheck.cs:23`; invocation and generated-format contract need capture. |
| `BuildPcePkg.exe` | TurboGrafx package creation | Windows-only packaged + Unknown | Windows-only packaged + Unknown | `ToolCheck.cs:26`; no established source, license, or native route. Major blocker. |
| `BuildTurboCdPcePkg.exe` | TurboGrafx CD package creation | Windows-only packaged + Unknown | Windows-only packaged + Unknown | `ToolCheck.cs:27`; filename casing must also be reconciled. Major blocker. |
| `nfs2iso2nfs.exe` | Mandatory Wii/GameCube WUP NFS conversion | Windows-only packaged + Source-build candidate | Windows-only packaged + Source-build candidate | `ToolCheck.cs:29`; [source](https://github.com/FIX94/nfs2iso2nfs) exists, but the [published v0.5.6 release](https://github.com/FIX94/nfs2iso2nfs/releases/tag/v0.5.6) did not establish supported native packages. Mandatory blocker. |
| `GetExtTypePatcher.exe` | Wii extension/type patching | Windows-only packaged + Unknown | Windows-only packaged + Unknown | `ToolCheck.cs:32`; exact source, license, and native route unresolved. |
| `wit.exe` | Wii/GameCube image and filesystem operations | Native verified upstream | Native verified upstream | `ToolCheck.cs:33`; official [WIT downloads](https://wit.wiimm.de/download.html) and [source](https://github.com/Wiimm/wiimms-iso-tools). UWUVCI commands and outputs still need local parity tests. |
| `wstrt.exe` | Wii image patching in Wiimm's SZS Toolset | Native verified upstream | Native verified upstream | `ToolCheck.cs:34`; upstream publishes Linux and Intel macOS packages. Apple Silicon-native packaging and UWUVCI parity remain unverified. |
| `NintendontConfig.exe` | Nintendont configuration generation | Windows-only packaged + Replacement candidate + Unknown | Windows-only packaged + Replacement candidate + Unknown | `ToolCheck.cs:38`; capture format behavior before replacement. |
| `tga2png.exe` | Shared image conversion | Windows-only packaged + Replacement candidate | Windows-only packaged + Replacement candidate | `ToolCheck.cs:40`; exact output parity is required. |
| `wii-vmc.exe` | Wii virtual memory-card handling | Windows-only packaged + Source-build candidate + Unknown | Windows-only packaged + Source-build candidate + Unknown | `ToolCheck.cs:42`; historical Linux-build evidence exists, but current source, license, packaging, and macOS route were not established. |
| `ConvertToISO.exe` | Legacy NKit conversion | Windows-only packaged + Replacement candidate | Windows-only packaged + Replacement candidate | `ToolCheck.cs:44`; current [NKit](https://github.com/Nanook/NKit) has native releases, including [v3.2.2](https://github.com/Nanook/NKit/releases/tag/v3.2.2), but is not command-compatible and does not write legacy Wii NKit formats. |
| `sox.exe` | Shared audio conversion | Windows-only packaged + Source-build candidate + Replacement candidate | Windows-only packaged + Source-build candidate + Replacement candidate | `ToolCheck.cs:48`; [SoX](https://sourceforge.net/projects/sox/) source exists. Exact native artifact choice and output parity remain unverified. |
| `jpg2tga.exe` | Shared image conversion | Windows-only packaged + Replacement candidate | Windows-only packaged + Replacement candidate | `ToolCheck.cs:49`; exact output parity is required. |
| `bmp2tga.exe` | Shared image conversion | Windows-only packaged + Replacement candidate | Windows-only packaged + Replacement candidate | `ToolCheck.cs:50`; exact output parity is required. |
| `ConvertToNKit.exe` | Legacy NKit conversion | Windows-only packaged + Replacement candidate | Windows-only packaged + Replacement candidate | `ToolCheck.cs:51`; current NKit is native-capable but not a drop-in. Legacy [NKitv1](https://github.com/Nanook/NKitv1) documents the older lineage. |
| `wglp.exe` | Wii/GameCube legacy processing | Windows-only packaged + Unknown | Windows-only packaged + Unknown | `ToolCheck.cs:52`; executable-only evidence, with no established source, license, or native route. |
| `ChangeAspectRatio.exe` | Optional NES/SNES aspect-ratio patching | Windows-only packaged + Unknown | Windows-only packaged + Unknown | `ToolCheck.cs:54`; no established source, license, or native route. |
| `c2w_patcher.exe` | Wii C2W patching | Windows-only packaged + Unknown | Windows-only packaged + Unknown | `ToolCheck.cs:59`; source, license, platform route, and active invocation contract remain unresolved. |
| `MArchiveBatchTool.exe` | GBA archive tool, extracted from an unmanifested ZIP member | Windows-only packaged + Replacement candidate + Unknown | Windows-only packaged + Replacement candidate + Unknown | Presence check at `ToolCheck.cs:137-143`; maintained [MArchive candidate](https://github.com/masible/marchive-batch-tool) reports Linux and non-notarized macOS use, but the archived binary is not bound to that source. |

### Libraries and runtimes

| Artifact | Role | macOS disposition | Linux disposition | Evidence and qualification work |
|---|---|---|---|---|
| `FreeImage.dll` | Native image library | Windows-only packaged + Replacement candidate | Windows-only packaged + Replacement candidate | Manifest at `ToolCheck.cs:25`; dependent executable ABI and image parity must be mapped. |
| `cygwin1.dll` | Cygwin runtime | Windows-only packaged | Windows-only packaged | `ToolCheck.cs:35`; Windows compatibility runtime, not a native Unix dependency. |
| `cygz.dll` | Cygwin compression runtime | Windows-only packaged | Windows-only packaged | `ToolCheck.cs:36`; replace with native tool builds rather than carry the Windows runtime. |
| `cyggcc_s-1.dll` | Cygwin compiler runtime | Windows-only packaged | Windows-only packaged | `ToolCheck.cs:37`; same qualification rule as above. |
| `NKit.dll` | Legacy NKit managed/runtime library | Windows-only packaged + Replacement candidate | Windows-only packaged + Replacement candidate | `ToolCheck.cs:45`; candidate replacement is current NKit, not a drop-in. |
| `SharpCompress.dll` | Managed archive dependency shipped with NKit tooling | Unknown | Unknown | `ToolCheck.cs:46`; exact version, license record, runtime target, and reason for separate download need a pinned manifest. |
| `NKit.dll.config` | Legacy runtime configuration | Windows-only packaged + Unknown | Windows-only packaged + Unknown | `ToolCheck.cs:47`; classify with the exact legacy NKit runtime after command capture. |
| `cygcrypto-1.1.dll` | Cygwin crypto runtime | Windows-only packaged | Windows-only packaged | `ToolCheck.cs:61`; use native builds or replacements rather than this Windows package. |
| `cygncursesw-10.dll` | Cygwin terminal runtime | Windows-only packaged | Windows-only packaged | `ToolCheck.cs:62`; use native builds or replacements rather than this Windows package. |
| `ucrtbase.dll` | Windows Universal CRT member extracted from a GBA archive | Windows-only packaged + Unknown | Windows-only packaged + Unknown | Unmanifested presence check at `ToolCheck.cs:137-143`; exact archive source, version, and redistribution basis unresolved. |
| `NUSPacker.jar` | Java packaging tool, inventoried outside `ToolNames`; no active invocation established | Source-build candidate + Unknown | Source-build candidate + Unknown | [NUSPacker source](https://github.com/ihaveamac/nuspacker) documents Java use. Repository occurrence is inventory-only in the active-path review, so runtime and workflow integration remain unknown. |
| CNUS_Packer | Shared in-process packaging library | Replacement candidate + Unknown | Replacement candidate + Unknown | [Repository](https://github.com/NicoAICP/CNUS_Packer) and a .NET Standard package indicate a candidate; no upstream macOS/Linux CLI release, local execution, or established source license was found. |

### Archives

| Artifact | Role | macOS disposition | Linux disposition | Evidence and qualification work |
|---|---|---|---|---|
| `BASE.zip` | Shared package template/archive | Not host-executable + Unknown | Not host-executable + Unknown | `ToolCheck.cs:39`; contents, provenance, and licenses must be inventoried. |
| `gba1.zip` | GBA tool archive | Not host-executable + Unknown | Not host-executable + Unknown | `ToolCheck.cs:57` and extraction at `ToolCheck.cs:137-159`; mutable mirror object. Members and independent provenance were not inspected. |
| `gba2.zip` | GBA tool archive | Not host-executable + Unknown | Not host-executable + Unknown | `ToolCheck.cs:58` and extraction at `ToolCheck.cs:137-159`; same unresolved conditions as `gba1.zip`. |
| `DSLayoutScreens.zip` | NDS layout data archive | Not host-executable | Not host-executable | `ToolCheck.cs:60`; treat members as data unless inspection finds executable content. |

### Target-console payloads and data

| Artifact | Classification | macOS disposition | Linux disposition | Evidence |
|---|---|---|---|---|
| `blank.ini` | Configuration template | Not host-executable | Not host-executable | `ToolCheck.cs:24`. |
| `goomba.gba` | Target-console GBA payload | Not host-executable + Unknown | Not host-executable + Unknown | `ToolCheck.cs:28`; provenance and redistribution terms remain unresolved. |
| `nintendont.dol` | Target-console payload | Not host-executable | Not host-executable | `ToolCheck.cs:30`. |
| `nintendont_force.dol` | Target-console payload | Not host-executable | Not host-executable | `ToolCheck.cs:31`. |
| `iconTex.tga` | Image data | Not host-executable | Not host-executable | `ToolCheck.cs:41`. |
| `bootTvTex.png` | Image data | Not host-executable | Not host-executable | `ToolCheck.cs:43`. |
| `font.otf` | Font data | Not host-executable | Not host-executable | `ToolCheck.cs:53`. |
| `font2.ttf` | Font data | Not host-executable | Not host-executable | `ToolCheck.cs:55`. |
| `forwarder.dol` | Target-console payload | Not host-executable + Unknown | Not host-executable + Unknown | `ToolCheck.cs:56`; provenance and redistribution terms remain unresolved. |

### Installer prerequisites and runtime-only download classes

| Item or class | Current behavior | macOS disposition | Linux disposition | Audit disposition |
|---|---|---|---|---|
| `.NET Framework 4.8.1` installer, `dotnetfx481.exe` | Staged and run by Inno Setup outside Wine (`install_script.iss:19-25`, `install_script.iss:52-64`) | Windows-only packaged + Replacement candidate | Windows-only packaged + Replacement candidate | Replace the application runtime with the modern cross-platform .NET target accepted by ADR-PRO-0001. The current installer is not native. |
| Wine with `winetricks dotnet48` | Installer text asks Wine users to provide it (`install_script.iss:130-135`) | Windows-only packaged | Windows-only packaged | Compatibility environment only. It does not qualify native support. |
| Tool repair payloads | Downloaded after installation from an unresolved Azure URL or mutable GitHub fallback | Unknown | Unknown | Pin artifact identity by version, platform, architecture, canonical upstream, and SHA-256 or stronger digest. Reject unlisted origins. |
| Tool MD5 sidecars | Downloaded from the same fallback mirror as payloads (`ToolCheck.cs:83-99`) | Unknown | Unknown | Consistency check only. Replace with independently maintained manifest digests and, where available, publisher signatures. |
| VCB base files, `bases.vcb*` | Eight console-base files can be refreshed at runtime (`MainViewModel.cs:1444-1469`) | Not host-executable + Unknown | Not host-executable + Unknown | Treat as versioned application data. Record origin, digest, schema, and console mapping. |
| Nintendont SD setup ZIP plus `boot.dol`, `meta.xml`, and `icon.png` | Downloads a Dropbox `Nintendont.zip`, extracts its console-side code files, and separately downloads mutable-branch Nintendont loader and metadata assets into the selected SD card (`UWUVCI AIO WPF/UI/Windows/DownloadWait - Kopieren.xaml.cs:292-343`) | Not host-executable + Unknown | Not host-executable + Unknown | Target-console payload, data, and metadata, not host tools. The cited path shows no pinned version, archive member manifest, digest, signature, or provenance check; inventory the ZIP and pin independently verified upstream artifacts. |
| Wii U title/base content and C2W title downloads | Downloads selected Wii U base-title content for all injection classes, decrypts it into the base store, and downloads two fixed title IDs for C2W processing (`UWUVCI AIO WPF/Classes/Injection.cs:1536-1577`; `UWUVCI AIO WPF/UI/Frames/InjectFrames/Configurations/WiiConfig.xaml.cs:454-509`) | Not host-executable + Unknown | Not host-executable + Unknown | Target-console content and encrypted/decrypted base data, not host tools. The cited paths show title IDs and keys driving acquisition but no downloaded-content hash, signature, version, or provenance verification; record expected title metadata and content hashes before qualification. |
| User-selected repository images, optional `game.ini`, and boot sound | Downloads selected icon and TV images, optional N64 `game.ini`, and optional `BootSound.btsnd` from mutable `UWUVCI-IMAGES/master` paths into `bin/repo` (`UWUVCI AIO WPF/Models/MainViewModel.cs:3034-3090`; `UWUVCI AIO WPF/Models/MainViewModel.cs:3136-3178`; `UWUVCI AIO WPF/UI/Windows/IMG_Message.xaml.cs:217-255`) | Not host-executable + Unknown | Not host-executable + Unknown | User-selected image, configuration, and audio data, not host tools. Existence checks and direct downloads are present, but the cited paths show no immutable revision, digest, signature, content validation, or independent provenance check. |
| `gba2.zip` download-speed probe | Downloads the complete mutable-mirror archive into memory solely to calculate transfer speed (`UWUVCI AIO WPF/Models/MainViewModel.cs:2326-2347`) | Not host-executable + Unknown | Not host-executable + Unknown | Network-probe data in this occurrence, not an executed host tool. The probe performs no hash, signature, provenance, member, or size-limit verification and duplicates acquisition of an otherwise tool-bearing archive. Replace it with a small, immutable, non-executable probe object or remove the probe. |
| Release and version metadata checks | Reads GitHub release tags through Octokit for user-triggered update checks and reads an integer version from the Azure `GetVersionNum` endpoint (`UWUVCI AIO WPF/Models/MainViewModel.cs:497-575`) | Not host-executable + Unknown | Not host-executable + Unknown | Remote metadata, not a host tool or release payload. The cited paths show no signed metadata, pinned schema, authenticated provenance beyond transport, or binding from reported version to a verified artifact; the Azure response remains inaccessible to this audit. |
| GBA archive-expanded members | Materialized only after runtime archive download and extraction (`ToolCheck.cs:137-159`) | Unknown | Unknown | Block release until exact member names, hashes, purposes, licenses, and platform classifications are recorded. |
| macOS/Linux helper assets | Historical release-side manual helper, not tracked here | Unknown | Unknown | Acquire and hash exact assets or retire the path. Do not treat helper messaging as support evidence. |

## Console workflow matrix

| Workflow | Host dependency position | macOS verdict | Linux verdict | Release gate |
|---|---|---|---|---|
| NDS | Active injection uses managed ZIP, JSON, and file operations. `DSLayoutScreens.zip` is data. No active host subprocess was found. | Not host-executable | Not host-executable | Extract managed core, inspect layout members, and pass case-sensitive path and output fixtures. |
| MSX | Active injection uses managed package and file manipulation. No active host subprocess was found. | Not host-executable | Not host-executable | Extract managed core and pass path and output fixtures. |
| N64 | Requires `N64Converter.exe`; Java replacement candidate exists. Shared image tools may also apply. | Windows-only packaged + Replacement candidate | Windows-only packaged + Replacement candidate | Capture command contract and compare generated packages against known-good fixtures. |
| GBA, GB, GBC | Requires `psb.exe`; optional MArchive path, Goomba target payload, and unknown ZIP members. | Windows-only packaged + Source-build candidate + Replacement candidate + Unknown | Windows-only packaged + Source-build candidate + Replacement candidate + Unknown | Inventory archives, bind binaries to source, resolve redistribution, and pass parity fixtures. |
| NES, SNES | Requires `wiiurpxtool.exe`, `RetroInject.exe`, and optionally `ChangeAspectRatio.exe`, plus shared media tools. | Windows-only packaged + Unknown | Windows-only packaged + Unknown | Blocked until source or replacements, invocation contracts, legal basis, and parity fixtures exist. |
| TurboGrafx | Requires `BuildPcePkg.exe` or `BuildTurboCdPcePkg.exe`. | Windows-only packaged + Unknown | Windows-only packaged + Unknown | Blocked until source or replacements and parity fixtures exist. |
| Wii | WIT and `wstrt` are native-capable. `nfs2iso2nfs` is mandatory. Legacy patchers and `wii-vmc` or `wglp` paths remain unresolved. | Native verified upstream + Source-build candidate + Windows-only packaged + Unknown | Native verified upstream + Source-build candidate + Windows-only packaged + Unknown | Prove NFS conversion first, then qualify each optional patch path separately. |
| GameCube | WIT and current NKit are candidates, but current NKit is not a drop-in. `nfs2iso2nfs` is mandatory. Nintendont files are console-side payloads. | Native verified upstream + Replacement candidate + Source-build candidate + Unknown | Native verified upstream + Replacement candidate + Source-build candidate + Unknown | Prove NFS conversion and legacy NKit replacement behavior before claiming support. |
| Shared packaging | CNUS_Packer is used in process; NUSPacker is inventoried but no active invocation was established. | Replacement candidate + Unknown | Replacement candidate + Unknown | Build on the selected modern .NET runtime, establish license and redistribution terms, and compare package outputs. |
| Shared media | SoX plus PNG, TGA, JPEG, BMP converters and verifier. | Source-build candidate + Replacement candidate + Unknown | Source-build candidate + Replacement candidate + Unknown | Select audited native implementations and compare bytes or accepted semantic output as appropriate. |

## macOS and Linux disposition

Linux should be qualified first. WIT and `wstrt` have upstream Linux packages, current NKit offers Linux packages, and MArchive has a maintained Linux candidate. Linux still cannot be called supported while mandatory `nfs2iso2nfs`, NES/SNES tools, TurboGrafx builders, GBA archive contents, packaging, and shared converters lack parity evidence.

macOS follows the same adapter contracts but has extra qualification work. WIT has upstream macOS distribution, `wstrt` has an Intel macOS package, and current NKit publishes Intel and Apple Silicon assets. Apple Silicon-native coverage is not established across the whole tool chain. Non-notarized third-party claims, source availability, and Intel packages must not be reported as verified Apple Silicon support.

Platform support must be stated per workflow. A native UI, modern .NET runtime, Wine success, or helper handoff cannot override a blocked tool chain.

## Supply-chain risks

1. **Post-install mutation:** the effective executable set can change after the installer is built or reviewed.
2. **Unpinned API resolution:** a nonempty Azure response can select an artifact without a version pin or origin allowlist. The service was inaccessible during research, so its live response and redirects remain unknown.
3. **Mutable fallback:** fallback URLs use a mutable `master` path rather than immutable release assets or content-addressed objects.
4. **Same-source MD5:** payload and MD5 sidecar share one mirror, so compromise of that mirror can replace both.
5. **Hidden archive members:** GBA ZIP extraction introduces unmanifested binaries and runtimes.
6. **Unbound source claims:** finding a source project does not prove that a downloaded binary came from it.
7. **Missing legal metadata:** no license is inferred for unresolved or mirror-only artifacts. Redistribution must remain blocked until authoritative terms are recorded.
8. **Case sensitivity:** manifest and call-site filename variants can fail on native case-sensitive filesystems.
9. **Helper ambiguity:** historical helper assets, hashes, source, processor coverage, and current availability remain unresolved.

The replacement acquisition design is a checked-in, versioned manifest consumed by platform adapters. Each entry must include logical tool ID, exact version, platform, processor architecture, canonical upstream, immutable URL, license identifier plus evidence URL, SHA-256 or stronger digest, optional publisher signature, archive member inventory, executable mode, invocation contract version, and owning workflows. Runtime download code must reject artifacts and origins absent from that manifest.

## Unresolved annex

The following uncertainty is intentional and must remain visible until evidence closes it:

* no current tool or replacement was executed locally on macOS or Linux;
* no end-to-end console workflow has a native parity fixture;
* the Azure API response, redirects, and selected payload identities are unknown;
* `gba1.zip` and `gba2.zip` members, hashes, licenses, and independent provenance are unknown;
* the exact binding between archived `MArchiveBatchTool.exe` and any public source is unknown;
* source, license, and native routes remain unresolved for `RetroInject`, `ChangeAspectRatio`, `BuildPcePkg`, `BuildTurboCdPcePkg`, image converters and verifier, `wglp`, and current `wii-vmc` packaging;
* `nfs2iso2nfs` source is not proof of an upstream-supported macOS or Linux release;
* current NKit native packages do not prove compatibility with legacy UWUVCI commands or output;
* Apple Silicon-native status is not established for every otherwise macOS-capable dependency;
* helper release assets, hashes, source, and architecture coverage remain unknown;
* exact case-sensitive filenames and working-directory assumptions have not been tested on native filesystems;
* CNUS_Packer license, current runtime behavior, and redistribution basis remain unresolved;
* duplicate `Kopieren` sources have no observed callers, `Zesty_GC` is declaration-only, and NUSPacker is inventoried but not actively invoked. They are classified as legacy or unknown until reachability changes.

## Validation gates

No platform or workflow may move from candidate to supported until all applicable gates pass:

1. **Inventory gate:** every acquired file and every archive member has a logical ID, purpose, owning workflow, immutable source, hash, license evidence, and platform classification.
2. **Acquisition gate:** runtime repair accepts only pinned manifest entries from approved immutable origins. Digest verification uses SHA-256 or stronger, with publisher signatures checked where available.
3. **Build gate:** each source-build candidate builds from a pinned revision on the target platform and architecture with documented, reproducible commands.
4. **Invocation gate:** adapter fixtures record executable name, arguments, environment, working directory, inputs, outputs, standard streams, exit behavior, and failure behavior.
5. **Parity gate:** candidate outputs are compared with current known-good outputs. Differences require an explicit semantic acceptance rule, not visual inspection alone.
6. **Workflow gate:** run each console workflow end to end on its claimed operating system, including one valid input and one expected failure. NDS and MSX still require native managed-path tests even though they launch no host tool.
7. **Filesystem gate:** run from a case-sensitive filesystem and paths containing spaces and non-ASCII characters. Resolve every filename case mismatch.
8. **Architecture gate:** qualify each advertised processor architecture separately. Intel macOS results do not qualify Apple Silicon.
9. **Packaging gate:** install from a clean machine or container-equivalent target, then exercise post-install tool repair without introducing an unmanifested file.
10. **Legal gate:** record authoritative license and redistribution evidence for every shipped or downloaded artifact. Unknown terms block distribution.
11. **Regression gate:** keep fixtures in continuous integration for adapter contracts, archive inventories, hashes, and console output parity.

Linux should run these gates first. macOS should reuse the same fixtures and adapter contracts, with separate Intel and Apple Silicon results where both are advertised. Until the gates pass, the only accurate status is workflow-specific candidate support, not native UWUVCI support.
