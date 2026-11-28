
## Start money and the level ladder (round 88h)

- A level's start money per difficulty is the shared rule's sum (`StartMoneyRule.Shared`: the level's starting money
  times the difficulty's multiplier, plus the sky gun on Hard and Psycho when the level has air raids) unless the
  level sets its own (`LevelDefinition._startMoney`). The level's own sum is the lever for what its map and script
  add or take; shared ratios and waves are not touched for one level (Docs/WAVE_GRAMMAR.md, "The level ladder").
- **A new level:** the generator writes an estimate from the map (shortest ground road against the main road, how far
  down that road its first gate stands) and the script (share of air raids) into a level asset it creates
  (`StartMoneyEstimator`, weights in `Tools/PlayTest/start_money_estimate.txt`). Then measure it and let
  `Tools/PlayTest/start_money.py` set the sums against the ladder; never keep a sum that was not measured.
- **The ladder:** per difficulty a level reads at or a little above the level before it (at most one ladder step
  harder, at most half a step softer); a level that brings a new tower may stand one step more. Check with
  `python -I Tools/PlayTest/level_ladder.py <records>`.
- A level whose own sum would leave 0.6 to 1.6 of the shared rule's sum has a map or script question (or a level
  scalar that is off), not a purse question.
- Checklist item 5: the level's cells read within a step of their targets and the ladder holds against the level
  before it, or the report says where not and why.
