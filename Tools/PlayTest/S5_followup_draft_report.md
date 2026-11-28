# S5 follow-up draft: the model and rules the mechanics merge left open

2026-11-28. Drafted outside Unity by the non-Unity code agent, on the project as round M1 left it (working tree, not committed), while round M2 runs. Nothing in the project was changed; this file's copy at `Tools/PlayTest/S5_followup_draft_report.md` is the only project write. Logic and model only: no view, no asset.

**Everything is in `C:\Users\remco\TowerDefenseWorkers\followup_draft\`**

| Path | What |
| --- | --- |
| `Assets/_Project/Scripts/...` | 4 new files and 17 modified copies, at the project's relative paths |
| `Assets/Tests/EditMode/` | `S5FollowupTests.cs` (pure, 17 tests), `S5FollowupEditorTests.cs` (Unity only, 4 tests) |
| `PATCHES/*.patch` | `diff -u` of every modified copy against the project file it was taken from (17 files, 1109 lines) |
| `BASE_HASHES.txt` | md5 + mtime of each project file when it was copied |
| `Docs_sections/COMBAT_RULES_S5_section.md` | item 6: the text for Docs/COMBAT_RULES.md, block by block with where each goes |
| `Harness/` | not for the project: stubs, NUnit shim, `build.sh` (runs the pure tests), `fullcompile.sh` (compiles the whole project with the overlay), `e1..e6_*.py` (every change to an existing file, each an exact replacement asserted to match once), `OldFight.cs` (the role matrix's fight as the project has it, for the equivalence test), `Arsenal.cs` + `Reports.cs` (the paper tables: `build.sh report`) |
| `Tools/WaveHash/` | the level-runtime draft's WaveHash adapted to the project as it is now, plus a ledger hash: `run.sh` |

## State of proof

- **The whole project compiles with the overlay, 0 errors** (`Harness/fullcompile.sh`: every script of `Assets/_Project/Scripts`, `Assets/Tests/EditMode` and `Assets/Tests/PlayMode` as one assembly against Unity 6000.6.5f1's assemblies; Unity not started). One assembly, so asmdef boundaries are checked by reading: the new files use only what their asmdef already references (`Game.Combat` → `Game.Core`, `Game.Balance`; `Game.Balance` → nothing; `Game.Bosses`, `Game.Editor` unchanged references).
- **19 tests pass in the dotnet harness** (`Harness/build.sh`): the 17 of `S5FollowupTests` and 2 harness-only equivalence tests.
- **Levels 1–10 compose identical waves and read identical ledger lines** (`Tools/WaveHash/run.sh`, below).
- **Never run**: the four tests of `S5FollowupEditorTests`, `StreamDuel` with a film, `BurrowSignature`, `BalanceLedger`, the generator rows. They compile.
- **Base drift at the end: none** (all 17 base files re-hashed against `BASE_HASHES.txt`). Round M2 is running: re-check before merging and merge by patch where a hash moved. `EnemyDefinition.cs`, `Enemy.cs`, `LevelDefinition.cs`, `BalanceLedger.cs`, `ProjectGenerator.Damage.cs` and `BalanceStats.cs` are the likely ones.

## Findings that want a decision

1. **The two bosses the spec names for the heal block carry no `BossDefinition`.** Crystal Warlord and Acid Empress are level bosses (`_boss: {fileID: 0}`); what heals them is the `Regrow` ability (`CrystalRegrowth`, `PlateRegrowth`: 60 armour every 14 s). `BossDefinition.ConditionHealFactor` alone would be a lever on the six continent bosses only (whose healing is the dive's regeneration). So the field exists twice with one reading: on `BossDefinition` (continent boss) and on `EnemyDefinition` (level boss), `-1` = the combat rules' value. Say so if one place is wanted instead.
2. **The heal block ends with the film.** As built, regrowth is off while a film is on and starts again one delay after its last pulse. On level 15's 35 bare cells (50 s at speed 0.7) a 6 s film changes nothing: the Lichenhide arrives whole with or without a sprayer behind it. The paper model says the same (`TheFilm_HoldsARegrowthOff_ForAsLongAsItLasts_AndNoLonger`). What the sprayer does give is its film's damage (12 a second on each marked Lichenhide, three at once) and the block at a gate against slow guns. If "the sprayer is the counter to regrowth between zones" is meant literally, the lever is the film's length (the 10 s step) or a sprayer at the *second* zone; no code.
3. **"Three Lichenhides won by the sprayer at 1.5" does not hold with the first numbers.** Level 1, spec numbers: 1.20 over the Gun Turret per coin (1.25 over the Laser). It holds from about 5.2 % a second; at 6 % (step 1) it is 1.71. The scenario row is written at **1.15** (the margin of the other mechanics-held roles) with a flag in the generator; levels 2–3 and the upgraded moment cannot be checked without the asset's prices. On **one** Lichenhide the sprayer loses to the Gun Turret (0.052 against 0.082): its edge is marking several big bodies at once.
4. **"Sprayer under 0.6 of Laser and Tesla on swarm and mob" holds against the crowd's own gun only.** Sprayer / Laser on 12 Skitters 0.38; sprayer / Tesla on 5 Oozers 0.38. Crosswise it does not: sprayer / Tesla on the Skitters 0.61, sprayer / Laser on the Oozers 0.74 (the Laser is no mob gun). Two duels are written (Laser on the swarm fight, Tesla on the mob fight, margin 1 / 0.6).
5. **`Tools/LayoutLab/EngineStubs.cs` is stale in the project**: it has no `LevelEvent.BossCameo`, which `LevelSpecs.Crystal.18_20.cs` names since M1, so `Tools/LayoutLab` and the level-runtime draft's `Tools/WaveHash` no longer build against the project. This draft's WaveHash carries a corrected copy (`Tools/WaveHash/EngineStubs.cs`, one factory added). The project file is the Unity round's to fix.

## 1. `ConditionHealFactor` and its call

| File | Change |
| --- | --- |
| `Enemies/BossDefinition.cs` | `_conditionHealFactor` (`[Range(-1, 1)]`, default `RulesHealFactor` = -1), `ConditionHealFactorOr(rulesValue)`, statics `HealFactorOr`, `HealFactorProblem`; `OnValidate` warns on a bad factor **and now calls `BurrowPower.SurfacingProblem()`** for a burrowing boss (the mechanics report's open item) |
| `Enemies/EnemyDefinition.cs` | the same field for a level boss, `ConditionHealFactorOr` (a continent boss's data wins), `OwnConditionHealFactor` for the model, validation |
| `Enemies/Enemy.cs` | `Initialize` hands `Afflictions.Reset` `definition.ConditionHealFactorOr(rules value)`: one line, every life, no caller to forget. `SetConditionedHealFactor` stays for tests and labs (comment updated) |

An asset saved before the field exists reads -1 (the field's initialiser), so nothing changes for any creature until a factor is typed in. Levels 1–10: no film exists there.

## 2. Films in `RoleMatrix` and `StreamDuel`

- **New `Combat/RoleFight.cs`** (pure): the role matrix's reference fight on plain numbers. `ClearSeconds(Shooter, Body, count, spacing)` and `SingleUseShare(...)` (mine, roller). **New `Combat/RoleFighter.cs`**: one creature of such a fight on the game's own `Health` **and the game's own `Afflictions`**, a target like any other to `Hits.Deal`. So a film's pulses, the heal block and regrowth are played by the classes the game plays them with, not by a second copy.
- A source with a film aims as the tower does (the foremost body that wears none, else the foremost); between two shots the clock runs in steps of 0.1 s (films pulse, bodies regrow). A fight without film and without regrowth is counted in shots exactly as before.
- **`Editor/RoleMatrix.cs`**: `Source.Film` (from `TowerDefinition.ConditionAt`), `ClearSeconds` and the single-use branch of `GroupsOverHorizon` delegate to `RoleFight`; `BodyOf(enemy, scale)` (regrowth, pulse length, the creature's heal factor); `TraitsOf` uses the regrowth overload, so the bestiary and the checks see `Regrowing`. Its private `Group`/`Lead`/`Hit`/`Blast` are gone (they live in `RoleFight`).
- **`Editor/StreamDuel.cs`**: walkers are `RoleFighter`s; a film gun aims unconditioned-first, lays its film where a shot lands, and is credited every pulse (wherever on the road it lands); a regrowing stream knits back. `Stream` gained `RegrowShare`, `RegrowDelay`, `PulseSeconds`, `ConditionedHealFactor` (filled by `Stream.Of`). Without film and regrowth the code path is the old one (`clings` false; `Land` returns the same value).
- **`Editor/ProjectGenerator.Damage.cs`**: the `Regrowing` reference fight (3 Lichenhides, 2 apart, moving, margin 1.15, flagged) and two duels (`Laser` over `AcidSprayer` on 12 Skitters, `Tesla` over `AcidSprayer` on 5 Oozers, margin 1/0.6). **They name `AcidSprayer` and `Lichenhide`: take these hunks only once M2's assets exist, and run `CreateCombatRules` in the same step**, or `TheRoles_Hold_PerCoin` and `TheDuels_Hold_PerCoin` are red ("no creature", "an asset it names does not exist").
- **Proof the old numbers stand** (`Harness/EquivalenceTests.cs` against `OldFight.cs`, the old loop line for line): 5 damage profiles × 9 guns × 7 bodies × 7 groups × 5 health scales × 2 layers, more than 5,000 fights: **bit-for-bit equal**; mines and rollers on a standing queue: bit-for-bit equal.
- **The tests the brief asked for**: `TheSprayer_IsNotTheSwarmGun_NorTheMobGun`, `ThreeLichenhides_AreTheSprayers_PerCoin` (pure, typed numbers); in Unity the same rules are held on the assets by the existing `CombatRulesTests.TheRoles_Hold_PerCoin` and `RailgunDuelAssetTests.TheDuels_Hold_PerCoin` through the new rows.

Sprayer at level 1 (spec numbers), groups per 100 coins a second, mean over the health ladder (`build.sh report film`):

| Fight | Sprayer | Gun Turret | Laser | Tesla | Cannon | Railgun (40) |
| --- | --- | --- | --- | --- | --- | --- |
| Swarm, 12 Skitters | 0.0548 | 0.1528 | 0.1456 | 0.0893 | 0.1042 | 0.0172 |
| Mob, 5 Oozers | 0.0348 | 0.0492 | 0.0472 | 0.0910 | 0.0448 | 0.0129 |
| 6 Prowlers running | 0.0370 | 0.0632 | 0.0623 | 0.1538 | 0.0651 | 0.0136 |
| Tough, 1 Shard Crawler | 0.0519 | 0.0820 | 0.0790 | 0.0632 | 0.0448 | 0.0224 |
| **3 Lichenhides** | **0.0329** | 0.0273 | 0.0263 | 0.0211 | 0.0107 | 0.0044 |
| 1 Lichenhide | 0.0519 | 0.0820 | 0.0790 | 0.0632 | 0.0322 | 0.0133 |

## 3. Ledger rows

Every row sits behind a test on its own data, so a level without a regrower, a film, a regrowing plate or the perk computes what it computed.

| Row | Where | Rule |
| --- | --- | --- |
| **Regrowth** (`ConditionRule.BodyFactor` is now called) | `WaveLoad.Of` → `WaveLoad.RegrowFactor` | For a kind with `RegrowPerSecond > 0`: its body counts `1 + Σ` over every stretch between two gates of its road that no zone holds (`BalanceRules.RegrowHeldCells` = 4 cells either side, new, first value) of `min(1, share × (seconds alone − delay)) × RegrowSpreadShare`. With a film gun on the level's list the film's seconds (first level) come off each stretch. Level-15 shape (35 bare cells): ×1.5. |
| **Film damage** | `Ledger.Capacity`, `Leak.Dps` | A gun whose level has a film adds `bodies × ConditionRule.Dps(share, cap, mean body) × armour share × seconds`, bodies from the new `ConditionRule.BodiesUnderFilm` (road in reach plus the stretch walked in the film's seconds, times the density; never more than shots in one film's length; a queue: shots in one film's length). On a boss: one body, so at most the ceiling. No blast, no overkill. `PlanEvaluator`, `StrategyExecutor`, `CalibrationFit` get it through `Ledger.Capacity`. |
| **"Counter owned" boss rows** | `WaveLoad.Of` → `WaveLoad.PlateRegrown`; `EnemyStats.ArmourRegrowPerSecond`, `ConditionHealFactor`; `BalanceLedger.Stats` | A boss's `Regrow` powers (armour per pulse over the interval) are armour to strip again over its walk, at most one plate (first reading; the probe measures the boss). Once the level sells a film gun the regrown plate is times the boss's heal factor under a film (0 by the rules). The Railgun's row needs no code: regrown plate is armour, and `ArmourMix`'s bypass share never pays for it. |
| **Field Repair burst** | `PlanEvaluator` (after the siege and the drone), `FieldRepairRule`, `FieldRepairStats`, `SiegeState.RestoreDefenceGate`, `PlanWaveLine.FieldRepaired / FieldRepairs`; `BalanceLedger` fills `HeroStats.FieldRepair` from the ability the perk swaps in | With the perk owned and the hero up: `Fraction` of his gate's full health per use, one use per cooldown of the wave's length, only for damage that is there, each use paid from the purse. Apart from the drone's busy share. **The guns it mends are not modelled: the paper model has no gun wear.** |
| `InputHash` | | A boss's regrowing plate ("p"), and the rules of film and regrowth ("cling": `RegrowSpreadShare`, `RegrowHeldCells`, `ConditionPulseSeconds`, `ConditionedHealFactor`) enter the text **only when a film, a regrower or a regrowing plate exists**; Field Repair when the hero's data has it. No stored hash moves until the assets exist; then one restamp. This closes the mechanics review's L9 for these four rule fields (`WeakPointCancelRate` waits for round J). |

**Not done here:** `RouteKill` (the route model's own rate per gun and group) has no film term; `FinaleModel` does not call `BurrowRule`; the bots' Corrosion rule; the regrowth probe level and the calibration of `RegrowSpreadShare` and `RegrowHeldCells` (F2). A continent boss's dive regeneration is still not in the model (it never was; the finale probe measures it).

### Proof that levels 1–10 did not move (`Tools/WaveHash/run.sh`)

Base = the project's own `Balance/**`, `WaveScripts.cs`, `WaveTuning.cs`, `LevelSpecs/*`; new = the same with this draft's ten `Balance` files laid over them. Creatures from the project's 41 enemy assets, rules `BalanceRules.Default`. Per level: the composer hash of the level-runtime draft (every composed wave, 4 difficulties × every wave × 2 healths × both road counts), **and a ledger hash**: the same waves through `WaveLoad.Of` and `Ledger.Evaluate` on a fixed field (two roads, four gates, five guns: light, shell, fast fire, sky gun, bypassing slug), every wave line, every load and group, and **every gun's `Ledger.Capacity` at every level** on every load.

```
C1_01 5a07d0bed8e70289 ledger 6dc9133852868819    C1_06 d2a7b9a3d51feb40 ledger 592e24f2619da933
C1_02 8b546e09c58dbe58 ledger 2ce419e8a2e64e20    C1_07 2bebceda77b11d1f ledger 960e07248331ff20
C1_03 ff0af10143084aed ledger d7dfefac39950ec0    C1_08 1c53e1f3956151e3 ledger 969d89dcfa2e02aa
C1_04 375761f9c1ccaf98 ledger a8718a0dced7135a    C1_09 36c574b3b5044dc1 ledger f30f42ea20282fdc
C1_05 59d31e2f2d77784b ledger 3aebd2aca6eee0ac    C1_10 becbb528aef653dd ledger 0408f67847975f9d
```

**Base and new print the same ten lines** (`base.txt`, `new.txt`, `diff.txt` empty), and the composer hashes are the ten of the level-runtime README and of round M1. **The tool sees the new rows** (third argument): with a film gun on the field (`film`) and with the Skitter made a regrower (`regrow`), new differs from base on 10 of 10 levels while the composer hashes stay equal (`base_film.txt` / `new_film.txt`, `base_regrow.txt` / `new_regrow.txt`). Limits: the field is synthetic, not the levels' maps; `WaveTuning`'s solve itself runs in the editor (it bisects on `Ledger.Evaluate`, which is what is hashed); `Leak`, `PlanEvaluator` and `InputHash` are held by reading (every new line is behind `ConditionShare > 0`, `RegrowPerSecond > 0`, `ArmourRegrowPerSecond > 0` or the perk) and by M2's own MD5 check of the wave assets after the merge. `LevelSpecs.All` holds levels 1–10 today (11–20 are `CrystalDrafted`).

## 4. `BurrowSignature` and the surfacing spots

- **`Levels/LevelDefinition.cs`**: `_burrowSpots` (`Vector2Int[]`, cells of the level's rocks and cracks) and `BurrowSpots`. Data only; empty on every existing level.
- **`Bosses/BurrowSignature.cs`** (the brain is untouched): in `Begin` it lays the level's spots and the gates along the main road once (`BurrowSpots.Along`, the last gate's progress by the same measure) and builds the `BurrowReach` from `BurrowPower`. A signature burrow on a level **with** spots asks `BurrowTarget.Plan(spots, Enemy.PathProgress, last, window.Break, lastGateProgress, reach)`: cancelled → it roars and walks (the existing "nowhere to go" path); else it travels to the spot (the existing destination route, no tower target, so no throw) and raises `SurfaceAnnounced(where, seconds)`. After the breakout the `WeakPointWindow` opens (`ExposedSeconds`, full bar, `WindowBreakShare`), a mine's stun extends it, `Enemy.DamagedBy` feeds it, `Always` ticks it. `Window` is public for the view.
- **A level without spots plays exactly as today** (`known` false: every new line is skipped).
- **Compiled, never run.** To check in Unity: `Enemy.PathProgress` against the spots' progress (both along `MainRoad`; the boss re-enters the road at `ReturnToRoadShare`), that the destination route reaches a spot beside the road, and that no throw on a known spot is wanted (the spec keeps the throw; with a spot as the destination there is no tower to throw. If the throw must stay, pick the nearest standing tower to the spot as `target` in the same block).
- **Left for round J**: the spots in `LayoutSpec` / the generator / the recon view; `SurfaceAnnounced` lifted to `ContinentBossBrain` when `BossCueView` is built (it is on the signature now, the brain was not touched); the rig's fall without base damage; the cameo's body; `FinaleModel` calling `BurrowRule`; whether cameo damage carries over.

## 5. The roller formula

`RoleMatrix.GroupsOverHorizon` → `RoleFight.SingleUseShare`: on a group that moves a roller touches a creature for its width over the **difference** of the speeds (was the sum); no faster than the group → it reaches nothing; a standing queue is unchanged to the bit. Dated test: `S5FollowupTests.ARoller_IsWeighedByTheSpeedItClosesAt_SinceTheRulingOf20261128` (and `ARollerNoFasterThanTheGroup_NeverReachesIt`). The only existing test on these numbers is `CombatRulesTests.NoHelper_ReplacesARole`; it asserts no figure and stays green by the harness's numbers (a roller clears at most 1.43 groups per 100 coins in its one pass, 100 coins of Gun Turret 3.8 to 53 over the 120 s horizon), so it was not edited.

Groups per 100 coins, one pass (`build.sh report rollers`):

| Fight | Lava Ball old → new | R.A.T. (ram 10, 2.0, 110 c) old → new | Ground drone asset (30, 1.1, 80 c) old → new |
| --- | --- | --- | --- |
| Swarm, 12 Skitters moving | 1.43 → 1.43 (kills all either way; contact 0.47 → 3.0 s) | 0.51 → **0.91** | 1.25 → **0** (never catches them) |
| Mob, 5 Oozers at a gate | 0.64 → 0.64 | 0.10 → 0.10 | 0.75 → 0.75 |
| Tough, 1 Shard Crawler standing | 0.21 → 0.21 | 0.03 → 0.03 | 0.25 → 0.25 |
| Fast, one runner (62 body, 1.4) | 0.63 → **1.43** | 0.10 → **0.54** | 0.53 → **0** |
| 6 Prowlers running | 0.62 → **1.43** | 0.09 → **0.65** | 0.51 → **0** |
| 3 Lichenhides moving | 0.16 → **0.31** | 0.03 → 0.05 | 0.15 → 0.69 |
| a file of 30 Fire Larvae | 1.43 → 1.43 (contact 0.51 → 2.0 s) | 0.25 → **0.91** | 1.25 → **0** |

Reading: the Lava Ball now kills anything up to a Prowler in one pass (it is capped at "the whole group", 1.43 per 100 coins); the R.A.T.'s ram rates 2 to 7 times higher on what runs. Its gun is still not in its source, so the matrix under-rates it; the worth-per-coin gate of `RollerTests` (escort 20 s) is the fuller reading. The ground drone as the asset still has it (1.1) correctly rates zero on anything faster until M2 sets 2.0.

## 6. COMBAT_RULES text

`Docs_sections/COMBAT_RULES_S5_section.md`: the Piercing row (bypass) and the Acid row, the bypass paragraph with the three duels, the "not an exception" sentence, a new subsection on films, heal block and regrowth (game and model), the Corrosion role and the sprayer's two duels, the Regrowing column with harness figures (to regenerate), the roller ruling, Field Repair.

## Unity-round steps

1. Re-check `BASE_HASHES.txt`; copy the 4 new files, apply the patches (three-way where a hash moved). Take the `ProjectGenerator.Damage.cs` hunks only when `AcidSprayer.asset` and `Lichenhide.asset` exist.
2. Let Unity import (new `.meta` for `RoleFight.cs`, `RoleFighter.cs`, `FieldRepairRule.cs`, `FieldRepairStats.cs`, the two test files).
3. `ProjectGenerator.CreateCombatRules` (the Regrowing row, two duels), then `balance_pipeline.sh roles` for the matrix; put the regenerated figures in the COMBAT_RULES section.
4. Run: `S5FollowupTests`, `S5FollowupEditorTests`, `CombatRulesTests`, `RailgunDuelAssetTests`, `ConditionRuleTests`, `AfflictionsTests`, `Round87Tests` and the other `StreamDuel` readers, `TowerRolesTests`, `Round83Tests`, `WaveFormulaTests`, `ContinentFinaleTests`, `BurrowTargetTests`, the boss PlayMode smoke (Gravemaw on a level without spots must play as before).
5. Solve all waves again and compare the MD5 of the wave and level assets of 1–10 with `rM1/md5_wl_before.txt` (expected identical). Restamp the calibration once the sprayer, the Lichenhide or `Ability_FieldRepair` are in the campaign model (the hash moves then, by design).
6. Decide findings 1 to 4; fix `Tools/LayoutLab/EngineStubs.cs` (finding 5).
7. Round J: the spots on level 20's spec and in the generator, the cue view, `FinaleModel` with `BurrowRule`.

## Files

New: `Combat/RoleFight.cs`, `Combat/RoleFighter.cs`, `Balance/FieldRepairRule.cs`, `Balance/FieldRepairStats.cs`, `Assets/Tests/EditMode/S5FollowupTests.cs`, `Assets/Tests/EditMode/S5FollowupEditorTests.cs`.

Modified (base md5 in `BASE_HASHES.txt`): `Enemies/BossDefinition.cs`, `Enemies/EnemyDefinition.cs`, `Enemies/Enemy.cs`, `Editor/RoleMatrix.cs`, `Editor/StreamDuel.cs`, `Editor/ProjectGenerator.Damage.cs`, `Balance/WaveLoad.cs`, `Balance/Ledger.cs`, `Balance/Leak.cs`, `Balance/BalanceStats.cs`, `Balance/BalanceRules.cs`, `Balance/InputHash.cs`, `Balance/ConditionRule.cs`, `Balance/PlanEvaluator.cs`, `Levels/BalanceLedger.cs`, `Bosses/BurrowSignature.cs`, `Levels/LevelDefinition.cs`.
