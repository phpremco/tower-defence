# S5 spec – architecture critique

2026-11-27. Read-only review of `Tools/PlayTest/S5_spec.md` against the code. Nothing was run.

## The three unverified items

- **Roller direction: with the creatures, to the base.** `RoadCorridor.AddRow` stores `Segment.Next = i` over waypoints that run spawn to base; `PlacementController` (line 1007) hands that to `PathObject.Initialize`. The Lava Ball already does what the script asks of the R.A.T.
- **Tesla display name is "Tesla"**, not "Tesla Coil": `Resources/Localization/en.data.txt` (`data.tower.Tesla.displayName`), written by `ProjectGenerator.World.cs:125`. A generator string change, no id change.
- **748 is real but will not survive the spec.** `FinalePlan.CrystalPlainsResearchBudget = 748` = 6 towers x 96 + 172, and the six are already `CrystalRoster` (Tesla and Railgun included). `Round66Tests.CrystalPlains_BudgetIsItsShareOfWhatItOpens...` asserts the constant equals tiers 1-3 of every continent-0 upgrade. A seventh tower breaks that test.

## Blockers

**B1. `ForwardDefenceSpec.Flip` is not a mirror, and round A ships level 7 on it.**
- `LayoutChecks.CheckRoad` (line 83) rejects any road that does not enter at `X == 0` and end at `Width - 1`.
- `RoadGenerator` draws air routes from west corners (lines 489-490) and `StartsNearSouthCorner` tests `X == 0`.
- Wide roads put the extra row right of travel (`LayoutGeometry.RightOf`, `RoadCorridor.ShiftedWaypoints`). That is chiral: a mirrored road widens on the other side, so kill-zone counts, second-line pockets and emergency spots move a row.
- Fix: put `Flip` in `RoadGenerator.BuildForward` as a transform of the finished `RoadLayout` (cells, gates, nests, air routes, corridor rows), and give `LayoutChecks` one `BaseEdge` value instead of the east test.
- Prove it in pure `dotnet` first: Shard Ridge mirrored gives the same kill-zone, second-line and road counts. Then build level 7. Level 8 is unflipped and is the safer first map.

**B2. Research budget: "nothing else moves the totals" is wrong.** The Acid Sprayer's three `UpgradeDefinition`s change:
- the constant (about 844), the `BalanceSheet.Continents` comment and the Round66 test;
- the RP per level quoted in §1.2 (7 / 9 / 12);
- `ExpectedUpgradeBonus`, and so every ledger band from level 1.
- Fix: decide before round A, either derive the budget from the tagged upgrades or raise it now. Otherwise levels 7-15 are balanced on a budget that jumps in round F.

**B3. Round F is four systems plus a balance pass.** It holds balance 11-13, Field Repair, Regrowth and Lichenhide, condition damage with heal block, the sprayer and its ledger maths. The spec's own risk ("calibrate `RegrowSpreadShare` on one probe level before 16-19") has no round. Split it:
- move Field Repair to D (bots only, light);
- F = Regrowth, condition and sprayer runtime and views;
- new F2 = ledger rows, `StreamDuel`, a regrowth probe level and the bot's Corrosion rule;
- G does not start before F2 is green.

**B4. Re-centring `DifficultyScale` in round L undoes rounds B-J.** The scale multiplies every walk-in (`WaveFormula`, line 47). Moving it at the end shifts all 20 levels, the six Remco has played, and every start-money pin measured meanwhile.
- Fix: freeze `DifficultyScale` for S5 and carry differences in each level's scalar.
- If a re-centre is wanted, do it once before round A, together with the calibration restamp and the red grace gate.
- Twelve rounds of "EditMode green but the known grace gate" trains everyone to ignore a red test. Fix it or `[Ignore]` it with a reason.

## Should-fix

**S1. Do not widen `ITargetable`.** `ApplyCondition` and `IsConditioned` on the interface break every fake in about ten test files. The house style is a side interface (`ISourcedTarget`, `IHitBudget`, `IFamilyMember`): add `IConditionable` in `Game.Combat` and let the `Projectile` test `is IConditionable`.

**S2. Heal block: a bool and a factor disagree.** The spec has `Health.HealBlocked` (bool) and `CombatRules._conditionedHealFactor` (0).
- Pick one: `Health.HealFactor` (float, 1 by default) set by `Enemy`, read in `Heal` and `RestoreArmor`.
- `Health` is shared by towers, Spencer, drones and the base, so add a test that `Refill` and `Extend` ignore it.
- `Enemy.Initialize` must clear the condition on pool reuse, next to the slow reset (lines 237-238).

**S3. Heal block changes five boss fights and the model does not say so.** CrystalWarlord walks in levels 12-20 and AcidEmpress in 14-19. One 120-coin sprayer switches off `BossAbilities` armour regrowth (line 362) and dive regeneration (`ContinentBossBrain`, line 1212).
- `MechanicLossSeconds`, `FinaleModel` and `BossDifficultyHealth` were tuned with those mechanics on.
- Add a per-boss resistance in data (`BossDefinition.ConditionHealFactor`) or a ledger row; otherwise model and game drift on every boss wave from 16.

**S4. Tick the condition in pulses.** Ticking through `Hits.Deal` every frame raises `DamagedBy` every frame for each of 30 marked creatures. That feeds damage numbers, `HitReaction`, `DamageTally` and the regrowth reset.
- Pulse through `Cadence` (0.25-0.5 s). It is then frame-independent for the 0.2 s probe steps.
- Pass `splash: false`, so a hidden boss is not burnt underground.

