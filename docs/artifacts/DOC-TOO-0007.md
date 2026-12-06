# M4 Tier 2 — Shared Image/Audio Converters

**Artifact ID:** `DOC-TOO-0007`
**Owner:** Project maintainers
**Status:** Active
**Date:** 2026-12-06
**Supersedes:** None

## Scope

Tier 2 of `PLN-COR-0002` — the shared image/audio converters used across workflows. Resolved by **managed reimplementation**, not by porting the Windows `.exe`s.

**Manifest state:** the reimplemented logic lives in `UWUVCI.Core` (usable cross-platform), but the *external* `.exe`s themselves remain `blocked` in the manifest (no pinned source/digest/license) — matching how the Tier-1 reimplementations (`retroinject`, `changeaspectratio`) are modeled. "Resolved" here means the *workflow* no longer needs the external binary; it does not claim a downloadable artifact exists.

## Tools resolved

| Tool | Managed equivalent | Dependency |
| --- | --- | --- |
| `png2tga` / `jpg2tga` / `bmp2tga` | `ImageConverters.ToTga` | SkiaSharp (MIT) |
| `tga2png` | `ImageConverters.TgaToPng` | SkiaSharp (MIT) |
| `tga_verify` / `--fixup` | `Tga.Validate` / `Tga.Fixup` | clean-room TGA codec |
| `sox` | `BootSoundConverter.Convert` | NLayer (MIT) + clean-room WAV |

## Behavior

- **Raster → TGA** (`png2tga`/`jpg2tga`/`bmp2tga`): Easy2Convert contract `-i <in> -o <out> --width=W --height=H --tga-bpp=24|32 --tga-compression=none` — decode, resize, write uncompressed true-color TGA. The three `.exe`s differ only by input codec; one implementation covers all.
- **TGA → PNG** (`tga2png`): `-i <tga> -o <dir>` — decode uncompressed true-color TGA, write PNG.
- **TGA verify/fixup** (`tga_verify`): structural validation returning `width`/`height`/`depth` tokens on failure, and header rebuild on `--fixup`.
- **boot sound** (`sox`): `sox <in> -b 16 <out.wav> channels 2 rate 48k trim 0 6` — MP3/WAV → 16-bit stereo 48 kHz WAV, 6 s trim. (The follow-up `wav2btsnd` packing step is a separate tool, not in this tier.)

## License note

`SkiaSharp` is MIT; `NLayer` is MIT. The TGA and WAV codecs are clean-room from the public Truevision TGA and RIFF/WAVE specs. Nothing was copied from the Easy2Convert or SoX binaries (both `unresolved` upstream); the conversions are reimplemented from the documented contracts and output format specs.

## Evidence

`Tests.Core` round-trip tests: TGA encode/decode, TGA validation-rejection, png→tga, tga→png, WAV→boot-sound. 27/27 green on macOS via `./build-macos.sh`.
