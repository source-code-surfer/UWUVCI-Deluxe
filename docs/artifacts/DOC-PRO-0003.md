# Building on macOS

**Artifact ID:** `DOC-PRO-0003`
**Owner:** Project maintainers
**Status:** Active
**Date:** 2026-12-06
**Supersedes:** None

## One-command build + test

```bash
./build-macos.sh            # build the solution + run both test suites
./build-macos.sh build      # build only
./build-macos.sh test       # run tests only (assumes a prior build)
```

This drives `UWUVCI.MacOS.slnx`, which contains the **cross-platform** subset:

- `UWUVCI.Core` — clean-room reimplementations (RetroInject, ChangeAspectRatio, RpxCompression, N64FrameLayoutPatcher, Dol, pce/pkg builders).
- `UWUVCI.Application` — ports + `Managed/` downloader/decryptor (`WiiUCdnDownloader`, `WiiUDecryptor`).
- `UWUVCI.Tools` — tool manifest resolution.
- `UWUVCI.Download` — `uwuvci-download <title-id>` console (fetches + decrypts a Wii U base).
- `UWUVCI.Parity` — `uwuvci-parity <tool> ...` SHA-256 diff runner.
- `Tests.Core`, `Tests.Tools`, `ToolInvocationCapture` — test harnesses.

## Excluded (Windows-only / legacy)

- `UWUVCI AIO WPF` (`net10.0-windows`, WPF shell) — build on Windows.
- `Tests/UWUVCI.RegressionTests.csproj` (`v4.8` legacy) — superseded by `Tests.Core`.

## Prereqs

- .NET SDK 10 (`/usr/local/share/dotnet/dotnet` on this Mac; the helper script adds it to PATH).
- No native compilers, NuGet network access, or Windows tooling required for the macOS subset.

## Reproducing a real base (optional, runtime-only)

```bash
UWUVCI_CKEY='<wii-u-common-key>' UWUVCI_TKEY='<title-key>' \
  dotnet run --project UWUVCI.Download/UWUVCI.Download.csproj <title-id>
```

Output lands under `uwuvci-download-<title-id>/decrypted/` (gitignored). See `DOC-PRO-0002` for the downloader/decryptor details and `DOC-TOO-0006` for Windows-based parity, which still requires the Windows reference `.exe`s.
