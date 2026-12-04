# AUD-PRO-0001: Native macOS and Linux Feasibility Assessment

**Artifact ID:** AUD-PRO-0001  
**Owner:** UWUVCI maintainers  
**Status:** Active  
**Date:** 2026-12-04  
**Supersedes:** None

## Decision summary

Native macOS and Linux support is achievable with engineering investment, but neither platform is presently supportable. A portable runtime or replacement UI would not by itself make the product native. Required workflows still depend on unresolved external tools, mutable post-install downloads, Windows-oriented invocation contracts, and output behavior that has not been tested on either target host.

Qualify Linux first and macOS second while retaining the single Core, Application, and adapter architecture accepted in [ADR-PRO-0001](ADR-PRO-0001.md). Linux has fewer unresolved packaging and architecture constraints. macOS remains feasible, but needs additional replacement or source-build work and explicit Intel and Apple Silicon decisions. This is a qualification order, not a release roadmap or promise.

The companion tool-level evidence and disposition record is [AUD-TOO-0001](AUD-TOO-0001.md). This assessment summarizes its project implications rather than replacing the dependency inventory.

## Platform verdicts

| Platform | Verdict | Basis |
|---|---|---|
| Linux | Achievable, not presently supportable | Several core tools have native options and managed workflows can be extracted, but mandatory NFS conversion, retro builders, packaging, media parity, provenance, and native execution evidence remain open. |
| macOS | Achievable, not presently supportable | The same architecture can be retained, but legacy tool replacement is broader, notarization and packaging are unresolved, and Apple Silicon-native coverage is not established for every dependency. |

No external tool or candidate replacement was executed on macOS or Linux during this audit. Historical helper behavior, filenames, source availability, and published packages are evidence of possibility only, not verified product support.

## Workflow readiness

| Workflow | Readiness | Qualification requirement |
|---|---|---|
| NDS | High feasibility | Extract managed behavior, remove UI and path coupling, then pass case-sensitive path and parity fixtures. |
| MSX | High feasibility | Extract managed behavior, remove UI and path coupling, then pass case-sensitive path and parity fixtures. |
| N64 | Feasible with replacement work | Bind a native-capable converter to audited source and prove command and output parity. |
| GBA, GB, GBC | Feasible but gated | Establish provenance, licenses, exact archive members, and hashes for GBA payloads; bind tools to source and pass parity fixtures. |
| NES, SNES | Blocked | Resolve or replace `wiiurpxtool`, `RetroInject`, and `ChangeAspectRatio`, then prove output parity. |
| TurboGrafx | Blocked | Resolve or replace `BuildPcePkg` and `BuildTurboCDPcePkg`, including source, license, native builds, and parity. |
| Wii | Plausible, unproven | WIT and `wstrt` have native paths, but mandatory `nfs2iso2nfs` and legacy patchers remain unresolved. |
| GameCube | Plausible, unproven | Native WIT and NKit candidates exist, but `nfs2iso2nfs` remains mandatory and NKit invocation and output differ from the legacy path. |
| Shared packaging | Plausible, unproven | Establish a licensed, modern .NET packaging path and verify packages against known-good outputs. |
| Shared media | Replaceable, unproven | Select native-capable image and audio conversions and prove exact accepted output behavior. |

NDS and MSX must not be grouped with blocked workflows. Their active injection paths launch no external host process, so their remaining work is chiefly managed-code extraction, filesystem behavior, archives, models, and UI separation. That makes them strong feasibility indicators, but not evidence that the whole product is native-ready.

## Critical blockers and release gates

A platform may be described as supported only after all applicable gates pass on that target host and architecture:

1. **NFS conversion:** build or replace `nfs2iso2nfs` for native use and pass Wii and GameCube WUP-path fixtures.
2. **NES and SNES tools:** establish acceptable source, license, native execution, and parity for the RPX and aspect-ratio toolchain.
3. **TurboGrafx builders:** establish acceptable source, license, native execution, and parity for both package builders.
4. **GBA provenance:** inventory every archive member, record independent provenance, licenses, and cryptographic hashes, and bind executable payloads to reviewed source where required.
5. **Media conversion:** qualify image and audio replacements with accepted-output fixtures, not command success alone.
6. **Packaging:** qualify the shared package builder on a supported modern .NET runtime, settle redistribution rights, and compare generated packages with known-good results.
7. **Case-sensitive paths:** run the complete workflow set on a case-sensitive filesystem and resolve filename, working-directory, and archive-path assumptions.
8. **Parity fixtures:** execute representative fixtures for every advertised workflow and candidate replacement on each claimed platform and architecture.
9. **Acquisition and provenance:** replace mutable API and `master` downloads plus same-mirror MD5 checks with a versioned manifest containing platform and architecture selectors, canonical sources, licenses, and SHA-256 or stronger verification.
10. **Native packaging:** install, launch, update or repair tools, run workflows, and uninstall through the actual platform package without relying on Wine, a VM, or a manual helper handoff.

```mermaid
flowchart LR
    A[Portable Core and Application] --> B[Platform tool adapters]
    B --> C[Audited acquisition manifest]
    C --> D{Workflow gates}
    D --> N[NFS conversion]
    D --> R[NES, SNES, and TG16 tools]
    D --> G[GBA provenance]
    D --> M[Media and packaging]
    N --> P[Target-host parity fixtures]
    R --> P
    G --> P
    M --> P
    P --> Q[Case-sensitive path and native package tests]
    Q --> L[Linux qualification]
    L --> X[macOS qualification]
```

## Non-blocking replacements

WIT has official native packages and public source. `wstrt` has official Linux and Intel macOS packages. Current NKit publishes Linux and macOS builds, including Apple Silicon, but is not command-compatible with the legacy converter and therefore still needs adapter and parity work. SoX, a Java N64 converter, MArchive source candidates, and managed packaging components are plausible replacements. These findings lower implementation risk, but none bypasses the release gates.

The final UI framework is outside this assessment. Any cross-platform UI must use the architecture in ADR-PRO-0001 and cannot serve as evidence that tool-backed workflows work natively.

## Sequencing implications

Keep one architecture and one set of workflow contracts. First establish deterministic Core and Application behavior plus fixtures. Next replace runtime tool discovery with an audited manifest and implement platform adapters against those contracts. Use Linux as the first complete qualification target because it exposes case-sensitive path and native-tool issues with fewer unresolved platform constraints. Apply the same contracts and fixtures to macOS afterward, adding macOS packaging, signing or notarization, and architecture coverage as qualification evidence.

Partial workflow readiness may guide engineering scope, but it must not be presented as full platform support. NDS or MSX can reach a native-ready state before blocked retro and WUP workflows without changing the project verdict.

## Support claim rule

Possibility means an implementation path is credible. Support means the shipped application and every advertised workflow passed the applicable gates on the named operating system and processor architecture. Until that evidence exists, the correct project statement is: native macOS and Linux support is achievable, but not presently supportable.
