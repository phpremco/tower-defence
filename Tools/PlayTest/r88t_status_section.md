<!-- Round 88t: this text belongs at the end of Docs/STATUS.md (after the round 88s section). The agent may not write
     Docs/. -->

## Round 88t: arcs rooted in the moving Core Wisp, drones on their own in-level energy (2026-11-27)

Not committed. All work in the stage, copied back once at the end (see "Checks"). Remco: the Core Wisp's lightning
did not leave the ball while it moved (screenshot); and, approved 2026-11-25: "I never feel room to spend money on
drones; it should be a boon, not at the cost of my defence".

### 1. An arc of charge stays rooted in what throws it (view only)

- Cause: `EnemyBoltView` took the start of a shot once, at the launch. A thrown thing may do that (it has left the
  body); an arc is drawn for the whole flight plus the strike, so a boss that walked on left its arcs' roots behind:
  by exactly the distance it had moved.
- Now (`EnemyBoltView.Follow`): an arc reads its start from its thrower every frame (the art's beam socket, the
  "Core" bone on the Core Wisp; else the procedural orb; else the body), in `LateUpdate` after the bodies are posed.
  The jagged shape is still rolled only every 0.035 s (the stutter of lightning), as an offset per point that is laid
  over the fresh span each frame, so the root and the fork move with the boss between two rolls as well.
- Every source of the Arc theme goes through it: a boss's volley (Core Wisp, Storm Matriarch), a braced blow
  (`EnemyBraceView.TieTo`), an ordinary creature's bolt (`EnemyView.FireBolt`: the Wisp, the Sealed One's bites).
  Only the Core Wisp was looked at.
- Looked at and left alone: a boss's beam (`BossAbilityView.LateUpdate`) already read its socket and its target every
  frame; a lava crack, a surge of slime and the gouges run from a creature that stands braced; an acid glob is thrown.
  A gun's own lightning (`ProjectileView.Beam`) leaves a muzzle that does not move; its far end is redrawn every
  flicker, which lags a walking target by a few hundredths of a second (not changed).
- The far end of an arc is the point the logic aimed at (a gun, a gate, the base turret: none of them moves; a gun's
  struck nudge is a few centimetres). The volley's event carries points, not targets, so the end is not re-read.
- Measured in play (Shard Ridge Hard, a Core Wisp that walks on under its volley, `r88t_arc_eval.cs`): the roots of
  the three arcs stay within 0.02 world units of the Core bone while the boss moves 0.70 units; before the fix that
  distance was the 0.70 itself.
- Stills (stage, `Logs/r88t/cwm_0..14.png`, `cwm_zoom.png`; 1920x1080, zoom 2.6, closer than play; the camera stays
  where the boss stood when the volley left): pale jagged leaders run from the ball to the gun up-left and the gun to
  the left in every frame while the ball drifts down the road; none starts in the air behind it. The leaders are thin
  and pale and partly lie under the large magenta target rings; the roots sit inside the ball's own rings, so the very
  first centimetres are hidden by the model. The bright forked strike at the landing was again not caught in a still.

### 2. Drones cost drone energy, never money

- **Rule.** A level has a second store, drone energy (`Game.Economy.DroneEnergy`, on `LevelContext.DroneEnergy`). It
  starts at 0, gains 0.5 a second from the moment the first wave starts (game time: pause, dialogue and the time
  before wave 1 earn nothing) and 10 when a wave has come out in full (`LevelContext.WaveFinished`), and holds at most
  250 (Psycho: 0.75 a second and 15 a wave). A drone costs energy only: repair 100, harvest 150, attack 150. Money is for the defence. No drone is free at
  the start. The test mode with endless money has endless energy.
- **Not the upgrade screen's Power.** Power is kept between levels and pays for permanent drone upgrades; nothing
  about it changed (code, save, texts). The in-level store is called "Energy" on the HUD and "drone energy" in code
  and tooltips.
