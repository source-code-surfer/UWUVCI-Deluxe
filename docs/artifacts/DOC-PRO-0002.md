# Cross-Platform Wii U Base Downloader and Decryptor

**Artifact ID:** `DOC-PRO-0002`
**Owner:** Project maintainers
**Status:** Active
**Date:** 2026-12-05
**Supersedes:** None

## Purpose

Brings the Wii U base downloader and decryptor to macOS (and Linux) as managed, cross-platform code, replacing the two Windows-only external assemblies (`WiiUDownloaderLibrary.dll` and `CSharpDecrypt.dll` / `CDecryptSharp`).

This unblocks obtaining a **real base** (and its `code/*.rpx`) locally, which is the prerequisite for byte-for-byte parity of the RPX patchers (`RetroInject`, `ChangeAspectRatio`, `wiiurpxtool`).

## Acquisition model

See `DOC-SEC-0001`. Base acquisition is **user-key-authenticated**: the user supplies a title key and the Wii U common key from their own console/copy, and responsibility for any copyright concern rests on the user. This is core injector functionality, not a project redistribution of content.

## Components

- `UWUVCI.Application/Managed/WiiUCdnDownloader.cs` — `IDownloadProvider`; fetches `tmd`, `cetk` (or generates a fake ticket for GAME/DEMO/DLC), and all `.app`/`.h3` content from Nintendo's CDN via `HttpClient`.
- `UWUVCI.Application/Managed/WiiUDecryptor.cs` — `IDecryptRunner`; recovers the title key (AES-128-CBC), decrypts content 0 (the FST), parses the FST, and extracts every file into `code/`/`content/`/`meta/`.
- `UWUVCI.Application/Managed/WiiUTmd` / `WiiUContentRecord` — TMD parsing.
- `UWUVCI.Download/` — cross-platform console harness (`uwuvci-download <title-id>`) reading keys from `UWUVCI_CKEY`/`UWUVCI_TKEY` only.

## Verification

- Unit: `Tests.Core` `TestWiiUTmdParse` (22/22 green).
- End-to-end (runtime, macOS): downloaded and decrypted **Dr. Mario US** (`0005000010153100`) and produced a valid, real **`code/WUP-FB5E.rpx`** (2,973,248 bytes, ELF magic `7F 45 4C 46`).

## Known limitation

Localized `content/ERR.msbt/VCM.msbt/...` directory paths nest recursively (directory-stack pop is near-correct but not exact for some directories). This does **not** affect `code/*.rpx` or the parity-critical files. To be fixed if the full content tree is needed.

## License note

The decrypt algorithm was reimplemented clean-room from the published Wii U binary-format facts (TMD/ticket layout, AES-CBC, SHA-1). The GPLv3 reference (`VitaSmith/cdecrypt`) and the reference NuGet (`CDecryptSharp` 1.0.4) were read only to confirm the byte-level spec, never copied.
