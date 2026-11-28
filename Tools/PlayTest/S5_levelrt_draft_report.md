# S5 draft: level runtime for Crystal Plains 11–20 (written outside Unity)

2026-11-28, **revised the same day after the code review (`REVIEW.md`) and the curator's eight rulings: see "Review fixes" below, which wins over anything older in this report.** Working copy: `C:\Users\remco\TowerDefenseWorkers\levelrt_draft\` (a copy of `draft_11_20`, which is a copy of `Assets/_Project/Scripts` and `Tools/LayoutLab`; further project files mirrored at their own relative paths). Nothing in the project was touched except the copy of this report. **Unity was not run. Nothing here was compiled by Unity, no still was taken, no bot played.**

What is proven and what is not:

| | State |
| --- | --- |
| Pure wave model, three fronts | **Compiled and proven with dotnet.** Waves of levels 1–10: byte-identical to the project (hash, see 1; re-run after the review fixes). 9 tests pass in `Tools/LevelRtLab`. |
| `LevelEventSchedule` (Whiteout, SupplyDrop, Quake), `RouteSchedule`, `RouteWindow`, `SupplyDrop` | **Compiled and tested with dotnet** against engine stubs (14 tests pass, four of them new with the review fixes). The same files compile in Unity only if the stubs match the engine, which they do for the few members used. |
| Layout generator (`RoadLayout.Liquids`, flip of plateaus and liquids, the centre map, the road length cap per spec) | **Compiled; LayoutLab passes on all 20 levels**: 19 fingerprints equal `draft_11_20`'s, C1_16 is new on purpose (ruling 1); levels 1–10 equal the project's own LayoutLab; lint passes, the three flips are proven. |
| Composed waves against the road windows (levels 17, 19) | **Compiled and run with dotnet** (`Tools/WaveHash/routes`, new): no gate spawn on a closed road on any difficulty. |
| Everything that names `UnityEngine`/`UnityEditor` beyond that (controller, spawner, validator, generator, views, UI, shader, the probe bots) | **Not compiled.** A compiler pass over the changed files (types unresolved) found no syntax error and no duplicate member or local. Marked "needs Unity verification" below. |

`BASE_HASHES.txt` lists, for every file of this copy that is new or differs from the project, the md5 of the project file it is based on (taken 2026-11-28; the project's `Scripts` tree was then identical to `draft_11_20`'s base). `_patch_levelrt/p1 … p7` are the edit scripts in order, `p8a … p8g` those of the review fixes: every change to an existing file is an exact-text replacement there (files this draft created are edited in place). `_patch_levelrt/base_hashes.py` checks the list for drift and writes it again.

## Review fixes (2026-11-28)

Base drift before the fixes: **none** (`base_hashes.py`: every listed project file still has its recorded md5, no "new" file exists in the project). No file is shared with `mechanics_draft` after the fixes either (65 files here, 70 `.cs` there, intersection empty).

