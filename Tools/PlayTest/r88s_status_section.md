<!-- Round 88s: this text belongs at the end of Docs/STATUS.md (after the round 88r section). The agent may not write
     Docs/. r88s_level_guide_section.md holds the guide rules. -->

## Round 88s: every level measured against Shard Ridge, Hard a tick tougher on the maps of fronts, claws on the ground (2026-11-27, night)

Not committed. All work in the stage, copied back once at the end (see "Checks"). Remco: "make all the existing
levels as good as Shard Ridge now"; Shard Ridge Medium felt right, Hard "better, still JUST a tiny bit too easy".
Curator addendum (Remco: "Ik vind die krabben niet zo mooi"): no rake of claws standing over a gun.

### 1. What moved

| Lever | Before | After | Why |
| --- | --- | --- | --- |
| `BalanceRules.SplitFrontWalkers` Hard (Shard Ridge, Fault Line, Crysium Vein) | 0.69 | **0.73** | Remco's "tiny bit too easy" on Shard Ridge Hard; the skilled bot won Hard on all three maps of fronts with 90 to 99 % of the base. A rule, not a level exception. |
| Fault Line Hard start money | 400 | **420** | With the tougher walkers no bot run won at 400 (0 of 21); at 440 the sensible bot won two of three and one plan won whole. |
| Glass Meadows level scalar | 0.88 | **0.95** | Hard's sensible bot read softer than Shard Ridge's (won at x1, 2 of 3 at x0.9 after); Medium still whole. |
| Glass Meadows Psycho start money | 800 | **660** | Three plans won every seed with the whole base at 800, and still at 740 and 700. |
| Quartz Flats level scalar | 0.82 | **0.93** | Medium, Hard and Psycho were all won by every bot. 0.96 and 1.02 tried: Medium's sensible bot loses the last wave there. |
| Quartz Flats Psycho start money | 740 | **520** | Every bot, the sensible one too, won every seed at 740. |

Tried and taken back (no effect measured): Landing Site Hard 200 -> 230 (the sensible bot lost every seed at x0.85 and
x0.9 too), Quartz Flats Hard 240 -> 200 (the sensible bot still won every seed), Crysium Vein Hard 370 -> 350 (the
best plan still won every seed at 95 to 100 %). Landing Site is unchanged in every cell.

Waves solved again (`ApplyWaves`): Hard of the three maps of fronts, all four difficulties of Glass Meadows and
Quartz Flats; nothing else moved. Model = game (the same rule and scalar files). **Calibration stale** (rules,
scalars, start sums); not restamped.

### 2. Every cell (bots, seeds 1-3; "x0.9 / x1 / x1.12" = seeds won with the creatures' health at that multiple; bases as a share of the base at x1)

Before = the state of round 88r (`pressure_r88s_base_records.txt`, x1 only). After = `pressure_r88s_final_records.txt`
(and `_final2_` for the two Psycho cells whose money moved last).

| Level | Easy | Medium | Hard | Psycho |
| --- | --- | --- | --- | --- |
| Landing Site (unchanged) | **right**: sensible 3/3/3, whole | **right by Remco's word, hard for the bots**: sensible 3/1/0; one plan 3/2/0 whole | **too hard for the bots**: nothing wins, not at x0.9 either (sensible won 2 of 3 at x0.8); every loss is the last (boss) wave | **right**: one plan 3/3/2 whole, the other six and the sensible bot lose |
| Glass Meadows | right -> **right**: sensible 3/3/3 whole | right -> **right, on the easy side**: sensible 3/3/3 whole; the searched plans lose the boss wave | a little easy -> **right**: sensible 2/0/0 (before: won 1 of 3 at x1, 2 of 3 at x0.9); no plan wins | too easy -> **right**: one plan 3/3/3 whole, four of five plans and the sensible bot lose (before: three plans whole) |
| Shard Ridge | right -> **right** | right -> **right**: sensible 3/3/3 at 90-93 % | a tiny bit too easy -> **right, a tick tougher**: best plan 3/3/2 at 89-97 % (round 88o: 3/3/3); 3 of 6 plans win half their seeds (before 4); sensible 0/0/0 | right -> **right**: best plan 3/3/3 at 34-93 % |
| Fault Line | right -> **right** | right -> **right**: sensible 3/3/3 at 69-77 % | too easy when won -> **right**: best plan 2/2/2 at 92-95 % (before 3 of 3 at 98-99 %), two more win a seed at 56-72 %; sensible 1/0/0 | right -> **right, easy for the one plan that holds**: 3/3/2 at 96 %; 2 of 6 plans |
| Quartz Flats | right -> **right** | too easy -> **right, on the easy side**: sensible 3/3/0 at 99-100 % | too easy -> **still too easy**: sensible 3/3/3 at 56-78 % (before: all seven rungs won) | too easy -> **right**: best plan 3/3/1 at 59-77 %, sensible 3/1/1 (before: every rung 3 of 3) |
| Crysium Vein | right -> **right** | right -> **right**: sensible 3/3/3 at 96-97 % | right, easy when won -> **right, on the easy side**: best plan 3/3/3 at 93-98 %, 5 of 6 plans; sensible 0/0/0 | right -> **right**: best plan 3/3/3 at 83-85 % |

