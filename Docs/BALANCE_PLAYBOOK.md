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

### Human against bot (Remco's playtest, 2026-11-29)

- **On long levels a bot result is not the Medium bar.** The sensible bot lost Drillhead Prime to larger bars, so the
  Gravemaw was set to 9956 HP. Remco won that level on Medium with about 2k coins to spare and the boss died almost at once.
  Check boss health and late waves against human games before trusting them.
- **Subtract the last boss's bounty before reading the coins left.** Of Remco's 8803 coins, 6617 were the Gravemaw's
  own bounty (6965 x Medium income 0.95), paid as the level ended. His real surplus was about 1.8-2.6k (1841 at wave
  58). The bot's records show the same jump (26 coins at the start of wave 60, 6654 at the end).
- **Harvest is not the main cause.** Calculated from code: 844 coins with one drone and 1590 with two on Drillhead
  Prime Medium (upper bound), against 372-471 in the models. Two drones are worth 35-41% of kill money on levels 3-10
  and 17-28% on 18-20. It explains 0.85-1.6k of the surplus. The models are short wherever a second drone flies.
- **The cause on level 20 is length.** Kill coins per wave and the health ramp follow the same curve by phase on every
  level, so 60 waves pay nearly twice the coins for the same creature. Creature health per cumulative coin at the end
  of a level (Medium): 2.25 / 2.52 / 1.75 / **1.43** on levels 17 / 18 / 19 / 20. A flat scalar can't fix it: the
  opening binds (at 3.4 the bot died on wave 11). Lift the ramp with length instead (round M7b).
- **The bot spends well** (8-140 coins at every wave start). On level 20 its mix differs: 53 of 60 guns are Pulse
  Rifles, against Remco's 19 guns of 7 kinds. Whether that explains the gap is still a guess.
- **`LevelScalarWavesMost` only changes how a test reads the scalar.** It touches no wave.

- **When the crowd dies on the first stretch, the big creatures die there too,** because every gun is free to shoot
  them. Crowd and heavies have to be strong enough together.

- **Check where a boss really stands before setting its health.** M6c tuned the Gravemaw from its burrow spots. M7a
  measured, with no player guns, that it lands up to 4 cells further and is carried 3.45 more: from (10,22) to (17,22),
  behind gate 1. Fix the landing first (M7b-1), then measure health.

### Long levels, harvest and boss fights (M7b, in the project since 2026-11-30)

- **Length lift:** on levels over 45 waves, creature health is multiplied by `(waves/45)^(power x phase)`, with powers
  0.75 / 1.5 / 1.5 / 0.75 (Easy to Psycho). It comes after the wave ceiling and skips raids. Kill money doesn't rise.
  Level 20 Medium now ends at 2.23 health per coin (was 1.43; levels 17 and 18 end near 2.3-2.5).
- **Harvest:** the first 420 book coins of a level come in loads of 6, then loads of 3. Level 20 Medium (calculated):
  598 coins with one drone and 951 with two (was 798 and 1504). Check the upgrade rounding on small loads: tiers 2, 7
  and 10 gave nothing until the remainder was carried over.
- **Any regen solves every level.** The wave solve doesn't read ledger pressure, but the Easy raid floor reads ledger money.
  With the new harvest income, Easy waves on levels 12 and 17 would change, so the wave ledger still uses the old ore
  formula. Run `rM7b1c_solve.cs` on the old and new code first if a change can reach ledger money.
- **A huge-bar boss run doesn't show the real fight.** The 25% thresholds and the 4% window break scale with the bar, so
  they come at other moments. On a real bar, a threshold made the Gravemaw leave a standing gate after 3.2 s, against
  21.5 s to break it (fault, M7b-3). Always confirm the chosen bar with a real fight.
- **Write the bar rule before the first fight, and keep it.** M7b-2's rule gave 7622 against a floor of 9956, and LOW lost at
  9956. The copy-back stopped there, and the stop exposed the boss's gate shortcut. After that fix (M7b-3), with the same
  rule, LOW and HIGH both win at 9956, LOW only just. HIGH takes 36.4 s on the road clock: the 60-90 s target isn't met.
- **Anchor a fight tool to a human game.** With Remco's 19 cells and his permanent upgrades (tower levels are an estimate),
  HIGH lost to 9956 after 144.9 s before the gate fix. Remco's own boss died almost at once. That setup was weaker than his game. The fix brings
  HIGH to 36.4 s, but that doesn't prove the setups match, so it can't set his fight time.
- **Log which permanent upgrades a tool session has.** The stage session had none, so earlier boss fights ran on a plain save.
- **Creatures a boss calls can skip the gates** if the boss is off the road when it calls them. Without guns, they took
  level 20's base to 46.7% in 90 s. They now join the road in front of the gates (M7b-1c). Check which bosses a level's
  waves have before using its bot game to test a boss change.
