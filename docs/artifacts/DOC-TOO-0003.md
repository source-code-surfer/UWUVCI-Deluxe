# DOC-TOO-0003: M0 Reachability Cleanup

**Artifact ID:** DOC-TOO-0003
**Owner:** UWUVCI maintainers
**Status:** Active
**Date:** 2026-12-04
**Supersedes:** None

## Purpose

Map the reachability of the suspected-dead code the audit flagged: the `- Kopieren` duplicate sources, `Zesty_GC`, and the conditional `NUSPacker.jar` addition. This is static reachability (definition + reference analysis), not runtime profiling or deletion. Any removal remains a follow-up that must be gated by the characterization suite.

## Method

- Identify all `- Kopieren` compiled entries in `UWUVCI AIO WPF/UWUVCI AIO WPF.csproj` (they are **compiled**, not excluded).
- Extract the class names those files define.
- Search the full source for instantiations/references of each class name, excluding the defining file.

## Findings

### Duplicate types (compiled, zero active references) — safe to remove

| Class | Defined in (Kopieren file) | Active references |
|---|---|---|
| `BootLogoImage` | `Classes/MenuIconImage - Kopieren.cs` | none |
| `Custom_Message___Kopieren` | `UI/Windows/Custom Message - Kopieren.xaml.cs` | none |
| `TitleKeys_Kopieren` | `UI/Windows/TitleKeys - Kopieren.xaml.cs` | none |

The active code uses the non-Kopieren `Custom_Message`, `TitleKeys`, and image classes instead. These three are dead duplicate definitions. Their corresponding `.xaml` files exist but their types are not bound to any invocation path.

Note: `ImageCreator - Kopieren*.xaml.cs`, `IMG_Message - Kopieren*.xaml.cs`, and `DownloadWait - Kopieren.xaml.cs` are compiled and may define only partial/duplicate views or additional helper types; the live-vs-dead call for each must be checked per-type before any file-level deletion. The three class names above are the confirmed-dead *types*.

### Live type defined in a Kopieren file — must NOT be removed

| Class | Defined in | Active reference |
|---|---|---|
| `SDSetup` | `UI/Windows/DownloadWait - Kopieren.xaml.cs` | `Custom Message.xaml.cs:162` (`new SDSetup(...)`) |

`SDSetup` is instantiated for Nintendont SD-card setup. Its containing file (`DownloadWait - Kopieren.xaml.cs`) therefore has a live member even though the file name is a `- Kopieren` duplicate. Remove only the genuinely dead duplicate members, not the whole file.

### `Zesty_GC` — dead private helper

- `Zesty_GC(string romPath, MainViewModel mvm, bool force)` is declared at `Injection.cs:1315` with **no callers**.
- It is an unused private method; safe to remove in a follow-up, with the characterization suite as the safety net.

### `NUSPacker.jar` — conditional (32-bit only), not dead but inert on 64-bit

- Added to `ToolCheck.ToolNames` only inside `if (!Environment.Is64BitOperatingSystem)` at `MainViewModel.cs:604`.
- On 64-bit hosts (all current targets: Windows x64/ARM64, macOS, Linux) it is **not** added, so it is inert. It becomes live only on 32-bit Windows.
- Decision needed: retain as an explicitly modeled 32-bit-only dependency, or remove the 32-bit branch and the `.jar` from consideration. This is a product-scope call, not a silent deletion.

## Conclusion

- Three `- Kopieren` duplicate **types** (`BootLogoImage`, `Custom_Message___Kopieren`, `TitleKeys_Kopieren`) are confirmed dead and removable.
- `SDSetup` is live despite living in a `- Kopieren` file — removal must be surgical.
- `Zesty_GC` is an unused private helper.
- `NUSPacker.jar` is conditionally referenced (32-bit only) and inert on 64-bit.
- Recommended follow-up: a PR that removes the confirmed-dead duplicate types and `Zesty_GC`, gated by the M0 characterization suite, with the `NUSPacker.jar`/32-bit branch decision made explicitly.

## Relationship to M0

Satisfies the M0 reachability-cleanup mapping. Deletion is intentionally deferred to a gated follow-up, not performed here.
