# S5 – Crystal Plains, levels 7–20 (spec)

2026-11-27. Sources: `Docs/STORY.md`, `Docs/STORY_ROADMAP.md` (S5), `Docs/specs/S4_CRYSTAL_PLAINS_1_6.md`, `Docs/COMBAT_RULES.md`, `Docs/WAVE_GRAMMAR.md`, `Docs/BOSSES.md`, `Tools/PlayTest/r88l..r88s_*` (forward defence, tuning), `LevelSpecs.Crystal.cs`, `ForwardDefenceSpec`, `LayoutChecks`, `BalanceRules`. Ids never change; enums only get values appended; every number below is a first value for the ledger and the bots, not a balance verdict.

## 0. What already exists (read before planning work)

The roadmap lists more than is still to build. Found in the project today:

| Item | State |
| --- | --- |
| Tesla, Railgun | Built, in `CrystalRoster`, with roles, steps, upgrades, art. `FinalePlan.PlannedTowers` already assumes Tesla at level 9 and Railgun at 13. Work left: unlock rewards, role scenarios, layout reach rule (§3.1). |
| Armoured kind | `Bulwark` (155 body + 405 armour), `Stinger` (80 + 210) exist and are unused in C1. **Cragback already carries armour (60 + 160)** since rounds 21a/64, so "armour arrives in level 11" is no longer literally true (§5, Q1). |
| Lava Ball, R.A.T. base | `LavaBall` and `GroundDrone` assets (`PathObjectKind.Roller`). The R.A.T. lacks its gun and its drop (§3.6). |
| Wide Slash, Field Repair | `Perk_WideSlash`, `Perk_FieldRepair` assets exist with names only; no effect (§3.7). |
| Gravemaw + Burrow | Fully built (`BossDefinition`, `BurrowPower`, `BurrowSignature`, crack line, red ring on the target tower, mine stun, rig entrance). Not placed in the campaign. Work left: forward-map behaviour, off-screen cue, finale tuning (§3.8). |
| Missing entirely | Acid Sprayer, condition damage and heal block, the Regrowth trait and its species, dialogues for levels 7–20, 14 maps, themes and wave scripts. |

## 1. Overview

### 1.1 Unlock schedule (reward of level N-1, debut in level N)

| Reward of | Grants | Debut | Teaser before it |
| --- | --- | --- | --- |
| C1_08 | Tesla (`RewardTower`) | 9 | none in the script; level 10 "more of them" justifies it |
| C1_09 | `Perk_WideSlash` | 10 | – |
| C1_12 | Railgun | 13 | Bulwark ×1 and ×2 late in 11; Bulwarks in earnest in 12 |
| C1_14 | `Perk_FieldRepair` | 15 | Stingers hurting guns in 14 |
| C1_15 | AcidSprayer | 16 | Lichenhide ×2 and ×3 late in 15 |
| C1_17 | `LavaBall` (`RewardGadgets`) | 18 | a file of 30 Fire Larvae out of the lava late in 17 |
| C1_18 | `GroundDrone` (R.A.T.) | 19 | – |
| C1_20 | continent cleared | – | – |

Levels 7 and 8 need no new system: they are the first thing to build and to play.

### 1.2 Difficulty, money and research

- **Targets per cell do not change**: the closed-loop targets (sensible rung Medium x1.32, Hard x0.85, skilled Psycho x0.95, Easy x1.66) and the Shard Ridge yardstick of round 88s. The model's own ramp (`HumanRampPerLevel` 0.015, capped at 0.2) flattens at level 14. **The curve 7→20 is carried by what a level asks**, not by a rising number: one new demand per block (fast → numbers → heavy plate → wear on guns → regrowth → files → everything), more fronts late, less ground per front, more bosses on Hard and Psycho.
- **Beats**: 10 is the mid-continent peak (largest swarms, both fronts, Wide Slash); 12 is the deliberate "heavy but doable" wall before the Railgun; 14 is the story turn (they live in the ground); 19 is the hardest ordinary level; 20 is the finale.
- **Waves**: 18, 19, 20, 20, 21, 22, 21, 22, 23, 22, 23, 24, 24, 20. More waves pay more kill money, so the long levels lower `Budget`/`FinalBudget` per wave rather than adding bodies (Fault Line lesson). First values: `FinalBudget` 200 rising to 300 on one-road maps; a map of fronts takes 0.6 of that.
- **Start money**: the shared rule stays, `200 + CrystalMoneyStep × (n-1)` (level 7: 320, level 20: 580), with `StartMoneyRule` (sky gun on raid levels) on top. Hard and Psycho cells get measured pins (`start_money_pins.txt`), twenty at a time, both neighbours played.
- **Research and power**: unchanged formulas (`ContinentEconomy`). With the C1 budget this gives about 7 RP for level 7, 9 for level 19 and 12 for the finale on Easy, times 2 / 3 / 5. The Acid Sprayer needs three `UpgradeDefinition`s; nothing else moves the totals.

### 1.3 Map variety inside the forward-defence template

