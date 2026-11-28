# S5 – Crystal Plains, levels 7–20 (spec, version 2)

2026-11-27. Version 1 is kept as `S5_spec_v1.md`; the curator's decisions that made this version are in `S5_decisions.md` (D1–D16 below). Ids never change; enums only get values appended; every number is a first value for the ledger and the bots, not a balance verdict. "Verify" marks something this spec could not read from the project.

## 0. What already exists

| Item | State |
| --- | --- |
| Tesla, Railgun | Built, in `CrystalRoster`, with roles, steps, upgrades, art. Display name is "Tesla" (`data.tower.Tesla.displayName`) and stays so. The Railgun's `DamageType.Piercing` today works on armour at x1.5 (`ProjectGenerator.Damage.cs`); D3 replaces that with a bypass (§3.1). |
| Armoured kind | `Bulwark` (155 body + 405 armour, speed 0.7), `Stinger` (80 + 210, speed 0.9, `_attackRange` 2.6, one gun strike) exist, unused in C1. Cragback is plated since level 1, so 11 is the first *heavy* plate; the script's lines stay. |
| Lava Ball, R.A.T. base | `LavaBall` (70 coins, speed 2.2) and `GroundDrone` (80 coins, speed 1.1, ram 30, look 4). Both already travel with the creatures, spawn to base. |
| Research budget | `FinalePlan.CrystalPlainsResearchBudget` 748 = 6 towers × 96 + 172; `Round66Tests` asserts it equals tiers 1–3 of every continent-0 upgrade. |
| Generator | `ForwardDefenceSpec` knows two roads (`Road`, `SecondRoad`), a base on the east edge, rectangles for the second line. `LayoutChecks.CheckRoad` demands entry at `X == 0` and the end at `Width - 1`. Nothing opens or closes a road during a level. |
| Drone energy | Being built in round 88t on the stage, not in the project yet. §1.3 describes it from the curator's brief; names are to be taken from 88t's handover. |
| Missing | Acid Sprayer, condition damage, heal block, Regrowth and its species, level events, dialogues, 14 maps, themes, wave scripts. |

## 1. Overview

### 1.1 Unlock schedule (reward of level N-1, debut in N)

| Reward of | Grants | Debut | Teaser |
| --- | --- | --- | --- |
| C1_08 | Tesla | 9 | none in the script |
| C1_09 | `Perk_WideSlash` | 10 | – |
| C1_12 | Railgun | 13 | one Bulwark alone in 11; Bulwarks in earnest in 12 |
| C1_14 | `Perk_FieldRepair` | 15 | Stingers hurting guns in 14 |
| C1_15 | AcidSprayer | 16 | Lichenhide ×2 and ×3 late in 15 |
| C1_17 | `LavaBall` | 18 | a file of 30 Fire Larvae late in 17 |
| C1_18 | `GroundDrone` (R.A.T.) | 19 | – |

### 1.2 Difficulty, length, money, research

- **Targets per cell do not change** (sensible rung Medium x1.32, Hard x0.85, skilled Psycho x0.95, Easy x1.66; the Shard Ridge yardstick of 88s). **`DifficultyScale` is frozen for all of S5** (D15): a level is moved by its own scalar, start money and script, never by the shared scale, so levels 1–6 and every measured pin stay put. `HumanSurplusAt`'s ramp flattens at level 14; its parameter is named `continentIndex` while callers pass the level: verify in Pre-A which is meant.
- **The curve 7→20 is carried by what a level asks**: one new demand per block (fast → numbers → heavy plate → wear on guns → regrowth → files → everything) and a new shape of map (§1.4).
- **Wave counts 14–20, by beat, never equal for neighbours** (D2; level 6 has 18):

  7: 15, 8: 17, 9: 16, 10: 20, 11: 14, 12: 16, 13: 15, 14: 18, 15: 17, 16: 18, 17: 16, 18: 17, 19: 20, 20: 18.
  Breathers (11, 13) are short, the wall (12) is short and dense, the peaks (10, 19) are long. A long road lowers `Budget`/`FinalBudget` per wave rather than adding bodies.
