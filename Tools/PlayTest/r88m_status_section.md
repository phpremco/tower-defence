<!-- Round 88m: this text belongs at the end of Docs/STATUS.md (after the round 88l section). The agent may not write
     Docs/. Parts for WAVE_GRAMMAR, LEVEL_GUIDE and COMMANDS are at the bottom; r88m_level_guide_section.md holds the
     guide rules. NOT DONE: step 3 (positional raids), see r88m_handover.md. -->

## Round 88m: Shard Ridge's scalar, the front lean, the alert out, rough closed ground, Hard's own split factor (2026-11-25)

Not committed. Remco on Shard Ridge Hard (350): "still easy; once you know where the air raids are you can't lose", and
after step 1: Medium "felt good", Hard "still feels quite easy", "get that alert out", closed ground "reads as flat
floor". All work in the stage, copied back three times (step 1; step 2 + the alert; closed ground + Hard's factor).
Bot numbers are x1 on seeds 1-3 (Shard Ridge) or 1-2 (`pressure_r88m_*_records.txt`, read with `r88k_table.py`); bots
do not read a lean and do not fall back, so they overstate the difficulty. No ladder, no picks batch, no re-stamp.

### 1. Shard Ridge's level scalar 0.70 -> 0.85 (`wave_tuning.txt`)

Walkers and raid flyers +21 % on every difficulty; bodies, coins and bosses did not move (Core Wisp x1.551, Brood
Mother Hard x1.437 -> x1.436). Only `Waves_C1_03` and the scalar line of `Level_C1_03` changed.

| scalar | Medium sensible | Medium strategies 1 / 2 / 3 | Hard (350) sensible | Hard strategy 4 |
| --- | --- | --- | --- | --- |
| 0.70 | 3/3 (685 671 638) | 3/3, -, 3/3 | 0/2 | 0/2 (its 1/2 of round 88l was at 400) |
| 0.77 | 1/3 | 3/3 each | 1/3 | 0/3 |
| 0.80 | 1/3 | 3/3 each | 0/3 | 0/3 |
| 0.85, even waves | 1/3 (w16 w16 559) | 3/3, 3/3, 2/3 | 1/3 | 0/3 |
| 0.85 + the lean (section 2) | **3/3 (638 545 638)** | 3/3 each (613-700) | 0/3 | 1/3 (700) |

With even waves the sensible rung lost Medium's last wave at every scalar above 0.73; with the lean (and no flank
surprise) it holds again. The bar "Medium sensible 2/2" is green in the delivered state.

### 2. The front lean (a general rule of the wave grammar)

