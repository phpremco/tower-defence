# S5 – curator decisions (2026-11-27)

Decisions on `S5_spec_v1.md` after the two critiques (`S5_critic_design.md`, `S5_critic_arch.md`). They are folded into `S5_spec.md` (version 2); the section in brackets is where.

## Design

| # | Decision | Why |
| --- | --- | --- |
| D1 | Layout variety: island bridges (8), vertical terraces / high ground (10), single-road fortress with gates in series (11), three fronts per element (14), centre base in a crater (16), late-opening lava road (17). Every one-road map has two gate groups or gates in series; no map where one kill zone holds every ground gun. Forward defence stays the grammar elsewhere. No moving gates now. [§1.4, §2, §3.9] | Seven "two fronts, 3 + 2" maps would play the same, and a one-road level with one zone is all or nothing (88s). |
| D2 | Wave counts 14–20 shaped by beat (breathers 14–15, the level-12 wall 16, peaks and finale up to 20), never equal for neighbours. [§1.2] | 18–24 only rising made a lost Hard run an evening; losses land in the last boss wave. |
| D3 | Railgun: the slug bypasses plate and out-ranges the Stinger; it must beat the Cannon per coin against heavy plate on paper before level 13. The Cannon stays the splash/cluster answer. [§3.1] | Cannon 17.0 against Railgun 45.3 s per 100 coins on armour: without a job of its own, 11–13 are Cannon levels again. |
| D4 | Acid Sprayer: condition damage as a share of maximum body over time, heal block is the headline; it must not be the best swarm gun (checked per coin against Laser and Tesla). Reagent pale yellow-white. [§3.4] | Flat 9 dps × 6 s per shot beat every stream gun; green is the aliens' colour code. |
| D5 | Regrowth readability: on the health bar (regrowing segment and glow), in the wave preview chip, and one Voss line ("what leaves your kill zone wounded arrives at the next one whole"). [§3.3] | Wounds knitting on a small body under a fixed camera will not be seen. |
| D6 | Gravemaw: surfacing rocks and cracks visible from wave 1, an exposed weak-point window after each surfacing (hitting it shortens or cancels the next burrow), a cameo at wave 10, the rig's fall costs no base health; the last burrow may surface past the gates onto the second line, with a long, clear telegraph. [§3.8] | A scripted breach the player cannot influence is a loss, not a fight; bosses are big, slow, glowing and announced. |
| D7 | At most two "nest opens behind the gates" across the 14 levels; the rest are varied surprises (route opening, span collapsing, weather/visibility, boss cameo, flyers from a new direction, terrain change, supply). [§1.5, §2] | Nine of the same surprise is a tax paid with the second line. |
| D8 | Psycho: at most two bosses per level. Gun wear stacking from level 14 is kept in check. [§1.2] | Shard Ridge lesson (two bosses); Remco: air should not wreck too much. |
| D9 | Drones run on an in-level energy currency (round 88t: energy over time plus a per-wave bonus, drones cost energy only, no free starting drone); energy is in the economy section. Field Repair is an instant, on-demand burst repair on gates and guns near Spencer, distinct from the slow automatic repair drone. [§1.3, §3.7] | The spec had no drones at all, and the level-15 reward would duplicate the repair drone. |
| D10 | R.A.T. travels with the creatures toward the base, per the script; fast enough to catch leakers. [§3.6] | At 0.9–1.1 it catches nothing; a mobile second line is what sets it apart from the Lava Ball. |
| D11 | Landing Site: a lighter relayout (three gates, small second line) is proposed to Remco; it does not block S5 and is a separate optional round. [§4, §5] | He said "leave it" once; ask again after he has played Hard there. |

## Architecture (all four blockers accepted)

