# ADR-PRO-0001: Preserve the C# Core Behind Cross-Platform Boundaries

**Artifact ID:** ADR-PRO-0001
**Owner:** UWUVCI maintainers
**Status:** Accepted
**Date:** 2026-12-04
**Supersedes:** None

## Context

UWUVCI is currently a single .NET Framework 4.8 desktop application. Its project file declares a Windows executable, WPF project types, XAML pages, `PresentationFramework`, Windows Forms, WebView2 for WPF, Windows registry access, Windows API Code Pack, and Windows-specific audio packages. See `UWUVCI AIO WPF/UWUVCI AIO WPF.csproj`.

The repository also contains substantial C# domain logic worth preserving. For example, `UWUVCI AIO WPF/Classes/Injection.cs` contains binary patching, archive and image processing, per-console injection flows, metadata editing, and boot sound conversion. Rewriting those algorithms would add risk without creating portability by itself.

The present boundaries are not clean enough to move the application as one unit:

* `UWUVCI AIO WPF/Classes/Injection.cs` combines injection algorithms, filesystem orchestration, process execution, WPF timers and dialogs, Windows Forms key types, and calls to `user32.dll`.
* `UWUVCI AIO WPF/Models/MainViewModel.cs` combines application state with WPF pages, Windows Forms dialogs, Windows API Code Pack dialogs, audio APIs, filesystem work, and injection orchestration.
* `UWUVCI AIO WPF/Classes/ToolCheck.cs` defines a large bundle of external executables and DLLs, most with Windows-oriented names, paths, or runtime dependencies.
* `UWUVCI AIO WPF/Helpers/MacLinuxHelper.cs` records failed tool invocations for a separate helper and warns that external tool compatibility can fail outside Windows. It also depends directly on the Windows registry, WMI, and WPF dialogs.

These facts support separating portable behavior from user interface and operating system concerns. They do not establish that every required workflow is feasible on macOS or Linux.

## Decision

We will preserve and extract the existing C# algorithms, migrate them from .NET Framework to a supported modern cross-platform .NET target, and replace WPF with a cross-platform UI.

The target architecture will enforce these boundaries:

1. **Core** contains deterministic domain models and algorithms such as binary inspection, patching, format conversion implemented in managed code, and injection planning. It must not reference a UI framework, process APIs, platform detection, or operating system specific libraries.
2. **Application** coordinates use cases, progress, cancellation, validation, and error results. It depends on Core and on explicit ports for files, tools, dialogs, downloads, clocks, and other environmental work.
3. **Platform adapters** implement those ports for each supported operating system and external toolchain. Native calls and operating system specific code stay here.
4. **Cross-platform UI** presents application state and invokes application use cases. It must not contain injection algorithms or invoke external tools directly.

```mermaid
flowchart TB
    UI[Cross-platform UI\nFramework not yet selected]
    APP[Application\nUse cases, progress, validation]
    CORE[Core\nC# models and algorithms]
    PORTS[Application ports\nFiles, tools, dialogs, downloads]
    ADAPTERS[Platform adapters\nWindows, macOS, Linux as audited]
    TOOLS[External tools and native components]

    UI --> APP
    APP --> CORE
    APP --> PORTS
    ADAPTERS -. implement .-> PORTS
    ADAPTERS --> TOOLS
```

Avalonia is a candidate for the cross-platform UI, not an accepted or locked technology choice. Final GUI selection requires a separate decision based on a representative user flow, packaging needs, accessibility, project health, and verified platform behavior.

C++ or Rust may be used only for a component whose need is supported by evidence, such as a required native library, an unavailable managed implementation, or measured performance that misses an agreed target. Native code is not the default migration language. Any such component must remain behind an adapter or narrow interop boundary so it does not spread platform concerns into Core or Application.

## Gating dependency: external-tool portability audit

An external-tool portability audit is required before claiming macOS or Linux support and before committing to a platform release scope. This audit must cover every required executable, library, runtime dependency, and workflow identified from `UWUVCI AIO WPF/Classes/ToolCheck.cs`, `UWUVCI AIO WPF/Classes/Injection.cs`, and any additional call sites discovered during the audit.

For each dependency, the audit must record:

* purpose and workflows that require it;
* license and redistribution constraints;
* supported operating systems and processor architectures, verified by execution rather than filename or documentation alone;
* invocation contract, inputs, outputs, exit behavior, and working directory assumptions;
* viable managed replacement, native build, platform-specific substitute, or absence of an acceptable option;
* validation fixtures that compare output with current known-good behavior.