All 14 maps are forward-defence maps (`LayoutSpec.Forward`): gates mid-road in groups, roads meeting at ≥ 80 %, a second line of 16–19 cells with room for sky guns, closed ground rough. Silhouettes differ by: base edge (new `Flip`, §3.9), one road vs two, where the gate group sits (straight, bend, two columns), the nest plan, the liquid (water, sand, rift, lava), plateaus (high ground +10 % range) and road length (74–165 cells).

## 2. Levels 7–20

Common to every level: `Key` C1_NN, `Theme_C1_NN`, `Waves_C1_NN`; dialogues `Dlg_LNN_*` in `ProjectGenerator.Story.Crystal.cs` (speakers `Speaker_Ora`, `Speaker_Voss`, `Speaker_Mercer`), OncePerSave; every new species gets a Voss scan hint (`ProjectGenerator.ScanHints`). Bosses are written all / +Hard / +Psycho and walk the main road. New tints are new cases of `ContinentPalette` (ground / accent / light). Lines marked * are proposals; the rest translate the script.

**7 – Whistling Narrows** (one road, base on the WEST edge)
- Story: fast creatures test the Chrono Field. `Dlg_L07_Start`* ORA: "Fast contacts on every scan. The canyon funnels them." Spencer: "Then we slow the funnel."; `Dlg_L07_Boss`* (BossSpawn RollerKing).
- Theme "Canyon": rust-violet rock, pale dust, long side light; wind ambience, dust streamers.
- Map 42×22, road ~120: an S through a canyon, four gates wrapped round the hairpin (40–70 %), kill zone inside the bend. Two rifts, one behind gate 1. Plateau rims 4 %.
- Roster: Roller (from wave 1), Prowler packs of 4, Skitter loose, Cragback, Shalebat (rifts), Skyray raids (3/4/5/6). Teaches: slow them inside the kill zone or they are through before the guns turn.
- 18 waves. RollerKing 18 / PackAlpha 11 / StormMatriarch 6.
- Surprise: wave 10, eight Rollers out of the rear rift behind gate 1 ("stampede").
- Feel: Medium a small step above Crysium Vein; a build without Chrono or mines leaks rollers.

**8 – Prism Causeway** (two fronts over water)
- Story: `Dlg_L08_Start`* Voss: "I'm close to something, Spencer. The crystals can power more than lights. Hold this one for me." `Dlg_L08_Won`* teases the Tesla.
- Theme "Prism": near-black water, white-violet glass banks, rainbow glints; the brightest bloom so far.
- Map 42×24: two causeways across a crystal lake, gates 3 + 2, meeting at 91 %; water as `ApproachFlats`; little ground per front (45 / 32 cells), so gadgets carry more.
- Roster: Prowler packs of 5, Roller, Skitter packs, Wisp, Tidebat (water nests, new to C1), Skyray. Teaches: two fronts with fast packs; a mine and a field per front.
- 19 waves. PackAlpha 19 / RollerKing 12 / CoreWisp 6.
- Surprise: wave 13 leans north, and at half the wave Tidebats rise from the pool beside the south gates (first flyers out of water).
- Feel: Medium sensible; Hard asks for both fronts opened in the first two waves.

**9 – Sparkfield** (Tesla)
- Story: `Dlg_L09_Start` ORA: "Tesla Coil online. Power source: Crysium. Consumption: zero." + Voss* role line; `Dlg_L09_Knot`* (WaveStart of the first double pack).
- Theme "Storm": indigo ground, electric white-yellow accents, distant sheet lightning (light flicker in the theme), crystal pylons as props.
- Map 40×22, one road ~110 with two tight hairpins; four gates in two pairs; build cells close to the road at both bends (the Tesla reaches 3.5).
- Roster: Skitter packs of 12 at 0.3 s, Prowler packs of 6, Wisp, Cragback, Skyray. Teaches: a bunched fast pack is the Tesla's (the capped Cannon takes 2–4 and misses runners).
- 20 waves. BroodMother 20 (her brood runs ahead: the Tesla clears it) / CoreWisp 13 / PackAlpha 7.
- Surprise: wave 12, two packs at once, one through the gate and one from the rear rift.
- Feel: generous on Medium (a new toy); Hard needs the coil.

**10 – Thousand Steps** (mid-continent peak; Wide Slash)
- Story: `Dlg_L10_Start`* ORA: "Contact count exceeds all previous engagements." Spencer: "Good thing I sharpened the blade." (Wide Slash); `Dlg_L10_Won`* Voss: "They are not thinning out. There are more every time."
- Theme "Terrace": slate-blue stepped ground, cold white light, cyan crystal rails.
- Map 44×24, two fronts on stepped terraces (plateau 6 %), gates 3 + 2; Spencer's posts sit at each group.
- Roster: every soft species so far, in the largest numbers of the continent; Cragback packs; Shalebat; Skyray raids on both routes.
- 20 waves. BroodMother 20 / RollerKing 14 / StormMatriarch 8.
- Surprise (feint): wave 15 calls MAIN PUSH north; mid-wave a rift opens behind the south gates.
- Feel: the first level where Hard should take a second try.