- **Data.** `DifficultyProfile`: `_droneEnergyStart`, `_droneEnergyPerSecond`, `_droneEnergyPerWave`,
  `_droneEnergyCap` (validated: must build, start under the cap). `DroneDefinition._energyCost` (validated: above
  nought). Written from `BalanceRules` (`DroneEnergy*`, `RepairDroneEnergy`, `HarvestDroneEnergy`,
  `AttackDroneEnergy`, a factor per difficulty: 1, 1, 1 and 1.5 on Psycho, see 3) by `ProjectGenerator.ApplyRound88t` and by the
  generator's own steps. `DroneDefinition.Cost` (money) stays as the drone's worth on the balance sheets (role matrix,
  the repair drone's price rule); nobody pays it.
- **When.** At the 33 to 40 seconds a wave takes that is 26 to 30 energy a wave: the repair drone's 100 is there after
  3.3 to 3.8 waves (so during wave 4 or 5), a second drone's (250 in all) after 8.3 to 9.4 waves (wave 9 to 10), a
  third after 13 to 15. A twelve-wave level sees two drones, a sixteen-wave level two or three. That is a wave later
  than the "wave 3 to 4, wave 7 to 9" asked for; it was not made faster because the plain player's Hard already got
  easier at this pace (see 3). The bots take the harvester first: it flies in wave 7 (Medium) or 8 (Hard) and the
  repair drone in wave 11 or 12.
- **The harvest drone still earns money, less of it.** Its load went from 10 to 6 coins (`BalanceRules.HarvestLoad`).
  At 10 a harvester launched in wave 7 or 8 paid about 300 coins on a level whose kills pay 1,420 (Shard Ridge
  Medium: 13 buys and 7 upgrades became 16 and 12), and the skilled plan on Hard kept less base than before. At 6
  that plan is back where it was (see 3).
- **HUD** (`BaseMenuView`): a bar across the top of the Drones panel, blue fill on a dark trough, "Energy 122" in
  cyan in the middle (the number alone on a level with one drone kind), a small tick on the bar's floor at each
  kind's price. A card's price is cyan once the store holds it and grey until then; the card itself is dark until
  then (it cannot be pressed, with mouse or stick). The description of a focused or pointed card ends with "Costs
  100 energy, no money. Energy builds up by itself during the level." Nothing new needs a hover or a pointer.
- **Texts.** Voss's three drone introductions and the three upgrade-screen group lines said "money"; they say energy
  now (`en.data.txt` and the generator's source strings). New keys in `en.ui_menus.txt`: `base.energy`,
  `base.energy_short`, `base.drone_energy_price`; `base.drone_count` takes a colour.
- **Hull, Downed, recharge** (unreachable since 88r): untouched. The energy bar never uses those words; the strip's
  "Charging" word still only shows for a drone that is knocked out, which nothing can do any more.
- **Saves.** Nothing is saved: the store lives and dies with the level. No field was added to the progress data.
- **Model and bots.** `PlanEvaluator`: a drone step is paid from an energy store that fills by the wave (the
  difficulty's numbers and the model's wave seconds); a drone that is due waits for its energy in a queue of its own
  and holds no money step back; the policy sees `PolicyView.Energy`. Mines pay at 6/10 of the old pace.
  `StrategyExecutor` and the play bots launch the drone they want when the store holds its price and put no money
  aside for it. **Bot version 5**: the sensible rung launches drones too (it never bought one); the skilled rung no
  longer buys them from its purse; the attack drone no longer waits for a full line of guns. Records of version 4 and
  5 do not compare as "the data changed".
- **Not changed, on purpose: the wave ledger.** `Ledger.MineIncome` still opens the mines at wave 3 and takes the
  harvester's old 150 coins off the ore. Setting that to nought moved the solved waves (WaveFormulaTests and
  Round61Tests went red on Fault Line Easy wave 5 and others), which means solving every level again and measuring
  24 cells again. The term now stands for the wait for the energy (the ore missed between wave 3 and the launch is
  of that order). **Open for the curator**: a ledger that opens the mines when the energy is there, and a new solve.

### 3. Guard runs (bots, x1, seeds 1-3; before = round 88s, bot version 4, `pressure_r88s_final_records.txt`; after = `pressure_r88t_final_records.txt`)

| Cell | Before | After | Verdict |
| --- | --- | --- | --- |
| Shard Ridge Medium, sensible | 3/3, base 93 / 90 / 93 % | 3/3, base 100 / 100 / 100 % | **right**, on the easy side |
| Shard Ridge Hard, best plan (strategy13) | 3/3, base 95 / 97 / 89 % | 3/3, base 95 / 93 / 90 % | **right**, unchanged |
| Glass Meadows Medium, sensible | 3/3, base whole | 3/3, base whole | **right**, unchanged |
| Shard Ridge Hard, sensible (extra) | 0/3, all at wave 16 | 2/3 (94 %, 95 %, one lost at wave 16) | **easier for the plain player** |
| Glass Meadows Hard, sensible (extra) | 0/3, all at wave 12 | 1/3 (whole; two lost at wave 12) | a little easier |
| Shard Ridge Psycho, best plan | strategy15 3/3, base 40 / 34 / 93 %; strategy13 3/3 at 62 / 55 / 59 %; 4 of 7 plans win | strategy13 3/3, base 73 / 97 / 64 %; strategy15 and strategy7 0/3 (`pressure_r88t_ovD_records.txt`, the same data) | **right** with Psycho's factor 1.5; fewer plans hold |
| Shard Ridge Psycho, sensible (extra) | 0/3 | 0/3 | unchanged |
| Glass Meadows Psycho, best plan (strategy14) | 3/3, base whole | 3/3, base whole | **right**, unchanged |

Psycho's rows are `pressure_r88t_final_psycho_records.txt`. At factor 1 on Psycho **no plan of Shard Ridge won a
seed** (eight rungs, 0 of 24, all lost between wave 11 and 16; `pressure_r88t_psycho_records.txt`): too hard. Hence
`BalanceRules.DroneEnergyFactor` Psycho 1.5 (0.75 a second, 15 a wave: the first drone's energy after 2.2 to 2.5
waves, the bots' harvester in wave 6 and their repair drone in wave 8). At 2 the best plan won no better (73 / 52 /
52 %) and strategy15 two of three.

Reading notes:

- The three cells asked for stay right. The plain player on Hard gained what the round set out to give: a repair
  drone and a harvester that cost no gun. By the Shard Ridge yardstick of round 88s (the sensible bot loses every
  seed on Hard) Hard reads easier for that player.
- Slower energy does not mend that without breaking the skilled side. Tried on Hard with overlays (same bot):

| Variant (Shard Ridge Hard) | sensible | strategy13 |
| --- | --- | --- |
| load 10, price 150 (first try) | 2/3 (85 %, 90 %) | 3/3 at 83 / 97 / 73 % |
| load 10, harvester 250, cap 300 | 0/3 | 2/3 (92 %, 26 %) |
| load 10, energy x0.75 on Hard | 1/3 (83 %) | 1/3 (38 %) |
| **load 6, price 150 (kept)** | 2/3 (94 %, 95 %) | 3/3 at 95 / 93 / 90 % |

  The two players now get the same drones at the same moments, so the gap between them is their guns only. Before,
  the skilled plan bought a harvester in wave 1 from its start money and the sensible one bought nothing.
- **Why Psycho needed a factor.** Nearly every searched plan of Hard and Psycho opened with a harvester in wave 1
  (the start money of 350 to 1,000 paid for it). That investment no longer exists: at factor 1 the harvester comes
  in wave 8 and pays less. Hard's best plan did not miss it (it keeps the 150 coins for guns); Psycho's plans did.
  The plans were not searched again (a search drops kept plans and the cells would all need measuring again), so
  "fewer plans hold" may be the old plans' fault rather than the level's.
- Not measured: Fault Line, Quartz Flats, Crysium Vein, Landing Site (no drone there but the repair drone from
  Glass Meadows on), Easy anywhere, the ladder x0.9 / x1.12.

### Checks

- Compile clean in the stage (the known CS0618 warning).
- EditMode, targeted, on the stage's editor: Round88tTests 13/13 (new), Round88s 3, 88r 9, 88p 7, 88o 7, 88n 9,
  88nFlyer 3, 88m 7, 88l 7, 88k 3, 88j 8, 88i 8, 88h 8, 88g 23, 88f 6, 88d 6, 88c 10, 88a 7, 88aFeel 9, 88bWave 4,
  88bThreat 16, Round83 6, Round61 7, Round64 14, Round65 12, Round66 18 (1 skipped), WaveFormula 11, WaveGrammar 34,
  EnemyBehaviour 19, Layout 47 (the level validator runs inside it), ContinentFinale 6, ElementCoverage 4, EscortRule
  19, LeakModel 7, BalanceModel 16, BalanceLedger 2, MonocultureLedger 1, DifficultyProfile 2, Campaign 16,
  ContinentEconomy 6, RepairDispatcher 11, DroneIntro 4, DroneLens 2, HudKeepOut 8, WalletAndHealth 4, Progress 4,
  ProgressMigration 7, SaveSafety 14, StoryData 3; CombatRulesTests 20/21 (the known stale grace gate);
  LocalisationTests 21/22 (four boss-arena names without a table key: `Arena_Bog`, `Arena_Ice`, `Arena_Lava`,
  `Arena_Ruins`; not this round's, the table generator may not be run).
- No full suite (it holds the plan search), no PlayMode test besides the bot batches and the two still scripts.
  `StoryGuardTests` and `ModelPerformanceTests` were changed to hand over energy and compile, but were not run.
- In play (the still script): 122 energy, the repair card pressed: one drone out, energy 122 -> 22, money 240 -> 240.
- Bot batches: 120 runs on five clones; Remco was not playing; his save's MD5 unchanged after every batch.
- Copied back with `stage.sh back` while the open editor was stopped; it recompiled clean (the known CS0618
  warning). During that one reload the four difficulty profiles and the three drones warned once that they held no
  energy numbers (the new scripts were loaded a moment before the new asset files); the values were read back
  right after (0.5 / 10 / 250, Psycho 0.75 / 15 / 250; 100 / 150 / 150), nothing was dirty, and the console was
  cleared afterwards.
- An accident: the EditMode class `PlanSearchTests` was started once by mistake; it rewrote the stage's
  `Tools/PlayTest/Plans` and `drone_lens.txt`. Both were put back from the project before anything was measured.

### HUD stills (stage, `Logs/r88t/hud_0..4.png`, `hud_sheet.png`; 1280x720)

- `hud_0`: "Energy 2", an empty trough with two ticks, both cards dark, both prices grey.
- `hud_1`: "Energy 122", the bar half blue, the repair card lit and its 100 cyan; the harvester's 150 grey.
- `hud_2`: the repair card focused: the description box over the panel ends with the cyan "Costs 100 energy".
- `hud_3`: after the launch: "Energy 22", both cards dark again, "1/3" under the repair card, an "Idle" chip above.
- `hud_4`: "Energy 250", the bar full, both prices cyan.
- Readable at 720p. The number sits on the blue fill when the bar is over half full: cyan on blue with a shadow,
  legible in the still, the weakest spot. The cards' pictures are missing in every still (they were in round 88g's
  stills too: the icon renderer does not run in the off-screen capture). Not judged: the Low profile, motion, a
  gamepad in the hand.

### Open

1. Hard for the plain player is easier (Shard Ridge 0/3 -> 2/3). Remco's play decides whether that is the boon he
   asked for or too much; the lever is `BalanceRules.DroneEnergyFactor` for Hard (then run `ApplyRound88t.cs`).
2. Psycho's (and Hard's) searched plans are from the money economy: search again, measure every cell again. Only
   Shard Ridge and Glass Meadows were measured on Psycho with the factor 1.5.
