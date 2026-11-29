# Balance playbook

What we learned while balancing levels, written so the next continent goes faster. The plan is 6 continents of 20
levels. Every balance round adds its lessons here (the curator folds in each agent's report). Keep entries short:
the rule, why it holds, and the number that showed it.

## 1. Targets (sensible bot unless noted)

| Difficulty | Bar |
| --- | --- |
| Easy | Comfortable win. |
| Medium | Sensible bot wins every seed. |
| Hard | Sensible bot wins 3/3, ideally with some base loss. "A step easy" is acceptable (Remco died on Sparkfield Hard). |
| Psycho | Skilled bot wins at least 1/2. Without a skilled plan: sensible seed 1 must not sweep cleanly and must not die before half the waves. |

Report each result as "too easy / right / too hard", with base left or the wave lost.

## 2. Levers, in the order to try them

1. **Level scalar** (`wave_tuning.txt`): moves the whole level. Use it first when every difficulty is off the same way.
2. **Walker share per difficulty** (`WalkerShare`, `<Level>Walkers`): moves one difficulty's ground pressure. Use it
   for a Hard or Psycho that is off while Medium is right.
3. **Last-boss share per difficulty** (`LastBossShare`): moves only the final boss. Use it for Psycho when the waves
   are right but the end is too soft or too hard. It is capped by the boss ladder (section 3).
4. **Early-boss share** (`EarlyBossShare`): for a mid-level boss spike.
5. **Start money per level and difficulty** (`LevelDefinition` start money, pins in `r88e_start_money_arg.txt`): wins
   over `StartMoneyRule`. Use it for openings that are too tight or too loose, not to fix the late game.
6. **Lean-ground floor** (`LeanGroundFloor`): keeps a raid wave from emptying its ground part.
7. **Authored share** (`AuthoredShare`): how much of a hand-written wave survives the solve (0.6 on Basalt Gate and
   Longshot Mesa).

## 3. Rules that hold (keep them in mind when composing)

- **The length rule overshoots on long levels.** The first-guess scalars for 40/50/60 waves (2.25/2.8/3.4) lost every
  game before wave 30. Measured: Molten Stair (40 waves) 1.65, Kestrel Drop (50) 2.0, Drillhead Prime (60) 1.8.
  Start long levels near 1.6-2.0 and climb.
- **A continent boss takes the wave's health factor.** At wave 60, Medium, scalar 1.8 the factor is 3.08, so the
  Gravemaw had about 122k HP and could not be beaten. `FinaleModel` was judged on a stand-in level of 16-18 waves:
  **always measure a finale on the real level** and give the boss its own factor per difficulty. Raising the scalar
  for weak walkers also grows the boss.
- **The boss ladder** (`WaveFormulaTests`): Medium <= Hard, and each level's last boss >= the previous level's. It
  caps `LastBossShare`. Level 15 Psycho was too easy and could only be fixed after the ladder moved. Flying bosses
  are read as walking ones in the ladder. Tool: `rM4c_boss_ladder.cs`.
- **Hard is a cliff on many maps.** The bot keeps the whole base or loses it (Basalt Gate Hard, Lichen Terraces,
  Corroded Basin). Lower the walker share until it wins, and accept "a step easy".
- **Psycho is a cliff too.** Lichen Terraces Psycho: walkers 1.8 swept cleanly, 1.85 lost on wave 30/32. One seed is
  not enough to trust a cliff; confirm it in the balance round.
- **One outlier scalar is visible in the table.** Longshot Mesa sat far above its neighbours (1.7 -> 1.3). Compare
  each new scalar with the levels around it.
- **Income grows with difficulty.** On Molten Stair, Hard earned about twice Medium's kill money and swept, while
  Medium lost to the boss. When Hard is easier than Medium, look at income before pressure.
- **A named creature or boss needs its stats in the wave solve**, or it is dropped from its wave without a warning
  (Fire Larva on Ember Shelf, the Gravemaw on Drillhead Prime).
- **The ledger misprices packs that regrow** (the Lichenhide herd): their pressure fell as their health rose. Keep
  such herds out until the ledger is fixed.
- **Three-front maps** skip the two-front lean, flip and event rules. `RoundM4bTests` holds the three-front lean.
- **The bot does not use every tool.** It never rolls a Lava Ball, which is Molten Stair's lesson, so the bot measures
  that level harder than a human plays it.

### Bosses (M6c, Drillhead Prime)

- **Read the boss lines of the trace before touching boss health.** "122k, unbeatable" was wrong: the Gravemaw's
  dive failed (road share 0.97 at full health = a broken entrance, not a big bar).
- **"Lost on the boss wave" is not "lost to the boss".** Molten Stair Medium lost wave 40 with every gate already
  down: a walker cliff (share 1 -> 0.95), not the Roller King.
- **A continent boss gets its own health per difficulty** (`FinaleBossHealth` -> `ContinentBossHealth`), never the
  wave's multiplier. Drillhead Prime: 0.3 / 0.25 / 0.4 / 0.6 gives 6.5k / 9956 / 22899 / 49.3k.
- **On a two-road map a boss meets only its own road's guns**, and only where the bot built: the bot deals 9-12k
  (Medium) or about 25k (Hard), against 99.6k in the arena.
- **A boss fight is all or nothing.** Judge it by where the boss fell (road share, seconds), not by base left.
- **A burrow that passes the gates needs a weak-point window before it.** The boss must be hurt before it is within
  6 cells of the last spot in front of the gates. Check this when placing spots.
- **The walker share moves the boss ladder** through its floor (3x the toughest walker). Check the next level's rung
  in the same regen.

### Waves (M6c)

- **A lone heavy creature breaks a leaning wave:** one Bulwark is a third to half the wave. Fix with troop weight
  and smaller Skitter packs.
- **On a swarm level Hard is richer, not harder:** scale 1.074 against 1.634, 1.3x the heads, 1.5x the money. Start
  Hard's walker share near 1.55.
- **Fixed in M6d: a falling pressure was the Acid Sprayer's film priced on the wave's own body** but credited against
  a stream that also carries earlier waves' creatures (which don't grow). Regrowers and plates may share a wave again.
  Lesson: a share-of-body weapon must be priced on the health it is credited against. To find a fall, dump one
  falling wave over its multiplier per bought gun (`rM6d_lab.cs`) instead of reasoning from shared creatures.
