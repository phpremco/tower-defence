<!-- Round S5 M6: belongs at the end of Docs/STATUS.md. The agent may not write Docs/. -->

## Round S5 M6: levels 18-20 imported, the Gravemaw closes the continent (2026-11-28)

Not committed. Copy-back: see the last lines of `rM6_handover.md`. `LevelSpecs.Crystal` holds twenty levels;
`CrystalDrafted` is empty. Levels 1-17: wave, level and dialogue assets byte-identical, except the two hand edits of
section 5 (`Level_C1_08.asset`, one line of `en.data.txt` for level 9).

### 1. What was built

**18 Molten Stair** (40 waves, one road in a Z, lava channels along the Stair, bare shoulders). Ground layer `Ember`,
its own pale ash road (`RoadTint`, `RoadLift`), the **lava fall** (`LavaFall`, art of the S5 inventory) standing in
the north channel at (27,16) where it takes no build cell. Four dialogues (`Dlg_L18_Start`, `_Ball`, `_Rollers`,
`_Won`), reward the R.A.T. ("Dropped from the mothership"). Data bent to rules: the Rollers of wave 26 break out of
the lava channel's nest (a surprise comes out of a surprise point; ORA's line says "out of the north channel"), the
Emberbats' own delay is 3 s (8 s left the field silent for 16-18 s on nine waves: the files are out in 4 s).

