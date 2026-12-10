# DOC-PAR-0001 — First mac-side parity run (2026-12-10)

## What ran on mac

- `./build-macos.sh`: full `UWUVCI.MacOS.slnx` build + `Tests.Core` (35 checks)
  + `Tests.Tools` (manifest invariants) — all green.
- Base↔WUP content parity for every captured console-verified WUP, using the
  CDN-downloaded bases and the user-supplied title keys:
  - GBA Minish Cap EU/US: manuals match modulo the injector's title-header
    rewrite (~0.09% of bytes).
  - NDS NSMB US/EU, WarioWare US: manuals match modulo the same header touch
    (~0.3%).
  - SNES (DKC bases) and TG16 (BOMBERMAN bases): manuals byte-identical.
  - NDS Mario Slam: US NDS base (NSMB US or WarioWare US) — unresolved until
    the rebuild comparison.

## TG16 pce.pkg format findings — REVISED 2026-12-10 (correct decryption)

### Decryption bug fixed first

The app's hashed-content extractor (C# `ExtractHashed`) was WRONG for
contents with more than 16 blocks. The real Wii U hashed-content scheme
(ihaveamac/wiiu-things `wiiu_decrypt.py`): per 0x10000 block, decrypt the
0x400-byte hash tree with a ZERO IV; h0/h1/h2 = 16x20-byte entries at tree
offsets 0x000/0x140/0x280; the data IV = the current h0 entry (no tweak);
advance h0→h1→h2 in a 16/16/16 hierarchy. All earlier "K8 XOR" findings were
artifacts of the broken scheme. Verified: every chunk of the large content
(739/739) passes sha1(data)==h0, sha1(h0-table)==h1, sha1(h1-table)==h2.

### Real pkg layout (correctly decrypted)

- `content/pceemu/pce.pkg` (JP WUP 524530 B, US WUP 1048800 B):
  `[160-byte header][2 x ROM-length data][FST-style tail table]`.
- The data region is exactly 2x the user's .pce ROM length (JP 2x262144,
  US 2x524288). It is NOT the ROM under any byte-level transform tried:
  identity/complement/nibble/bit-reverse, XOR with shifts 1..256, self-XOR,
  reverse-XOR, byte-histogram permutation — all fail (histograms differ
  outright, so no per-byte map and no simple keystream).
- Data starts as alternating 8-byte cells `FF FF FF FF 00 00 00 00` /
  `E7 39 29 4A AA AA AA AA` (JP); the two copies are the same stream with
  those two cell values swapped (c1 XOR c2 = constant `18 C6 D6 B5 AA AA AA AA`).
- Tail + offset 42144 hold FST-style tables with entries `FLIM`→`imag` and
  `FLAN`→`pat1` (sizes ~0x4028/0x168, params after the names). No ROM
  filename, no `pceconfig.bin`, no `R-Type` string anywhere in the pkg.
- US pkg pattern differs (`92 24 41 40 49 92 24 49` at head, `E7 D9 E8 E1 AA...`
  at tail) while BOTH WUPs use the same title key `1337...` — so the
  transform key is NOT derived from the title key.

### Build pipeline ruled out / narrowed

- `BuildPcePkg.exe` (all 3 versions in UWUVCI-Tools git history, 2019-2022)
  are byte-identical 6656-byte assemblies; decompiled source writes the
  PLAINTEXT `[LE u32 len]["pceconfig.bin" entry][ROM x2]` format. The WPF
  `InjectionOperations.TG16()` only runs this tool and copies `pce.pkg` —
  so the captured WUP pkgs were NOT produced by this tool.
- The emulator (main.rpx, unstripped, PPC32) reads the pkg RAW:
  `PKG_load` parses `[4B LE total len][4B LE size][name\0][data]` entries,
  `CONF_getRomName` reads the name from a `pceconfig.bin` entry. The
  observed pkg does not start with a valid length (pkg[0..3]=0) — so the
  observed format is not what this rpx's loader expects. Either the rpx is
  patched by a newer injector, or the pkg is repacked by the packer.
- The one unexamined pipeline piece: `CNUSPACKER` (NuGet 1.0.5, the WUP
  packer; decompiled Main confirmed it is the packer in use — default key
  `1337...` matches the captured WUPs). Its `ContentRule` system applies
  per-file patches and is the most likely place the pkg gets rewritten.

### Next exact reverse-engineering target

1. ~~Read `CNUSPACKER` for per-file transforms~~ DONE 2026-12-10: fully
   decompiled CNUSPACKER 1.0.5 (NuGet). Its `ContentRule` system only
   assigns FST files to content groups (`ApplyRules`/`SetContentRecursiveRule`
   = regex → content placement). No byte-level transform of any file, no
   XOR/obfuscation anywhere in the packing path.
2. ~~Original UWUVCI-AIO (NicoAICP, archived)~~ DONE 2026-12-10: its
   `Injection.cs` has NO TG16 code at all (TG16 support postdates it), so
   the archived app cannot be the source of the pkg format either.
### Final 2026-12-10 result: WUP pkg = base pkg patched in place; dig parked

- The BOMBERMAN '94 JP/US bases were downloaded from the CDN. The tkey.txt
  entries are the ENCRYPTED title keys: derive the real key via
  AES-128-CBC(common key, IV = title id, tkey value).
- The base pce.pkg has the IDENTICAL FLIM/FLAN/imag/pat1 structure at
  IDENTICAL offsets as the WUP pkgs, with the same head patterns. The
  captured WUP pkg is therefore the base's own pkg with the injector's
  changes patched in place — the format is Nintendo's, not an injector
  invention.
- Full base-vs-WUP file diff (JP): pce.pkg differs ONLY in length
  (truncated 1048780 -> 524530 = 160 + 2x262144 + 82) plus 8 tiny 20-byte
  patches at 0x92c8 + k*0x10000 (updated hash-tree entries). No FST file
  differs by a whole-ROM amount; the biggest other diffs are
  meta/bootSound.btsnd (450188/477704 bytes) and
  content/snd/common/common.bfsar (49399/67392). Where the R-Type ROM
  actually lands inside the WUP is still unresolved.
- TG16 dig is PARKED per user direction (2026-12-10). Future leads:
  diff bootSound.btsnd/base-vs-WUP against the ROM, or find the UWUVCI
  build the user actually used (the repo snapshot's TG16() copies a
  plaintext BuildPcePkg output, which these WUPs are not).

- **Discrepancy stands**: `UWUVCI.Core/Classes/BuildPcePkg.cs` (clean-room)
  emits `LE u32 size + "pceconfig.bin" + names + two raw ROM sections`; the
  captured WUP pkgs are a different, not-yet-understood format, so TG16
  rebuild parity stays blocked until the real transform is recovered.

## Remaining gaps (Windows VM / future)

- Full WUP rebuild parity (packer, psb.exe alldata rewrite, retroinject
  reference comparison) needs the Windows VM harness.
- GBA `alldata.psb.m` outer archive: still blocked on the per-title seed
  (see DOC-COR-0003).
- TG16 ROM payload transform inside pce.pkg: next reverse-engineering target
  (candidates: MT19937 with an unknown seed/filename, or a rotation scheme).
- Emulator version gap: CDN now serves newer m2engage/hachihachi builds than
  the captured WUPs — parity comparisons must treat emulator contents as
  version-dependent.
