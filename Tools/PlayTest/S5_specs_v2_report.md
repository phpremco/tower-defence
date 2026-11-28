# Specs v2: Crystal Plains levels 11–20 after the design critique

2026-11-28. Written outside Unity in `C:\Users\remco\TowerDefenseWorkers\specs_v2_11_20\`. Unity was not run and nothing in the project was touched except this report (`Tools/PlayTest/S5_specs_v2_report.md`).

## State of proof

| What | State |
| --- | --- |
| Layouts, all 20 levels (`LayoutLab all`) | **Pass.** Levels 1–10 keep their fingerprints; 11, 14, 15, 18 and 20 are new on purpose; 12, 13, 16, 17 and 19 are unchanged. |
| Script lint (`LayoutLab lint`) | **Pass**, and it now really reads levels 11–20 (see "Tool fixes"). |
| Flip proof (`LayoutLab flip`) | The three flipped maps (7, 12, 19) are **proven**. Run on all 20, every level gives the same verdict as the project's own files (see "Flip"). |
| Composed waves, levels 1–10 (`Tools/WaveHash`) | **Byte-identical** to the project: composer hash and ledger hash per level. |
| Composed waves, levels 11–20 | Composed and read (`debuts_v2.txt`, `timelines_v2.txt`). No level scalar exists yet, so nothing here is a measured difficulty. |
| Engine-side edits (`_patch/p6_engine_uncompiled.py`, 12 files) | **Not compiled.** Small exact-text edits; the import round compiles and tests them. One of them is needed for the project to compile at all (see merge notes). |
| Bots, Unity tests, stills | Not run. |

Base drift at the end: **none** (all 26 base files re-hashed against `BASE_HASHES.txt`). Round M3 is running, so re-check before merging.

## Things the curator should know first

1. **A kind debuts when the budget can buy it, not on the wave it joins.** A Bulwark costs 48.6 threat points, a Skitter 0.57. In the first draft Hollow Strata's Bulwarks (join 5) and Stingers (join 8) both first walked on wave 15, on every difficulty; the critique's "Stinger debuts on Hard's raid wave" did not happen. For the same reason "Bulwark at 9, Stinger at 12–13" cannot be done with join waves: on three thin fronts they came out at 17 and 13–18. I pinned both with one-head teasers (outside the budget): **Bulwark on wave 9 and Stinger on wave 13 on every difficulty**, confirmed in the composed waves. Hard's raid stays on wave 9, as the critique allowed.
2. **An authored group is paid from its wave's budget.** Basalt Gate's procession waves (10, 16, 21) and Longshot Mesa's plug (16) and two-leg wave (24) therefore hold *only* the authored creatures: wave 10 of level 11 is one Bulwark and nothing else. I kept it that way (the procession is the wave) because the alternative, teasers on top of a full wave, more than doubles the threat of wave 10. Say so if the escort should walk too.
3. **Five gates 18 cells apart do not fit Basalt Gate.** The forward window (35–75 % of the walk) is 55 cells; five gates at 18 need 72. As ruled, gates 4 and 5 are now 22 apart; the others stand 9, 9 and 12 apart and are five separate kill zones. The east side moved two cells east to make that hold on the mirrored map too, so the road is 141 cells, the longest the checks accept.
4. **"Only the last burrow may pass the gates" is read strictly.** On the new level 20 map the first three Gravemaw spots all lie before the first gate of the north road; the fourth is behind every gate at the second line. If spots between gates are wanted (the critique's own fix kept one), that is two cells of data.
5. **Hard walkers are 1.0 everywhere; Psycho keeps its draft value** (1.25–1.4). The ruling named Hard only.
6. **Two rulings need a HUD or runtime piece nobody has written:** the "crust breaks in 2 waves" line (the data field exists, the HUD line does not) and the pod's coins per difficulty (engine edit written, uncompiled).

## Generator changes (pure C#, compiled and run in LayoutLab and WaveHash)

| File | Change |
| --- | --- |
| `Balance/Layout/ForwardDefenceSpec.cs` | `BareGround`: rectangles (pairs of corner cells) of ground no tower stands on and nothing is drawn on. |
| `Balance/Layout/RoadGenerator.cs` | `CloseBareGround`, after the liquids and before the seeded nests and terrain: every plain cell of each rectangle joins `layout.Sealed` (the closed ground the game already writes as cleared cells) and `layout.Bare`. Road, liquid, raised ground, nest cells, the second line and the spots before the base are left alone. |
| `Balance/Layout/RoadLayout.cs`, `LayoutFlip.cs` | `Bare` list, mirrored with the rest. |
| `Balance/WaveScript.cs`, `WaveComposer.cs`, `Editor/WaveScripts.cs` | `TroopSpec.LastWave` (0 = to the end), read in `WaveComposer.Unlocked`; `Join(..., lastWave:)`. |
| `Editor/LevelSpecs/RouteScheduleSpec.cs` | `CountdownWaves`. |
| `Editor/LevelSpecs/StorySpec.cs` | `Road`, for the new kind `RouteChanged`. |

Why bare ground is closed ground and not a new liquid: a liquid keeps two cells off a road (the reason one build row survived on levels 15 and 18), and `Sealed` is already excluded from kill zones, gun ground and the largest-zone check, so no check needed a new rule. A level without `BareGround` runs no new code, which is why levels 1–10 cannot move.

## Per level

Boss table as ruled; the second boss is at 43–62 % of the level, never the exact half; every final boss walks in on a plain wave.

| # | Final | Hard and Psycho | Second boss wave |
| --- | --- | --- | --- |
| 11 | Pack Alpha | Brood Mother | 13 of 24 |
| 12 | Crystal Warlord | Roller King | 17 of 30 |
| 13 | Crystal Warlord | Core Wisp | 12 of 28 |
| 14 | Hive Queen | Pack Alpha | 20 of 34 |
| 15 | Acid Empress | Brood Mother | 18 of 32 |
| 16 | Acid Empress (east road) | Crystal Warlord (west road) | 22 of 38 |
| 17 | Sky Sovereign | Roller King | 20 of 34 |
| 18 | Roller King | Acid Empress | 23 of 40 |
| 19 | Storm Matriarch | Hive Queen | 22 of 50 |
| 20 | Gravemaw | Crystal Warlord | 37 of 60 |

Warlord four times, Empress and Roller King three, nothing else more than twice. No air boss appears before a level's first raid (the only air bosses are the finals of 17 and 19).

### 11 Basalt Gate (map changed)
- **Bare lead-in:** both columns, the pocket between them and the ground east of the second column up to gate 1's zone. The first gun stands at gate 1.
- **Gates** at (16,21), (25,21), (34,21), (42,17), (25,12): five zones of 26 / 27 / 27 / 19 / 33 cells. Gate 4's zone is small because it now stands against the east edge.
- **Procession:** one Bulwark as wave 10, two as wave 16, three as wave 21 (two as written on Hard and Psycho), 12 s apart. See point 2 above.
- **Raids** 17 / 20 / Psycho also 14 (was 17 / 23 / 19): none one wave before the Pack Alpha.
- **Landmark:** the colonnade moved to (16,3), the gap between the lead-in's U-turn and the last column.
- Layout passes on attempt 1 (attempt 0: the 3 % stone share finds too little free ground now).

### 12 Ironback Pass
- Prowler packs added (five kinds).
- Hard's waves 9–15 broken up: wave 14 is plain and the second boss walks in at 17.
- Whiteout: one hidden Bulwark on Easy and Medium, the pair on Hard and Psycho.
- `GroundTint` darker (`#AEB8C4`). Needs a still.