**19 Kestrel Drop** (50 waves in five acts, two roads over a ravine, the north road closes on wave 35). New, view
only: `RoadSpan` on the level, `SpanSpec` in the spec, **`RouteSpanView`**: a span on each road over the ravine
(`Span_Intact`), the north one `Span_Cracking` from wave 27 (the route's warning) and `Span_Collapsed` with dust, a
camera kick and a black sheet over the road from wave 35. The banks beside both crossings are bare ground in the
layout (12 cells, far from every gate; **the layout fingerprint of level 19 moved**) and are drawn as ravine
(`ProjectGenerator.ApplySpanShoulders`; `LevelDefinition.FloodKind`: a flooded cell is drawn as the liquid next to
it, water for level 8 as before). The dusk sky (`LookSpec.SkyMap` "C1_Dusk"). Seven dialogues; `Dlg_L19_SpanFalls`
is a `RouteChanged` row, `Dlg_L19_Quake` is not written (specs v2: no quake here). Easy's default flank of waves 37
and 42 is written away (it came down the closed road).

**20 Drillhead Prime** (60 waves in six climbs, two roads round the drill pit, four gate groups, the finale).
- **The Gravemaw is in a campaign level for the first time**: a boss the bestiary does not list now has its stats in
  the wave solve (`ProjectGenerator.Waves.cs`; before, the last wave came out without it, in silence).
- **Burrow spots** written from the spec (`LevelDefinition.BurrowSpots`, four cells on the north road).
- **`BurrowSpotView`** (Bosses): a surfacing rock on every spot from wave 1 (`SurfaceRock_Dormant`, flat on the
  road), survey stakes round it, three hazard beacons round the colony rig (pulsing); a spot heaves and pulses
  (`_Telegraph`) when `BurrowSignature.SurfaceAnnounced` names it and lies burst (`_Burst`, cooling) once the boss
  is up (`BurrowSignature.Surfaced`, new event), then closes again.
- **The cameo has a body** (wave 29): the level's `BossCameo` event heaves the rock, the Gravemaw's model rises out
  of it, stands its seconds and sinks (`BossDirector` -> `BurrowSpotView.ShowCameo`). View only: guns do not aim at it.
- **`WeakPointView`** (the curator's ruling after M3): while the window is open, a pulsing amber light on the gland
  (bone `WeakPoint`) and an amber ring on the ground under the boss that tightens as the window runs out; white
  flash when the window is broken.
- **The boss stands exposed** (`BurrowSignature.Exposed`): on a level with spots it holds its `Exposed_Loop` take
  where it came up for as long as the window is open (a mine's stun lengthens the window instead of a second
  stand-still), then walks to the road. Level 6's Gravemaw has no spots and is unchanged.
- **Tremor schedule** as specced: quakes on 8, 20 (with the crack cell at the pit's rim), 40 and 52 (strength 1),
  the cameo on 29. Night sky "C1_Night", ground layer `Drillpan`, no mist.
- Six dialogues (`Dlg_L20_Start`, `_Tremor`, `_Quake2`, `_Cameo` on the wave after the cameo, `_Down` with ORA's
  "Not zero.", `_Won`). `Dlg_L20_Boss` is not written.

### 2. Balance, import round (sensible bot, seed 1, x1; `pressure_rM6_e_records.txt`)

Scalars (`wave_tuning.txt`): C1_18 **1.65**, C1_19 **2.0**, C1_20 **1.8** (first guesses 2.25 / 2.8 / 3.4 by the
length rule lost every game before wave 30; the rule overshoots at 40-60 waves). Start money by the estimator
(E/M/H/P): 18 420/510/600/1540, 19 390/470/560/1440, 20 420/510/600/1550. `StairWalkers` Hard 1.35, `DrillWalkers`
Hard 0.85. Ladder (`StairLastBoss` 1/1.345/1/1.86, `KestrelLastBoss` 1/1.3/1.07/1.79): 17 3979/7727/7743/19270,
18 4037/7756/7824/19305, 19 4210/7820/7850/19378 (flying bosses read as walking ones).

| Level | Medium s1 | Hard s1 |
| --- | --- | --- |
| 18 Molten Stair | **too hard at the boss**: base 800 of 800 after wave 39, lost on wave 40 (the Roller King, 7756, held up by the ladder) | **too easy**: won 900 of 900 (walkers 1.35) |
| 19 Kestrel Drop | **right**: won, 408 of 800 left | **right**: won, 126 of 900 left |
| 20 Drillhead Prime | **too hard at the boss**: base 781 of 800 after wave 59, lost on wave 60 (the Gravemaw) | **too hard at the boss**: base 900 of 900 after wave 59, lost on wave 60 |

Psycho of level 20 was not played (it meets the same boss). Earlier rungs: `pressure_rM6_b` (first scalars) and
`_c` (1.9 / 2.0 / 1.8) records.

### 3. FLAGGED for the curator

1. **The Gravemaw at Drillhead Prime cannot be beaten by the bot.** A continent boss takes the wave's health factor
   (`EnemySpawner`), and wave 60's factor is 3.08 on Medium at scalar 1.8: its bar is about 122k (book 26550 body +
   13275 armour). `FinaleModel` judged it on a stand-in level of 16-18 waves. The finale probe has to be re-run on
   the real level (or the boss gets a factor per difficulty, `BossDefinition.DifficultyHealth`); not done here: it
   moves the finale model, its report and `ContinentFinaleTests`. Raising the scalar for the too easy walkers makes
   the boss bigger still.
2. **Molten Stair Medium loses to the Roller King only**; the ladder holds it at Ember Shelf's 7727. The bot never
   rolls a Lava Ball, which is the level's lesson. Hard earns about twice Medium's kill money and sweeps.
3. **Test edit, `WaveFormulaTests.TheLastBoss_GrowsWithTheLevel`**: a level whose last wave is a continent boss's is
   left out (dated comment). Without it Drillhead Prime's mid-level Crystal Warlord was read as "the last boss".
4. **Pin updates** (dated comments): `RoundCTests` (Drillhead Prime carries five events), `WaveGrammarTests` (Molten
   Stair and Kestrel Drop write their own surprise).
5. **Not built**: the new boss barks and ORA's last-burrow warning of the dialogue proposals (they need new
   `BossMoment`s); `Dlg_Intro_Gravemaw` keeps ORA's old line (it is level 6's fight too); the Codex text of the
   boss still describes the old fight; the guns do not shoot the cameo; the HUD line "the span falls in N waves"
   (`CountdownWaves` is 0 on level 19).
6. **Looks, weak points** (section 4): the ravine of level 19 and the pit of level 20 are drawn as dark ground with
   glowing seams, not as a hole; the Gravemaw's cameo body is dark on the night ground.
7. **Calibration**: stale (new levels, new waves); not re-stamped.

### 4. Stills (`stage/Logs/rM6/`, contact sheet `TowerDefenseWorkers/rM6/c1_contact.png`, `delta_e.txt`)

Judged by a second agent from the stills and the contact sheet (2026-11-29). Colour alone does not set 18-20 apart:
each sits within Delta E 3.5 of an earlier level. Layout and set pieces do.

- **18 Molten Stair**: nearest **Ember Shelf (17), Delta E 3.5**: the same red on black with a pale road; the two
  lava channels along the Stair and the lava fall are what tell it apart. Road readable (pale ash flagstones, the
  lightest thing in the frame). The **lava fall** is visible in the overview at the north channel, but reads as three
  glowing pillars in a black block more than as falling lava.
