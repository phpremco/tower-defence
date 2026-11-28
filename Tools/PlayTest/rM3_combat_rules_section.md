<!-- S5 round M3, 2026-11-28. Text for Docs/COMBAT_RULES.md (the agent may not write Docs/); each block says where it
     goes. It is the follow-up draft's section with the curator's sprayer numbers (film 5.5 % a second, 8 % from
     "Stronger reagent") and the figures regenerated from the assets (Tools/PlayTest/r67_role_matrix.txt, rM3_film.cs). -->

## Section 1, the rule table: replace the Piercing row, add the Acid row

| Damage type | On armour | In the air | Weapons | Why |
| --- | --- | --- | --- | --- |
| **Piercing** | **bypasses** | 0.5 | Railgun | A slug goes through the plates: it lands on the body and leaves the armour for the Cannon to strip. One slow shot is a poor way to hunt flyers. |
| **Acid** | 0.5 | cannot reach | Acid Sprayer | A reagent eats armour at half and never reaches the sky. Its work is the film it leaves, not the spray. |

Add under "How the two columns work in play":

- **Bypass (the Railgun, S5 decision D3).** A damage type may carry the flag `BypassesArmour` instead of an armour share.
  Such a hit is sent to the body with the pool untouched: no chip, no armour event, and the creature dies when its body
  is gone, plates standing. It is a rule of its own with one branch in `Health.TakeDamage` (`Hits.ArmourFactorOf`,
  `Health.IgnoreArmour`), not a large number in the column. The paper model reads the same rule (`ArmourMix.Bypass`: a
  slug pays for the body alone and is measured against the body alone for overkill).
- **The Cannon strips plate for everyone, the Railgun ignores it on one target.** Two guns answer armour; which one a
  troop asks for is held by **duels** (`CombatRules._duels`, `RoleChecks.DuelFailures`), not by the per-trait fights:

| Duel | Must be won by | Level 1 | Level 2 | Level 3 |
| --- | --- | --- | --- | --- |
| 3 Bulwarks a blast apart, on the move | Railgun, by 1.3 | 1.88 | 1.68 | 1.75 |
| 4 Bulwarks bunched at a gate | Cannon | 0.94 | 0.84 | 0.88 |
| 2 Cragbacks at a gate | Cannon | 0.70 | 0.74 | 0.86 |

  (Railgun over Cannon, groups cleared per coin, slug 40 / 66 / 66.) If a duel fails, a gun's numbers move, never a level.

## Section 1, "Named exceptions": replace the last sentence

The Railgun is not an exception: piercing is its own damage type, and what sets it apart is a rule of the type (it
bypasses armour), not a factor of the weapon.

## New subsection after "Retarget time": films, the heal block and regrowth (S5 decisions D4, D5, D16)

**The film.** A hit of a tower whose level names a condition (`TowerLevel.ConditionShare / Seconds / Cap`; today only the
Acid Sprayer) leaves a film on what survives it. The film eats a **share of the creature's maximum body every second**,
never more than its ceiling, in whole pulses of half a second (`CombatRules.ConditionPulseSeconds`), each landed as an
aimed hit of the weapon's own damage type and credited to the tower. So it is nothing on a Skitter (0.6 a second),
16.5 a second on a Lichenhide and at most 30 a second on a boss (45 from "Stronger reagent"). Films never stack: the one that does most on this body
wins and the timer starts again. The sprayer aims at the foremost creature that wears none.

