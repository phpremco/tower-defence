# Round S5 M7b-3 handover (2026-11-29): the Gravemaw no longer gets past a gate that holds

**State.** Stage only: no copy-back, commit, `Docs/` edit or regen. No data value changed. It compiles (0 errors, 0
warnings logged), the stage editor is stopped and no clone runs. `rM7b2\ready` was only read. Against `ready`, `Assets`
differs in 11 scripts, `GateBurrow.cs`, `RoundM7b3Tests.cs` and their two `.meta` files (made by Unity). Seven run-state
arg files have their old bytes back. Evidence: `C:\Users\remco\TowerDefenseWorkers\rM7b3\` (`report\`, `before\`,
`same_before\`, `same_after\`, `apply_edits.py`; code diff: `report\code.diff`). `invalid_logger\` holds gate runs broken
by my logger (it read a field the fix had moved). They are not evidence. One edit came after `apply_edits.py`: the
`using Game.Levels;` line in `GateBurrow.cs`.

**The shortcut is fixed in the cases tested. LOW and HIGH win at 9956 in the fight tool, with no gate passed.**

## Cause: as ruling 28 says (measured)

HIGH at 9956 on the old code, with a read-only logger: **0 of 8251 game frames differ from M7b-2's log**. Gate 1, (13,22):

| Frame | What | Gate 1 |
| --- | --- | --- |
| 2439 | starts to straddle, road 24.6 | 670/700 |
| 2536 | third threshold due; offered False, plan -1 (walk) | 627 |
| 2599 | first loop ends (3.2 s); starts to climb down | 587 |
| 2766 | stands at (-4.5,10), road 31, behind the gate; the threshold has fired and it roars | **557, still standing** |

In M7b-2's LOW log, the second threshold came due on gate 1 (frame 2419) and it was over at frame 2646. Read in the code:
both `WantsOffStructure` loops only ask whether a threshold is due. Only `BurrowSignature` can answer true, and only the
Gravemaw has it (levels 6 and 20, the arena). The other five bosses, and `NoSignature`, always answer false. The
Gravemaw uses `CrossGate` / `Straddling` on gates and the `ClimbStructure` loop on the base. Only level 20 has known
spots (a test checks it).

## The rule (`GateBurrow`, plain logic)

- `TryLeaveGate` is asked at the end of a straddle loop while a threshold is due. With known spots, it first plans from
  in front of the gate, so that gate still counts as ahead. For a valid plan it then searches a line from the landing place.
- **No plan or no line:** it stays. Nothing fires and no window is used up. **The threshold stays due until the gate falls.**
  Then it climbs down and each due threshold fires once, in order, planned from there (a burrow or a roar). This is the
  simplest choice: the gate gets no roar (the clip stands on the ground and doesn't fit the straddle), and nothing is lost.
- **Plan and line:** the threshold fires at once. The plan, heading, rise and line are kept and used when it is down, with
  no new search that could fail. Guns built during the climb down can't stop it; the trip still goes round them
  (read, not run live). On level 20, only the last burrow past the gates can do this.
- A failed line search waits at least 1 s. Without known spots, `TryLeaveGate` is always true, as before.
- **Base unchanged:** a due threshold still calls it off the base. Ruling 28 is about gates. Not run live.
- **A repair drone should not keep it on a gate for ever (calculated):** its weight and blows do about 43 damage a second
  on Medium ((18 + 110 / 1.4) x 0.75 x 0.6; I assumed both difficulty factors apply). A repair drone gives 8 a second before
  output upgrades. The highest upgrade wasn't checked, and no repair was run live. Paid full repairs can hold it while
  coins last.
- The non-crossing branch of `ClimbStructure` asks too, but no current boss with known spots reaches it. Not run.

## Live on level 20 (`rM7b3_gate.sh`, gate 1, thresholds set by the tool, every frame logged)

| Case | Result |
| --- | --- |
| no window offered | stays 16.7 s until the gate falls, then one roar at road 31; the threshold fires once |
| window offered, untouched | leaves after 3.2 s (gate at 387 of 500), dives, comes up at the rock, stands at road 64 |
| the same, 343 guns | plan 2, but no line: stays 16.7 s until the gate falls, then one roar |
| gate felled under it | climbs down, then one roar |
| blast 40 frames into the kept trip | comes up at road 47 (gate 2 is at 40) with a 6.5 s window |

**Open point: a blast can end the last burrow behind gates that hold.** In the last case, gates 1 and 2 both still stood.
This is the existing mine rule (`StandNear`), which I didn't change. It was a direct blast, not a real mine.

| Ruling item | Covered by |
| --- | --- |
| gate falls | tests for what fires after it; live with no plan, and felled |
| mine | live blast only; no new test of the trip |
| gate sold | gates can't be sold (read in the code) |
| repair | calculated only |
| Spencer, quicksand | read in the code, not run; neither makes this decision |
| gate falls during the roar | not run. The roar now only comes on the road |

## Level 6 and the arena (measured)

M7b-1's scripts and seeds, stage before against after, 0 and 10 guns: **0 of 10,565 frames differ, each run once.** Their
drive mode takes a quarter off the bar while the boss walks. **The boss is in `OnGate` for 0 frames in all four (measured),
so these runs never reach the changed gate decision.**

I added four runs where the tool takes a quarter off the bar on a gate ("ongate"). **Level 6, 0 and 10 guns: 0 of 6000
frames differ each; both leave a standing gate (357 of 500 left), as before.** The arena's boss is never in `OnGate` in
these runs, so the arena's gate path is only covered by the EditMode test. Arena with 10 guns: 0 of 5355 differ.

**Arena, 0 guns, ongate differed: 5260 against 5261 frames, 3746 different lines, from frame 0.** It was not rerun until it
matched. The **old-code** run is the odd one: its boss came out at z -10.0 instead of -9.9. The new run matches the
old code's plain arena run for 892 frames, until the drive modes differ. The boss's first step uses the spawn frame's
`deltaTime`. I forced that to about 0 on the new code (`LATE=1 rM7b3_odd.sh`): **0 of 5260 lines differ from the odd
old-code run.** So the cause of the difference is the spawn frame, not the fix. The probe once also read a `deltaTime` of
0 in a paused editor, but why that run spawned on such a frame is unknown. It may explain M7b-1b's odd run; not checked.

## The fights (measured; M7b-2's gun sets, upgrades, seed 7 and clock)

Seconds are from spawn / on the road clock. `rM7b3_fight.sh` differs from M7b-2's script only in its logger and folder. The
cap was 60 chunks for the huge bars, as before, and 100 for the others. Every fight with a real bar ended by itself.

| Fight | M7b-2 | M7b-3 | On gates in M7b-3 |
| --- | --- | --- | --- |
| HIGH 400000 | 11,596 dealt by gate 3 | **0 of 9000 frames differ** | 21.5 / 13.5 / 10.3 s, all fell |
| LOW 400000 | 9528 dealt by gate 3 | **0 of 9000 frames differ** | 24.7 / 13.5 / 11.9 s, all fell |
| HIGH 9956 | lost, 65 of the bar left, log ends at 165.0 / 144.9 s; passed gate 1 at 557/700 | **won, 56.5 / 36.4 s**, on gate 1 | 7.7 s, gate 1 at 463/700 |
| LOW 9956 (twice, 0 of 3222 differ) | lost, 3347 of the bar left, log ends at 168.7 / 148.6 s; passed gate 1 | **won, 64.4 / 44.4 s**, on gate 1 | 18.1 s, gate 1 at 209/700 |
| HIGH 7622 | won, 49.6 / 29.5 s, at road 23.8 | the same times and place | never on a gate |
| LOW 7622 | won, 52.5 / 32.4 s, climbing down from gate 1, which still held | won, 52.5 / 32.4 s, on gate 1 | 4.1 s, gate 1 at 548/700 |

- **Gate seconds in M7b-2:** HIGH 9956 3.2 / 15.1 / 11.9, LOW 9956 3.2 / 15.1 / 11.9, LOW 7622 3.2 (gate 1 only).
- **Huge bars:** the other gates were not passed while they held either. At the 180 s cap, HIGH's base had 5 of 600 left
  and LOW's had fallen. The tool uses these runs for damage only, so they are no win or loss.
- **Real bars: no gate was passed while it held.** The base was whole at the end of all five runs (HIGH 600/600, LOW
  800/800). Gates 2 and 3 were untouched. In HIGH 7622 gate 1 was too.
- **Damage before / after gate 1, to the last logged frame** (the killing hit isn't logged; before includes the entrance):
  HIGH 9956 9859 / 0, LOW 9956 9946 / 0, HIGH 7622 7611 / 0, LOW 7622 7609 / 0. M7b-2 at 9956: HIGH 9519 / 372, LOW 6335 /
  275 (rounded).
- **Windows:** each run had one, the return window: 191 damage (HIGH), 96 (LOW). None was broken. **No ordinary burrow and no
  last burrow past the gates in any run**, as in M7b-2 (this is ruling 13's open point). Thresholds fired on the
  road were roars. Those still due on gate 1 at the kill: HIGH 9956's third, LOW 9956's second and LOW 7622's third. LOW
  9956's third had also been reached by then, but it waits its turn behind the second.
- **Rule: HIGH at 75 s = 11,596; 0.8 x LOW at gate 3 (9528) = 7622. B = 7622.** This is under the 9956 floor, so ruling 19's
  conflict remains. Ruling 19 then takes 9956, and **LOW confirms it twice. I changed no bar.**
- **LOW's margin is thin.** Gate 1 lost 167 in the last 6.4 s, so at that rate it would have fallen in about 8 s
  (calculated). The huge-bar LOW deals 9528 in all, less than 9956. With a real bar, thresholds come due and the boss roars
  on the road, which the huge bar never does. How much of the difference that explains was not measured.
- **This is not Remco's game.** HIGH's 36.4 s is inside the 45 s anchor, which M7b-2's HIGH wasn't, but that doesn't prove the
  setups are equal. **HIGH doesn't reach 60-90 s**, so that target isn't met. The tool lacks wave 60's escorts (it
  gets harder), and also Spencer, drones, path objects and coins spent during the fight (it gets easier). **A boss that
  stays on a gate longer also keeps it bridged longer, so escorts can walk over it. The tool can't show that.** The time
  cap doesn't decide any real-bar result. The fights with a real bar got shorter or stayed as long, and no boss got stuck.

## Bot game (measured: one clone, BelowNormal, level 20 Medium, seed 1, sensible)

Won 60/60. Base 800/800, 650 harvested, 17 coins at the start of wave 60: **the same as M7b-2. The two trace files are
byte-identical**, boss lines included. The boss died after 46.6 s at 0.31 of the road and never reached gate 1, **so this
game doesn't test the fix.** Four record fields differ: wall time, time stamp, the code hash, and gate damage on wave 55
(9.1997 against 9.2000, before the boss came). I didn't look for the cause of that last one. Level 20 Hard was not played.

## Tests

- `RoundM7b3Tests` (new): **18 of 18**. Level 20's gates, spots and thresholds: every gate, 0 to 2 thresholds fired, five
  window states without a plan, the last burrow from every gate, a plan without a line, a falling gate (in order, once
  each) and the last burrow after it. It also runs the real `BurrowSignature` on level 20 (its real line search) and on
  level 6 and the arena (same decision as before). The test field has no guns or gates and the model clips read as zero, so
  **the dive itself and the climb down are only covered by the live runs**. The Straddling loop has no EditMode test.
- **Full list: 141 classes in 15 batches, 1384 passed, 0 failed, 53 known skips.** That is M7b-2's result for each of its
  140 classes (1366 passed) plus these 18. The touched classes came first. `PlanSearchTests` was not run.
- **No existing test was edited.** `calibration.txt` and `calibration_waves.txt` are byte-identical (checked after the list,
  and they needed no restore). The md5 lists of all `.txt` files in `Tools`, before and after the tests, differ only
  in the two record files of the bot game. Text files outside `Tools` were not compared; `Assets` has no other change.

## Not checked

Real mines, repairs, Spencer and quicksand with the boss on a gate; a threshold that comes due on the base; a gate that
falls during a roar; guns built during the climb down; a gate fight with wave 60's escorts; level 20 Hard, Easy and
Psycho; higher game speeds; PlayMode tests apart from the bot's; how it looks (no pictures); a player build.

## Tools and lessons for the playbook

- New tools: `rM7b3_log.cs` (also logs gate and base health, fired / due / offered and the plan), `rM7b3_fight.sh`,
  `rM7b3_boss.sh` (`DRIVE=ongate`), `rM7b3_gate.sh`, `rM7b3_force.cs`, `rM7b3_odd.sh`, `rM7b3_dt.cs`. Outside the
  stage: `gates.py`, `tl.py`, `odd.py`, `same.sh`, `chain.sh`, `alltests.sh`.
- **Log the spawn frame's `deltaTime` in every A/B replay,** or start every run on a stepped frame. If a run starts one frame
  late, force the same start and compare: that shows the cause, where a rerun only hides it.
- **Check that an unchanged-behaviour replay runs the changed code.** Use a drive that causes the event.
- **A huge bar doesn't measure the fight with a real bar.** Both huge-bar logs are identical before and after the fix, while
  both 9956 fights went from a loss to a win.
- After moving a private field, test every tool that reads it by reflection before starting a long chain.

## Processes

Started and stopped by me: the stage's graphics editor (pid 101732, stopped with `stage.sh stop`), one clone editor on w1
(pid 142388, which closed with `pressure.sh`), and my own chain and gate shells (53488 and 76108, stopped because of the
logger fault). At the end, no Unity process on the stage, `stageB` or a clone and no bash, sleep or timeout process was
running. Not touched: the main editor, its import workers, Unity Hub, `unity.exe serve` and the saves
(`pressure.sh`'s MD5 guard aside).