### 13 Longshot Mesa
- **Wave 16, the plug (authored):** three Bulwarks 1 s apart, thirty Skitters 6 s behind (2 + 20 as written on Hard and Psycho).
- **Wave 24:** six Rollers first, three loose Bulwarks 8 s behind, so two legs are walked at once.
- Raids 9 / 20 / 26 / 7 / 18. Neutral `RoadTint`, ground less rose. Needs a still.

### 14 Hollow Strata (map changed)
- **Rotating fronts:** waves 1–4 walk the rock and sand roads; from 5 to 25 a plain wave walks two of the three roads and the pair changes every wave; heavy waves and the all-nests wave walk all three; from 26 every wave does. `StrataRotation` builds the plan from the rhythm, and keeps the first road in the pair on the second boss's wave.
- **Debuts pinned:** Bulwark 9, Stinger 13 (see point 1). Prowler restored.
- **Wave 25, every nest:** rift 4 Cragbacks + 4 Shalebats, sand 10 Skitters + 4 Dustbats, pool 6 Prowlers + 4 Tidebats; the roads send 0.6 of a wave. The wave lists eight kinds.
- **A nest behind a gate pair:** the sand road's pair moved seven cells west to (19,21) and (25,21), the sand nest to (27,17), three cells past the second gate. It cannot lie further east: the nest check measures against the main road (60 % at most).
- Raids 16 / 24 / 31 / 9 / 28.

