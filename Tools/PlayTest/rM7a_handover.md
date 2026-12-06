# Round S5 M7a handover (2026-11-29)

Read `rM7a_status_section.md` first. Stills: `C:\Users\remco\TowerDefenseWorkers\rM7a\report\`.

- **State.** Nothing committed. Written before the copy-back: the round's report has its result. Remco's saves were not touched.
- **For M7b (it owns the balance):**
  - The Gravemaw stands past its spot. With no guns the landings (`rM7a_spots.cs`, travel 3.45) are (3,8) -> (10,8),
    (6,15) -> (6,22), (10,22) -> **(17,22), behind gate 1 at (13,22)**, and (37,16) -> (37,9). The rocks (`BossRocks` in
    `LevelSpecs.Crystal.18_20.cs`) were placed by these landings: move them when a landing changes, and re-run
    `RoundM7aTests.TheBurrowRocks_...`. Moving a rock also moves the closed cells under it. A rock further than
    5 cells (`MostRockCells`) from where the boss ends up is not used: the boss is shown on the road then.
  - Closed on level 20 in this round: (9,4) (9,5) (9,6) (10,4) (10,5) (11,5) (11,6) and (2..4, 21..23).
  - Climb layer against the old code: level 19 equal; level 20 only (10,6) and (8,5), `Fragile` -> `Open`.
  - The closed cells move level 20's ledger a little (status section, "What reaches the game"): Psycho wave 48 1.41 -> 1.46
    and Hard wave 60 1.53 -> 1.57 are the largest.
  - Bot reference, sensible, seed 1, Medium, as of this round: level 20 60/60, 3 stars, 1216.4 s, 6618 coins left
    (old code: 1217.2 s, 6654); level 19 50/50, 2 stars, base 441.5, 1140.6 s (the same as the old code). The old code
    run twice is identical, so a seeded game is a real A/B test. No skilled plan is recorded for these two levels.
  - After a dive to a known spot `UnityEngine.Random` is not where the old code left it (the line drawn to the rock
    takes nothing from it any more).
- **Open, left as they are:**
  - While the boss comes up at its rock, guns aim at its place on the road: shots visibly miss for about 2 s.
    Fixing that would mean aiming at the drawn body, which is combat code.
  - For one sampled frame after the rise ends, the boss's body is missing in the stills, with the old code as well.
    It may be the still's culling; it was not looked into.
  - Creatures that are on the span when it falls walk on over the hole, as before (the road closes to new ones only).
  - The film's numbers have no option to switch them off. While the boss is shown at its rock they rise from its
    place on the road.
  - The cameo's words play once per save, and the id is the asset's name (`DialogueDefinition.Id => name`).
  - The flat colour of level 18's streams has no player-build check (emission keyword), and nor do the hole's `Game/DepthPunch`
    materials.
- **Story triggers on a road** are saved with their road now (`ProjectGenerator.Story.WriteTriggers`). Level 17 was not
  regenerated; `Scripts/rM7a_storyroads.cs` set the same value on it (path 3) and Unity wrote three new empty
  fields at their defaults.
- **Edited existing test (FLAG):** `EnvironmentArtTests.Layout_PutsAKerb...` now leaves out the rungs of a bridge.
  It fell with 276 kerbs for 288 sides: the 12 sides of level 19's two bridges (three rungs each), which have parapets.
- **Tools** (from the stage, `TD_STAGE_GRAPHICS=1`): `rM7a_boss.sh` (frame log, `SHOOT=1` stills; session seed),
  `rM7a_film.sh` (acid, allocations), `rM7a_dark.sh` (creature contrast), `rM7a_lava.sh` (`HIDE=...` names a culprit),
  `rM7a_focus.sh normal|real|escape|pad|pause|click|padlost|menu` (`SPEED`, `DRONES`, `NODE`, `TOWAVE`, `LAST`),
  `rM7a_marker.sh`, `rM7a_rocks.sh`, `rM7a_block.sh`, `rM7a_back.sh`, `rM7a_log.sh win|loss|boss` (with
  `TD_PLAYLOG=1`), `rM7a_climb.cs` through `rM7a_probe.sh`, `rM7a_queue.cs`, `Scripts/rM7a_tiles.cs`,
  `Scripts/rM7a_ridges.cs`. A frame in these runs is 0.02 s.
- **Before and after:** `TowerDefenseWorkers/stageB` holds the project's code from before this round and has its own product
  name. Two graphics editors at once crashed stageB once during a still: run them one at a time.
- `pressure.sh` and `workers.sh` read the MD5 of Remco's save. This round ran a temporary copy with that folder blanked out.
