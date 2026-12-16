using System.Collections.Generic;
using System.Text;
using Game.Core;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Generator part for the combat rules (round 67; the armour rule of round 64 is its first column). One table for
    /// every damage source: a weapon is listed once with what its damage is made of, the rules asset
    /// (<see cref="CombatRules"/>) says what each damage type is worth against armour, in the air and on a creature
    /// family (round 87), and the few weapons that differ from their type are named exceptions with a reason. No weapon carries a hand-typed factor, so a new
    /// weapon cannot forget one (the attack drone's shots ignored armour until round 64; the base turret, the hero's
    /// blaster and the attack drone hit flyers in full until round 67 while the Gun Turret, the same bullets, did not).
    /// </summary>
    public static partial class ProjectGenerator
    {
        /// <summary>Asset path under the data root, without the extension, to the weapon's damage type.</summary>
        public static readonly IReadOnlyDictionary<string, DamageType> WeaponDamageTypes = new Dictionary<string, DamageType>
        {
            { "Towers/PulseRifle", DamageType.Bullet },
            { "Towers/BaseTurret", DamageType.Bullet },
            { "Towers/Blockade", DamageType.Bullet },
            { "Towers/Cannon", DamageType.Explosive },
            { "Towers/Artillery", DamageType.Explosive },
            // The Flak's shells burst (its type), but against armour it is a named exception: see CombatExceptions.
            { "Towers/Rocket", DamageType.Explosive },
            { "Towers/Laser", DamageType.Beam },
            { "Towers/Cryo", DamageType.Beam },
            { "Towers/CryoBeam", DamageType.Beam },
            { "Towers/Tesla", DamageType.Arc },
            { "Towers/StormRifle", DamageType.Arc },
            { "Towers/Railgun", DamageType.Piercing },
            { "Towers/AcidSprayer", DamageType.Acid },
            // C3-F3: a merged gun keeps the damage of the parent whose shot it fires.
            { "Towers/Shatter", DamageType.Piercing },
            { "Towers/ArcLaser", DamageType.Beam },
            // C3-B1: the Corrosive Blast's shell is a burst of reagent, not of shrapnel: ice and a huddle do not stop it.
            { "Towers/CorrosiveBlast", DamageType.Acid },
            // C3-F5: the Storm Flak's shell does not burst, it carries the coil's charge up (see CombatExceptions for the air).
            { "Towers/StormFlak", DamageType.Arc },
            { "Hero/Weapon_Blaster", DamageType.Bullet },
            { "Hero/Weapon_EnergySword", DamageType.Blade },
            { "Hero/Abilities/Ability_Shockwave", DamageType.Explosive },
            { "Hero/Abilities/Ability_ChargedSlash", DamageType.Blade },
            { "Drones/AttackDrone", DamageType.Bullet },
            { "PathObjects/Mine", DamageType.Explosive },
            { "PathObjects/ExplosiveBarrel", DamageType.Explosive },
            { "PathObjects/LavaBall", DamageType.Burn },
            { "PathObjects/GroundDrone", DamageType.Ram },
        };

        // The rule table: damage type against the two traits a factor exists for. Armour (round 64, Remco: "reduced damage
        // from non-exploding things"; light fire 0.2 and the middle 0.5 are his numbers of 2026-11-09, the blade's 0.5 his
        // of 2026-11-15): a pool in front of the body that a weapon works on at this share. Air (round 61, "air needs the
        // sky gun"): the share that lands on a creature only the sky can be aimed at. Zero in the air column means the
        // damage never reaches the sky; no weapon of that type may aim up.
        private static readonly DamageRule[] DamageRules =
        {
            Blast(DamageType.Explosive, 1f, 1f, "A blast strips armour point for point and bursts among flyers. (A shell still cannot be aimed up: that is the Cannon's targets, not its damage.)"),
            Rule(DamageType.Bullet, 0.2f, 0.2f, "Light fire only chips armour, and a gun not made for the sky lands a fifth up there: enough to finish a straggler, never an air defence."),
            // Round 87 (Remco: the Laser is "weak against armour and against single big targets/bosses"): a tenth, half the bullet's share.
            Rule(DamageType.Beam, 0.1f, 0.2f, "A beam glances off plates, and a pulse this small barely marks them; it spreads out over the distance to a flyer."),
            Rule(DamageType.Blade, 0.5f, 0f, "A blade cuts armour at half. It never reaches the sky."),
            Rule(DamageType.Arc, 0.2f, 0.4f, "Lightning runs over plates instead of through them, like the other light fire, and thins out on its way up."),
            Rule(DamageType.Burn, 0.5f, 0f, "Fire heats armour at half. It burns on the ground."),
            Rule(DamageType.Ram, 0.5f, 0f, "A ram dents armour at half. It drives on the ground."),
            // S5 3.4: the sprayer's reagent and its film. The film is a share of the body, so its armour share only says how it fares while plates stand.
            Rule(DamageType.Acid, 0.5f, 0f, "Reagent eats plates at half and clings to what walks. It never reaches the sky."),
            // S5 decision D3: the slug does not strip plate better, it ignores it. The armour share is not read for a bypass.
            Bypass(DamageType.Piercing, 0.5f, "A slug goes through the plates: it lands on the body and leaves the armour for the Cannon to strip. One slow shot is a poor way to hunt flyers."),
        };

        // Duels between two towers of one role (S5 decision D3, the paper gate before level 13): the Railgun must be the
        // answer to heavy plate that walks loose, the Cannon to plate that bunches. Both are anti-armour guns, so the
        // per-trait reference fights cannot tell them apart.
        private static readonly RoleDuel[] RoleDuels =
        {
            new RoleDuel
            {
                Winner = "Railgun", Loser = "Cannon", Enemy = "Bulwark", Count = 3, Spacing = 2.5f, Moving = true, Margin = 1.3f,
                Reason = "Bulwarks a blast apart: a shell strips one plate at a time, a slug needs none of it.",
            },
            new RoleDuel
            {
                Winner = "Cannon", Loser = "Railgun", Enemy = "Bulwark", Count = 4, Spacing = 0.5f, Moving = false, Margin = 1f,
                Reason = "Four Bulwarks bunched at a gate: one blast strips several plates, a slug still kills one body at a time.",
            },
            new RoleDuel
            {
                Winner = "Cannon", Loser = "Railgun", Enemy = "Cragback", Count = 2, Spacing = 0.6f, Moving = false, Margin = 1f,
                Reason = "Two Cragbacks at a gate, the plate of levels 1 to 12: a slug that kills a light plated body outright must not make the Railgun the gun of every replay.",
            },
            // S5 decision D4: the Acid Sprayer must not be the best swarm gun. Held against the gun made for each
            // crowd on that crowd's own reference fight: the sprayer clears at most 0.6 of what they clear per coin.
            new RoleDuel
            {
                Winner = "Laser", Loser = "AcidSprayer", Enemy = "Skitter", Count = 12, Spacing = 1.5f, Moving = true, Margin = SprayerCrowdMargin,
                Reason = "A dozen Skitters: a film of a share of eleven points is nothing; the sprayer is no swarm gun.",
            },
            new RoleDuel
            {
                Winner = "Tesla", Loser = "AcidSprayer", Enemy = "Oozer", Count = 5, Spacing = 0.5f, Moving = false, Margin = SprayerCrowdMargin,
                Reason = "Five Oozers at a gate: the chain takes the queue at once, the sprayer marks them one by one.",
            },
        };

        // "By a clear margin (0.6)" (S5 3.4): the crowd's own gun clears 1 / 0.6 times what the sprayer clears.
        private const float SprayerCrowdMargin = 1f / 0.6f;

        /// <summary>The Regrowing row's margin at every moment (curator, 2026-11-28 after M3); level 1 is held higher by RoundM4Tests.</summary>
        public const float RegrowingMargin = 1.15f;

        // The family table (round 87, Remco: "a bonus against certain enemies, e.g. energy enemies"): what a damage type is
        // worth on what a creature is made of. Only the pairs that differ from one are listed; the factor multiplies the
        // hit before the armour and air shares, for every weapon of the type (the Cryo and the Cryo Beam are beams too, and
        // that is meant: the rule is the beam's, not the Laser's). A new pairing is a line here and nothing else.
        private static readonly FamilyRule[] FamilyRules =
        {
            new FamilyRule
            {
                Type = DamageType.Beam, Family = CreatureFamily.Energy, Factor = 1.5f,
                Reason = "A beam feeds straight into an energy body and overloads it.",
            },
            // S5 round B (spec 3.1): the Tesla arrives at level 9 and chains through anything bunched; an energy body
            // swallows half of an arc, so the Wisp stays the Laser's.
            new FamilyRule
            {
                Type = DamageType.Arc, Family = CreatureFamily.Energy, Factor = 0.5f,
                Reason = "An energy body soaks up half of an arc: charge into charge.",
            },
            // C2-F2 (PLAN_C2, "Fire resists the Lava Ball"): resisted, never immune (Remco's rule of 2026-11-04).
            new FamilyRule
            {
                Type = DamageType.Burn, Family = CreatureFamily.Fire, Factor = FireBurnFactor,
                Reason = "A body that lives in fire is barely warmed by more of it: a burn lands at half.",
            },
            // Ruling 276, measured in batch C3-L1: at half (the first value) a row of Cannons alone still won every level of it.
            new FamilyRule
            {
                Type = DamageType.Explosive, Family = CreatureFamily.Ice, Factor = IceBlastFactor,
                Reason = "Frozen tissue cracks and takes the blast with it: a quarter of it reaches the body.",
            },
        };

        /// <summary>C2-F2: what a burn is worth on a fire body, and how much harder the cold guns' slow bites it (0.7: seven tenths of the speed the slow would leave).</summary>
        public const float FireBurnFactor = 0.5f;
        public const float FireChillFactor = 0.7f;

        /// <summary>What a blast is worth on an ice body (Northern Crown).</summary>
        public const float IceBlastFactor = 0.25f;

        // The chill table (C2-F2, "Cryo bites fire", Voss: "Fight fire with cold"): the named weapons whose slow works
        // on a family at another strength. The factor multiplies the speed the slow leaves, so under one it bites
        // harder; the creature's own floor (Afflictions) still holds. Named weapons only: a Chrono Field is time, not cold.
        private static readonly ChillRule[] ChillRules =
        {
            new ChillRule
            {
                Weapon = "Cryo", Family = CreatureFamily.Fire, Factor = FireChillFactor,
                Reason = "Cold bites a fire body: the Cryo's slow leaves it seven tenths of the speed it leaves anything else.",
            },
            new ChillRule
            {
                Weapon = "CryoBeam", Family = CreatureFamily.Fire, Factor = FireChillFactor,
                Reason = "The Cryo Beam is the same cold in a beam.",
            },
        };

        /// <summary>
        /// The creatures that are made of something the family table has a row for, by asset name; every other creature is
        /// <see cref="CreatureFamily.None"/>. Listed only where a creature's own description says so: the Wisp is a ball of
        /// energy and the Core Wisp a core of it.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, CreatureFamily> CreatureFamilies = new Dictionary<string, CreatureFamily>
        {
            { "Wisp", CreatureFamily.Energy },
            { "CoreWisp", CreatureFamily.Energy },
            // C2-F2: the fire walker and its level boss. The older fire creatures (Fire Larva, Emberbat) are not listed
            // here: their data is not this round's to change.
            { "Slagstrider", CreatureFamily.Fire },
            { "Kilnstrider", CreatureFamily.Fire },
            // C2-F9: the queen of the lava. The Lava Ball lands on her at half (a burn barely warms her) and the Cryo's slow
            // bites deeper (QUESTIONS_REMCO 4: resisted, not immune; Cryo slows her).
            { "CinderMatriarch", CreatureFamily.Fire },
            // C3-F2a: the ice creatures of the Northern Crown that walk. The Frostbat and the Frost Warden are not listed: the
            // sky gun's airburst is of the explosive type, and the family must not take the only answer to the bats.
            { "Shardback", CreatureFamily.Ice },
            { ShiverlingId, CreatureFamily.Ice },
            { HoarweaverId, CreatureFamily.Ice },
            { HoarMatronId, CreatureFamily.Ice },
            { FloebreakerId, CreatureFamily.Ice },
            { GlazebackId, CreatureFamily.Ice },
        };

        private static CreatureFamily FamilyOf(string creature) =>
            CreatureFamilies.TryGetValue(creature, out CreatureFamily family) ? family : CreatureFamily.None;

        // The named exceptions: the only weapons that differ from their damage type, each with its reason.
        private static readonly CombatException[] CombatExceptions =
        {
            new CombatException
            {
                Weapon = "Rocket", Trait = EnemyTraits.Armoured, Factor = 0.5f,
                Reason = "The Flak's airburst is fragments, not a shell: it is the air specialist and no anti-armour gun (Remco 2026-11-15). No armoured flyer exists today.",
            },
            new CombatException
            {
                Weapon = "StormFlak", Trait = EnemyTraits.Airborne, Factor = 1f,
                Reason = "Lightning thins out on its way up, but the Storm Flak's charge rides a shell and is let go at the flyer: a sky gun lands in full (C3-F5). On armour it stays an arc, a fifth.",
            },
        };

        // The reference fight per creature trait and the margin the towers made for it must keep per coin over every other
        // source (the role tests play these; Docs/COMBAT_RULES.md shows the matrix). Air and armour are Remco's "at least
        // twice"; the size traits are held by mechanics (hit size, blast cap, unguided shells), so their margins are what
        // those mechanics give today with a little room.
        private static readonly RoleScenario[] RoleScenarios =
        {
            Scenario(EnemyTraits.Swarm, "Skitter", 12, 1.5f, true, 1.15f, "A stream of a dozen Skitters, a blast apart: every hit bigger than one of them is wasted, so light fire wins."),
            Scenario(EnemyTraits.Mob, "Oozer", 5, 0.5f, false, 1.25f, "Five Oozers queued at a gate: a level 1 blast takes two of them, an upgraded one more."),
            Scenario(EnemyTraits.Tough, "ShardCrawler", 1, 1f, false, 1.15f, "One Shard Crawler: a big soft body asks for light fire held on one target."),
            Scenario(EnemyTraits.Armoured, "Cragback", 2, 0.6f, false, 2f, "Two Cragbacks at a gate: light fire chips the plates, shells and slugs break them."),
            Scenario(EnemyTraits.Airborne, "Skyray", 4, 0.8f, true, 2f, "A wing of four Skyrays: only the sky guns land in full."),
            Scenario(EnemyTraits.Fast, "Roller", 1, 1f, true, 1.15f, "One Roller at speed: an unguided shell lands where it was."),
            // S5 round B, the Tesla's own fight (level 9): a pack that is bunched and running. A blast would take it at a
            // gate, but an unguided shell lands where the pack was; a chain jumps through it wherever it runs.
            Scenario(BunchedRunners, "Prowler", 6, 0.5f, true, 1.15f, "Six Prowlers bunched and running: a shell lands behind the pack, a chain runs through it."),
            // S5 3.3 and 3.4, the sprayer's own fight (level 16). The curator's ruling of 2026-11-28 (round M3): the film
            // at 5.5 % a second (8 % from "Stronger reagent") so the sprayer wins this by about 1.5 over the Gun Turret
            // at level 1; measured 1.499 (RoundM4Tests holds level 1 at 1.45). S5 M4, the ruling after M3: steps of 50
            // and 70 coins, 12 % from "Stronger reagent", a ceiling that grows with the tower's level (30 / 75 / 150)
            // and the permanent damage upgrade on the film's rate; the row's target is 1.15 at all three moments
            // (measured 1.499 / 1.159 / 1.167 over the Gun Turret).
            Scenario(EnemyTraits.Regrowing, "Lichenhide", 3, 2f, true, RegrowingMargin, "Three Lichenhides two cells apart: the film eats a share of each big body at once and nothing knits back under it."),
        };

        /// <summary>The traits of the Tesla's reference fight: a group a blast would take, at a runner's speed.</summary>
        public const EnemyTraits BunchedRunners = EnemyTraits.Mob | EnemyTraits.Fast;

        private const float SwarmHealthMost = 40f;
        private const float ToughHealthLeast = 250f;
        private const float FastSpeedLeast = 1.3f;

        // Late waves at the top tower level with every permanent upgrade bought: the reference creatures are this much tougher.
        private const float LateHealthScale = 6f;

        // Every reference fight is played at these health scales and averaged (waves run from under one to a few times a creature's book health).
        private static readonly float[] HealthLadder = { 0.75f, 1f, 1.5f, 2.25f };
        private const float HelperHorizonSeconds = 120f;
        private const int FreeHelperCoins = 100;

        // Growth (Remco 2026-11-15): after a creature trait first appears, a defence without its counter tower may hold a few
        // waves and must have lost a few waves after that. The table is Game.Balance.GrowthWindow: the wave scripts read it too.
        private static int[] GraceWaves => Game.Balance.GrowthWindow.GraceWaves;
        private static int[] FallWithinWaves => Game.Balance.GrowthWindow.FallWithinWaves;

        private static DamageRule Rule(DamageType type, float armour, float air, string reason) =>
            new DamageRule { Type = type, Armour = armour, Air = air, Reason = reason };

        // A type whose area hits are blasts: what a huddled pack shelters from (HuddleSpec).
        private static DamageRule Blast(DamageType type, float armour, float air, string reason) =>
            new DamageRule { Type = type, Armour = armour, Air = air, Blast = true, Reason = reason };

        // A type whose hits go through an armour pool onto the body; its armour share is written as one and never read.
        private static DamageRule Bypass(DamageType type, float air, string reason) =>
            new DamageRule { Type = type, Armour = 1f, BypassesArmour = true, Air = air, Reason = reason };

        private static RoleScenario Scenario(EnemyTraits trait, string enemy, int count, float spacing, bool moving, float margin, string reason) =>
            new RoleScenario { Trait = trait, Enemy = enemy, Count = count, Spacing = spacing, Moving = moving, Margin = margin, Reason = reason };

        /// <summary>Writes the rules asset from the tables above; safe to run again.</summary>
        public static CombatRules CreateCombatRules()
        {
            EnsureFolder($"{DataRoot}/Balance");
            var rules = LoadOrCreate<CombatRules>(CombatRules.AssetPath);
            var so = new SerializedObject(rules);
            SerializedProperty damage = so.FindProperty("_damage");
            damage.arraySize = DamageRules.Length;
            for (int i = 0; i < DamageRules.Length; i++)
            {
                SerializedProperty row = damage.GetArrayElementAtIndex(i);
                row.FindPropertyRelative("Type").enumValueIndex = (int)DamageRules[i].Type;
                row.FindPropertyRelative("Armour").floatValue = DamageRules[i].Armour;
                row.FindPropertyRelative("BypassesArmour").boolValue = DamageRules[i].BypassesArmour;
                row.FindPropertyRelative("Air").floatValue = DamageRules[i].Air;
                row.FindPropertyRelative("Blast").boolValue = DamageRules[i].Blast;
                row.FindPropertyRelative("Reason").stringValue = DamageRules[i].Reason;
            }

            SerializedProperty families = so.FindProperty("_families");
            families.arraySize = FamilyRules.Length;
            for (int i = 0; i < FamilyRules.Length; i++)
            {
                SerializedProperty row = families.GetArrayElementAtIndex(i);
                row.FindPropertyRelative("Type").enumValueIndex = (int)FamilyRules[i].Type;
                row.FindPropertyRelative("Family").enumValueIndex = (int)FamilyRules[i].Family;
                row.FindPropertyRelative("Factor").floatValue = FamilyRules[i].Factor;
                row.FindPropertyRelative("Reason").stringValue = FamilyRules[i].Reason;
            }

            SerializedProperty chill = so.FindProperty("_chill");
            chill.arraySize = ChillRules.Length;
            for (int i = 0; i < ChillRules.Length; i++)
            {
                SerializedProperty row = chill.GetArrayElementAtIndex(i);
                row.FindPropertyRelative("Weapon").stringValue = ChillRules[i].Weapon;
                row.FindPropertyRelative("Family").enumValueIndex = (int)ChillRules[i].Family;
                row.FindPropertyRelative("Factor").floatValue = ChillRules[i].Factor;
                row.FindPropertyRelative("Reason").stringValue = ChillRules[i].Reason;
            }

            SerializedProperty exceptions = so.FindProperty("_exceptions");
            exceptions.arraySize = CombatExceptions.Length;
            for (int i = 0; i < CombatExceptions.Length; i++)
            {
                SerializedProperty row = exceptions.GetArrayElementAtIndex(i);
                row.FindPropertyRelative("Weapon").stringValue = CombatExceptions[i].Weapon;
                row.FindPropertyRelative("Trait").intValue = (int)CombatExceptions[i].Trait;
                row.FindPropertyRelative("Factor").floatValue = CombatExceptions[i].Factor;
                row.FindPropertyRelative("Reason").stringValue = CombatExceptions[i].Reason;
            }

            SerializedProperty scenarios = so.FindProperty("_scenarios");
            scenarios.arraySize = RoleScenarios.Length;
            for (int i = 0; i < RoleScenarios.Length; i++)
            {
                SerializedProperty row = scenarios.GetArrayElementAtIndex(i);
                row.FindPropertyRelative("Trait").intValue = (int)RoleScenarios[i].Trait;
                row.FindPropertyRelative("Enemy").stringValue = RoleScenarios[i].Enemy;
                row.FindPropertyRelative("Count").intValue = RoleScenarios[i].Count;
                row.FindPropertyRelative("Spacing").floatValue = RoleScenarios[i].Spacing;
                row.FindPropertyRelative("Moving").boolValue = RoleScenarios[i].Moving;
                row.FindPropertyRelative("Margin").floatValue = RoleScenarios[i].Margin;
                row.FindPropertyRelative("Reason").stringValue = RoleScenarios[i].Reason;
            }

            SerializedProperty duels = so.FindProperty("_duels");
            duels.arraySize = RoleDuels.Length;
            for (int i = 0; i < RoleDuels.Length; i++)
            {
                SerializedProperty row = duels.GetArrayElementAtIndex(i);
                row.FindPropertyRelative("Winner").stringValue = RoleDuels[i].Winner;
                row.FindPropertyRelative("Loser").stringValue = RoleDuels[i].Loser;
                row.FindPropertyRelative("Enemy").stringValue = RoleDuels[i].Enemy;
                row.FindPropertyRelative("Count").intValue = RoleDuels[i].Count;
                row.FindPropertyRelative("Spacing").floatValue = RoleDuels[i].Spacing;
                row.FindPropertyRelative("Moving").boolValue = RoleDuels[i].Moving;
                row.FindPropertyRelative("Margin").floatValue = RoleDuels[i].Margin;
                row.FindPropertyRelative("Reason").stringValue = RoleDuels[i].Reason;
            }

            so.FindProperty("_swarmHealth").floatValue = SwarmHealthMost;
            so.FindProperty("_toughHealth").floatValue = ToughHealthLeast;
            so.FindProperty("_fastSpeed").floatValue = FastSpeedLeast;
            so.FindProperty("_lateHealthScale").floatValue = LateHealthScale;
            SerializedProperty ladder = so.FindProperty("_healthLadder");
            ladder.arraySize = HealthLadder.Length;
            for (int i = 0; i < HealthLadder.Length; i++)
            {
                ladder.GetArrayElementAtIndex(i).floatValue = HealthLadder[i];
            }

            so.FindProperty("_helperHorizonSeconds").floatValue = HelperHorizonSeconds;
            so.FindProperty("_freeHelperCoins").intValue = FreeHelperCoins;
            WriteInts(so.FindProperty("_graceWaves"), GraceWaves);
            WriteInts(so.FindProperty("_fallWithinWaves"), FallWithinWaves);
            WriteReach(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rules);
            return rules;
        }

        private static void WriteInts(SerializedProperty array, int[] values)
        {
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                array.GetArrayElementAtIndex(i).intValue = values[i];
            }
        }

        /// <summary>
        /// Writes every creature's family from <see cref="CreatureFamilies"/> and nothing else: the targeted step, safe to
        /// run again. Returns the creatures that have one.
        /// </summary>
        public static string ApplyCreatureFamilies()
        {
            var report = new StringBuilder("Families:");
            foreach (string guid in AssetDatabase.FindAssets("t:EnemyDefinition", new[] { $"{DataRoot}/Enemies" }))
            {
                var enemy = AssetDatabase.LoadAssetAtPath<Game.Enemies.EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                CreatureFamily family = FamilyOf(enemy.name);
                var so = new SerializedObject(enemy);
                so.FindProperty("_family").enumValueIndex = (int)family;
                if (so.ApplyModifiedPropertiesWithoutUndo())
                {
                    EditorUtility.SetDirty(enemy);
                }

                if (family != CreatureFamily.None)
                {
                    report.Append($" {enemy.name} {family};");
                }
            }

            return report.Append('\n').ToString();
        }

        /// <summary>Writes a weapon's damage type and hands it the rule table; an asset outside the list is a blast.</summary>
        private static void StampDamage(SerializedObject so, string key)
        {
            DamageType type = WeaponDamageTypes.TryGetValue(key, out DamageType listed) ? listed : DamageType.Explosive;
            so.FindProperty("_damageType").enumValueIndex = (int)type;
            CombatRules rules = AssetDatabase.LoadAssetAtPath<CombatRules>(CombatRules.AssetPath);
            so.FindProperty("_rules").objectReferenceValue = rules != null ? rules : CreateCombatRules();
        }

        /// <summary>
        /// Stamps every weapon asset in the list and nothing else: the targeted step, safe to run again. Returns one line
        /// per weapon with what the rules make of it.
        /// </summary>
        public static string ApplyDamageTypes()
        {
            var report = new StringBuilder();
            CombatRules rules = CreateCombatRules();
            foreach (KeyValuePair<string, DamageType> entry in WeaponDamageTypes)
            {
                var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>($"{DataRoot}/{entry.Key}.asset");
                if (asset == null)
                {
                    report.Append($"MISSING {entry.Key}\n");
                    continue;
                }

                var so = new SerializedObject(asset);
                StampDamage(so, entry.Key);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
                DamageProfile profile = rules.ProfileOf(entry.Value, asset.name);
                report.Append($"{entry.Key}: {entry.Value}, armour {profile.Armour:0.##}, air {profile.Air:0.##}\n");
            }

            return report.ToString();
        }
    }
}
