# Per-Console Test Fixture Requirements

**Artifact ID:** `DOC-TOO-0009`
**Owner:** UWUVCI maintainers
**Status:** Active
**Date:** 2026-12-06
**Supersedes:** None

## Purpose

Tell the fixture provider exactly what base + input to supply per console so a
known-working injected output can be reproduced and a test framework built around it.
Everything below is the *base* layout (`baseRomPath` after a Wii U VC base is
downloaded + decrypted) plus the user input (ROM/config), derived from the current
`UWUVCI.Application.InjectionOperations` call sites.

## NES / SNES

- Base layout: `code/*.rpx` (one RPX), `code/app.xml`, `code/cos.xml`, `meta/*`.
- User input: `.nes` (header stripped before inject for SNES `.sfc`/`.smc`).
- Key transform: `NESSNES` → `wiiurpxtool -d` → `retroinject` (or managed
  `RetroInject`) → `wiiurpxtool -c`; RPX section deflate/inflate via `RpxCompression`.
- Parity target: decompressed RPX + a real NES ROM; diff injected RPX byte-for-byte
  against the reference `retroinject`/`wiiurpxtool` output.

## N64

- Base layout: `content/rom/*` (the base ROM), `content/config/*.ini` (per-ROM INI),
  `content/FrameLayout.arc`.
- User input: `.n64`/`.v64`/`.z64` (byte order normalized by `N64RomConverter`).
- Key transform: `N64RomConverter.NormalizeToZ64` → `InjectRom` (copy into the rom
  slot) → `N64FrameLayoutPatcher` for widescreen/dark-filter.
- Parity target: a real N64 base + ROM; diff the normalized ROM and patched FrameLayout.

## GBA

- Base layout: `content/alldata.psb.m` + `content/alldata.bin` (MArchive/PSB).
- User input: `.gba` ROM.
- Key transform: `GBA` → `psb.exe` (inject ROM into `alldata.psb.m` `system/roms`).
- Parity target: `alldata.psb.m` + `.gba`; verify `system/roms` replaced.
- Note: this is currently blocked (outer archive uses a per-title seed; see DOC-COR-0003).

## NDS

- Base layout: `content/0010/rom.zip` (contains `WUP` file), `content/0010/configuration_cafe.json`.
- User input: `.nds`/`.srl`.
- Key transform: `NDS` → unpack `rom.zip` → inject → re-pack; update the cafe JSON.
- Parity target: `rom.zip` + a real `.nds`; diff unpacked/re-packed ROM bytes.

## TurboGrafx-16 / PC Engine

- Base layout: `content/pceemu/pce.pkg`.
- User input: `.pce`/`.cue` (TG16) / Turbo CD image.
- Key transform: `TG16` → `BuildPcePkg`/`BuildTurboCdPcePkg` (rebuild `pce.pkg`).
- Parity target: `pce.pkg` + a real PCE ROM; diff rebuilt pkg structure.

## MSX

- Base layout: `content/msx/msx.pkg`.
- User input: MSX ROM.
- Key transform: `MSX` → rebuild `msx.pkg`.
- Parity target: `msx.pkg` + a real MSX ROM.

## Wii / GameCube

- Base layout: `sys/main.dol` (+ forwarder base), `files/*` under a base, `meta/meta.xml`.
- User input: Wii ISO/WBFS/GCZ ROM (and optional GCT / C2W config).
- Key transform: `wit`/`nfs2iso2nfs` (external-spawn) + `PatchDol`/DOL patching.
- Parity target: a real Wii/GC base + ISO; diff ISO/DOL after `wit`/DOL patch.

## What to provide (per console)

For each console you can retrieve, supply:
1. The **decrypted base** (the `code/`/`content/`/`meta/`/`sys/` tree, NOT the encrypted `.app`/`.h3`).
2. One **known-good ROM** + its **expected injected output** (the reference output you know is working).
3. The **title ID + region** of the base (for provenance/parity mapping).

No keys/ROMs are committed; they stay runtime-only fixtures under `uwuvci-*` (gitignored).
