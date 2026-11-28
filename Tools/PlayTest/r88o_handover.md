# Round 88o handover (2026-11-26, about 03:15)

Read `r88o_status_section.md` (what is built, tables, open items), then `r88o_level_guide_section.md`. The round was
finished, not cut short: this file is the short list for whoever goes on.

- **State.** The stage and the project are in step (copied back twice, the open editor stopped both times and compiled
  clean). Nothing is committed. The stage's editor and the worker clones are stopped.
- **Not written to Docs/** (the worker may not): `r88o_status_section.md` (with the WAVE_GRAMMAR and COMMANDS
  subsections at its end), `r88o_level_guide_section.md`; round 88n's sections are still to be applied too.
- **First thing to learn**: Remco's play of Shard Ridge on Hard (350). The bots cannot settle the human target: the
  skilled strategies win it with room (x1.12 held), the sensible bot loses the last wave to a trickle of Skitters at
  a base it gave no ground gun. If he finds it hard: lower `RaidGround` Hard (0.75) further or the level scalar
  (0.85); if the trickle is what kills him too, look at the Brood Mother's brood on a fallen gate.
- **Levers used this round**: `WaveGrammarRules.RaidGround` (per difficulty), start money per cell
  (`r88e_start_money_arg.txt` + `start_money_pins.txt` + `Round88eStartMoney.Set`), walker data
  (`ProjectGenerator.WalkerStrikes` + `ApplyRound88o.cs`), `BalanceRules.GroundStrikeCover` (model only).
- **Known red**: the stale grace gate in `CombatRulesTests`; `ContinentFinaleTests.BossHealthShare_...` ("Shattered
  Easy ... 1.17x"; not caused by the walkers' model hook, origin unknown).
- **Measure**: `bash Tools/PlayTest/r88n_cycle.sh <name> search|nosearch`; one cell:
  `R88L_SEEDS="1 2 3" bash Tools/PlayTest/r88l_batch.sh <node> <key> <name> 1 <difficulty>`; a trace with gate counts:
  `PR_KEEPTRACE=1 R88L_SEEDS=1 bash Tools/PlayTest/r88l_batch.sh 2 C1_03 <name> 1 2 "sensible"`, then
  `../w1/Logs/probe_trace.txt`.
- **Backups outside the project**: `TowerDefenseWorkers/r88o_before` (waves and levels before the round),
  `r88o_start_money_arg_before.txt`, `r88o_skilled_picks_before.txt`.
- **Obsolete in the project** (the copy back never deletes): the `Tools/PlayTest/Plans/Level_C1_0x_*` files the stage
  no longer has (compare the two `Plans` folders), `Tools/PlayTest/pressure_r88o_tr*` (trace batches, superseded).
