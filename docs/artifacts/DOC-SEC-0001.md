# DOC-SEC-0001: Tool vs Base Acquisition Model

**Artifact ID:** DOC-SEC-0001
**Owner:** UWUVCI maintainers
**Status:** Active
**Date:** 2026-12-05
**Supersedes:** None

## Purpose

Separate two genuinely different acquisition paths that M1 accidentally conflated:

1. **Tool acquisition** — external executables (`.exe`/`.dll`/`.jar`) downloaded post-install.
2. **Base acquisition** — user-keyed VC base downloads that are a core, user-driven feature.

The distinction matters for supply-chain, copyright, and parity: the tool path must be pinned and fail-closed; the base path must remain user-authenticated, with responsibility for content on the user.

## Tool acquisition (fail-closed, manifest-pinned)

- Source: `getDownloadLink(name, true)` → `DownloadTool`.
- Rule: resolve **only** from `manifest/tool-manifest.json`; reject unlisted origins; verify SHA-256; no mutable `master`/Azure/`backupulr` URLs; no same-mirror MD5.
- `blocked` entries with no approved digest cannot be downloaded.
- This is what M1 correctly established and what `DownloadTool` must keep.

## Base acquisition (user-keyed, integrity-checked)

- Source: `getDownloadLink(name, false)` → `DownloadBase`.
- Design: the user supplies their own legal **title key** and **common key** from their own console/copy; the software downloads the requested VC base using those keys.
- Copyright: responsibility remains with the *user*, who must provide legal keys. This is core injector functionality, not a project redistribution of content.
- Supply chain: the download itself should still be **integrity-checked** (digest of what arrives) and sourced from a documented endpoint, but it is **not** subject to the "no mutable URL ever" rule that governs tools.

## Correct behavior (the fix)

- `download link` resolution must branch on `tool`:
  - `tool == true` → manifest-only, fail-closed (keep M1 behavior).
  - `tool == false` → restore the key-authenticated base URL flow (VCB/`Net6/` naming, `MacLinuxHelper` VM/Wine handling), with integrity verification added rather than removed.
- `DownloadTool` stays fail-closed against the pinned manifest.
- `DownloadBase` is restored as a user-keyed download (this unblocks real-RPX parity by allowing the software to fetch a base with the user's keys).

## Relationship to parity

A real `.rpx` lives inside the downloaded base (`baseRomPath/code/*.rpx`). Restoring `DownloadBase` is the legitimate way to obtain that RPX for parity tests, using the user's own keys, without the project redistributing bases.
