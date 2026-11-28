# Round 88n handover (2026-11-25, late evening)

Read `r88n_status_section.md` first (what is built), then `r88n_level_guide_section.md`. The work was done in the stage
(TowerDefenseWorkers/stage) and **copied back once, at about 23:55**, when the open editor was stopped (Remco played
from about 22:20 to 23:40). The open editor compiled clean after it (0 errors, the known CS0618). The stage and the
project are in step; work in the stage. The curator's deleted `AirRaidAlertView.cs` / `AirRaidWarning.cs` are gone
from the stage too.

## Built this round (all in the stage, compile clean, targeted tests green)
1. Positional raids: rule, routes of the three split maps, preview rows with flyers, checks and tests.
2. Task 1b, logic only: a flyer has one target at a time (stop, brace, strike, fly on; base tempo), data per kind,
   model hook, `EscortGateShare` for a level boss's brood, Hard's raid lean as low as Medium's.
3. The lean dealt by threat (heaviest first) and a swarm's half share of the lean.
4. Preview rows larger and under the chips; rubble defaults raised.

## Not done, in the curator's order
1. **Task 1b, the rest.**
   - *Walkers.* Cragback, Shardback, Stinger, Bulwark (and the walking bosses) still fire at guns while walking
     (`Enemy.TryAttackStructure`). The stop-and-strike code (`Enemy.IsStrikingGun`) is general; it runs for flyers
     only (`Step`). A walker needs no budget for its whole walk but a stop per blow: wind-up + recovery each time a
     gun is in reach. That slows every plated walker inside a kill zone, so it moves the ground balance of every
     level: do it as its own step with a bot cycle, not on top of a tuning.
   - *Poses.* None built. `Enemy.Braced(target, seconds)` fires when a wind-up starts, `Enemy.IsStriking` is true
     while it stands still; `EnemyView.OnAttacked` (line ~2100) is where the blow's pose is played today.
   - *Model for walkers:* `EnemyStats.StrikeSeconds` is filled for flyers only.
   - *The Core Wisp on Hard.* `EscortGateShare` 0.4 is a first number, not measured. Measure with a trace:
     `PR_KEEPTRACE=1 R88L_SEEDS=1 bash Tools/PlayTest/r88l_batch.sh 2 C1_03 r88n_tr 1 2 "strategy<best> sensible"`,
     then read `../w1/Logs/probe_trace.txt` round wave 10 ("boss +Ns" lines, gates lost). Target: a held group of
     three loses about one gate. `BossGateShare` (0.5) is the boss's own bite.
   - *The human target.* Shard Ridge Hard must be won by a person in one or two tries; err on the easy side. The bot
     table of this state is in the status section; if Hard still reads hard for the bots, lower the leaning raid's
     ground first (`WaveComposer.RaidGroundShare`: it is a full wave under each of four late raids), then the level
     scalar (0.85). Start-money pins stay.
2. **Crysium Vein Hard / Psycho, Fault Line Hard** (tasks 2 and 3): see the table. Tune only after 1b is settled; every
   number moved with the flyer rule. Fault Line Hard by its level scalar (`wave_tuning.txt`, `r88m_scalar.sh C1_04
   <value>`), between Shard Ridge Hard and Crysium Vein Hard on `level_ladder.py` (needs a batch on the ladder of
   multiples: the Hard reference rung is "sensible").
3. **Stills** not taken: the rows under the chips (720p and 1080p, a raid, a boss wave), the rubble at whole-map zoom
   on the five rebuilt levels (restart the stage's editor first: a `VisualTheme` default changed), the flight routes
   in the recon view, a flyer mid-wind-up.
4. **Picks batch** for the three split maps on the ladder of multiples (`skilled_picks.py`); the plans were searched
   again this round (`r88l_search.sh`, twice), so `skilled_picks.txt` names strategies of the old search: its lines
   for C1_03 / C1_04 / C1_06 are stale until that batch.
5. **Full EditMode suite**: see the status section for whether it was run.
6. Docs: apply `r88n_status_section.md`, `r88n_level_guide_section.md`; WAVE_GRAMMAR needs `RaidLean`, `SwarmLean`,
   the threat deal; COMMANDS needs `r88n_cycle.sh`, `r88n_fronts.py`, `r88n_wave.cs`, `r88n_deal.cs`,
   `ApplyRound88n.cs`.

## How to measure
- One cycle (plan search of the three maps, then every strategy and the sensible rung on seeds 1-3 at x1, two clones):
  `bash Tools/PlayTest/r88n_cycle.sh <name> search` (about 55 minutes; `nosearch` skips the search, about 30).
  Tables in `../<name>.out`, records `Tools/PlayTest/pressure_<name>_{sr,fl,cv}_records.txt`.
  Do not edit `Assets` in the stage while it runs: every batch syncs the clones from the stage when it starts and the
  search restarts the stage's editor.
- After a rule or script change: `stage.sh compile`, `stage.sh run ApplyRound68.cs ApplyRound68.Run` (the waves),
  `stage.sh run ApplyRound88n.cs ApplyRound88n.Run` (flight routes and flyer data; safe to run again).
- A wave set per front: `python -I Tools/PlayTest/r88n_fronts.py Assets/_Project/Data/Waves/Waves_C1_03.asset 3 Hard`.
- How a wave is dealt: `r88n_deal_arg.txt` "C1_03 2 7,9", then `r88m_eval.sh Tools/PlayTest/r88n_deal.cs`.

## State of the machines
- The stage's editor is running with graphics (started by the last plan search). No worker clone runs once the cycle
  has finished. Backups of this round's starting data: `C:\Users\remco\TowerDefenseWorkers\r88n_*` (level and wave
  assets before, the plans before the first search in `r88n_plans_before`).
- Obsolete in the project after the copy back (the copy back never deletes): the `Tools/PlayTest/Plans/Level_C1_03_*`,
  `_04_*`, `_06_*` files the stage no longer has (compare the two `Plans` folders), plus the lists of rounds 88j-88m.
