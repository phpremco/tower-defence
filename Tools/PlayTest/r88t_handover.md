# Round 88t handover (2026-11-27)

Read `r88t_status_section.md` (what changed, the guard table, open items). The round was finished, not cut short.

- **State.** Stage and project in step after the copy back at the end of the round; the open editor recompiled
  clean. Nothing committed. The stage's editor and the worker
  clones are stopped.
- **Drone energy in one place**: `BalanceRules` (`DroneEnergyStart` 0, `DroneEnergyPerSecond` 0.5,
  `DroneEnergyPerWave` 10, `DroneEnergyCap` 250, `DroneEnergyFactor` 1 / 1 / 1 / 1.5, `RepairDroneEnergy` 100,
  `HarvestDroneEnergy` 150, `AttackDroneEnergy` 150, `HarvestLoad` 6), then
  `bash Tools/PlayTest/stage.sh run ApplyRound88t.cs ApplyRound88t.Run` (difficulty profiles and drones), then
  Round88tTests.
- **Bot version 5**: the sensible and the skilled rung launch drones from the energy store. `skilled_picks.txt` and
  every records file before `pressure_r88t_*` are version 4.
- **First thing to learn**: Remco's play of Shard Ridge on Medium and on Hard with free drones. The plain player's
  Hard got easier (sensible bot 0/3 -> 2/3); the lever is `DroneEnergyFactor` for Hard.
- **Next balance work**: search the plans again (they open with a wave-1 harvester bought with coins, which no
  longer exists), measure every cell, then decide on the wave ledger's ore term (`BalanceLedger`, the comment at
  `HarvesterCost`) and a new solve.
- **Measure**: `R88S_WORKERS=5 R88S_CELLS="C1_03:1:sensible C1_03:2:strategy13" bash Tools/PlayTest/r88s_batch.sh <name>`;
  another data state without touching the stage: `PR_OVERLAY='C:\Users\remco\TowerDefenseWorkers\<folder>'` with
  the changed assets at their project paths (examples: `TowerDefenseWorkers/r88t_ovA` to `r88t_ovE`).
- **Never** start the EditMode class `PlanSearchTests` by name: it is the plan search and rewrites
  `Tools/PlayTest/Plans` (it happened once this round; the plans were put back from the project).
- **Known red**: the stale grace gate in `CombatRulesTests`; `LocalisationTests` (four boss-arena names without a
  table key, older than this round).
- **Not written to Docs/**: `r88t_status_section.md` (88n to 88s's sections are still to be applied too).
- **Obsolete in the project**: `Scripts/Enemies/BoltBurst.cs` (+ .meta), from round 88r.