- **Bosses**: the final wave on every difficulty, one more on Hard and Psycho. **Never more than two per level, Psycho included** (D8). Written below as "final / +Hard and Psycho".
- **Gun wear rule** (D8, from 14 on): at most one wear source leans in a wave (Stinger column *or* a gun-striking raid *or* a boss volley); a raid alone damages guns and never wrecks one; `TowerDamageFactor` is not raised for S5. `Continent1ContentTests` holds the first two on the scripts; the bots report gun wear per skilled run and 14–19 Psycho stays under the Shard Ridge figure (~1640).
- **Start money**: `200 + CrystalMoneyStep × (n-1)` with `StartMoneyRule`; Hard and Psycho cells get measured pins, both neighbours played.
- **Research** (D13): the Acid Sprayer gets the same three research upgrades as every tower (96), so the budget becomes **844 = 7 × 96 + 172**, raised in Pre-A, before any S5 level is balanced. Changes together: the constant, the `BalanceSheet.Continents` comment, `Round66Tests` (its message quotes 748; the rule "budget = tiers 1–3 of every continent-0 upgrade" and the 0.55 share stay and hold because the sprayer's upgrades are tagged continent 0), the three `UpgradeDefinition`s (generated in Pre-A, shown only once the tower is owned), `ExpectedUpgradeBonus` and the ledger bands that read it. Easy research per level by `ContinentEconomy` (weights sum 25.75): level 1 pays 7 (was 6), level 7 pays 8, level 19 pays 10, the finale 13; times 2 / 3 / 5. Levels 1–6 pay one point more from then on; rewards already taken are not re-paid.

### 1.3 Drones and energy (D9)

- Drones are bought in the level with **energy**, a currency of the level only: it builds over time and each wave cleared adds a bonus; drones cost energy and nothing else; no drone is free at the start. It is not the permanent power currency (drone upgrades; formula unchanged).
- **For 7–20** the rule of 1–6 applies unchanged, with rate, wave bonus and drone prices per difficulty in data (the fields 88t adds). Per level the spec fixes only *when* the first repair drone is affordable on Medium: before the first wear source (7–13: by wave 4; 14–19: by wave 3; 20: before the cameo). A level whose first Stinger column precedes that on Easy or Medium fails `LevelValidator`.
- **Model**: the ledger's repair share starts at the wave the drone becomes affordable (no free drone means bare guns early); the sensible bot buys the repair drone when it can pay, as a person would. Longer levels bank more wave bonuses: check that 10 and 19 do not end with every drone doubled.
- **Values from 88t (2026-11-27)**: store `DroneEnergy` (HUD "Energy"), start 0, gain 0.5/s from the first wave's start (Psycho 0.75 via `BalanceRules.DroneEnergyFactor` 1.5), +10 per wave fully spawned (Psycho 15), cap 250; repair / harvest / attack 100 / 150 / 150 energy (`DroneDefinition._energyCost`, stamped into `DifficultyProfile` by `ApplyRound88t.cs`). Harvest load 6 coins (`BalanceRules.HarvestLoad`). At 33–40 s a wave the first drone lands in wave 4–5, the second in 9–10. That misses the timing rule above (7–13 by wave 4, 14–19 by wave 3) by about a wave: S5 levels meet it with a **per-level start energy** in `LevelDefinition` (data, like per-level start money; Pre-A adds the field, default 0, `LevelValidator` checks the timing). Open from 88t: the wave ledger still prices the harvester at 150 coins as a stand-in for the energy wait; re-solve only if a level's waves come out wrong.
- **Field Repair is not a second repair drone**: the drone is slow, automatic and everywhere; Field Repair is instant, on a button, and only where Spencer stands (§3.7).

### 1.4 Shapes (D1)

Forward defence stays the grammar (gates mid-road, a breach hurts and leaves a chance, a small second line). Two rules on top: **every one-road map has two gate groups more than a ground gun's reach apart, or gates in series**; **no map lets one kill zone hold every ground gun** (`LayoutChecks.SpreadKillZones`: the largest zone holds at most 60 % of the build cells outside the second line). No moving gates.

Shapes: two fronts 3 + 2 (12, 19, 20); one road with two groups (7, 9, 13, 15, 18); island bridges (8); vertical terraces (10); fortress with gates in series (11); three fronts (14); centre base in a crater (16); late-opening road (17). Generator work per shape in §3.9.

Base on the west edge (`Flip`): 7, 12, 19.

### 1.5 Surprises (D7)

"A nest opens behind the gates" is used twice: 7 and 14. The others, cheapest first: wave-script only (lone creature, reverse order, unbroken surge, feint, flyers from a new direction); `LevelEvent` (lightning, whiteout, supply drop, quake, boss cameo); `RouteSchedule` (a road opens in 17, a span falls in 19). Each has a ground or UI telegraph and a Voss or ORA line.

## 2. Levels 7–20

Common: `Key` C1_NN, `Theme_C1_NN`, `Waves_C1_NN`, dialogues `Dlg_LNN_*` (OncePerSave), a Voss scan hint per new species, bosses on the main road. Lines marked * are proposals.

| # | Name | Shape, gates | Base | Waves | Bosses (final / +Hard, Psycho) | Demand | Surprise |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 7 | Whistling Narrows | one road, 2 + 2 round two hairpins | W | 15 | RollerKing / PackAlpha | fast | rear-rift stampede (nest 1 of 2) |
| 8 | Prism Causeway | islands and bridges, 3 + 2 | E | 17 | PackAlpha / RollerKing | two fronts, little ground | flyers out of the lake |
| 9 | Sparkfield | one road, 2 + 2 | E | 16 | BroodMother / CoreWisp | bunched packs | lightning |
| 10 | Thousand Steps | terraces, 2 + 2 + 1 | E | 20 | BroodMother / RollerKing | numbers | unbroken surge |
| 11 | Basalt Gate | fortress, 5 in series | E | 14 | PackAlpha / StormMatriarch | depth | the lone Bulwark |
| 12 | Ironback Pass | two fronts, 3 + 2 | W | 16 | CrystalWarlord / BroodMother | heavy plate | whiteout |
| 13 | Longshot Mesa | one road, 2 + 2 on two legs | E | 15 | CrystalWarlord / RollerKing | reach | tanks before escort |
| 14 | Hollow Strata | three fronts, 2 + 2 + 1 | E | 18 | AcidEmpress / CrystalWarlord | wear | every nest opens (nest 2 of 2) |
| 15 | Lichen Terraces | one road, 2 + 2 far apart | E | 17 | AcidEmpress / PackAlpha | keep guns alive | supply drop |
| 16 | Corroded Basin | centre base, 3 + 2 from opposite rims | centre | 18 | CrystalWarlord / AcidEmpress | regrowth | herd feint |
| 17 | Ember Shelf | one road 2 + 1, late road 2 | E | 16 | StormMatriarch / CrystalWarlord | air, a second front mid-level | the crust breaks |
| 18 | Molten Stair | one road, 2 at the head + 2 at the foot | E | 17 | RollerKing / AcidEmpress | files | Rollers down the Stair |
| 19 | Kestrel Drop | two fronts, 3 + 2, long | W | 20 | HiveQueen / CrystalWarlord | everything | the span falls |
| 20 | Drillhead Prime | two fronts, 3 + 2, rig | E | 18 | Gravemaw / CrystalWarlord | spread and second line | rig falls; cameo at 10 |

**7 – Whistling Narrows.** Story: fast creatures test the Chrono Field. `Dlg_L07_Start`* ORA: "Fast contacts on every scan. The canyon funnels them." Spencer: "Then we slow the funnel." Theme "Canyon": rust-violet rock, pale dust, long side light, dust streamers. Map 42×22, road ~120, an S; a pair of gates at each hairpin (shares ~0.35 and ~0.62), each with its own zone; two rifts, one behind the first pair. Roster: Roller from wave 1, Prowler packs of 4, Skitter, Cragback, Shalebat, Skyray raids. Surprise: wave 9, eight Rollers out of the rear rift. Feel: Medium a small step above Crysium Vein. Built second, after `Flip` is proven (§3.9).

**8 – Prism Causeway.** `Dlg_L08_Start`* Voss: "I'm close to something, Spencer. The crystals can power more than lights. Hold this one for me." Theme "Prism": near-black water, white-violet glass islands, the brightest bloom so far. Map 42×24: two causeways hopping four islands each; **build ground exists only on the islands** (5–9 cells each), gates on the bridgeheads; a gun covers one bridge or one bridgehead, never both causeways; gadgets carry more. Roster: Prowler packs of 5, Roller, Skitter packs, Wisp, Tidebat (new to C1), Skyray. Surprise: wave 11 leans north and Tidebats rise from the lake beside the south bridgehead, a direction no raid has used. Feel: Hard asks for both fronts opened in two waves. Built first: unflipped.

**9 – Sparkfield** (Tesla). `Dlg_L09_Start` ORA: "Tesla online. Power source: Crysium. Consumption: zero." Theme "Storm": indigo ground, electric white-yellow, sheet lightning, crystal pylons. Map 40×22, road ~110, two tight hairpins, a gate pair at each, build cells within 3.5 of both bends. Roster: Skitter packs of 12 at 0.3 s, Prowler packs of 6, Wisp, Cragback, Skyray. Teaches: a bunched *running* pack is the Tesla's; the capped Cannon misses runners. Surprise (`LevelEvent.Lightning`): from wave 9 a strike lands each wave on a marked cell (ring 2 s ahead): a gun within 1.5 is silenced 3 s, a Tesla there is overcharged 6 s instead. Feel: generous on Medium.

**10 – Thousand Steps** (peak; Wide Slash). `Dlg_L10_Start`* ORA: "Contact count exceeds all previous engagements." Spencer: "Good thing I sharpened the blade." Theme "Terrace": slate-blue steps, cold white light, cyan rails. Map 44×24: **one road zigzagging down three terraces**, a gate group on each (2, 2, 1); terrace-edge cells are high ground that see the leg above and the leg below, so reach is bought with height; Spencer's posts at the two upper groups. Roster: every soft species in the continent's largest numbers, Cragback packs, Shalebat, Skyray. Surprise: waves 14–16 run as one unbroken surge (no pause, a contact counter in the HUD, music up). Feel: the first level where Hard takes a second try.

**11 – Basalt Gate** (breather; armour teaser). `Dlg_L11_Armour` (FirstSighting Bulwark) Spencer: "My rounds are bouncing off! What is this?" ORA: "Analysis: natural armour, formed from stone and crystal." Theme "Basalt": charcoal columns, steel-blue light, amber seams. Map 40×22: **one straight-ish corridor ~125 with five single gates in series**, 18–22 cells apart, each with a zone of 12–15 cells between basalt blocks; no zone reaches the next gate. Roster: Cragback packs, Skitter, Prowler, Shalebat; **no raids before wave 10**. Surprise: wave 9 is one Bulwark, alone on an empty road, grinding gate after gate while bullets visibly ricochet (killable by Cannon level 2); a pair in wave 13.

**12 – Ironback Pass** (the wall; no Railgun yet). `Dlg_L12_Won` Voss: "They have grown armour. They are learning from us. Give me a moment, I'll find an answer." Theme "Pass": cold grey rock, snow-dust, hard rim light. Map 42×24, two fronts, gates 3 + 2; start money opens a Cannon on each. Roster: Bulwark (loose, a blast apart; wave 6 on Easy/Medium, wave 4 on Hard/Psycho), Cragback, a Skitter escort heavy enough that Cannons alone drown, Skyray; mines strip plate, so gadgets matter. CrystalWarlord's armour regrowth kept small. Surprise (`LevelEvent.Whiteout`): a snow squall blanks the wave preview and the lean call for waves 10–11; a Bulwark pair walks the quiet front. Feel: Medium winnable with upgraded Cannons and Spencer.

**13 – Longshot Mesa** (Railgun; breather). `Dlg_L13_Start` Voss: "Railgun. A slug at a fraction of light speed. Armour or not, this goes through." Theme "Mesa": dusty rose, long violet shadows, white-hot accents. Map 44×24, one road ~155 round a mesa, a gate pair on each leg; mesa cells are named perches (reach 6.6) that see both legs. Roster: Bulwarks **loose and in pairs** (the Railgun's fight; columns bunched tight are the Cannon's and appear once, late, to show the difference), Cragback, Skitter, Roller, Skyray. Surprise: wave 8 arrives in reverse order, three Bulwarks leading at walking pace with the Skitters stacked behind them; break the plug late and the swarm arrives whole.

**14 – Hollow Strata** (story turn). `Dlg_L14_Between` Voss: "The AI found the pattern. They live IN the elements. Under the ground, in the rock. That is why our scans saw nothing." Theme "Hollow": dark teal cave-plain, violet glow from every opening, spores. Map 44×24, **three short fronts, one per element**: rift (Cragback, Shalebat; 2 gates), sand (Dustbat; 2), pool (Tidebat; 1); they meet at ≥ 80 %; start money opens two fronts, the third is held by Spencer and gadgets at first. Roster: Stinger debuts, Bulwark, Skitter, Prowler, three bats, Skyray. Surprise: wave 13, every nest opens at once, small groups on both sides of all three groups. Feel: tense but fair; guns visibly wear (within the wear rule).

**15 – Lichen Terraces** (Field Repair; regrowth teaser). `Dlg_L15_Regrow` (FirstSighting Lichenhide) Spencer: "I just hit that one, and now it's whole again?" ORA: "Confirmed. Tissue regrowth while moving." Voss: "What leaves your kill zone wounded arrives at the next one whole." Theme "Lichen": grey-green stone, gold glow, warm fog. Map 42×24, one road up three terraces; **two gate pairs with ~35 cells of bare road between them**, so regrowth is seen where it bites; Spencer's post at the upper pair with 10+ build cells within 3.5. Roster: Stinger, Skyray gun strikes, Bulwark, Skitter, Mossbat; Lichenhide ×2 at wave 12, ×3 at wave 15. Surprise (`LevelEvent.SupplyDrop`): after the wear wave (10) a colony pod lands at Spencer's post with coins and energy, the one *good* surprise of the continent.

**16 – Corroded Basin** (Acid Sprayer). `Dlg_L16_Start` Voss: "If they keep healing, we make the damage stay. An acid that keeps eating, all the way down the road." Theme "Verdigris": pale blue-green crust, steam vents, cyan pools. Map 44×24: **the base stands in the middle of a crater**; two roads spiral in from the west and east rims (gates 3 + 2 on the rim walls), the second line is a ring round the base; long walks suit a film that keeps eating. Roster: Lichenhide (loose from wave 3, herds of 4 later, grace window), Bulwark, Skitter, Stinger, Skyray. Surprise: wave 12 calls the herd on the west rim; half of it walks the east. Feel: comfortable with a sprayer per front; without one the defence falls inside the fall window.

**17 – Ember Shelf** (lava; files teaser). `Dlg_L17_Between` Voss: "They even survive in lava. What are these creatures?" Theme "Ember": black shelf, orange light from below, heat shimmer, ash. Map 42×22: one road ~130 along the shelf (gates 2 + 1) and **a second road sealed under a lava crust** with its two gates and build ground visible from wave 1 (cracks glow brighter each wave); it opens at wave 8 (`RouteSchedule`; Hard/Psycho wave 6). Roster: Lichenhide, Bulwark, Skitter, Prowler, Emberbat, Skyray; a file of 30 Fire Larvae at waves 12 and 15, on the new road. A quake (decor cracks) at wave 14 foreshadows the finale. Feel: air heavy, but raids never lean with a Stinger column.

**18 – Molten Stair** (Lava Ball). `Dlg_L18_Start` Voss: "If they use lava, so do we." Theme "Molten": deep red-black, lava channels beside the road, strong bloom. Map 44×22: one road with a 40-cell straight; a gate pair at its head and one at its foot, so the Stair itself is the ball's lane between two zones. Roster: Fire Larva and Skitter files (0.25 s apart), Lichenhide and Bulwark as tanks, Emberbat; raids only from wave 9. Surprise: wave 11, twelve Rollers down the Stair at full roll. The ball is a pleasure, never required.

**19 – Kestrel Drop** (R.A.T.; hardest ordinary level). `Dlg_L19_Start` ORA: "R.A.T. ready for drop." Spencer: "Finally some help on the ground." Theme "Dusk": amber horizon, purple ground, colony floodlights. Map 44×26, two long fronts (main ~160, track ~95) over a ravine, gates 3 + 2, every element nest once. Roster: everything of 1–18 in rotation. Surprise (`RouteSchedule`, close): the north span groans from wave 11 and falls in wave 14; what has crossed keeps walking, everything after it comes south. A R.A.T. dropped on the south road buys the time to re-site guns. A quake at wave 17. Feel: Hard a real test, Psycho brutal within the wear rule.

**20 – Drillhead Prime** (Gravemaw). `Dlg_L20_Tremor`* (WaveStart 4) ORA: "Seismic activity under the main drill."; `Dlg_L20_Won` ORA: "Crystal Plains secured. Extraction at full capacity." Spencer: "Five more continents, Doc." Voss: "I know. And they are different there." Theme "Drill": near-black ground, white floodlights, yellow hazard light, orange in every crack. Map 44×24, two fronts; the colony rig beside the base; **surfacing rocks and cracks stand on the map from wave 1**, marked in the recon view. Quakes at 4 and 14; **cameo at wave 10**: it surfaces on a rock in the main zone, roars, takes fire for its window and dives. Wave 18: Gravemaw; Hard and Psycho add CrystalWarlord at 11. Feel: Medium won by a player who builds at the rocks and keeps a second line; never a wall (`MaxBossMechanicShare` 0.35).

## 3. Systems

### 3.1 Tesla and Railgun
- **Tesla**: name stays "Tesla". Role scenario "six Prowlers bunched, running" (Mob + Fast): it wins by hitting runners, its Mob edge over the Cannon alone is thin. Arc at 0.5 on energy bodies so the Wisp stays the Laser's, measured in round B.
- **Railgun bypasses plate** (D3): `DamageTypeRule` gains `BypassesArmour`; set on `Piercing`, whose armour factor 1.5 goes. `Hits.Deal` sends such damage to the body with the pool untouched; the same rule lives in the pure armour arithmetic (`ArmourMix`) so ledger and `StreamDuel` agree. The Cannon *strips* plate for everyone; the Railgun *ignores* it on one target.
- **Paper gate before level 13 is built**: one Bulwark has 155 body, so two level-1 slugs (80 each, 2.2 s apart) kill it: about 9.7 s per 100 coins against the Cannon's 17.0 in COMBAT_RULES §4 (the Railgun's old figure was 45.3). The scenario "Bulwarks a blast apart" must be won by the Railgun per coin with margin 1.3; "four Bulwarks bunched" must be won by the Cannon. Both in `CombatRules._scenarios`; if either fails, slug damage moves, not the levels. Also check a Cragback or Stinger dying to one slug does not make the Railgun the best gun of levels 1–12.
- **Bosses**: a bypass also ignores CrystalWarlord's regrowing plate; this goes in the boss model with the heal block (§3.4).
- **Out-ranges the Stinger**: the Railgun reaches 6. The Stinger's `_attackRange` is 2.6 today, under every ground gun's 4–4.3. Proposed for round F: raise it to 4.5, so only the Railgun (and high ground) is out of its sting. See `S5_decisions.md`, flags.
- **`LongGunReach`** (`LayoutChecks`): no open cell outside the second line reaches the approach road at 6.6 unless it is a named perch (`ForwardDefenceSpec.LongGunPerches`); two fronts' gate groups are not both in reach of one cell. In round D it runs first **as a report over levels 1–12**, because the Railgun is owned on replays; the curator decides per finding whether a replay may break it or a cell closes.

