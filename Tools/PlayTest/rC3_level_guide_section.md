<!-- S5 round C3: this text belongs in Docs/LEVEL_GUIDE.md, after "A level's walkers per difficulty and long levels (S5 round C2)". The agent may not write Docs/. -->

## Balancing a long level (S5 round C3)

- **How much the scalar rises with length**: Sparkfield 16 -> 26 waves took 0.8 -> 1.5, Thousand Steps 20 -> 36 took
  1.25 -> 2.1 (x1.9 and x1.7 for x1.6 and x1.8 the waves). Two levels, not yet a rule (the curator wants three).
- **Order of work that held** (about 25 minutes a full step, 5 minutes for one cell):
  1. The sensible ladder on all four difficulties at x1.25 to x2.5. Medium's scalar = old scalar x (the multiple it
     still wins whole at) / 1.3 as a first guess, then one step up until it wins every seed with 97-99 % of the base.
  2. Hard and Psycho through `WalkerShare` in absolute terms (scalar x share): when the scalar rises, lower the shares
     so the product moves by what the ladder says, not by the scalar's ratio.
  3. `EarlyBossShare` last, in small steps (1.12, not 1.5): on Sparkfield 1.25 already lost the cell.
- **The ladder overstates a scalar** on Hard and Psycho: the probe's multiple also grows the bosses, the scalar does not.
- **Cliffs**: on a one-road map whose defence stands on one leg a cell is held whole or lost whole within 4 % of
  walker health. Do not hunt the exact edge; ship the measured point where the best plan wins two seeds of three and
  say so in the pin's text.
- **A searched plan can be blind to walkers** (Thousand Steps Hard: whole at 2.3, 2.4, 2.6) while the plain bot falls off
  between two neighbours. Set such a cell on the plain bot and leave the plan's side to start money.
- **Only the changed cells** need a new search (`rPreA_search.sh "8,9" "2,3"`); an unchanged cell replays identically.
- **Stills of an event in play**: `OUT=Logs/<round> bash Tools/PlayTest/r88_shots.sh c109 8 1 "eval:skip_wave.cs"
  "skip:10" "step:330" "shot:mark|cell:29:7 1.3 hud"` (the first skip lands on wave 2; the stage steps 0.02 s a frame,
  so a strike with a 6 s delay is marked 300 frames after its wave starts and lands 100 later). Start the stage's
  editor with `TD_STAGE_GRAPHICS=1`.