- **The wave solve does not read ledger pressure,** so a ledger fix needs no re-solve; replay only because the probe
  bot reads `Ledger.PressureOf`. Dump every stored wave's reading before and after (`rM6d_dump.cs`) to see which
  levels a ledger change reaches.
- **The scalar-per-length rule credits at most 36 waves** (`BalanceRules.LevelScalarWavesMost`).
- **"x% along the road" must not land on a turn** (gates, burrow spots). `RoundM6cTests` checks it.

## 4. Process that saves time

- **Bot games are cheap, regens are not.** Seven games on three clones take about 4 minutes; a regen of three
  levels about 5. Batch data changes, not games.
- **Looping tests stop at their first failure.** Two reds on Drillhead Prime hid about ten more. Scan the whole
  level with a tool (`rM6c_packs.cs`, `rM6c_falls.cs`).

- **Import round:** Medium seed 1 and Hard seed 1 per new level only. Save the full seeds for one balance round that
  covers many levels.
- **Bot clones in parallel:** up to 3 (`TowerDefenseWorkers/w1..w6`), at most 2 at BelowNormal while Remco plays.
- **Tests:** batches of about 10 classes, touched classes plus level, wave and story classes. Run the full list
  (125 classes) once, before copy-back or commit.
- **Lint the specs against the layout tests before import.** M6's level-19 reds (kill-zone size, second-line cells,
  a missing nest, the raid split) and the level-18 gate on a turn were all rules the tests already encode.
- **Write front sizes (`FrontGround`) as built, not as specced.** Moving one second line on Kestrel Drop moved
  rock falls and turned the heavy front around (57/27 specced, 34/36 built). The wave solve reads these sizes, so a
  wrong one tilts every wave of the level.
- **Import pitfalls seen in M6b:** a new theme copied from an earlier level kept that level's ground; erosion could
  remove a hand-placed nest's cell; route views (spans, crust) can show their warning before wave 1. Stills taken
  with wave skipping can show stacked crowds; clear the field before judging a scripted moment.
- **Before `stage.sh back`,** list project files newer than the stage (robocopy `/L`). `S5_decisions.md` was almost
  overwritten with an older copy.
- **Fable only for calculation and hard tasks; Opus for the rest** (Remco, 2026-11-28).
- **Looks:** by colour, Delta E rarely separates levels inside one continent (18-20 all sat within 3.5 of an earlier
  level). Layout and one striking set piece carry each level's identity, and Remco accepts that.

## 5. Per-level results (latest)

| Level | Medium | Hard | Psycho s1 | Round |
| --- | --- | --- | --- | --- |
| 11 Basalt Gate | right / step easy | step easy | right | M5b |
| 12 Ironback Pass | right | right | right (lost w30/30) | M5b |
| 13 Longshot Mesa | right | right | hard (lost w16/28) | M5b |
| 14 Hollow Strata | right | right | hard (lost w19/34) | M5b |
| 15 Lichen Terraces | step easy | step easy (cliff) | right (lost w30/32 at 1.85), cliff | M5c |
| 16 Corroded Basin | step easy | step easy (cliff) | right (lost w28/38) | M5c |
| 17 Ember Shelf | right | right, tight | right (lost w34/34) | M5c |
| 18 Molten Stair | step easy (800/800, cliff at 1.0) | step easy (900/900, cliff at 1.6) | - | M6c |
| 19 Kestrel Drop | right (441/800) | right (820/900) | - | M6c |
| 20 Drillhead Prime | right at boss (Gravemaw down at 0.32 road) | step easy (900/900) | right (lost w53/60) | M6c |
