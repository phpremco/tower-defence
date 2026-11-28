# Round 88p handover (2026-11-26, evening)

Read `r88p_status_section.md` (what is built, the guard table, the stills, open items). The round was finished.

- **State.** The stage and the project are in step after the copy back at the end of the round. Nothing is committed.
  The stage's editor and the worker clones are stopped.
- **Not written to Docs/** (the worker may not): `r88p_status_section.md` with its level-guide, wave-grammar and
  commands subsections; rounds 88n and 88o's sections are still to be applied too.
- **First thing to learn**: Remco's play of Shard Ridge on Hard (350): one notch harder (bosses x1.12, plated walkers
  x1.2), and does a blow on a gun read now? If Hard is too much: `BalanceRules.PlatedHealth` Hard 1.2 -> 1.12, then
  `stage.sh run ApplyWaves.cs ApplyWaves.Run`.
- **Levers of this round**: `BalanceRules.BossDifficulty`, `BalanceRules.PlatedHealth`; the look of a strike in
  `ProjectGenerator.StrikeLooks` (data), `StrikePose` (the body), `EnemyBraceView` (mark, burst, thrown glob).
- **Known red**: the stale grace gate in `CombatRulesTests`. `ContinentFinaleTests` is green again.
- **Plain still**: the slam's ring (a thin circle), the glob's wake (a pale ribbon), the Shardback's slight crouch.
- **Obsolete in the project** (the copy back never deletes): the `Tools/PlayTest/Plans/Level_C1_0x_*` files the stage
  no longer has, `Tools/PlayTest/pressure_r88o_tr*`, `Tools/PlayTest/r88o_brace_stills.sh` (superseded by
  `r88p_strike_stills.sh`; `r88o_brace.cs` is still used).
