<!-- Round 88m: for Docs/LEVEL_GUIDE.md, "Forward defence and defence in depth". -->

## Round 88m additions

- **A map of fronts states the ground of each front** (`WaveScriptSpec.FrontGround`, build cells within four of
  each gate group, first road first). The waves lean on one front at a time (`WaveGrammarRules.FrontLean`); the
  front with less ground takes the lean times the ratio of the grounds. Re-count after every relayout
  (`r88l_numbers.cs`); `Round88mTests` fails when the numbers drift more than two cells from the level.
- **Closed ground is rough by itself** (`VisualTheme.ClosedRubble`, `ClosedRubbleScale`, `ClosedShards`): low rock
  and splinters on every cleared cell, off the half of a cell that faces a road or build ground. Keep the scale low
  (the tallest piece under a creature's height); the second-line plates stay bare and are the brightest ground.
- **Flight routes (step 3 of round 88m, NOT BUILT; the rule as approved):** a flight route crosses a gate group's
  kill zone, and no single build cell covers both air routes before the base ring. Raids take turns leaning on one
  route, and a leaning raid rides a normal (not thin) ground wave on the matching front. As the critic measured it,
  Shard Ridge fails the rule: both routes end over the second-line block (33..35, 7..9), so two or three Rockets
  there catch every raid. This round did not re-measure it; Fault Line and Crysium Vein were not measured at all.