| # | Decision | Why |
| --- | --- | --- |
| D12 | `Flip` is not a mirror: prove it in the engine-free `dotnet` balance/layout model on Shard Ridge first; build level 8 before level 7. [§3.9, round A] | `LayoutChecks` tests the east edge, air routes use west corners, wide roads are chiral. |
| D13 | Research budget raised for the Acid Sprayer's upgrades; `Round66Tests`' rule, research per level and `ExpectedUpgradeBonus` updated together. **Number set by the spec: 844 = 7 × 96 + 172**, in Pre-A. [§1.2] | Levels 7–15 must not be balanced on a budget that jumps in round F. |
| D14 | Round F split into F (runtime) and F2 (ledger, `StreamDuel`, probe level, bot rule, regrowth calibration). Field Repair moves to round D. [§4] | F held four systems and a balance pass; the regrowth calibration had no round. |
| D15 | `DifficultyScale` frozen; no re-centre in round L; per-level scalars. A Pre-A housekeeping round: calibration restamp, the stale grace-gate test, the plan-search tower-type cap (needed by level 9), obsolete files deleted. [§1.2, §4] | A re-centre at the end moves all 20 levels and every pin; a known-red test teaches everyone to ignore red. |
| D16 | The arch critic's should-fixes: `IConditionable` side interface; one `Health.HealFactor`; ticks in `Cadence` pulses with `splash: false`; one pure static condition rule for Enemy, Ledger and StreamDuel; `InputHash` adds new fields only when non-zero; the boss model accounts for the heal block on CrystalWarlord and AcidEmpress; Wide Slash through `TargetRegistry.FindBest(..., except, count)`; Field Repair as `_upgradedBy` on Gate Repair; `PathObjectLook.GroundDrone` reused; slow, condition and regrowth in one pure class out of `Enemy.cs`; `ExpectedGatesBypassed` derived from the layout; the surface cue raised on the brain; `LevelSpecs.Crystal.cs` split into partials per block; `LongGunReach` for replays of levels 1–12; no `_travel` field on the R.A.T.; the Tesla's display name is "Tesla". [§3] | House style (side interfaces, pure rules shared by model and game), fewer collision files, no surface nobody uses. |

## Choices the spec made inside those decisions (curator may overrule)

- Wave counts: 15, 17, 16, 20, 14, 16, 15, 18, 17, 18, 16, 17, 20, 18 (level 6 has 18).
- Bosses: final wave on every difficulty, one more on Hard and Psycho; so Medium and Easy have one. Level 20: Gravemaw at 18, CrystalWarlord at 11 on Hard and Psycho.
- "Nest behind the gates": levels 7 and 14. Other surprises per level in §2; they need two small mechanisms, `LevelEvent` (lightning, whiteout, supply drop, quake, cameo) and `RouteSchedule` (17 opens, 19 closes).
- Flipped maps: 7, 12, 19 (16 is the centre base).
- One-road maps: 2 + 2 on 7, 9, 13, 15, 18; 17 has 2 + 1 plus the late road's 2.
- Sprayer first numbers: 4 % of maximum body per second for 6 s, capped at 30 dps (`ConditionCap`, new: without it a boss melts).
- R.A.T. speed 2.0, paces the foremost creature within 2.5, parks at the base ring for 20 s.
- Gun wear rule: one wear source leans per wave; a raid alone never wrecks a gun; Psycho wear on 14–19 under Shard Ridge's ~1640 per skilled run.
- Gravemaw: window 2.5 s, 4 % of its health in the window breaks it; last telegraph 6 s; a broken window keeps the last burrow inside the zone.

## Flags: decisions that do not match the code as found (not resolved here)

