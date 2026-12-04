# DOC-COR-0001: M3 Extraction Approach — Static Ports vs Instance Context

**Artifact ID:** DOC-COR-0001
**Owner:** UWUVCI maintainers
**Status:** Draft
**Date:** 2026-12-04
**Supersedes:** None

## Purpose

Decide how to introduce the M3 port contracts into `Injection.cs` so Application orchestration can move behind them without breaking the WPF build. This is a design note produced before implementation, per the user's request.

## Facts that bound the decision

- `Injection` is a `static` class with the static mutable `mvvm` field plus a `.Command`/`.Content`/`.ToolTip`-like surface that is actually **WPF control state**, not the static helper.
- Direct `Injection.*` method calls that are the *static helper* number ~10 (not 31 — the other ~20 matches are WPF controls named `Injection`).
- The six ports exist in `UWUVCI.Application.Ports` and compile. No implementations exist.
- Local WPF build is verified only by x64 CI (no local compile here).

## Option A — Static port seams (keep `Injection` static)

Add `static` fields `IFileSystem Fs`, `IDownloader Downloader`, `IToolRunner ToolRunner`, etc., defaulting to Windows implementations in the WPF project. Replace method bodies method-by-method.

**Pros**
- Smallest per-edit blast radius; call sites (`Injection.Inject`, `Injection.Packing`, ...) stay unchanged.
- Easy to keep CI green between cuts.

**Cons**
- Static mutable seams are a testability and correctness smell (implicit global state).
- The "default Windows adapter" still lives in the WPF project, so Application orchestration never truly leaves the WPF assembly; it only becomes *testable-with-effort*.
- Does not satisfy the ADR's "Application depends on Core + ports" cleanly — Application code remains in the WPF project.

## Option B — Instance context refactor

Convert `Injection` into a normal instance `InjectionService` with an injected `InjectionContext` carrying the six ports. `MainViewModel` owns a single `InjectionService`; the ~10 real call sites change from `Injection.X(...)` to `_injection.X(...)`.

**Pros**
- Matches the ADR: Application orchestration moves into `UWUVCI.Application` (or a new `UWUVCI.Injection` service), depends only on Core + ports.
- Full testability: `Tests` can run use cases against in-memory port fakes (satisfies M3's fixture criterion meaningfully).

**Cons**
- Larger single change: touches `Injection`'s constructor/callers and the WPF control-name `Injection` collisions require renaming to avoid confusion.
- More risk per edit given CI-only verification.

## Recommendation

**Option B (instance context refactor), but staged to keep risk low:**

1. Rename the existing static helper to avoid the `Injection` control-name collision (e.g. `InjectionService`), while keeping it static for now.
2. Introduce the `InjectionContext` (the six ports) and a Windows adapter for `IFileSystem`/`IDownloader`/`IToolRunner`.
3. Convert `InjectionService` to an instance created once in `MainViewModel`, redirecting the ~10 call sites.
4. Then extract orchestration into the Application project, keeping the WPF adapters as the only platform-specific code.

This delivers the ADR's architecture without a single giant rewrite.

## Open decision for implementation

The first implementation cut is the rename + introduce `InjectionContext` + Windows adapters (steps 1-2 above). Awaiting user confirmation to start that cut.
