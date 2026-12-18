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

**From 2026-12-13 the planner decides (rulings 256 and 262), not the sensible bot.** A level passes when a planned defence wins Medium at
health x1.25, Hard at x1.12 and Psycho at x1.0. Still winning at x1.8 / x1.6 / x1.4 is a flag in the report, never a reason to harden a level
by itself. See "Planner first" at the end of section 3.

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

### Ashen Reach, first batch (C2-L1, levels C2_01 to C2_05, 2026-12-09)

- **The boss formula starts again at a continent's border, the walkers do not.** On C2_01 to C2_05 nearly every last
  boss stands on its floor (3x the toughest walker), not on its formula. `LastBossShare` there only lifts a rung to the
  level or difficulty before it; shares of 1.6 to 2.5 are normal and say nothing about the boss.
- **One Bulwark level sets the rung for every level after it.** A Bulwark's bar is 560, a Cragback's 220. With Bulwarks
  on C2_03 and C2_04 (one road, wave factor 5.0 late) the Medium rungs were 7626 and 8403, and the island map after them
  (two roads, factor 3.0, flying boss) was held to 8403 as a walking boss: a Sky Sovereign of 5047 that took 500 of 900
  base from the sensible bot on its own. Fix: no Bulwark before the first split map (Cragback packs instead); rungs
  3204 / 3217 / 5426 / 5632 / 5643 at the final scalars. **Before adding an armoured troop, check the next split map's
  rung.**
- **A split map has a lower wave factor (about 3.0 against 5.0 at the same phase),** so its floor is low and a
  single-road level before it drags its boss up through the ladder. Order levels with that in mind.
- **Hard is softer per creature than Medium** (toughest walker 638 against 971 on C2_01), so Hard's rung always needs
  a share to reach Medium's. Compute it with the lab ladder (`BalanceLab ladder`, lab-only command in `rC2L1/lab`,
  identical to the editor's `rM4c_boss_ladder.cs`) and `rC2L1/scripts/ladder_fix.py`: no Unity round needed.
- **A one-road serpentine of 135 cells is bot-proof.** Glassdune Pass held x1.57 on Medium at scalar 2.6 while the
  ledger read pressure 2.4 to 3.4 on its late waves: the ledger's window (27 s) is far shorter than the time guns
  really have on such a road. Its scalar ended at 2.9 and still reads a step easy. Prefer fixing such a level by its
  map (shorter road, less kill ground) over an outlier scalar.
- **A leaning wave of 13 Skitters cannot be dealt in packs of 6** (6 + 7: the heavy front gets the smaller pack).
  Packs of 8 on split maps, as on every C1 split level.
- **An island map: liquid beside the road at a gate fails `DecorClearanceTests`** when its pool is under 12 cells wide
  (measured by its bounds). Put an island on both sides of the road at each gate. **A landmark closes no island build
  cell:** stand it in the liquid.
- **First-guess scalars for Ashen Reach: 1.5 to 1.7 was too soft on one-road maps** (final 1.65 / 1.9 / 2.9 / 2.9 / 1.4).
  The two split maps wanted 1.9 and 1.4; the one-road maps 2.9. C2_01 kept 1.65 on purpose (first level after C1_20).
- **A ladder run is cheap on these lengths:** 11 multiples x 5 levels on Medium and Hard take 20 minutes on two clones
  (24 to 31 waves). Play the ladder, not only x1: x1 said "won, base whole" for cells that broke even anywhere between
  x1.18 and beyond x1.57.
- **`closed_loop.py` only knows levels 1 to 6** (`LEVELS`); for other levels read the break-even by hand:
  new scalar = old x break-even / target (Medium x1.32, Hard x0.95), then Hard's walker share for what is left.
- **Any `ApplyCampaignLevels` run re-solves C1_18 to C1_20 differently from what is stored** (their waves were written
  by M7b to B11). `ApplyRoundC2L1` puts every other level's wave file back byte for byte; a later import must do the same.

### Fire and sand creatures, the hidden trait (C2-F2, 2026-12-09)

- **A hidden creature is priced as extra health, not as a trait.** `HiddenRule`: lost fire = hidden share x
  (1 - blast share x `HiddenSplashCredit`), factor 1 / (1 - lost) on health and armour in `WaveLoad` and on threat (so
  the reward follows). Siftjaw (5 s open, 0.9 s warning, 3 s hidden, blast 0.5) reads as x1.40; the Sandreaver boss
  (8 / 1.4 / 3) as x1.26. `HiddenSplashCredit` 0.3, blast share 0.5 and the Cryo-on-fire slow 0.7 are **first values,
  not yet measured in a level**: batch L2 must measure them on C2_06 and C2_08.
- **`KillPurse` and `FinaleModel` did not read the hidden factor yet** (fixed in C2-F3, below).
- **The window stepped in its own `Update`** (C2-F3 moved it onto `Enemy.Step`, below).
- **The input hash only gains its hidden term when a hider is in the level**, so every stored calibration stamp for
  C1 and C2_01 to C2_05 stays valid.
- **Burn is halved on the Fire family and the Lava Ball is burn**: a level with Slagstriders must not count the Lava
  Ball as its crowd answer. The Cryo is the named counter (deeper slow). Only the new creatures are Fire; Fire Larva,
  Emberbat and the Cinder Matriarch are not (changing them would move C1 numbers).
- **A wake must be dark-on-light and light-on-dark at once.** Dust-coloured particles vanish on a sand road; a dark
  smoke plume with pale clods reads on the road and still weakly on dark ground. Judge it in a still, not in code.
- **Process:** an apply that takes longer than 5 s times out in `eval_file` but still completes; schedule it with
  `EditorApplication.delayCall` and let it write a report file. A clock test must never assert on an exact float
  boundary: tick until the phase is reached and assert the elapsed time within one step (ruling 222).

### The Cryo back, and the hidden rule everywhere (C2-F3, 2026-12-09)