- **19 Kestrel Drop**: nearest of all **Whistling Narrows (7), Delta E 3.0** (in 11-20: Drillhead Prime 4.9, Basalt
  Gate 5.1). Dusk purple, still dark. Road readable (lilac flagstones). The **spans** are weak: at the overview's
  zoom each is a darker slab with a yellow crack across the road by the entrances, and the ravine is dark ground
  with seams, not a gap. `c119_span_whole` already shows a yellow crack glyph, so whole and cracking are hard to tell
  apart; in `c119_span_fallen` the crowd still stands on the north span and the black sheet hardly shows. **The
  level wears `Environment_C1_17`** (Ember Shelf's ground variant; `Theme_C1_19._environment` points at it; red in
  `EnvironmentArtTests`, section 6), so its ground is not its own.
- **20 Drillhead Prime**: nearest **Basalt Gate (11), Delta E 3.0** (Hollow Strata 6.4). Black night ground; distinct
  by its layout (two roads round the pit, gate groups), not its colour. Road very readable (grey flagstones on
  black). The four **burrow rocks** read well (dark heaps with orange seams on the road), the survey stakes and the
  three **hazard beacons** at the colony rig show as small yellow lamps. The pit reads as a field of orange rings, not
  a hole. The **cameo** body is too dark: the heaving rock and the dust read, the Gravemaw does not. The weak point's
  amber ring under the boss is clear.

### 5. Story rulings of 2026-11-28 applied

- Tesla: `Source = StolenAlienTech` (spec of level 8; `Level_C1_08.asset` by hand, one line).
- Wide Slash: credit "Spencer's own blade drill" (spec of level 9; `en.data.txt` by hand).
- Acid Sprayer was `HomePlanetIntel` already; the two lab lines of level 14 ("Burrowers") stay; ORA's "Not zero." is
  in `Dlg_L20_Down`; no lava-lore line in `Dlg_L18_Ball`; no restart point; levels 10 and 11 reward no weapon.
  `RoundM6Tests.TheStoryRulings_AreInTheData` holds them.
- 51 keys added to `en.data.txt` by hand (`TowerDefenseWorkers/rM6/table_add1.txt`); "Localisation Tables" not run.

### 6. Tests

`TowerDefenseWorkers/rM6/tests.sh @classes.txt`, 125 classes one by one on the stage (`tests_final.out`, finished
2026-11-29 about 00:03): **1224 passed, 12 failed, 53 skipped** (the known skips: TowerParityTests 51, Round66Tests 1,
CombatRulesTests 1; RoundM3Tests holds 0). **Not copied back** because of the reds; none is a clear pin of M6's
intended data, so none was edited:

- `EnvironmentArtTests.LaterContinentSets_ArePutOnNoTheme_AndCarryTheirLandmarks`: `Level_C1_19` wears
  `Environment_C1_17`. A data bug: level 19's look names no ground layer, so `WriteEnvironmentVariant` keeps the
  theme's environment, and `Theme_C1_19` came out pointing at 17's variant (CrystalPlains would be
  `cd4471894553b104597e1e19a4646f95`).
- `Round83Tests.ALevelsScalar_LiesNearOne`: C1_18 scalar 1.65 over 40 waves gives 0.66, floor 0.7.
- `Round83Tests.AWavesPressure_NeverFalls_AsItsCreaturesGrowTougher`: Level_C1_18 Hard wave 36 ground pressure falls
  (0.544 < 0.570).
- `Round88bThreatTests.EveryLevelBoss_HurtsATowerAtTheBossReach_AndItsDataSaysSo`: the Gravemaw (now a level boss)
  hurts nothing 4 cells off.
- `Round88lTests.AuthoredNests_ComeFirst_AndTheSeedDrawsTheRest`: Level_C1_19 lacks the authored nest at (1,5).
- `Round88lTests.TheSecondLine_CoversTheStretchToTheBase_WithRoomForSkyGuns`: C1_19 has 4 second-line cells, wants 8.
- `Round88mTests` (3): C1_19's first-road kill zone as built is 34, spec `FrontGround` 57 (the span banks made bare
  ground); wave 7 Medium heavy front 26.8 < 27.3; wave 10 Medium heavy row 248 < 257.4.
- `Round88nTests.EveryMapOfFronts_HasPositionalRaids`: C1_19 raids north/south over the gates, index 0 is 1 not 0.
- `RoundATests.AFlippedMap_IsTheMirrorOfTheMapAsWritten_AndAsFair`: C1_18's mirror has gate (5,12) on or next to a turn.
- `RoundM2Tests.NoLevelBeforeLichenTerraces_ListsTheNewContent`: Level_C1_19 lists the GroundDrone and is counted
  as a level before Lichen Terraces (check the level's order/number before treating it as a pin).

Stage console after the run: not read.
