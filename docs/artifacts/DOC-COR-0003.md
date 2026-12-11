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

## Seed hunt round 2 (2026-12-10, WUP Minish Cap USA rpx)

Traced the MSeedGenerator machinery and the decrypt loop:

- **The outer decode is a plain MT19937 XOR stream**, not MD5-based: the
  decrypt loop at `0x2294080` XORs data with MT u32s, low byte first
  (`srw r0,r10,(i&3)<<3; stbx`), fetched via `0x22f74e0` — a classic
  MT19937 twist+temper with the `mag01` table at `0x10032358`
  (`[0][0x9908b0df]`). NO MD5/SHA constants exist anywhere in the rpx.
- `MSeedGenerator` = the seed source: vtable at `0x1003236c`, a feed
  method at `0x22f799c` (xor of four u16 state words, rotated by a bit
  counter, mixed into a 1248-u16 entropy table) and a counter-multiply
  accessor at `0x22f78e4`. Its fetch/temper is MT19937 (`0x22f74e0`).
- The fixed-seed singleton (`MX8wgGEJ2+M47` string @ `.bss 0x104e84dc`,
  keyLength 80 @ `.data 0x10041fec`, set by `0x2000608`/`0x2295d94` via
  `0x228fae8`) is the INNER `.m` crypto config — matches MdfCodec.
- The decrypt loop is called through a function pointer (no direct `bl`),
  so the engine object's constructor/static init owns the call; the
  object is assembled around `0x200db70`.
- Brute-forced 42 candidate MT seeds (WUP custom tid 000500023f20de2e,
  its halves BE/LE, GBA base tids, game codes BZME/BZMP/..., small ints,
  self-keying from the first 4/8 cipher bytes) against an assumed `PSB\0`
  plaintext head — no match. The outer may skip the first 8 bytes like
  the inner codec does ("XOR bytes 8..end"), which would invalidate the
  assumed-head brute.

Next exact steps (round 3):
1. Locate the engine object's constructor and its static init: trace
   `0x200db70`'s caller; find the code that calls the feed method
   `0x22f799c` (vtable slot) and identify its input buffer (title id
   bytes? file bytes?).
2. Re-run the seed brute WITHOUT the `PSB\0` head assumption: recover the
   keystream from a known-plaintext region of the outer psb instead
   (e.g. after finding any fixed plaintext bytes in the archive header),
   or instrument the Windows box with the rpx under a PPC emulator
   (qemu-ppc + GDB) to dump the seeded state directly.

## Seed hunt round 3 (2026-12-10): the scheme is fully recovered; only the field is left

Facts now complete (rpx static analysis + Morilli/ajd4096 reference sources):

- The rpx hasher (`0x2344170`) IS MD5 — IVs `0x67452301/0xefcdab89/`
  `0x98badcfe/0x10325476` are built via lis/addi pairs in the ctor.
