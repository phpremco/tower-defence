<!-- Round S5 C2: this text belongs at the end of Docs/STATUS.md (after the S5 C section). The agent may not write Docs/. -->

## Round S5 C2: the difficulty inversion on levels 9 and 10, and both levels made long (2026-11-27)

Not committed. All work in the stage, copied back once at the end. **The balance of levels 9 and 10 is NOT done**: the
curator's change of the wave counts (Sparkfield 16 -> 26, Thousand Steps 20 -> 36, Remco: "waves up to 60 are fine")
arrived after four balance steps on the short levels and made every measurement of them history. What is shipped is
the long levels with the inversion's levers in place and one baseline measurement.

### 1. Why Medium was harder than Hard and Psycho

- **Cause.** The frozen formula gives Hard softer walkers than Medium and more coins for them: over a whole level Hard
  carries 0.57 to 0.67 of Medium's walker health per kill coin, on every level from 5 to 10 (`DifficultyScale` 1.074
  against 1.634, count x1.3, income 1.1 against 0.95; Psycho is about Medium's). Hard is the harder cell only through
  what happens **at the gates** (structure damage x2.2 of Medium's, gun wear) and through its **second boss**. On
  Sparkfield and Thousand Steps the first gate stands at 40 % and 35 % of the walk behind one long buildable leg: every
  bot stood its whole defence there, nothing reached a gate, the second boss died in front of the first gate (Core
  Wisp at 0.39 of the road in 58 s, Roller King at 0.34 in 44 s), and what was left of Hard was Medium's health with
  one and a half times the money.
- **Measured** (short levels as round C shipped them, sensible bot, seeds 1-3, health multiples;
  `pressure_rC2_lad1_records.txt`): Sparkfield holds to x1.25 on Medium (2/3), x1.25 on Hard (1/3, start 250), x1.5 on
  Psycho, x2 on Easy. Thousand Steps holds to x1 on Medium (86, 88, 100 % of the base; lost at x1.25), x1.5 on Hard,
  x2 on Psycho, x1.5 on Easy. Traces: `TowerDefenseWorkers/rC2/tr1_w1..4.txt`.
- **Not a bug in one place**: it is the shared scale, which is frozen. So the fix is a level's own lever, built
  generally: **`WaveScriptSpec.WalkerShare`** (per difficulty, default one; `WaveTuning.Apply` then stores the level's
  scalar per difficulty in `LevelDefinition.BalanceTargetScale`, which the solver, the ledger and `BalanceChecks`
  already read per difficulty). A level without one keeps its one-entry scalar: **the wave and level assets of levels
  1 to 8 have the MD5 they had after every step** (16 files), the input hash did not move (`f2c5c157`), and no bar of
  levels 1 to 8 was replayed because no datum of theirs changed.
- **Second finding**: walkers alone do not carry Hard on Thousand Steps (the sensible bot kept 98 to 100 % of the base
  with Hard's walkers at x2 and at x2.3); every multiple that lost the cell had also carried a bigger Roller King into
  the surge. `EarlyBossShare` above one (1.6) put the cell on its bar at once. The same on Sparkfield's Psycho.

### 2. The four balance steps on the SHORT levels (history; they show what each lever does)

| Step | Sparkfield Hard | Sparkfield Psycho | Steps Hard | Steps Psycho |
| --- | --- | --- | --- | --- |
| walkers 1.5 / 1.6 and 2.0 / 2.2 (`_b1`) | sensible 1/3; plans 2/3, 2/3, 0, 0: **on its bar** | sensible 3/3 whole | sensible 3/3 (100, 100, 96 %) | sensible 3/3 (76-88 %) |
| Sparkfield Psycho 2.0; Steps 2.3 / 2.5 (`_b2s`) | not replayed | sensible 2/3 | sensible 3/3 (98-100 %) | sensible 3/3 (66-77 %) |
| Sparkfield Psycho 2.2; Roller King 1.6 / 1.3 (`_b3`) | not replayed | sensible 2/3, plans 3/3 (92-100 %) | sensible 1/3; plans 3/3 (93-99 %), 3/3, 2/3: **on its bar** | sensible 3/3 (62-64 %), best plan whole |
| Sparkfield Psycho 2.4 and Core Wisp 1.5; Roller King Psycho 1.7 (`_b4`) | not replayed | sensible 1/3, plans 3/3 (95-99 %): **on its bar** | not replayed | sensible 3/3 (60-95 %), plans 3/3 (82-100 %): still easy |

Medium and Easy were untouched: Sparkfield Medium 3/3 whole (it flips whole between x1.25 and x1.5: all or nothing in
the boss wave), Thousand Steps Medium 3/3 with 86, 88 and 100 % (on its bar), Easy whole on both.

### 3. The long levels (as shipped)

- **Sparkfield, 26 waves** (was 16): rhythm `PRPPHRPPRPHPRPPHPRPPRHPPHP` (build-up, a peak round 11, the Core Wisp at 14
  on Hard and Psycho, a late climb), raids at 10 and 19 (24 from Medium, 7 from Hard, 16 on Psycho), lightning from
  wave 12, the Brood Mother at 26.
- **Thousand Steps, 36 waves** (was 20): rhythm `PRPPHRPPRPHPRPPHPPRPRHPPRPHPRRPRHPPH` (three climbs), raids at 12, 21
  and 33 (8, 16 and 25 on the higher difficulties), the Roller King at 18 on Hard and Psycho, **the surge at 28 to
  30**, the Brood Mother at 36.
- Budgets, troops and scalars are unchanged (0.8 and 1.25; walkers Sparkfield 1 / 1 / 1.5 / 2.4, Thousand Steps
  1 / 1 / 2.3 / 2.5; early boss Sparkfield Psycho 1.5, Thousand Steps 1.6 / 1.7). **Growth over the long run is
  sane**: the ramp is by a wave's phase, not its number, so wave 35 of 36 walks in where wave 19 of 20 did (Medium
  x3.3), and a rush stays at 128 creatures. No model assumption broke; nothing general was changed for the length.
- **Baseline, sensible bot, x1, seeds 1-3** (`pressure_rC2_long1_records.txt`):

| Cell | Sparkfield (26) | Thousand Steps (36) | Verdict |
| --- | --- | --- | --- |
| Easy | 3/3 whole | 3/3 whole | right (comfortable) |
| Medium | 3/3 whole | 3/3 whole | too easy (Thousand Steps lost its small leak) |
| Hard | 3/3 whole | 3/3 (92-96 %) | too easy |
| Psycho | 1/3 (99 %, w23, w25) | 3/3 (65-90 %) | Sparkfield near its bar for the plain bot, Thousand Steps too easy |

  The longer levels pay more in total (Medium earns 2536 and 3461 coins against about 1700 and 1500 before), so every
  cell moved to the easy side. The levers are the same and the order of the steps in section 2 holds.
- **Energy on the long level**: every run ended with three drones, one of each kind, none doubled (36 waves).
- **Wave preview**: `WavePreviewTests` green on both levels.
- The plans of both levels were searched again on the long data (all four difficulties); **none was played**.
  `skilled_picks.txt` still carries round C's lines for Sparkfield (stale) and none for Thousand Steps.
  `start_money_pins.txt`: Sparkfield Hard 250 and Psycho 520 keep round C's text ("a first step").

### 4. The Tesla on Sparkfield

Not a bot bug. The sensible bot is the frozen "dearest affordable step" buyer: it answers two traits with a counter gun
(plate: Cannon, flyers: Rocket) and otherwise buys what its purse pays at that moment, never saving. A Tesla (140) is
bought only when 140 coins are free above what it holds back for the sky gun: on Psycho (start 520, big bounties) and
in an opening of 370 (Thousand Steps Hard opens Cannon and Tesla). On Sparkfield's 250 and 320 it never has them. The
searched plans can name the Tesla. If the level is to be decided by the Tesla for the plain bot, the lever is a
"bunched runners" counter trait in the bot (a new bot version), not data.

### 5. Stills (`TowerDefenseWorkers/stage/Logs/rC2/`, not in the project)

`c109_overview.png` (game camera, HUD), `c109_whole.png`, `c109_gates_first.png`, `c109_gates_second.png`,
`c109_base.png`, `c109_strike_a.png` to `_e.png` (the level's own strike cell (29,7) beside the first pair, a Gun
Turret and a Tesla in the ring); `c110_overview.png`, `c110_whole.png`, `c110_gates_stair.png`,
`c110_gates_middle.png`, `c110_terrace_gate_bottom.png`, `c110_base.png`, `c110_surge_hud.png` ("SURGE 16 contacts" in
amber under the wave counter). Looked at (overview, whole map, two strike frames, the surge HUD): both maps read
(roads, gates, the terraces as violet strips with cyan outlines; the strike's ring is clear and yellow). Nothing
broken, nothing fixed. The stills were taken before the wave counts changed (the maps are the same). The surge and the
strike were switched on by script, not reached in play: `Tools/PlayTest/skip_wave.cs` no longer compiles
(`LevelContext.SkipWaveRequested` is gone).

### Checks

- Compile clean in the stage and in the open editor after the copy back (the known CS0618 only).
- EditMode on the stage: RoundC2Tests 5/5, RoundCTests 12/12, RoundBTests 14/14, RoundATests 11/11, WaveGrammarTests
  34/34, WaveFormulaTests 11/11, Round88bWaveTests 4/4, Round88hTests 8/8, WavePreviewTests 14/14,
  Continent1ContentTests 11/11.
- Bot runs: 8 + 144 + 123 + 9 + 36 + 24 on the short levels and 24 on the long ones. Remco's save untouched
  (MD5 7f803531a7867697e9d1ef0e204e4145 after every batch).

### Open

1. **Balance of both long levels** (section 3): the scalar for Medium first (both whole), then Hard and Psycho with
   walkers and the early boss. Thousand Steps Psycho was never on its bar; its start money (880, the estimator's) is
   the lever not yet tried.
2. Stills in play (lightning at wave 12, the surge at 28) on the long levels.
3. Row D and the rest of round C's open list.

### Files

New: `Tests/EditMode/RoundC2Tests.cs`; `Tools/PlayTest/rC2_*.md`, `rC2_lightning.cs`, `rC2_surge.cs`,
`pressure_rC2_*`. Changed code: `Balance/WaveScript.cs` (WalkerShare), `Editor/WaveTuning.cs`,
`Editor/LevelSpecs/LevelSpecs.Crystal.07_10.cs`, `Tests/EditMode/RoundCTests.cs` (the wave numbers).
Changed data: `Data/Levels/Level_C1_09`, `Level_C1_10`, `Data/Waves/Waves_C1_09`, `Waves_C1_10`,
`Data/Balance/BalanceCalibration` (stamp), `Tools/PlayTest/Plans` (levels 9 and 10), the reports the solve writes.
