<!-- Round S5 B: this text belongs at the end of Docs/STATUS.md (after the S5 A section). The agent may not write
     Docs/. The level-guide text is in rB_level_guide_section.md. -->

## Round S5 B: the Roller King's slam, balance of levels 7 and 8, Wide Slash, level events (2026-11-27)

Not committed. All work in the stage, copied back once at the end. Defined by `Tools/PlayTest/S5_spec.md` (row "B" of
section 4, 3.1, 3.7, 3.9) and the curator's five decisions for the round.

### 1. The Roller King can be a level's boss

- **The rolling slam.** New `AttackStyle.Shockwave` (value 6) with a reach row of 4.5 cells in the combat rules. The
  Roller King strikes a gun through the walkers' own rule (`Enemy.IsStrikingGun`, round 88o): it stops, braces for
  1.6 s (`EnemyDefinition._strikeWindUp`), lands 22 on one gun, lies still for the rest of its 2.8 s stop
  (`_gunStrikeInterval`) and rolls on for 5 s before it may brace again. One gun per slam: 2.8 a second against the 8
  a second of a volley boss. Data: `ProjectGenerator.RollerKingSlam*`, the Bestiary's entry and `WalkerStrikes` (which
  now carries a tempo per kind), applied by `ApplyRoundB.cs`. Kill money follows threat: 151 -> 213.
- **Look** (view only): over the wind-up it curls into its ball and spins on the spot, faster and faster, grit flying
  from under it (`EnemyView.Revving`); the mark of sand-coloured dots closes on the gun; the blow sends the Dust
  theme's jagged crack along the ground to the gun, a flash, scattering grains and a dust cloud; it uncurls. Warm sand
  colour throughout. Stills: `Logs/rB/rk_sheet.png` (wind-up), `rkb_sheet.png` (blow), `rk_zoom_a.png`, `rk_zoom_b.png`.
  Not perfect: the ball does not visibly leave the ground before the blow, and the crack reads close to lightning.
- **Levels 7 and 8 carry the spec's bosses again**: Whistling Narrows Roller King (final) and Pack Alpha (wave 8, Hard
  and Psycho); Prism Causeway Pack Alpha (final) and Roller King (wave 10, Hard and Psycho). Round A's stand-ins
  (Core Wisp, Storm Matriarch) are gone. `Round88bThreatTests` holds every level boss to the reach, the King included.

### 2. Balance

Bot 5, x1, seeds 1 to 3, every plan of the round's last search and the sensible bot. Final records:
`pressure_rB_final_records.txt` (and `pressure_rB_c8h460_records.txt` for Prism Causeway Hard at its final sum);
the steps before it are `pressure_rB_b1` (round A's data with the spec's bosses), `_b2`, `_b3`, `_gm0`, `_gm1`,
`_tr1` (traces). The calibration was re-stamped after the last change (not stale).

| Cell | Start | Sensible | Skilled (best plan; plans that win two seeds or more) | Verdict |
| --- | --- | --- | --- | --- |
| Glass Meadows Hard | 220 | 2/3 (100, 100 %, w12) | 0/3; 0 of 3 (all fall in wave 12) | **off its bar for the plans**; right for the plain player |
| Fault Line Hard | 400 | 1/3 (94 %, w15, w12) | strategy1 3/3, base whole; 2 of 7 | right |
| Whistling Narrows Easy | 220 | 3/3 (100 % each) | 3/3 whole; 3 of 3 | right (comfortable) |
| Whistling Narrows Medium | 250 | 3/3 (100 % each) | 1/3 (98 %, w15 twice); 0 of 3 | right on its bar; still easy for the plain player (base whole) |
| Whistling Narrows Hard | 340 | 0/3 (w14, w12, w13) | strategy3 3/3 (60, 99, 100 %); 3 of 3 | right |
| Whistling Narrows Psycho | 720 | 0/3 (w11) | 3/3 whole; 3 of 3 | right, easy side for a plan |
| Prism Causeway Easy | 230 | 3/3 (99 %) | 3/3 whole; 3 of 3 | right (comfortable) |
| Prism Causeway Medium | 260 | 3/3 (98, 95, 98 %) | 3/3 (99 to 100 %); 2 of 3 | right, easy side |
| Prism Causeway Hard | 460 | 0/3 (w13) | strategy1 2/3 (100, 66 %, w13); 1 of 3 | right, hard side |
| Prism Causeway Psycho | 640 | 0/3 (w14) | strategy2 3/3 (98 to 99 %); 1 of 3 | right |