**11 – Basalt Gate** (armour teaser)
- Story: `Dlg_L11_Armour` (FirstSighting Bulwark) Spencer: "My rounds are bouncing off! What is this?" ORA: "Analysis: natural armour, formed from stone and crystal."
- Theme "Basalt": charcoal columns, steel-blue light, amber seams.
- Map 40×22, one road ~125 between basalt blocks; gate group of four on a straight under two plateau shelves (high-ground cells inside the kill zone).
- Roster: Cragback packs, Skitter, Prowler, Shalebat, Skyray. Teaser: Bulwark ×1 at wave 15, ×2 at wave 18 (killable by Cannon level 2+).
- 21 waves. PackAlpha 21 / StormMatriarch 14 / RollerKing 8.
- Surprise: a positional raid on the route away from the shelves while Cragbacks climb the rear rift.
- Feel: a breather after 10, with one alarming creature.

**12 – Ironback Pass** (armour in earnest, no Railgun yet)
- Story: `Dlg_L12_Start`* ORA: "Armoured contacts in formation."; `Dlg_L12_Won` Voss: "They have grown armour. They are learning from us. Give me a moment, I'll find an answer."
- Theme "Pass": cold grey rock, snow-dust (not ice), hard rim light.
- Map 42×24, two fronts through a pass; gates 3 + 2; start money must open a Cannon on each front.
- Roster: Bulwark (loose, a blast apart; wave 8 on Easy/Medium, wave 5 on Hard/Psycho), Cragback, Skitter swarms behind them (tank escort), Skyray.
- 22 waves. CrystalWarlord 22 (armour regrowth kept small: no counter exists yet) / BroodMother 14 / PackAlpha 7.
- Surprise: a pair of Bulwarks from the south track's rear nest while the lean is north.
- Feel: the wall. Medium winnable with upgraded Cannons and Spencer; Hard clearly hard; the player should want the Railgun.

**13 – Longshot Mesa** (Railgun)
- Story: `Dlg_L13_Start` Voss: "Railgun. A slug at a fraction of light speed. Armour or not, this goes through."
- Theme "Mesa": dusty rose ground, long violet shadows, white-hot accents.
- Map 44×24, one long road (~155) round a central mesa; four gates on two legs; mesa cells are high ground that sees both legs (Railgun 6.6).
- Roster: Bulwark columns, Cragback, Skitter, Roller, Skyray; no new species.
- 21 waves. CrystalWarlord 21 / RollerKing 13 / BroodMother 7.
- Surprise: wave 11, three Bulwarks from a rift past gate 2, where only the mesa reaches.
- Feel: relief after 12; teaches reach and one-target fire.

**14 – Hollow Strata** (they live in the elements)
- Story: `Dlg_L14_Between` (BetweenLevels) Voss: "The AI found the pattern. They live IN the elements. Under the ground, in the rock. That is why our scans saw nothing."; `Dlg_L14_Stinger`* (FirstSighting).
- Theme "Hollow": dark teal cave-plain, violet glow from every opening, drifting spores.
- Map 44×24, two fronts; four authored nests of three elements: two rifts (Cragback, Shalebat), a sand flat (Dustbat), a pool (Tidebat); one nest behind each gate group.
- Roster: Stinger debuts (plated, stings guns from 4 cells), Bulwark, Skitter, Prowler, the three bats, Skyray.
- 22 waves. AcidEmpress 22 / CrystalWarlord 15 / StormMatriarch 8.
- Surprise: wave 16, every nest opens in the same wave, small groups on both sides of both gate groups.
- Feel: Medium tense but fair; guns visibly wear. Sets up Field Repair.

**15 – Lichen Terraces** (Field Repair; regrowth teaser)
- Story: `Dlg_L15_Start`* Spencer on Field Repair; `Dlg_L15_Regrow` (FirstSighting Lichenhide) Spencer: "I just hit that one, and now it's whole again?" ORA: "Confirmed. Tissue regrowth while moving."
- Theme "Lichen": grey-green stone, gold lichen glow, soft warm fog; forest ambience.
- Map 42×24, one road climbing three terraces; gate group round a bend with Spencer's post and 10+ build cells within 3.5 of it.
- Roster: Stinger, Skyray (gun strikes), Bulwark, Skitter, Mossbat. Teaser: Lichenhide ×2 at wave 16, ×3 at wave 20.
- 23 waves. AcidEmpress 23 / PackAlpha 15 / CrystalWarlord 8.
- Surprise ("wear wave"): a raid that spends its blows on one front's guns together with a Stinger column; little leak, damaged guns into the next wave.
- Feel: Medium sensible; rewards keeping guns alive.

