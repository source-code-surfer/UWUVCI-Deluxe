# PSB / MArchive Codec — Reimplementation Plan

**Artifact ID:** `DOC-COR-0003`
**Owner:** UWUVCI maintainers
**Status:** Active
**Date:** 2026-12-06
**Supersedes:** None

## Purpose

Replace `psb.exe` (GBA ROM injection into `alldata.psb.m`) and `MArchiveBatchTool.exe` (the shared `.m`/`.psb`/`alldata.bin` archive codec used by the GBA dark-filter path) with a clean-room managed reimplementation. Both tools are Morilli's `inject_gba_C` + `MArchiveBatchTool`, operating on the same MArchive/PSB container format.

## Format facts (clean-room, from public spec + reverse-engineering references)

Sources: `ajd4096/inject_gba` (`psb.py`, reference only — license unconfirmed, never copy), `Morilli/inject_gba_C`, `MArchiveBatchTool` GitLab mirror. These are facts about the byte format, not code.

### `.m` (MDF) container
- 8-byte header: `mdf\0` (4 bytes) + little-endian u32 uncompressed length.
- Body: zlib-deflated data (level 9 for most, 0 for `.jpg.m`).
- Post-deflate obfuscation: XOR each body byte with a repeating 0x50-byte key.

### Key derivation (per file)
- `hash_seed = "MX8wgGEJ2+M47" + lowercase(basename(filename))` (latin-1).
- `md5(hash_seed)` → 4 little-endian u32 seeds.
- Seed MT19937 (`init_by_array`), then emit u32s (little-endian) until 0x50 bytes of key material.

### PSB container (exm2lib)
- Header `PSB\0` + LE `type`, then offsets to: names, strings, strings_data, chunk_offsets, chunk_lengths, chunk_data, entries.
- Names table: three int arrays (`offsets`, `jumps`, `starts`) forming a trie; decoding walks `starts[i]` back through `jumps`.
- Strings: offset array + NUL-terminated UTF-8 data.
- Serialized object model: type-tagged values (1–33) — ints, int arrays, string indices, chunk indices, floats, object arrays (32), name/object tables (33). `file_info` is the name/object table holding (offset, length) pairs into `alldata.bin`.
- `alldata.bin`: concatenation of subfile payloads, each padded to 0x800.

### ROM injection
- Parse `alldata.psb.m` → decompress → deobfuscate → PSB.
- Find the `system/roms` file entry in `file_info`.
- Replace its compressed+obfuscated payload; re-pad to 0x800; repack PSB; re-obfuscate; re-compress; write `mdf` container.

## Scope decision

One shared `UWUVCI.Core` codec (`Psb`) covers both tools; `psb.exe` and `MArchiveBatchTool` expose different operations over the same codec. Implement the codec once, then thin operation methods.

## BLOCKER (2026-12-06): outer alldata.psb.m uses a per-title seed

Empirically verified against the downloaded GBA VC base (Mario & Luigi, `0005000010157400`): the **outer** `content/alldata.psb.m` archive does NOT decode with the fixed `MX8wgGEJ2+M47` subfile seed. Scanning filename/keyLength combinations for `mdf`/`mzs`/`mfl`/`PSB` signatures finds none. The outer archive wrapper uses a **title-specific seed** embedded in the game's `m2engage.rpx` (recoverable via the "NX Seed Finder" class of tools), while the fixed seed only applies to *inner* subfile `.m` entries (`title_prof.psb.m`, `system/roms/*`).

Consequences: the inner MDF codec (MT19937 + `MX8wgGEJ2+M47` + filename, round-trip tested) is correct for subfiles; the outer archive and therefore the PSB parser/ROM-inject are gated on recovering the per-title seed. That seed is a title-specific secret, not a format constant — a separate reverse-engineering task.

## Seed hunt progress (2026-12-10)

Re-analyzed the captured GBA WUP (`[WUP][GBA] Minish Cap USA`) `code/m2engage.rpx`
(ELF32 BE PPC, e_machine 0xCAFE; sections zlib-deflated with a BE u32
uncompressed-size prefix; .text 3623792 B, .rodata 259008 B @ 0x10000000,
.data 162056 B @ 0x1003f400). It is GCC C++ **with RTTI and export names
intact** — full class names are recoverable.

Facts found:
- The fixed seed `MX8wgGEJ2+M47` and the filenames `alldata.bin` +
  `alldata.psb.m` sit in a .rodata table at `0x10000000`/`0x10000010`/
  `0x10000020`.
- Init code at `0x02000608`/`0x0200064C` seeds a SINGLETON crypto object
  (`.bss` @ `0x104e84dc`) with that seed and keyLength `0x50` (80) via
  `0x228fae8`/`0x2295d94` (keyLength stored in `.data` @ `0x10041fec`).
- The class name is `MSeedGenerator` (RTTI name @ `0x1003238c`, typeinfo @
  `0x1003239c`) — NOT "NX Seed Finder". It is referenced via static-instance
  slots in .rodata; no direct .text xrefs found yet via lis/ori immediates
  or RELA resolution, so its methods and input are still unknown.
- The psb object model is scripted through Sqrat/SQPSBObject classes
  (Squirrel bindings) — matches the M2 PSB toolchain.
- Retried the fixed-seed MdfCodec decode on the outer `alldata.psb.m` with
  basenames `alldata.psb.m`/`alldata.psb`/`alldata`/`psb.m` — all fail
  (consistent with the blocker).

Next exact steps:
1. Disassemble `0x228fae8` (seed setter) and `0x231d460` (the psb
   open/decode helper called from `0x02007b8`) to learn the exact outer
   crypto transform and which basename string it feeds in.
2. Resolve the `MSeedGenerator` vtable slots from the rodata RELA entries
   (r_offset within `0x10032384..0x10032480`) to find its ctor/methods.
3. With the exact scheme + basename from (1), brute the remaining unknowns
   (basename case/extension variants) against the outer psb bytes.

## Implementation order

1. `MdfCodec` — decompress/compress + XOR obfuscation + MT19937 key (no external crypto deps; SHA/`System.Security.Cryptography.MD5` + own MT19937).
2. `PsbParser` — header, names trie, strings, chunks, entries tree decode.
3. `PsbWriter` — re-serialize (preserve raw sections where unmodified; rewrite `file_info` offsets/lengths on ROM replace).
4. `GbaPsbInjector` — high-level `psb.exe` replacement (`<alldata.psb.m> <rom> <out>`).

## Parity

- Round-trip: parse a real `alldata.psb.m` → re-serialize → byte-identical (needs a real base fixture; synthetic `.m`+PSB vectors for unit tests until then).
- ROM replace: inject a ROM and confirm the output re-opens and `system/roms` differs while everything else is preserved.

## License

Clean-room: `System.Security.Cryptography.MD5` (framework), self-contained MT19937, zlib via `System.IO.Compression`. No GPL; no dependency on the unlicensed `inject_gba`/`MArchiveBatchTool` sources beyond reading them as spec.
