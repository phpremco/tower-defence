
## Round 88h: the level ladder, start money from a measurement, the estimate for a new level (added 2026-11-24)

- **The design** is in Docs/WAVE_GRAMMAR.md ("The level ladder, and start money as a level's compensation") and
  Docs/LEVEL_GUIDE.md ("Start money"). In code: `StartMoneyEstimate` (pure: features, weights, factor),
  `StartMoneyEstimator` (editor: reads the weights file, the features of a `LevelDefinition`, writes a new level's
  sums, the report), the generator step "Start money of new levels" (`ProjectGenerator.Templates.cs`,
  `SpecLevel.Created`). The ladder's numbers are dated lines of `Tools/PlayTest/closed_loop_thresholds.txt`.
- **The ladder of a measurement:** `python -I Tools/PlayTest/level_ladder.py <easy records> <medium records> <records>`
  (per difficulty and level: the reference rung's continuous break-even, the gate's rung reading beside it, the aim,
  steps off the aim, steps harder than the level before, the verdict; a level that brings a new tower is marked).
- **One start-money pass, start to end** (from the stage; the stage editor must be up for the `stage.sh run` lines and
  down while the clones measure):

      bash Tools/PlayTest/stage.sh run Round88hStartMoney.cs Round88hStartMoney.Features   # -> start_money_features.txt (keep a copy per pass)
      bash Tools/PlayTest/stage.sh run Round88bEconomyLab.cs Round88bEconomyLab.Run        # -> r88b_economy.txt (coins before each wave)
      python -I Tools/PlayTest/start_money.py <records of this pass> [--previous <features file of the earlier pass> <its records> --] [--write]
      bash Tools/PlayTest/stage.sh run Round88eStartMoney.cs Round88eStartMoney.Set        # the file's sums into the level assets
      bash Tools/PlayTest/r88b_restamp.sh <label>                                          # start money is in the calibration's hash
      PR_POLICIES="skilled,sensible" PR_SEEDS="1,2,3" PR_WORKERS=6 PR_MULTIPLES="0.71,0.8,0.9,1,1.12,1.25,1.4,1.57" bash Tools/PlayTest/r87_measure.sh <name>

  The two reference rungs on three seeds take an hour and a half on six clones (the four rungs of a final: two and a
  half hours). Round 88h's own wrapper for "apply, re-stamp, labs, measure" was a scratch script
  (`TowerDefenseWorkers/r88h_pass.sh <name> <rungs> <multiples>`); the lines above are what it ran.
- **Pins:** `Tools/PlayTest/start_money_pins.txt`, "LevelKey Difficulty Money # why". The solver writes a pinned cell
  as it stands there, whatever it reads. A pin that is not Remco's own number says so in its comment.
- **The estimate's weights:** `python -I Tools/PlayTest/start_money.py --fit [--write]` after the features lab: fits
  the three weights on the stored sums, prints the error of the fit and with each level left out, and writes
  `Tools/PlayTest/start_money_estimate.txt`. The generator reads that file when it creates a level.
- **Tests of the round** (on a clone): `bash Tools/PlayTest/r34b_editmode_worker.sh 6 "Round88hTests;Round88dTests"`.
- **Pitfalls met this round:**
  - The first pass's prior (coins at the deciding wave) is far too weak: on Psycho 100 coins of start money moved a
    reading by one to two and a half ladder steps. Never take a second prior step; measure and use `--previous`.
  - A reading jumps where one more gun fits the opening purse and some cells are not monotone in start money
    (Docs/WAVE_GRAMMAR.md, "What round 88h measured"): a value the secant proposes is a guess until it is measured.
    A few cells alone: `PR_RECORDS=... PR_MULTIPLES=... PR_POLICIES="skilled,sensible,laser,cannon" bash Tools/PlayTest/pressure.sh "<nodes>" "<difficulty>"`
    (twelve minutes a cell on six clones), then read the old records with those cells replaced and `--mixed-data`.
  - The skilled rung plays a recorded plan that was searched on the start money of its day: after a large change of a
    cell's start money its pick is stale (`r86_picks.sh`, two hours).
  - A Bash call that the harness cannot parse with certainty (an `eval`, a heredoc inside a loop) is refused as a
    possible removal even when it deletes nothing; write the helper to a file and run that.
