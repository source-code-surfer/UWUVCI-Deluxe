# The `uwuvci` CLI

**Artifact ID:** `DOC-TOO-0010`
**Owner:** UWUVCI maintainers
**Status:** Active
**Date:** 2026-12-06
**Supersedes:** `DOC-COR-0005` (this is the M5 CLI deliverable)

## Purpose

`uwuvci` is the M5 primary user-facing surface: a cross-platform CLI that drives the
injection workflows through the existing `UWUVCI.Application` ports, with no WPF or
platform-UI types. It is the automation and batch-injection foundation, and it is what
the future GUI will bind to.

## Commands

```
uwuvci help
uwuvci list
uwuvci download --title-id <id> --ckey <common-key> [--tkey <title-key>]
uwuvci inject  --console <c> --rom <rom> --base <dir>
uwuvci pack    --name <n> --console <c> --base <dir>
```

- `download` uses the managed `WiiUCdnDownloader` + `WiiUDecryptor` (no keys persisted).
- `inject` wires `NESSNES` (nes/snes), `InjectRom` (n64), `TG16`, `MSX` today; remaining
  consoles are gated on a known-good base fixture.
- `pack` is stubbed until a base + known-good fixture exists to verify output.

## Composition

`UWUVCI.Cli/CliComposition.cs` implements all 16 `UWUVCI.Application.Ports` interfaces
as concrete cross-platform adapters (real filesystem, `Process`-based `IToolRunner`,
managed downloader/decryptor). It is the model for the future GUI-composition layer.

## Status

- Build + run green on macOS (`list`, `help` verified; `download` verified against the
  real CDN earlier via `UWUVCI.Download`).
- `inject`/`pack` are wired but produce injected output only once known-good per-console
  fixtures are supplied (`DOC-TOO-0009`).
