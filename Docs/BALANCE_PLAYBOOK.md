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
| C2_01 Ashfall Landing | step easy (breaks even x1.48; lost only at x1.57, on the boss wave) | too easy for the bot (base whole at x1.25, walkers 1.7) | right (lost w19/24) | C2-L1, seed 1 |
| C2_02 Pumice Flats | right (x1.32) | step easy (x1.18) | right (lost w19/26) | C2-L1, seed 1 |
| C2_03 Glassdune Pass | right (x1.32 on seeds 1 and 2, x1.18 on seed 3; 800/800 at x1 on all three) | too easy for the bot (856/1000 at x1.25) | not replayed (C2-L1: too easy, sensible won, 1138/1200) | Medium, Hard FB1; Psycho C2-L1 |
| C2_04 Cinderwall | too easy for the bot (710/800 at x1.57) | right (x1.06) | right (lost w21/30) | C2-L1, seed 1 |
| C2_05 Smoke Causeway | right (x1.32; base 243 to 693 of 900, the Sky Sovereign leaks) | right, noisy (594/1000 at x1, lost x1.12, won x1.25) | soft (sensible won, 730/1200) | C2-L1, seed 1 |
| C2_06 Kiln Run | right (x1.32; whole base to x1.25, then lost on the boss wave) | right (x1.06; 1000/1000 at x1) | not measured | C2-L2, seed 1 |
| C2_07 Hearthbreak | right (x1.32; 755/900 at x1.25) | right, noisy cliff (won x0.8 and x1, lost x0.9 w15: the lava road's swarm) | not measured | C2-L2, seed 1 |
| C2_08 Shifting Sea | right (x1.32; 410/900 at x1.25) | right (x1.06; 1000/1000 at x1) | not measured | C2-L2, seed 1 |
| C2_09 Sinkhole Basin | step easy (x1.48; 745/900 at x1.4, lost x1.57 w32) | right (x0.95; 960/1000 at x0.9, lost x1 w32) | not measured | C2-L2, seed 1 |
| C2_10 Ashen Crossroads | right (x1.32; 820/900 at x1.25) | right, noisy (418/1100 at x0.9, lost x1 w29, won x1.12 with 84) | not measured | C2-L2, seed 1 |
| C2_11 Quota Ridge | a step easy (x1.18; base whole until the last boss) | right, noisy (won x0.9, lost x1 and x1.12 on w34, won x1.25) | not measured | C2-L3, seed 1 |
| C2_12 Furnace Wells | right (x1.32) | right, noisy (won x1, lost x1.12 w17, won x1.4) | not measured | C2-L3, seed 1 |
| C2_13 Dune Sea | right (x1.32) | right (x0.95, lost x1 w34) | not measured | C2-L3, seed 1 |
| C2_14 Twin Calderas | right (x1.32) | right (x1.06) | not measured | C2-L3, seed 1 |
| C2_15 Obsidian Steps | right (x1.32) | right (x1.06) | not measured | C2-L3, seed 1 |
| C2_16 Ash Ring | right (x1.32) | right (x0.95; lost x1 on the boss wave) | not measured | C2-L4, seed 1 |
| C2_17 Ember Delta | **too hard (x0.95; lost w40 to w45 at x1)**, scalar at its floor | right (x0.95) | not measured | C2-L4, seed 1 |
| C2_18 Smelter's Hollow | right (x1.32) | right (x0.95) | not measured | C2-L4, seed 1 |
| C2_19 Black Glass Mesa | right (x1.32; Crystal Warlord) | right (x1.06) | not measured | C2-L4, seed 1 |
| C2_20 Matriarch's Caldera | a step hard (x1.18; won x1.12 with 657/900, lost x1.25 w39), closed loop accepts x1.18; raid driven off at road 0.50 | right (x1.06; raid driven off only at the base on x1, lost x1.12 on it) | not measured | C2-L5, seed 1 |
