<!-- S5 round M4: this text belongs in Docs/LEVEL_GUIDE.md, after "Lengthening a level, and the roster a cell is measured with (S5 round C5)". The agent may not write Docs/. -->

## Levels 11 to 14, and what a level spec can now say (S5 round M4)

### New in a level spec

- **Bare ground** (`ForwardDefenceSpec.BareGround`, pairs of corner cells): ground no tower stands on. It is closed
  ground (`RoadLayout.Sealed`, written as cleared cells), so kill zones, gun ground and the largest-zone check leave it
  out without a rule of their own; ore never lands on it. A level without it runs no new code.
- **A troop's last wave** (`Join(..., lastWave:)`): the troop walks up to that wave and no longer (acts in long levels).
- **Authored groups and their escort** (`WaveScriptSpec.AuthoredShare`, default 1): the most of a wave's budget its
  authored groups take from the front. At 1 a group that costs the whole budget is the whole wave (levels 1-10). The
  curator's ruling for 11-20: 0.6 (`LevelSpecs.AuthoredEscortShare`), so 40 % of the wave still walks as escort. Set on
  Basalt Gate (the procession) and Longshot Mesa (the plug, the two-leg wave).
- **A story line on a road that opens or closes** (`StorySpec { Kind = "RouteChanged", Road = n }`): speaks on
  whatever wave that is on the difficulty played. **The HUD counts it down in words** on the last
  `RouteScheduleSpec.CountdownWaves` waves ("Road breaks in 2 waves", "Road falls next wave"; keys `hud.route_*`).
- **A landmark** (`LookSpec.Landmark`: mesh name among the set's landmarks, cell, scale, yaw, `ClearCells`, light):
  written to `LevelDefinition.Landmarks`, placed by `LandmarkBuilder`. Its ground (cells within `ClearCells`) is closed
  to towers, rock and ore, and every decor builder keeps clear of it (`StructureClearance`). Written unmirrored; a
  flipped map stands it on the mirrored cell. A cell outside the field is allowed (the frozen fall stands against the
  north wall). Keep it off the middle of high ground a gun is meant to use.
- **A look's own ground and mist**: `GroundLayer` / `AltLayer` take a tiling set of the continent or a full path
  (`Env/NorthernCrown/Tiling/North_Snow`); `Mist = "none"` is a mist variant without layers (an empty reference would
  draw the painted mist); `MistStrength` scales the sheets' alpha.

### The four levels (first values; only a Medium smoke was played)

| # | Level | Map | Waves | Scalar (first guess) | Start money E/M/H/P | Medium smoke, sensible bot, seed 1 |
| --- | --- | --- | --- | --- | --- | --- |
| 11 | Basalt Gate | one road, five gates in series, bare lead-in | 24 | 1.45 | 300 / 360 / 470 / 1130 | **lost on wave 22**, base 0 / 800 |
| 12 | Ironback Pass | two fronts, flipped, two ice sheets | 30 | 1.8 | 280 / 340 / 420 / 1030 | won, base 800 / 800 |
| 13 | Longshot Mesa | one road in three columns round two mesas | 28 | 1.7 | 320 / 390 / 470 / 1160 | won, base 800 / 800 |
| 14 | Hollow Strata | three fronts, a nest per element | 34 | 2.05 | 320 / 380 / 470 / 1170 | **lost on wave 22**, base 0 / 800 |

The scalar's first guess is the mean scalar per length of levels 7-10 (0.97 at 16 waves) times waves / 16
(`wave_tuning.txt`). Start money is `StartMoneyEstimator`'s, written once. Nothing here is balanced: the ladder
(section above) is the next step, and two of the four first guesses are too hard for the sensible bot on Medium.

### Looks: what was learnt

- A point light at a landmark does not show on the ground (the ground does not take additional lights): a landmark
  must read by its own albedo and emission against the level's ground.
- A road must be visibly darker or lighter than the ground under the level's own light and mist: check an overview
  still, not the hex values (Ironback Pass's first road tint vanished in the snow; `#4A4F5A` reads).
- A sun below about 20 degrees leaves flat ground dark, whatever the light's strength.
- The contact sheet (`rM4_stills.sh` for every node, then the 5 x 3 sheet) is the check; the mean field colour of
  neighbours should differ by Delta E 12 or more.