- **A tower the continent grants later is planned, not on the roster.** The Cryo is `LevelSpecs.AshenPlanned` (its
  upgrades tagged continent 1, so the research budget opens it from the first level and does not jump when it lands),
  `LevelSpecs.AshenCryo` names the reward level (C2_06) and the debut (C2_07, with Voss's line), and
  `FinalePlan` owns it from level 7. Budget by the round-66 rule: (1960 + 390) x 0.55 = **1293** (ruling 216).
  C2_01 to C2_05 research payouts moved 8/9/9/9/9 -> 10/10/11/11/11; every stored C2 wave still equals the solve
  (all-level solve diff: C2 0 differences; C1_18 to C1_20 are the known baseline reds).
- **Check every stored wave against the solve with an all-level tool, not the frozen test.** Round62 and WaveFormula
  stop at the first failing level (C1_18) and hide whatever a change does to later levels.
- **`KillPurse` carries a hider's body at the hidden factor; `FinaleModel` reports `HiddenLoss` / `FireLost`** for a
  hiding boss (`BossHiddenLoss`, the largest lost share of the finale wave's hiding bosses). `BossAlone` already
  priced it through `WaveLoad`.
- **The hidden window steps on `Enemy.Stepped`**, raised at the end of `Enemy.Step` while the creature is active, so
  the deterministic probe that steps creatures by hand steps the window too, and nothing steps it twice.
- **The bot's cold rule (`ColdCounter`): one cold gun per ten Fire walkers in sight** (living or in the preview). A
  Control gun answers no trait, so the role-answer path never buys it; both the sensible and the ledger bot carry the
  rule. Unmeasured until C2_07 exists (batch L2).
- **A scan must not name a gun the player can't own at the first sighting.** The Slagstrider's first sighting is level
  6's teaser, before the Cryo; its scan names the Laser and the Gun Turret, and the Cryo is named on its debut line.
- **Siftjaw wake:** a pale lumpy earth mound (shared procedural mesh, same-colour clumps; darker clumps read as spots
  on a cookie) reads on both the dark C2_01 road and the pale lava-level road, on High and Low; Low thins the dust,
  never the mound.

### Sinkholes and the Charged Slash (C2-F6, C2-F5b, 2026-12-09)

- **A sinkhole is a nest that opens late** (`ElementNest.OpensAtWave` > 1; spec `LayoutSpec.Sinkholes`, cell, element and
  wave). Shut and unseen until three waves before (the route window's `DefaultWarnWaves`), then marked with cracks that
  glow and pulse harder each wave and the HUD's "Sinkhole opens in N waves"; on its wave the ground bursts (1.7x the
  burst) and its creatures come up. The draw never sends a creature through it before it opens, and a group written for
  it before then falls back on the draw.
- **Layout rules (`LayoutChecks.CheckSinkholes`):** on plain ground, off the road, opens at wave 5 or later (a quiet first
  wave plus the warning), at least `NestBaseClearance` (6) from the base, within 6 cells of the road, 3 cells from any
  nest or other sinkhole, and it joins the main road **before its last gate**. The level validator holds the same:
  plain ground, wave 5 or later, within every difficulty's waves, and a gate still ahead (the nests' 60 % rule does not
  hold for a sinkhole: it may lie behind a gate by design).
- **A sinkhole behind a gate is a front** (`FrontLedger.SinkholeFronts`): sinkholes behind the same gates share one,
  held by the next gate down the road; one in front of every gate joins the road's own front. `CheckFronts` counts them
  against `MaxFronts`, and the ledger's geometry gets them as fronts (`LevelGeometry.AddSinkholeFronts`); a group
  written for a sinkhole loads its front (`FrontOfNest`). Known gaps: a drawn (unwritten) nest group still loads front 0,
  and `RouteKill` credits sinkhole kills to front 0.
- **Placed and priced in batch L2** (next section): two sinkholes on C2_09, the slash priced from C2_10 on. The bots
  still never charge it.

### Ashen Reach, second batch (C2-L2, levels C2_06 to C2_10, 2026-12-10)

- **A pack keeps a new creature out of every small budget.** Slagstriders, Siftjaws and Cragbacks written with a pack
  barely appeared before wave 20: the composer drops a troop whose pack does not fit the wave's share. A creature a
  level introduces joins as singles (no `pack`), with a weight of 2.2 to 3.2; packs are for creatures cheap enough to
  come by the dozen.
- **A teaser from a nest is a nest group, so it obeys `MinSurpriseGroup` (3).** Two Slagstriders out of the lava read as
  strays in `WaveGrammarTests`; a teaser is 3, then 4 (`TeaserFromNest`). A teaser must not fall on a swarm wave.
- **Siftjaw has no element, so the draw never sends it through a nest.** Everything a sinkhole sends is written
  (`Surprise(..., FromNest(...))`), 11 groups on Sinkhole Basin. With `LevelGeometry.SetNests` the ledger now loads a
  drawn nest group on the front its sinkhole belongs to and `RouteKill.AddFromNest` walks it from there (both only on
  maps with a sinkhole: every other level's ledger is byte-identical).
- **Charged Slash is priced as hero damage** once its perk is granted: `HeroStats.SlashDps` (damage over hold + charge +
  busy seconds, at the armour factor) times `BladeShare`. The input hash gains its "slash" term only then, so stamps of
  levels before C2_10 stay valid.
- **First-guess scalars were again far too soft: 1.5 to 1.8 held x1.57 with the base whole on four of five maps.**
  Start a new Ashen level at 2.3 or more (final 2.36 / 2.3 / 2.0 / 3.22 / 2.45). When x1.57 still wins, play one coarse
  ladder x1.8 to x3.3 first: it gave every break-even in ten minutes.
- **The scalar is not linear at a boss cliff.** Kiln Run at 1.8 / 2.3 / 2.36 / 2.42 / 2.55 broke even at x1.68 / x1.48 /
  x1.32 / x1.18 / x1.18; Sinkhole Basin at 2.95 / 3.12 / 3.22 / 3.3 at x1.48 / x1.48 / x1.28 / x1.18
  (before its loose runners; with them 3.22, 3.3 and 3.45 all gave x1.48, so it stays a step easy at 3.22). Both lose on the
  last wave: the boss's bar hangs on the ladder, not on the scalar, and the walkers only decide how many guns are left
  for it. The rule of three overshoots there: near the target take half its step and measure again (one level, Medium
  and Hard, seven multiples: 8 minutes with the apply).
- **Hard at walkers 1.0 was a walk on one-road and sinkhole maps (base whole at x1.57) and a cliff on the lava split
  map.** Final Hard walkers 1.35 / 0.9 / 1.7 / 1.6 / 1.1. On Hearthbreak the sensible bot leaves the lava road without
  guns and loses the base to a Skitter swarm in waves 9 to 13 (won x1, lost x0.9 and x1.12: a noisy cliff, as on C2_05).
- **A lava road and spans are view only.** Liquid keeps one plain cell off a road; the shoulder cells are `BareGround`
  rects in the spec and `ApplySpanShoulders` / `ApplyCausewayWater` draw them as ravine or lava after the import. Guns
  never stand there, the ledger does not know it.
- **`closed_loop.py` reads the campaign's levels now** (any node, `--levels 25,26`), so the break-even need not be read
  by hand for nodes 20 and up.
- **Run the full EditMode list before the last ladder, not after it.** Four data rules only the full list reads cost a
  second measuring round: (1) `FrontGround` copied from another level instead of read as built (`tools/killzone_l2.cs`
  prints every road's kill zone; Hearthbreak 81 / 49, Sinkhole Basin 77 / 49, Crossroads 53 / 41 / 19), and the lean
  follows it; (2) a nest three cells from a road corner makes a flyer's route turn on the spot (`Round65Tests`,
  `tools/turns_l2.cs`): keep a nest's join five cells from the next turn; (3) a new creature used as a level's boss must
  hurt a gun at the boss reach (4 cells): Kilnstrider and Sandreaver now strike as a Shockwave (4.5), like the Roller
  King since round B; (4) a split map without loose runners cannot deal a leaning wave to its share when the packs are
  whole (Sinkhole Basin Medium wave 8): every split map's roster keeps a loose Skitter stream. A loose stream at
  weight 1.2 softened that level by more than a ladder step (x1.28 to past x1.57); at 0.6 by one.
- **Never put `wave_tuning.txt` back with the files a test run rewrites.** The worker's "restore `Tools/PlayTest/*.txt`
  after tests" step silently undid a scalar (Sinkhole Basin 3.45 back to 3.22) before the next apply. Restore the
  test outputs by name (`balance_ledger.txt` and the lens files), and read the scalar file back before every apply.
- **A reboot in the middle of a ladder costs only that ladder:** records are appended per run in the clone, the round
  file gets its `batch|` line last. No `batch|` line, no result.

### Ashen Reach, third batch (C2-L3, levels C2_11 to C2_15, 2026-12-10)

- **Lint one more layout rule offline: the second line must stand by the last stretch.** `Round88lTests` wants 8
  second-line cells and spots within 4 cells of the stretch to the base (from the second road's join when it joins
  more than three cells out). Three of five specs failed it although LayoutLab said "fair": the second line sat
  beside the second road, not beside the join. `lab/LayoutLab stretch <KEY>` (rC2L3) now prints the count before import.
- **A one-road map with sinkhole fronts is a split map** (ruling 240): the ledger gives Dune Sea three fronts, so
  `Round88jTests` counts sinkhole specs as split. **Authored air routes stay a two-road feature.** `NorthAirVia` /
  `SouthAirVia` make the raids positional, which `Round88nTests` holds to a second road; Dune Sea flies the default
  lanes. Dropping the vias alone moved its Medium break-even from x1.32 to x1.06 at the same scalar: flight lanes are
  balance, re-measure after touching them.
- **A relief crowd (`Crowd` share under 1) turns a nest troop into a stray.** Obsidian Steps' fissure bats became groups of 2
  in the thinned waves 15 to 17. A nest troop on a level with a crowd stretch gets `pack: 3`.
- **First scalars at 2.4 again were not the answer either way.** Final 1.8 / 2.07 / 2.4 / 1.51 / 2.1. The three-road
  Twin Calderas lost the base at wave 13 on Medium at 2.4 (a front the bot leaves thin). The fissure level read x1.12 at
  2.4 and past x1.57 at 2.07: one seed near a cliff is noise. The coarse ladder x0.8 to x2 on all ten cells took 17 minutes.
- **A level whose losses are all on the last wave is tuned by its boss, not its scalar.** Quota Ridge lost every Medium
  and Hard rung on wave 34 (the Pack Alpha, ladder share x1.45 Medium). At scalars 2.4 and 1.8 Medium still broke even
  at about x1.18, base whole until the boss. Hard walkers 2.2 only make the Hard waves count. To move such a level,
  move the boss rung (the ladder rule) or its guards, not the scalar.
- **The beacon is not an overspend.** The bot sets 12 to 20 Decoy Beacons per Dune Sea run (about 1000 coins) on every
  rung. The break-even was x1.32 with them, so no per-level cap was needed.
- **Frozen "not yet" tests expire with the batch that delivers.** The beacon, the Dash, the batch-L2 creatures and the
  route-line count all needed a ruling (239, 240). Name these in the round's plan and ask in one bundle before
  the first test run.

### The split centre base (C2-F1, 2026-12-10)

- **Opt in with `ForwardDefenceSpec.SplitBase` and write the far road with `LevelSpecs.SplitBaseRoad(main, width, corners)`**:
  it appends the end cell (`SplitBase.FacingEnd`), so a spec never writes it by hand. Main road from the west edge,
  far road from the east edge, last legs facing each other across one free rung (the base). C2_16 and C2_19 use these hooks.
- **Two fronts that never merge.** The ledger reads no trunk (both lanes `TrunkShare` 0), one front per road, each
  road's first gate its defence gate. Gates, second line and emergency spots are asked per approach; a lean second line
  on one side fails `LayoutChecks` even if the other side is rich.
- **Length rule:** the longest road to the base 74 to `MaxRoadLength`, the other at least 80 % of it. A mirrored pair
  (the same S turned half round the base) is the easy way to be fair at attempt 0; on an even map height shift the
  design so the point mirror is exact, or one kill zone comes out larger than the other.
- **Proof map `SplitProof`** (Assets/_Project/Data/TestLevels, no campaign node, waves composed as after C2_15,
  `ProjectGenerator.ApplySplitProofLevel`): sensible bot on Medium won every rung x0.7, x1, x1.3, x1.7 with the base
  whole (900/900), building on both sides each time (west 17-20 guns, east 12-15). Its waves (budget 14 to 220,
  uncalibrated scalar) are a test load, not a tuned level: the edge lies above x1.7. Tune C2_16/C2_19 on their own ladders.
- **No bot change was needed:** the sensible bot built on both sides on every rung as it is.

### Remco's playtest of 2026-12-09 (round FB1)

- **Medium guns take 1.3 of a blow** (`DifficultyProfile.TowerDamageFactor`, Easy and Hard 1, Psycho 0.8): a Medium bite
  on a gun is 0.585 against Easy's 0.45 and Hard's 1. Gates, the base and Spencer keep Medium's 0.45.
- **No welding under fire** (COMBAT_RULES, structures rule 7): a repair drone waits 3.5 s after the last blow on a
  structure. Before it one drone mended 480 HP a minute against 6 to 19 HP a minute of gun wear, so no bar ever fell. A
  gate that is being bitten and a gun inside a boss's volleys now get no drone repair until the attacker is dead. The
  ledger's term is unchanged (`RepairPerSecond x RepairDroneBusyShare`, no input of the hash moved); the stamped busy
  share is too high in fact (a waiting drone is not busy) until the calibration is run again.
- **Glassdune Pass (C2_03) was too easy because one battery in the first U covers two legs and the first gate.** What
  was tried, Medium, sensible bot, health ladder x1.12 a rung:
  - Old map under the new rules: breaks even at x1.48 (as before FB1); no walker past the first gate.
  - **The first gate further west is a cliff for the bot, not a lever**: at (17,7) or (19,7) (the west connector is too
    short for a gate, so the asked share of 0.42 does not exist) the bot builds its park round the gate, loses the U's
    double cover, and Medium breaks at x1.06 with the crowd of wave 20 eating the gate. Left where it was.
  - **Walkers from the sand-sea nest are the lever.** They leave the nest at (5,14), reach the road at the west turn
    (14,12) in 5 to 7 s and bite the second gate, past the battery (checked in Play Mode). They come out of the nest's
    share of a wave (fewer Dustbats on those waves), in whole packs, so the weight moves the count in steps: weights
    1.2 / 1 / 0.8 (Prowler, Skitter, Roller) gave packs on waves 15, 21, 26 and x1.18; 0.8 / 0.7 / 0.5 gave waves 21 and
    26 and x1.32 to x1.48; **1 / 0.85 / 0.65 gives waves 16, 21, 26 and x1.32 on seeds 1 and 2, x1.18 on seed 3**, all
    three seeds winning x1 with the base whole. The first gate now falls to the crowd of wave 20 and the second gate is
    in use; the third is only reached when the level is being lost.
  - Hard stays too easy for the bot (wins x1.25 with 856 of 1000); not asked, not changed.
- **A nest group is only dealt on the nest's own waves** (about one wave in three), so "from wave 11" in a script means
  "on the first nest wave after 11 the budget has room for a pack". Read the dealt waves (`rFB1/scripts/wavedump.py`)
  before a ladder, not the script.
- **One seed moves a rung.** The same map gave x1.18 and x1.32 on neighbouring seeds, and a lost x1.12 between a won x1
  and a won x1.25 (the boss wave). Decide on two seeds at least.

### The Decoy Beacon (C2-F4, 2026-12-10)

- **What it is on paper: a small gate the player sets down where the guns are** (`DecoyRule`, rules in COMBAT_RULES
  "The Decoy Beacon"). Hold = 300 health / the wave's `GateStrike`, at most 20 s; a gun reaching its cell gains
  1 + hold x 0.5 / (wave span + its pass seconds) on stream fire only. On C2_01 Medium wave 1 one Gun Turret with a
  beacon beside it reads pressure 0.40 against 0.43 without (hold 9.8 s of a 7.8 s span); on C2_09 the hold falls from
  9 to 15 s in the first waves to about 2 s by wave 25 (a late queue bites 140 a second), so **late in a level a beacon
  is a two-second stall and a digger-surfacer, not a gate**. Bosses and flyers pass it: zero against a boss wave's boss.
- **First numbers and why:** 60 coins (above a Chrono Field 45 and a Barrel 50, under a Lava Ball 70); health 300 (a
  pack of six Siftjaws or eight Prowlers bites about 50 a second: six seconds under the guns); lifetime 20 s so
  stragglers do not keep one standing; radius 2.6 (across a wide road from a pad, two cells up and down it); one at a
  time and 30 s between placements, so beacons cannot be chained into a gate that never falls. None of it is measured
  against a level yet: C2_13 is the first level that sells it.
- **The surfacing is not priced.** `HiddenRule` charges a Siftjaw 1.40 for its hidden time; a beacon hands that fire
  back for as long as the pack bites. Expect Siftjaw-heavy levels to read harder on paper than they play with a beacon
  (C2_13 is built on exactly that); tune C2_13 by play, not by the ledger alone.
- **The bot's rule (`BalanceProbeTests.PlaceDecoy`, sensible and creative):** once a wave, when four walkers or one
  digger are within the call of a free pad at most two cells from one of its ground guns, on the best-covered such pad,
  if the purse holds its 60 coins. First tries that failed: pads beside the queue of the defence gate (the gate's road
  index sits at the road's start on C2_09: one cell, never covered) and "only while the purse keeps the next gun" (the
  bot spends down, so the purse test failed 679 of 804 times). On a copy of C2_09 Medium with the beacon on the bar
  (seed 1) the sensible bot won with 15 beacons and 30 guns, base 857 of 900; without it, 42 guns and base 871. So
  **the bot spends about a quarter of its gun money on beacons and plays about as well**: the rule is a usage rule, not
  a good-play rule. A cap of beacons per level, or "only for diggers", is the first lever if C2_13 reads too hard.
- **The paper bots (`PlanSearch`, `StrategyExecutor`) do not plan a beacon.** `PlanEvaluator` prices the step when a
  plan holds one (kind "decoy"); nothing writes such a plan yet.
- **`Bitten?.Invoke(health.TakeDamage(x))` does nothing without a listener** (the argument is never worked out). The
  beacon took no damage in EditMode, where no view listens, and all of it in Play Mode. Work the value out first.
- **Every path object must wear an imported model** (ColonyArtTests): a procedural look is red. The beacon's model
  existed since round 18 in `ArtSource/Exports/Gadget_Decoy`; one catalogue line and
  `BlenderColonyBuilder.RebuildGadget(PathObjectLook.Beacon)` (inside `ApplyRoundC2F4`) bind it. Look in
  `ArtSource/Exports` before modelling anything.
- **A dialogue written ahead of its level needs its row in `LevelSpecs.AshenStory` and its key in `AshenStoryKeys`**,
  and a key needs a LevelStart row (AshenStoryTests, DeveloperModeTests): level 13's opening was written with the
  beacon's first-use line for that reason, as level 7's was for the Cryo.

### Ashen Reach, fourth batch (C2-L4, levels C2_16 to C2_19, 2026-12-11)

- **The scalar has a floor on long levels.** Round 83 holds `scalar x 16 / min(waves, 36)` to 0.7..1.4, so a level of
  36 waves or more needs a scalar of 1.575 to 3.15. Ember Delta sits at 1.6; the closed loop's proposal (1.357) is
  below the floor, so a level that is still too hard there is tuned by its waves, not its scalar.
- **On a split base the boss wave is lost by the walkers, not the boss.** Ash Ring and Black Glass Mesa lost Hard on
  the last wave with the boss still at the guns of one side while the walkers of the other side reached the base.
  Black Glass Mesa's Storm Matriarch (an air boss over two flight lanes) lost every Hard rung on wave 50; the Crystal
  Warlord (ground) reads x1.06 and leaves Medium unchanged (x1.32). Split-base pooling stays as it is: tuned by data
  (walkers, last-boss rung), no ledger change.
- **A nest that lies behind the gates sends its troops straight to the base.** Ember Delta's lava pool lies between
  the main road's middle legs, behind its gates: its larva swarms reached the base on every lost Medium rung. Swarms
  come out of the fan (in front of the gates); the pool keeps only a small bat troop. Check where a nest lies against
  the gate shares before giving it a swarm.
- **A road that opens in the middle of a level needs two gates.** One gate on Ember Delta's north arm (opens at the
  flood, wave 30) was too thin for the late waves.
- **A nest troop on a short wave can break the breather.** The surprise shift (12 s or half the span) plus the troop
  delay must leave no more than 16 s of silence (`WaveShape`); the delta's quick waves end their road spawns in 4 to
  6 s, so the bat troop waits 3 s, not 8. `validate_l4` finds it before import.
- **Ember Delta Medium stayed harder than its Hard** (both x0.95 at scalar 1.6). The trace shows creatures piling up at
  the gates after the flood (128 alive at wave 40); smaller late swarms did not move it, and one rush fewer
  (37 P) made it worse (<x0.9), so that was reverted. Open for the next pass: Hard's Roller King bounty (wave 24) is
  one suspect (unproven) for Hard reading easier; a Medium-only lever (a Medium economy or a lighter post-flood road plan) is
  the next thing to try.
- **Process:** the PC reboots at about 01:29 every night; a ladder that had not written its last record is redone
  (not a rerun for a pass), and stale `Temp/UnityLockfile` and pid files are removed in every clone first. A script
  that greps for "is a Unity running" must not match the clone list (`l4_apply.sh` started no editor for one apply).

### The Cinder Matriarch to the Gravemaw standard (C2-F9, 2026-12-11)

- **Bar rule written before any fight** (COMBAT_RULES, "The Cinder Matriarch's bar and her raid"): her bar on each
  difficulty is the Gravemaw's current bar (E 16249 / M 31860 / H 57248 / P 123208), because C2_20 stands at the same
  place on the boss formula as C1_20. Multipliers `LevelSpecs.AshenFinaleBoss` = `DrillFinaleBoss` x 39825/16350.
  Her book data (10900 + 5450) did not change, so `ContinentFinaleTests` and the finale probe's arena cells keep their meaning.
- **Raid share 0.12 on Easy and Medium** (0.15 Hard/Psycho): rGM1 found Remco missing the Gravemaw's 15% by 21 points;
  her Medium leave is 3823 HP. The HUD meter ("DRIVE IT OFF n%") now shows how near any raider is to leaving.
- **Answerable (ruling 179):** no hunt of a Cryo unless a non-cold ground gun stands within 4.5 cells of it, and
  only within 14 cells of her. Her eggs need no cover: the larvae walk the road into the guns.
- **Not measured yet:** C2_20 does not exist (batch C2-L5); measure the finale on the level itself, then let Remco play
  Medium before moving a number.
- **C2-F9b:** a boss that rejoins its road beside a gate used to stand still for good (the Enemy's gate hold caught her,
  the brain's "gate ahead" test did not): a hunt never started and a raid leave sank beside the gate. Check a boss's
  first seconds on the road after any off-road act on a new map. `LevelValidator` now refuses a level that sends a
  continent boss on an enemy health scale other than 1 (C2_20 must keep it). The stills tool must step a held scene one
  frame per call: several `EditorApplication.Step` calls in one eval stall a boss coroutine (a tool artifact; real-time
  play and the PlayMode tests are clean). Tests that place a tower "ahead" of a boss take the road's direction at its
  cell, not its heading on one frame (a rejoin first steps onto the road's centre line; rulings 249/249b), and an arena
  fight to the death holds the base (the arena's road is short; rulings 247/249).

### Ashen Reach's finale (C2-L5, Matriarch's Caldera C2_20, 2026-12-11)

- **The ladder works on finale levels again (ruling 252/252b).** Since C2-F9b a level that sends a continent boss must
  keep its enemy health scale at 1, so the probes' level copy at x0.9..x1.57 was refused at boot (0 runs). The probes now
  carry the multiple on the catalog's own DifficultyProfile in memory for one run (`ContinentBossLift`, by reflection, never
  dirty, put back after the run and in TearDown); a profile COPY does not work, because waves, start money, boss rows and
  raid powers look up their row by the profile's reference. `measure.py` md5s the four Difficulty assets on each clone
  before and after; ladders run on the clones only.
- **The bot does not drive off the Gravemaw's raid.** With the ladder back, C1_20 (untouched) loses every rung on Medium
  and Hard on wave 30: the Gravemaw stands at 0.92-0.97 of the road for 130-175 s and breaks the base. Information for the
  balance round (Remco replays C1_20 Medium); the bot is known to be weaker than him on long levels and does not focus a raider.
- **Her raid on C2_20:** she rises from the 169-cell caldera (the largest pool, road share under 0.5), joins the main road
  near its start (0.08) and walks both gate zones. Medium x1: 4172 of the 3823 needed by about 95 s (+349 HP), dives at
  road 0.50 (half the road and about 90 s to spare, base untouched); the finale starts on the carried damage and she dies at road
  0.45 after about 100 s. Hard x1: driven off only AT the base (0.97, about 200 s, 8604 of 8587, base 1100 to 545); x1.12
  is lost on the raid. The second half of her road (pocket, up-leg, east legs) is nearly gun-free in the bot's builds:
  3400-7500 of her damage comes from the first gate zone.
- **Creatures that walk ahead of a raider take its shots.** Guns aim at the creature nearest its goal, so a loose Bulwark
  file starting on the raid wave soaked the guns. Bulwarks moved from wave 28 to 31 (weight 1 to 0.7) and the Hard/Psycho
  walkers 1.5/1.7 to 1.25/1.45: Hard went from lost on every rung to x1.06. Fewer Bulwarks still (0.45) made Medium WORSE
  (less kill money); scalar 1.6 left Medium at x1.18 and dropped Hard to x0.95 (raid at the base again), so 1.8 stays.
- **Coverage (ruling 179):** `cover_l5.cs` measures, per ground path and per lava bank, the gap to the nearest buildable
  cell. The second road's last legs (36-40, 4-8) lay 6.4 cells from any build cell (sealed behind the forward gates); a
  second-line rectangle (37,6)-(38,8) closed it. Second-line rectangles are corner PAIRS; an odd cell is ignored.
- **A raid lean on Medium needs a wave whose ground can lean.** Round88nTests wants Medium's leaning air raids to ride
  more walker threat than the even split; on C2_20 the early raid waves (8/16/22/31) gained nothing (packs walk whole).
  Medium's fourth raid moved to 50 (Hard and Psycho keep the same raid sets and sums; `tools/raidlean_l5.cs` replays the
  test in the editor for any AirWaves order in a minute). Medium's fourth at 46 cost a rung (x1.06); at 50 it holds x1.18.
- **A continent boss with a new mechanic needs its reach rule in Round88bThreatTests** (ruling 254: the hunter's reach
  and trail burn, beside the burrower's throw).
- **Process:** a measuring ladder of a 56-wave level runs in 7 minutes per clone (seed 1, six rungs). The f1 apply after
  reverting a trial reproduced the m3 assets byte for byte.

### Planner first (rFT and C2-B, 2026-12-13)

- **A lost bot run is not a verdict on a level.** The sensible bot lost C1_20 Medium at every rung; Remco won it with a whole base and the planner
  wins up to x1.4. A level is only "too hard" when several good plans, made for that level and multiple, lose in play.
- **The paper ranks, play decides.** Of 28 plans the paper called lost, 23 won in play. Take the best four different plans from the paper and play
  them; never quote the paper's "no".
- **Tell the paper what is coming.** A raid on its wave, the share of the bar the boss carries on, the plate, and the Matriarch's march all count. Try
  several lead times (buy for the boss 0 to 11 waves ahead): no single one fits all levels.
- **Roads that open late blind a player that weighs all fronts as one.** On C2_15 (wave 15) and C2_17 (wave 30) it never built at the new road,
  so C2_15 Psycho and C2_17 Medium read "too hard". Each plan is now also played in the paper's own build order: C2_17 Medium went from x1.0
  to x1.8 and C2_15 Psycho from x0.9 to x1.12 with the same level data. Check for this before easing a level with a late road.
- **Do not ease on the old bot's word.** Six levels had been eased or hardened on sensible-bot edges, and one road plan changed. On main's own data all sixty
  cells pass the planner's bound, so every one of those changes was taken back.
- **The result is not monotone.** C2_20 Medium lost x1.6 and won x1.8: other plans were tried. Read an edge as one rung wide, and use a second seed near the bound.
- **One gun carries the whole continent: the Cannon.** With Rockets for the sky and only Cannons against the ground, 59 of the 60 cells still pass (only
  C2_03 Psycho falls, won at x0.9). The same test with another single gun on 8 cells: Tesla 6, Acid Sprayer 4, Pulse Rifle 3, Laser, Railgun and
  Artillery 0. Without the Cannon 5 of the 8 pass. Likely reason: its damage counts in full against armour (Pulse Rifle and Tesla 0.2,
  Laser 0.1) and its blast is wide enough for swarms, so no second ground gun is ever needed. Its damage per coin is not the outlier (TowerParityTests: 0.55x the
  swarm median at full level). Open ruling.
- **Test a suspect gun with a control.** "Only Cannons win" meant little until the same cells were run with the other guns.
- **Film on a boss has no regard for the spot of the gun,** so price it with `CombatRules._bossFilmDamageFactor` (0.4), not with the sprayer's damage.
  A march that only gets faster changes nothing: what the boss takes and what she deals during it decide the finale (PT2).
- **A boss that stops at the first gate cannot be tuned with health alone (T9, C2_09).** On the main road the Sandreaver stopped at road 0.37 with any bar up
  to x3.5; only the fight got longer. Sent down the second road with x1.5 of the bar it lives about 89 s instead of 62 s and reaches 0.42.
  From x2.4 of the bar on that road it takes the base. Change the road first, then the bar.
- **Play a player's own gun list before and after a change.** The planner's edge on C2_09 did not move, while the same defence saw the base drop
  from 535-557 to 470-481 in the wave 20 raid and from 496-535 to 421-447 in the wave 28 raid. The edge tells "possible", the replay tells "tense".
- **Process:** 61 cells with bound, flag and edge took 89 minutes on two clones; a pass/fail check is about half a minute per cell.

### Expected upgrades and the battery plans (rUPG stage 2, C2_20, 2026-12-15)

- **Replay his game before judging a level.** Remco's build order replayed with his upgrades follows his log wave by wave
  (mean error: deepest walker 0.035 of the road, gates 0.02, base 0.01, money 57 coins); only the last boss fight scatters
  (94 s against 221 s). The start line of both logs (money, energy, base, every upgrade level) is identical.
- **The searched plans lost where he won (C2_20).** They stood every gun around the first gates and never at the mouths of
  the roads, where his two batteries killed everything within a twentieth of the road. The paper cannot see this (it counts
  road in reach, not how bunched the creatures still are). `BatteryPlans` (Scripts/Balance) writes the plans of a player
  who thinks in batteries, by rule from the level data: a mixed row at every road mouth (one splash gun among the first two,
  one slowing gun), sky guns per flight route before the raid that flies it (saving for them first), a battery at the gates,
  then stars. `PlanSpec.SpendsAhead`: the bot takes later steps as soon as money is left, then upgrades, then more drones.
- **Measured on C2_20 Medium before the change:** his order lost walkers x2.5, a battery plan won x3.5 with the base whole.
  Hard: his order lost x2.5 (w49), a battery plan with a cold gun won x2.5.
- **Sky guns go per flight.** Two Rockets on one flight and none on the other lost the base by wave 23 to single Skyrays.
- **A walker share also lifts the raids and the early boss.** `WalkerShare` scales every creature of a wave; hold the raids
  with `AirRaidScale` (fewer flyers). The early boss cannot be held: its bar is never under the toughest walker
  (`WaveSolver.BossMultiple`), so `EarlyBossShare` does nothing once the walkers are raised. On C2_20 Psycho at walkers x4.1
  the Sandreaver came with 44781 and took the base beside her raid; halved (in the lab) the same plan won. Psycho stops at x3.
- **C2_20 now (walkers 1.3 / 1.64 / 2.5 / 3 on scalar 2.52, raids 0.7 / 0.6 / 0.6 / 0.6, her share 1 / 1.1 / 1.2 / 1.4):** Medium: his order with the pile left loses at the last boss, with the pile spent wins
  (gates 0.33, her 139 s); planner wins x1.25 and loses x1.4. Hard: his order loses w49 with 5164 unspent, with the pile
  spent wins; planner wins x1.12 and loses x1.4. Easy: planner wins x1.4, loses x2.0. Psycho: planner wins x1.0 and loses
  x1.25.
- **Psycho pays for every gun on the field.** The battery plan still had 2.6-3.4k unspent with 53 guns at three stars: its
  health has to carry the difficulty there.

### Expected upgrades, first levels of Ashen Reach (rUPG stage 2, C2_01, C2_02, C2_07, 2026-12-15)

- **Pool the plans before calling a loss.** On the same cell one set of searched plans lost x1.0 and another won x1.25
  with 1.9k coins left (C2_01 Psycho); C2_07 Medium lost x1.25 and won x1.4. Use plans searched at two or three
  multiples near the one you test, and both families (searched and battery).
- **Battery plans fail on late-join maps** (C2_02, C2_07: a mixed row at every mouth spreads the first coins too thin,
  and nest flyers that follow a road get no sky gun). The searched plans carry those maps; read the best of both.
- **Medium stops where his order stops.** On C2_01 Remco's order (with the expected upgrades) wins with a gate at 0.59
  at walkers 1.61 and collapses at a tenth more (one gate falls at wave 13, the rest follow), while the planner still
  wins x1.4. The planner's upper bound is not met there; the human cliff is the limit.
- **Easy pays about half.** With the Easy walkers set by the planner window (loses by x2.0), Remco's Medium order lost
  C2_01 Easy and was pressed harder than on Medium on C2_02 and C2_07: the coins do not come. Easy is set so that his
  order wins with less pressure than on Medium (walkers about Medium's); the planner wins Easy far past x2.0.
- **Floors follow the walkers, and the boss ladder breaks across batches.** A level boss on its floor (the toughest
  walker x the rule) grows with the walker share. C2_01's toughest walker is heavy, so its Pack Alpha stands above
  C2_02's RollerKing on Hard and Psycho, and C2_02's above C2_03's until C2_03 is measured too
  (`WaveFormulaTests.TheLastBoss_GrowsWithTheLevel`). C2_07's Kilnstrider is raised on purpose (second flag of the continent);
  raising a Medium boss also lifts Hard and Psycho over it (`EveryStoredLevelBoss_GrowsWithTheDifficulty`).
- **Now:** walkers (E / M / H / P) C2_01 1.6 / 1.61 / 5.4 / 3.9, C2_02 1.5 / 1.5 / 3.36 / 4.2, C2_07 1.6 / 1.76 / 2.08 /
  2.52; Medium raids thinned to 0.62 / 0.66 / 0.57; last boss share C2_02 2.13 / 2.9 / 1.89 / 1.94, C2_07 Medium 3.55, Hard 2.92, Psycho 2.4.

### Medium by the crowd, and the rest of Ashen Reach's first half (rUPG2 batch 2, ruling 299, 2026-12-15)

- **Remco beats the replay of his own order.** His real C2_01 and C2_20 Medium games (dev mode, expected upgrades)
  held every gate (0.98 and 0.89) where the replay of his old order was pressed. Calibrate Medium on his real logs: a
  strong planner run at x1.0 must show gates under about 0.69 in several waves and walkers past half the road.
- **The lab multiple is health only.** `HeadroomProbeTests.Scaled` scales `EnemyHealthScale`; WalkerShare is health
  too (`WaveSolver` walk-in). The crowd is `Budget`/`FinalBudget` x `Crowd[].Share` (`WaveScript.BudgetOf`), and it can
  only be measured on applied data. On C2_01 health x1.25 changed nothing (one kill zone held all); the crowd did.
- **Crowd moves the battery plans.** C2_20's Medium crowd from wave 1 moved the battery plan so that a sky gun came
  after the first raid (`BatteryPlansTests.EveryFlight_HasASkyGun_BeforeItIsFlown`); the crowd now starts after the
  first raid, and the raids keep their old size (AirRaidScale / crowd).
- **Hard above Medium:** replay the Medium x1.0 winner on Hard. It lost Hard on C2_01, C2_03, C2_08, C2_10, C2_20,
  but won C2_04 Hard with gate 0.73 (0.61 on Medium): Hard there is not clearly above the crowded Medium.
- **Now (E / M / H / P):** Medium crowd C2_01 1.6, C2_03-06/08/10 1.2, C2_20 1.25 (from wave 9). Walkers C2_01 1.6 /
  2.6 / 5.4 / 3.9; C2_03 1.13 / 1.13 / 1.74 / 0.94; C2_04 1.88 / 1.88 / 2.53 / 3.35; C2_05 1.75 / 1.75 / 1.0 / 2.45;
  C2_06 2.07 / 2.07 / 3.95 / 2.67; C2_08 2.58 / 2.58 / 3.1 / 3.46; C2_10 1.75 / 1.75 / 1.71 / 3.65.
- **C2_03 Psycho has a cliff:** it loses at wave 24-25 whatever the multiple near 0.8-1.04 and wins at 0.94 (swarm
  waves at 13 and 20, two gates fall from 15). Walkers 0.94 is below Hard's 1.74: the Psycho profile carries it.

### Ashen Reach for the expected player, levels 3 to 19 (rUPG3, batches 2 and 3, 2026-12-16)

- **The planner is noisy by one or two rungs on a long level.** One search per multiple gave C2_12 Medium a loss at
  x1.0, a win at x1.25 and a loss at x1.4. C2_13 and C2_14 won x1.0, lost x1.25 and won x1.4. Do not read a bound
  from one run. Pool every run of a cell into multiples of one share: equivalent = multiple x share at the run /
  reference share. The edge is sqrt(highest win x lowest loss). The new share is reference x edge / window middle
  (Medium 1.32, Hard 1.25, Psycho 1.12). Two rounds (`rUPG3\scripts\pooled.py`) moved most cells by less than 5 %.
- **Levels 9 and 11 to 19 were set for a player without upgrades.** With the expected upgrades the walkers had to rise
  by 1.1x to 3.3x on Medium, 1.2x to 2.9x on Hard and 1.5x to 2.9x on Psycho. The last-boss share moved by the same
  factor. Check `EveryStoredLevelBoss_GrowsWithTheDifficulty` after every such move: a Medium factor above Hard's
  put the Medium boss over the Hard boss on five levels, so Hard's boss share was raised to 1.03x Medium's bar.
- **A Medium crowd can run into the largest group size.** On a late rush, x1.2 to x1.35 more bodies made the cheapest
  troop capped at `MaxGroupCount`. The capped share then toughens the wave unevenly with the level's scalar
  (`WaveFormulaTests.ALevelsScalar...`: C2_19 wave 46, C2_20 wave 51). On a leaning raid it gives the far road the
  heavier walkers (`Round88nTests`, C2_09 wave 10). Fix it in data with a one-wave `Crowd(w, w, Medium, Medium, 1f)`
  in front of the level's crowd (the first crowd that applies wins). `WorkerRound.ScalarCheck` (worker-only) lists
  every off wave in one batch start.
- **An authored surprise needs `AuthoredShare`.** Without it (default 1) a surprise can buy the whole wave, so the
  road's front is empty (`Round88mTests`, C2_05 wave 15: "0.0 of 0.0"). C2_05 now uses `AuthoredEscortShare` like its
  neighbours. C2_10 and C2_20 still use the default, and their surprises were measured that way.
- **A teaser species stays on its teaser waves** (`RoundC2L2Tests`): no Slagstrider in C2_06 surprises and no Siftjaw
  in C2_08 surprises. Use the level's own troops or a species without an element (Prowler, Roller, Skitter).
- **Batch-2 Medium at x1.0 is pressed with the mixed surprises.** C2_03 gate 0.40; C2_04 18 waves under 0.69; C2_05
  base 307 of 900; C2_06 16 waves under 0.69; C2_08 base 766 and 23 waves; C2_10 24 waves with walkers past half the road.
- **Now (E / M / H / P walkers):** C2_03 0.85 / 0.85 / 1.74 / 1.05; C2_04 1.74 / 1.74 / 2.53 / 3.35; C2_06 2.21 / 2.21 /
  3.63 / 3.16; C2_08 3.36 / 3.36 / 3.1 / 3.46; C2_09 1.07 / 1.07 / 1.85 / 1.93; C2_10 1.61 / 1.61 / 1.71 / 3.65; C2_11
  3.3 / 3.3 / 4.31 / 4.2; C2_12 1.59 / 1.59 / 2.35 / 4.11; C2_13 1.42 / 1.42 / 2.01 / 2.83; C2_14 2.37 / 2.37 / 3.33 /
  5.58; C2_15 2.37 / 2.37 / 3.04 / 4.19; C2_16 2.9 / 2.9 / 4.19 / 6.47; C2_17 1.75 / 1.75 / 4.9 / 5.03; C2_18 1.88 /
  1.88 / 2.68 / 4.71; C2_19 1.42 / 1.42 / 3.55 / 4.15. The Medium crowd is 1.2 on C2_03 to C2_19, except C2_07.
- **The last-boss ladder does not fit per-level tuning.** With walkers set level by level for the expected player,
  `TheLastBoss_GrowsWithTheLevel` breaks 56 times on continent 2. Exempting floor-bound bosses still leaves 46. Reading
  the bar over the level's own walker share leaves 22. This needs a ruling (ruling 297, open).

### Northern Crown, first batch (C3-L1, levels C3_01 to C3_05, 2026-12-13)

One-cluster score (largest share of the build ground one group of guns can use; aim 10 % or lower with two or more roads) and the levers:

| Level | Roads | Waves | One cluster | Scalar | Last boss |
| --- | --- | --- | --- | --- | --- |
| C3_01 Rimefall Landing | 2, two burrows (waves 5 and 11) | 28 | 10 % | 3.0 (C3-H1; was 2.4) | Pack Alpha |
| C3_02 Hoarfrost Gullies | 1, two sinkholes | 30 | 17 % (one road) | 2.5 | Sandreaver |
| C3_03 Glasswater | 2 | 32 | 10 % | 2.8 | Crystal Warlord |
| C3_04 Howling Flats | 2, third from wave 15 on | 34 | 7 % | 1.55 | Brood Mother |
| C3_05 Splitfang Col | 2, base in the middle | 36 | 0 % | 3.0 | Roller King |

- **Easy, Medium, Hard and Psycho pass their bound on all five** (x1.4, x1.25, x1.12, x1.0 with the expected upgrades). The bound is played, not read off the paper.
- **Barely upgraded, Medium:** C3_01 and C3_02 won x1.25, C3_03 (after L1b), C3_04 and C3_05 won x1.0 with 524, 469 and 442 of 600 base health;
  C3_04 and C3_05 lost x1.12.
- **C3_03 was a spike at level 3 (L1b, ruling 281).** A barely upgraded player lost x0.9, because most of its threat is Shardbacks. Walkers on Medium went from x1.2 to
  x0.72 and on Easy from x1.0 to x0.9, so Easy stays below Medium; the Crystal Warlord kept most of its bar (5868 to 5113). Easing the boss alone changed nothing.
- **Before easing again, replay a known good plan.** Four rounds read "lost" because the paper's four plans for x1.0 were weak, while the plan it had found at x0.9 won
  x1.0 on the same data. `feas.py ... reuse=<run>:<multiple>` (rC3L1) plays an earlier run's plans at another multiple.
- **Merges are not needed:** C3_03 to C3_05 Medium win x1.25 without any merge.
- **A blast on ice lands for a quarter (`IceBlastFactor` 0.25), not for half.** At half, Cannons alone won all five levels on Medium. At a quarter they lose
  C3_05 and still win C3_01 to C3_04 (C3_03 again since it was eased; accepted in ruling 281, the mark is strict from C3_06 on). The factor only bites where ice walks: C3_01 has none and C3_02 only two Shardbacks, and on C3_04
  the Shardbacks are too thin a share.
- **Troops out of a nest do not follow their `Weight`.** Frostbat weight 1.2 or 0.7 gave the same counts; the start wave and the interval are the levers.
- **Three fronts leak air first.** C3_04 fell at waves 22 to 26 to Frostbats and Skyrays, with walkers at 0.2 of the road. Scalar 1.7 to 1.55 and the bats
  1.8 s apart instead of 1.3 s fixed all three failed bounds. A three-road level needs about 55 % of the scalar of its two-road neighbours.
- **No air vias on a three-road level** (`Round88nTests`), and air waves must not fall on a wave whose preview row is full (C3_05: 28 became 27).
- **The boss ladder and a big digger.** The Sandreaver of C3_02 stands above the last bosses of C3_03 to C3_05 on purpose (`LastBossRaisedOnPurpose`).
- **Landmarks:** look at each one close up. A prop of five cells needs its whole footprint off road, nest and build ground; three of five stood wrong at first.

**C3_01 made harder (C3-H1, rulings 285 and 287).** Remco won Medium with his base whole; a replay of his build order won up to x2.5. What the round taught:

- **A winning bound says nothing about too easy.** Test the top as well: the expected player should win Medium x1.25 and lose by x1.6 at the latest. The replay of a played log is the second check.
- **Health alone does not reach guns that stand at the entrances.** With two burrows past the first gates, opening on waves 5 and 11, the base came under attack; small packs are enough (3 Prowlers), and 5 to 6 took half the base.
- **Extra crowd budget feeds the player.** 26/270 left him 900 to 1300 coins over. Keep the budget (20/245) and raise the scalar and `WalkerShare`, which pay no extra coins.
- **The scalar lifts flyers too, and those were what killed the planner** (waves 18 to 22). Lower scalar with a higher `WalkerShare` moves the pressure to the walkers.
- **Only walkers without an element, or of the nest's own element, can come out of a nest**; the apply logs a `[Validator]` line, the level validator does not.
- **The boss ladder caps how long a last boss can live.** At 5083 health he lived 18 s against 14 guns at the entrance; 45 s needs a bar that all of C3_02 to C3_05 must follow.

**C3_02 to C3_05 made harder, and the last-boss ladder raised (C3-H2, 2026-12-15).** Before this round the planner won C3_02 past x3 on every difficulty, and C3_03 and C3_05 a rung or two past the window. What the round taught:

- **Noise is about one rung, and a 0.1 step in `WalkerShare` can move an edge by two.** There are cliffs: C3_04's third road at wave 15, the Roller King rolling through, and the Sandreaver. Change one cell by 0.05 to 0.1, and confirm a bound with a second paper seed before you call it.
- **The Psycho walkers had to go much higher than on the other difficulties.** Values of 2.1 to 2.75 were needed (C3_01 has 2.0), because Psycho pays every gun. On C3_03 the planner won x1.25 at 2.3 and lost x1.0 at 2.38 on one seed. That upper bound is noise, not a lever.
- **A floor-bound boss climbs with the walkers.** The C3_02 Sandreaver sits on its floor (toughest walker x the rule). Raising the Medium walkers lifted it above Hard, so Hard needed a share of 6.85 to stay above Medium (`EveryStoredLevelBoss_GrowsWithTheDifficulty`). Read `lab.sh ladder` after every walker change.
- **Walkers lift the raids too, so hold the raids back by wave.** Hard on C3_02, C3_03 and C3_05 had its first raid at wave 6 or 7, and it became the killer once the walkers rose. Moving the Hard rung of `AirWaves` to wave 12 to 14 put the pressure back on the ground.
- **Every first raid gets a warning two waves before it** (`Dlg_C3_0X_Air`), which names the Flak Turret. Ground-only guns (Railgun, Shatter) are why C3_03 needs it said aloud. Avoid "two waves out" where Easy's first raid comes later.
- **The Roller King is bimodal.** At 8388 on Medium it rolled through to the base (112 to 152 s, lost). At 6866 it dies in about 34 s. A rolling boss cannot be stretched to 45 s by health alone; that needs a mechanic.
- **The C3_04 third road punishes spending everything.** The searched plans fall at waves 18 to 22. The scripted plan wins every bound with 1300 to 4000 coins left, because it saves for the third road. "Little money left" is not the right aim there.
- **Nest surprises are the cheapest way to make a one-road level press** (C3_02: Prowlers and Skitters at waves 11, 16, 19 and 24). Walkers passed half the road in 7 to 9 waves, and the base was hit, with no extra coins paid.
- **Now:**
  - walkers (E / M / H / P): C3_02 1.3 / 1.55 / 1.75 / 2.3 (scalar 3.6), C3_03 0.98 / 1.05 / 1.4 / 2.3, C3_04 1 / 1 / 1.2 / 2.15, C3_05 1 / 1.2 / 1.36 / 2.75;
  - last boss on Medium: 5796 / 14464 (raised on purpose) / 5831 / 6537 / 6866;
  - on Psycho: 10917 / 29907 / 18438 / 22088 / 22421.

### Northern Crown, second batch (C3-H3, levels C3_06 to C3_10, expected player, 2026-12-16)

C3-L2 built the levels (archive); C3-H3 brought them in and tuned them for the expected player (dev mode, ruling 284). Pass window: Easy wins x1.4 and loses by x2.0,
Medium x1.25 / x1.4, Hard x1.12 / x1.4, Psycho x1.0 / x1.25.

| Level | Walkers E / M / H / P | Last boss | Medium ladder |
| --- | --- | --- | --- |
| C3_06 Cairnfield | 1.43 / 1.43 / 1.6 / 3.3 | Floebreaker | 7116 |
| C3_07 Blue Crevasse | 1.95 / 2.55 / 3.3 / 4.8 | Sky Sovereign (LastBossRaisedOnPurpose) | 14876 |
| C3_08 Weaver's Hollow | 1.43 / 1.43 / 2.0 / 3.85 | Hoar Matron | 7396 |
| C3_09 Veinway | 0.8 / 1.4 / 1.1 / 3.3 | Core Wisp | 7951 |
| C3_10 Relay Nine | 1.8 / 2.24 / 2.28 / 3.0 | Storm Matriarch | 12130 |

- **Fresh searches and earlier plans disagree by two rungs on these maps.** On the same data a fresh search lost C3_06 Medium at x1.25, while the j0 plans
  found at x1.6 won it at x1.25, x1.4 and x1.6. Rule used: a cell's verdict is the best of a fresh search and every plan that ever won that cell
  (`pool.py <pool> <runs> <cells>`, then `feas.py ... reuse=<pool>:1.00 plans=16`). Note `feas.py` plays only 4 plans unless `plans=` is set.
- **Easy is capped at Medium's walkers** (Easy pays about half). On C3_06, C3_08 and C3_10 that leaves Easy winning x2.0 (one rung over). Accepted.
- **Psycho is noisy.** With paper seed 2, C3_06 won x1.25 (seed 1 lost it) and C3_09 lost x1.0 (seed 1 won it). The data stays until two seeds agree.
- **The Sky Sovereign (C3_07) sits on its floor.** It flies, so raising walkers lifts it. It decides Medium and lives 130 to 170 s on Hard and Psycho.
- **C3_09 Hard and Psycho have a cliff at waves 22-23.** It comes when the Crystal Warlord and the second road arrive together, and the base takes one
  hit of about 1000. The planner either answers it or loses there.
- **Every first flyer wave has a warning two waves ahead** (`Dlg_C3_06_Air` to `Dlg_C3_10_Air`; first raids are constants in LevelSpecs.North.06_10.cs).
  In 197 of 223 j1 runs the planner had a Flak Turret up by the first raid.
- **A map's air routes follow its fronts (ruling 302).** C3_07 has one road, so it writes no air vias. C3_10 splits its fronts, so it writes one route
  over each road's gates (north via (30,21), south via (15,3)). Without written vias C3_07's raids got shorter, and the level went one rung easier on Medium, Hard and Psycho.
- **Big packs break the lean.** A leaning wave deals whole packs, so a pack that is a large share of the wave (10 Shiverlings, or Shardbacks in 2s and 3s
  against 7 bodies) cannot land ~0.70 on the heavy front, and an extra Medium raid budget buys no extra pack. C3_10 uses pairs of Shiverlings and single
  Shardbacks. Check any split map's packs with the editor eval of the tests' own composition (`rC3H3/tools/leanbad.cs`, `raidchk.cs`), not with BalanceLab's `lean`
  (it missed C3_10 Hard wave 40).
- **Raising walkers lifts a floor-bound last boss.** Medium went over Hard on C3_07 and C3_10. Raise the Hard share to put Hard back on top.

### Landfall for the expected player, levels 1 to 7 (rC1A batch 1, 2026-12-16)

- **The first levels were not far too easy.** With the expected upgrades (none on C1_01, three on C1_02, six on C1_03)
  most cells sat in the window. Clearly soft: C1_04 Medium, Psycho on C1_02 and C1_04 to C1_07, Hard on C1_05/07.
- **Levels 1 to 6 have only the crowd.** They may not write a walker share (`RoundC2Tests`, one stored scalar) and
  levels 1 to 10 may not write a last-boss share (`RoundM4cTests`). So the lever per difficulty is
  `Crowd(from, to, d, d, share)`. C1_07 may write walkers, but its Roller King's floor follows them: Medium walkers
  stop at 1.13 (`RoundBTests`, Hard boss >= 1.1834 x Medium's) and Psycho at 1.5 (under C1_08's Pack Alpha).
- **The crowd is a weak lever, and on a short level it can backfire.** Extra bodies pay bounty and splash eats them.
  Health 1:1 moved the planner about twice as far as the same crowd. On C1_02 Psycho, crowd 1.55 to 2.8 made the
  planner's gates *safer* (x1.0 gate 1.0 at 2.8), so it went back to main. Measure a crowd; never assume it.
- **More bodies lengthen a wave.** Keep the crowd off the boss wave if its ground stream nears 60 s (Chrono field,
  `Round88aFeelTests`: C1_05 wave 17). Keep it off a Rush whose walk-in ratio leaves 2 +- 0.02 (`ALevelsScalar`:
  C1_06 wave 16). Use two crowd ranges around the wave.
- **Walkers change the Level asset too.** `_balanceTargetScale` = level scalar x walker share
  (`TheStoredScalars_AreTheLevelsScalarTimesItsShare`). A C1 re-import also rewrites other Level/Theme fields, so
  patch only that block into main's Level file (`rC1A\scripts\restore1.py`).
- **Now:** crowds C1_03 M 1.2; C1_04 M 1.6 / P 1.75; C1_05 M 2.3 / H 1.34 / P 2.1 (waves 1-16); C1_06 P 2.15 (not
  wave 16); C1_07 walkers 1.13 / 1.13 / 1.78 / 1.5 with crowd M 1.8 / P 1.8. At x1.0 the Psycho gates of C1_04 to
  C1_07 sit at 0 to 0.06. The planner still wins one rung over the window on several cells, at the edge.
- **Levels 9 to 14 are the far-too-easy part** (round 0, main data). Pooled factor (edge / window middle): C1_09
  M 1.33 / H 1.40 / P 1.0; C1_10 M 1.33 / H 2.12 / P 1.41; C1_11 M > 2.4 / H > 2.5 / P 2.19; C1_12 and C1_13
  M 2.01 / H 2.12 / P 1.41; C1_14 M 2.01 / H 2.12 / P 2.19. C1_08 Hard and Psycho are in the window; Medium loses
  x1.0 (the plans open with a Rocket and a Cannon, and gate 4 falls by wave 3).

### Northern Crown, third batch (C3-H4, levels C3_11 to C3_15, expected player, 2026-12-16)

C3-P3 designed the levels (specs and patches F5 Storm Flak, F6 three-door base, F7 Glazeback, F8 Overclock); C3-H4 brought them in and tuned them for
the expected player (dev mode). Same pass window as C3-H3. Verdict = best of pooled plans (every win of every earlier run) and a fresh search.

| Level | Walkers E / M / H / P | Crowd | Last boss | Ladder E / M / H / P |
| --- | --- | --- | --- | --- |
| C3_11 Gale Shelf | 1.25 / 1.65 / 2.0 / 2.9 | Psycho 1.2 | Sky Sovereign (flies) | 5107 / 12296 / 12632 / 27061 |
| C3_12 Flockfall Basin | 1.8 / 1.95 / 2.35 / 4.1 | - | Hive Queen | 5209 / 12538 / 12839 / 27476 |
| C3_13 Kiln Cracks | 1.5 / 1.6 / 1.4 / 2.7 | - | Kilnstrider | 5292 / 12762 / 13033 / 27853 |
| C3_14 Broken Ring | 2.15 / 2.8 / 3.5 / 4.2 | Medium 1.2, Hard 1.3 | Crystal Warlord | 5412 / 12934 / 13219 / 28283 |
| C3_15 Black Ice Narrows | 0.77 / 1.0 / 2.15 / 3.0 | - | Floebreaker | 5483 / 13160 / 13415 / 28660 |

- **Run the Unity validator before tuning.** P3's layout lab passed C3_15, but Unity's validator found the south road running under the base art past
  its doorstep (x41). Side-road junctions must also be two build rows apart on the main road's last leg. Fix it in LayoutLab (`cover`, `stretch`), then
  re-check the validator's silence rule (a Frostbat nest delay of 8 s left 16-17 s of silence after the small waves 17/18).
- **The ladder test covers Easy too.** Set all four last-boss shares at import time, above the previous level on every difficulty (C3_10 E 4990).
  Walker changes did not move the ladder on these levels.
- **A killed feas run writes no records file.** `feas.py` copies the clone's `feasibility_records.txt` only at a clean end. Copy it before you stop a run.
  Otherwise the next run deletes it. j0/j1 were rebuilt from the `.out` lines: "yes after N plans" means plan (N+1)/2, with `_script` when N is even.
- **Pooled plans beat a fresh search by one or two rungs, and the pool keeps growing.** C3_14 Medium won x1.4 with v2 pools and x1.6 with v5 pools
  on the same level. Judge the last data with the last pool, not with an old edge.
- **When an early cliff decides the edge, walkers do little.** C3_12 loses at waves 8-10 (first roost plus the first raid; the base takes hits while
  walkers are at 0.00 of the road). C3_14 loses at waves 11-21 (Roller burrow and stampedes). After the cliff, the base stays untouched. Raising C3_14 Medium walkers
  1.6 -> 2.35 moved nothing. Crowd 1.2 / 1.3 plus walkers 2.8 / 3.5 brought Hard into the window, and Medium still sits one rung over (x1.4 won, x1.6 lost).
- **Medium walkers above Hard's invert the level.** Medium has less money. At C3_12 Medium 2.3 against Hard 2.1, a fresh search lost Medium down to x0.8 while it won Hard at x1.4.
- **The fresh search fails on some maps with coins in hand.** C3_12 Easy lost x1.25 with 1241 coins unspent, so do not read that as the level being hard.
  The pooled plans win x1.4 there.
- **Psycho seed 2 is again one rung lower on 3 of 5 levels** (C3_11 on older data, C3_15 x1.0/1.12; C3_12 x0.9/1.0). The data stays on seed 1.
- **A two-front map's FrontGround must be its kill zones as built** (Round88mTests). P3 wrote 60/56 for C3_11, and the built map has 50/49. Read them with
  `rC3H4/tools/lean11.cs` (the test's KillZone), which also lists leaning waves with no ground threat.
- **An authored burrow can eat a whole wave.** With AuthoredShare 1 (the default), C3_11's 5-Siftjaw burrow at wave 10 took all of the Medium-to-Psycho budget,
  so a leaning wave had no walkers (Round88m "0.0 of 0.0"). Higher walker shares make this likelier (a Siftjaw costs more). Use AuthoredShare = AuthoredEscortShare (0.6).
- **Big packs broke the lean again (see C3-H3 above).** C3_11 Prowler packs of 5 (dealt 5/6/5/7/1) put 36.8 of 80.4 threat on the heavy road on Medium
  wave 20, and Shardback pairs left Hard wave 31 at 0.62 against a 0.70 share. Packs Prowler 2, Shiverling 4, Shardback 1 fixed it (as C3-H3 did on C3_10).
  Run tools/leanbad11.cs (kept in rC3H4) before the tests, not after. Smaller packs made C3_11 easier: Hard went x1.12 -> x1.25 won and Psycho
  x1.0 -> x1.25 won (pooled), so re-measure after a pack change. Psycho came back to x1.0 / x1.12 with Crowd 1.2 and walkers 2.7 -> 2.9.
- **A borrowed body brings its corrupted skin.** A catalog entry on another creature's export with a baked corrupted skin (Glazeback on Shardback) also
  gets an `<Id>_Corrupted` row. Build both (`BlenderArtBuilder.RebuildOnly(id, id + "_Corrupted")`), or CreatureArtTests fails.
- **Crowd above 1 on a long three-road level** (`Crowd(1, waves, Medium, Medium, 1.2f)`, C3_14) passed the validator and the lean tests. It brought Hard into the window together with
  the walkers, but it did not move Medium. rC1A found the crowd a weak lever on short levels.

### Northern Crown, fourth batch and the Frost Warden finale (rF9, levels C3_16 to C3_20, 2026-12-17)

rF9 built F9 (the Warden's lake raid, freeze ring, pace by health, march and kneel) and imported C3-P4's levels 16-20. It did not calibrate them.
The planner checks are fresh searches on Medium (`feas.py`, bs1 only).

- **Give the search more spots on three-road split maps.** With the default `spots=14`, the fresh search lost C3_16 down to x0.5, and C3_18 left 1743
  coins unspent while losing. With `spots=20`, C3_17 won x1.0, C3_16 won x0.8 and C3_18 won x0.8. Use spots=20 (or more) for every split three-road level.
- **On a split base a stray flyer is a leak, not a chip.** A flyer reaches a door without passing a gate, and one that lives hits the base again and
  again: 60-80 base hits a wave from two or three single Skyrays, which lost the base by itself. 16/18/19 now carry no sprinkle on Easy and Medium
  (`AirSprinkleFrom = 2`). The raids stay.
- **A pool boss comes up at the pool cell furthest from the pool's middle that lands on a road** (`ContinentBossBrain.TryExit`: distance from the middle
  minus 4 x road distance). On C3_20 that put the Warden one cell past the shore gate, and he walked to the door unopposed. `rF9/scripts/exitsim.py <map dump>`
  reproduces the choice from a LayoutLab map. Run it whenever a lake or a gate moves on a pool-boss level.
- **An armoured raider needs a smaller raid share.** At 0.15 of his bar with a 0.5 armour soak, no plan drove the Warden off. His shares are now the
  Matriarch's times what his armour lets through (0.06 E/M, 0.075 H/P). Even so, at x0.8 to x1.0 the raid (wave 30 to 34) still decides C3_20 in most plans.
  The walkers that follow him over the frozen shore gate do the base damage. Tune the raid first in the calibration round.
- **Validator traps in the P4 specs:** a Fire creature (Slagstrider) out of an Ice sinkhole, and a burrow surprise from a nest that opens later.
  LayoutLab does not catch them; the Unity validator does.
- **Look band:** with the default light the start shots of 17-20 were 49/49/44/34. The light needed 1.12 / 1.08 / 1.6 / 1.85
  (`ApplyThemeLooks`, themes only) to reach 52/52/50/44 (whole map 46/51/56/58).

### Northern Crown 16 to 20 on the pressure judge (rC3T, 2026-12-18)

rC3T calibrated C3_16-20 with HumanPlans (Average on Easy and Medium, Skilled on Hard and Psycho, expected player, x1.0) in the
worker lab (`RoundUPG2LabTests.Play`, about 45-90 s per unit, so a 20-cell table takes 15-30 minutes). Results: rC3T/REPORT.md.

- **The pressure judge fails most of continent 3 as built.** On the draft data it lost every Medium cell of 16, 17, 19 and 20.
  A reference run on C3_10 to C3_15 Medium (planner-calibrated in C3-H3/H4) lost 10, 11, 12, 13 and 14 as well, and only 15 won.
  The planner bands (won x1.25, lost x1.4) and this judge do not agree on continent 3. Re-judge 1-15 before continent 4.
- **Ice glass against the expected player's gun mix.** Glazeback (Ice family: blast at 0.25, armour that grows with the walker
  share) did 56-98 % of the base damage in lost Medium runs. Lowering the walkers to 0.6 did not save those runs. The troop
  weight did (`GlazeWeight` 1 on Hard and Psycho, `GlazeLightWeight` 0.4 on Easy and Medium), and so did a smaller nest surprise
  per difficulty (`Surprise(wave, min, max, ...)`). Move the composition first; the walker share is the wrong lever for one species.
- **Armour makes upgrade cliffs.** With every upgrade one step lower (lab player `expected-1`), C3_16 Medium went from base 93 %
  to lost at wave 25 (a Glazeback wall). On 17 and 18 the same step only moved the margin (base 59 to lost at 50/50, 88 to 34).
  Check one step down on every level with an armoured species.
- **A split base needs its first sky gun near where the flyers strike, not near any door.** Both flight routes end at the west
  door (21,13). HumanPlans keeps its first Rocket within `BaseSkyCells` of the nearest door cell (`SkySpotValue.BaseDistance`,
  HumanPlans.cs:818). On 16 and 20 that was (19,19), 6.3 cells from (21,13); on 19 it is (23,7), 2.8 cells from the third door and
  6.3 from (21,13). One Skyray then chipped the base from wave 11 to the end, and Pressure() never added a second sky gun because a
  route counts as held when any gun reaches any of its cells. `BaseSkyCells` 4.5 fixed 16 and 20; nothing in the style fixes 19.
  Fix the bot (measure from the routes' last cells) before reading split-base Hard and Medium cells.
- **The Warden's finale is a cliff, not a slope.** Below half his bar he marches to the door, where the expected player's guns do
  about 17 damage a second. He either dies to the lake guns before the march or breaks the base: Medium lost at 1.0, 0.5 and 0.35
  of his bar and won at 0.25 (he died in 20 s); Easy lost at 0.6 (434 health left) and won at 0.5 (25 s). Easy is now 0.5
  (`WardenEasyFinale`). Medium and Hard are left on the bar rule and flagged: a cut to 0.25 makes him a 20-second non-event.
- **One-seed outcomes flip on small changes.** C3_20 Hard lost at wave 14 with walkers 1.5 and reached wave 60 with 1.7;
  C3_17 Hard won with base 91 at 1.6 and lost at wave 23 at 1.75 (two seeds). Read two seeds before you move a share.
- **The money float says nothing about HumanPlans.** It spends what it has (0.00-0.03 of all money in hand in the last third on
  every cell, won or lost). Use the float on human logs and on the planner.
- **The gate band (3-10 waves below 0.69) does not fit continent 3.** Won cells sit at 16-49 such waves, and the accepted C3_15 has
  39. Gates in the north stay low once hit. Read the base, the walkers past half and the last boss instead.

### Landfall 8 to 20 on the pressure judge (rC1B, 2026-12-18)

rC1B calibrated C1_08-20 on all four difficulties with HumanPlans (Average on Easy and Medium, Skilled on Hard and Psycho,
expected player, x1.0) in the worker lab, using the walker share and the last-boss share only. Results: rC1B/REPORT.md.

- **The outcome moves with the plan, not with the seed.** Seeds 1 and 2 gave the same result on 17 of 19 cells. Even a 0.05
  step in a walker share changes what HumanPlans builds, and that flips the result: C1_13 Hard won with the base whole at 1.1
  and 1.15 but lost at wave 19-20 at 1.2 and 1.3. C1_09 Hard won with base 100 at 1.3 and lost at wave 22 at 1.38. C1_15 Psycho
  won with 99 at 2.3 and lost at wave 25 at 2.4. A second seed does not tell you whether a cell is on the edge. A neighbouring
  share does: measure x and x+0.05 before you call a cell right.
- **Lower walkers can lose a cell.** C1_19 Medium lost at wave 28 with walkers at 0.9 and won (base 30) at 1.0. Bodies that die
  sooner pay out earlier, so HumanPlans buys a different order. On this judge, health is not a monotonic lever.
- **Hard and Psycho need far more walker health than Medium for the expected player.** Their expected upgrades are about twice
  Medium's (C1_08: 18 / 33 / 53 points; C1_20: 43 / 76 / 103). Skilled won most Hard and Psycho cells on main with the base
  whole. Shares of 2 to 2.5 are normal here (Basalt, Steps, Lichen, Stair Hard).
- **The last-boss ladder is a chain, and the flags choose where it breaks.** Every walker raise lifts that level's boss floor
  (`BossYardstick`), and every later level on the same difficulty has to follow. Flagging C1_13 instead of C1_15 pushed the
  Psycho bosses of 16-19 up by 30-50 % (17 Psycho 1.94 to 2.92, 19 Psycho to 3.2). Put the flag on the level whose raise
  would otherwise climb furthest (here C1_15, Psycho 2.35). `ladfix.py` only raises shares, so start from main's values each
  time you move a flag.
- **The air artifacts are still in HumanPlans.** It buys one Rocket and keeps 150-300 coins while flyers chip the base:
  C1_11 Medium lost at its last wave with 173 coins unspent, C1_15 Easy lost at wave 21 with 290, C1_17 Hard lost at wave 15.
  C1_17 Medium lost at the flying Sky Sovereign (the last wave) on main as well as here. These cells are not read as "too hard".
- **One upgrade step down flips most Medium cells.** With every expected upgrade one level lower (lab player `um1`), Medium
  09, 11, 13, 14, 17, 19 and 20 were lost. With one level higher (`up1`), all of them were won. Only 10, 12, 15, 16 and 18 just
  moved the margin. The neighbouring level's upgrades (`udn` / `uup`) differ by 1 to 4 points and moved nothing. Landfall
  Medium therefore assumes the expected upgrades. A player one full step behind will lose, which is the "upgrades matter"
  rule, but the drop is steep.
- **Not met, not fixable with these levers:** C1_08 Easy and Medium (lost at wave 13-15 on main and on every share down to
  x0.6: the opening economy against the island causeway; start money and bounty are economy rules) and C1_14 Easy (lost at
  wave 14: the third road gets one Cannon).
- **The money float says nothing about HumanPlans here either.** The money in hand at each wave start, divided by the income
  so far, ended at 0.00-0.10 on every cell (0.23 on C1_15 Easy, the air artifact) and never rose in the last third.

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
| 11 Basalt Gate | lost at w24/24 to Skyrays, 173 coins unspent (sky artifact) | easy side (base 100 at 2.3; 2.42 lost w21) | right (lost w21/24) | rC1B |
| 12 Ironback Pass | right (7 gate-low waves, base 93, boss 99 s) | right (base 84) | right (lost w28/30) | rC1B |
| 13 Longshot Mesa | right (4 gate-low waves, base 75, boss 98 s) | easy side (base 100 at 1.15; 1.2 lost w20) | easy (base 100 at 1.8; 1.89 lost w19) | rC1B |
| 14 Hollow Strata | won, base 98, 5 waves with a walker past half | right (base 73) | early loss (w23/34 at 1.08; 1.06 won 99) | rC1B |
| 15 Lichen Terraces | won, base 72, no gate low | easy side (base 100 at 2.1; 2.25 lost w24) | right (lost w30/32) | rC1B |
| 16 Corroded Basin | won, base 88, no gate low (cliff: 1.0 loses) | right (base 73) | easy (base 98 at 1.12) | rC1B |
| 17 Ember Shelf | lost at w34/34 to the flying Sky Sovereign (main too) | lost w15 to flyers (sky artifact) | right (won, base 59) | rC1B |
| 18 Molten Stair | easy (base 99; more walkers lift its boss over 19's) | easy side (base 95) | early loss (w30/40) | rC1B |
| 19 Kestrel Drop | pressed (won, base 30, 33 gate-low waves) | lost at w50/50 to the Storm Matriarch (main too) | right (lost w50/50) | rC1B |
| 20 Drillhead Prime | right (7 gate-low waves, base 93, Gravemaw 90 s) | easy (base 100; walkers do not move it) | right (lost w60/60) | rC1B |
| C2_01 Ashfall Landing | his order wins (gate 0.59 with all stars, 0.88 as played); planner wins x1.4 (upper bound not met: his order falls at a tenth more) | won x1.12, lost x1.4 | won x1.0, lost x1.25 | rUPG2 (expected upgrades) |
| C2_02 Pumice Flats | his order wins (gate 0.24, boss 89 s); planner wins x1.25, x1.4 with a gate at 0 | won x1.12, lost x1.4 | won x1.0, lost x1.25 | rUPG2 (expected upgrades) |
| C2_03 Glassdune Pass | feasible to x1.25, lost x1.4 | feasible to x1.25, lost x1.6 | feasible to x1.4 (top rung, flag) | C2-B (planner) |
| C2_04 Cinderwall | feasible to x1.8 (top rung, flag) | feasible to x1.6 (top rung, flag) | feasible to x1.4 (top rung, flag) | C2-B (planner) |
| C2_05 Smoke Causeway | feasible to x1.8 (top rung, flag) | feasible to x1.6 (top rung, flag) | feasible to x1.12, lost x1.4 | C2-B (planner) |
| C2_06 Kiln Run | feasible to x1.8 (top rung, flag) | feasible to x1.6 (top rung, flag) | feasible to x1.4 (top rung, flag) | C2-B (planner) |
| C2_07 Hearthbreak | his order wins pressed (gates down from w12, base 382 at its lowest, boss 58 s); planner near the edge (lost x1.25 with one plan set, won x1.4 with another) | won x1.12, lost x1.4 | won x1.0, lost x1.25 | rUPG2 (expected upgrades) |
| C2_08 Shifting Sea | feasible to x1.8 (top rung, flag) | feasible to x1.6 (top rung, flag) | feasible to x1.4 (top rung, flag) | C2-B (planner) |
| C2_09 Sinkhole Basin | feasible to x1.4, lost x1.8 | feasible to x1.25, lost x1.6 | feasible to x1.4 (top rung, flag) | T9 (planner, harder sky and boss) |
| C2_10 Ashen Crossroads | feasible to x1.4, lost x1.8 | feasible to x1.6 (top rung, flag) | feasible to x1.4 (top rung, flag) | C2-B (planner) |
| C2_11 Quota Ridge | feasible to x1.8 (top rung, flag) | feasible to x1.6 (top rung, flag) | feasible to x1.4 (top rung, flag) | C2-B (planner) |
| C2_12 Furnace Wells | feasible to x1.4, lost x1.8 | feasible to x1.6 (top rung, flag) | feasible to x1.4 (top rung, flag) | C2-B (planner) |
| C2_13 Dune Sea | feasible to x1.8 (top rung, flag) | feasible to x1.6 (top rung, flag) | feasible to x1.4 (top rung, flag) | C2-B (planner) |
| C2_14 Twin Calderas | feasible to x1.8 (top rung, flag) | feasible to x1.6 (top rung, flag) | feasible to x1.4 (top rung, flag) | C2-B (planner) |
| C2_15 Obsidian Steps | feasible to x1.4, lost x1.8 | feasible to x1.6 (top rung, flag) | feasible to x1.12, lost x1.4 | C2-B (planner) |
| C2_16 Ash Ring | feasible to x1.8 (top rung, flag) | feasible to x1.6 (top rung, flag) | feasible to x1.4 (top rung, flag) | C2-B (planner) |
| C2_17 Ember Delta | feasible to x1.8 (top rung, flag) | feasible to x1.6 (top rung, flag) | feasible to x1.4 (top rung, flag) | C2-B (planner) |
| C2_18 Smelter's Hollow | feasible to x1.8 (top rung, flag) | feasible to x1.6 (top rung, flag) | feasible to x1.4 (top rung, flag) | C2-B (planner) |
| C2_19 Black Glass Mesa | feasible to x1.8 (top rung, flag) | feasible to x1.6 (top rung, flag) | feasible to x1.4 (top rung, flag) | C2-B (planner) |
| C2_20 Matriarch's Caldera | won x1.25, lost x1.4 (battery plans, expected upgrades) | won x1.12, lost x1.4 | won x1.0, lost x1.25 | rUPG2 (battery plans) |
| C3_01 Rimefall Landing | won x1.25, lost x1.4 (boss 42 s) | won x1.25, lost x1.4 | feasible to x1, lost x1.12 | C3-H1; Medium and Hard boss raised in C3-H2 (planner; Easy to x1.6, lost x1.8) |
| C3_02 Hoarfrost Gullies | won x1.25, lost x1.4 (boss 186 s) | won x1.12, lost x1.25 | won x1.0, lost x1.25 | C3-H2 (planner; Easy 1.8 / 2.0) |
| C3_03 Glasswater | won x1.25, lost x1.4 (boss 130 s) | won x1.25, lost x1.4 | won x1.0 and x1.25 (upper bound not met, noise) | C3-H2 (planner; Easy 1.6 / 1.8) |
| C3_04 Howling Flats | won x1.25, lost x1.4 (scripted plan, 1.7k coins left) | won x1.12, lost x1.25 | won x1.0; x1.25 won 1 of 2 seeds | C3-H2 (planner; Easy 1.6 / 1.8) |
| C3_05 Splitfang Col | won x1.25, lost x1.4 (boss 34 s) | won x1.25, lost x1.4 | won x1.0, lost x1.25 (2 seeds) | C3-H2 (planner; Easy 1.6 / 1.8) |
| C3_06 Cairnfield | won x1.25, lost x1.4 (boss 90 s) | won x1.25, lost x1.4 | won x1.12, lost x1.25 | C3-H3 (planner, expected upgrades; Easy 2.0 / 2.5) |
| C3_07 Blue Crevasse | won x1.25, lost x1.4 (Sky Sovereign 128 s) | won x1.12, lost x1.25 | won x1.12, lost x1.25 | C3-H3 (planner; Easy 1.8 / 2.0) |
| C3_08 Weaver's Hollow | won x1.25, lost x1.4 (boss 58 s) | won x1.25, lost x1.4 | won x1.12, lost x1.25 | C3-H3 (planner; Easy 2.0 / 2.5) |
| C3_09 Veinway | won x1.25, lost x1.4 (boss 50 s) | won x1.25, lost x1.4 | won x1.0, lost x1.12 (seed 2 lost x1.0) | C3-H3 (planner; Easy 1.4 / 1.6) |
| C3_10 Relay Nine | won x1.25, lost x1.4 (boss 114 s) | won x1.25, lost x1.4 | won x1.12, lost x1.25 | C3-H3 (planner; Easy 1.6 / 1.8) |
| C3_11 Gale Shelf | won x1.25, lost x1.4 (Sky Sovereign 96 s) | won x1.25, lost x1.4 | won x1.0, lost x1.12 | C3-H4 (planner, expected upgrades; Easy 1.8 / 2.0; fresh search far weaker: Medium and Hard 0.9 / 1.0) |
| C3_12 Flockfall Basin | won x1.25, lost x1.4 (Hive Queen 84 s) | won x1.25, lost x1.4 | won x1.12, lost x1.25 (seed 2 x0.9 / x1.0) | C3-H4 (planner; Easy 1.4 / 1.6) |
| C3_13 Kiln Cracks | won x1.25, lost x1.4 (Kilnstrider 96 s) | won x1.12, lost x1.25 | won x1.0, lost x1.12 (seed 2 the same) | C3-H4 (planner; Easy 1.6 / 1.8) |
| C3_14 Broken Ring | won x1.4, lost x1.6 (one rung easy; base untouched after wave 21) | won x1.25, lost x1.4 | won x1.12, lost x1.25 (seed 2 the same) | C3-H4 (planner; Easy 1.8 / 2.0) |
| C3_15 Black Ice Narrows | won x1.25, lost x1.4 (Floebreaker 96 s) | won x1.12, lost x1.25 | won x1.12, lost x1.25 (seed 2 x1.0 / x1.12) | C3-H4 (planner; Easy 1.6 / 1.8) |
| C3_16 Meltwater Locks | won, base 91-93 % (2 seeds; one upgrade step lower loses at w25) | won, base 72-81 % | won by a hair (base 19-22 %) | rC3T (pressure judge, sky gun in reach of the strike door; the pure judge loses Medium to a lone Skyray) |
| C3_17 Long Night | won, base 50-59 % | won, base 65-91 % (lost w23 at walkers 1.75) | won 78 % / lost 50/50 (2 seeds) | rC3T (pressure judge) |
| C3_18 Crown Stair | won, base 88-94 % | won, base 31-65 % | won, base 25-40 % | rC3T (pressure judge) |
| C3_19 Three Gates | lost at the last wave (base 60 % before the Hive Queen's wave, 2 seeds) | lost w44 to one Skyray (the bot's first sky gun is out of reach: a bot defect) | won, base 22-39 % | rC3T (pressure judge; Easy won 28 %) |
| C3_20 Warden's Lake | lost at the finale (the Warden marches to the door; won at 0.25 of his bar) | lost at the finale | lost late (60/60; one seed w33 at his raid) | rC3T (pressure judge; Easy won 99 % with his Easy bar at 0.5) |
