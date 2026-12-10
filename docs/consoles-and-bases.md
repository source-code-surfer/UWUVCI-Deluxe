# UWUVCI-Deluxe — Consoles & Base Games

This document lists every console (injection target) supported by UWUVCI-Deluxe and
every base game (VC base) available for each one.

Data source: the `bases.vcb*` files that the application downloads at runtime from
the `NicoAICP/UWUVCI-VCB` GitHub repository (`Hotbrawl20/UWUVCI-VCB` mirror) and
deserializes via `GameBaseClassLibrary.VCBTool`. The console list is taken from the
`GameBaseClassLibrary.GameConsoles` enum and the main menu (`MenuWindow.xaml`).

---

## Consoles

| # | Console | Menu label | Enum value | Notes |
|---|---------|-----------|------------|-------|
| 1 | Nintendo DS | NDS VC Inject | `NDS` | |
| 2 | Game Boy Advance | GBA VC Inject | `GBA` | Also supports Game Boy / Game Boy Color |
| 3 | Nintendo 64 | N64 VC Inject | `N64` | |
| 4 | Super Nintendo | SNES VC Inject | `SNES` | |
| 5 | Nintendo Entertainment System | NES VC Inject | `NES` | |
| 6 | TurboGrafx-16 / PC Engine | TG16 VC Inject | `TG16` | Also supports TurboGrafx-CD |
| 7 | MSX / MSX2 | MSX VC Inject | `MSX` | Supports MSX and MSX2 games |
| 8 | Wii | WII VC Inject | `WII` | |
| 9 | GameCube | GC VC Inject | `GCN` | Uses Wii base list + Nintendont (no dedicated `.vcb`) |

Every console also offers a **Custom** base option (first entry in its base list),
letting you point at an arbitrary base image instead of one of the built-in VC bases.

---

## Bases

Each base entry has these attributes:

- **Name** — the base game's title.
- **Region** — `JP` (Japan), `US` (North America), or `EU` (Europe/Australia).
- **Title ID** — the Wii U title ID of the Virtual Console release used as the base.
- **KeyHash** — the common-key hash the application uses to resolve the base's title key.

> Region coverage varies per game: some titles only ship one region in the base
> list, most ship JP/US/EU. MSX bases are Japan-only.

### Nintendo DS (NDS) — 36 bases

| Base game | JP | US | EU |
|-----------|---|----|----|
| Fire Emblem: Shadow Dragon | `00050000101b3700` | `00050000101b3800` | `00050000101b3900` |
| Mario Hoops 3-on-3 | `00050000101da100` | `00050000101da200` | — |
| Mario Kart DS | `0005000010195600` | `0005000010195700` | `0005000010195800` |
| Mario Party DS | `00050000101d2200` | `00050000101d2300` | `00050000101d2400` |
| Mario Slam Basketball | — | — | `00050000101da300` |
| Metroid Prime Hunters | `00050000101b3a00` | `00050000101b3b00` | `00050000101b3c00` |
| New Super Mario Bros. | `0005000010195900` | `0005000010195a00` | `0005000010195b00` |
| Picross 3D | `00050000101e6c00` | `00050000101e6d00` | `00050000101e6e00` |
| Super Mario 64 DS | `00050000101c3300` | `00050000101c3400` | `00050000101c3500` |
| The Legend of Zelda: Spirit Tracks | `00050000101b8b00` | `00050000101b8c00` | `00050000101b8d00` |
| WarioWare: Touched! | `00050000101a1e00` | `00050000101a1f00` | `00050000101a2000` |
| Yoshi's Island DS | `0005000010198800` | `0005000010198900` | `0005000010198a00` |
| Yoshi Touch & Go | `0005000010179d00` | `0005000010179e00` | `0005000010179f00` |

### Nintendo 64 (N64) — 23 bases

| Base game | JP | US | EU |
|-----------|---|----|----|
| 1080° Snowboarding | `00050000101a5a00` | `00050000101a5b00` | — |
| Donkey Kong 64 | `0005000010199100` | `0005000010199200` | `0005000010199300` |
| Excitebike 64 | `00050000101e6400` | `00050000101e6500` | — |
| F-Zero X | `00050000101ebb00` | `00050000101ebc00` | — |
| Mario Golf | `00050000101a5800` | `00050000101a5900` | — |
| Mario Party 2 | `00050000101c5c00` | `00050000101c5d00` | — |
| Paper Mario | `0005000010199600` | `0005000010199700` | `0005000010199800` |
| Sin & Punishment | `00050000101b4700` | `00050000101b4800` | — |
| Super Mario 64 | `0005000010199400` | `0005000010199500` | — |
| The Legend of Zelda: Majora's Mask | `00050000101bae00` | `00050000101baf00` | `00050000101bb000` |