**S5. `Enemy.cs` is 833 lines and gains two more states.** Put the slow, the condition and the regrowth in one pure `Game.Combat.Afflictions` (or `StatusEffects`) owned by `Enemy`, with one `Tick(dt, Health)`. Two more field groups breaks rule 3.

**S6. Three copies of the condition rule.** Runtime (`Enemy`), `Ledger` and `StreamDuel` (role scenarios) each need condition and regrowth.
- The spec names only the ledger; without `StreamDuel` the "Corrosion wins its scenario" test cannot run.
- Put the arithmetic in one pure static (as `ArmourMix` did) and call it from all three.
- `InputHash` must add the new fields only when non-zero, as it does for `SplashTargets`, or every stored hash changes.

**S7. `CombatRules.TraitsOf` needs a sixth argument for Regrowing.** There are 10 call sites, plus `RoleMatrix.TraitsOf` and `GraceWindows`. Add an overload and keep the old signature. `TryScenario` finds by single trait, so `Regrowing` needs its own `RoleScenario` and a `GraceWindows` row; the spec's "regrowth row in `GrowthWindow`" is a second mechanism for the same thing. Use the existing grace and fall windows.

**S8. Wide Slash needs no sort and no new API.** `TargetRegistry.FindBest(origin, range, mask, except, exceptCount)` already exists: call it N times with a small cached except array. No `List.Sort`, no allocation. `HeroPerkModifiers` has a two-argument constructor and a `None` value; add the fields with defaults so `From` stays the only builder.

**S9. Field Repair: the slot rule is more surface than needed.**
- Slot is the array index today (`Commander.BuildAbilities`, `AbilityAt`, `AbilityUsed(int slot, ...)`, HUD, input). `_slot` plus "last unlocked wins" changes that for every reader.
- Cheaper: `HeroAbilityDefinition._upgradedBy` on `Ability_GateRepair`; `BuildAbilities` swaps the definition at the same index when the perk is owned.
- `HeroAbilityEffects.Apply` and `CanApply` have no `StructureRegistry` argument, and `IStructure` has only `Repair(amount)` and no maximum. Add `IStructure.RestoreShare(float)` or route through `IGuardable.Restore`.
- "Paid only when something was repaired" belongs in `CanApply`.

**S10. R.A.T.: cut `_travel`, watch relative speed.**
- The enum is unused surface: both rollers go with the creatures. Add it only if Remco picks "against" (Q3).
- At speed 0.9 beside creatures at 0.7 a body stays in ram contact about ten times longer than with the Lava Ball. Its value is a function of relative speed; the asset today is 80 coins at 1.1.
- Add a `PathObjectTests` case for worth per coin against slow and fast files.
- Reuse `PathObjectLook.GroundDrone = 4` instead of a new `Rat = 8`.
- `PathObject.Update` switches on kind; keep the gun as a pure `RollerGun` called from `UpdateRoller`, as the spec says.

**S11. Gravemaw: `ExpectedGatesBypassed` is a typed-in copy of the layout.** Derive it in `FinaleModel` from the level's gate shares and the 25 % threshold, or assert it in the finale probe.
- Raise `SurfaceAnnounced` on `ContinentBossBrain` or `IBossSignature`, not on `BurrowSignature`, so `BossCueView` serves the later bosses.
- `Tally.Top(StillStanding)` needs the "ahead on its own road, 6-22 cells" predicate cached, not a new lambda per burrow.

**S12. `LevelSpecs.Crystal.cs` is 498 lines for six levels and a named collision file.** Fourteen more make about 1,700 lines that every level round edits.
- Split into partials per block (`LevelSpecs.Crystal.07_10.cs` and so on) in round A.
- The same goes for `ProjectGenerator.Story.Crystal.cs`.
- Twelve `ContinentPalette` cases: check that it is a data table and not a switch.

**S13. `LongGunReach` must come before the Railgun is sellable, not only before level 13.** `CrystalRoster` is one list for the continent; anyone who owns the Railgun replays levels 1-12 with a reach of 6. Run the check as a report over all existing forward maps in round D and decide what a replay may break.

**S14. Plan search.** "At most four tower types" is not in the code (`PlanSearch` has no such cap). It must land before level 9, when the fifth ground gun appears, not at the sprayer. Cap by role: one gun per role the level's traits ask for.

## Nits

- `_prefersUnconditioned` belongs on `TargetRegistry.FindBest` as a predicate or a second pass, not inside `Tower.FindTarget`; state the fallback when every body in reach is marked.
- `IHitBudget` does not know pending condition damage, so beams overkill marked bodies. Accept it and note it.
- `MaxRoadLength` 141 to 165: check `MaxNestShare`, the screen fit (`ScreenHalfX`) and the `OverviewFraming` tests at 165.
- `TowerRole.Corrosion = 7` and `EnemyTraits.Regrowing = 64`: appended, save-safe. `HeroAbilityKind` already promises Field Repair in its comment.
- `ContinentFinaleTests` stays on C1_06 until round K; say so in the test name so nobody "fixes" it early.
- Check `HumanRampPerLevel`: its parameter is named `continentIndex` (`BalanceRules`, line 339) while the spec reads it per level.

## Build order, revised

- Pre-A: restamp the calibration, fix the grace gate, decide the budget (B2), freeze the scale (B4).
- A: level 8, then `Flip` proven in `dotnet`, then level 7.
- B: as written, plus the plan-search cap.
- D: add Field Repair.
- F, F2: as in B3.
- L: no re-centre. Checks and docs only.
- The rest stands. Systems precede their levels and each round is playable.
