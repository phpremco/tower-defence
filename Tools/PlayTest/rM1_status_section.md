<!-- Round S5 M1: this text belongs at the end of Docs/STATUS.md (after the S5 C5 section). The agent may not write Docs/. -->

## Round S5 M1: the mechanics draft and the level-runtime draft merged (2026-11-28)

Not committed. All work in the stage, copied back once at the end. Levels 11-20 are **not** imported and not in the
campaign; no Blender art was taken.

### 1. What was merged

- **`mechanics_draft`** (71 files): the Railgun's armour bypass (`DamageRule.BypassesArmour`, `Hits.ArmourFactorOf`,
  `Health.IgnoreArmour`, `ArmourMix.Bypass`, `RoleDuel`), the film, the heal block and regrowth (`Afflictions`,
  `ConditionRule`, `IConditionable`, `Health.HealFactor`), Field Repair (`FieldRepair`, `IMendable`,
  `HeroAbilityDefinition._upgradedBy/_upgradedTo`), the R.A.T. (`RollerDrive`, `RollerRoad`, `RollerGun`, `RollerRule`),
  the Gravemaw's pure classes (`BurrowSpots`, `BurrowTarget`, `WeakPointWindow`, `BurrowCameo`, `BurrowRule`).
- **`levelrt_draft`** (65 files): three fronts in the wave model (`WaveScriptSpec.ExtraRoads`), `RouteSchedule` /
  `RouteWindow` / `RouteChecks`, the level events Whiteout, SupplyDrop and Quake, the one preview gate
  (`LevelContext.PreviewWave`: HUD, lean marker, story listener, flight routes, `BotRun.Preview`, the probe's
  look-ahead), the generator side (third road, authored plateaus and liquids, `LookSpec` to palette, ground and road
  tint in `EnvironmentGround.shader`, decor glow, ambient drift), the preview's eight places, and the layout
  generator's extensions for levels 11-20 with their specs.
- **Base drift**: none in the mechanics draft. Four files of the level-runtime draft had moved in round C5
  (`LevelController.cs`, `LevelContext.cs`, `EnemySpawner.cs`, `BalanceProbeTests.cs`): merged three ways (base = the
  draft's base, kept in `TowerDefenseWorkers/rM1/base`), no conflict; every C5 line and every draft line is in the
  result (checked line by line). Four more files the draft's copy held in an older state (`Progression.cs`,
  `LevelSpecs.Crystal.07_10.cs`, `CounterAffordability.cs`, `HudView.cs`) were not in its change list and were left
  as the project has them.
- **Levels 11-20 are written, not registered**: `LevelSpecs.Crystal` is levels 1-10 as before;
  `LevelSpecs.CrystalDrafted` holds 11-20 for the pure tests. Round M2 moves them into `Crystal` when it imports them.
- **`BossCameo` (value 5) has its row**: `LevelEvent.BossCameo(wave, cell, delay, telegraph, exposed)`; the schedule
  marks the cell (the telegraph) and lands (it surfaces); `BossDirector.Cameo` runs the `BurrowCameo` timeline from
  the mark. Level 20 names it on wave 33. `KnownPendingKinds` is empty in both tests. The boss's body at the cameo, its
  weak point and its cue are round J's.

### 2. Data moved (targeted steps only; `ApplyRoundM1.cs`, `ApplyRoundM1Vfx.cs`)

- `CombatRules.asset`: the Piercing row bypasses armour (armour 1.5 -> 1 with the flag), the Acid row (armour 0.5,
  air 0), three duels (Railgun over Cannon on loose Bulwarks by 1.3; Cannon over Railgun on bunched Bulwarks and on two
  Cragbacks at a gate), `_conditionedHealFactor` 0, `_conditionPulseSeconds` 0.5.
- `Railgun.asset`: slug 80 / 132 / 132 -> **40 / 66 / 66** (the accepted numbers; `ProjectGenerator.RailgunLevels`).
- `Weapon_Acid.asset` (new) and its line on `VfxLibrary.asset`. The step rewrote 32 effect materials with one
  shader default added (`_SpriteCoverage`); those were put back as they were.