### 3.2 Armoured kind
No new code. Bulwark from 11, Stinger from 14. Heavy plate is paced by the script and `CounterAffordability`: on Easy and Medium the first troop walks in only after the model's player can afford the counter. Tests: `NoHeavyPlate_BeforeLevel11`, `TeaserTests` for 11.

### 3.3 Regrowth
- **Data** (`EnemyDefinition`): `_regrowPerSecond` (share of the body), `_regrowDelay`. Body only.
- **Trait**: `EnemyTraits.Regrowing = 64` through a new **overload** of `CombatRules.TraitsOf` (the ten existing call sites keep theirs); answered by `TowerRole.Corrosion = 7`; its own `RoleScenario` and a row in the existing `GraceWindows` (no second window mechanism).
- **Logic**: slow, condition and regrowth move out of `Enemy.cs` into one pure `Game.Combat.Afflictions`, owned by `Enemy`, one `Tick(dt, Health)`, cleared in `Enemy.Initialize` beside today's slow reset. The arithmetic is one pure static, `ConditionRule` (§3.4).
- **Readability** (D5), three places:
  1. **Health bar**: while regrowing, the bar's leading edge glows gold-green and rising chevrons run on the refilling segment; while conditioned, a pale film lies over the bar with a struck-out plus. `WorldBar` gets the two states from `Enemy` events (`RegrowthChanged`, `Conditioned`, `ConditionEnded`).
  2. **Wave preview chip**: regrowers carry the same chevron mark; the Codex explains it.
  3. **Voss**, once, in 15: "What leaves your kill zone wounded arrives at the next one whole."
  On the body, `RegrowthView` adds a soft knit and motes; the bar is the signal.