**16 – Corroded Basin** (Acid Sprayer)
- Story: `Dlg_L16_Start` Voss: "If they keep healing, we make the damage stay. An acid that keeps eating, all the way down the road."; `Dlg_L16_Acid`* (FirstUse of the tower is not a trigger kind: use WaveStart of the first herd).
- Theme "Verdigris": pale blue-green crust, white steam vents, cyan pools.
- Map 44×24, two fronts descending a crater rim, meeting at the floor; gates 3 + 2.
- Roster: Lichenhide (loose from wave 3, herds of 4 later; grace window for regrowth), Bulwark, Skitter, Stinger, Skyray.
- 22 waves. CrystalWarlord 22 (the sprayer stops its armour regrowth) / AcidEmpress 14 / BroodMother 7.
- Surprise: a herd from the rear nest after the main herd is half dead: regrowers behind the gates, where no sprayer stands.
- Feel: Medium comfortable with one sprayer per front; a build without it loses within the fall window.

**17 – Ember Shelf** (lava; files teaser)
- Story: `Dlg_L17_Between` Voss: "They even survive in lava. What are these creatures?"; `Dlg_L17_File`* (FirstSighting FireLarva) Spencer: "That is not a pack. That is a queue."
- Theme "Ember" (tint Fire): black shelf, orange lava light from below, heat shimmer, ash.
- Map 42×22, one road ~130 along a lava shelf; lava as `ApproachFlats` and two lava nests (one rear).
- Roster: Lichenhide, Bulwark, Skitter, Prowler, Emberbat (lava nests), Skyray. Teaser: a single file of 30 Fire Larvae out of the lava at waves 17 and 21.
- 23 waves. StormMatriarch 23 / CrystalWarlord 15 / AcidEmpress 8.
- Surprise: both lava nests open on either side of the last gate.
- Feel: Medium sensible; air heavy.

**18 – Molten Stair** (Lava Ball)
- Story: `Dlg_L18_Start` Voss: "If they use lava, so do we."; `Dlg_L18_Ball`* (FirstUse LavaBall).
- Theme "Molten": deep red-black, bright lava channels beside the road, strong bloom.
- Map 44×22, one road with a 40-cell straight ("the Stair") before the gate group; four gates at its foot.
- Roster: Fire Larva and Skitter files (rhythm heavy on R, 0.25 s apart), Lichenhide and Bulwark as tanks, Emberbat, Skyray.
- 24 waves. RollerKing 24 / AcidEmpress 16 / CrystalWarlord 9.
- Surprise: wave 13, twelve Rollers down the Stair at full roll.
- Feel: Medium sensible; the ball is a pleasure, never required (gadget rule of S4).

**19 – Kestrel Drop** (R.A.T.; hardest ordinary level)
- Story: `Dlg_L19_Start` ORA: "R.A.T. ready for drop." Spencer: "Finally some help on the ground."; `Dlg_L19_Rat`* (FirstUse GroundDrone).
- Theme "Dusk": amber horizon, purple ground, long cool colony floodlights.
- Map 44×26, two fronts, long (main ~160, track ~95); gates 3 + 2; every element nest once.
- Roster: everything of 1–18 in rotation.
- 24 waves. HiveQueen 24 / CrystalWarlord 16 / AcidEmpress 9.
- Surprise (full feint): MAIN PUSH north, and at 40 % of the wave the push and a positional raid both flip south. A R.A.T. dropped behind the broken front saves it.
- Feel: Hard a real test (one or two tries), Psycho brutal.

**20 – Drillhead Prime** (Gravemaw)
- Story: `Dlg_L20_Tremor`* (WaveStart 5) ORA: "Seismic activity under the main drill."; boss intro (existing `BossIntros`); `Dlg_L20_Won` ORA: "Crystal Plains secured. Extraction at full capacity." Spencer: "Five more continents, Doc." Voss: "I know. And they are different there."
- Theme "Drill": near-black ground, cold white floodlights and yellow hazard light of the colony rig, warm orange in every crack.
- Map 44×24, two fronts; the colony rig (`ColonyRigPlacement`) beside the base; quicksand patches on the long road (its burrow shortcut); rocks for it to surface on.
- Roster: recap; quakes (`CameraShaker` quake event, decor cracks) at waves 5, 10, 15.
- 20 waves. Gravemaw 20 + CrystalWarlord 12 / RollerKing 16 / BroodMother 7.
- Surprise: the rig falls; its third burrow comes up behind the gate group (§3.8).
- Feel: Medium won by a player who spreads guns and keeps a second line; never a wall (`MaxBossMechanicShare` 0.35, boss waves ≤ 40 % of losses).

## 3. New systems

