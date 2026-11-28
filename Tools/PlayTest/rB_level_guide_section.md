<!-- S5 round B: this text belongs in Docs/LEVEL_GUIDE.md, after "Shapes of S5 (round A)". The agent may not write Docs/. -->

## Levers and events of S5 (round B)

### A level's early boss: `EarlyBossShare`

- `WaveScriptSpec.EarlyBossShare` (Easy to Psycho; one by default) is the share of its formula bar a boss walks in with
  **when it comes before the level's last wave**. The floor is not moved by it (a boss stays three times the toughest
  walker its level has sent) and the last boss keeps its whole bar, so `WaveFormulaTests` keep holding "a boss grows
  with the difficulty and with the level".
- Use it for a cell its second boss decides. The sign in a trace (`PR_KEEPTRACE=1`): the `boss +NNs` lines of the early
  boss run on for a hundred seconds with its body barely touched, `ahead`/`behind` in the dozens (the guns shoot what
  is nearest the base, so a slow boss walks behind its own crowd) and the gates count down. Start money does not move
  such a cell.
- Set today: Glass Meadows Hard 0.8 (its floor lies at 0.713 of the formula), Whistling Narrows Hard 0.8, Prism Causeway Hard 0.8
  (`LevelSpecs.GlassMeadowsHardEarlyBoss`, `NarrowsHardEarlyBoss`, `CausewayHardEarlyBoss`). After a change:
  `bash Tools/PlayTest/stage.sh run ApplyWaves.cs ApplyWaves.Run`, then a plan search of the cell and a batch.

### A boss that can be a level's boss

Every level boss must hurt a gun from `CombatRules.BossReach` (4 cells; `Round88bThreatTests`). Three ways exist: a
volley power (`BossVolley`), a ranged attack style (Sting, Bolt), or since round B the **rolling slam**
(`AttackStyle.Shockwave`, reach 4.5): a walker's braced blow on one gun (`WalkerStrikes`, with a tempo of its own:
seconds per stop and the wind-up within it). The Roller King uses it: 22 on one gun, 1.6 s wind-up of a 2.8 s stop,
5 s of rolling before the next. A roller with this style curls up and spins on the spot over the wind-up (view only).

### Level events: `LevelEvent`

Data on the level (`LevelDefinition._events`, written from `CampaignLevelSpec.Events`; cells as the map is written, a
flipped map mirrors them). The pure `LevelEventSchedule` runs them; the level controller applies what lands; views
and the HUD listen to `LevelContext.Events`.

- **Lightning** (`LevelEventKind.Lightning`, level 9): `new LevelEvent(LevelEventKind.Lightning, fromWave: 9, toWave: 0,
  cells)`. Every wave of the span one cell is marked (the cells in turn), `Delay` seconds after the wave starts; the
  strike lands `Seconds` (2) later. Guns within `Radius` (1.5 cells) fall silent for `Amount` (3 s); a gun whose
  damage type is `Feeds` (Arc: the Tesla, the Storm Rifle) fires `FeedRate` (1.5) times as fast for `FeedSeconds` (6 s)
  instead. Gates, the base and health are untouched. Put the cells where a player wants to build: beside a bend, in a
  kill zone; a cell nobody builds on is no event.
- **Surge** (`LevelEventKind.Surge`, level 10): `new LevelEvent(LevelEventKind.Surge, 14, 16)`. The waves after the
  first of the span start the moment the wave before has sent its last creature out (no countdown); the HUD's countdown
  line counts the creatures on the field ("SURGE  N contacts") and the music stays on the heavy loop.
- `LevelDefinition.OnValidate` warns about a span past the last wave, a cell off the map, a lightning without cells.
- Try one on any level from the stage: `WAVES=1 NAME=lightning PROBE=rB_lightning.cs bash Tools/PlayTest/rB_stills.sh`.

### Wide Slash

`HeroPerkDefinition`: `_meleeTargets` (3), `_meleeReachMultiplier` (1.25), `_extraTargetShare` (0.6). A level grants it
as `RewardHeroPerk = "Perk_WideSlash"` (level 9 in the spec). The ledger counts it only in a crowd and only once owned
(`HeroStats.BladeBodies`).