3. The wave ledger's ore term (see 2).
4. Calibration stale (as before). `skilled_picks.txt` was measured with bot version 4.
5. The attack drone was in no guard cell (Shard Ridge offers repair and harvest).

### Files

New: `Scripts/Economy/DroneEnergy.cs`, `Scripts/Editor/ProjectGenerator.Round88t.cs`,
`Tests/EditMode/Round88tTests.cs` (+ .meta each); `Tools/PlayTest/` r88t_arc_probe.cs, r88t_arc_eval.cs,
r88t_arc_stills.sh, r88t_energy.cs, r88t_hud_stills.sh, Scripts/ApplyRound88t.cs, pressure_r88t_*.txt, r88t_*.md.
Changed code: `Enemies/` EnemyBoltView, BossAbilityView, EnemyBraceView, EnemyView; `Economy/Wallet`;
`Drones/DroneDefinition`; `Levels/` DifficultyProfile, LevelContext, LevelController, DroneController, BalanceLedger
(a comment); `UI/BaseMenuView`; `Balance/` BalanceRules, BalanceStats, PlanEvaluator, StrategyExecutor; `Editor/`
ProjectGenerator, ProjectGenerator.World, ProjectGenerator.Story.Crystal; tests BalanceProbeTests, BotRun,
ProbeStamp, ModelPerformanceTests, StoryGuardTests.
Changed data: `Difficulty/` Easy, Medium, Hard, Psycho; `Drones/` RepairDrone, HarvestDrone, AttackDrone;
`Resources/Localization/` en.ui_menus.txt, en.data.txt. `Tools/PlayTest/drone_lens.txt` (written by DroneLensTests).
Obsolete: nothing new. Still to delete from round 88r: `Scripts/Enemies/BoltBurst.cs` (+ .meta).

## For Docs/COMMANDS.md (round 88t)

- `bash Tools/PlayTest/stage.sh run ApplyRound88t.cs ApplyRound88t.Run`: drone energy from `BalanceRules` into the
  difficulty profiles and the drones (after changing a `DroneEnergy*` knob, a drone's energy price or `HarvestLoad`).
- `SHOTS="cwm:CoreWisp:0:0.3:2.6:volleymove" SEQ="6 6 6 6 4 3 3 2 2 2" EVAL=r88t_arc_eval.cs bash Tools/PlayTest/r88t_arc_stills.sh 2 2`:
  a boss that walks on under its volley; the eval line says how far each arc's root is from the bone it leaves.
  Delete `Tools/PlayTest/r88t_arc_mark.txt` first.
- `bash Tools/PlayTest/r88t_hud_stills.sh 2 1`: the Drones panel with its energy bar at 1280x720 in five states.
- Never start the EditMode class `PlanSearchTests` from `r88r_editmode.sh`: it is the plan search and rewrites
  `Tools/PlayTest/Plans`.