**What decides Hard on these maps.** Traces (`PR_KEEPTRACE`, `rB_tr1`) of Glass Meadows, Whistling Narrows and Prism
Causeway on Hard show the same thing: Hard's **second boss** (wave 8 to 10) is not killed. It walks behind its own
crowd, the guns shoot what is nearest the base, and a hundred seconds later it stands at 90 % of the road with half
its body left, the gates are down and the next two waves pile up behind it. On Glass Meadows the level "falls in wave
12" with the Brood Mother two seconds on the road: the killer is the Core Wisp of wave 9 together with wave 11's rush
of 170 creatures, not the Brood Mother's wave. Coins do not move such a cell (round A's finding).

**Levers used.**

- `WaveScriptSpec.EarlyBossShare` (new, per level and difficulty): the share of its formula bar a boss before the
  last wave walks in with; the floor and the last boss are untouched, so `WaveFormulaTests` hold as they are (the test
  reads the share). Glass Meadows Hard 0.8, Whistling Narrows Hard 0.8, Prism Causeway Hard 0.8. A first version scaled
  every boss of the level; it broke "Hard's last boss is no smaller than Medium's" and was narrowed.
- Level scalars (`wave_tuning.txt`): Whistling Narrows 1.3, Prism Causeway 1.05 (1 after round A).
- Start money (`r88e_start_money_arg.txt`, pins dated and marked "NOT Remco's number"): Glass Meadows Hard back to
  **220**; Whistling Narrows 220 / 250 / 340 / 720; Prism Causeway 230 / 260 / 460 / 640.
- `skilled_picks.txt`: Fault Line Hard is `strategy1` now; Glass Meadows Hard and the eight cells of levels 7 and 8
  were written from the final records (a dated comment in the file says which lines).

**Glass Meadows Hard, step by step** (start 220 throughout):

| Early boss share | Sensible | Plans | Note |
| --- | --- | --- | --- |
| 1 (round A's data) | 1/3 | 0 of 4 | the Core Wisp of wave 9 alive at 0.92 to 0.94 of the road when the base falls |
| 0.75 on every boss | 2/3, base whole | 0 of 4 | plans of the old search |
| 0.7 on every boss | 2/3, base whole | 0 of 3 | new search |
| 0.7, early boss only (on its floor, 0.713) | 3/3, base whole | 0 of 3 | too easy for the plain player |
| **0.8, early boss only** | 2/3, base whole | 0 of 3 | kept |

The curator's bar for this cell (skilled plans win two seeds of three, the plain player not comfortable every seed) is
**met for the plain player and not for the plans**: no searched plan of four searches won a seed, at any share. The
plans build Cannons and Gun Turrets only (six or seven guns by wave 11) and are run over by wave 11's swarm; the
sensible bot, which adapts, wins with the base whole or loses the same way. The lever that is left is wave 11 on Hard
(its rush) or the plan search's choice of guns on this level; neither was touched.

**Medium on the new levels.** The sensible bot keeps the whole base on Whistling Narrows at every scalar tried (1,
1.08, 1.2, 1.3); the searched plans went from winning whole to losing two seeds of three in the Roller King's wave. The
scalar is at the point where more would be paid by Hard, not by the plain Medium player; if Remco finds Medium there
too easy, Medium's start money (250) is the lever that touches nothing else.

**Variance.** Every data step re-searched the plans, and the plans of two searches differ: Prism Causeway Hard read
2/3, 0/3 (one plan fell in wave 5), 1/3 and 2/3 over four steps that were each a small change. Read the Hard and
Psycho verdicts of levels 7 and 8 as "about right", one seed either way.

### 3. Wide Slash

`Perk_WideSlash`: one cut goes through the three creatures nearest their goal within his reach, the reach is 1.25
times the blade's, the two after the first take 0.6 of the blade (`HeroPerkDefinition._meleeTargets`,
`_meleeReachMultiplier`, `_extraTargetShare`; `HeroPerkModifiers`; `Commander.SlashOthers` through
`TargetRegistry.FindBest(..., except, count)`, no sort, no allocation; event `Commander.Slashed`). Without the perk
nothing changes (`HeroTests` untouched, green). Ledger: `HeroStats.BladeBodies` (a crowd only, once owned);
`InputHash` reads the perk's fields only when they widen the blade. View: `WideSlashView`, an arc of the blade's own
light across his reach, alternating sides (`Logs/rB/slash_sheet.png`: a pale blue-white crescent before Spencer on
each cut). No new clip: the wide-arc clip of the spec is Blender work. The perk is the reward of level 9 (round C).