### Game Boy Advance (GBA) — 7 bases

| Base game | JP | US | EU |
|-----------|---|----|----|
| Mario & Luigi: Superstar Saga | `0005000010157300` | `0005000010157400` | `0005000010157500` |
| Rockman EXE 4.5 Real Operation | `00050000101c3a00` | — | — |
| The Legend of Zelda: The Minish Cap | `000500001015e300` | `000500001015e400` | `000500001015e500` |

### Nintendo Entertainment System (NES) — 16 bases

| Base game | JP | US | EU |
|-----------|---|----|----|
| Dr. Mario | `0005000010153000` | `0005000010153100` | `0005000010153200` |
| EarthBound Beginnings | — | `0005000010133100` | `0005000010133200` |
| Kirby's Adventure | `0005000010107700` | `0005000010107800` | `0005000010107900` |
| Metal Slader Glory | `00050000101a0700` | — | — |
| Metroid | `000500001012f300` | `000500001012f400` | `000500001012f500` |
| MOTHER | `0005000010133000` | — | — |
| Punch-Out!! | `0005000010108a00` | — | `0005000010108c00` |
| Punch-Out!! Featuring Mr. Dream | — | `0005000010108b00` | — |

### Super Nintendo (SNES) — 21 bases

| Base game | JP | US | EU |
|-----------|---|----|----|
| Donkey Kong Country | `0005000010109400` | `0005000010109500` | `0005000010109600` |
| EarthBound | — | `0005000010133400` | `0005000010133500` |
| Kirby's Dream Land 3 | `0005000010115200` | `0005000010115300` | `0005000010115400` |
| MOTHER 2: Gyiyg Strikes Back! | `0005000010133300` | — | — |
| Super Mario Kart | `000500001010a800` | `000500001010a900` | `000500001010aa00` |
| Super Mario World | `0005000010108e00` | `0005000010108f00` | `0005000010109000` |
| Super Metroid | `000500001010a500` | `000500001010a600` | `000500001010a700` |
| Super Punch-Out!! | `0005000010159000` | `0005000010159100` | `0005000010159200` |

### TurboGrafx-16 / PC Engine (TG16) — 9 bases

| Base game | JP | US | EU |
|-----------|---|----|----|
| BOMBERMAN '94 | `000500001015c900` | `0005000010166d00` | `0005000010166e00` |
| LORDS OF THUNDER | `000500001015d000` | `0005000010167b00` | `0005000010167c00` |
| R-TYPE | `0005000010170800` | `0005000010163200` | `000500001016a500` |

### MSX / MSX2 (MSX) — 3 bases

| Base game | JP | US | EU |
|-----------|---|----|----|
| Castlevania | `0005000010194a00` | — | — |
| Goemon | `0005000010195400` | — | — |
| NEMESIS3 THE EVE OF DESTRUCTION | `0005000010168a00` | — | — |

### Wii (WII) — 9 bases

| Base game | JP | US | EU |
|-----------|---|----|----|
| Rhythm Heaven Fever | `00050000101b0600` | `00050000101b0700` | `00050000101b0800` |
| Super Paper Mario | `00050000101bd000` | `00050000101bd100` | `00050000101bd200` |
| Xenoblade Chronicles | `000500001019d700` | `000500001019d800` | `000500001019d900` |

---

## Totals

| Console | Base count |
|---------|-----------|
| NDS | 36 |
| N64 | 23 |
| GBA | 7 |
| NES | 16 |
| SNES | 21 |
| TG16 | 9 |
| MSX | 3 |
| WII | 9 |
| **Total** | **124** |

GameCube is not counted because it reuses the Wii base list (9 bases) plus a
Nintendont homebrew path and has no dedicated `.vcb` file of its own.

---

## Notes

- The **Custom** base option appears as index 0 in every console's base list.
- Base data lives in `bin/bases/bases.vcb<console>` and is fetched at runtime from
  `https://github.com/NicoAICP/UWUVCI-VCB` (mirrored at `Hotbrawl20/UWUVCI-VCB`).
- `.vcb` files are gzip-compressed .NET `BinaryFormatter` streams of
  `List<GameBases>` (fields: `Name`, `Region`, `Path`, `Tid`, `KeyHash`).
- `Path` is empty in the stock base lists; it is only populated for custom bases.
- GameCube (GCN) maps to the Wii base list in `BaseContainerFrame`:
  `console == GameConsoles.GCN ? GameConsoles.WII : console`.
