<!-- Rounds S5 M7b-1 to M7b-5: belongs at the end of Docs/STATUS.md, after round M7a. It replaces rM7b2_status_section.md as the
summary (that file stays as the detail of M7b-1..2, with corrections). The agents may not write Docs/. -->

## Rounds S5 M7b-1 to M7b-5: the Gravemaw's landing, harvest, the length lift, Roller stampedes (2026-11-29/30)

Not committed. Written just before the copy-back; whether and how it went is in the curator's report of M7b-5
(`TowerDefenseWorkers\rM7b5\report\`). The detail of M7b-1 to M7b-3 is in `rM7b1_handover.md`, `rM7b1c_handover.md`,
`rM7b2_status_section.md`, `rM7b2_handover.md` and `rM7b3_handover.md`. The rulings are in
`TowerDefenseWorkers\human_2026-11-29\M7b_rulings.md` (1 to 37).

| Round | Change |
| --- | --- |
| M7b-1 | One landing rule for the Gravemaw's burrows to a known spot (on the road, in front of the next gate), one position for game and picture, the missing body after a breakout fixed, the harvest drone's own random stream |
| M7b-1b | The return to the road after the rig entrance comes up at a rock ((6,15) on level 20, road 14), with a weak-point window that never permits the last burrow past the gates |
| M7b-1c | Creatures a boss calls join a real road, never past a gate; the harvest rule (420 coins of rich ore per level in full loads of 6, then loads of 3, no end); the bot record carries `harvested` and the purse at the last wave; spot 1 of level 20 removed |
| M7b-2 | The length lift (levels of more than 45 waves: 19 and 20 only); walker shares of level 20 (Hard 0.8, Psycho 1.1); Roller stampedes; the Gravemaw measured; regen of 13, 18, 19 and 20 |
| M7b-3 | The Gravemaw no longer gets past a gate that still holds: a due threshold waits on the gate until it falls, unless the last burrow past the gates has a plan and a line. Nothing else changed |
| M7b-4 | Level 18's wave 33 tested on three seeds: 16 and 12 Rollers each lost a seed. A nest fault was found (below) |
| M7b-5 | **Level 18's wave 33 stampede was withdrawn on every difficulty** (ruling 34); more seeds played; the full tests |

### Level data that changed, against the project of before M7b

- **Level 13:** wave 24 on Medium and Hard (Rollers, 6 written before, now 10 and 8). `Level_C1_13.asset` only gained
  serialisation defaults.
- **Level 18: nothing.** `Waves_C1_18.asset` is byte-identical to the project's again (MD5 `b93079c7...`).
- **Level 19:** the length lift, and the stampede of wave 33 (12 as written on Easy and Medium, 9 on Hard, 7 on Psycho).
- **Level 20:** the length lift, the walker shares above, the stampedes of waves 34 and 47 (one-wave troops), the rock,
  spot and closed-cell changes. `DrillFinaleBoss` is unchanged.
- **The Medium bar is 9956** (ruling 31). LOW and HIGH both beat it in the fight tool, on gate 1 with the base whole (M7b-3).
  LOW's margin is thin. **HIGH takes 36.4 s, so the 60-90 s target isn't met.** The tool is not Remco's game, and it has
  no wave 60 crowd. The Easy, Hard and Psycho bars are unmeasured.

### Nest fault (accepted for this round, ruling 35; older than M7b)

Levels 7 to 20 have no spawn-origins asset (`_spawnOrigins` is empty). So creatures without an element that are written
to a nest, like the Rollers, come in at the **road start**, in front of every gate. They don't come out of the nest. Measured live on
Medium for 13 w24, 18 w33 (the wave as it then was) and 19 w33. Read in the code for other such packs, for example 18 w26.
The balance model uses the nest's join instead, so it disagrees with the game. A fix moves fights on many levels, so it gets its own round.
The spec comment of level 19 says this now. **Older comments, such as level 18's on wave 26 ("the Rollers break out of the
lava channel"), still describe the plan, not the game.** So do the older claims in `rM7b2_*`, which now have a correction note.

### Games (measured: sensible bot, multiple 1, one record file per game, final stage; stamp below)

| Game (seed) | Result | Base | Purse at the last wave | Harvested | Reading | Meets the bar | Blocks? |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 13 Medium, 1 / 2 / 3 | won 28/28, all three | 800 / 800 / 800 of 800 | 12 / 2 / 38 | 373 / 371 / 377 | too easy for the bot, gates lost 130 / 119 / 196 | yes, all three won | no |
| 18 Medium, 1 / 2 / 3 (M7b-4's `old33` overlay games) | won 40/40, all three | 800 / 800 / 800 of 800 | 49 / 45 / 17 | 343 / 346 / 349 | right by its three wins; game stamps `e0f3fedb` (seed 1) and `9b276da8` (2, 3), which differ only in the spec in the editor code | yes, all three won | no |
| 18 Hard, 1 (M7b-4) | won 40/40 | 900/900 | 17 | 424 | played with the old stampede on wave 33 (12 as written), **not replayed on the wave as it is now** | not judged here | no |
| 19 Medium, 1 / 2 / 3 | won 50/50, all three | 426.5 / 638.0 / 398.6 of 800 | 19 / 43 / 37 | 478 / 469 / 471 | right; the Storm Matriarch at the base costs 373 / 126 / 401 of it on wave 50 | yes (0 of 3 lost) | no |
| 20 Medium, 1 (M7b-3) | won 60/60 | 800/800 | 17 | 650 | too easy for the bot | yes | no |
| 20 Medium, 2 / 3 | won 60/60, both | 800 / 800 of 800 | 8 / 21 | 652 / 645 | too easy for the bot, gates lost 254 / 384; boss at wave 60 as below | yes (0 of 3 lost) | no |
| 20 Hard, 1 | won 60/60 | 900/900 | 11 | 764 | too easy for the bot, gates lost 901; a step easy | won; a loss would not have blocked | no |

Level 20's Gravemaw (bot games, seconds from spawn, all before the first gate): Medium seed 1 46.6 s at 0.31 of the road, seed 2 47.0 s
at 0.32, seed 3 47.4 s at 0.32; Hard seed 1 (bar 22,899) 46.8 s at 0.31. Wave 60 cost the gates 57, 22 and 59 on Medium seeds 1, 2
and 3. Hard's was 0. The base lost nothing on wave 60 in any of the four. So neither the boss nor the crowd decided these wins.

- The games of M7b-5 carry stamp `bot=5:3ad1801f;data=d55549d3;game=e6bd489c`.
- Level 20 Medium seed 1 was played in M7b-3 on other level 18 data (data 88d5ae21) and other editor code (game e0f3fedb). The
  level 20 data and the runtime scripts are the same (compared by content). Level 18's three games are M7b-4's `old33` overlay
  games. They have the same data stamp (`d55549d3`) as the final stage.
- **No game reached the new gate rule.** On level 20 the Gravemaw died before its first gate (0.31 to 0.32 of the road, gate 1 at 0.36).
  Only M7b-3's fight and gate runs test it.
- "Doesn't block" is not the same as "meets the bar": every game was won, so each meets its bar, but levels 13 and 20
  look too easy for this bot (base whole). Remco judges it by playing.

### Tests

EditMode, 141 classes one by one in 15 batches, after the last code and data change: **1384 passed, 0 failed, 53 known skips**
(CombatRulesTests 1, Round66Tests 1, TowerParityTests 51). Every class has M7b-4's count. `PlanSearchTests` was not run.
`RoundM7cRecordTests` (PlayMode) passed 2 of 2 on clone w1. `calibration.txt` and `calibration_waves.txt` are byte-identical to
before the run. The tests rewrote `balance_ledger.txt`, `drone_lens.txt` and `monoculture_ledger.txt`. The boss ladder lines
equal M7b-2's, all 121.

The console had 78 warnings after the whole list. Each was traced in the editor log. 76 come from `OnValidate` on objects
that a test builds itself, with incomplete or wrong data (per test: `rM7b5\report\warnings_traced.txt`). The other two are the affordability report's known warnings on Fault Line (level 4), Hard
and Psycho, which the table has held since round 77. The Pipeline reads the last 2000 console entries. **Its last window reads 6 again:
WavePreviewTests (4), WaveSchedulerTests (1) and WorldContentTests (1).** M7b-4 didn't save its six texts. It ran the same
list and read the same window, so they are very probably these (not proven).
The only error was my own call of an unknown CLI command, not from the game. Two clones started at the same moment logged a
"port in use" error in the Pipeline package (19 Medium, seeds 2 and 3). It is a tool message, not the game.

**FLAG, every existing test edited in M7b** (compared with the project's files; the new classes are `RoundM7bTests`,
`RoundM7cTests`, `RoundM7b2Tests`, `RoundM7b3Tests` and `RoundM7cRecordTests`):

1. `BurrowTargetTests.AnOrdinaryBurrow_MayAlsoCarryItPastAGate_AndSaysSo` is now `AnOrdinaryBurrow_NeverCarriesItPastTheNextGate`
   (M7b-1, ruling 0). It pinned the old plan. It now expects the spot at 66 in front of the gate, not the one at 80 behind it.
2. `RoundM7aTests.ABossTakenOffTheField_IsNoLongerShownBesideItsPlace` was removed (M7b-1): `EnemyView.Displace`, which it
   tested, is gone.
3. `Round88tTests.TheFreeHarvester_BringsLighterLoads` (M7b-1c) holds the 10 itself, because `MineDepletionLoad` is gone.
4. `DroneLensTests.Mined` (M7b-1c, feeds a report) uses the shared `HarvestRule`. That also shortens its trip by one cell each
   way.
5. `WaveFormulaTests.EveryStoredWave_WalksInOnTheFormula` (M7b-2): one line, the length lift on waves that are not raids.
6. `BotRun` and `PressureProbeTests` (PlayMode, M7b-1c): `Harvested` counts the coins really paid, and the record's note
   has the harvest and the purse at the last wave.
7. Also in M7b-1c, the new `RoundM7bTests` was changed after spot 1 was removed (reason: `rM7b1c_handover.md`).

M7b-3, M7b-4 and M7b-5 edited no existing test. No test was loosened.

### Open

- The nest fault (above), and its own round.
- The blast that can end the last burrow behind gates that hold. Escorts get more time to cross while the boss stays on
  a gate. The base still lets the boss off early. The signature shows once or not at all (ruling 32 and M7b-3).
- The wave ledger keeps its old ore term (ruling 22), so its money isn't the new harvest income. The code comments say so;
  the generated `balance_ledger.txt` doesn't. The raid floor stays as it is.
- M7b-3 measured level 20 Medium's Gravemaw only. The Easy, Hard and Psycho bars are unmeasured. The bot's games say nothing
  about a human layout.
- Deferred: level 20 Psycho; Hard on levels 18 and 19; Medium on levels 10 and 17; level 20 Medium at x1.15 and x1.3; the
  other five arena bosses; a still of the floating amount; stills of 20 w34.
- Only Remco can judge: level 20's late waves and finale, the stampedes, and the new harvest pace.
