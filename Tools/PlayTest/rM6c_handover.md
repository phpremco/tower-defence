# Round S5 M6c handover (2026-11-29)

Read `rM6c_status_section.md` first, then `rM6b_handover.md` and `rM6_handover.md` for the rounds it follows.

- **State.** Nothing committed. **Not copied back**: one test is red (see "Open" below and the last line). Remco's saves untouched (`pressure.sh` only reads the save's
  MD5). The stage editor and every worker clone are stopped at the end of the round.
- **This round** (balance of levels 18-20 on the stage that holds M6 and M6b):
  1. The Gravemaw's finale at Drillhead Prime is a fight: its dive from the rig to the road's start is fixed (it
     walked from the rig to the road's end by the base), it has a health multiplier of its own per difficulty
     (`WaveScriptSpec.FinaleBossHealth`), it throws the gun nearest a known spot, and its last burrow passes the
     gates only when a window was offered and left alone. Status section 1.
  2. Levels 18-20 played on Medium and Hard (and 20 on Psycho) with the sensible bot, seed 1. Status section 2.
  3. Drillhead Prime's leaning waves dealt by their share; the scalar-per-length rule capped at 36 waves.
- **The curator's rulings** on M6b's three FLAGGED test edits (accepted) needed no change here.
- **Open, blocks the copy-back**: `Round83Tests.AWavesPressure_NeverFalls_AsItsCreaturesGrowTougher`. Red since M6
  on C1_18 Hard wave 31; listed in full it is eleven waves on levels 18, 19 and 20 (status section 4), in the acts
  whose roster holds a Lichenhide and a Bulwark (checked per wave on 18 only). It is the ledger's fault (a regrower and plate in one wave: the pressure
  falls as the health rises), not the data's. Next step: read how `WaveLoad` adds the regrown body
  (`RegrowFactor`) and how `Ledger.Evaluate` shares the kill time between plate and body, with
  `Tools/PlayTest/Scripts/rM6c_falls.cs` ("C1_18", "C1_18 Lichenhide") as the fast check (20 s a level; the test
  takes 3 minutes and shows one wave). After a ledger fix the waves of 18-20 must be solved again and the seven
  games replayed. Everything else on the list is green (Tests, status section 7).
- **FLAGGED** (status section 5): the `Round88bThreatTests` edit for a continent boss in a campaign level,
  `BalanceRules.LevelScalarWavesMost`, the two pieces of Gravemaw behaviour built here, the size of its bars, Hard a
  step easy on 18 and 20, the stale calibration.
- **Not done**: Easy and Psycho of the finale are not measured (Psycho's sensible bot loses to the walkers on wave
  53); no skilled plan for 18-20; seeds 2 and 3; the new boss barks, ORA's last-burrow warning, the Codex text and
  the HUD line of M6's list.

## Lessons for the playbook

- **Read the boss lines of the trace before you touch a boss's health.** M6 reported "122k, cannot be beaten"; the
  trace said the Gravemaw stood at 0.97 of the road from the first second and no gun had fired at it. Its dive to
  the road's start had failed and it had walked from the rig to the base. Number: bar 65k on Medium, health 1.00
  after 50 s, base 781 -> 19.
- **"Lost on the boss wave" is not "lost to the boss".** Molten Stair Medium lost on wave 40 with every gate down
  and the base at 147 of 800 before the Roller King reached the first gate: a walker cliff. Walker share 1 -> 0.95
  won with the base whole and the same King (7756) died at 0.39 of the road. A lever built for the boss was taken
  out again.
- **A continent boss must not take its wave's multiplier.** That multiplier is the walkers' (x1.63 at wave 60 on
  Medium) and moves with the scalar. Give it its own per difficulty (`FinaleBossHealth`) and tune it alone.
- **On a map of two roads a boss meets only its own road's guns, and only where the bot built.** The sensible bot
  took 9k-12k off the Gravemaw on Medium and about 25k on Hard in the first gate's kill zone and nothing after it:
  that, not the arena's figure (99.6k on Medium), is the size of a finale boss on the real level. Bars now 9956 /
  22899.
- **A boss fight is all or nothing.** The boss dies or takes the base, so "won with the base whole" can be within
  10 % of a loss. Judge a boss by where it fell (road share and seconds), not by the base that is left.
