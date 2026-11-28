# Round 88r handover (2026-11-26, night)

Read `r88r_status_section.md` (what is built, the guard run, the stills, open items). The round was finished.

- **State.** Stage and project in step after the copy back at the end of the round. Nothing committed. The stage's
  editor and the worker clones are stopped.
- **Not written to Docs/**: `r88r_status_section.md` (and 88n to 88q's sections are still to be applied).
- **First thing to learn**: Remco's play of Shard Ridge on Hard: the rings of the bosses, the themed attacks (bold
  enough, too much?), drones left alone, and whether Hard is a notch harder (the bot guard went 3/3).
- **Levers**: `StrikeLook` (one table per theme), `StrikeImpactView` constants (flash, light, shock ring, decal
  boost), `ProjectGenerator.StrikeLooks` (theme, style, colour per kind; apply with
  `stage.sh run ApplyRound88o.cs ApplyRound88o.Run`), `BalanceRules.PlatedHealth`.
- **Known red**: the stale grace gate in `CombatRulesTests`.
- **Obsolete in the project**: `Assets/_Project/Scripts/Enemies/BoltBurst.cs` (+ .meta); from earlier rounds the
  `Tools/PlayTest/Plans/Level_C1_0x_*` files, `pressure_r88o_tr*`, `r88o_brace_stills.sh`.
