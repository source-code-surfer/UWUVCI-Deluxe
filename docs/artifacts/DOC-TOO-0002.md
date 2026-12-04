# DOC-TOO-0002: M0 Archive Content Inventory

**Artifact ID:** DOC-TOO-0002
**Owner:** UWUVCI maintainers
**Status:** Active
**Date:** 2026-12-04
**Supersedes:** None

## Purpose

Record the contents of the four runtime-acquired archives referenced by the tool manifest, closing the GBA/archive-member inventory item from M0. This is a static content inventory of the **current mutable-mirror** artifacts (downloaded 2026-12-04 from the `NicoAICP/UWUVCI-Tools` `master` mirror). It does **not** establish independent provenance, license, or authenticity — those remain gated by `AUD-TOO-0001` and require immutable sources plus SHA-256 against a reviewed manifest.

## Source and caveat

- Download base: `https://github.com/NicoAICP/UWUVCI-Tools/raw/master/` (the mutable mirror the runtime fallback resolves to).
- These archives are **not tracked in the repository**; they are fetched post-install. The hashes below describe the files retrieved today, not an audited release.

## Archive inventory

### gba1.zip

- **SHA-256:** `0d4c0183bdf67bdcd705e603cf673deae38fb3a08b6100517c25020f682ba27d`
- **Entries:** 111 files (uncompressed 29,064,164 bytes)
- **Classification:** .NET Core 3.x self-contained runtime + `MArchiveBatchTool` executable.

**Non-runtime members (the meaningful payload):**

| Member | Role |
|---|---|
| `MArchiveBatchTool.exe` | Launcher/host executable (137,728 bytes). |
| `MArchiveBatchTool.dll` | Managed assembly. |
| `MArchiveBatchTool.pdb` | Debug symbols. |
| `MArchiveBatchTool.deps.json` | .NET Core dependency manifest. |
| `MArchiveBatchTool.runtimeconfig.json` | .NET Core runtime config. |
| `MArchiveBatchTool.runtimeconfig.dev.json` | Dev-time runtime config. |
| `ICSharpCode.SharpZipLib.dll` | Archive library dependency. |
| `Newtonsoft.Json.dll` | JSON library dependency. |
| `McMaster.Extensions.CommandLineUtils.dll` | CLI-parsing dependency. |

**Remaining ~100 members** are `System.*`, `Microsoft.*`, `coreclr.dll`, `clrjit.dll`, `hostfxr.dll`, `mscordaccore*.dll`, `api-ms-win-*` shims, and the .NET Core runtime — i.e., the self-contained runtime for `MArchiveBatchTool`, **not** GBA game tools. The archive name is misleading: it is a tool runtime bundle, not a GBA payload.

### gba2.zip

- **SHA-256:** `94839801ac4894120767e5a24a85356ea7b3edade0c96ec02de1cae2f13915a1`
- **Entries:** 111 files (uncompressed 40,737,400 bytes)
- **Classification:** continuation of the .NET Core 3.x runtime, plus the hidden native/link members; split from gba1 to fit size limits.

**Non-runtime members:**

| Member | Role | Notes |
|---|---|---|
| `ucrtbase.dll` | Windows Universal CRT | The "hidden" member the audit flagged; extracted to `bin\Tools` by `ToolCheck` when missing. |
| `WindowsBase.dll` | Windows base library | Windows-only runtime member. |
| `Zstandard.Net.dll` | Compression library | Also a dependency of the legacy app via NuGet. |

**Remaining members** are `System.*` framework assemblies. Together gba1+gba2 materialize a complete self-contained .NET Core 3 runtime into `bin\Tools` — a significant source of unmanifested binaries and a supply-chain risk.

### BASE.zip

- **SHA-256:** `c493e4899d4a569d8008e55aece676b4ee66e9bec0a115e855e7233820c8d613`
- **Entries:** 10 files (16,898 bytes)
- **Classification:** Wii U disc base template (data, not host-executable).

| Member | Role |
|---|---|
| `BASE/disc/header.bin` | Disc header. |
| `BASE/disc/region.bin` | Region identifier. |
| `BASE/setup.txt` | Setup descriptor. |
| `BASE/sys/apploader.img` | Wii U apploader image. |
| `BASE/sys/bi2.bin` | Boot info block 2. |
| `BASE/sys/boot.bin` | Boot binary. |

No executables; template data used by Wii/GameCube packaging.

### DSLayoutScreens.zip

- **SHA-256:** `f8e685e5afca769db1088ae316b70da08dc42b616316308fd52a344e5fa03cd3`
- **Entries:** 42 files (4,960,239 bytes)
- **Classification:** NDS layout/image/string data (not host-executable).

**Top-level folders:** `Phatnom Hourglass/` and `All/` (near-duplicate layouts). Members are PNG textures (`nds1st_31p_tv.png`, `ndslite.png`, `ndslitex.png`, `sidewayslite.png`, etc.), `configuration_cafe.json`, and `strings/en/strings.json`.

One notable artifact: `Phatnom Hourglass/content/0010/data/images/nds1st_31p_tv - Copy.png` (a duplicated file with a ` - Copy` suffix) — a data-hygiene issue, not a security risk, but worth normalizing.

## Key findings folded into the reconcilement

1. **`gba1.zip`/`gba2.zip` are a .NET Core 3.x runtime split across two archives**, with `MArchiveBatchTool.exe` and its deps in gba1 and the remaining runtime + `ucrtbase.dll`/`WindowsBase.dll`/`Zstandard.Net.dll` in gba2. This fully accounts for the `MArchiveBatchTool.exe` and `ucrtbase.dll` "unmanifested" occurrences from `DOC-TOO-0001`.
2. **`BASE.zip` and `DSLayoutScreens.zip` contain no host executables** — they are data, consistent with `AUD-TOO-0001`.
3. The `.NET Core 3.x` runtime inside gba1/gba2 is **Windows-oriented and self-contained**, confirming it is not a portable tool; the M0 inventory now has concrete member-level evidence behind that claim.

## Remaining open (unchanged)

- Independent provenance, licenses, and immutable source binding for `MArchiveBatchTool`, the bundled .NET Core 3 runtime, and `ucrtbase.dll` — still unresolved; requires the `AUD-TOO-0001` legal/acquisition gate, not this content inventory.
- These are `master`-branch snapshots; a future pinned release must re-hash and re-inventory from an immutable asset.

## Relationship to M0

Satisfies the M0 archive-inspection item with member-level evidence and SHA-256. The reachability cleanup is the remaining M0 item (separate).
