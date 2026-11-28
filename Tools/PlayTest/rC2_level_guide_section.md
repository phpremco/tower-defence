<!-- S5 round C2: this text belongs in Docs/LEVEL_GUIDE.md, after "Terraces and the family table (S5 round C)". The agent may not write Docs/. -->

## A level's walkers per difficulty and long levels (S5 round C2)

### `WalkerShare`: when Hard plays lighter than Medium

- The shared formula gives Hard softer walkers than Medium that pay more (0.57 to 0.67 of Medium's health per kill
  coin on every level). Hard is harder through the gates (structure damage, gun wear) and its second boss. **A map on
  which the defence stands before the first gate and kills everything there has no Hard**: check a new one-road map
  with the health ladder of the sensible bot on all four difficulties before tuning anything
  (`bash Tools/PlayTest/r88s_batch.sh <name> "C1_NN" "0 1 2 3" "1,1.25,1.5,1.75,2,2.5" "sensible"`); the multiple a cell
  flips at must fall from Medium to Hard.
- The level's own answer is `WaveScriptSpec.WalkerShare = new[] { 1f, 1f, hard, psycho }` in its spec: the level's
  scalar per difficulty. `DifficultyScale` stays frozen and no other level moves (a level without a share stores one
  scalar as before). Bosses are not moved by it.
- **Walkers alone may not move a cell**: on Thousand Steps Hard x2 and x2.3 changed nothing. If the second boss dies
  before the first gate, raise it too (`EarlyBossShare` above one); that was the lever with the bite.
- Order of work that held: the level's scalar for Medium, then Hard (walkers, then the early boss), then Psycho
  (the same, then start money). After a spec change: `rA_compile.sh`, `stage.sh run ApplyRoundC.cs ApplyRoundC.Run`,
  the plan search of the changed cells only (`rPreA_search.sh "8" "3"`), the batch. The input hash does not hold a
  level's scalar: no re-stamp is needed for a share (it is for start money).

### A long level (26, 36 waves)

- The ramp is by phase: a longer level is not tougher per wave at its end, it is **richer in total** (more waves pay
  more), so the same scalars play easier. Expect to raise the scalar when a level is lengthened.
- Write the rhythm as several climbs (build-up, a mid peak, a breather, a late peak) and move the events, the raids
  (`AirWaves`) and the second boss with the length; keep raids off the boss waves and off a surge. `RoundCTests`
  names the waves of the lightning and the surge.
- A batch run of a 36-wave level takes about twice as long as a 20-wave one.
