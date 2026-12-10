# UWUVCI-Deluxe — Parity Fixture List

Games to inject, one per (console, region-that-exists, base-class). Base-class is
`typical` (most common code path) or `edge` (a distinct structural path: RTC, CD,
MSX2, special mapper, larger ROM, single-region). Every game is a known-`Works`
entry from the UWUVCI-PRIME compatibility data, and its base is a real entry in the
`bases.vcb*` files (documented in `consoles-and-bases.md`).

Region codes follow the `.vcb` data: `US` = USA, `JP` = Japan, `EU` = Europe/Australia.

---

## NDS — 5 fixtures

| Fixture | ROM to inject | Base game | Base region | Status |
|---|---|---|---|---|
| Typical JP | New Super Mario Bros. (JP ROM) | New Super Mario Bros. | JP | todo |
| Typical US | New Super Mario Bros. (US ROM) | New Super Mario Bros. | US | captured: ROM + WUP (base CONFIRMED NSMB US 10195a00) |
| Typical EU | New Super Mario Bros. (EU ROM) | New Super Mario Bros. | EU | captured: ROM + WUP (base CONFIRMED NSMB EU 10195b00) |
| Edge single-region | Mario Slam Basketball (EU ROM) | Mario Slam Basketball | EU | captured: ROM + WUP (base is a US NDS base, not Slam EU; NSMB US or WarioWare US - resolve at parity rebuild) |
| Edge NDS-specific | (any DS download-play/touch title) | WarioWare: Touched! | US | captured: ROM + WUP (base CONFIRMED WarioWare US 101a1f00) |

## N64 — 4 fixtures

| Fixture | ROM to inject | Base game | Base region |
|---|---|---|---|
| Typical JP | Super Mario 64 (JP ROM) | Super Mario 64 | JP |
| Typical US | Super Mario 64 (US ROM) | Super Mario 64 | US |
| Edge larger ROM JP | Donkey Kong 64 (JP ROM) | Donkey Kong 64 | JP |
| Edge larger ROM US | Donkey Kong 64 (US ROM) | Donkey Kong 64 | US |

## GBA — 5 fixtures

| Fixture | ROM to inject | Base game | Base region | Status |
|---|---|---|---|---|
| Typical JP | The Legend of Zelda: The Minish Cap (JP) | The Legend of Zelda: The Minish Cap | JP | todo |
| Typical US | The Legend of Zelda: The Minish Cap (US) | The Legend of Zelda: The Minish Cap | US | captured: ROM + verified WUP |
| Typical EU | The Legend of Zelda: The Minish Cap (EU) | The Legend of Zelda: The Minish Cap | EU | captured: ROM + verified WUP |
| Edge RTC | Rockman EXE 4.5 Real Operation (JP) | Rockman EXE 4.5 | JP | captured: ROM |
| Edge RTC full | any RTC-having GBA title (US) | Mario & Luigi: Superstar Saga | US | todo |

Captured artifacts live in `.parity-shared/gba/` (git-ignored):
- `rom/` — Minish Cap EU/US + Rockman EXE 4.5 (JP), console-verified dumps.
- `verified-wup/` — `[WUP][GBA] Minish Cap EU` and `[WUP][GBA] Minish Cap USA`,
  installed and verified working on the console. Bases identified as Minish Cap VC
  EU `000500001015e500` and US `000500001015e400` (see `.parity-shared/gba/README.md`
  for the evidence; the WUP title ids themselves are random per injection).
- Parity reproduction: inject the same ROM into the same base with the current
  code (Windows VM harness), then compare `.app` hashes against `verified-wup/`.
  Blocked on: the two GBA base downloads (CDN download needs the user's title
  key + Wii U common key) and the Windows VM.

## NES — 5 fixtures

| Fixture | ROM to inject | Base game | Base region |
|---|---|---|---|
| Typical JP | Metroid (JP ROM) | Metroid | JP |
| Typical US | Metroid (US ROM) | Metroid | US |
| Typical EU | Metroid (EU ROM) | Metroid | EU |
| Edge special mapper | Metal Slader Glory (JP ROM) | Metal Slader Glory | JP |
| Edge JPN-only | MOTHER (JP ROM) | MOTHER | JP |