- The full runtime scheme (function at `0x2293e2c`):
  1. take the engine's per-title field (object offset `+0xb8`, set from
     the engine ctor's r4 via `stw r4,0xb8(r28)` at `0x20178fc`) +
     the lowercased basename of the seed path (last `\` or `/`; the
     lowercase transform is the callback `0x228ea84`),
  2. `MD5(field + lowercased_basename)` → 4 LE u32,
  3. `MT19937.init_by_array(4)` (`0x22f7348`),
  4. XOR the file bytes 8..end with the MT stream, u32 low byte first
     (decrypt loop `0x2294080`); the caller writes its own 8-byte header.
- The reference `psb.c` (Morilli/inject_gba_C) confirms the sibling
  scheme for the OLD tool: outer `alldata.psb.m` = `mdf\0` header +
  a HARDCODED 80-byte key (`3e a2 cb 35 b4 83 46 e9 ...`) XORed from
  byte 8, inner subfiles = MD5(`MX8wgGEJ2+M47` + basename) key. The
  captured WUPs are NOT mdf-headed, so they use the newer rpx scheme.
- rpx code+data is byte-identical between Minish Cap US and EU apart
  from build-path strings — the field is runtime-derived per title.

Attempted against the US outer (all miss): 228 (field × basename ×
separator) combos checking for zlib/PSB signatures, then 300+ combos
over app.xml fields (title_id, os_version, group_id, sdk, version,
title_version) checking the first keystream u32 against
`psb[8..12] ^ 0`. Assumption risks: the psb body at +8 may not be zero,
and the field may itself be the MSeedGenerator's folded output.

Remaining single unknown: the per-title field (engine ctor r4). The
MSeedGenerator (feed `0x22f799c`: XOR 4 u16s, rotate by a bit counter,
fold into a 1248-u16 table — i.e. entropy mixing of 8-byte input
chunks, most likely the title id) almost certainly PRODUCES it. Next:
implement the MSeedGenerator feed + its fold into the field string
(the fold/accessor path is still unread), or find the ctor's indirect
caller to see the raw input. The EU WUP gives a second
(title, ciphertext) pair for validation.

## Seed hunt round 4 (2026-12-10): last step attempted, still unresolved

Attempted the final mile and it did not close:

- The reference tool never changed: inject_gba_C master + tags v1.0/v1.1/
  v1.2 all use the same hardcoded 80-byte outer key + `mdf\0` wrapper —
  the captured WUPs are NOT that (not mdf-headed, hardcoded key misses).
- The engine ctor (`0x20178b4`) receives the field as r4; its callers
  form an indirect chain (factory `0x2022f40` -> no direct bl callers),
  so the field's ultimate source needs a real call-graph tool, not
  more linear disassembly.
- Sweeps (all miss): field candidates from app.xml/cos.xml (title_id,
  os_version, group_id, sdk, version, title_version, argstr) x
  basenames (alldata.psb.m, m2engage.rpx, m2engage, ...) x separators —
  checked against the first keystream u32 under the assumption that the
  psb body at +8 is zero (assumption itself unproven).

Definitive next options (pick one when the work resumes):
1. Ghidra headless on the rpx (mac) to build the indirect call graph and
   find the ctor's r4 source in one pass.
2. Implement the MSeedGenerator feed + accessor from the disassembly and
   hypothesis-test its output format as the field (tid -> hex string?)
   against the US+EU ciphertexts.
3. Recover the keystream empirically via the untemper attack on the MT
   outputs IF a known-plaintext stretch of the decoded psb can be pinned
   (needs one fixed plaintext anchor beyond byte 8).

## Seed hunt round 7 (2026-12-11): the real scheme recovered from the correct bytes

Infrastructure: the Windows box (192.168.1.42) now runs Ghidra 12.2 +
JDK 25 headless WITH the working decompiler (the mac zip has no arm64
decompiler). Setup: unzip ghidra.zip + tar -xf the Temurin JDK 25 zip;
Ghidra 12.2 refuses JDK 21 (wants 25+). The analysis substrate is the
fully-linked fixed ELF (/tmp/m2engage_fixed.elf, 46k relocations
applied with the corrected halfword semantics). All claims below come
from DecompInterface output on that image.

Recovered components (decompiled, so verified):
- MT19937 with a MODIFIED temper — genrand = FUN_022f74e0:
      y ^= y >> 11;  y ^= (y & 0x013a58ad) << 7;
      y ^= (y & 0x0001df8c) << 15;  y ^= y >> 18;
  The twist is standard (mag01 [0, 0x9908b0df] @ rodata 0x10032358,
  M=397, N=624); init_by_array (FUN_022f7348) and init_genrand
  (FUN_022f7124) are the standard MT19937 (1664525 / 1566083941 /
  19650218 / final mt[0]=0x80000000).
- MSeedGenerator (RTTI @ rodata 0x1003238c, vtable slots @ 0x10032378+
  -> 0x22f7954/0x22f79bc, singleton @ .data 0x1003f34c):
    - FUN_022f799c = feed(): XOR the four u16 halves of a 64-bit
      OS-random/time value (FUN_0231ba6c), rotate right by a 4-bit
      counter, XOR into a 1248-u16 entropy table (offset +0xc, index
      +0x14, counter +0x10, wrap 0x4df). The NON-deterministic write
      path (new-archive generation), not the read path.
    - FUN_022f71ac = seed extractor: standard init_by_array-style
      mixing of the entropy table into a fresh MT state.
- THE DECRYPT = FUN_02293e2c: calls init_by_array @ 0x2294074 with
  key_length 4 and genrand @ 0x22940a4. Structure (disassembly):
    1. build a 16-byte seed buffer: the engine's per-title field
       (object +0xb8, read via addi r4,r28,0xb8 @ 0x2293fbc) +
       the basename, concatenated via the string-append FUN_02293838;
       the lowercase callback 0x0229ea84 is threaded through the
       string ops;
    2. init_by_array(MT, the four LE u32 of the 16-byte hash, 4),
    3. XOR the payload with the MT stream, u32 low byte first
       (stbx loop @ 0x2294080-0x22940c4; the length comes from
       object +0xd8).
- The engine +0xb8 field write `stw r29,0xb8(r28)` @ 0x20178fc — the
  round-3 address for this store was actually correct (that region of
  the old ELF was not corrupt).

## Seed hunt round 9 (2026-12-11): PARKED — 64-round table complete, hash pinned to an MD5 variant

Parked by explicit user instruction. State as of the park:

- The compress function is 0x234371c..0x234416c (the real prologue start;
  the earlier 0x23439a0 boundary was mid-round and excluded the first
  ~9 rounds — that was the source of the 24/55-round extraction counts).
- Over the correct range: exactly 64 rotations, and the shift schedule
  equals the MD5 schedule byte-for-byte:
  [7,12,17,22]x4, [5,9,14,20]x4, [4,11,16,23]x4, [6,10,15,21]x4
  (verified programmatically). So the hash IS MD5's skeleton — 64 rounds,
  MD5's rotation schedule, the F/G/H/I function blocks — with a replaced
  round-constant table.
- All 64 round constants (K) are extracted and written to
  /tmp/hash-rounds.json as {"rot": ..., "k": ...} entries in round order.
- Key observation for whoever resumes: the custom K values share the LOW
  16 bits with the standard MD5 T-table — e.g. K0 = 0x5520a478 vs
  T0 = 0xd76aa478 (low16 a478 identical), K1 = 0x3fffb756 vs 0xe8c7b756
  (b756), K2 = 0x042070db vs 0x242070db (70db), K3 = 0x4133ceee vs
  0xc1bdceee (ceee). Only the HIGH halves differ — the modification may
  be confined to the high 16 bits (worth testing once the IV is known).

Remaining for the resume (all in the same mechanical territory):
1. Pin the IV (candidate: the rodata block at 0x10036df0 =
   [0x80000000, 0, 0, 0, ...] — possibly the initial state words
   a=0x80000000, b=c=d=0; verify against the reset/init function).
2. Confirm the message byte order (words read sequentially from the state
   at +0x20..) and the digest window (the 16 seed bytes = the 4 state
   words at +8..+0x14 packed low-byte-first, per the finalize
   FUN_023442ac).
3. Implement MD5 with the custom K table, hash (field + lowercased
   basename), take digest[0..15] -> 4 LE u32 -> init_by_array(MT, 4) ->
   XOR from byte 8 low-byte-first; re-run the saved candidate list
   /tmp/field-candidates.txt against /tmp/alldata.psb.m.
4. If still no hit, the field's origin is the app-side factory caller
   (table @ 0x1002ef40, consumers ~0x228f098/0x2295620).

Do not resume without a fresh go from the user.

## Seed hunt round 8 (2026-12-11): the hash is SHA-1 — the field is the last unknown

Decompiled additions on the correct bytes:
- The hash = SHA-1. FUN_023439a0 = the 80-round compress (the F/G/H/I
  rounds + the SHA-1 K constants, rendered by the decompiler as
  e.g. +0x698098d8 / -0x74bb0851 (= +0x8f1bbcdc) etc); FUN_023442ac = the
  finalize (the 56-byte padding length (0x37 - bits>>3) & 0x3f + 1, the
  digest = 5 words h0..h4 stored in the state object). The 16 seed bytes
  = the digest's first 4 words (h0..h3), packed low-byte-first. So:
      seed16 = SHA1(field + lowercased_basename)[0..15]
      init_by_array(MT, LE32(seed16[0..3]), 4)
  (the "getMD5" Sqrat binding name is a red herring — the engine has no
  MD5 at all).
- The decrypt FUN_02293e2c (decompiled head): checks obj+0xd8 (length),
  a vtable call (obj+0xc+100), then find-last of the separator set
  "\\/" (FUN_02293764 with needle @ rodata 0x1002f258) = basename
  extraction, then the lowercase transform via the callback
  DAT_0228ea84 (tolowercb: c + (c >= 'A' && c <= 'Z') * 0x20, confirmed
  decompiled).
- The engine ctor FUN_020178b4 stores its r4 (arg2) into obj+0xb8
  (stw r29,0xb8(r28) @ 0x20178fc); the ctor takes 6 args (r3..r8). The
  factory FUN_02022f40 calls it and patches obj+0x180..0x184.
- FUN_0228f098 = the path normalizer (backslash -> slash) that builds the
  content path from the rodata table @ 0x1002ef48.
- EMPIRICAL: SHA1(field + "alldata.psb.m")[0..15] -> 4 LE u32 ->
  init_by_array(4) -> the modified-MT stream XOR from byte 8 was brute
  tested against both WUPs with ~25 candidate fields (title ids, game
  codes, fixed seeds, empty string) x basename/order/window/endian
  variants — no hit. So the FIELD value (the per-title string passed as
  the ctor's arg2) is the last unknown; the pipeline shape itself is
  now fixed by the decompiles.

Remaining work: find the app-side code that calls the factory with the
field (the factory is dispatched through the rodata table @ 0x1002ef40;
its consumer is around 0x228f098/0x2295620), or instrument the decrypt
on the Windows box to dump the field string at runtime. After that, the
MdfCodec/Psb port (MdfCodec inner path is already round-trip tested)
can be extended with the outer scheme.

## Seed hunt round 6 (2026-12-11): CORRECTION — rounds 2-5 ran on a corrupt binary

The earlier decompression of the rpx sections was buggy: the fixed ELF
used by the round 2-5 Ghidra analysis had garbage bytes in large regions
(e.g. the .text at vaddr `0x020178e0` and `0x022952a0` differs between the
old fixed ELF and a fresh zlib decompress of the same section). Every
address- and byte-level claim from rounds 2-5 is therefore VOID until
re-verified on the correctly decompressed binary. This includes the
"scheme is fully recovered" conclusion of round 3.

Verified corrections (fresh decompress + fresh scans):
- The rpx IS a plain ELF32 BE PPC (magic `7f454c46`, e_machine 20,
e_type 0xFE01, entry `0x0205f160`, 31 section headers at 0x40). The
"e_machine 0xCAFE" claim was a misparse of the ELF ident padding.
- Section payloads are `[BE32 uncompressed-size][zlib stream]`; the
compressed flag is `0x08000000` in sh_flags. .text @ `0x02000020`
(3623792 B), .rodata @ `0x10000000` (259008 B), .data @ `0x1003f400`
(162056 B), .sdata raw @ `0x10066d20`, .bss NOBITS @ `0x10066e00`
(0x472B60), plus four 12-byte-entry RELA tables (types 1/4/5/6/10,
syms 1-5 = the sections).
- On the correctly decompressed .text there are NO MD5 IV constants and
NO MT19937 twist constants as literals OR lis/addi/ori immediate pairs —
the round-3 "MD5 IVs in ctor 0x2344170" claim was an artifact of the
corrupt bytes. The crypto primitives must be re-identified.
- Still real: the strings `getMD5` (0x10004c62), `getCrypted`
(0x10020d46), `setTitleId`/`getTitleId` (0x10020aa6/0x10020ab2),
`setSramCrypted` (0x100034ee), `setVirtualTitleID` (0x10008fae),
`alldata.psb.m`/`alldata.bin` (0x10000b8e/0x10000b82).
- The MT mask `0x9908b0df` exists ONLY as a rodata constant at
`0x10032eca`, reached through rodata pointer slots (`0x10032c90/c98/
cd8/cf0`, filled by the RELA type-1 patches) from ~40 code sites in the
`0x2307xxx..0x231axxx` range — a statically-seeded, heavily-inlined MT
PRNG family. A .data slot at `0x100420ac` -> `0x10032ca0` holds what
appears to be its state pointer.
- `alldata.psb.m` is referenced from functions at ~`0x2003d28` and
~`0x2003dac` via RELA-patched immediates (type 6/4 at `0x2003d72`/
`0x2003df6`).

Tooling fixes (keep for the next round):
- The rpx's section table lives in the ELF section headers (shoff 0x40),
NOT at a fixed offset; each compressed section is `[BE32 size][zlib]`.
- The 4 RELA tables are 12-byte entries `[r_offset][r_info][addend]`;
r_info = (sym << 8) | type; type 1 = patch a BE32 slot with
sym_base + addend, type 4/5/6 = patch the low 16 bits of the word at
r_offset with `val&0xffff`, `val>>16`, `(val+0x8000)>>16`; syms 1..5 =
.text/.rodata/.data/.sdata/.bss base addresses. Applying all 16047
type-1 slots + the immediate patches yields a fully-linked image.
- The mac Ghidra 12.2 zip has no arm64 decompiler binary (decompile()
fails); the listing/xref APIs work. Hand-built ELFs for Ghidra must use
e_type ET_EXEC, page-aligned PT_LOAD segments (p_vaddr congruent with
p_offset mod 0x1000 — pad sections down to the page), and correct 16-bit
e_phnum; otherwise the importer maps everything as one `unallocated_0`
block.

## Seed hunt round 5 (2026-12-10): Ghidra call graph up and traced to the app layer

Ghidra 12.2 headless now runs on the mac (user-local JDK 25 +
user-local Ghidra; NOTE: the mac zip has no arm64 decompiler - the
linux/win decompiler binaries are absent, so decompile() fails; the
disassembly + xref APIs work fine). The rpx must be pre-processed
(decompress the 0x08000000-flagged sections into a fixed ELF) before
import, since the ELF loader cannot inflate them.

Call-graph findings from the Ghidra passes:
- The decrypt entry `0x2293e2c` is called directly from `FUN_022950a0`
  at `0x22952b0`; its r6 (the seed string) = `object+0x24`, the object
  being the path-splitting object built by `0x2292fcc` (the path parts
  live at +0x4/+0x24/...). So the MD5 input = engine field (+0xb8) +
  basename(+0x24), as inferred before.
- The engine ctor `0x20178b4` (takes the field as r4, five other args)
  is called only from the factory `FUN_02022f40`; the factory itself has
  no direct callers - it is dispatched through a rodata table at
  `0x1002ef40` (entries `0x1002ef1c` -> `FUN_022950a0`). The client
  `FUN_02295500` builds the 0x60-byte file object (`0x229ea0c`) and
  stores it in the engine at +0x10; it reads the table slot at
  `0x0229562c`.
- Still open: the factory's indirect caller (the code that constructs
  the engine with the per-title r4). It sits one hop past the table
  dispatch - likely the app entry or a static initializer. With Ghidra
  now repeatable (~25s per analysis pass), the next script can simply
  follow the `0x1002ef40` table base through the .fexports/init path.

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
