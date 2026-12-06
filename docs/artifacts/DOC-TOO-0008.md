# M4 Tier 3 — N64Converter

**Artifact ID:** `DOC-TOO-0008`
**Owner:** Project maintainers
**Status:** Active
**Date:** 2026-12-06
**Supersedes:** None

## Scope

Tier 3, first item (`PLN-COR-0002`): `N64Converter.exe`, the N64 ROM byte-order normalizer used by the N64 inject workflow.

## Contract

`N64Converter.exe <rom> <base-rom-target>` — reads the user's N64 ROM, detects its byte order from the header magic, and writes the big-endian `.z64` form the VC base expects into `content/rom/`.

## Formats

N64 ROMs are the same data in one of three byte orders (identified by the 4-byte header `0x80371240`):

| Format | Bytes | Magic |
| --- | --- | --- |
| `.z64` (big-endian) | `80 37 12 40` | identity |
| `.n64` (little-endian 32-bit words) | `40 12 37 80` | reverse each 4-byte word |
| `.v64` (byte-swapped 16-bit pairs) | `37 80 40 12` | swap 16-bit pairs per word |

## Managed implementation

`UWUVCI.Core/Classes/N64RomConverter.cs` — `NormalizeToZ64(byte[])` detects the magic and applies the transform. Clean-room from the public N64 ROM byte-order spec (cross-referenced with `docs.rs/n64romconvert`), no dependency.

## Manifest state

The external `N64Converter.exe` remains `blocked` (no pinned source/digest/license) and the managed reimplementation is noted — the same convention as the other reimplemented tools. The *workflow* no longer needs the external binary.

## Evidence

`Tests.Core`: z64 identity, n64→z64, v64→z64, unknown-magic rejection. 31/31 green on macOS via `./build-macos.sh`.