## SNES — 5 fixtures

| Fixture | ROM to inject | Base game | Base region | Status |
|---|---|---|---|---|
| Typical JP | Super Mario World (JP ROM) | Super Mario World | JP | todo |
| Typical US | Super Mario World (US ROM) | Super Mario World | US | todo |
| Typical EU | Super Mario World (EU ROM) | Super Mario World | EU | todo |
| Edge JP | Kirby's Dream Land 3 (JP ROM) | Kirby's Dream Land 3 | JP | captured as USA instead: ROM + WUP (base CONFIRMED DKC US 10109500; manual byte-identical) |
| Edge US | Super Punch-Out!! (US ROM) | Super Punch-Out!! | US | captured: ROM + WUP (base CONFIRMED DKC US 10109500; manual byte-identical) |
| Extra | Super Punch-Out!! (EU ROM) | Super Punch-Out!! | EU | captured: ROM + WUP (base CONFIRMED DKC EU 10109600; manual byte-identical) |

## TG16 — 4 fixtures

| Fixture | ROM to inject | Base game | Base region | Status |
|---|---|---|---|---|
| Typical JP | R-TYPE (JP HuCard) | R-TYPE | JP | captured: ROM + WUP (base CONFIRMED BOMBERMAN '94 JP 1015c900; manual byte-identical) |
| Typical US | R-TYPE (US HuCard) | R-TYPE | US | captured: ROM + WUP (base CONFIRMED BOMBERMAN '94 US 10166d00; manual byte-identical) |
| Edge CD | a TurboGrafx-CD image (if available) | LORDS OF THUNDER | US | todo |
| Edge CD JP | a PC Engine CD image (if available) | LORDS OF THUNDER | JP | todo |

## MSX — 3 fixtures

| Fixture | ROM to inject | Base game | Base region |
|---|---|---|---|
| MSX1 typical | Nemesis (JP MSX ROM) | NEMESIS3 THE EVE OF DESTRUCTION | JP |
| MSX2 edge | Goemon (JP MSX2 ROM) | Goemon | JP |
| MSX1 alt | Castlevania (JP MSX ROM) | Castlevania | JP |

## WII — 5 fixtures

| Fixture | ROM to inject | Base game | Base region |
|---|---|---|---|
| Typical JP | Rhythm Heaven Fever (JP Wii ISO) | Rhythm Heaven Fever | JP |
| Typical US | Rhythm Heaven Fever (US Wii ISO) | Rhythm Heaven Fever | US |
| Typical EU | Rhythm Heaven Fever (EU Wii ISO) | Rhythm Heaven Fever | EU |
| Edge larger JP | Xenoblade Chronicles (JP Wii ISO) | Xenoblade Chronicles | JP |
| Edge larger US | Xenoblade Chronicles (US Wii ISO) | Xenoblade Chronicles | US |

## GameCube — 2 fixtures

| Fixture | ROM to inject | Base game | Base region |
|---|---|---|---|
| Single-disc | any clean single-disc GC ISO | (reuses Wii base list) + Nintendont | US |
| Two-disc | a two-disc GC game (both discs) | (reuses Wii base list) + Nintendont | US |

---

## Totals

| Console | Fixtures |
|---|---|
| NDS | 5 |
| N64 | 4 |
| GBA | 5 |
| NES | 5 |
| SNES | 5 |
| TG16 | 4 |
| MSX | 3 |
| WII | 5 |
| GameCube | 2 |
| **Total** | **38** |

(Count rises to ~40–44 if you add the TG-CD second disc, a Wii EU Xenoblade, and
a second GC two-disc confirmation.)

---

## Why this shape

- One representative per **console × region × code-path** proves byte-parity of the
  deterministic tooling. Adding more bases per region does not add evidence, because
  the transformations branch on *structure* (RTC, CD, MSX2, mapper, disc count), not
  on which specific game is inside.
- `typical` vs `edge` deliberately picks the two most-divergent structural paths per
  console so each fixture is a distinct branch, not a duplicate.
- GameCube is covered separately because it reuses the Wii base list plus Nintendont
  and has no `.vcb` of its own.