### 4. Level events

`LevelEvent` (data on the level), `LevelEventKind` (Lightning, Surge), the pure `LevelEventSchedule`, `LightningStrike`
(what a strike does), `IChargeable` (side interface in `Game.Combat`; `Tower.Jam`, `Tower.Overcharge`),
`LevelEventView` and `TowerChargeView` (looks), the HUD's surge line and the heavy music loop during a surge. Details
in the level-guide section. **The tower silence of the boss powers was not reusable as it is**: `Tower.Toss` tilts the
gun and takes health, `Freeze` puts it in ice; lightning got a plain `Jam` beside them. No built level carries an
event yet (`RoundBTests.NoBuiltLevel_CarriesAnEventYet`): lightning is level 9's, the surge level 10's (round C).
Stills (`Logs/rB/lightning_sheet.png`, `lightning_zoom.png`): a crackling pale-yellow ring of the strike's reach closes
for two seconds, a forked bolt from the sky with a white flash, a burn star that fades; the silenced Gun Turret shorts
in a stuttering yellow glow with sparks, the Tesla beside it glows cold blue-white while it is fed. The surge's HUD
line was not stilled (no level has a surge).

### 5. The Tesla's reference fight

- `CombatRules._scenarios` gained "six Prowlers bunched and running" (`ProjectGenerator.BunchedRunners` = Mob + Fast,
  margin 1.15). Per 100 coins a second (`RoundBRoles.cs`): Tesla 0.154 / 0.174 / 0.138 at level 1 / level 3 / level 3
  with every upgrade in late waves; the best other tower 0.065 (Cannon) / 0.084 (Laser) / 0.071 (Cannon). The Tesla
  wins it by more than two to one at every moment; `RoundBTests` asks 1.3.
- **Arc on energy bodies 0.5** (`FamilyRules`): four Wisps, Laser 0.238 against Tesla 0.122 at level 1; the Wisp stays
  the Laser's (`RoundBTests` asks 1.3 at every moment). The Storm Rifle is an arc gun too and takes the same share.

### Checks

- Compile clean in the stage and, after the copy back, in the open editor (the known CS0618 warning only).
- EditMode, targeted, on the stage's editor after the last data change: see the handover's list (78 classes, no red).
- PlayMode smoke: the bot batches above play both levels on all four difficulties (144 runs on the final data).
- The data of levels 1 and 3 to 6 is as it was (waves by MD5; the level assets gained the empty `_events` list);
  Glass Meadows changed on Hard only (start money, the boss scale of wave 9).
- Remco's save untouched (MD5 7f803531a7867697e9d1ef0e204e4145 after every batch).

### Open

1. **Glass Meadows Hard**: no searched plan wins (above). Next lever: wave 11's rush on Hard, or the search's guns.
2. Whistling Narrows Medium keeps the base whole for the plain player; Psycho is on the easy side for a plan.
3. The rolling slam: the ball does not hop before the blow; the crack reads close to lightning. No sound of its own
   (it uses the creature's attack cry and the strike's sounds).
