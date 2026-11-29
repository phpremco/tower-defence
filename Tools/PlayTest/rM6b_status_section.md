<!-- Round S5 M6b: belongs at the end of Docs/STATUS.md, after round M6. The agent may not write Docs/. -->

## Round S5 M6b: M6's non-balance reds fixed, the looks of 18-20 (2026-11-29)

Not committed, not copied back (a balance round follows on the stage). No bot games. Changed data against the start
of the round: `Level_C1_18`, `Level_C1_19`, `Theme_C1_19`, `Waves_C1_19` only (`Level_C1_20` came back
byte-identical; levels 1-17 untouched).

### 1. The reds of M6's final run

1. **EnvironmentArtTests** (`Theme_C1_19` wore Ember Shelf's ground variant): fixed in the generator.
   `ProjectGenerator.WriteEnvironmentVariant` now puts the continent's set on a theme whose look varies nothing (a
   new theme is copied from an earlier sibling and kept that sibling's variant), and `ContinentSetOf` reads any
   level's variant back to the continent's set (it only knew the level's own). Kestrel Drop wears CrystalPlains
   (`cd4471894553b104597e1e19a4646f95`).
2. **Round88lTests, the authored nest** (level 19 built its quicksand nest at (1,6), not (1,5)): the erosion that
   roughens a drawn patch took the nest's own cell and `WriteNests` moved it to the patch's next cell. Generator fix:
   the cells of hand-placed nests are kept like authored liquid (`ProjectGenerator.Templates.cs`); no level before
   19 had an eroded authored nest, so 1-17 would not move on a full run.
   **Round88lTests, the second line** (level 19: 4 cells by the last stretch, 8 wanted): spec fix, the block moved
   from (27,17)-(30,18) (west of the track, out of reach of the stretch) to (34,16)-(37,17) as written (mirrored:
   x 6-9, rows 16-17, between the track's last column and the base). **Drillhead Prime then failed the same test**
   (its roads join three cells before the base, inside the ring no second-line cell may take): test edit, FLAGGED
   (section 2); the level's data is unchanged.
3. **Round88mTests** (level 19): `FrontGround` written as built, **{ 34, 36 }** (was LayoutLab's { 57, 27 }; the
   track's 27 became 36 when the moved second line moved where the rock falls). **The long road is now the small
   front** (34 / 36 = 0.94, nearly even; it was 0.47 the other way): the waves of 19 were re-solved
   (`Waves_C1_19`), and the heavy-front shares of waves 7 and 10 pass. Not a balance change made on purpose, but it
   is one: the balance round should look at Kestrel Drop's lean.
4. **Round88nTests** (level 19 raids north/south): the rule does not apply as pinned, test edit FLAGGED (section 2).
   Kestrel Drop is the first map whose long road runs south of its track; its north route crosses the track's gates
   (`AirRouteFronts` { 1, 0 }, which the as-built check `AFlightRoute_CrossesItsFrontsGates...` holds). Data unchanged.
5. **RoundATests** (level 18's mirror: gate (5,12) by a turn): spec fix, the head pair one walk cell further from the
   turn (`MainGateShares` 0.3852 / 0.4296 -> 0.3926 / 0.437: gates (37,11) and (31,11), six cells apart as the
   layout checks want). The mirror is fair; level 18 itself is not flipped in the game.
6. **RoundM2Tests** (level 19 lists the GroundDrone): not a level-order problem. Molten Stair rewards the R.A.T.
   (specs v2), so 19 and 20 list it; the test said "no level at all". Test edit FLAGGED (section 2).

Left for the balance round, confirmed red for the same reasons: `Round83Tests.ALevelsScalar_LiesNearOne` (C1_18
1.65 over 40 waves = 0.66 < 0.7), `Round83Tests.AWavesPressure_NeverFalls...` (C1_18 Hard ground pressure falls;
now wave 31, 0.464 < 0.471, as the head gates moved a cell; it was wave 36), `Round88bThreatTests` (the Gravemaw
hurts nothing 4 cells off). **Unmasked** (the loop stopped at level 19 before): `Round88mTests` on Drillhead Prime,
Hard wave 4 heavy-front share 0.78 (0.70 +/- 0.08) and Medium wave 14 heavy row 220 < 267: wave composition, left
for the balance round.

### 2. FLAGGED test edits (dated comments in the files)

- `Round88lTests.Stretch`: when the second road joins within `LayoutChecks.BaseRing` of the base, the stretch is the
  last approach cells of each road before the join (Drillhead Prime's two pockets, one by each road's last leg).
- `Round88nTests.EveryMapOfFronts_HasPositionalRaids`: `AirRouteFronts` is { 0, 1 } or { 1, 0 } (one route over each
  front); which one is under which route stays pinned to the layout by the next test.
- `RoundM2Tests.NoLevelBeforeLichenTerraces_ListsTheNewContent`: no level lists the R.A.T. until a level has
  rewarded it.

### 3. Looks (view only, judged from stills in `stage/Logs/rM6b/`)

- **Kestrel Drop's spans** (`RouteSpanView`): a black void a bank row wide on each side of the deck (the deck now
  reads as a bridge over a gap); the whole span shows its stone (glow x0.25), the groaning span burns amber (x8) and
  lies in an amber pool of light, a fallen span cools (x0.6) under the black sheet. **Bug found and fixed**: at wave 0
  a road open from wave 1 reads as one wave from a change (`RouteWindow.NextChange`), so the north span wore its
  cracking piece from the start (M6's "whole already shows a crack glyph"); the view now warns from wave 1 only.
  (`RouteCrustView` of Ember Shelf may have the same wave-0 read; not checked.)
- **The fallen still**: the route does close. At the fall 816 creatures stood on the field (the skipped waves of the
  still script, stacked), 78 of them on the north span; they were spawned before the fall and walk on, as the rule
  says. With the field cleared, after 12 s of wave 35: 15 alive, **0 on the north span**. The still now clears the
  field first (`rM6b_stills.sh`). In real play the span is 7-9 cells from the north spawn, so only an early-called
  wave would still be crossing it.
- **Drillhead Prime's cameo** (`BurrowSpotView`): a warm rim (strength 2.2), its glow x3 and a pale dust burst. M6's
  "up" still was also timed after the body had sunk (it stands about 2.5 s); `rM6b_cameo.sh` times it by probing.
  The body now reads: pale plates over the burst rock beside the first gate.
- **Molten Stair's lava fall**: `EmissionGain` 3 -> 1.5 (the streams' streaks and crust bands show instead of three
  white pillars), the ground glow brighter and tighter (`GlowStrength` 0.8 -> 1.4, `GlowRadius` 4 -> 3.2) as the
  splash at the foot. No scrolling: the landmark's material is an instanced baked atlas; a flowing stream needs its
  own material or mask (not done). It reads better, still as a frame with streams more than a waterfall.
- **Kestrel Drop's light**: `LightIntensity` 1.9 -> 2.4, `GroundLift` 2.8 -> 3.8 (and its own CrystalPlains ground).

Contact sheet `TowerDefenseWorkers/rM6b/c1_contact.png`, `delta_e.txt`: Kestrel Drop's mean L 5 -> 6, nearest still
Whistling Narrows (Delta E 2.9, was 3.0); Molten Stair 3.5 from Ember Shelf and Drillhead Prime 3.0 from Basalt Gate
as before (their overviews' colour did not move). Layout and set pieces still tell 18-20 apart, not colour.

Stills: `c118_landmark`, `c119_overview`, `c119_span_whole|cracking|fallen(_wide)`, `c120_cameo_up(_close)`,
`c120_cameo_telegraph|after` (fixed timing, before the probe), overviews `c118-c120_overview`.

### 4. Tests

`TowerDefenseWorkers/rM6b/tests.sh`, three batches of ten classes on the stage (`tests_b1..b3.out`):

- Batch 1 (EnvironmentArt, Round83, Round88bThreat/Wave/Towers, Round88l/m/n, Round88nFlyer, RoundA): **83 passed,
  5 failed** of 88: Round83 x2 and Round88bThreat x1 (left for the balance round, same reasons), Round88m x2 on
  Drillhead Prime (unmasked, section 1).
- Batch 2 (RoundM2, RoundM6, WaveFormula, WaveGrammar, LevelTests, LevelDefinition, Story, StoryData, StoryArt,
  LevelRtEvents): **98 passed** of 98.
- Batch 3 (BurrowTarget, RouteKill, RoundM4, RoundM5, RoundC, LevelRtAsset, LevelRoster, LevelRtThreeFronts,
  ContinentFinale, Round65): **97 passed** of 97.

Compile clean (no CS warnings logged); stage console 0 errors, 0 warnings after every still session.
