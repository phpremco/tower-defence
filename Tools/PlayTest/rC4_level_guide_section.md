<!-- S5 round C4: this text belongs in Docs/LEVEL_GUIDE.md, after "Balancing a long level (S5 round C3)". The agent may not write Docs/. -->

## Hard on the sensible bot, and thinning a crowd (S5 round C4)

- **Hard is calibrated on the sensible bot** (curator, 2026-11-27, after Remco fell on Sparkfield Hard at a point where
  the bot won two seeds of three): target "wins every seed, some of the base lost on some seeds". A searched plan
  keeping the base whole there is fine. Psycho stays on the plans (skilled wins two seeds of three or more).
- **The HUD reads BOSS while any boss is alive.** A report of "a boss wave" on a wave without one means the second boss
  outlived its wave: lower `EarlyBossShare` first.
- **`WaveScriptSpec.Crowd`**: `Crowd = new[] { Crowd(19, 22, Hard, Hard, 0.7f) }` spends 0.7 of the budget of waves 19
  to 22 on Hard. Fewer heads and less kill money, the same health per creature, bosses untouched. Use it where the
  complaint is numbers against affordable guns, or to thin the boss's own wave and the waves behind it when a cell is
  all or nothing on the second boss (Prism Causeway Hard: 13-18 at 0.6). `WalkerShare` below one is allowed for Hard.
- **A cliff level takes its base loss from raids**: `AirRaidScale` per difficulty (Whistling Narrows 1.5 on Medium and
  Hard) cost 2-4 % of the base on Hard without losing a seed, where 3 % more walker health lost the cell.
- **Keep a raid three waves or more before the second boss**: the sky gun it asks for is paid by selling a ground gun.
- **A lengthened level**: first guess old scalar x (new waves / old waves), then the ladder (7: x0.71 of that, 8: x1.07,
  9: x1.15, 10: x0.93). Early heavy waves of a long level are over in seconds: a default rift group after them can
  break the grammar's 16 s of silence (keep the wave free with an empty `Surprise(wave, 0, Psycho)`), and a leaning
  wave needs enough bodies to be dealt unevenly (raise `Budget`).
- **The step scripts of the round** (`TowerDefenseWorkers/rC4/`): `apply.sh` (compile, levels 7-10), `sb.sh <name>
  "<nodes>" "<diffs>" "<keys>" "<batch diffs>"` (search + batch + table; 5 workers when the open editor is stopped,
  else 2), `tests.sh <classes>` (EditMode on the stage with the failure texts), `wait.sh <name>`.