Reading notes:

- **The yardstick is the sensible bot's break-even** (see the level guide section). Shard Ridge Hard, which Remco
  called a tiny bit easy, has the sensible bot losing every seed from x0.9 up and skilled plans winning at about
  90 %. Glass Meadows, Fault Line and Crysium Vein Hard now read the same way. Quartz Flats Hard does not: its
  sensible bot wins at x1.12. Neither start money (200) nor the scalar (1.02) moved it, and the scalar cannot go
  higher without Medium's sensible bot losing. **Open: it needs a lever of its own** (a per-difficulty factor on
  the level, which the house rules do not allow without Remco's or the curator's word) or Remco's verdict that it
  is fine.
- **Landing Site Hard**: the bots have not won it since round 88h and Remco called the Medium-to-Hard step
  "ok-ish" then. Since his verdict Hard's bosses (x1.09 -> 1.22, round 88p) and plated walkers (x1.3, rounds 88p and
  88r) got tougher on every level. A trace shows the loss: the two gates before the base fall, and 26 Cragbacks and
  52 Skitters take the base from 700 to 62 in ten seconds with the boss still halfway. Not changed: start money does
  not move it and its other levers are every level's. **Remco should play it once.**
- **One-road levels are all or nothing** (Landing Site, Glass Meadows): every win keeps the whole base, every loss is
  the boss wave. "Base under 85 % on a win" cannot show there.
- The searched plans are no reference on Landing Site and Glass Meadows Medium and Hard (they lose where the
  sensible bot wins whole).

### 3. Which levels are on the forward-defence layout

Glass Meadows, Shard Ridge, Fault Line, Quartz Flats and Crysium Vein are (round 88l). **Landing Site is not** (gates
at 13 %, 87 % and 93 % of the road; Remco, round 88l: "stays as it plays"). It is the one level that would gain from
the treatment: a breach of its last two gates is the base at once. Nothing was laid out again this round.

### 4. Claws on the ground, bites on a gate (view only)

- **No rake over a gun** (`StrikeImpactView.PlaceDecal`, `StrikeLook` Claw): a claw blow (Pack Alpha, Bulwark, Hive
  Queen, Prowler, Skitter and the other claw kinds) flashes warm red, throws sparks and grey torn metal
  (`StrikeLook.ChipTint`), and leaves three short gouges scored into the ground at the target's foot, on the camera's
  side of it, that fade in 1.5 s. They never grow with a boss beyond 1.3 times and nothing stands over the gun.