- **Rule.** On a map of fronts (`WaveScriptSpec.SplitFronts`) a wave leans on one front: `WaveGrammarRules.FrontLean`
  0 / 0.10 / 0.20 / 0.30 of the walkers move off the even split (Hard 70 / 30), for `LeanRun` 3 / 3 / 2 / 2 leaning
  waves in a row on the first road, then as many on the second, and so on (`WaveGrammar.LeanOn`, `WaveLean`). Never
  in the surprise-free opening, on an air raid or on a boss wave (a boss's crowd stays even), never on a wave whose
  roads the level wrote. The first wave on another front is the swing; it draws a peak like a surprise wave does
  (`WaveSolver.PeaksOf`), but not on a swarm (Fault Line Hard wave 13 would have been 116 Skitters on the bend at the
  peak's multiplier). Fault Line Medium's peak moved from wave 7 to 8 and Crysium Vein Hard's from 9 to 10; Shard
  Ridge's multipliers did not move.
- **Capped by ground.** `WaveScriptSpec.FrontGround` (kill-zone build cells per front as built: Shard Ridge 53 / 38,
  Fault Line 60 / 33, Crysium Vein 61 / 38; a test holds them to the level assets): the front with less ground takes
  the lean times the ratio. Shard Ridge's south track: Medium 57 / 43, Hard 64 / 36, Psycho 71.5 / 28.5.
- **Same bodies.** The composer deals every kind by the lane's share (`WaveComposer.LaneDeal`, `DealLeaning`), packs
  whole; the stored counts of a leaning wave are those of the even wave (test). As played a count may differ by one
  (the difficulty's count multiplier rounds per group).
- **The flank surprise is gone where a difficulty leans** (Shard Ridge Medium to Psycho; Easy keeps it and is byte
  for byte unchanged on all three maps). Its waves lost a few bodies with it (Hard wave 13: 47 -> 40 walkers, coins
  157 -> 145), because a surprise is filled apart and rounds its packs up.
- **By health the lean is lumpier than by bodies**: a lone plated pack rides with the heavy front. Shard Ridge Hard,
  first road's share of the walkers' health, even -> lean (`r88m_fronts_c103.txt`, measured before section 5's
  factor): w3 50 -> 68 %, w5 50 -> 36 %, w6 49 -> 35 %, w7 21 -> 87 %, w8 66 -> 81 %, w9 75 -> 11 %, w13 33 -> 35 %.
  The south track's heaviest wave was no heavier than before (wave 13: 1460 -> 1316 health; wave 9 185 -> 655).
  Open item 2.
- **One-road maps are unchanged.** A lean between the road and the rifts would be a larger `SurpriseShare`, and the
  preview deliberately does not say where a rift's creatures come from; it did not fit cleanly.
- **Readable.** The game stores the heavy road on the wave (`WaveDefinition.LeanPath`). The next-wave preview ends
  with one row per road on a level with two entrances (`RoadSplitStrip`, `FrontSplit`): an arrow towards the entrance,
  a bar as long as the road's share and the number of walkers; the heavy row is yellow. During the countdown a ring
  pulses at the heavy road's entrance with "MAIN PUSH", or an edge arrow when it is out of view
  (`FrontLeanMarkerView`). Dr. Voss calls the first swing once per save when its countdown starts
  (`Dlg_Warn_FrontSwing`, three lines and a loading tip, through the story's hints and the string tables). No input:
  nothing to select with a pad or a mouse.
- **Stills** (stage, 1920x1080 and 1280x720, looked at zoomed in; `Logs/r88m/`): `w3`, `w5`, `w5_south`, `w10`,
  `swing_call`. The two rows sit right of the creature chips, upper road on top, the heavy one yellow with the longer
  bar ("x15" over "x7"; "x8" over "x14" after the swing); the boss wave's rows were not looked at zoomed in. The ring
  and the word stand at the south spawn gate. While Voss speaks the dialogue box covers that corner and the ring
  waits; the rows stay in view. Readable at 720p but small. The chips' creature pictures do not render in stage stills.
  The edge arrow (entrance out of view) was not captured.

| Level (lean, scalar) | Medium | Hard | Psycho |
| --- | --- | --- | --- |
| Shard Ridge (0.85) | sensible 3/3; strategies 3/3 each | sensible 0/3; strategy 4 1/3 | strategy 3 1/3; others 0 |
| Fault Line (1.04) | sensible 2/2 (420 528); strategies 1, 2 2/2 | strategies 1, 3 2/2 (as 88l); sensible 0/2 | strategy 4 1/2 (as 88l) |
| Crysium Vein (0.79) | all 2/2, base whole | **0/8 (w16-17; 88l: strategy 3 2/2)** | **0/8 (88l: strategy 2 2/2)** |

### 3. The air-raid alert is gone (Remco)

Removed: `AirRaidAlertView`, `LevelContext.AirRaidWarned`, `AirRaidWarning`, the level controller's warning,
`FirstRaidRule.WarningWave`, `BalanceRules.FirstRaidWarningWaves` (also out of the input hash) and the four
`hud.air_raid_*` texts. Kept: the preview, `FirstRaidRule.FirstRaid` / `SkyGunPrice`, `StartMoneyRule` (the sky gun's
coins in the start money on Hard and Psycho), Voss's Skyray scan. Nothing else read it (no bot, no PlayMode test).

### 4. Closed ground is rough (looks only)

`PropScatterBuilder.PlaceClosedGround`: every cleared cell carries low broken rock, scree and crystal splinters
(`VisualTheme.ClosedRubble` 3.4 pieces a cell, `ClosedRubbleScale` 0.45 to 0.85, `ClosedShards` 0.3; field defaults,
no theme asset rewritten). A piece keeps to the half of its cell away from a road or from build ground. No bake: it
shows on every level with cleared cells (C1_02 to C1_06). Stills `Logs/r88m/b_approach`, `b_plaza` (Shard Ridge,
zoomed in): dark broken rock with pink splinters fills the closed strips, the tallest piece about two thirds of
Spencer, the road is clear, the second-line plates are empty and stay the brightest ground; a splinter south of a
plate rises over its edge on the screen. `b_others` (the four other levels, looked at half size only): the same.
Cost: about 3 scene objects a cleared cell (Shard Ridge about 450); not profiled, not looked at on the Low profile.

### 5. Hard's own factor on a map of fronts

`BalanceRules.SplitFrontWalkers` is per difficulty: 0.6 / 0.6 / **0.69** / 0.6 (in the input hash). The global Hard
`DifficultyScale` and the start money (350 pin) did not move; Easy, Medium and Psycho waves are byte for byte the
same, raids and bosses too. Why this lever: Hard's formula walker is 1.074 / 1.634 of Medium's and both lost the same
0.6, so a Hard wave was 0.98 of a Medium wave's walker health (x1.15 health, x1.3 bodies); now 1.13. Hard walkers
+15 % on Shard Ridge, Fault Line and Crysium Vein (Shard Ridge w1 hx 0.329 -> 0.378, w9 0.884 -> 1.016). Together
with the lean the heavy front of a Hard wave meets about 1.6 times the walkers of step 1's even wave (1.4 x 1.15).
Bots, Hard: Shard Ridge strategy 1 2/3 (700, 644), strategy 4 1/3, sensible 0/3; Fault Line strategy 1 2/2 (800,
800), strategy 3 1/2, sensible 0/2. Crysium Vein 0/8 (w16 to w18; `pressure_r88m_c_cv_records.txt`), as before this factor.

### Checks

Compile clean in the stage and in the open editor (the known CS0618). Validator 0 errors on all ten level assets.
EditMode on the stage: 59 classes 529 of 532 after step 2 (red: the stale grace gate of `CombatRulesTests`, known
since 88d; `LocalisationTests`, the arena copies' display names, see open item 4; one skip), the changed classes again
after every later change, all green. New `Round88mTests` (7). Changed: `Round88cTests`, `Round88dTests` (the 350
pin), `Round88kTests`, `WaveGrammarTests`, `WaveFormulaTests`, `Round88bWaveTests`. No PlayMode test was run; the full
suite was not run after sections 3 to 5.

### Open items

1. **Step 3 (positional raids) is not built**: `r88m_handover.md`.
2. **The lean by health.** A threat-weighted deal (the heavy front gets its share of the wave's threat) would hold
   the south track to its cap in health, at the price of body counts that can point the other way; not built.
3. **Crysium Vein Hard and Psycho: no bot run wins with the lean** (all lost in the last two waves). Not tuned to the
   bots; Remco's play or a start-money step decides.
4. **"Tools/Generate/Localisation Tables" breaks the arena copies** (round 88l's Arena_Bog / Ice / Lava / Ruins
   borrow their level's keys as texts; the run gives them keys whose English text is a key). It was run and undone
   by hand this round; the four `Dlg_Warn_FrontSwing` lines were kept. The arenas' `_displayName` fields are plain
   text, which is why `LocalisationTests` is red (it was before this round).
5. Calibration stale (rules, three maps' waves, the hash lost a field and gained an array); picks not re-read.
6. Obsolete, delete with their `.meta` (comment-only stubs; the copy back cannot delete):
   `Assets/_Project/Scripts/UI/AirRaidAlertView.cs`, `Assets/_Project/Scripts/Levels/AirRaidWarning.cs`. The
   `Plans` leftovers of rounds 88j to 88l still stand.

### Files

New code: `Balance/WaveLean.cs`, `Levels/FrontSplit.cs`, `Levels/RoadShare.cs`, `UI/RoadSplitStrip.cs`,
`UI/FrontLeanMarkerView.cs`, `Tests/EditMode/Round88mTests.cs`. Changed: `Balance/` BalanceRules, BalanceStats,
InputHash, WaveComposer, WaveGrammar, WaveGrammarRules, WaveScript, WaveSolver; `Levels/` FirstRaidRule,
LevelContext, LevelController, PropScatterBuilder, StoryDefinition, StoryIndex, VisualTheme, WaveDefinition,
Story/LevelStoryListener; `UI/` HudView, LoadingTips, WavePreviewView; `Boot/LevelBootstrapper`; `Editor/`
ProjectGenerator.ScanHints, ProjectGenerator.Waves, LevelSpecs.Crystal. Data: `Waves_C1_03/04/06`, `Level_C1_03`
(scalar), `Story.asset`, `Dlg_Warn_FrontSwing`, `en.data.txt`, `en.ui_level.txt`, `en.ui_menus.txt`,
`wave_tuning.txt`. Tools: `r88m_*` (scalar.sh, eval.sh, tests.sh, stills.sh, swing_still.sh, fronts.py, wave.cs,
next.cs, state.cs, ui_shot.cs, load_story.cs, validate.cs), `Scripts/ApplyRound88m.cs`, `pressure_r88m_*`.

### For Remco to play

1. **Shard Ridge on Hard (350)**: watch the two rows right of "Next" and the MAIN PUSH ring; is Hard a clear step
   above Medium now, and does the swing read in time?
2. Shard Ridge on Medium once: does it still feel good with the lean (60 / 40)?
3. Fault Line on Hard (520), then Crysium Vein on Hard (420): too much with the lean?
4. The closed ground: does it read as "cannot build here" at a glance?

---

## For Docs/WAVE_GRAMMAR.md ("Which roads a wave uses"): the lean

The rule, the cap by ground and the exclusions as in section 2 above. `DifficultyScale` in that document is stale
(code: 1.23 / 1.634 / 1.074 / 1.38). `SplitFrontWalkers` is an array per difficulty (0.6 / 0.6 / 0.69 / 0.6).

## For Docs/COMMANDS.md: "Round 88m"

- One level's scalar and the proof that only its waves moved: `bash Tools/PlayTest/r88m_scalar.sh C1_03 0.85`.
- An eval's result as plain text: `bash Tools/PlayTest/r88m_eval.sh Tools/PlayTest/<file>.cs [out.txt]`
  (`r88m_wave.cs`: the waves of the level in `r88i_probe_arg.txt` with boss multiples and `LEAN p<path>`;
  `r88m_validate.cs`: the validator on every level).
- EditMode classes with the failed tests' messages: `bash Tools/PlayTest/r88m_tests.sh Class ...`.
- Two stored wave sets per front (bodies, health, coins): `python -I Tools/PlayTest/r88m_fronts.py <before.asset>
  <after.asset> [second road's path index]`, from the stage's root.
- HUD stills on the countdown to chosen waves, sharp (tilt shift off for the render): `OUT=Logs/r88m
  SHOTS="w5:5:20:11:1" bash Tools/PlayTest/r88m_stills.sh 2 2`; Voss's swing call: `r88m_swing_still.sh 2 2 5`.
- A new `VisualTheme` field default needs the stage's editor restarted before stills (`stage.sh stop`, then
  `TD_STAGE_GRAPHICS=1 stage.sh start`).
- The story's hints without the generator: `stage.sh run ApplyRound88m.cs ApplyRound88m.Run`; do NOT run the
  localisation tables menu until open item 4 is fixed.