### 15 Lichen Terraces (map changed)
- **Bare stretch is bare:** both shoulders of the middle leg between the pairs (x 8–27), and the flanks of the first leg west of the east stair's zone. The second bog (it never poured) is removed.
- **Pod:** after wave 13 (was 19), 300 / 250 / 200 / 150 coins by difficulty, no energy.
- Second boss at 18, a plain wave, then the wear wave at 20. Final wave plain.

### 16 Corroded Basin
- Hard's 17–20 stack is gone: wave 20 plain, Warlord at 22, herds of four from 23.
- **Surge over waves 30–32** replaces the feint. Raids 13 / 26 / 35 / 10 / 18 / 33, none in the surge.
- Boss routes written: Warlord west road, Empress east road.
- Neutral `RoadTint`, darker ground. Needs a still.

### 17 Ember Shelf
- **Relief:** crowd 0.75 on waves 17–19 (Easy, Medium) and 0.7 on 13–15 (Hard, Psycho).
- **Countdown:** `CountdownWaves = 2` on the route. Data only; the HUD line is the import round's.
- **Dialogue:** `Dlg_L17_Crust` is a `RouteChanged` row on road 1, so it speaks on wave 13 on Hard.
- First raid on 10 (the Emberbats first fly on 9). Prowler restored.

### 18 Molten Stair (map changed)
- **The Stair is bare:** lava from x 11 to 30 on both sides, the shoulder rows closed. The lead-in's flanks along the north edge are closed west of the head pair's zone.
- Opening lightened (one heavy wave in the first ten, Emberbats from 10). First raid 16. Rollers' wave at crowd 0.6. `Crowd(29, 32, Hard, 0.7)`.
- Props: Column and Crystal, no Spike.