- **An ordinary creature's bite on a gate or the base** (`GateBiteView`, new; one per creature, built at its first
  bite, off the field with it): a short flash before the gate on the creature's side, a handful of the theme's chips,
  and a small mark on the ground at the gate's foot for 1.2 s: gouges for claws, a burn star for the other themes
  (a Wisp's is magenta). No ring, no light. Low profile: half the chips.
- **Stills** (stage, `Logs/r88s/`, 1920x1080, zoom 2.2-2.4, closer than play; before = `Logs/r88r/alpha_*.png`,
  `group_claws.png`, `group_gates.png`):
  - `alpha_sheet.png` (Pack Alpha strikes a gun): the fang ring under the gun, a red flash and shock ring, then three
    red gouges on the road in front of the gun for about a second; the gun stays fully visible in every frame.
    Before: three tall pale-red slashes stood across the gun.
  - `prow_sheet.png`, `bites_sw.png` (Prowler, Skitter, Wisp at a gate): three small red or orange gouges on the road
    at the gate's foot; the Wisp shows a magenta flash and a small star. Small, but there; before nothing showed.
    The Prowler's gouges lie partly under its own head.
  - A first version put the mark upright on the gate's face: invisible against the gate's white field.
- Not judged: motion, sound (none added), the Low profile, a swarm of twenty at one gate, gameplay zoom. The Roller
  was stilled but not looked at.

### Checks

- Compile clean in the stage (the known CS0618 warning).
- EditMode, targeted, on the stage's editor: Round88sTests 3/3 (new), Round88r 9, 88p 7, 88o 7, 88n 9, 88nFlyer 3,
  88m 7, 88l 7, 88k 3, 88j 8, 88i 8, 88h 8, 88g 23, 88f 6, 88d 6, 88c 10, 88bWave 4, 88bThreat 16, Round83 6,
  WaveFormula 11, WaveGrammar 34, EnemyBehaviour 19, Layout 47, ContinentFinale 6, EscortRule 19, LeakModel 7,
  RouteKill 9, CreatureArt 32, MarkerArt 11, ParticleMaterial 5, BossFxArt 7, VfxArt 7; CombatRulesTests 20/21 (the
  known stale grace gate). No full suite (it holds the plan search), no PlayMode test besides the bot batches.
- The level validator runs inside LayoutTests (47/47).
- Bot batches: about 2,400 runs on five clones (Remco was not playing); his save's MD5 unchanged after every batch.

### Open

1. Quartz Flats Hard is still too easy by the Shard Ridge yardstick (see 2).
2. Landing Site Hard: no bot wins it; Remco's play decides.
3. Fault Line Psycho and Crysium Vein Hard are right by the bars but one or more plans keep 93 to 98 % of the base.
4. Calibration stale. The level ladder (`level_ladder.py`) was not read (it wants the six-multiple ladder).
5. Gate bites and the new claw look were judged in stills only.

### Picks

`skilled_picks.txt` is new for all 24 cells: one batch on a short ladder (x0.9 / 1 / 1.12, seeds 1-3, every plan and the
sensible rung), with the two Psycho cells whose money moved last measured again. The plans of Landing Site, Glass
Meadows, Shard Ridge, Fault Line, Quartz Flats and Crysium Vein were searched again; a proven plan of an earlier
search is kept beside them as `strategy1N` (`r88s_keep_plan.sh`), because a new search does not always find it again.

### For Remco to play

1. **Shard Ridge on Hard (start money 350)**: is the tiny step there?
2. **Quartz Flats on Hard (240)**: the bots find it easy; is it?
3. **Glass Meadows on Hard (220)**, then **Landing Site on Hard (200)**: the bots find Landing Site very hard.
4. Any level with Prowlers or a Pack Alpha: the claw marks on the ground and the bites on a gate.

### Files

New: `Scripts/Enemies/GateBiteView.cs`; `Tests/EditMode/Round88sTests.cs`; `Tools/PlayTest/` r88s_batch.sh,
r88s_summary.py, r88s_keep_plan.sh, r88s_bite_probe.cs, pressure_r88s_*, r88s_*.md.
Changed code: `Balance/BalanceRules` (one number), `Enemies/` EnemyView, StrikeImpactView, StrikeLook.
Changed data: `Waves_C1_02` to `_06`, `Level_C1_02`, `_04`, `_05` (scalar, start money), `Tools/PlayTest/Plans/*`
(all six levels), `plans_summary.txt`, `wave_tuning.txt`, `r88e_start_money_arg.txt`, `start_money_pins.txt`,
`skilled_picks.txt`.
Obsolete in the project (the copy back never deletes): `Scripts/Enemies/BoltBurst.cs` (+ .meta, from round 88r); the
`Tools/PlayTest/Plans/Level_C1_0x_*` files the stage no longer has (compare the two `Plans` folders);
`pressure_r88s_tr1*`, `_ls230*`, `_r1*` to `_r5*`, `_base2*`, `_ladder12*` (intermediate batches, superseded by
`_base`, `_final`, `_final2`).

## For Docs/COMMANDS.md (round 88s)

- `R88S_WORKERS=5 bash Tools/PlayTest/r88s_batch.sh <name> ["C1_01 C1_02 ..."] ["0 1 2 3"] [multiples] [policies]`:
  one bot batch over several levels (every plan and the sensible rung, seeds 1-3); `R88S_CELLS="C1_03:2:strategy4
  C1_02:1:sensible"` plays exactly those cells. Two workers while Remco plays.
- `python -I Tools/PlayTest/r88s_summary.py <records>`: one line per cell (the sensible rung and the best plan, seeds
  won per multiple, base left at x1).
- `bash Tools/PlayTest/r88s_keep_plan.sh <old plans folder> Level_C1_03_2_strategy4`: keeps a plan of an earlier
  search as `strategy14` beside a new search's plans.
- The stage's Pipeline has no `refresh` command any more; `stage.sh cmd recompile` imports new files, and a
  `run_tests` sent while it compiles is dropped silently (check that the summary's total is the class's own).
