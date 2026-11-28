# Round 88m handover (2026-11-25)

Read `r88m_status_section.md` first: it is the full account of what is in the project. The stage
(`C:\Users\remco\TowerDefenseWorkers\stage`) and the project are in step after the last copy back; work in the stage.

## Done and copied back
1. Step 1: Shard Ridge scalar 0.85.
2. Step 2: the front lean (grammar rule, per-road rows in the preview, MAIN PUSH pulse, Voss's first-swing call) on
   Shard Ridge, Fault Line, Crysium Vein.
3. Curator items A (air-raid alert removed), B (rough closed ground), C (`SplitFrontWalkers` per difficulty, Hard 0.69).

## Not done: step 3, positional raids
Nothing of it is built. What was found while reading the code:
- `WaveComposer.AddFlyers` splits every raid evenly over `NorthAirRoute` (path 1) and `SouthAirRoute` (path 2), the
  second 2.5 s behind the first. A lean per raid belongs there: a `WaveGrammar` plan like `LeanOn` (raids in turns
  on one route, share per difficulty), the composer deals the flyers by it.
- A raid's ground stream is thin on purpose (`AirGroundShare` 0.4 of the front budget) and a raid never leans on the
  ground (`WaveGrammar.CanLean` excludes `Kind.Air`). "A leaning raid rides a normal ground wave on the matching
  front" means lifting both for the leaning raid: its ground share to the plain wave's and its walkers leaning on
  the front under the heavy route. That moves the raid's bodies and coins, so say so in the report and re-check the
  start-money rule (`StartMoneyRule` reads the first raid only).
- Which front lies under which air route is not in the script; the level's flying paths are in `LevelDefinition.Paths`
  (`Flying`). The script would need it stated (as `FrontGround` is) with a test that holds it to the level.
- The level rule (a route crosses a gate group's kill zone; no single build cell covers both routes before the base
  ring) needs a check in `LayoutChecks.CheckForward` and, for Shard Ridge, new air routes: see how
  `ProjectGenerator.Templates` writes the flying paths from the `RoadLayout` and `r88i_relayout.sh C1_03` (the relayout
  must draw attempt 2 again so the ground does not move; compare `Level_C1_03.asset` before and after).
- The preview: `FrontSplit` counts walkers only. A leaning raid would want the flyers per route in the same rows or
  a mark on the heavy route's entrance.

## Open, in order
1. Step 3 (above).
2. Remco's verdict on Hard with the lean and the 0.69 factor; both are single numbers (`WaveGrammarRules.FrontLean`,
   `BalanceRules.SplitFrontWalkers`), then `stage.sh run ApplyRound68.cs ApplyRound68.Run` and compare the wave assets.
3. Crysium Vein Hard / Psycho: no bot run won with the lean (Hard at 0.69: 0/8, `pressure_r88m_c_cv_records.txt`).
4. The threat-weighted deal (status, open item 2) if the south track is too lumpy in play.
5. The localisation tables and the arena copies (status, open item 4).
6. Docs: apply `r88m_status_section.md`, `r88m_level_guide_section.md` and the pending 88j / 88k / 88l sections.

## State of the machines
- The stage's editor was stopped at the end of the run; no worker clone is running. Start it with
  `TD_STAGE_GRAPHICS=1 bash Tools/PlayTest/stage.sh start` (graphics are needed for stills).
- Backups of the wave assets before each change: `C:\Users\remco\TowerDefenseWorkers\r88m_*` (text dumps and assets).