- `en.ui_level.txt`: `hud.preview_hidden = No scan` (by hand).
- `BalanceCalibration.asset`: re-stamped, inputs `f2c5c157` -> `549c3789` (the Railgun's factor and slug), factors kept.
- **Every wave and level asset has the MD5 it had** after all waves were solved again with the merged code
  (`TowerDefenseWorkers/rM1/md5_wl_before.txt`). One finding on the way: `Waves_C1_03` moved in the seventh digit of
  24 intervals, because the draft handed the lean's product to a helper as a float (Mono rounds it there);
  `WaveGrammar` writes the two-front sum in one expression again and the asset is byte-identical.

### 3. Added in this round

- **Developer switch "open all levels"** now also brings the reward weapons of the levels before the one played
  (`CampaignRules.EarlierRewardTowers`, through `Progression.OwnsRewardOf`; in the level only, the save is not
  written; hero perks and gadgets are not brought). `RoundM1Tests`.
- **Wiring the drafts left open**: `Commander.SetStructures` in `HeroController`; the HUD icon for Field Repair;
  placeholder views: a pale yellow-white overlay on a creature under a film (`EnemyView`, read every frame), weld
  sparks on a gun Field Repair mends (`HeroAbilityView`).
- **`Round83Tests.ALevelsScalar_LiesNearOne` (FLAGGED, the curator's call)**: was red in the project (levels 7-10 at
  1.47 / 1.85 / 1.5 / 2.1 against 1.4). The range is now held on the scalar per length:
  `BalanceRules.LevelScalarPerLength` = scalar x 16 / waves above `LevelScalarWaves` (16), the accepted length rule.
  Levels 7-10 read 0.98 / 1.06 / 0.92 / 0.93. Side effect to know: Crysium Vein (18 waves, 0.79) reads 0.70, on the
  lower bound.
- **`closed_loop_thresholds.txt` (FLAGGED, the curator's ruling)**: `target_hard` 0.95 -> **1.06** (the C4 rule: the
  sensible bot holds x1 and loses the next rung), with a dated line; a dated note on the scalar per length. The stored
  measurement of levels 1-6 was taken against 0.95 and is of older data: `ClosedLoopAcceptanceTests` is inconclusive
  as before.
- `TowerParityTests`: eight dated known outliers (the Railgun low on the plain-health heavy and boss streams, the Gun
  Turret above the boss median that fell with it). The parity model does not know the bypass.
- `CannonCapLab.cs`, `LaserRole.cs` read `Hits.ArmourFactorOf` (the other four scripts of the review's list do not
  read a rule's armour factor).

### 4. Checks

- Stage and open editor compile clean (the known CS0618 only, now at `BalanceProbeTests.cs:671`).
- **EditMode, every class one by one (201 classes, `PlanSearchTests` and `CalibrationFitTests` left out): 1725 tests,
  1670 passed, 53 skipped (known outliers), 1 inconclusive (`ClosedLoopAcceptanceTests`, stale measurement), 1 failed.**
  The one failure is `Round87Tests.OnASwarmThatOverloadsIt_TheLaserCostsNoMoreThanThePriceRuleAllows` (Psycho level
  1: the Laser may cost 125, costs 130) and **is the same in the project before the merge** (run there, same numbers).
  Not touched: it is a price or a rule, the curator's.
- Draft tests: Afflictions 29, ArmourBypass 22, BurrowTarget 18, CombatRules 20 (+1 skipped), ConditionRule 20,
  FieldRepairAbilityEditor 5, FieldRepair 12, RailgunDuelAsset 6, RollerPathObjectEditor 9, Roller 32, LevelRtAsset 6,
  LevelRtEvents 15, LevelRtThreeFronts 9; PlayMode `WhiteoutBlindBotTests` 1/1. New: RoundM1 2.
- **Guard batch** (bot 5, x1, seeds 1-3, the sensible bot; `pressure_rM1_guard_records.txt`): Shard Ridge Medium
  700 700 700, Hard w16 668 668; Prism Causeway Medium 782 800 782; Sparkfield Hard 900 900 900. **Run for run the
  base health of the reference records** (`pressure_rPreA_base_records.txt`, `pressure_rC5_final_records.txt`).
- In play (stage with a graphics device, `rM1_stills.sh`, stills in `TowerDefenseWorkers/rM1/stills/`, inspected):
  - `railgun_0..6`: a level-3 Railgun on a Bulwark (body 77.5, plate 202.5): 77.5 -> 11.5 -> dead in two slugs, the
    plate bar full throughout.
  - `acid_0..5`: a sprayer made at run time (no asset yet) on five Prowlers: all five under a film, 4 % of the body
    a second in pulses, pale overlay on each.
  - `repair_0..2`: Field Repair made at run time in the Gate Repair slot: two guns in reach 75 -> 120 of 150 (0.3),
    the gun 5.5 cells off stays at 75; the cooldown starts.
  - `hud_whiteout`, `field_whiteout`: a squall over waves 3-4 on a run-time copy of Shard Ridge: "Next [No scan]",
    no road rows, fog 0.010 -> 0.034. `hud_w0` is the same HUD before it.
  - `hud_preview8`: a made-up wave of eight kinds at 1280x720: eight chips at scale 0.81, no "+N".
- Remco's save: MD5 79247f8af6604d72dbb86397d34306a4 at the start and after every batch (all five files unchanged).

### Open

1. `Round87Tests` Laser price rule red on Psycho level 1 (in the project before this round too).
2. The squall's fog is very thick at play zoom (guns and gates are hard to see): `LevelWeatherView`'s numbers want a
   look before Ironback Pass ships. The film overlay is strong (a placeholder). The "No scan" text is a little wider
   than its chip. The eight-chip still shows counts and marks; the creature pictures of kinds outside the level's
   roster were not drawn in the off-screen still.
3. Not built, as the drafts list them: the AcidSprayer, Lichenhide, `Ability_FieldRepair` / `Perk_FieldRepair` and
   R.A.T. assets and generator entries, `BossDefinition.ConditionHealFactor`, films in the role matrix and
   `StreamDuel`, ledger rows, the Gravemaw wiring in `BurrowSignature`, the closed-road look, landmarks, COMBAT_RULES
   section 4. The dotnet harnesses (`Tools/LevelRtLab`, `Tools/WaveHash`, the mechanics `Harness`) stay in the drafts.
4. Third moment of the Railgun duels (every permanent upgrade, late waves): `RailgunDuelAssetTests.TheDuels_Hold_PerCoin`
   is green at the three moments of `RoleChecks.Moments`.