**The heal block.** While a film is on a creature, healing is worth `CombatRules.ConditionedHealFactor` on it (0: nothing
heals it). Every heal passes the one door (`Health.HealFactor`): a Lichenhide's regrowth, the Crystal Warlord's and the
Acid Empress's regrowing plates, a continent boss's regeneration under the ground. A boss may name its own factor
(`BossDefinition.ConditionHealFactor` for a continent boss, the same field on `EnemyDefinition` for a level boss; -1
takes the rules' value): the lever for a boss one sprayer would make trivial. **The block lasts as long as the film
does and no longer**: on a long bare road a creature regrows again 6 seconds (10 with the clinging film) after it left
the sprayer's reach.

**Regrowth.** A creature with `EnemyDefinition.RegrowPerSecond` knits that share of its maximum body back every second
once nothing has hit it for `RegrowDelay` (the Lichenhide: 5 % after 1.2 s). Body only, never armour, never above the
maximum, and every hit (a film's pulse too) starts the delay again. Fire held on it faster than its delay never lets it
start; a gun that fires slower pays (a slug every 2.2 s gives a Lichenhide 15 points back per shot; harness: 3
Lichenhides cost the Railgun 77 s instead of 53 s, the Cannon 75 s instead of 58 s, the Gun Turret nothing). It bites
between kill zones: "what leaves your kill zone wounded arrives at the next one whole".

**In the paper model.** `WaveLoad.RegrowFactor`: a regrower's body counts once more for every stretch of its road between
two gates that no zone holds (`BalanceRules.RegrowHeldCells` on either side of a gate), by
`ConditionRule.BodyFactor` and `BalanceRules.RegrowSpreadShare`; a film gun on the level's list takes the film's
seconds off each stretch. `Ledger.Capacity` adds the film's damage to a film gun's capacity
(`ConditionRule.BodiesUnderFilm`). A boss's regrowing plate is armour to strip again, at most one plate over its walk
(`WaveLoad.PlateRegrown`), times its heal factor once the level sells a film gun ("counter owned"); a slug that bypasses
armour never pays for it.

## Section 3, tower roles: add

| Role | Answers | Tower |
| --- | --- | --- |
| **Corrosion** | Regrowing | Acid Sprayer |

The sprayer is **not a crowd gun** (S5 decision D4), held by two duels on the crowds' own reference fights: the Laser
clears a dozen Skitters, and the Tesla five Oozers at a gate, at least 1 / 0.6 times as fast per coin as the sprayer
(from the assets: the sprayer does 0.41 / 0.16 / 0.19 of the Laser on the swarm and 0.48 / 0.22 / 0.24 of the Tesla on the
mob at level 1 / level 3 / level 3 with every permanent upgrade on late waves). Only against the crowd's own gun: at
level 1 the sprayer does 0.66 of the Tesla on the Skitters and 0.89 to 0.97 of the Gun Turret, the Laser and the Cannon on
the Oozers.

## Section 4, the matrix: new column and row (from the assets, level 1; seconds per group per 100 coins)

Reference fight for **Regrowing**: three Lichenhides two cells apart, on the move, margin 1.45.

| Tower | Coins | Swarm | Mob | Tough | Regrowing |
| --- | --- | --- | --- | --- | --- |
| Acid Sprayer | 120 | 16.9 | 22.9 | 16.5 | **24.4** |
| Gun Turret | 50 | **6.5** | 20.3 | **12.2** | 36.6 |
| Laser | 130 | **6.9** | 21.2 | **12.7** | 38.0 |
| Tesla | 140 | 11.2 | **11.0** | 15.8 | 47.4 |
| Cannon | 100 | 9.6 | **22.3** | 22.3 | 93.0 |
| Railgun | 220 | 58.1 | 77.4 | 44.6 | 225.1 |

The Railgun's Armoured figure with the bypass and the accepted slug is 24.5 at level 1 (Cannon 17.0).

**The sprayer wins its fight by 1.499 over the Gun Turret at level 1** (the curator's ruling: about 1.5; the row is held
at 1.45). **Open (curator): it does not hold past level 1.** At level 3 (280 coins, 8 % a second, ceiling 45, film 10 s)
it clears the three Lichenhides at 0.67 of the Gun Turret per coin (40.6 against 27.3), and with every permanent upgrade
on late waves at 0.33 (121.9 against 40.6); the base's turret beats it too. Two causes: the two steps cost 160 coins for
5.5 % -> 8 % and a longer film the standing reference fight cannot see, and the ceiling per body stands still while
late bodies are six times as big and the permanent upgrades lift every other gun (they act on the sprayer's 4-point
spray, not on its film). `CombatRulesTests` lists the three cases as dated known outliers that fail the test once they
hold again. What would hold both later moments at 1.15 (sweep, `rM3_film_sweep.cs`): steps of 120 coins together with
12 % a second and a ceiling of 150 at level 3, or the ceiling scaled by the permanent damage upgrade; the Boss row then
has to be checked against the higher ceiling.

## Section 4, "Helpers": add

**A roller is weighed by the speed it closes at** (the curator's ruling of 2026-11-28). The Lava Ball and the R.A.T. drive
with the creatures towards the base, so a creature on the move is touched for the roller's width over the *difference*
of the two speeds (`RollerRule.ContactSeconds`); the matrix divided by their sum, as if they met head-on. A roller that
is no faster than a group never reaches it. A queue that stands is passed at the roller's own speed, as before.

**Field Repair** (S5 3.7) hurts nothing and is in no matrix: the hero's burst on the gate he guards (0.4 of its full
health, thawing it as the gate repair it replaces does) and on every standing gun and base turret within 3.5 of him
(0.3, health only: it does not thaw a gun or clear overgrowth, and raises no wreck), at once, on a 25 s cooldown, paid
only when something is repaired. In the plan model it is a burst on his gate, apart from the repair drone's busy share
(`FieldRepairRule`); the guns it mends are not in the paper model, which carries no gun wear.