- **Species `Lichenhide`** (new; Blender, alien-design rule: a low six-limbed grazer with a split crystal back overgrown by glowing lichen). Body 300, no armour, speed 0.7, regrow 0.05 after 1.2 s.
- **Tests**: `AfflictionsTests` (delay, rate, reset on hit, blocked, never above max, pool reuse), `CombatRulesTests` (trait, scenario "three Lichenhides two cells apart" won by the sprayer at 1.5), `TeaserTests` for 15.

### 3.4 Acid Sprayer, condition, heal block
- **Tower** `AcidSprayer`, targets Ground, role Corrosion. `DamageType.Acid = 8` (Armour 0.5, Air 0), `ProjectileStyle.AcidSpray = 9`, `TowerShape.AcidSprayer = 14`.
- **Condition is a share of the maximum body** (D4). `TowerLevel`: `ConditionShare` (per second), `ConditionSeconds`, `ConditionCap` (dps ceiling, so a boss is not melted). First numbers: 120 coins; spray 4 damage, 2 shots/s, range 3.4; condition 4 %/s for 6 s, cap 30; step 1 "Stronger reagent" (6 %/s, cap 45); step 2 "Clinging film" (10 s). On a Skitter (11 body) the film is 0.4 dps: nothing. On a Lichenhide it is 12 dps and its 15/s regrowth is off.
- **The heal block is the headline**; role line*: "Stops them healing. The film keeps eating." 
- **It must not be the best swarm gun**: `TowerRolesTests` holds, per coin, sprayer < Laser and < Tesla on the swarm and mob scenarios by a clear margin (0.6), and loses on armour; an upgrade beats a second sprayer.
- **Aim**: prefers the creature nearest its goal that is not yet conditioned, as a predicate or second pass on `TargetRegistry.FindBest`; when all in reach are marked it falls back to plain nearest-goal.
- **Logic**: **side interface `IConditionable`** in `Game.Combat` (`ApplyCondition`, `IsConditioned`); `Projectile` tests `is IConditionable`; `ITargetable` and its fakes are untouched. Strongest wins and the timer refreshes; no stacking. **Ticks in pulses** through `Cadence` (0.5 s) via `Hits.Deal(..., splash: false)`: frame-independent for the 0.2 s probe steps, no per-frame `DamagedBy`, and a hidden boss is not burnt underground. Bounty credit to the tower.
- **One rule, three callers**: pure static `ConditionRule` (damage of a pulse from share, cap and body; regrowth per second with and without block) used by `Afflictions` (runtime), `Ledger` and `StreamDuel`.
- **Heal block = one number**: `Health.HealFactor` (1 by default), set by `Enemy` from `CombatRules._conditionedHealFactor` (0) while conditioned; `Heal` and `RestoreArmor` multiply by it; `Refill` and `Extend` ignore it (test: towers, Spencer, drones and the base never change). No bool.
- **Bosses**: the factor also switches off CrystalWarlord's plate regrowth and AcidEmpress's dive regeneration (levels 12–20, 14–19). That is the designed counter, so it stays, and the model says so: `BossDefinition.ConditionHealFactor` (data, default the rules' value; a lever if one sprayer trivialises a boss), and `MechanicLossSeconds`/`FinaleModel`/`BossDifficultyHealth` get a row "counter owned" from level 16 (sprayer) and 13 (Railgun bypass). Both bosses are re-measured in F2.
- **`InputHash`** adds the new tower and enemy fields only when non-zero, so no stored hash moves.
- **View**: `ConditionView` (film, thin steam, fading drips), spray cone, `Vfx_AcidSplash`, sounds. **Reagent pale yellow-white with cyan steam**; acid green stays the aliens'.
- **Tests**: `ConditionRuleTests`, `HealFactorTests`, `TowerRolesTests`, `Continent1ContentTests` (not before 16).

### 3.5 Lava Ball
Debut 18; 70 coins, burn 55/s, speed 2.2, radius 0.9. One ball through a file of 30 larvae pays for itself, not for three. Fire creatures are not immune in C1.

### 3.6 R.A.T. (D10)
- Asset `GroundDrone`, display name "R.A.T.", kind `Roller`, **look stays `PathObjectLook.GroundDrone`** (new model behind it). **No `_travel` field**: it drives with the creatures to the base, as the Lava Ball does.
- **Fast enough to catch leakers**: Skitter 1.6, Prowler 1.5, Roller 1.4 (walking), Fire Larva 1.3; the asset's 1.1 catches none. First number **2.0** (under the Lava Ball's 2.2). It closes on the leader, and a new `_paceRange` (2.5) makes it match the pace of the foremost creature within that range instead of driving through, so it escorts the head of the leak and shoots it. With nothing ahead it drives on and **parks at the base ring as a turret** for `_parkSeconds` (20), then expires. Verify what a roller does at the road's end today.
- **Data** (`PathObjectDefinition`, zero = off): `_shotDamage` 8, `_shotInterval` 0.3, `_shotRange` 3, `_shotDamageType` Bullet, `_dropSeconds` 2.5, `_paceRange`, `_parkSeconds`. 110 coins, ram 30/s.
- **Logic**: pure `RollerGun` (`Cadence`, `TargetRegistry.FindBest`, `Hits.Deal`), called from `PathObject.UpdateRoller`; inert during the drop. Events `Deployed`, `Fired`, `Parked`.
- **View**: treaded model; `RatDropView` (carrier drone from the base, light beam); no logic waits on it.
- **Tests**: `RollerGunTests`; `PathObjectTests` (inert during the drop, pacing, parking, the Lava Ball unchanged, **worth per coin against a slow and a fast file**: ram time grows with pacing and must not make it a better buy than a gun); PlayMode smoke on 19.

