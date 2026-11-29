# Round S5 M6 handover (2026-11-29)

Read `rM6_status_section.md` first, then `rM5c_handover.md` for what came before.

- **State.** Nothing committed. **Not copied back** (12 red tests, see Tests). The stage editor (PID 91392) is left
  running so the reds can be fixed on the stage. Copy-back: last line.
- **This round**: levels 18 Molten Stair, 19 Kestrel Drop and 20 Drillhead Prime imported without the full
  generator (`TowerDefenseWorkers/rM6/m1..m6_*.py`, `Tools/PlayTest/Scripts/ApplyRoundM6.cs`); new views
  `RouteSpanView`, `BurrowSpotView`, `WeakPointView`; the Gravemaw in a campaign level; the story rulings of
  2026-11-28; balance import round (scalars 1.65 / 2.0 / 1.8); stills, Delta E, tests. Details: status section 1-5.
- **Handover between agents**: the first M6 agent was stopped at the very end (model switch) while its final test
  run was still going; a second agent let it finish, wrote sections 4 and 6 of the status section and this file.
- **Open for the curator** (FLAGGED, from status section 3):
  1. The Gravemaw at Drillhead Prime cannot be beaten by the bot: wave 60's health factor (3.08 on Medium at scalar
     1.8) makes its bar about 122k. Re-run the finale probe on the real level or give the boss a factor per
     difficulty (`BossDefinition.DifficultyHealth`); that moves `FinaleModel`, its report and `ContinentFinaleTests`.
  2. Molten Stair Medium loses to the Roller King only (ladder holds it at 7727); the bot never rolls a Lava Ball.
     Hard earns about twice Medium's kill money and sweeps.
  3. Test edit `WaveFormulaTests.TheLastBoss_GrowsWithTheLevel`: a level whose last wave is a continent boss's is
     left out (dated comment).
  4. Pin updates (dated comments): `RoundCTests` (Drillhead Prime carries five events), `WaveGrammarTests` (Molten
     Stair and Kestrel Drop write their own surprise).
  5. Not built: new boss barks and ORA's last-burrow warning (need new `BossMoment`s); `Dlg_Intro_Gravemaw` keeps
     ORA's old line; the boss's Codex text describes the old fight; guns do not shoot the cameo; no HUD line "the
     span falls in N waves" (`CountdownWaves` is 0 on level 19).
  6. Looks: the ravine of 19 and the pit of 20 are dark ground with glowing seams, not holes; the cameo body is dark
     on the night ground.
  7. Calibration stale (new levels, new waves); not re-stamped.
- **Added by the second agent** (status sections 4 and 6):
  8. `Theme_C1_19` points at `Environment_C1_17` (Ember Shelf's ground variant): level 19's look names no ground
     layer, so `ProjectGenerator.WriteEnvironmentVariant` keeps whatever the theme held. Red in `EnvironmentArtTests`.
  9. Eleven more reds on levels 18 and 19 (scalar floor and falling pressure on 18, mirror fairness on 18, authored
     nest, second line, kill zone, fronts and raids on 19, Gravemaw reach, GroundDrone before Lichen Terraces).
     None is a clear pin of M6's intended data; none was edited.
  10. Stills: 18-20 each sit within Delta E 3.5 of an earlier level (17, 7, 11); layout and set pieces tell them
      apart. The spans of 19 hardly read (whole vs cracking vs fallen), the lava fall reads as pillars.

## Tools

`TowerDefenseWorkers/rM6/`: `m1_specs.py`, `m2_levels.py`, `m3_ladder.py`, `m4_rules.py`, `m5_boss.py`,
`m6_look.py` (the edits), `apply.sh` / `apply_*.out`, `regen.sh` / `regen*.out`, `waves.sh`, `ladder_*.out`,
`play.sh <name> <units>` / `play_*.out`, `tests.sh @classes.txt` (125 classes), `tests_b1..b3.out`,
`tests_final.out`, `contact.py`, `c1_contact.png`, `sheet_a..d.png`, `overviews/`, `delta_e.txt`, `stills_*.out`,
`table_add1.txt` (the 51 keys of `en.data.txt`), `md5_data_start.txt`. In the stage: `Tools/PlayTest/rM6_stills.sh`
with `rM6_spots.cs` and `rM6_arg.txt`, `Tools/PlayTest/Scripts/ApplyRoundM6.cs`, `pressure_rM6_*` records; stills in
`stage/Logs/rM6/`.

**Never run** `stage.sh make` before the copy-back is confirmed below, `PlanSearchTests`, the full generator, the
full EditMode suite or "Tools/Generate/Localisation Tables".

**Tests**: 125 classes one by one, 1224 passed, 12 failed, 53 known skips (TowerParityTests 51, Round66Tests 1,
CombatRulesTests 1). The reds are listed in status section 6. Stage console not read.

**Not copied back (2026-11-29 about 00:10): 12 red tests on the stage. Project files newer than the stage in Assets,
Tools, ProjectSettings: none. Project files to delete: none.**
