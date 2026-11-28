<!-- Round 88s: for Docs/LEVEL_GUIDE.md, "Forward defence and defence in depth" (after r88o_level_guide_section.md)
     and "Tuning such a level". The agent may not write Docs/. -->

## Round 88s additions

- **Which levels are built for forward defence.** Glass Meadows, Shard Ridge, Fault Line, Quartz Flats and Crysium
  Vein (round 88l). **Landing Site is not**: its gates stand at 13 %, 87 % and 93 % of the road, so two of the three
  are the last thing before the base and a breach there is the base at once (a Hard trace: the base went from 700
  to 62 in ten seconds, bitten by 26 Cragbacks and 52 Skitters, with the boss still halfway down the road). It was
  tuned as it stands this round; a forward gate group and a second line would give it the same "a breach hurts but
  leaves a chance" as the other five. Remco's call.
- **The sensible bot's break-even is the yardstick that carries from one level to the next.** Play the sensible rung
  at x0.8 / 0.9 / 1 (/ 1.12) of the creatures' health and read where it stops winning two seeds of three. Shard
  Ridge, the level Remco judged: Medium holds every multiple ("felt right"), Hard breaks between x0.9 and x1 ("JUST a
  tiny bit too easy" at that reading, with the skilled bot winning at about 90 % base). A level whose sensible bot
  wins Hard at x1 is softer than Shard Ridge; one whose sensible bot loses Medium at x1 is harder.
- **The searched strategies are not a reference on a one-road map.** On Landing Site and Glass Meadows they lose
  Medium in the boss wave where the sensible bot wins it with the base whole. Read those two levels on the sensible
  rung; read the maps of fronts on both.
- **A one-road level is all or nothing.** On Glass Meadows every won run kept the whole base and every lost run fell
  in the last (boss) wave, on every difficulty. "Base under 85 % on a win" cannot be met there by tuning numbers;
  it is a property of four gates on one road with a closed approach. A lost seed among won ones is the tension such
  a level can show to a bot.
- **Start money is a cliff on Hard and Psycho, measure both sides.** Fault Line Hard (walkers 0.73): 400 no run won
  (0 of 21), 440 the sensible bot won two of three and a strategy won whole, 420 lands between. Glass Meadows Psycho:
  660 nothing (round 88l), 700 to 800 whole. Move twenty at a time and play both neighbours.
- **A new plan search can lose a cell's winner.** The search numbers its plans from 1 and drops the old ones; the new
  set is not always better as played (Landing Site Psycho: the old plan won every seed whole, none of the new five
  won one). Keep the proven plan beside the new ones: `bash Tools/PlayTest/r88s_keep_plan.sh <old plans folder>
  Level_C1_03_2_strategy4` copies it in as `strategy14`. The picks batch then chooses between old and new.
- **Start money does not move a boss-wave loss on Landing Site.** Hard at 230 instead of 200: the sensible bot lost
  every seed at x0.85 and x0.9 as well (at 200 it won two of three at x0.8). The level's last wave decides it; the
  levers there are the boss rules (`BossDifficulty`, `PlatedHealth`), which are every level's.
- **A level that is soft on Medium, Hard and Psycho alike wants its scalar, not three start sums.** Quartz Flats
  0.82 -> 0.93 and Glass Meadows 0.88 -> 0.95 (`wave_tuning.txt`); then the one cell that still stands out gets its
  start money. Quartz Flats' sensible bot lost Medium's last wave from 0.96 up: the scalar's ceiling is where
  Medium's sensible bot stops winning every seed.
