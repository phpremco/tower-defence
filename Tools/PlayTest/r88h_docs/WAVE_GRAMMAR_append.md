
## The level ladder, and start money as a level's compensation (round 88h, 2026-11-24)

Remco, 2026-11-23: "Deviations may just be the level design, and then we compensate with start money. That keeps it
simple and in balance. Make the level builder and the bot take this into account too. [...] Make sure it's somewhat
logical: it's not logical if level 3 is very hard and then 4 and 5 are easy in comparison, unless in level 3 you get
something, like a new weapon."

**1. The measure.** A level's difficulty on a difficulty setting is the break-even of the cell's reference rung on
the ladder of health multiples, the closed loop's own number (above, "How to balance a new level"): Easy the weaker
of the sensible and the skilled rung, Medium and Hard the sensible rung, Psycho the skilled rung. A LOWER break-even
is a HARDER level. The acceptance gate reads it in whole rungs (the geometric middle of the last multiple two of
three seeds hold and the first they lose). The ladder needs a finer number, because one rung is the whole width of a
gentle step: `level_ladder.py` reads the same runs as the mean of the break-even's distribution over all seeds and
multiples (Spearman-Karber on the logarithm, the win shares made monotone first). Three seeds on six multiples
resolve about a third of a rung. A rung that loses more than half its seeds on the lowest multiple, or holds more
than half on the highest, gives a bound, not a reading.

**2. The ladder rule** (numbers: dated lines of `Tools/PlayTest/closed_loop_thresholds.txt`, written before the
round's first measurement; they add to the frozen gates, they change none):

- Per difficulty, every level of a continent aims at the difficulty's frozen target, tilted over the continent by
  `ladder_tilt_steps` (1): the first level half a ladder step softer than the target, the last half a step harder,
  evenly in between. Every aim therefore lies inside the accepted band (one step either side of the target).
- A level reads at most `ladder_slack_steps` (0.5, the resolution of a three-seed reading) SOFTER than the level
  before it, and at most `ladder_step_most` (1) HARDER: at or a little above the level before, in gentle steps.
- **The exception is a new tower.** A level that brings a new tower into play (the level before it rewards one:
  `LevelDefinition.Reward.NewTower`, what the `UnlockTable` hands out) may stand `ladder_unlock_steps` (1) more above
  the level before it: the new gun is the reason for the step and the answer to it. A level that stands on that
  allowance is not the yardstick for the next level; the level before it is. On the first continent that is Glass
  Meadows (the Laser) and Shard Ridge (the Flak, and with it the first air raids). Drones, a hero perk and gadgets
  do not count: they arrive on every level and none of them is the answer to a wave.
- The ladder is a report per difficulty (`python -I Tools/PlayTest/level_ladder.py <records>`), read beside the
  acceptance gate. A cell must still be accepted by the frozen gate; the ladder orders the cells inside the band.

**3. Start money is the lever for what the level adds.** The waves are a formula and one scalar per level; what a
map and a script add or take (a short second road, a fork, raids in a row, a boss wall) is not in the formula and
shows as a cell off its aim. That gap is closed with the cell's own start money (`LevelDefinition._startMoney`, round
88e), not with a shared ratio and not with a wave: `StartMoneyRule.For` is the one sum the bootstrapper, the bots and
the balance model's level facts read, so the model starts every level on the wallet's coins
(`Round88dTests.TheBalanceModel_StartsEveryLevelWithTheWalletsCoins`).

The solver step (`python -I Tools/PlayTest/start_money.py <records> [--previous ...] [--write]`), with B the cell's
continuous break-even and T its aim on the ladder:

- **First pass, a prior.** A defence holds health in proportion to the coins spent when the deciding wave walks in,
  so with C the coins received before the wave where most of the reference rung's lost runs end:
  `new start = start + C x (T / B - 1)`, at most two ladder steps a pass.
- **From the second pass on, the secant.** The prior turned out two to six times too weak in round 88h: coins at the
  start buy the guns that hold the early waves and bosses, so 100 coins at the start are worth far more than 100
  coins of a level's total (Landing Site Psycho: 100 coins less moved the skilled rung 2.5 steps). With an earlier
  pass (`--previous <its features file> <its records> --`) the new sum is where the line through the two measured
  passes (start money, steps off the aim) crosses the aim, at most the passes' own distance beyond them.
- A cell within `start_money_deadband_steps` (0.35) of its aim is left alone. The sum stays within
  `start_money_least` .. `start_money_most` (0.6 to 1.6) of the shared rule's sum and is written in tens; a cell on a
  bound is reported ("look at the map or the script": the purse is not the question any more).
- **Pins** (`Tools/PlayTest/start_money_pins.txt`, "LevelKey Difficulty Money # why") are never moved: Remco's own
  numbers and the cells he played and called right. His playtests outrank the bots, so a pinned cell may read off
  its aim; the report says so. A pin that is the curator's choice and not Remco's number says so in its comment.
- `--write` puts the sums in `Tools/PlayTest/r88e_start_money_arg.txt`, `Round88eStartMoney.Set` writes them to the
  level assets (safe to run again), the calibration is re-stamped (start money is in its input hash; no wave moves)
  and the cells are measured again. `Round88hTests` holds the assets to the file and the file to the pins.

**4. A new level starts on an estimate.** `StartMoneyEstimate` (pure) multiplies the shared rule's sum by a factor
read from three features of the map and the script: how much shorter the shortest ground road is than the main road,
how far down that short road its first gate stands, and the share of the difficulty's waves that are air raids. The
weights are fitted on the measured levels (`start_money.py --fit --write` ->
`Tools/PlayTest/start_money_estimate.txt`). The generator writes the estimate into a level asset it CREATES (step
"Start money of new levels", `StartMoneyEstimator.WriteMissing`); a level that exists keeps what it has. The estimate
is a starting point for the closed loop, not a replacement for it.

**5. What round 88h measured (read this before trusting the lever).**

- **The lever is strong and it is not smooth.** The bots are deterministic and a gun costs 50 to 130 coins, so a
  reading moves in jumps where one more gun fits the opening purse. Fault Line Psycho: x0.78 at 540 and at 670, x0.98
  at 720, x1.27 at 780, x1.32 at 900. Quartz Flats Easy: x1.32 at 130, x2.09 at 150 and at 224 (150 is the third Gun
  Turret). Some cells are not even monotone: Fault Line Easy reads x1.93 at 208, x1.48 at 130 and loses its whole
  ladder at 160; Glass Meadows Psycho reads x0.88 at 660, holds its whole ladder at 730 and reads x1.28 at 910 (the
  skilled rung plays a plan recorded on another purse). So: never keep a value that was not measured, and expect a
  resolution of about one gun.
- **The sign of the map features came out the other way round.** The fork levels and the raid-heavy cells needed LESS
  start money than the shared rule gives, not more (fitted weights: short road -0.62, its gate run +1.14, raid share
  -1.21 on the logarithm of the factor): the shared rule's sky-gun money and Psycho's threefold purse over-pay them,
  and their level scalars already carry the map. The estimate predicts the measured sums to 17 % on average (19 %
  with the level left out, worst cell 69 %); the shared rule alone is off by 28 %.
- **Start money cannot repair a level whose difficulties all read soft or all read tough** (that is the level's
  scalar, the closed loop's lever) nor a cell where every lost run falls to the last boss for a bot without Cannons
  (Landing Site on Medium and Hard). Cells left on the floor of the range in round 88h: Glass Meadows Hard, Shard
  Ridge Medium, Quartz Flats Hard, Crysium Vein Medium and Psycho.