1. **D3 "bypasses plate" against `DamageType.Piercing`.** The Railgun already has its own type, defined as "works on plates better than on the body" (armour factor 1.5, air 0.5; `ProjectGenerator.Damage.cs:60`, `DamageType.cs`). A bypass is a different mechanism, not a number: a new `DamageTypeRule` flag, a change in `Hits.Deal` and in the armour arithmetic of ledger and `StreamDuel`, and COMBAT_RULES §4 rewritten. The spec takes the bypass; say so if "x1.5 raised" was meant.
2. **D3 "out-ranges the Stinger".** `Stinger.asset` has `_attackRange` 2.6 (v1 and the critic say 4). Every ground gun (4–4.3) already out-ranges it, so the Railgun's 6 gives nothing extra. The spec proposes 4.5 for the Stinger; that is a change to an existing creature the decision does not name.
3. **D9 energy.** No energy currency exists in the project (it is on the 88t stage, which this revision may not read). §1.3 is written from the brief; field names and first values must come from 88t's handover. Also: CLAUDE.md says drones are bought with a "power currency" and the memory says "with money in the level"; the project's `PowerCurrency` is the permanent currency for drone upgrades. Three names for two things: `GAME_DESIGN.md` needs one line when 88t lands.
4. **D1 shapes against `ForwardDefenceSpec`.** It has exactly two roads, an east base, and nothing that opens a road during play. Islands, series gates, three fronts, a centre base and a late road are five generator extensions plus one runtime mechanism (`RouteSchedule`); v1's plan had one (`Flip`). The spec spreads them over rounds A, C, D, G, H and names a fallback per shape.
5. **D7 surprises** such as a collapsing span or lightning are new runtime (`RouteSchedule`, `LevelEvent`), not wave-script data. Lightning assumes the tower "silence" of the boss powers can be reached from outside `BurrowPower`: not verified.
6. **D13.** `Round66Tests` holds through its rule if the sprayer's three upgrades are tagged continent 0, but the upgrades must then exist in Pre-A, eleven rounds before the tower; they need a "shown once the tower is owned" rule in the upgrade screen (not verified to exist). And the higher budget pays levels 1–6 one research point more (6 → 7 on Easy): played levels change payout, though taken rewards are not re-paid.
7. **D8 against D6/level 20.** v1's finale had four bosses on Psycho (Gravemaw, CrystalWarlord, RollerKing, BroodMother) and CrystalWarlord beside Gravemaw on every difficulty. Under "at most two" the Warlord is Hard/Psycho only; `FinaleModel` and `BOSSES.md` may assume it on Medium: check.
8. **D16 "heal block switches off boss regrowth" and D3 together**: from level 13 the Railgun ignores CrystalWarlord's plate and from 16 the sprayer stops its regrowth, so its signature mechanic is void twice over on levels 16–20, where it is the second boss four times. The spec keeps both and gives the model a row plus a per-boss `ConditionHealFactor`; a design call may be wanted.
9. **`HumanRampPerLevel`**: `BalanceRules.HumanSurplusAt(difficulty, continentIndex)` multiplies the "per level" ramp by a parameter named for the continent. Which the callers pass was not traced; Pre-A item.
10. **Stale grace gate**: D15 says "fix"; the arch critic allows `[Ignore]` with a reason. The spec leaves the choice to the curator.

## Obsolete files for Pre-A (from the r88o–r88s handovers; delete only after the curator's yes)