- **A burrow that passes the gates needs a window before it.** With no rock ahead when the thresholds came due, no
  window opened and the last burrow was a scripted loss. Rule now in `BurrowTarget.Plan`; when placing spots, check
  that the first burrow (75 %) can find one: the boss must be hurt before it is within 6 cells of the last spot in
  front of the gates.
- **A point "x % along the road" must not land on a turn.** `ReturnToRoadShare` 0.08 of ten waypoints is the first
  corner on Drillhead Prime; the cell of a turn points along the leg into it. `RoundM6cTests` checks every level a
  burrower closes.
- **Tests that loop over levels stop at their first failure.** Round83's scalar floor hid levels 19 and 20 behind
  18; Round88m hid ten leaning waves behind two; Round83's falling pressure hid eleven waves on three levels behind
  one. Scan the whole level with a tool before fixing the one in the
  message (`rM6c_packs.cs`).
- **A lone heavy creature breaks a leaning wave.** One Bulwark is a third to a half of a wave at the composer's
  multiplier of one; the lean then cannot be dealt within 0.08 of its share. Fix by the troop's weight (so there
  are 0 or 2+ of them) and smaller packs of the small creature (Skitter 8 -> 5), not by the lean.
- **Hard is richer than Medium, not harder, on a swarm level.** Hard's difficulty scale is 1.074 against Medium's
  1.634 while it sends 1.3 times the heads and earns 1.5 times the money: at walker share 1 its walkers are 24 %
  lighter than Medium's. Share for equal threat per coin = 1.5 x 1.634 / (1.3 x 1.15 x 1.074) = about 1.55; start a
  swarm level's Hard there, not at 1.
- **The walker share moves the boss ladder.** A last boss on its floor (3 x the toughest walker) follows the share:
  Molten Stair Hard 1.35 -> 1.55 raised its King 7824 -> 8982, and the level after it had to raise its last boss
  (Kestrel Drop Hard 1.07 -> 1.22). Check the next level's rung in the same regen.
- **A regrower and plate in one wave make the ledger's pressure fall as health rises.** Molten Stair's
  falling waves hold a Lichenhide and a Bulwark, and with either kind left out none falls (11 waves fall on 18-20,
  none on 15 and 17). Until the ledger is fixed, do not put the two in one wave of a new level.
- **The scalar-per-length floor credits no more than 36 waves.** 40 / 50 / 60 waves stand at 1.65 / 2.0 / 1.8.
- **Bot games are cheap, regens are not.** Seven games on three clones take about four minutes; a regen of 18-20
  takes about five. Batch the data changes, not the games.

## Tools

`TowerDefenseWorkers/rM6c/`: `apply.sh`, `regen.sh <label>` (as rM6b's; md5 against `md5_before.txt`, the data at the
start of this round), `play.sh <name> "<units>"` (keeps the probe's traces in `traces/<name>_wN.txt`), `tests.sh
@b2.txt|@b3.txt|@classes.txt`, `regen_a*.out`, `ladder_a*.out`, `play_*.out`, `tests_*.out`, `t1_tests.py`,
`t3_window.py` (the edits; `t2_fieldshare.py` / `t2_revert.py` put a lever in and took it out again). In the stage:
`Tools/PlayTest/rM6c_boss.sh <wall 0|1> <polls>` with `rM6c_plan.cs`, `rM6c_wall.cs` (+ `rM6c_wall_arg.txt`): the
Gravemaw's entrance on Drillhead Prime watched in Play Mode; `Tools/PlayTest/Scripts/rM6c_lean.cs` (one leaning wave
dumped) and `rM6c_packs.cs` (every leaning wave of a level against Round88m's two rules, over a list of packs or
weights of one troop); `pressure_rM6c_*` records.

**Never run** `stage.sh make` before the copy-back is confirmed below, `PlanSearchTests`, the full generator, the
full EditMode suite in one run or "Tools/Generate/Localisation Tables".

**Tests**: 126 classes one by one, 1243 passed, 1 failed (`Round83Tests.AWavesPressure_NeverFalls...`), 53 known
skips. Compile clean; stage console 0 errors after the run.

**Not copied back (2026-11-29): 1 red test on the stage (the ledger's falling pressure, levels 18-20). Project
files newer than the stage in Assets, Tools, ProjectSettings (robocopy /E /L /XO /XX, checked during the round):
none. Project files to delete: none. The main editor was not touched (no recompile, no refresh).**
