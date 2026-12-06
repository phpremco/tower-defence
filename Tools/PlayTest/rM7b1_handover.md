# Round S5 M7b-1b (2026-11-29): the return to the road comes up at a known rock

**State.** Stage only: no copy-back, no commit, no `Docs/` edit, no regeneration. It compiles and both stage editors are
stopped. All 694 data assets, including the waves, have the hashes they had at the start. Remco's saves were not touched.
Evidence is in `C:\Users\remco\TowerDefenseWorkers\rM7b1b\` (stills in `report\`, M7b-1's files in `before\`).
The M7b-1 handover is below. I corrected the parts that no longer hold.

## Why 13.4 (measured live with `rM7b1b_why.cs`, and read in the code)

The total is right, but the 6 is not 0.08 x 75. `RoadPoint` takes the share of the waypoint **index**: 0.08 x 10 = 0.8,
rounded to waypoint 1, the corner (6,8) at road 6.00. That both give 6 is a coincidence on this road. Nothing is free straight
ahead of the corner, so it searches the next leg from 4 cells on: it comes up at (6,11), road 10.00, and the clip carries
it 3.45 to road 13.45. The log has it at 13.4. Point 10's rule is not affected. The old path still uses the index.

## What changed

- `BurrowLandings.TryReturn(share)`: the first landing at or past share x road **length**, in front of the first gate.
  It uses `_returnToRoadShare`; there is no new value. On level 20 that is spot 2, (6,15), at **road 14.0** (not 13; M7b-1's
  table was wrong). Without spots it returns nothing and the old code runs.
- `BurrowSignature`: `BurrowToSpot` is split into `PlanToSpot` and `BurrowTo`. The return uses both, with the same rise,
  walk and window. **My choices:** it throws no gun, keeps its 2.5x speed, and a mine doesn't stop it. All three are as
  before. A mine lengthens the window to 6.5 s (measured with a direct blast, not a real mine).
- The cue is now raised after planning, in the same frame, so a trip that can't happen is no longer announced. That also
  fixes ordinary burrows.
- If no line is found, it logs `[Boss] ... no line to the rock of (6, 15)` and uses the old dive. This happened live with
  337 guns and gate 1 fallen: no rock was announced, no window opened, it stood at (6.1,14.4), and the old gap of 3.45
  came back. The old code still marks the nearest rock as burst there.

## Window rules (`BurrowWindows`, new)

It keeps three things apart: which window was last, how far that was broken, and `Offered` (only after an ordinary burrow).
**The return window counts for the next ordinary burrow only.** Otherwise its broken value would stay until a new window
opens, and one broken return window would cancel every burrow. A window after an ordinary burrow keeps its value, as
before, **so breaking that window still cancels all later burrows, not just the next.** I left that: it also keeps the last
burrow inside the gates. It's a question for the curator.

**On level 20 a partial hit changes nothing.** From road 14 to 18, spot 3 is 10 to 6 cells ahead, and every shortened reach
(18, 14, 10) still holds it. Only a broken window (398 damage with the current bar) changes the next burrow.

## Live on level 20 (frames of 0.02 s)

| | Before (M7b-1) | After |
| --- | --- | --- |
| Stands on the road at | (6.1,14.4), road 13.4 | (6.5,15), road 14.0 |
| Spawn to the first road frame | 843 frames, 16.9 s (B 848) | 1004, 20.1 s (B 1009) |
| Hittable frames before that | 328 | 454 |
| Return rise: frames / hittable | 116 / 99 | 116 / 99 |
| Window | none | 126 frames (2.5 s) |
| Largest gap, drawn body to aim point (rise / window) | 3.45 / - | 0.12 / 0.03 |

- The frames are the same for both fights before the road, except the B trip. Total hittable frames: A 5486 -> 5451 (cut
  off at 120 s), B 1350 -> 1285 (it dies sooner).
- Every frame was logged and drawn with the game camera, without guns and with the B guns plus gate 1 fallen. Each run has
  225 hittable frames in the rise and window. Body pixels: at least 1156 / 1174 in the rise and 2428 / 2459 in the window.
  There is no jump. In the gun run's stills I saw no shot miss the boss. The shots and the blast just before it
  can be hit (around frame 777) fall among small creatures at its rock. Those are the Skitters below; the targets weren't logged.
- The cue names (6,15) as the dive begins (frame 323-324), with 3 s as its length, and the rock bursts on the first
  hittable frame. The whole warning is about 9 s.
- **Guns in its way (real placement check):** none of the five cells on its middle line takes a gun. Cells (3,13), (3,16),
  (5,13) and (5,16) do, and its flank reaches them (half width 1.1). As it faces east, its head also covers the guns in
  column 8 (see `3_return_close_guns.png`). Both are visual overlaps, shared with M7b-1's rise at spot 2. Nothing stands
  on its path. In the gun run, a cannon stood at (5,16).

## The 5.6 damage

**Spencer.** In the no-gun run, all 5.6 in the window in front of gate 1 came from `Game.Hero.Commander.StrikeOnce` (his
blade, seven hits of 0.8). It has no damage source, so the tool reads the call stack. It counts, so I changed nothing.
Read in the code: everything that calls `Hits.Deal` in a level is a gun or its effect, a path object, Spencer or his
abilities. No boss effect or minion does. **His 5.6 also keeps the last burrow inside the gates.** The return
window without guns took 0 damage: he wasn't there.

## Spot 1, (3,8)

Nothing in a fight uses it: it is at road 3, before the return share (road 6). No quake or cue uses it either: the one quake
with a cell uses (22,16), the cameo uses (10,22), and the other quakes have no cell. It is still drawn as a dormant rock
with stakes, has its own closed cells, and is checked by the validator. The briefing says "build where it comes up", so
**this rock misleads the player.** I didn't move or remove it.

## Level 6 and the arena (stage against `stageB`, both rerun, same seed, 0 and 10 guns)

Three of the four cases had 0 different game frames on the first run (level 6 without guns, the arena with 0 and 10).
**Level 6 with 10 guns did not:** 2501 against 2500 frames, and 1375 different lines. The boss was logged one frame earlier.
Shifted by one frame, 306 lines still differ: gun health in 285, boss health in 21 and one last digit of x. No
other field does. I reran that case three times on the same stage code: **0 of 2500 frames differ, all three times.** M7b-1's
own logs also match `stageB`. So I read the odd run as a tool start that was one frame off, not as a code difference, but I
didn't find what caused that frame. With the first of those reruns, 0 of 10,034 frames differ in all four cases.
Lesson: if the first position differs, rerun the case. Don't only shift it.

## Fights A and B (same seed, guns and bar 9956; each run twice, 0 different game lines; a check, not tuning)

| | A before | A after | B before | B after |
| --- | --- | --- | --- | --- |
| Return window, damage | none | 0 | none | **903** (broken, at 398) |
| Ordinary burrows / windows | 0 / 0 | 0 / 0 | 1 / 1 (793 damage in it) | **0 / 0** |
| End | alive, 120 s, cut off at road 61.6 | the same | dead on gate 1 (road 27) | **dead at road 18.7** |
| Lived from spawn (from the first road frame) | 120 (103.1) | 120 (99.9) | 43.1 (26.2) | 36.8 (16.6) |
| Damage dealt | 4107 | 4107 | 9956 | 9956 |

- **B's ordinary burrow is gone.** It broke the return window, so the first burrow was cancelled at road 16.2, which is the
  rule. The second came due at road 18.5, and spot 3 needs 18.0 or less. The third had nothing in reach either.
- **A's guns don't reach spot 2,** so it never hits the new window. Its first quarter falls past gate 1, where no spot is in reach.
- Neither set has an ordinary burrow with a window, or a last burrow past the gates. Two gun sets prove nothing about
  Remco's game. **But point 10 doesn't reliably show the ordinary burrow:** a defence strong enough to take the
  first quarter before road 18 can also break the return window. What every fight now shows, as long as a line exists,
  is the rise out of the rock and its window.

## Found, not changed: creatures called before it joins the road skip the whole defence

**Older than this round; measured in both codes.** Until it joins the road, the boss still has the route from the rig to
the base. `GravemawCall` (first at 15 s, 5 Skitters) uses it (`SpawnMinion` -> `RemainingRoute`). The Skitters run from
the rock straight across the map to the road's end, past every gate. On level 20 they were at x = 33-36 in both codes
(in the new code they start at x 4-5). On `stageB`, level 6 shows the same cross-country route (two in the list were off the road).
Whether they reach the base, and what they do to it, was not checked. A fix changes level 6 and the arena, so the curator has to decide.

**For M7b-2:** count that damage separately, so it isn't blamed on the boss. In waves-off fights, the Skitters near
(16.7,5.8) aren't the boss's. They stood there in every level 20 list, so they were on the field before it came.

## Files, tests, tools

- **New:** `Bosses/BurrowWindows.cs` (and `.meta`). **Changed:** `Bosses/BurrowSignature.cs`, `Levels/BurrowLandings.cs`,
  `Tests/EditMode/RoundM7bTests.cs`. No other script or test differs from M7b-1.
- **Tests:** 20 classes in two batches of 10, **205 of 205** on the final code: RoundM6, M6c, M6d, M7a and M7b, and the
  burrow, boss, level, threat, S5 follow-up and environment classes. RoundM7bTests went from 17 to 31. **No existing test
  was edited.** While writing the new ones I corrected two of my own expectations: road 14, not 13, and spots for the shortening.
  Not run: the full list, the ledger, the bots and PlayMode.
- **Tools:** `rM7b1b_return.sh` (the return: `GUNS`, `WALL`, `FALL`, `PICS`, `STRIKE`, `WHY`, `CELLS`, `OTHERS`), `rM7b1b_why.cs`,
  `rM7b1b_cells.cs` and `rM7b1b_others.cs`. `rM7b1_log.cs` now logs who dealt the damage (`by`) and the cues (`ann`, `up`)
  after the `#`. In `rM7b1b/`: `win.py` (windows and sources), `stage_runs.sh`, `stageB_runs.sh` and `rerun.sh`.
  `stageB` also has `rM7b1b_return.sh` and `rM7b1b_others.cs`. `rM7b1_guns_arg.txt` now holds set B.