### 3.7 Wide Slash and Field Repair
- **Wide Slash**: `HeroPerkDefinition` gains `_meleeTargets` (3), `_meleeReachMultiplier` (1.25), `_extraTargetShare` (0.6); `HeroPerkModifiers` gets the fields with defaults so `From` stays the only builder. `Commander.StrikeOnce` calls the existing **`TargetRegistry.FindBest(origin, range, mask, except, exceptCount)`** up to N times with a small cached except array: no sort, no allocation. Event `Slashed(int bodies)`; view: wide-arc clip, wider `BladeAura`. Ledger: `HeroPerkStats`.
- **Field Repair** (round D): `HeroAbilityKind.FieldRepair = 2`; `Ability_FieldRepair`; **`HeroAbilityDefinition._upgradedBy`** on `Ability_GateRepair` (perk + replacement): `Commander.BuildAbilities` swaps the definition at the same index when the perk is owned, so slot, HUD and input are untouched. **Effect, instant and on demand**: the guarded gate +40 % and every standing gun and base turret within 3.5 of Spencer +30 % of its full health, at once; wrecks are not raised (that is the drone's job). `IStructure.RestoreShare(float)`; `HeroAbilityEffects` gets the `StructureRegistry`; "paid only when something is repaired" lives in `CanApply`. Cooldown 25 s, 40 coins. View: one weld beam per repaired structure, white-cyan. Ledger: a burst against a wear spike, separate from the drone's busy share.
- **Tests**: `HeroPerkTests`, `HeroAbilityTests` (swap by perk, standing structures only, not paid when nothing is hurt), `HeroTests` unchanged without perks.

### 3.8 Gravemaw at Drillhead Prime (D6)
Built: entrance under the rig, burrows at 75 / 50 / 25 %, crack line, red ring, throw (40 %, never a wreck), mine stun, rage, gate climbing. Changes:
- **Known surfacing spots**: it surfaces only on the level's rocks and cracks (`BurrowPower` takes the level's spots; forward only, 6–22 cells ahead on its own road; the "ahead on its own road" predicate is cached, not a lambda per burrow). They are visible and marked from wave 1, so "build where it comes up" is a plan.
- **Weak-point window**: after each surfacing it is exposed for `_exposedSeconds` (2.5) with a glowing weak point. Damage taken in the window, as a share of its health (`_windowBreakShare` 0.04), shortens the next burrow's reach step by step; at full break the next burrow is **cancelled** and it walks. The mine stun lengthens the window.
- **The last burrow may pass the gates** (`_lastSurfacesPastGates`): at 25 % it comes up on the rock at the head of the second line, **unless the window before it was broken**, then it surfaces inside the zone. Telegraph: `_lastTelegraphSeconds` 6 (others 3), the crack line drawn the whole way, alarm, ORA line, the second-line rock pulsing.
- **The rig's fall costs no base health**: spectacle, an energy and repair loss at most (the rig is not the base).
- **Cameo at wave 10** (§2).
- **Direction cue**: event `SurfaceAnnounced(Vector3 where, float seconds)` **on `ContinentBossBrain`/`IBossSignature`**, so `BossCueView` (edge arrow with countdown off-screen, ground ring and chevrons on the spot) serves later bosses.
- **Model**: gates bypassed are **derived in `FinaleModel` from the level's gate shares and the 25 % threshold** (no typed-in `ExpectedGatesBypassed`), weighted by a `WindowBreakShare` per difficulty rule (how often the modelled player cancels); the finale probe asserts the derived value. Health from the as-played finale probe per difficulty.
- **Tests**: `BurrowTargetTests` (spots, window, cancel, last burrow both ways), `FinaleModel` tests, finale probe on C1_20, `ContinentFinaleTests` re-pointed from C1_06 **only in round K** (say so in the test name), PlayMode smoke.