- **A written stampede comes on top of the wave's minimum front, so the wave gets heavier.** On level 18 wave 33 (Medium),
  16 Rollers beside the front it can't shrink below gave +82% ground health and about 183 threat points on a budget of
  137. The bot went from 800/800 to 174/800. The two games were identical up to wave 32. M6d's
  wave wins all three seeds. 16 beside the front won only seed 1, and 12 lost seed 3, so the edit was withdrawn (M7b-4). Compare a wave's total health before and after adding a written pack, not only its budget. Sixteen
  Rollers alone, without the front, also lost (seed 1), so the weight isn't the whole story. Play every seed of the bar
  before choosing a value, and the old wave on the failing seeds: on seed 1 alone, 12 Rollers looked like the fix.
- **Known fault (since levels 7-20 were built, not fixed yet):** only the full generator's "Origin art" step sets
  `_spawnOrigins`, and levels 7-20 were built with `ApplyCampaignLevels`, which skips it. Without it, the game ignores
  every written nest: creatures without an element come from the road start (not only Rollers: also Bulwarks, Skitters
  and Prowlers), and the others draw a random nest of their element. Calculated: 44 groups (406 creatures) move on
  levels 7, 11, 13, 14, 18 and 19, and 53 groups (706) on levels 8 and 17 now draw from two nests. The balance model
  uses the written nest, so those waves were tuned for another place. Measured live only for the Rollers on 13 w24 and
  19 w33 (and the withdrawn 18 w33). Plan: `TowerDefenseWorkers/rM8/prep/nest_fault.md`.
- **A test that skips levels without an asset hides the missing asset.** Two checks passed silently this way. Test that the
  asset is there, and test spawning through the game's own path. To check a spawn, log first positions in a live wave.
- **Check that a boss can reach each burrow spot** at its thresholds. A spot that is only valid may never be used.
- **A fight that never uses the changed code proves nothing,** even if its result is identical.

### Growth and smart waves on long levels (M8a-M8j, 18 and 20 Medium; nothing stored)

Evidence: replays of Remco's own purchases. A stops buying (after w31 on 20, after w20 on 18), B buys exactly what Remco
bought, C also spends the rest by a fixed rule. Baseline and search games of M8j use the fixed driver; all search games are
seed 1. M8a, M8f, M8g and M8i used a driver that could hold drones back while a purchase waited for coins.

- **Health alone was a cliff, not a slope** (M8a, old driver). On 20, its closest curve (c15) misses a target. On 18 the same rule
  beat C in w33-35. Growth goes by phase and per level, never by raw wave number.
- **More tanks and better timing alone were too easy on 18 and 20** (M8f, old driver). In `push` and `bold`, B and C won every game, and
  `bold` on 20 was also a cliff. The extra kill coins help the spender. Play a set with raw coins as well as with shared coins.
- **A bounty share per wave (`_bountyShare`) held C's kill coins to within -18 (20) and +4 (18) of the baseline** (M8j). It doesn't
  remove the extra harvest of a longer level (M8i, old driver: +181 on 20, +70 on 18).
- **Combined (M8j): no step met every bar.** On 20, C wins up to an end factor of 2.2 and loses at 2.8 and above. A loses in
  w36-48 only at 2.8 and above. On 18, C wins up to 2.1 and loses at 2.5 and above; A loses at every step. These are one-seed
  results for this curve and these waves. They don't prove that no setup works.
- **Pressure isn't spread out by one end factor.** At 2.2 on 20, C's gate loss per block from w21 is 577 / 132 / 264 / 1887. At 2.1 on 18 it's
  861 / 450. Look at each block, not only at win or loss. A block's total can break its limit before any one gate is below 60%.
- **Check that two bars can both be met before playing.** 58a (a gate below 60%, so over 280 of 700 health lost) and the first P2
  (300 over all gates) almost excluded each other. Change a bar only before the games it judges, and say so.
- **Compare whole games, not only win, purse and wave-end drone counts.** With the driver fix, 16 of 28 games changed in at least one compared field, but
  only 4 showed a drone moving at a wave end. No verdict changed, and no cause was tested.
- **Anything paid with energy needs its own queue** in a replay driver. Log its launches and looks if you want to prove when they happened.
- **Measure a float timer's real interval before writing it down.** A 1 s countdown with 0.2 s steps ran every 1.2 s in the
  probe (124 of 124 gaps). For the driver this is inferred from the same kind of countdown. The effect of 1.0 s is unknown.
- **Use a file-access audit to prove old and new games aren't mixed,** and test that the audit can fail. Run stop rules between
  rows, not only at the end.
- **New tests make their own list of expected overlay reds.** A red that only an overlay causes still blocks storing.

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
- **Look changes can move balance** (M7a). Decor clear zones change boss ground, and closed cells change the ledger
  and where the bot builds. After a layout or look change, compare the climb layer and the ledger text files.
- **A view never draws from `UnityEngine.Random`** (use `RandomHold`): seeded games share that stream.
- **For an A/B play run, seed the `LevelSession` as well as the random stream.** Otherwise the same code gives two
  different games.
- **A won game only tests a new rule if it reaches that rule.** In all four level 20 bot games, the Gravemaw died before its
  first gate, so none of them tested the gate rule. Two later games reached gate 1, which is partial evidence only: at x1.3 the
  boss died there, and on Psycho the loss was exactly one full gate. "gates 4/4" in the trace doesn't show that a gate
  fell, because a gate with a boss on it isn't counted.
