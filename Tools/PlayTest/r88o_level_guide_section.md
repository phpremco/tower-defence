<!-- Round 88o: for Docs/LEVEL_GUIDE.md, "Forward defence and defence in depth" (after r88n_level_guide_section.md). -->

## Round 88o additions

- **A creature that hurts guns stops to do it** (`EnemyDefinition.GunStrikes`, `StrikeRest`). A flyer has its blows for
  its whole flight (round 88n); a walker has them per stop and walks on for its rest (5 s for the plated walkers, 4 s
  for a walking boss) before it may brace again. For the layout of a level this means:
  - a gun within the walker's reach of the road (a Cragback's slam 3.2 cells, a Shardback's or Stinger's sting 4, a
    Bulwark 1.6) slows that walker under the guns: each stop is one attack interval it stands still. A kill zone with
    its guns close to the road holds plated walkers longer than one that shoots from the second row;
  - the gun it stops at is the nearest one in reach, so the front gun of a kill zone takes the blows; a pack of six
    takes 18 (Cragback) to 72 (Shardback) health off a gun a cell beside the road when nothing shoots back, where it
    took 63 to 168 before.
- **A leaning raid's ground is a share of a full wave per difficulty** (`WaveGrammarRules.RaidGround` 1 / 0.7 / 0.75 /
  1). A level whose raids come late (Fault Line: wave 15 of 16) no longer has its heaviest ground wave under its last
  raid on Medium.
- **Start money is the level's own lever for one difficulty.** The level scalar (`wave_tuning.txt`) moves all four
  difficulties; when Medium is right and Hard or Psycho read easy, move that cell's start money
  (`r88e_start_money_arg.txt`, `Round88eStartMoney.Set`) and write the pin with its date and whose number it is
  (`start_money_pins.txt`).