### 3.9 Generator, validator, LayoutChecks
- **`Flip` is a transform, not a mirror of inputs** (D12): applied in `RoadGenerator.BuildForward` to the finished `RoadLayout` (cells, gates, nests, air routes, corridor rows); `LayoutChecks` gets one `BaseEdge` (`East`, `West`, `Centre`) in place of the `X == 0`/`Width - 1` tests; air-route corners follow it. Wide roads widen right of travel, which is chiral, so the transform mirrors the *result*. **Proof before any map uses it**: in the engine-free `dotnet` model, Shard Ridge flipped gives the same kill-zone, second-line, emergency-spot and road counts and the same ledger verdicts. Then verify base facing, `SpawnGateView`, `OverviewFraming` and the recon view on level 7.
- **`BuildIslands`** (8): rectangles of build ground; all else off-road is liquid.
- **`SpreadKillZones`** (all), **`SeriesGates`** (11: single gates, zone 12–15 cells each, spacing above ground-gun reach), terrace groups (10).
- **`ExtraRoads`** (14): a third authored road with its own gate shares; `FrontLedger` takes N fronts.
- **`BaseEdge.Centre`** (16): roads enter from both edges and end at the centre; the second line is a ring; `OverviewFraming` and air routes checked.
- **`RouteSchedule`** (17, 19; runtime, `Game.Levels`): per road `OpensAtWave`/`ClosesAtWave` in `LevelDefinition`; only spawns read it, a creature on the road never re-paths; event `RouteChanged` for the view (crust, span) and the wave preview. Validator: a road that opens has gates and build ground; never zero open roads.
- **`LevelEvent`** (`Game.Levels`, data on the wave script): kind (`Lightning`, `Whiteout`, `SupplyDrop`, `Quake`, `BossCameo`), wave, cells, seconds, amount. Pure scheduler, events out; views and HUD listen. Lightning reuses the tower silence the boss powers use (verify it is reachable outside `BurrowPower`).
- `MaxRoadLength` 141 → 165; check `MaxNestShare`, `ScreenHalfX` and the `OverviewFraming` tests at 165.
- **Files**: `LevelSpecs.Crystal.cs` (498 lines for six levels) becomes partials per block in round A: `LevelSpecs.Crystal.01_06.cs`, `.07_10`, `.11_13`, `.14_16`, `.17_20`; the same for `ProjectGenerator.Story.Crystal.cs`. Check `ContinentPalette` is a table before adding twelve tints.
- `LevelValidator`: a Regrowing or heavy-plate troop names a counter in the roster or is marked a teaser; rewards and `FirstUse` triggers name existing assets; the energy rule of §1.3.
- `Continent1ContentTests`: the unlock table, species floors (Bulwark 11, Stinger 14, Lichenhide 15, Fire Larva 17), ≤ 2 bosses on every difficulty, wave counts 14–20 and unequal neighbours, at most two "rear nest" surprises, the wear rule.