- **Stills:** `1_return_rise_bare.png`, `2_return_rise_guns_gate1_fallen.png` and `3_return_close_guns.png`.
- **Not checked:** a real mine, higher speeds, a build, the low profile, the real wave 60 and Psycho.

---

# Round S5 M7b-1 handover (2026-11-29), for M7b-2

**State.** Everything is in the stage only: no copy-back, no commit, no `Docs/` edit. It compiles. Both stage editors are
stopped. Never run `stage.sh make` again. No health, money, harvest, wave or difficulty value was changed; all 20
`Waves_*.asset` files have their old hashes. `stageB` holds the project's code (M7a), plus this round's tools. Remco's
saves were not touched. Evidence: `C:\Users\remco\TowerDefenseWorkers\rM7b1\` (stills in `report\`).

## What changed

1. **One landing rule** (`Levels/BurrowLandings`, `BurrowLanding`, `RoadLine`). For every burrow to a known spot, the boss
   stands on the middle of its own road where the road passes the spot. If that is within `BurrowPower.GateClearance`
   (3 cells, new) of a gate, on either side, it stands in front of that gate instead. It uses the level's gates, so
   standing and fallen gates count the same. Guns play no part. The plan (`BurrowSpots.Of`), the way to the landing and
   the throw all use this landing. The cue keeps the spot's own road point as its key (the same place on level 20).
   A mine that stops the trip uses the same rule (`StandNear`).
2. **An ordinary burrow no longer passes a gate** (`BurrowTarget.Plan(nextGateProgress)`). Read in the code: from road
   43 to 59 it could pick the spot behind gate 3. Only the last burrow may pass (D6; `windowOffered` is unchanged).
3. **One position** (`Bosses/BurrowRise`, `BurrowSignature.BurrowToSpot / RiseOntoRoad`). The trip now ends at the rock. The clip
   carries the game position, then the boss walks onto the road. `EnemyView.Displace` and `ShownPosition` are gone. The
   view takes the clip's own travel out of the pose (`PlayScripted(carried: true)`, `ModelClipPlayer.TravelOf`). The travel is
   baked data: `ModelClip._travel`, 97 values, from `BossTravelBaker` (also called by the creature build).
   `GateClearance` 3, `OntoRoadSeconds` 0.9 (M7a's constant, now data) and `OntoRoadSpeed` 3 are code defaults; the asset
   has no line for them. A way too long for 0.9 s (only after a mine) is walked before the window opens.
4. **The missing body was real.** See below. Fixed with `LoopUnder`, `HandOverTravel` and a guard in `PoseBrace` (view only).
5. **Rocks are gameplay data.** `LevelValidator` checks them (`CheckBurrowRocks`, `CheckBurrowLandings`).
6. **Harvest drone stream:** `LevelSession.OreStream` (3) -> `DroneController` -> `DroneWorld.OreDraws`. One stream per
   level, shared by its harvest drones. Seeded games with a harvest drone can change.

The crack line to a known spot draws from `UnityEngine.Random` again, as before M7a. Nothing in the game reads that
stream for harvest any more.

## Landings, level 20 (measured live; old values from `rM7a_spots.cs`, rerun this round)

| Spot | Old breakout -> stand | New rock -> stand (road) |
| --- | --- | --- |
| (3,8) | (7,8) -> (10,8), off the road | (1.6,10.2) -> (3,7.5) (3) |
| (6,15) | (6,19) -> (6,22) | (4,14.5) -> (6.5,15) (14; corrected by M7b-1b, was 13) |
| (10,22) | (14,22) -> (17,22), **behind gate 1** | (8.3,24.3) -> (10,21.5) (24; gate 1 is at 27) |
| (37,16) | (37,12) -> (37,9), off the road | (39.3,16) -> (36.5,16) (64; corrected by M7b-1b, was 65; behind every gate) |

The way from each rock to its stand crosses only road and closed cells. All four spots were also forced live with no guns.
With 337 guns and gate 1 fallen, the first three landed in the same places. **The fourth found no line to dive along and
used the existing fallback (roar, walk on).** The EditMode test covers the landing and a crack line to all four, with and
without guns and with gate 1 standing and fallen; it doesn't run the dive itself.

## Timings (frames of 0.02 s, known spots)

| | Before | After |
| --- | --- | --- |
| Rise (Surfacing) | 116 | 116 |
| of which it can be hit | 99 | 99 (the first 17 are under the ground, as before) |
| Window | 126 | 126 (326 after a mine, 2.5 + 4 s) |
| Largest gap, drawn body to aim point (rise / window) | 3.65 / 3.04 (spot 3), 4.26 / 3.50 (spot 4) | 0.12 / 0.03 |
| Spine height, lowest in the window | -0.53 (under the road) | 0.47 |
| Third mine strike: rise before its window | not run | 173 frames, 156 hittable (it walks 2.5 cells back round the gate first) |

Trips change because they end at the rock: 110 -> 97 frames in the run without guns, 404 -> 175 in fight B (8.06 ->
3.48 s underground). **The throw** takes the gun nearest to where the boss is at the throw moment, within the same
4 cells (before: within 4 cells of the spot cell). Three live throws started from the cell where it is drawn, at 1.17,
1.31 and 2.10 cells from the gun. So the set of guns it can throw is different: it's now those near the rock.

**Not changed, on purpose:** the rig entrance and (without known spots, or in its fallback) the return dive share their
code with level 6 and the arena. They have no window. Their body is still drawn up to 3.45 ahead of the aim point for 57
hittable frames (1.1 s) each. On level 20 that is now only the rig entrance (M7b-1b) and the fallback. Gate climbs have gaps of 2.6 to 4.0 too. **Guns still visibly miss there.**

## The missing body (real, live game camera, normal culling)

- Old code: the body's 2,700 pixels drop to 35 (11 after the return dive). For one frame it is drawn up to 3.5 ahead.
  Then it is under the road and comes back over about 9 frames. This happens after every breakout, so also on level 6 and
  in the arena (measured there in the frame logs, not in pictures).
- Cause 1: a held clip that has ended has no fade-out left, so `StopOnce` cuts it at once. What showed was the
  `BurrowTravel` loop under it. Now Idle is put under the clip first. Cause 2: the position jumped a frame before the pose did.
- Cause 3, found with this round's tool: `IsBesieging` stays as it was while a mechanic directs the boss, so a half-wound
  blow pose stayed on. Pitched nose down, the rise sank 0.95 under the road (58 pixels). My tool had let the boss
  attack the gate. Read in the code, not reproduced: a boss hitting Spencer as a threshold comes due can get there too.
- After: 900 drawn hittable frames over the four spots, with at least 886 body pixels in the rise and 2,130 in the window. The
  cameo is clean on 176 frames, but that was without the focus moment: the real wave-29 moment was not run.

## Level 6 and the arena

`rM7b1/same.sh`: the same session seed on both codes, waves off, no harvest drone, with 0 and 10 guns on each level. The
game fields of **0 of 10,034 frames differ** (position, heading, concealment, progress, health, window, gun health, throws; 3
throws in each gun run). This was run on the final code. Only the view differs (the fixes above).

## Sanity fight (not tuning; `rM7b1_fight.sh`, Medium, bar 9956.25, same guns and seed, waves off)

`rM6c_boss.sh` can't set a bar or a session seed, and it logs no frames, so it was not run itself: `rM7b1_fight.sh` is the
same fight with those three. Both runs are cut off at 120 s (6000 frames).

| | Set A (12 guns, 1 upgrade) | Set B before | Set B after |
| --- | --- | --- | --- |
| Spot burrow | none (roars) | stands at (17.4,22), behind gate 1 | stands at (10,21.5) |
| End | alive at 0.82 of the road, same before and after | **alive** at 0.91 | **dead** on gate 1, at 0.36 |
| Seconds from spawn (from its return to the road) | 120 (105.5), cut off | 120 (105.4), cut off | 43.1 (28.5) |
| Damage dealt | 4107 | 4644 | 9956 |
| Damage in the window | no window | 278 | 791 (398 breaks it) |
| Cells past gate 1 (road 27) | 34.6 | 41.1 | 0 |

Set A never uses the changed code, so it says nothing about it. I then picked set B (26 guns, 2 upgrades) on one condition,
fixed before I saw any old-code result: it must burrow to spot 3 on the new code. It met that on the first try. The new-code
fights were run twice and repeat exactly; the old-code ones were run once. **With set B the fight is clearly easier.** Two gun
sets don't show what Remco's game would be like, and nothing here shows why his boss died so fast.

## For the measurements of M7b-2

- **The last burrow past the gates will be rare.** It needs an untouched window, and the landing in front of gate 1 is in
  its kill zone. Even without guns Spencer's blade dealt 5.6 damage in that window (M7b-1b), and the last burrow
  was cancelled. In the old run without guns the window was behind gate 1, nothing hit it, and it passed the gates.
- **Spots, after M7b-1b:** spot 2 (road 14) is where it returns. Spot 1 (road 3) can't be used. The first one an ordinary
  burrow can take is spot 3 (road 24), and it must be due before road 18. Spot 4 is at 64. The sanity fight above is
  the old return: use the M7b-1b one.
- M6c's bars (9956 / 22899) were measured on the old landing.
- **Ledger:** only level 20 changed. Hard wave 60 1.57 -> 1.53, Psycho wave 60 2.35 -> 2.39, Psycho wave 48 1.46 -> 1.41 (cap
  1.40), wave 53 1.93 -> 1.92: back to the values from before M7a. 20 wave lines differ in all, the others by 0.02 at
  most. Eleven monoculture lines differ, all on level 20. The bot was not replayed.
- **Boss ground:** level 19 is identical. On level 20, (10,6) and (8,5) go `Open` -> `Fragile` (as before M7a), (1,10) `Fragile`
  -> `Open` and (3,11) `Rock` -> `Open`. The decor on those last two is gone; both cells stay closed to guns.
- **Closed cells:** 16, as before. Now (1,9) (1,11) (2,9) (2,10) (2,11) (3,10), (3,14) (3,15) (4,13..16) (5,14) (5,15), (8,23)
  (9,23). Rock 4 closes none. The nearest to a gate is 4.12 cells. M7a's 16 are open again.
- The calibration was already stale (the generator warned).

## Files

- **New:** `Levels/RoadLine.cs`, `BurrowLanding.cs`, `BurrowLandings.cs`; `Bosses/BurrowRise.cs`;
  `Editor/BlenderModels/BossTravelBaker.cs`; `Tests/EditMode/RoundM7bTests.cs` (and their `.meta` files).
- **Changed scripts:** `Boot/LevelBootstrapper`; `Bosses/` `BossClip`, `BossRoutes` (`CrackBeyondField`), `BurrowSignature`,
  `BurrowSpots`, `BurrowSpotView`, `BurrowTarget`, `WeakPointView`; `Core/ModelArt/` `ModelClip`, `ModelClipPlayer`; `Drones/`
  `Drone`, `DroneWorld`; `Enemies/` `BurrowPower`, `EnemyView`; `Levels/` `DroneController`, `LevelDefinition`, `LevelSession`,
  `LevelValidator`; `Editor/` `BlenderArtBuilder`, `CampaignLevelSpec`, `LevelSpecs.Crystal.18_20`; tests `BurrowTargetTests`,
  `RoundM7aTests`.
- **Changed assets (4):** `Data/Art/Gravemaw.asset` (`_travel`), `Data/Levels/Level_C1_20.asset`, `Level_C1_20_albedo.png`,
  `Level_C1_20_emission.png`. Tools: the two ledger files, the `rM7b1_*` tools, and the argument files `frames_arg`,
  `r88c_cam_arg` and `rM4e_gate_arg` (run state only).
- **Regen, run twice (the second after the rocks moved):** `stage.sh run ApplyRoundM7b1.cs ApplyRoundM7b1.Run` = `BossTravelBaker.Bake(Gravemaw)`,
  `ApplyCampaignLevels("C1_20")`, `ApplyLookVariants("C1_20")`. The other M7a steps (landmarks, span shoulders) don't
  apply to level 20. No new text keys.

## Tests

31 classes in three batches of 10, 11 and 10, after the last code edit: **306 of 306**. These are the burrow, boss, level, layout, environment, decor,
creature, clip, drone and ledger classes, RoundM6, M6c, M6d, M7a and M7b, and Round88b (threat), 88r and 88t. Not run:
the full list (yours), and the PlayMode tests.

**FLAG, existing tests edited:**
1. `BurrowTargetTests.AnOrdinaryBurrow_MayAlsoCarryItPastAGate_AndSaysSo` pinned the old plan. It is now
   `..._NeverCarriesItPastTheNextGate`, by point 0. The new parameter defaults to infinity, so other callers are unchanged.
2. `RoundM7aTests.ABossTakenOffTheField_IsNoLongerShownBesideItsPlace` was removed: it tested `Displace`, which is gone.

## Tools (from the stage, `TD_STAGE_GRAPHICS=1 stage.sh start`; one graphics editor at a time)

- `rM7b1_four.sh`: forces each spot. `SPOTS="0 1 2 3"`, `WALL=1`, `FALL=1`, `STRIKE=45`, `PICS=1` (live frames), `NAME`.
- `rM7b1_boss.sh <guns> <chunks>`: logs every frame. `NODE=5|arena|19`, `GATE`, `PICS=1`, `NODRIVE=1`. `rM7b1_arena.cs` enters the arena.
- `rM7b1_fight.sh <chunks>`: copy `rM7b1_guns_A.txt` or `_B.txt` over `rM7b1_guns_arg.txt` first. `rM7b1_bar.cs` sets the bar
  and can be changed to a very large one for point 3.
- `rM7b1_rocks.sh` (stills and cameo), `rM7b1_clip.cs` (bones of a clip). Outside the stage, in `rM7b1/`: `an.py` (log summary),
  `cmp.py` with `same.sh` (level 6 and arena), `px.py` (pixels), `place.py` (first search for rock cells), `tests.sh`.
- `PICS=1` chunks can report a 5 s pipeline timeout while the editor finishes the work. Check the log, not the message.
- Stopping a background task doesn't stop its child shells. Stop those by script name.

## Not checked, or checked before the last edit

- The last code edit only affects a way too long for 0.9 s, which needs a mine. After it, I reran the bare and strike runs,
  both fights, the level 6 and arena replay, and the tests. I did not rerun the picture runs, the 337-gun run or the cameo
  run. They did run on the final rocks and with the pose fix.
- Not run: higher game speeds, a player build, the low quality profile, a real mine, and the fallback without a rock (EditMode
  only). The strike was a direct blast through the tool.
- (Fixed in M7b-1b: `SurfaceAnnounced` is now only raised when the dive is possible.)
- While a boss is in an act, `PathProgress` and `DistanceToGoal` keep their old values, so guns still rank it as if it were
  where it dived. This is older than this round and was not changed. Range, aiming and hits use its position.