The audit result determines which adapters and platforms can be supported. Until it is complete, macOS and Linux feasibility remains unproven. A cross-platform runtime and UI do not override this gate.

## Rationale

This approach protects the code with the highest behavioral value while removing the main sources of coupling. The C# algorithms already encode product behavior across supported console formats. Extracting them behind explicit boundaries makes that behavior testable without WPF, Windows dialogs, `user32.dll`, or bundled executables.

Moving to modern .NET removes the .NET Framework runtime constraint, but it is not treated as proof of end-to-end portability. Isolating tool and platform access lets the audit findings shape honest platform support without forcing a rewrite of unrelated algorithms.

Deferring the final UI choice avoids turning an architecture decision into an unsupported framework commitment. The stable decision is the dependency direction and separation of concerns, not the widget toolkit.

## Alternatives considered

### Rewrite the application in C++

Rejected. A full C++ rewrite would reproduce mature C# algorithms, introduce memory and interop risks, and still leave the external-tool portability problem unsolved. It would spend effort changing implementation language instead of separating the current domain behavior from WPF and Windows dependencies. Native code remains available for narrowly justified components.

### Port only the UI and keep the current internals

Rejected. Replacing XAML screens while retaining current internals would leave UI, orchestration, Windows APIs, and tool execution intertwined. `UWUVCI AIO WPF/Classes/Injection.cs` and `UWUVCI AIO WPF/Models/MainViewModel.cs` show that the coupling is below the view layer. A direct UI-only port could compile while still failing outside Windows and would make the new UI responsible for legacy platform assumptions.

### Continue with WPF and add compatibility helpers

Rejected as the target architecture. The existing helper path in `UWUVCI AIO WPF/Helpers/MacLinuxHelper.cs` delegates failed steps to a separate console helper and explicitly warns about unsupported external tools. This may inform audit fixtures, but it does not provide a maintainable cross-platform boundary or native user experience.

### Select Avalonia now

Deferred. Avalonia appears compatible with the desired direction, but this ADR does not select a final GUI technology. That choice needs its own evidence and decision record.

## Consequences

### Positive

* Existing C# domain behavior can be retained and protected with tests during migration.
* UI and platform work can proceed against stable application contracts.
* Windows-specific APIs and external tools become visible, replaceable dependencies rather than hidden assumptions.
* Platform support can be stated per audited workflow instead of inferred from the runtime or UI framework.
* Native implementations can be added where justified without requiring a whole-application rewrite.

### Negative

* Extraction adds an intermediate architecture phase before a replacement UI can provide full feature parity.
* Some current methods cross several boundaries and will need careful decomposition.
* Adapter contracts and parity fixtures require maintenance.
* The audit may show that some workflows or platforms are not supportable without replacing tools, changing packaging, or reducing scope.
* Running old and new paths during migration may temporarily increase integration work.

## Assumptions

* The C# algorithms in the current repository are the behavioral baseline unless tests or verified fixtures show a defect.
* A supported modern .NET target can host the extracted managed Core and Application code. Individual dependencies still require validation.
* Platform support may differ by workflow. Support will not be advertised solely because the chosen runtime or UI can launch on that platform.
* External tool output can be captured in lawful, repeatable fixtures for parity checks.
* Users accept replacing WPF rather than preserving exact WPF implementation details.
* Native components are exceptions that require documented evidence and narrow interfaces.

## Architecture decision versus roadmap

This ADR decides the target boundaries, dependency direction, preservation of the C# core, migration away from .NET Framework and WPF, the audit gate, and the evidence rule for native code. It does not define delivery order, milestones, staffing, release dates, platform promises, or the final UI framework.

A separate roadmap must sequence discovery, characterization tests, core extraction, modern .NET migration, the external-tool audit, adapter implementation, UI evaluation, packaging, and release qualification. Roadmap changes do not alter this decision as long as the accepted boundaries and audit gate remain intact.

## Acceptance and review

This decision is Accepted based on the user's approval of the recommendation to retain and extract the C# core, move to modern .NET, replace WPF, isolate operating system and tool adapters, and reserve C++ or Rust for justified native components.

Review this ADR if the external-tool audit proves a required workflow cannot fit the adapter model, if parity cannot be established for the extracted algorithms, or if a proposed native component would cross the Core or Application boundary.