### 3.10 Balance model and bots
- **Ledger and `StreamDuel`** call `ConditionRule` and the armour bypass; `EnemyStats.RegrowPerSecond` (effective body grows with seconds not held under fire × share of the defence without Corrosion; one rule `BalanceRules.RegrowSpreadShare`); `HeroPerkStats`; energy timing of the repair drone.
- **Regrowth calibration** (F2): one probe level (a copy of Shard Ridge's road with Lichenhide herds, test-only) played by the bots with and without sprayers; `RegrowSpreadShare` is set where model and probe agree, before 14–16 are written.
- **`FinalePlan.PlannedTowers`**: Acid Sprayer at (0, 16); entries drop out as real rewards exist.
- **Gadgets stay out of model and bots.**
- **Bots**: "counter before the trait's wave" for Corrosion as for the sky gun (F2). **Plan search cap** (Pre-A, needed by level 9's fifth ground gun): one gun per role the level's traits ask for, at most four types a plan.
- **Per batch**: `WAVE_GRAMMAR` "How to balance a new level" with the 88s yardstick; maps of fronts also on searched plans; start-money cliffs measured both sides. No shared scale moves.

## 4. Build plan

One Unity agent a round; pure C# and Blender work may run beside it; collision files one agent at a time. Every round ends compiled, **EditMode fully green** (no known red after Pre-A), a PlayMode smoke of touched levels, stills of new looks. A round's "Remco plays" goes out as soon as it is playable (fast playtest loop); bot batches never block it.

| Round | Builds | Remco plays |
| --- | --- | --- |
| Pre-A | Housekeeping: calibration restamp; the stale grace gate in `CombatRulesTests` fixed (or `[Ignore]` with a reason, curator's call); plan-search cap; research budget 844 with the sprayer's upgrades, `Round66Tests`, `ExpectedUpgradeBonus`; `DifficultyScale` frozen (a test pins the four values); obsolete files deleted from the list in `S5_decisions.md` after the curator's yes; energy (88t) merged and stated per difficulty | Shard Ridge Medium once: nothing changed |
| A | Spec partials; `BuildIslands`, `SpreadKillZones`; **level 8**; `Flip`/`BaseEdge` proven in `dotnet` on Shard Ridge; then **level 7**; tints Canyon, Prism | Prism Causeway Medium, then Whistling Narrows Medium |
| B | Balance 7–8 (search with the cap, batch, scalar, pins). Tesla scenario; Wide Slash; `LevelEvent` (Lightning, surge) | Prism Causeway Hard |
| C | Terrace groups; levels 9 and 10 | Sparkfield Medium; Thousand Steps Hard |
| D | Balance 9–10. Railgun bypass + paper gate + scenarios; `LongGunReach` report over 1–12 and perches; `SeriesGates`; **Field Repair** | Thousand Steps with Field Repair from the debug roster |
| E | Levels 11, 12, 13 (`Whiteout`) | Basalt Gate Medium; Ironback Pass Medium; Longshot Mesa |
| F | Balance 11–13. **Runtime only**: `Afflictions`, `ConditionRule`, `IConditionable`, `Health.HealFactor`, health-bar states, preview chip, Lichenhide, Acid Sprayer and views; Stinger range | Debug roster: sprayer against Lichenhides, read the bars |
| F2 | Ledger and `StreamDuel` rows, role scenarios, regrowth probe level, `RegrowSpreadShare`, bot Corrosion rule, boss rows (Warlord, Empress), `InputHash`. G does not start before F2 is green | – (bots); the probe level if he likes |
| G | `ExtraRoads`, `BaseEdge.Centre`, `SupplyDrop`; levels 14, 15, 16 | Hollow Strata Medium; Corroded Basin Hard |
| H | Balance 14–16 with the wear report. R.A.T.; `RouteSchedule`; lava approach and nests; Lava Ball tuning | Lichen Terraces Medium |
| I | Levels 17, 18, 19 | Ember Shelf Medium; Kestrel Drop Hard |
| J | Balance 17–19. Gravemaw: spots, window, last burrow, cue, cameo, model | Boss arena: Gravemaw with rocks and the cue |
| K | Level 20, finale probe per difficulty, `ContinentFinaleTests` on C1_20 | Drillhead Prime Medium |
| L | Continent pass, **checks and docs only**: ledger and ladder over all 20 with per-level scalars, research and power totals, energy over long levels, gun wear 14–20 on Psycho, full EditMode and PlayMode, docs (`GAME_DESIGN`, `BALANCE`, `LEVEL_GUIDE`, `WAVE_GRAMMAR`, `AUDIO`, `STATUS`). No re-centre | The continent in order, his choice of difficulty |
| optional | Landing Site, lighter relayout (one road, three gates, small second line), only on Remco's yes after he has played Hard there; own round, four cells re-measured, cutscene's last shot re-framed. Does not block S5 | Landing Site Hard |

## 5. Open questions and risks

**For Remco (none blocks round A)**
1. Landing Site lighter relayout: yes or no, after one Hard run.
2. Level names, lines marked *, `Lichenhide`, the surprise per level (§1.5) are proposals.
3. Stinger sting range 2.6 → 4.5 (so "the Railgun out-ranges it" means something).

**For the curator** (details in `S5_decisions.md`)
- The grace gate: fix or `[Ignore]`.
- Obsolete-file list: confirm before deletion.
- Energy field names and first values from 88t: filled in §1.3 (2026-11-27).

**Risks**
- **Generator scope.** Five new shapes and two runtime mechanisms (`RouteSchedule`, `LevelEvent`) are more than v1's one template. Each has a fallback inside forward defence (11: two groups; 14: two fronts with three nests; 16: edge base; 17: both roads open; 19: scripted feint); take it when a shape costs more than a round.
- **Railgun bypass** makes body, not plate, what matters for one gun: Cragbacks and Stingers die to one slug. The paper gate and a replay check of 1–12 come before level 13.
- **Share-of-body condition** on bosses rests on `ConditionCap`; without it one sprayer out-damages a Railgun on a boss.
- **Budget 844** lifts `ExpectedUpgradeBonus` for levels 1–6, which Remco has played; Pre-A re-runs the ledger bands there and reports any cell that leaves its band before anything else moves.
- **Bot time**: 14 levels × 4 difficulties; batches of two or three levels. Bots do not play the second line, gadgets, Field Repair or the weak-point window: their Hard and Psycho read harder than a person's, and the finale's cancel rate is a rule, not a measurement.
- **Energy on long levels** (10, 19) may fund every drone; watch in rounds C and I.