| Ruling | What was done | Proof |
| --- | --- | --- |
| **1. Centre base (H1)** | The base keeps **one front**. C1_16's east road no longer ends on the base: it comes down the east rim, along the south rim (its two gates), up the basin's west side, east under the base and turns north **onto the west road five cells before the base** (`(17,11)`, base `(22,11)`). Both roads still wind clockwise into the middle; the base stands at the map's centre as before. `JoinAtCentre` is gone: a centre map joins its second road like every map of two roads (`JoinAuthored`) and only keeps `BaseEdge.Centre` (place check, flight routes from two corners). `LayoutChecks.CheckCentre` now asks the east entry and **4 to 8 shared cells** (`CentreSharedMin/Max`). **`RoadsMeetAtBase` and the zero set-back are removed: `LevelVisualBuilder.cs` is byte-identical to the project again** (dropped from `BASE_HASHES`). Facing, turret sides, drone docks, hero post, the validator's doorstep rule: unchanged code, one road into the base. The second line's east pocket moved to `(13,8)-(15,9)` (it lay beside the removed leg, and its first new place was within 4 cells of the base); the bog under the new road moved to the basin's floor east of the base; `FrontGround` second front 38 → 49 (LayoutLab's count). | `LayoutLab -- all`: C1_16 attempt 0, no error; `map C1_16` drawn and read. Levels 1–10 fingerprints equal the project's (project's LayoutLab built out of tree). Wave hash: only C1_16 moved (`02c67807…` → `5ffbc975…`, the front's ground). `LevelRtAssetTests.EveryGroundRoad_ReachesTheBaseFromTheSameSide_TheCentreMapIncluded` runs `LevelValidator.ValidateLayout` on the level once generated (**Unity**). |
| **2. Whiteout (H2)** | One gate: **`LevelContext.PreviewWave`** (`NextWaveHidden ? null : NextWave`). Read by `WavePreviewView`, `FrontLeanMarkerView`, `LevelStoryListener` (their own `NextWaveHidden` clauses are gone), by `LevelController.PublishRoutes` (it now takes the wave: the starting wave, or `PreviewWave` for the countdown, so **no flight route of a hidden wave** is drawn; the routes appear when the wave starts), by `BotRun.Preview`, and by the probe: `LedgerView.Ahead` (set every bot tick: 0 under a squall, else `Horizon`) replaces `Horizon` in the three look-ahead loops (`Cover`, mines, `ThreatWeight`) and `GuardRearRift`'s foresight stops at a hidden wave too. Only the controller still reads `NextWave`. | Not compiled. `WhiteoutBlindBotTests` (PlayMode, new): `BotRun.Preview`, `PreviewCount`, `PreviewTraits` empty while hidden, back after. `LevelRtAssetTests.ASquall_HidesTheNextWave_ThroughTheContextsOneGate`. Levels without a whiteout: `PreviewWave == NextWave` and `Ahead == Horizon`, so nothing moves (by reading). |
| **3. Preview chips (M1)** | Chips shrink **only when the wave lists more than seven entries** (`FullSizeChips = 7`, the old `MaxChips`). A wave of seven or fewer runs the old rule to the letter: scale 1, folded into "+N" past seven. `ScriptLint.HudPlaces` 6 → 8. | By reading: for `_entries.Count <= 7` every expression equals the project's. Lint passes at 8. Still needed in Unity: the 720p still of a synthetic wave of 8. |
| **4. Supply pod (M2)** | `LevelEvent.Problem` refuses a drop whose span reaches the **last two waves** (`DropFreeLastWaves`; an open end counts). `LevelEventSchedule.End(won)`: on a win every pod still on the clock lands at once, marked or not, and the controller pays it out as any landed pod; a lost level pays nothing. `SupplyDropView` hides a falling pod on a lost level and gives a second pod its own body (L4). | dotnet: `ASupplyDrop_InTheLastTwoWaves_IsRefused`, `APodInFlight_IsPaidOutWhenTheLevelIsWon_AndLostWithALostLevel`, `EventsOfEverySpec_AreSound…` (level 15: wave 19 of 32). |
| **5. Closed roads (M3, L8)** | `RouteSchedule.PathFor` returns the **first open main road** (the schedule gets the level's main roads from `FrontSplit.Roads`), `NoRoad` when none is open, never a closed one; the controller sends every source through it and drops (with an error) a spawn that has no road. **Nests and pools:** `OffRoadRoute.Build/NearestRoadCell` take the schedule and skip the cells of a closed road (`RoadCorridor.PathOf`, new); `EnemySpawner` passes it for every walker that starts off the road (flyers fly as ever). **Validator:** `RouteChecks` refuses a window on the level's first main road (the side roads walk its last cells, which also makes "a side road's own cells" exact), and its wave check now counts gate groups, a boss entrance, nest groups (named nest or any nest of the element) and pool groups whose way joins the closed road. **Bots:** `FreeSpot` (every build goes through it) skips a spot whose road is closed on the wave being fought and on the next (`RouteSchedule.IsOpenOn`, the same schedule). | dotnet: `ASpawnForAClosedRoad_NeverTakesAClosedRoad`, `IsOpenOn` asserts. **`Tools/WaveHash/routes` (new): every composed wave of C1_17 (5219 gate spawns) and C1_19 (5015), four difficulties: 0 on a closed road** — the reviewer's expected first-generation errors do not occur for gate spawns. Nest and pool joins need the map as built: `RouteChecks` in Unity. |
| **6. `ApplyLook` (M4)** | `LookSpec`'s eleven numbers are `float?` (unset by default); `ApplyLook` writes only those the look sets, so a look of colours keeps the tint's sun, fog, bloom and grading. A look that means zero still writes 0.001. | Specs compile in all three dotnet tools; `ApplyLook` itself not compiled. Note: a level whose look never wrote `Contrast`/`Saturation` used to get 12/8 and now keeps its tint's values. |
| **7. `BossCameo` (M5)** | `LevelEventSchedule.HasBehaviour(kind)` (false for `BossCameo`) and `Pending(events)`. `LevelValidator.Warnings(level)` names every such event; the generator logs it as a `[Validator]` warning after a level's waves. Tests assert the pending kinds equal **the known pending set `{BossCameo}`** (`KnownPendingKinds`, marked PENDING the mechanics merge, no `[Ignore]`): they fail when a new kind without behaviour appears and when the mechanics round implements the cameo without emptying the list. The cameo is level 20's **wave 33** (`DrillCameoWave`); the mechanics README's "wave 10" (and D6 in `S5_decisions.md`, which still says wave 10) is stale by the curator's ruling. | dotnet: `EventsOfEverySpec_AreSound_AndOnlyTheKnownKindsWaitForBehaviour`. Unity: `LevelRtAssetTests.TheValidatorWarns_OfEventKindsWithoutBehaviour_AndOnlyOfTheKnownOnes`. |
| **8. Low items** | **L1** `WriteRoutes` writes `RouteWindow.DefaultColor` for an empty colour. **L2** `VisualTheme.GlowFor(own)`: the material, the pool, the formation light, the sparks and the crystal remains (`EnvironmentInstancer.UseDecorGlow`) all take the level's decor hue; without a decor glow it returns its argument (levels 1–10 untouched). **L3** `LevelWeatherView` takes the fog as it finds it when a squall starts, writes it only while it holds it and restores exactly that when the air is clear and in `OnDestroy`. **L4** `SupplyDropView` builds its pod with `PlaceholderVisuals.CreatePrimitive` (the project's placeholder builder, as `ProjectileView` does; no direct `GameObject.CreatePrimitive`). **L5** `CameraShaker` stops the rumble when the level is over. **L6** `CopyOf` restores the copy's name after `CopySerialized`. **L7** `LayoutChecks.MaxRoadLength` is **141 again**; `LayoutSpec.MaxRoadLength` (default 141) lets a level ask up to `LongestRoadLength` (165). No level asks: the longest draft road is 137. | LayoutLab all 20 pass at 141. The rest not compiled. |

**Not fixed, on purpose.**
- **L9** (known red tests, the string `hud.preview_hidden`): the Unity round's, as before. Add to that list: `RoundATests` if it asserts the old `CheckCentre` messages, and any test that reads `LevelEventSchedule.End()` or `RouteSchedule`'s old `fallbackPath` argument (none in the project today).
- **L10** (`RouteTiming`'s public fields): left; it follows `LevelStartEnergy` and the generator writes the fields by name.
- **The skilled bot's long memory.** `AirReserve` and `SplashReserve` scan the whole ledger for the next raid or crowd to save for. That is the bot "knowing the level" from earlier plays, not the preview, and a squall does not gate it. If the curator wants a squall to blind that too, it is one more use of `LedgerView.Ahead`.
- **A sealed road's air spots.** `FreeSpot` does not know the tower, so a sky-gun spot beside a sealed road waits as a ground spot does. Small; say so if it shows in the probe.
- **C1_16 by eye.** The east road's south-rim leg ends two columns from the west road's entry leg on the same rows (`x` 8–9 free). `CheckSpacing` accepts it; a still must show whether it reads as two roads.
- **Measured balance.** Nothing was played. C1_16's second road is 72 cells to the base (was 84) and its `FrontGround` changed: its bot rows, when they exist, start from this map.

## 1. Three fronts in the wave model

**Design.** The second road's path index still comes in with every call (about a hundred call sites keep their signature). The roads after it ride on the script, like `FrontGround` already does: `WaveScriptSpec.ExtraRoads` (path indices, the third road first; empty on every level of one or two roads). Inside, lanes, shares and leans are arrays over any number of roads; `MainRoads` names three (`Third = 4`, `All`), a fourth would only need a name.

| File | Base | Change |
| --- | --- | --- |
| `Balance/MainRoads.cs` | modified (draft added `Third`, `All`) | comments only |
| `Balance/WaveScript.cs` | modified | `ExtraRoads`; `BossRoute.ThirdRoad = 3` (appended); `LeanPlans` key is now `(long Rule, long Wide)`, `Wide` zero on one or two fronts |
| `Balance/WaveLean.cs` | modified | `EvenOf(fronts)`: 0.5 for one or two, `1/n` above |
| `Balance/WaveGrammar.cs` | modified | `RoadCount`, `EveryRoad`, `RoadAt`; `RoadsOn` returns every road where it returned `Both`; `DefaultRoads` gives the side roads the second road's turns one after the other; `LeanOn` takes its runs over all fronts (`lane = leaning / run % fronts`), heavy share = even share + lean × ground share (held to 1 above two fronts); `RaidGroundLean` clamps to the last front |
| `Balance/WaveComposer.cs` | modified | `LanesOf` adds the extra roads; a wave leans only when it walks every road of the map; `LaneDeal` gives the heavy lane its share and the others the rest alike; a boss may take `BossRoute.ThirdRoad` |
| `Balance/FrontLedger.cs` | unchanged | already N fronts (arrays by `geometry.Fronts`); proven by a test, not changed |
| `Levels/RoadSchedule.cs` (script validator) | modified, **not compiled** | a road the level has not (`Third` on a level of two) is an error |
| `Editor/LevelSpecs/LevelSpecs.Crystal.11_14.cs` | modified | level 14: `ExtraRoads = { LayoutChecks.ThirdRoadPath }`, TODOs removed |
| `Balance/Layout/LayoutChecks.cs` | modified | `SecondRoadPath = 3` beside `ThirdRoadPath = 4` (one constant, no logic) |

**Rules chosen (curator may overrule).**
- Lean on three fronts: heavy front `1/3 + lean × ground`, the two others half of the rest each. Level 14 as written: Medium 0.43, Hard 0.53, Psycho 0.63 on the largest front; runs go front 1 → 2 → 3.
- A level keeps **two flight routes**. `AirRouteFronts` may now name front 2; the front no route crosses is never under a leaning raid. A third flight route would change the fixed path numbering (1 and 2) and was not built.
- The default flank (Easy, where nothing leans) still comes down the **second** road alone, as on a map of two fronts.
- `SplitFrontWalkers` / `SplitFrontBoss` (the solver's factors for a split map) were measured on two fronts and are used unchanged for three: first value, the bots decide.
- A wave the level writes onto fewer roads (`RoadPlan`, level 14 waves 1–4) does not lean, as before.

**Proof of byte-identity** (`Tools/WaveHash`, a dotnet harness; the composer is pure):
```
dotnet build Tools/WaveHash/base -c Release -o Tools/WaveHash/base/out     (compiles the PROJECT's Balance, WaveScripts, LevelSpecs)
dotnet build Tools/WaveHash/new  -c Release -o Tools/WaveHash/new/out      (compiles this draft's)
dotnet <out>/WaveHash.dll "C:\Users\remco\Tower defense\Assets\_Project\Data\Enemies"
```
Per level one FNV-64 over every composed wave: 4 difficulties × every wave × health 1 and 0.37 × the road count as built and the other one forced; every group (creature, count, path, source, nest, interval, delay, stagger), the wave's multiplier, pattern, beats, surprise, roads, lean path and share, plus the grammar's surprise waves, solver peaks, `RoadsOn`, `LeanOn`, `RaidLeanOn`, `RaidGroundLean`. Creatures are read from the project's 41 enemy assets (read-only), rules are `BalanceRules.Default` (what `BalanceSheet.Rules` is).

```
C1_01 5a07d0bed8e70289   C1_06 d2a7b9a3d51feb40
C1_02 8b546e09c58dbe58   C1_07 2bebceda77b11d1f
C1_03 ff0af10143084aed   C1_08 1c53e1f3956151e3
C1_04 375761f9c1ccaf98   C1_09 36c574b3b5044dc1
C1_05 59d31e2f2d77784b   C1_10 becbb528aef653dd
```
Base and new print the same ten lines (`Tools/WaveHash/base_final.txt`, `new_final.txt`; base rebuilt from the project at the end of the work). Levels 11–13 and 15–20 of the draft also hash as they did before the change; only C1_14 moved (`5de4e90d…` → `01d6607b…`), which is the point. After the review fixes C1_16 moved too (`02c67807…` → `5ffbc975…`: its second front's ground, ruling 1); base and new were rebuilt and re-run then. Limits of the proof: the calibration asset's rule overrides are not read (defaults are), and the solver's healths were not re-solved (the composer does not depend on them; the peaks do and are in the hash).

**Tests** (`Assets/Tests/EditMode/LevelRtThreeFrontsTests.cs`, pure, runs in Unity and in `Tools/LevelRtLab`): two roads counted and named as before; every wave of a three-front map walks all three; an even wave deals each loose kind in thirds (±1); the lean takes its runs over all three and the heavy front's threat share meets the plan; a small front leans by its ground; a `RoadPlan` wave on two of three leaves the third empty and does not lean; three roads that are no fronts take turns; a boss on the third road; `FrontLedger.Loads`/`GroundPressure` on three fronts.

**Unity round must do and check.** Run `WaveGrammarTests`, `Round88k/m/n` tests (expected green: signatures unchanged). `Round88mTests` reads `FrontGround[0]` and `[1]` against the level as built: add the third for C1_14. `LevelRtAssetTests.ExtraRoads_…` holds path 4 to the level. Still of the next-wave strip on C1_14 (three road rows: `RoadSplitStrip.MaxRows` is already 3, row height 24 px at 1080p: check it reads at 720p). Bots: nothing measured.

## 2. `RouteSchedule` (17's sealed road, 19's falling span)

**Naming.** The project already has `Game.Levels.RoadSchedule`, a static validator of a script's `RoadPlan`. The runtime is `RouteSchedule` as the spec names it; both files say so.

| File | State | What |
| --- | --- | --- |
| `Levels/RouteWindow.cs`, `RouteTiming.cs` | new, dotnet-tested | data on the level: `_pathIndex`, `_opensAtWave` (0/1 = from the start), `_closesAtWave` (0 = never), `_perDifficulty[]` (`Difficulty`, `OpensAtWave`, `ClosesAtWave`: the pattern of `LevelStartEnergy`), `_warnWaves`, `_color`; `OpenOn`, `NextChange`, `Problem` |
| `Levels/RouteSchedule.cs` | new, dotnet-tested | pure runtime: `BeginWave(n)`, `IsOpen(path)`, `IsOpenOn(path, wave)`, `PathFor(path)` (the first open main road, `NoRoad` when none), `Nearness(window, wave)`; events `RouteChanged(window, open)`, `RouteNearing(window, wavesLeft)` |
| `Levels/RouteChecks.cs` | new, not compiled | validator: a window names a main ground road with its own entrance, once, and not the level's first; that road has a gate of its own; never zero open main roads on any wave of any difficulty; **no wave sets a walker on a closed road** through its gate, a boss entrance, a nest or a pool (this is what holds the windows and the scripts' `RoadPlan` together) |
| `Levels/RoadCorridor.cs`, `OffRoadRoute.cs`, `EnemySpawner.cs` | modified (review), not compiled | `PathOf(cell)`; a walker that starts off the road joins the nearest road that is open |
| `Levels/LevelDefinition.cs` | modified, not compiled | `_routes`, `Routes`, `OnValidate` warning |
| `Levels/LevelContext.cs` | modified, not compiled | `Routes`; `NextWaveHidden` (item 3) |
| `Levels/LevelController.cs` | modified, not compiled | builds the schedule, `BeginWave`, and a gate spawn goes through `PathFor` |
| `Levels/LevelValidator.cs` | modified, not compiled | `Validate` runs `RouteChecks` over the difficulties the level stores |
| `Levels/FrontSplit.cs` | modified, not compiled | `RoadOfGate` public (shared with the checks) |
| `Levels/RouteSealView.cs` | new placeholder view, not compiled | a glow at the road's entrance, sized by `Nearness`; gone on an open road |
| `Editor/LevelSpecs/RouteScheduleSpec.cs` | modified | `WarnWaves`, `Colour`, `PathOf(road)` (0 → path 0, 1 → 3, 2 → 4) |
| `Editor/ProjectGenerator.Templates.cs` | modified, not compiled | `WriteRoutes` (the first difficulty's waves on the window, an entry per difficulty that differs) |
| `Editor/ProjectGenerator.Waves.cs` | modified, not compiled | `RouteChecks` after a level's waves are written, errors to the log like the other schedule checks |

**Consistency with the scripts.** Same rule as the draft's `RouteScheduleSpec.OpenOn` (`wave >= opens && (closes == 0 || wave < closes)`). Only spawns read it; a creature on the road never re-paths. The scripts' `RoadPlan` stays the source of where a wave walks (the model and the solver read it); the runtime is the field's state, the events for views and the HUD, and a guard: a spawn written for a closed road comes in on the first main road that is open instead of vanishing (a debug spawn, a boss route written wrong), and a walker out of a nest or a pool joins no closed road. The validator makes that guard dead code on shipped data. Level 17: warning = the whole wait (cracks brighten from wave 1); level 19: warning from `KestrelSpanGroans` (27) to the fall (35).

**Tests.** `LevelRtEventsTests` (pure): a road that opens late (per-difficulty timing, warnings 3-2-1, `Nearness`, `PathFor`), a road that closes, bad windows, a level without windows. `LevelRtAssetTests` (editor): windows written as the spec has them, `RouteChecks` clean on every level.

**Unity round must do and check.** Compile. Not built: the preview's road row for a closed road (it shows 0 walkers; dim it via `context.Routes.IsOpen`), the spawn gate looking shut, the crust and span models (they replace `RouteSealView`, same two events). Nest and pool walkers are routed since the review fixes (`OffRoadRoute`); check one by hand with a debug spawn beside C1_17's sealed road. Stills: C1_17 wave 1 (sealed), wave 17 (open); C1_19 wave 27 (warning), wave 35 (closed).

## 3. `LevelEventKind` Whiteout, SupplyDrop, Quake

| File | State | What |
| --- | --- | --- |
| `Levels/LevelEventKind.cs` | modified, dotnet-tested | appended `Whiteout = 2`, `SupplyDrop = 3`, `Quake = 4`, **`BossCameo = 5`** (value only, see overlaps) |
| `Levels/LevelEvent.cs` | modified, dotnet-tested | `_energy` (+ trailing optional ctor argument, so the draft specs' `amount:` calls still compile); factories `Whiteout(from, to)`, `SupplyDrop(wave, cell, coins, energy)`, `Quake(wave, strength, delay, rumble)`; `Coins`, `Energy`, `Strength` (clamped 0–1), `NeedsCell`, `NoCell`; `Problem` per kind |
| `Levels/LevelEventSchedule.cs` | modified, dotnet-tested | one clock for everything marked-then-landed (strike, pod, quake); `EndWave(n)`; `Whiteout`, `HidesPreview(wave)`, event `WhiteoutChanged` |
| `Levels/SupplyDrop.cs` | new, dotnet-tested | `Apply(wallet, energy, drop)`: `Wallet.Add` (a gift: the difficulty's income share does not touch it), `DroneEnergy.Add` (capped) |
| `Levels/LevelController.cs` | modified, not compiled | `EndWave` where `WaveFinished` is raised; a landed pod is paid out |
| `Levels/CameraShaker.cs` | modified, not compiled | quake: small kicks during the rumble, one jolt of `Strength` |
| `Levels/LevelWeatherView.cs`, `SupplyDropView.cs` | new placeholder views, not compiled | fog thickens and pales under a squall; a capsule pod falls onto a ring |
| `UI/WavePreviewView.cs`, `UI/FrontLeanMarkerView.cs`, `Levels/Story/LevelStoryListener.cs` | modified, not compiled | under `context.NextWaveHidden`: one blank chip, no road rows, no lean marker, no swing call |
| `Tools/LayoutLab/EngineStubs.cs` | modified | the stand-in `LevelEvent` has the factories and `energy` |
| level specs 12, 15, 17, 19, 20 | modified | events through the factories; the pod's 40 energy (`LichenSupplyEnergy`) |

**Semantics chosen.**
- **Whiteout** is what the spec says: the *telling* is gone (preview, split per road, lean marker, Voss's swing call), the wave is as written. No range or sight change (the task's bracket offered it; the spec does not ask for it and guns going blind is a different, larger mechanic). The squall hangs from the start of the wave before its span (whose countdown would show the first hidden preview) until the wave after the span starts.
- **SupplyDrop** is marked `delay` seconds after its wave has sent its last creature out and lands `seconds` later (4 s + 5 s by default). One pod per covered wave, cells in turn, like lightning.
- **Quake** is marked `delay` seconds into its wave (the rumble, `seconds` long) and lands as one jolt; no cell needed, nothing takes damage. `DecorSmashed`/broken decor on a quake's cells is not built.
- The pattern is the existing one: logic raises `Marked`/`Landed`/`…Changed`; `LevelEventView` (lightning) ignores the new kinds by its own `Kind` test.

**Tests.** `LevelRtEventsTests`: whiteout span and edges, whiteout over wave 1, pod timing and payout, energy cap, quake order and clamp, lightning and surge unchanged beside the new kinds, `Problem` per kind. Existing `RoundBTests` event tests should stay green (constructor and behaviour of Lightning/Surge unchanged; `CellFor` on an event without cells now returns `NoCell` instead of dividing by zero).

**Unity round must do and check.** Compile. Add the string `hud.preview_hidden` (suggest "No scan") through `LocalisationTables`. The bots are blind under a whiteout as the player is (ruling 2, `LevelContext.PreviewWave`). `RoundCTests.OnlySparkfieldAndThousandSteps_CarryAnEvent` needs new expectations. Stills: Ironback Pass wave 18–20 HUD (blank chip) and field (fog); Lichen Terraces after wave 19 (pod on Spencer's post); a quake with screen shake at 100 % and at 0 %.

## 4. Generator side: centre base, third road, authored cells, look

All of this section is **not compiled** unless it says so.

| File | Change |
| --- | --- |
| `Editor/ProjectGenerator.Templates.cs` | third road written as path 4 (`MergeIntoMain`, refuses a third without a second); `WriteRoutes`; `_energy` in `WriteEvents`; **`WriteTerrain` gets terraces + `layout.Plateaus` + `layout.Liquids` as authored cells** (no erosion); `ApplyLook` + `WriteLookExtras` in `BuildCampaignLevel`; the relayout report names third-road gates |
| `Balance/Layout/RoadLayout.cs`, `RoadGenerator.cs`, `LayoutFlip.cs` (compiled, LayoutLab unchanged) | `RoadLayout.Liquids` (cells poured by `ForwardDefenceSpec.Liquids`); plateaus and liquids follow a flipped map (12 and 19 are flipped and carry liquid) |
| `Levels/LevelVisualBuilder.cs` | **unchanged from the project** since the review fixes (the first draft's `RoadsMeetAtBase` and zero set-back are removed) |
| `Editor/ProjectGenerator.Look.cs` (new) | `ApplyLook(ref Palette, LookSpec)`, `WriteLookExtras(theme, look)`, `ApplyLookVariants()` |
| `Levels/VisualTheme.cs` | `_groundTint`, `_roadTint`, `_decorGlow` (alpha 0 = keep), `_ambientDrift` |
| `Levels/EnvironmentSurface.cs`, `Art/Shaders/EnvironmentGround.shader` | `_GroundTint` multiplied onto ground + alt layer (before element rock and cliff), `_RoadTint` onto the road layer; both white by default (C8) |
| `Levels/PropScatterBuilder.cs` | `Glowing(material)`: a per-level copy whose emission keeps its strength and takes the theme's hue; the far copy is dimmed from it (C9) |
| `Levels/AmbientParticlesBuilder.cs` | x/z velocity from `AmbientDrift` (C11) |

**Centre base (16).** Since the review fixes the centre map is an ordinary map of two roads whose base stands in the middle: the east road joins the west road's last leg five cells before the base (see "Review fixes", ruling 1). `MergeIntoMain` appends the shared cells to the second road's path as on every such map, the spawn gate stands at each path's first cell (the east edge for the second road), `OverviewFraming` frames the field's centre, `FrontSplit`/`BalanceLedger.Fronts` count per main road. `BasePosition`, `BaseFacing`, the turret sides, the drone docks, the hero's post and `LevelValidator`'s base footprint rule are the project's code, untouched: the base has one front. **Open for the Unity round:** a still of the overview (does the base read as "in the crater", do the two roads read as two), and the recon view's framing of a base that is not on an edge.

**Third road (14).** Path 4, name "Third road", main role (not in `_surprisePaths`). Its junction is already in the main road's waypoints (the pure generator inserts it), so `MergeIntoMain` finds it.

**Look.** `ApplyLook` is the brief's part A and is plain data mapping: hex → colours, liquid colour to the palette field of its element, sun, fog, bloom, vein, lift, grading, props (`PropKind` names), ambience. `ConfigureThemePalette` reads 0 as "unset" for sun yaw, contrast and saturation: a look that means 0 (11 and 20: yaw 0; 17: saturation 0) writes 0.001. Part C8/C9/C11 are the fields and the three small code changes above. Part B (`ApplyLookVariants`: a copy of the environment set with the look's moss coverage and silhouettes, a copy of the mist in the look's colour) is a separate entry point because the themes get their set and mist from another builder; call it after that one. **C10 landmarks are data only** (`LookSpec.Landmark`): no placer was written. `RoadTint` is in `LookSpec` but the brief asks for a neutral road on 12, 16, 17, 18: check the specs set it.

**Tests.** `LevelRtAssetTests.EveryGroundRoad_ReachesTheBaseFromTheSameSide_TheCentreMapIncluded`. No test for the look: its check is the brief's contact sheet (§4 of `S5_look_variety.md`).

**Unity round must do and check.** Compile (shader included: a new property and two `half4` in the `UnityPerMaterial` buffer). Stills: every level 1–10 before/after must be pixel-equal (tints white, glow off, drift zero); the 5 × 4 contact sheet for 11–20; C1_16 overview (base in the middle, both gates, nothing standing on a road); C1_14 overview (three entrances with gates); a mesa edge (13) and a lava bank (18) straight, not eroded. `DecorClearanceTests`, `LevelValidator`, `Round88lTests` on the new maps.

## 5. The wave preview's six kinds

**What the code does today.** `WavePreview.Places = 6` is a data rule (a test fails a wave that lists more) and `WavePreviewView.MaxChips = 7`. The view already narrows chips from 106 to 62 units, drops the "Next" label, and only then folds the lowest ranks into "+N". The room between the wave line and the icon row is about 520 reference units (1920 wide canvas, four 56-unit icons, margins; not measured in Unity), which holds 7 chips of 62. So six was the number that never folds; a wave of eight would show 6 + "+2".

**Drafted (small, not compiled).** `Places = 8`, `MaxChips = Places + 1`, and one more step before folding, **taken only by a wave of more than seven entries** (review ruling 3; every other wave is laid out as the project lays it out): a strip too full for 62-unit chips draws the chips smaller as a whole (`localScale`, down to `MinChipScale = 0.8`), so nothing inside a chip is laid out again. Eight chips at 0.8 take about 440 units, nine (eight kinds + a boss's brood) about 495: both fit. `WavePreviewView.ChipScale` is exposed for a test and a still.

**Trade-off.**
- For: 14, 17, 18, 19 and 20 dropped Prowler, the Skyray sprinkles and the nest bats to fit six. With eight they can come back in the script (the lint in `Tools/LayoutLab/ScriptLint.cs` says 8 since the review fixes).
- Against: at 720p a chip of 62 × 0.8 is 33 physical pixels wide with a number of about 9–10 px on it. Readable on a monitor, marginal on a handheld. Chips only shrink on waves that list more than seven kinds, so levels 1–10 look as they do now.
- Alternatives not drafted: a second row of chips (the road rows already hang there on split maps), scrolling (needs input the strip does not take; nothing in the HUD is hover-only today), or grouping by rank ("3 kinds of flyers").
- My advice: take 8 for the PC build, keep the data rule at 8, and let the Switch profile decide later whether its strip folds earlier (`MinChipScale` per platform is one number).

**Tests.** `WavePreviewTests` holds the data to `WavePreview.Places` and needs no edit; add one PlayMode/still check at 1280 × 720 with a synthetic wave of 8 kinds: `ShownEntries == 8`, `ChipScale >= 0.8`, no "+N".

## 6. Overlaps with the mechanics draft (`mechanics_draft\`)

Checked against its file list on 2026-11-28, again after the review fixes: **no file is in both drafts today.** Files both will have to touch when the Gravemaw finale and its cameo are written:

| File | Mine | Theirs (expected) |
| --- | --- | --- |
| `Levels/LevelEventKind.cs` | appended 2, 3, 4 and **`BossCameo = 5` as a value only** (level 20's spec names it; without it the specs do not compile) | must not append it again; gives it behaviour |
| `Levels/LevelEvent.cs`, `LevelEventSchedule.cs` | generic marked/landed clock; `BossCameo` is ignored by the schedule and passes `Problem` when its cell is on the map; `HasBehaviour(BossCameo)` is false and the validator warns | a row in `BeginWave` (or its own director) for the cameo **on wave 33 (level 20's `DrillCameoWave`; its README's "wave 10" is stale)**, `HasBehaviour` true, and `KnownPendingKinds` emptied in `LevelRtEventsTests` and `LevelRtAssetTests` |
| `Levels/LevelController.cs` | routes, `EndWave`, pod payout | cameo spawn, if it goes through the controller |
| `Levels/CameraShaker.cs` | quake kicks | Gravemaw impacts already go through `BossImpact` (no edit needed) |
| `Editor/ProjectGenerator.Templates.cs` | routes, third road, look, authored cells | `BossSpots` → level asset |
| `Editor/LevelSpecs/CampaignLevelSpec.cs`, level specs 18–20 | events through factories | finale data |
| `Balance/WaveScript.cs`, `WaveComposer.cs` | `ExtraRoads`, `BossRoute.ThirdRoad`, lanes | none seen (they touch `Ledger`, `WaveLoad`, `PlanEvaluator`, not these) |

Merge order that needs no hand work: this draft first, then the mechanics draft's event row on top.

## 7. Done and left

Done: items 1–3 as logic with pure tests; item 4 as drafted editor and view code; item 5 assessed and drafted.

Left for a Unity round, in the order I would take it:
1. Copy the pure files (section 1 and the three layout files), run EditMode: expect green with no asset change (the hash says the waves do not move).
2. Copy `Levels/*` and UI, compile, fix what the stubs hid; add `hud.preview_hidden`; run `LevelRtEventsTests`, `LevelRtThreeFrontsTests`, `RoundBTests`.
3. Generator: `ProjectGenerator.Templates`/`Look`/`Waves`, then generate 11–20 (blocked on the mechanics draft for Lichenhide and the reward assets); `LevelRtAssetTests`.
4. Stills listed per section; the look contact sheet; the 720p preview check.
5. Decide: eight kinds on the Switch profile, landmarks (C10), the crust and span models, whether a squall also blinds the skilled bot's saving (see "Review fixes", not fixed).

Not done at all: a third flight route; decor that breaks in a quake; the closed-road look of the preview row and the spawn gate; landmark placement; any balance number.

## 8. How to run

```
cd C:\Users\remco\TowerDefenseWorkers\levelrt_draft
$dotnet = "C:\Program Files\Unity\Hub\Editor\6000.6.5f1\Editor\Data\DotNetSdk\dotnet.exe"
& $dotnet run --project Tools/LevelRtLab            # 23 passed, 0 failed
& $dotnet run --project Tools/LayoutLab -- all      # fingerprints as in _patch_levelrt/layout_all.txt (C1_16 new since the review)
& $dotnet run --project Tools/LayoutLab -- lint
& $dotnet run --project Tools/LayoutLab -- flip C1_12   # and C1_19, C1_07: "PROVEN"
& $dotnet run --project Tools/WaveHash/routes -- "C:\Users\remco\Tower defense\Assets\_Project\Data\Enemies"   # no gate spawn on a closed road
python _patch_levelrt/base_hashes.py --check        # drift: none
& $dotnet build Tools/WaveHash/base -c Release -o Tools/WaveHash/base/out
& $dotnet build Tools/WaveHash/new  -c Release -o Tools/WaveHash/new/out
& $dotnet Tools/WaveHash/base/out/WaveHash.dll "C:\Users\remco\Tower defense\Assets\_Project\Data\Enemies"
& $dotnet Tools/WaveHash/new/out/WaveHash.dll  "C:\Users\remco\Tower defense\Assets\_Project\Data\Enemies"
```
Delete the `bin`, `obj` and `out` folders afterwards (done here).