### 19 Kestrel Drop
- **Five acts** with `LastWave`: 1–12 Prowlers and Rollers, 13–24 Bulwarks and Cragbacks, 25–34 Lichenhides and Stingers, 35–42 files of Fire Larvae, 43–50 everything. Skitter packs throughout.
- **No quake** (the tremors are level 20's). Raids 3 / 4 / 5 / 6 (level 20: 3 / 4 / 6 / 7), none after wave 44.
- Map unchanged (the ruling asked for level 20's). It still shares level 12's skeleton.

### 20 Drillhead Prime (new map)
- **Two roads round the drill pit.** A rift fills the middle of the map (x 10–32, y 9–15). The north road (75 cells) climbs the west side, runs along the north edge, dips to the pit's rim and back, and drops down the east side. The south road (61 cells) has its own notch up to the pit's south rim and joins three cells before the base.
- **Four gate groups:** three single gates on the north road (zones 20 / 27 / 20) and a pair on the south notch (53).
- **Six climbs with their own guests**, ordered by what the budget buys: Prowlers; Rollers and Cragbacks; Bulwarks and Prowlers; Lichenhides and Stingers; Fire Larvae and Bulwarks; all four.
- **The tremor builds:** quake 8, quake with a new crack at the pit's rim 20, cameo 29, quake 40, stronger quake 52, the fight at 60.
- Hard: waves 38–40 at crowd 0.8, wave 40 plain. `Dlg_L20_Boss` dropped.
- `ApproachShare` 0.12 (the main road is short; at 0.18 the east gate's zone was 13 cells).

## Proofs

Commands (dotnet = Unity's `Editor/Data/DotNetSdk/dotnet.exe`), all from the workspace root:

```
./lab.sh all          -> v2_layout_all.txt   (exit 0)
./lab.sh lint         -> v2_lint.txt         (exit 0, "every script keeps the rules")
./lab.sh flip C1_xx   -> v2_flip.txt, base_flip.txt
./lab.sh why C1_11    (new: what each attempt failed on)
./hash.sh             -> wavehash_v2.txt against wavehash_base.txt
python debuts.py Tools/WaveHash/new.dump.txt      -> debuts_v2.txt
python timeline.py C1_14 2                        -> one level, one difficulty, wave by wave
```

**Layout fingerprints** (project → v2):

```
C1_01 439e273b6e0ba1fc same     C1_11 f229d270d685451f -> 85281f4b60aa0932 (attempt 1)
C1_02 484ac865dc3f4f56 same     C1_12 fc5852d52a186380 same
C1_03 bd91cd1af73fd438 same     C1_13 40653bf15d6a7864 same
C1_04 b6718b641d502468 same     C1_14 f9cb86fbc8ba1a65 -> 30a5e6ce2ad0a9dd
C1_05 88db21c0c7e39a69 same     C1_15 e574d525b33ab220 -> 8a228dc3196fb421
C1_06 7b1ada291b6724fb same     C1_16 e5cc6dc3b242594a same
C1_07 502fab5548a608a4 same     C1_17 c3c11c13f067d5ac same
C1_08 6ecf1acd9d41ac14 same     C1_18 ceba8d46066351ce -> a2c51f2b3b4e67cc
C1_09 413436530133e728 same     C1_19 cfd73d24c62d2816 same
C1_10 913c8e80cd7042d5 same     C1_20 c7e63ec6733d7a3c -> d6774c531afa57a9
```

**Composed waves, levels 1–10** (base = the project's files as copied, new = this copy; both print the same):

```
C1_01 5a07d0bed8e70289 ledger 6dc9133852868819    C1_06 d2a7b9a3d51feb40 ledger 592e24f2619da933
C1_02 8b546e09c58dbe58 ledger 2ce419e8a2e64e20    C1_07 2bebceda77b11d1f ledger 960e07248331ff20
C1_03 ff0af10143084aed ledger d7dfefac39950ec0    C1_08 1c53e1f3956151e3 ledger 969d89dcfa2e02aa
C1_04 375761f9c1ccaf98 ledger a8718a0dced7135a    C1_09 36c574b3b5044dc1 ledger f30f42ea20282fdc
C1_05 59d31e2f2d77784b ledger 3aebd2aca6eee0ac    C1_10 becbb528aef653dd ledger 0408f67847975f9d
```

These are the ten lines of the follow-up draft and of round M1. Limits as before: rule defaults, not the calibration asset; the solver's healths are not re-solved.

**Flip.** `flip` passes on the three maps that are flipped (7, 12, 19). Run on every level it says "not proven" for 8, 10, 13, 14, 16, 17 and 18 and "nothing to flip" for 1, in the project's own files as well (`base_flip.txt` equals `v2_flip.txt`). Those maps are not flipped in the game; the usual cause is a gate three cells from a turn, which the mirror puts two cells from it. Level 11 would have joined that list after the first respacing, which is why its east side moved.

## Tool fixes (in `Tools/LayoutLab`, part of the merge)

- `EngineStubs.cs`: `BossCameo` (the stale stub; the project's LayoutLab does not build today) and the new `SupplyDrop` overload.
- `ScriptLint.cs`: the lint looped over `LevelSpecs.Crystal` from index 10, which holds ten levels since M1 moved 11–20 to `CrystalDrafted`. **It printed "every script keeps the rules" without reading a level.** It now reads `Crystal` plus `CrystalDrafted`, and knows `LastWave`.
- `Program.cs`: `all`, `map` and `flip` find the drafted levels too; new `why` command.
- `Tools/WaveHash` (this workspace only): the follow-up draft's tool, with the drafted levels added and a `threats` probe.

## Merge notes

1. **Check drift** against `BASE_HASHES.txt` (md5 of the project file each changed file is based on). Where a hash still matches, copy the file; where it moved, replay the edit from `_patch/p1…p6` (exact-text replacements, each asserted to match once). The patch scripts are the edit log; the files in this copy are the result.
2. **The specs do not compile without the engine edit to `LevelEvent`**: level 15 calls `LevelEvent.SupplyDrop(wave, cell, int[] coins, energy)`. Take `p6` whole, or change level 15 back to one amount.
3. **`p6` is uncompiled.** It touches `LevelEvent`, new `LevelEventCoins.cs` (Unity must make its `.meta`), `SupplyDrop`, `LevelController`, `RouteWindow`, the four story files, `LevelStoryListener`, `ProjectGenerator.Story.cs` and `ProjectGenerator.Templates.cs`. To check in Unity:
   - `LevelStoryListener` subscribes to `_context.Routes.RouteChanged` when it is built; the schedule must be on the context by then.
   - `StoryTrigger.Problem()` and the story index need no change, but `StoryIndex.Moment` prints the kind's name for `RouteChanged` until it has a string.
   - `WriteLayout` gained a `difficulties` parameter.
   - Ore no longer lands on `layout.Bare` cells. Without this, level 11's ore could lie in the lead-in, 40 cells from the base.
4. **Not written:** the HUD line for `RouteWindow.CountdownWaves`; a test for `BareGround`, `LastWave` and `RouteChanged`.
5. **Tests that will move:** `LevelRtEventsTests` reads the drafted levels' events (level 15's pod is now wave 13; level 16 has a surge; level 19 has no event; level 20 has five). Anything that pins level 20's `FrontGround`, gates or `BossSpots`, or level 14's nest cells, reads a new map. `Round88mTests`-style ground checks need LayoutLab's new zone counts (14: 49 / 49 / 31; 20: 67 / 53).
6. `SecondRoadPath` surprises (levels 12, 17) are unchanged and still wait for the generated asset, as before.

## Not done, on purpose

- Ruling 10: the regrowth question (F2 probe), stills, restart points, the energy sink.
- Level 19's map. It keeps level 12's skeleton; only level 20 was ruled.
- The critique's "fly 19's late raids over the north side" (the grammar places raids, not the script).
- Skyray sprinkles on 14, 18, 19 and 20 stay off: level 14's all-nests wave already lists eight kinds.
- Level 16's second separated gate group (the critique found no layout for it either).
- `LongGunPerches` on level 13 (round D's).

## Files here

| Path | What |
| --- | --- |
| `Assets/_Project/Scripts/`, `Tools/LayoutLab/` | the working copy (26 files differ from the project, 1 is new) |
| `base/` | the project's files as copied, untouched |
| `BASE_HASHES.txt` | md5 per changed file |
| `_patch/p1…p6` | every edit, in order |
| `maps_v2.txt` | the ten maps drawn |
| `debuts_v2.txt`, `timelines_v2.txt` | composed waves: first wave per kind and raids per difficulty; Medium and Hard wave by wave |
| `v2_layout_all.txt`, `v2_lint.txt`, `v2_flip.txt`, `base_flip.txt`, `base_layout_all.txt`, `wavehash_v2.txt`, `wavehash_base.txt` | the proof outputs |
| `lab.sh`, `hash.sh`, `debuts.py`, `timeline.py` | how they were made |

## BASE_HASHES

```
5d145bde36f5ea49cf82a5d11ad37331  Assets/_Project/Scripts/Balance/Layout/ForwardDefenceSpec.cs
16d9da37a35a3d4a50e7a17279ed4bdd  Assets/_Project/Scripts/Balance/Layout/LayoutFlip.cs
e421fcda8ac119b7e21ab1c27596ebeb  Assets/_Project/Scripts/Balance/Layout/RoadGenerator.cs
6bf54a4008a9a239c97002b39804322a  Assets/_Project/Scripts/Balance/Layout/RoadLayout.cs
a4ffdee0638841422ac3a13029c0abc5  Assets/_Project/Scripts/Balance/WaveComposer.cs
a99800b39e56ba231c58604ddcaa3a1e  Assets/_Project/Scripts/Balance/WaveScript.cs
2d29aa8b0bbc1a9cd32aed8d365463a6  Assets/_Project/Scripts/Editor/LevelSpecs/LevelSpecs.Crystal.11_14.cs
b231f21599f2f977f10e00f768751265  Assets/_Project/Scripts/Editor/LevelSpecs/LevelSpecs.Crystal.15_17.cs
814553a69b7c8b1a322a120c3fd5b611  Assets/_Project/Scripts/Editor/LevelSpecs/LevelSpecs.Crystal.18_20.cs
b6b94662305bb4bf25d49636d232ab25  Assets/_Project/Scripts/Editor/LevelSpecs/RouteScheduleSpec.cs
3ec2ac9f5689745a31d1d0843a27d514  Assets/_Project/Scripts/Editor/LevelSpecs/StorySpec.cs
c147c107f70ab15369041e4bf21a34d1  Assets/_Project/Scripts/Editor/ProjectGenerator.Story.cs
354825dacf8026b9ad5e9c2fa813a6a5  Assets/_Project/Scripts/Editor/ProjectGenerator.Templates.cs
fe9bdac26e8877ebeb44d305af424e16  Assets/_Project/Scripts/Editor/WaveScripts.cs
8b99b38f7cb5feb10f235f0c86f75b61  Assets/_Project/Scripts/Levels/LevelController.cs
b8f2d27fca3d24fd96172d2f7b219ea8  Assets/_Project/Scripts/Levels/LevelEvent.cs
cc742ce5c0b963e2f6185e7d324bdb02  Assets/_Project/Scripts/Levels/RouteWindow.cs
985b2f2007c7e5631b906645b171fd25  Assets/_Project/Scripts/Levels/Story/LevelStoryListener.cs
8cf328527d915cb3b62e332071f614e1  Assets/_Project/Scripts/Levels/Story/StoryEvent.cs
044aebd5ff63f7ca34ffe3b34c0fd49e  Assets/_Project/Scripts/Levels/Story/StoryTrigger.cs
0f79c0f70d21ec2e749c830e65f3fce0  Assets/_Project/Scripts/Levels/Story/StoryTriggerKind.cs
03fc0df15c398f2c90d8269e65f0a1ac  Assets/_Project/Scripts/Levels/Story/StoryTriggerSelector.cs
b79551ae03654e8626578a404f1bc1c4  Assets/_Project/Scripts/Levels/SupplyDrop.cs
dcba17332ae75cc762e958a55f1f78f4  Tools/LayoutLab/EngineStubs.cs
cb64c11a021f983b1c3e57560b6b2d58  Tools/LayoutLab/Program.cs
f9742330b2c3e42ad7f189dbff103fea  Tools/LayoutLab/ScriptLint.cs
new                               Assets/_Project/Scripts/Levels/LevelEventCoins.cs
```