- **If an A/B replay starts one frame off, check the spawn frame's `deltaTime`** and force the same start. A rerun only hides
  the cause.
- **Read console totals from `groundTruth`:** `counts` covers only the recent window.
- **Play every difficulty after changing a level's opening or its shares.** Level 19 Psycho had no earlier record and lost on
  waves 6, 6 and 5 (M7c, M7c-2, three seeds). Compare the spawned health of the first waves and the start money with a neighbouring level
  that works (20 Psycho: 28-59% less health in waves 1-5, 110 more start money).
- **One seed misjudges Hard and Psycho too.** 13 Hard looked too easy (900/900) but lost 384 and 318 base on seeds 2 and
  3. 20 Psycho looked too easy (966/1000) but lost its last wave on seed 2. Use three seeds before changing a value.
- **A start-money change can buy one specific gun.** On 19 Psycho (M7c-3, seeds 1-3), 1550 instead of 1440 moves the loss
  from w5-6 to w22. By calculation, 1550 is exactly the bot's price line for a Laser before wave 1: it keeps 120 coins
  for its first Rocket. So this doesn't show what 110 coins are worth in general. Health x0.75 in w1-5 moves the loss to
  w12-13, but both gates' worth of health is still gone by w4. Neither is a fix, and no value is set. Before reading a
  money test, look at what the bot buys.
- **A wave's health multiplier also hits its flyers and level bosses,** and the bot's ledger reads it. An overlay that
  changes it can't separate a lighter fight from a bot that plans for one.
- **Isolate one rule with a paired run in which only that rule differs.** The harvest rule couldn't be separated on
  levels 10 and 17, because code and data had also changed since the old records.
- **Check that each story trigger can fire,** not only that its dialogue exists. `Dlg_L19_SpanFalls` and
  `Dlg_L17_Crust` never played, because the generator didn't save their road.
- **Don't run two graphics editors at once:** `stageB` crashed once while the stage was running.
- **Prepare the next round offline while the one Unity agent works.** The M7b-2 prep (diffs, predictions, stop rules and a run
  order) took about 20 minutes and found 8 conflicts before the first regen.
- **Save `calibration.txt` and `calibration_waves.txt` before a full test run.** `CalibrationFitTests` rewrites them even
  when it is skipped. A skipped test, or 0 tests found, is not a pass.
- **A waves-off tool must clear wave 1 first:** its creatures can destroy a base without guns and stop the clock.
- **`stage.sh compile` sends an outdated `refresh` command,** which logs one console error. It isn't a game error.
- **Fable only for calculation and hard tasks; Opus for the rest** (Remco, 2026-11-28).
- **Looks:** by colour, Delta E rarely separates levels inside one continent (18-20 all sat within 3.5 of an earlier
  level). Layout and one striking set piece carry each level's identity, and Remco accepts that.

## 5. Per-level results (latest)

| Level | Medium | Hard | Psycho s1 | Round |
| --- | --- | --- | --- | --- |
| 11 Basalt Gate | right / step easy | step easy | right | M5b |
| 12 Ironback Pass | right | right | right (lost w30/30) | M5b |
| 13 Longshot Mesa | too easy for the bot (3 seeds, 800/800 each; w24 has 10 Rollers) | right (900 / 516 / 581.6 of 900, 3 seeds) | right, just past half (lost w16/28, seed 1) | Medium M7b-5; Hard M7c, M7c-2; Psycho M7c |
| 14 Hollow Strata | right | right | hard (lost w19/34) | M5b |
| 15 Lichen Terraces | step easy | step easy (cliff) | right (lost w30/32 at 1.85), cliff | M5c |
| 16 Corroded Basin | step easy | step easy (cliff) | right (lost w28/38) | M5c |
| 17 Ember Shelf | right (554.3/800, seed 1) | right, tight | right (lost w34/34) | Medium M7c; Hard, Psycho M5c, not replayed |
| 18 Molten Stair | base whole on 3 seeds (800/800, M6d's waves); Remco won, no verdict | a step easy (900/900, 3 seeds) | right (lost w28/40, walkers, seed 1) | Medium M7b-4; Hard M7c, M7c-2; Psycho M7c |
| 19 Kestrel Drop | bot: right (426.5 / 638 / 398.6 of 800, 3 seeds); Remco, before the lift: fairly easy, fine for Medium | right so far (764/900, seed 1) | **too hard (lost w6, w6 and w5 of 50, 3 seeds)** | Medium M7b-5; Hard M7c; Psycho M7c, M7c-2 |
| 20 Drillhead Prime | bot: too easy (800/800, 3 seeds; x1.5 still wins seed 1 with 756.8); Remco, before M7b: far too easy; new version not played yet | too easy for the bot (900/900, seed 1) | right over 3 seeds, near the edge at the boss (won 966.4, lost w60, won 966.4 of 1000); seed 1 alone is a step easy | Medium M7b-3, M7b-5, M7c, M7c-2; Hard M7b-5; Psycho M7c, M7c-2 |