- `Assets/_Project/Scripts/Enemies/BoltBurst.cs` and its `.meta` (r88r, r88s). Present.
- `Tools/PlayTest/r88o_brace_stills.sh` (superseded by `r88p_strike_stills.sh`; `r88o_brace.cs` is still used). Present.
- `Tools/PlayTest/pressure_r88o_tr*` (2 files; superseded trace batches).
- `Tools/PlayTest/pressure_r88s_tr1*`, `_ls230*`, `_r1*` to `_r5*`, `_base2*`, `_ladder12*` (18 files; superseded by `_base`, `_final`, `_final2`).
- `Tools/PlayTest/Plans/Level_C1_0x_*` files the stage no longer has: the handovers give no names, only "compare the two `Plans` folders" (167 files in the project's folder). Whoever runs Pre-A makes that diff against the stage; three such deletions are already in the working tree (`Level_C1_03_0_strategy6`, `_1_strategy4`, `_3_strategy6`).
- Already deleted in the working tree, uncommitted: `Levels/AirRaidWarning.cs`, `UI/AirRaidAlertView.cs` (+ `.meta`).

## Curator rulings on the v2 flags (2026-11-27)

- **D3 bypass:** the bypass was meant. Build it as a new rule in `Hits.Deal` and the armour arithmetic, not by raising the Piercing ×1.5.
- **D3 Stinger range:** do NOT change the Stinger. Every ground gun already out-ranges it, which is enough. Drop the 4.5.
- **D9 energy names:**
  - The in-level drone currency is "Energy" (code `DroneEnergy`).
  - The permanent meta currency stays "Power" (`PowerCurrency`).
  - Fill §1.3 with the real fields and values after round 88t lands. The stale CLAUDE.md wording is left for Remco.
- **D1 shapes:** accept the five generator extensions and the one runtime mechanism. Each shape's round may fall back to the named fallback if the extension costs more than the round can carry. Report it if it does.
- **D7 surprises:** verify the tower silence outside `BurrowPower` in the round that needs it. If it can't be reached cheaply, use the named alternative surprise.
- **D13 budget:** Pre-A verifies that the upgrade screen hides upgrades of towers the player doesn't own. If it doesn't, Pre-A adds that.
  - The roughly +1 research point on levels 1–6 is accepted.
- **D8 finale:** Crystal Warlord is on Hard and Psycho only. Update `FinaleModel`, and BOSSES.md text into the round's doc file.
- **D3+D16 Warlord regrowth voided twice:** intended. From level 13 the Warlord becomes the place where Railgun and sprayer pay off. Keep its plate and the health it is measured at, and re-measure it in the finale probe.
- **HumanSurplusAt `continentIndex`:** Pre-A traces the callers and fixes the name or the call.
- **D15 grace gate:** fix it if under about an hour. Otherwise `[Ignore]` it with a dated reason and a backlog line.
- **Obsolete plans:** Pre-A diffs the project and stage Plans folders and deletes the stale ones. The project write happens only via stage copy-back.

## Curator rulings after C2 (2026-11-27)
- Wave counts raised to 24-60 per Remco ("16 is altijd zo kort", "waves up to 60 is fine!"); see spec §1.2.
- `WaveScriptSpec.WalkerShare` (per level, per difficulty) accepted: it is a level lever, not the shared scale, so the `DifficultyScale` freeze holds.
- `EarlyBossShare` above 1 accepted as a per-level lever (cap 2.0); a boss is the cool way to make Hard harder.
- Long levels pay more in total; raising the level scalar / WalkerShare per level is the expected lever. No general length rule unless three levels show the same correction.
- Tesla on Sparkfield for the plain bot: no new bot version; humans will find it.
- Order: C3 balances 9-10 (long); C4 lengthens 7-8 (24/28) and rebalances; then row D.
- After C3 (2026-11-27): Thousand Steps Hard set on the plain bot (walkers 2.3) accepted; Sparkfield Hard cliff accepted for now (smooth later with a gun raid, not health); TS pins 370/880 kept. Scalar vs length: x1.9 / x1.7 for x1.6 / x1.8 waves; C4 is the third data point for a general rule.
- After C4 (2026-11-27 night): bots must play with the roster a first-time player owns at that level (towers unlocked by earlier levels + the level's own list), never a tower the level itself rewards; general fix, re-verify 7-10. Sparkfield Hard crowd 0.7 stays (Remco found it too hard; whole for the bot is fine). Whistling Narrows Medium cliff accepted. Hard walkers below Medium's (Prism 0.85) accepted: Hard bites via gates, bosses, raids. Length rule: first guess scalar = old x (new waves / old waves), then the ladder. HUD "BOSS" shown while any boss lives is misleading: show it only on boss waves / name the living boss.
- Dialogue proposals (2026-11-28): `S5_dialogue_proposals.md`. Stinger scan uses the fallback line (sting range unchanged, D3 ruling). `Dlg_L20_Boss` dropped (Intro_Gravemaw already plays). Wave preview: prefer growing the preview over dropping creature kinds. Five story questions wait for Remco (Burrowers name, Tesla as alien tech, garrison vs own blade drill, ORA's after-line, lava lore).
- Mechanics draft (2026-11-28, `TowerDefenseWorkers\mechanics_draft`): Railgun slug 40/66/66 accepted (passes all three duels; check the third moment in Unity). R.A.T. ram 10 accepted. RoleMatrix roller formula (sum vs difference of speeds) fixed in round H with a dated test line, not now. Gravemaw first values (BreakSteps 4, cancel 0.6/0.5/0.35/0.25) accepted as first values. `Game.Combat` -> `Game.Balance` asmdef reference accepted (one home for ConditionRule).
- Mechanics review fixes (2026-11-28): Field Repair keeps thawing the one guarded gate (same as the Gate Repair it replaces); guns in reach heal only. R.A.T. escort 20 s first value; driving on to park after the leader dies accepted. Ledger mean-overkill gap on Railgun left (shared rule, calibration of 1-10). Level-runtime review: centre base = both spirals merge into one approach before the base; one PreviewWave gate for HUD, routes and bots.
- D6 update (2026-11-28): the Gravemaw cameo is on wave 33 of level 20's 60 waves (level spec), not wave 10. Skilled bot's AirReserve/SplashReserve may keep reading the whole ledger under a whiteout (knowing the level, not the preview).
- After C5 (2026-11-28): reward owned from the next level on every difficulty (Progression.OwnsRewardOf); Hard/Psycho own-level research/perk left as 22f. Dev open-all-levels must also treat earlier levels' weapon rewards as owned in-level (not saved) - do in the merge round. Prism Causeway Hard whole for the sensible bot accepted for now.
- Follow-up draft (2026-11-28, `TowerDefenseWorkers\followup_draft`): heal factor on both BossDefinition and EnemyDefinition accepted. Sprayer condition 4 % -> 5.5 % a second (cap unchanged) so "three Lichenhides" reaches ~1.5 over the Gun Turret; re-check "sprayer not the best swarm gun" (own-gun pairs) in Unity. Heal block ending with the film accepted. Gravemaw keeps its tower throw when surfacing at a known spot (spec). Fix the stale `Tools/LayoutLab/EngineStubs.cs` (BossCameo) in the next Unity round.
- Design critique 11-20 (2026-11-28, `TowerDefenseWorkers\critic_11_20\CRITIQUE.md`): top 10 accepted and handed to the specs-v2 agent (distinct 19/20, real no-build ground, Hollow Strata front rotation, no Sparkfield-21 stacks on Hard and Hard WalkerShare 1.0, acts in long levels, real surprises, Ember Shelf relief + warning, Basalt Gate procession/spacing, Gravemaw spots before the gates). Questions for Remco: restart point (checkpoint) on 50-60-wave levels; energy has nothing to buy after ~wave 12 (sink?); should levels 10-11 hand out a reward.
- Specs v2 (2026-11-28, `TowerDefenseWorkers\specs_v2_11_20`): accepted. Authored groups (Basalt Gate's Bulwark procession, 13's plug) take at most ~60 % of their wave's budget; the rest walks as escort (do in the import round). Basalt Gate gate spacing 9/9/12/22 accepted. Gravemaw spots strict reading accepted. Psycho walker shares stay at draft values until measured. Level 19 keeps 12's skeleton for now (acts, roster and bosses differ).
- After M3 (2026-11-28): Sprayer: step prices 50/70 (was 70/90), "Stronger reagent" 12 %/s, film cap grows with tower level (30 / 75 / 150) and the permanent damage upgrade multiplies the film rate too; re-check the Regrowing row at all three moments (target >= 1.15), own-gun duels < 0.6 and the Boss row. Level 8 causeway: water against the road on the crossings (view only, build cells and fingerprint unchanged) with span pieces along the whole crossing. Gravemaw weak point needs its view (pulse glow + a marker ring in the boss colour) when 20 is imported.

## 2026-11-28 Remco's answers (story + open points)
- "Burrowers" introduced in level 14: YES (the two appended lab lines stay).
- Tesla = StolenAlienTech (runs on planet crystal); Acid Sprayer = HomePlanetIntel (Voss mixes it).
- Wide Slash credit: "Spencer's own blade drill" (no garrison).
- Keep ORA's "Not zero." after Gravemaw.
- Lava lore: NO explanation line (drop "It's the weight" idea).
- No mid-level restart point on the 50-60 wave levels.
- Drone energy surplus: nothing for now; later maybe superweapons as the sink.
- Levels 10 and 11 keep no weapon reward.
- Levels 1-6 recolour (own palette + road per level, view only): YES, after levels 18-20.