4. Wide Slash has no wide-arc clip (Blender) and the `BladeAura` was not widened; the arc is a line effect.
5. Lightning and the surge are built and tested but on no level: level 9 and 10 (round C) write them into their specs.
   The surge's HUD line and its music were not seen in play.
6. The Roller King's kill money rose from 151 to 213 by the threat formula (its slam is priced like any attack).
7. Not written to `Docs/`: this file and `rB_level_guide_section.md` (and 88n to A before them).

### Files

New code: `Combat/IChargeable`; `Levels/` LevelEvent, LevelEventKind, LevelEventSchedule, LevelEventView,
LightningStrike; `Hero/WideSlashView`; `Towers/TowerChargeView`; `Editor/ProjectGenerator.RoundB`;
`Tests/EditMode/RoundBTests`.
Changed code: `Enemies/` AttackStyle, EnemyBraceView, EnemyView; `Hero/` Commander, HeroArtView, HeroPerkDefinition,
HeroPerkModifiers; `Towers/` Tower, TowerView; `Levels/` LevelContext, LevelController, LevelDefinition,
BalanceLedger; `Balance/` BalanceStats, HeroPerkStats, InputHash, Ledger, WaveScript, WaveSolver; `Boot/`
LevelBootstrapper, MusicPlayer; `UI/HudView`; `Editor/` ProjectGenerator.Bestiary, .Campaign, .Damage, .Round88b,
.Templates, LevelSpecs/CampaignLevelSpec, LevelSpecs.Crystal, .Crystal.01_06, .Crystal.07_10; tests
Round88bThreatTests, WaveFormulaTests.
Changed data: `Data/Enemies/RollerKing`; `Data/Balance/CombatRules`, `BalanceCalibration` (stamp);
`Data/Hero/Perks/Perk_WideSlash`; `Data/Levels/` Level_C1_02, Level_C1_07, Level_C1_08; `Data/Waves/` Waves_C1_02,
Waves_C1_07, Waves_C1_08; `Resources/Localization/en.ui_level.txt` (one line, by hand: `hud.surge`).
`Tools/PlayTest/`: Scripts/ApplyRoundB.cs, Scripts/RoundBRoles.cs, rB_stills.sh, rB_lightning.cs, rB_wide_slash.cs,
rB_*_arg.txt, rB_*.md, pressure_rB_*, Plans (levels 7 and 8, Glass Meadows Hard), skilled_picks.txt, wave_tuning.txt,
r88e_start_money_arg.txt, start_money_pins.txt, calibration files and the reports the tests and the re-stamp write.

## For Docs/COMMANDS.md (round S5 B)

- `bash Tools/PlayTest/stage.sh run ApplyRoundB.cs ApplyRoundB.Run`: the Roller King's slam (reach row, attack, blows,
  kill money) and the Wide Slash perk's numbers. Safe to run again.
- `bash Tools/PlayTest/stage.sh run RoundBRoles.cs RoundBRoles.Run`: what 100 coins of every tower clear per second on
  the bunched runners and on four Wisps.
- `WAVES=1 OUT=Logs/rB NAME=lightning PROBE=rB_lightning.cs SEQ="40 40 30 12 2 3 5 20 40 60" bash Tools/PlayTest/rB_stills.sh 2 1`
  (stage editor started with `TD_STAGE_GRAPHICS=1`): stills of one effect; `PROBE=rB_wide_slash.cs` for Wide Slash
  (`rB_wide_slash_arg.txt`: creature, count, zoom). A step is about 1/60 s here, not 1/30.
- The Roller King's slam: `OUT=Logs/rB SEQ="3 3 3 3 4 6 10" SHOTS="rkb:RollerKing:0:0.3:2.6:0.9" bash Tools/PlayTest/r88p_strike_stills.sh 2 2`.
- A cell with its plans: build `R88S_CELLS` from `Tools/PlayTest/Plans/Level_<key>_<d>_strategy*.json` (the round's
  batches did; `r88s_batch.sh`'s own closing table knows levels 1 to 6 only), then `r88s_summary.py`.