### 3.1 Tesla and Railgun (exist; fit them in)
- **Data**: display name "Tesla Coil" (script); rewards per §1.1; `Continent1ContentTests`: Tesla not offered before 9, Railgun not before 13.
- **Role scenarios** (`ProjectGenerator.Damage.cs` → `CombatRules._scenarios`): "six Prowlers bunched, moving" (Mob + Fast) won by the Tesla; "one Bulwark, a blast from the next" (Armoured + Tough) won by the Railgun per coin with margin 1.3 over the Cannon. Paper check: Railgun level 1 strips a Bulwark at about 22 bar/s per 100 coins against the Cannon's 15.9.
- **Layout reach**: the Railgun reaches 6 (6.6 from high ground); `ApproachReach` 4 and "no ground gun reaches two fronts' gates" were written for 4–4.3. New `LayoutChecks.LongGunReach` (from the level's roster): on levels that sell it, (a) the two gate groups lie more than `2 × LongGunReach` apart or are separated so that no open cell reaches both, (b) no open cell outside the second line reaches the approach road at 6.6 unless it is high ground the level names (`ForwardDefenceSpec.LongGunPerches`, used on Longshot Mesa). `Round88lTests`-style test per level.
- **Optional rule** (Q4): family row Arc vs Energy 0.5, so the Wisp stays the Laser's.

### 3.2 Armoured kind
- No new code. Bulwark from the level 11 teaser, Stinger from 14; both already have strikes, looks and voices. `EnemyDefinition` descriptions and Codex entries checked for the story wording.
- `ArmourGrowth` applies only where a difficulty sends no flyers; every S5 level has raids, so heavy plate is paced by the script (`Join(..., maxDifficulty/minDifficulty)`) and by `CounterAffordability`: on Easy and Medium the first Bulwark troop walks in only after the model's player can afford the counter (Cannon level 2 in 12, Railgun from 13).
- Tests: `Continent1ContentTests.NoHeavyPlate_BeforeLevel11`, `TeaserTests` for 11.

### 3.3 Regrowth trait
- **Data** (`EnemyDefinition`): `_regrowPerSecond` (share of the body per second, 0 = none), `_regrowDelay` (seconds unhurt before it starts). Body only, never armour.
- **Trait**: `EnemyTraits.Regrowing = 64`, derived in `CombatRules.TraitsOf` (regrow > 0); answered by the new role `TowerRole.Corrosion = 7` in `CombatRules.Answers`.
- **Logic**: pure `Game.Combat.Regrowth` (state: seconds since last hit; `Tick(dt, Health, blocked)` returns healed amount); owned by `Enemy` like the slow; reset on `DamagedBy`. Events on `Enemy`: `RegrowthChanged(bool active)`.
- **View**: `RegrowthView` on the creature prefab, built by `EnemyDisplayBuilder` when the definition regrows: wounds close with a warm gold-green knit and rising motes; silent while blocked.
- **Species `Lichenhide`** (new, `EnemyShape` appended, Blender model per the alien-design rule: a low six-limbed grazer with a split crystal back overgrown by glowing lichen; not a toy, not an Earth animal). First numbers: body 300 (Tough), no armour, speed 0.7, regrow 0.05 after 1.2 s, reward by the threat formula. Voice: stand-in via `CreatureVoice`, row in `Docs/AUDIO.md`.
- **Without the counter**: held, concentrated fire still kills it (Railgun, Cannon, a retargeted Gun row); spread light fire does not. That is the teaser's lesson.
- **Tests**: `RegrowthTests` (delay, rate, reset on hit, blocked, never above max), `CombatRulesTests` (trait derived, scenario "three Lichenhides two cells apart" won by the sprayer with margin 1.5), `TeaserTests` for 15.

### 3.4 Acid Sprayer, condition damage, heal block
- **Tower** `AcidSprayer` (asset id), "Acid Sprayer", targets Ground, role Corrosion. `DamageType.Acid = 8`; rule row: Armour 0.5, Air 0 ("acid eats plate slowly and never reaches the sky"). `ProjectileStyle.AcidSpray = 9`, `TowerShape.AcidSprayer = 14`, art through `BlenderTowerCatalog`.
- **Data** (`TowerLevel`, one named thing per step): `ConditionDps`, `ConditionSeconds`. First numbers: built 120 coins, spray 4 damage at 2 shots/s, range 3.4, condition 9 dps for 6 s; step 1 "Stronger reagent" (9 → 16 dps); step 2 "Clinging film" (6 → 10 s). `TowerDefinition._prefersUnconditioned` (aim rule): among creatures in reach it takes the one nearest its goal that is not yet conditioned, so one sprayer marks a whole column and the damage walks on with them, out of its reach. That is its job and nobody else's.
- **Logic**: pure `Game.Combat.ConditionDamage` (remaining seconds, dps, `DamageProfile`, source; strongest dps wins and the timer refreshes, like slows; no stacking). `ITargetable.ApplyCondition(dps, seconds, profile, source)` and `IsConditioned`; `Enemy` ticks it through `Hits.Deal` so armour, bounty credit and `DamagedBy` behave as for any hit. Events on `Enemy`: `Conditioned`, `ConditionEnded`.
- **Heal block**: `Health.HealBlocked` (set by `Enemy` while conditioned); `Heal` and `RestoreArmor` do nothing while it is set. One place, so it covers the Regrowth trait, the boss ability `Regrow` (CrystalWarlord, AcidEmpress), dive regeneration and, later, Rotbloom. The factor lives in the rules asset (`CombatRules._conditionedHealFactor`, 0).
- **View**: `ConditionView` (a film crawling over the body, thin steam, drips on the road that fade), spray cone on `TowerView`/`ProjectileView`, `Vfx_AcidSplash` (`ImpactVfxDefinition`), sounds in `SfxLibrary`. **Colour**: acid green is the aliens' colour code; the colony's reagent is pale yellow-white with cyan steam.
- **Player-facing**: role line, step texts (`TowerStepText`), Codex page, localisation tables, wave preview marks regrowers.
- **Tests**: `ConditionDamageTests` (refresh, strongest wins, expiry, kill credit to the tower), `HealBlockTests` (trait, boss `Regrow`, hero and towers unaffected), `TowerRolesTests` (Corrosion wins its scenario, loses clearly on swarm and on armour; upgrade beats a second sprayer), `Continent1ContentTests` (not before 16).

### 3.5 Lava Ball (exists)
- Debut 18 via `RewardGadgets`; `FirstUse` dialogue. Tune in the ledger-free gadget table: 70 coins, burn 55/s, speed 2.2, radius 0.9. Check on the Stair that one ball through a file of 30 larvae pays for itself but not for three (a gadget is margin, never the plan).
- Fire creatures are not immune in C1; "Lava Ball ineffective" is continent 2's teaser (Q5).

### 3.6 R.A.T.
- Asset id stays `GroundDrone`; display name "R.A.T."; kind stays `Roller`.
- **Data** (`PathObjectDefinition`, zero = off, so the Lava Ball is untouched): `_shotDamage`, `_shotInterval`, `_shotRange`, `_shotDamageType` (Bullet), `_dropSeconds`, `_travel` (`PathObjectTravel { WithCreatures, AgainstCreatures }`, appended enum; the script says it drives to the base, so `WithCreatures`; verify what `Road.TryLocate` hands the Lava Ball today and keep that). First numbers: 110 coins, speed 0.9, ram 30/s, gun 8 damage every 0.3 s at range 3, drop 2.5 s.
- **Logic**: `PathObject` stays the thin MonoBehaviour; a pure `RollerGun` (cadence through `Cadence`, target from `TargetRegistry.FindBest`, damage through `Hits.Deal` with the definition as source). The object is inert for `_dropSeconds`. Events: `Deployed`, `Fired(Vector3 target)`.
- **View**: `PathObjectLook.Rat = 8`; treaded model (Blender); `RatDropView` plays a carrier drone (the harvester's model through `DroneModelBuilder`, light beam) flying from the base, lowering it and leaving; turret tracks, muzzle flash, tread dust. No logic waits on the view: the delay is data.
- **Tests**: `RollerGunTests`, `PathObjectTests` (inert during the drop, direction, the Lava Ball unchanged), PlayMode smoke on 19 with one drop.

### 3.7 Wide Slash and Field Repair
- **Wide Slash** (perk, slot Blade): `HeroPerkDefinition` gains `_meleeTargets` (default 1; 3), `_meleeReachMultiplier` (1; 1.25), `_extraTargetShare` (1; 0.6: the second and third body take 60 %). `HeroPerkModifiers` carries them. `Commander.StrikeOnce`: with more than one melee target it takes `TargetRegistry.FindInRadius` (cached buffer), sorts by distance to goal and hits the first N. Event `Slashed(int bodies)` for the view. View: `SwordRig` wide-arc clip, wider `BladeAura` trail. Ledger: `HeroPerkStats` raises the hero's share on mobs from the reward of C1_09.
- **Field Repair** (`HeroAbilityKind.FieldRepair = 2`): new `Ability_FieldRepair` with `_requiresPerk = Perk_FieldRepair`. `HeroAbilityDefinition` gains `_slot` and `_structureFraction`; `HeroDefinition._abilities` may list more than one ability per slot and the last whose perk is unlocked wins, so Field Repair replaces Gate Repair on the same button (G / RT) and nobody loses an ability. Effect (`HeroAbilityEffects.FieldRepair`): the guarded gate `+_fraction` (0.4), every standing tower and base turret within `_radius` (3.5) `+_structureFraction` (0.3) of its full health through `StructureRegistry`; wrecks are not raised. Cooldown 25 s, 40 coins. View: `HeroAbilityView` fans one weld beam per repaired structure, cool white-cyan.
- **Tests**: `HeroPerkTests` (three bodies, shares, no perk = today), `HeroAbilityTests` (slot resolution, only standing structures, paid only when something was repaired), `HeroTests` unchanged without perks.

### 3.8 Gravemaw at Drillhead Prime
Built already: entrance under the rig, burrows at 75 / 50 / 25 %, crack line opening ahead, red ring on the target tower for 3 s, throw (40 % of the tower, never a wreck), mine stun, rage with crack minions, gate climbing, Codex text. Additions:
- **Forward burrow** (`BurrowPower`): `_minAheadCells` 6, `_maxAheadCells` 22, `_forwardOnly`: the target is the top-damage standing tower *further along its own road*; none in the window: it surfaces on the road at `_maxAheadCells`. So it "skips turrets" as the script says and never hops backward or to the other front.
- **The last burrow passes the gates** (`_lastSurfacesPastGates`): burrows one and two stay inside the front's kill zone (gates still stop it; it climbs them as built); the third, at 25 %, comes up past the gate group, at the head of the second line. The second line, the base turrets and Spencer finish it: a breach that hurts and leaves a chance, by design.
- **Direction cue**: new event `BurrowSignature.SurfaceAnnounced(Vector3 where, float seconds)`; `BossCueView` (UI) shows an edge arrow with a countdown when the spot is off-screen and a ground marker (pulsing ring, chevrons along the crack) on it; the camera is never moved for the player. Wave preview shows the boss on its road.
- **Which front**: after the rig it burrows to the start of the long road (as built); its call (`GravemawCall`) sends the brood down both.
- **Balance model**: `BossDefinition.FirepowerLossSeconds` already counts hidden and silenced seconds. Add to `FinaleModel`/`FrontLedger`: gates bypassed by the last burrow shorten the front's siege time (`BurrowPower.ExpectedGatesBypassed`), and the health it still has at that point is judged against the second line's firepower, not the front's. Health from the as-played finale probe (`FinaleHoldShare` 0.85), per difficulty through `BossDifficultyHealth`; today's asset value predates the real level and is not a target.
- **Tests**: `BurrowTargetTests` (window, forward only, fallback spot, sold target), `FinaleModel` tests for the bypass, the finale probe on C1_20, `ContinentFinaleTests` re-pointed from C1_06 to C1_20, PlayMode boss smoke.

### 3.9 Generator, validator, LayoutChecks
- `ForwardDefenceSpec.Flip` (`None`, `Horizontal`): mirrors authored roads, gates, second line, nests and air routes before the checks, so the base may stand on the west edge (levels 7, 12, 16, 19). Verify base facing, `SpawnGateView`, `OverviewFraming` and the recon view on a mirrored map before the first such level ships.
- `LayoutChecks.MaxRoadLength` 141 → 165 and `MaxHeight` 26 kept, `MaxWidth` 44 kept (levels 13 and 19 need the length; Remco wants long levels).
- `LongGunReach` and `LongGunPerches` (§3.1).
- Lava: `ApproachFlats = "Fire"` and authored Fire nests (the terrain kind exists); `TerrainRules` unchanged.
- `ContinentPalette`: twelve new tint cases (§2) plus `Fire`.
- `LevelValidator`: a level that sends a Regrowing or heavy-plate troop names a counter in its roster or marks the troop as a teaser; a reward names an existing asset; a `FirstUse` trigger names a gadget the level offers.
- `Continent1ContentTests` extended: the whole unlock table of §1.1, species floors (Bulwark 11, Stinger 14, Lichenhide 15, Fire Larva 17), every boss is a species boss of a creature the level shows or the Hive Queen in 19, bosses on the main road, wave counts differ between neighbours.
- `PlanetLayout`/`CampaignCatalog`: nodes 7–20 come from the generator step; nothing by hand.

### 3.10 Balance model and bots
- **Ledger**: `TowerStats.ConditionDps/Seconds` (worth = direct fire + condition damage on the bodies it marks, capped by their remaining walk and by overkill on small bodies); `EnemyStats.RegrowPerSecond` (effective body = body + regrow × seconds under fire not held × share of the defence without Corrosion; one new rule `BalanceRules.RegrowSpreadShare`); `HeroPerkStats` for Wide Slash; Field Repair counted like the repair drone's busy share, small.
- **Growth window** gets a regrowth row (`GrowthWindow`, same waves as armour) so a defence without the sprayer may hold the grace waves and must fall after them on 16.
- **`FinalePlan.PlannedTowers`**: add the Acid Sprayer at (0, 16); the planned entries drop out as the real rewards exist.
- **Gadgets stay out of the model and the bots**: a level must be won without them on every difficulty the bots are asked to win.
- **Bots**: the sensible rung already judges guns with the ledger, so new towers come with their stats; give it the same "counter before the trait's wave" rule for Corrosion as it has for the sky gun. Plan search: at most four tower types a plan, or the search space doubles with every gun.
- **Procedure per batch of levels**: `WAVE_GRAMMAR` "How to balance a new level" with the 88s yardstick: sensible rung at x0.8 / 0.9 / 1 / 1.12, maps of fronts also on the searched plans, start-money cliffs measured on both sides. `DifficultyScale` is re-centred once, over all 20 levels, at the end; the calibration is restamped then.

## 4. Build plan

One Unity agent a round; pure C# (`Game.Balance`, specs, dialogue data) and Blender models may run beside it in worktrees. Collision files (`ProjectGenerator.cs`, `LevelContext`, `Enemy.cs`, `Commander.cs`, `LevelSpecs.Crystal.cs`) one agent at a time. Every round ends compiled, EditMode green (but the known grace gate), a PlayMode smoke of the touched levels, stills of new looks.

| Round | Builds | Remco plays |
| --- | --- | --- |
| A | `Flip`, road length, content-test scaffold, tints Canyon and Prism; levels 7 and 8 (maps, scripts, themes, dialogues) | Whistling Narrows, Medium |
| B | Balance 7–8 (search, batch, scalar, start pins). Tesla scenario and name; Wide Slash (pure, runtime, view) | Prism Causeway, Hard |
| C | Levels 9 and 10 | Sparkfield Medium; Thousand Steps Hard |
| D | Balance 9–10. Railgun scenario, `LongGunReach`/perches, Bulwark teaser checks | – (bots) |
| E | Levels 11, 12, 13 | Ironback Pass Medium (no Railgun), then Longshot Mesa |
| F | Balance 11–13. Field Repair. Regrowth + `Lichenhide` (model from a parallel Blender agent). Condition damage, heal block, Acid Sprayer (ledger first, in `dotnet`) | Any level with the debug roster: sprayer against Lichenhides |
| G | Levels 14, 15, 16 | Lichen Terraces Medium; Corroded Basin Hard |
| H | Balance 14–16. R.A.T. (gun, drop, look); lava approach and nests; Lava Ball tuning | – (bots) |
| I | Levels 17, 18, 19 | Molten Stair Medium; Kestrel Drop Hard |
| J | Balance 17–19. Gravemaw: forward burrow, last burrow, cue, model | Boss arena: Gravemaw with the cue |
| K | Level 20, finale probe per difficulty, `ContinentFinaleTests` on C1_20 | Drillhead Prime, Medium |
| L | Continent pass: ledger and ladder over all 20, `DifficultyScale` centre, calibration restamp, research and power totals, full EditMode and PlayMode, docs (`GAME_DESIGN`, `BALANCE`, `LEVEL_GUIDE`, `WAVE_GRAMMAR`, `AUDIO`, `STATUS`); Landing Site relayout if approved (Q2) | The continent in order, his choice of difficulty |

Small fixes between rounds go out at once with a named level and difficulty to play (fast playtest loop); no bot chain blocks a look or text fix.

## 5. Risks and open questions

**Blocking (answer before the round named)**

1. **Armour story (before round E).** Cragbacks are plated since level 1, so "they have grown armour" in 11–12 cannot mean the first armour. Proposal: 11 is the first *heavy* plate (Bulwark: a walking shield, bullets visibly ricochet) and the lines stay as written. Alternative: take the Cragback's pool away in levels 1–10, which undoes rounds 21a to 88 of balance. Default: the proposal.
2. **Landing Site (before round L, sooner if he wants).** Option A: leave it (his word of round 88l); Hard stays unwinnable for bots and a breach of the last two gates is the base at once. Option B: relayout as a one-road forward map (gate group at 40–70 % round the second hairpin, second line of 16, the rear-rift lesson kept behind gate 1), re-measure four cells, re-frame the cutscene's last shot. Recommendation: B, one round, after he has played Hard there once.
3. **R.A.T. direction (before round H).** The script says it drives to the base, with the creatures. Driving at them would be the more aggressive toy. Default: to the base, one data field to flip.
4. **Gravemaw's last burrow passes the gate group (before round J).** It makes the second line the stage of the finale but takes a gate group out of the fight for its last quarter. Default: yes, third burrow only.

**Not blocking (defaults apply)**

5. Fire creatures are not immune to the Lava Ball in continent 1. 
6. Arc at half on energy bodies (Wisp), so the Laser keeps a job once the Tesla exists. Default: yes, measured in round B.
7. Field Repair replaces Gate Repair on the same button rather than adding a third. Default: yes.
8. The sprayer's reagent is pale yellow-white, not green. Default: yes.
9. Level names, areas, the lines marked * and `Lichenhide` are proposals.
10. No new teaser for the Tesla (the script has none).

**Risks**

- **Cannon rows.** Armour is 35–46 % of the ground bar and the Cannon answers it; the Railgun must win heavy plate per coin on paper before level 13 is built, or 11–13 become the Cannon levels again.
- **Railgun reach** can make one cell cover two fronts or the closed approach; §3.1's check must exist before level 13's map.
- **Bot time.** 14 levels × 4 difficulties with plan search is about 4–5 minutes a level for the search and 30–55 minutes a batch cycle; the plan keeps batches at two or three levels. Bots do not play the second line or gadgets: their Hard and Psycho read harder than a person's.
- **Regrowth in the model** is new maths; a wrong `RegrowSpreadShare` shifts every level from 15 on. Calibrate it on one probe level before writing 16–19.
- **Mirrored maps** touch camera framing, base art facing and arena copies; verify in round A on level 7 before more levels use `Flip`.
- **Calibration is stale** and several docs sections (88n–88s) are not applied; round L restamps, but ledger bands read loosely until then.
- **Quartz Flats Hard** is still easy and has no lever of its own; out of S5's scope, noted for the continent pass.
