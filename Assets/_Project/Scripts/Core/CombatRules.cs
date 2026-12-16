using System;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// The combat rules, one table for every damage source in the game (round 67, Remco: "one set of general combat rules
    /// that every damage source follows, with only explicit, named exceptions"). A weapon carries its damage type and
    /// nothing else; what a hit is worth against armour, in the air and on a creature family comes from here
    /// (<see cref="ProfileOf"/>), and a weapon that must differ is listed as an exception with its reason. A creature carries its numbers and nothing else;
    /// its traits come from here as well (<see cref="TraitsOf"/>). The reference fights per trait and their margins are
    /// what the role tests enforce, and the grace windows are what the level balance checks (Docs/COMBAT_RULES.md).
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Combat Rules", fileName = "CombatRules")]
    public sealed class CombatRules : ScriptableObject
    {
        public const string AssetPath = "Assets/_Project/Data/Balance/CombatRules.asset";

        public const int DifficultyCount = 4;

        private static readonly int FamilyCount = Enum.GetValues(typeof(CreatureFamily)).Length;

        [Header("Damage type against trait")]
        [SerializeField] private DamageRule[] _damage = new DamageRule[0];

        [Header("Damage type against creature family (only the pairs that differ from one)")]
        [SerializeField] private FamilyRule[] _families = new FamilyRule[0];

        [Header("Named exceptions (the only place a weapon differs from its type)")]
        [SerializeField] private CombatException[] _exceptions = new CombatException[0];

        [Header("Named chill exceptions (C2): a weapon whose slow bites one creature family harder")]
        [SerializeField] private ChillRule[] _chill = new ChillRule[0];

        [Header("Structures: how far an attack style reaches off the road (only the styles that reach past the body)")]
        [SerializeField] private ReachRule[] _reach = new ReachRule[0];

        [Tooltip("Cells every boss in a level's waves must be able to hurt a tower from: a tower between two roads is never safe from a boss.")]
        [SerializeField] [Min(0f)] private float _bossReach = 4f;

        [Header("Creature traits from their numbers")]
        [Tooltip("Body plus armour at or under this is a swarm creature.")]
        [SerializeField] [Min(1f)] private float _swarmHealth = 40f;

        [Tooltip("Body plus armour at or over this is a tough creature; every boss is tough.")]
        [SerializeField] [Min(1f)] private float _toughHealth = 250f;

        [Tooltip("Average speed at or over this (cells a second) is fast.")]
        [SerializeField] [Min(0.1f)] private float _fastSpeed = 1.3f;

        /// <summary>Seconds between two pulses of a film until an asset says otherwise; a creature built without rules (a test fixture) reads it too.</summary>
        public const float DefaultConditionPulseSeconds = 0.5f;

        /// <summary>What a film's damage is worth on a boss until an asset says otherwise.</summary>
        public const float DefaultBossFilmDamageFactor = 0.4f;

        [Header("Conditions (S5): a film that keeps eating")]
        [Tooltip("What healing is worth on a creature while a film is on it. Zero: nothing heals it, the film's headline. A boss may carry its own (BossDefinition).")]
        [SerializeField] [Range(0f, 1f)] private float _conditionedHealFactor;

        [Tooltip("What a film's damage is worth on a boss (round PT2): its ceiling alone would make one film gun several guns. The heal block is not touched.")]
        [SerializeField] [Range(0f, 1f)] private float _bossFilmDamageFactor = DefaultBossFilmDamageFactor;

        [Tooltip("Seconds between two pulses of a film. A film is counted in whole pulses, so it does the same damage at any frame length.")]
        [SerializeField] [Min(0.05f)] private float _conditionPulseSeconds = DefaultConditionPulseSeconds;

        [Header("Roles: the reference fight per trait")]
        [SerializeField] private RoleScenario[] _scenarios = new RoleScenario[0];

        [Tooltip("Duels between two towers that share a role (S5): the named winner must clear the fight faster per coin than the named loser by the margin. The Railgun against the Cannon on heavy plate, loose and bunched.")]
        [SerializeField] private RoleDuel[] _duels = new RoleDuel[0];

        [Tooltip("Every reference fight is played at each of these health scales and the results averaged, so a role never rests on one lucky number (a hit that just kills, or just does not).")]
        [SerializeField] private float[] _healthLadder = { 0.75f, 1f, 1.5f, 2.25f };

        [Tooltip("Health scale of the reference creatures when the towers stand at their top level with every permanent upgrade: late waves are that much tougher.")]
        [SerializeField] [Min(1f)] private float _lateHealthScale = 6f;

        [Tooltip("A helper (hero, drone, path object, gate or base gun) is weighed over this many seconds of a tower's fire: what it does in its whole life against what the same coins of the on-role tower do in this time.")]
        [SerializeField] [Min(1f)] private float _helperHorizonSeconds = 120f;

        [Tooltip("The coins a free helper (the hero, the base's turret, a gate's gun) is weighed as.")]
        [SerializeField] [Min(1)] private int _freeHelperCoins = 100;

        [Header("Growth: grace after a new creature trait appears")]
        [Tooltip("Per difficulty (Easy to Psycho): waves a defence without the counter tower may still hold after a trait first appears.")]
        [SerializeField] private int[] _graceWaves = { 2, 1, 1, 0 };

        [Tooltip("Per difficulty: waves after the grace window within which that defence must have lost.")]
        [SerializeField] private int[] _fallWithinWaves = { 4, 4, 3, 3 };

        /// <summary>Raised by one whenever a rules asset loads or changes, so a definition's cached profile is read again.</summary>
        public static int Version { get; private set; }

        public DamageRule[] Damage => _damage;
        public FamilyRule[] Families => _families;
        public CombatException[] Exceptions => _exceptions;

        /// <summary>The named chill exceptions (C2): the only weapons whose slow differs per creature family.</summary>
        public ChillRule[] Chill => _chill;
        public RoleScenario[] Scenarios => _scenarios;
        public RoleDuel[] Duels => _duels;
        public float SwarmHealth => _swarmHealth;
        public float ToughHealth => _toughHealth;
        public float FastSpeed => _fastSpeed;

        /// <summary>What healing is worth on a creature under a film (S5 3.4); zero blocks it.</summary>
        public float ConditionedHealFactor => _conditionedHealFactor;

        /// <summary>What a film's damage is worth on a boss (round PT2); its heal block works in full on every body.</summary>
        public float BossFilmDamageFactor => _bossFilmDamageFactor;

        /// <summary>Seconds between two pulses of a film.</summary>
        public float ConditionPulseSeconds => _conditionPulseSeconds;
        public float[] HealthLadder => _healthLadder;
        public float LateHealthScale => _lateHealthScale;
        public float HelperHorizonSeconds => _helperHorizonSeconds;
        public int FreeHelperCoins => _freeHelperCoins;

        /// <summary>Waves a defence without the counter tower may hold after a trait first appears, on a difficulty (0 Easy to 3 Psycho).</summary>
        public int GraceWaves(int difficulty) => _graceWaves[Mathf.Clamp(difficulty, 0, _graceWaves.Length - 1)];

        /// <summary>Waves after the grace window within which a defence without the counter tower must have lost.</summary>
        public int FallWithinWaves(int difficulty) => _fallWithinWaves[Mathf.Clamp(difficulty, 0, _fallWithinWaves.Length - 1)];

        /// <summary>The row of a damage type; a type without a row lands in full and says so when the asset is validated.</summary>
        public DamageRule RuleOf(DamageType type)
        {
            for (int i = 0; i < _damage.Length; i++)
            {
                if (_damage[i].Type == type)
                {
                    return _damage[i];
                }
            }

            return new DamageRule { Type = type, Armour = 1f, Air = 1f };
        }

        /// <summary>
        /// What a hit of a damage type is multiplied by on a creature family (round 87); one for every pair the table does
        /// not list, and for a creature of no family whatever the table says.
        /// </summary>
        public float FamilyFactor(DamageType type, CreatureFamily family)
        {
            if (family == CreatureFamily.None)
            {
                return 1f;
            }

            for (int i = 0; i < _families.Length; i++)
            {
                if (_families[i].Type == type && _families[i].Family == family)
                {
                    return _families[i].Factor;
                }
            }

            return 1f;
        }

        public ReachRule[] Reach => _reach;

        /// <summary>Cells from which every boss of a level must be able to hurt a tower (round 88b).</summary>
        public float BossReach => _bossReach;

        /// <summary>
        /// Cells an attack style reaches to a structure beside the road (round 88b), by the style's name; zero for a style
        /// the table does not list: a melee style, which reaches as far as the creature's own attack range.
        /// </summary>
        public float StructureReach(string style)
        {
            for (int i = 0; i < _reach.Length; i++)
            {
                if (_reach[i].Style == style)
                {
                    return _reach[i].Cells;
                }
            }

            return 0f;
        }

        /// <summary>What a weapon's hits are worth: its type's row and family entries, with the weapon's own exceptions over them.</summary>
        /// <param name="weapon">The weapon's asset name, as the exceptions list it.</param>
        public DamageProfile ProfileOf(DamageType type, string weapon)
        {
            DamageRule rule = RuleOf(type);
            float armour = rule.Armour;
            float air = rule.Air;
            for (int i = 0; i < _exceptions.Length; i++)
            {
                if (!string.Equals(_exceptions[i].Weapon, weapon, StringComparison.Ordinal))
                {
                    continue;
                }

                if (_exceptions[i].Trait == EnemyTraits.Armoured)
                {
                    armour = _exceptions[i].Factor;
                }
                else if (_exceptions[i].Trait == EnemyTraits.Airborne)
                {
                    air = _exceptions[i].Factor;
                }
            }

            return new DamageProfile(armour, air, FamilyFactors(type), rule.BypassesArmour, ChillFactors(weapon), rule.Blast);
        }

        // The weapon's chill factor per family by the family's number, or null for a weapon without a chill exception.
        private float[] ChillFactors(string weapon)
        {
            float[] factors = null;
            for (int i = 0; i < _chill.Length; i++)
            {
                if (_chill[i].Family == CreatureFamily.None || !string.Equals(_chill[i].Weapon, weapon, StringComparison.Ordinal))
                {
                    continue;
                }

                if (factors == null)
                {
                    factors = new float[FamilyCount];
                    for (int f = 0; f < factors.Length; f++)
                    {
                        factors[f] = 1f;
                    }
                }

                factors[(int)_chill[i].Family] = _chill[i].Factor;
            }

            return factors;
        }

        // The type's factor per family by the family's number, or null when the table has no entry for the type: read
        // once per weapon (ProfileCache), so a hit never searches the table.
        private float[] FamilyFactors(DamageType type)
        {
            float[] factors = null;
            for (int i = 0; i < _families.Length; i++)
            {
                if (_families[i].Type != type || _families[i].Family == CreatureFamily.None)
                {
                    continue;
                }

                if (factors == null)
                {
                    factors = new float[FamilyCount];
                    for (int f = 0; f < factors.Length; f++)
                    {
                        factors[f] = 1f;
                    }
                }

                factors[(int)_families[i].Family] = _families[i].Factor;
            }

            return factors;
        }

        /// <summary>A creature's traits from its numbers: one size (swarm, mob, tough) and the modifiers that apply.</summary>
        /// <param name="body">Hit points under the armour.</param>
        /// <param name="speed">Its average speed over a walk-and-roll cycle, in cells a second.</param>
        public EnemyTraits TraitsOf(float body, float armour, float speed, TargetLayers layer, bool boss)
        {
            float toughness = body + armour;
            EnemyTraits traits = boss || toughness >= _toughHealth ? EnemyTraits.Tough : toughness <= _swarmHealth ? EnemyTraits.Swarm : EnemyTraits.Mob;
            if (armour > 0f)
            {
                traits |= EnemyTraits.Armoured;
            }

            if ((layer & TargetLayers.Ground) == 0)
            {
                traits |= EnemyTraits.Airborne;
            }

            if (speed >= _fastSpeed)
            {
                traits |= EnemyTraits.Fast;
            }

            return traits;
        }

        /// <summary>
        /// As <see cref="TraitsOf(float, float, float, TargetLayers, bool)"/>, for a caller that knows the creature's
        /// regrowth (S5 3.3): a creature that knits any of its body back a second is <see cref="EnemyTraits.Regrowing"/>.
        /// An overload, so every caller that does not ask about regrowth reads what it always read.
        /// </summary>
        /// <param name="regrowPerSecond">Share of its maximum body it regrows a second (EnemyDefinition.RegrowPerSecond).</param>
        public EnemyTraits TraitsOf(float body, float armour, float speed, TargetLayers layer, bool boss, float regrowPerSecond)
        {
            EnemyTraits traits = TraitsOf(body, armour, speed, layer, boss);
            return regrowPerSecond > 0f ? traits | EnemyTraits.Regrowing : traits;
        }

        /// <summary>The creature traits a tower of this role is bought against; none for the roles that do not fight a trait.</summary>
        public static EnemyTraits Answers(TowerRole role)
        {
            switch (role)
            {
                case TowerRole.LightFire:
                    return EnemyTraits.Swarm | EnemyTraits.Fast | EnemyTraits.Tough;
                case TowerRole.Splash:
                    return EnemyTraits.Mob;
                case TowerRole.AntiArmour:
                    return EnemyTraits.Armoured;
                case TowerRole.AntiAir:
                    return EnemyTraits.Airborne;
                case TowerRole.Corrosion:
                    return EnemyTraits.Regrowing;
                default:
                    return EnemyTraits.None;
            }
        }

        /// <summary>The reference fight of a trait, or false when the rules have none for it.</summary>
        public bool TryScenario(EnemyTraits trait, out RoleScenario scenario)
        {
            for (int i = 0; i < _scenarios.Length; i++)
            {
                if (_scenarios[i].Trait == trait)
                {
                    scenario = _scenarios[i];
                    return true;
                }
            }

            scenario = default;
            return false;
        }

        private void OnEnable() => Version++;

        private void OnValidate()
        {
            Version++;
            foreach (DamageType type in Enum.GetValues(typeof(DamageType)))
            {
                bool found = false;
                for (int i = 0; i < _damage.Length; i++)
                {
                    found |= _damage[i].Type == type;
                }

                if (!found)
                {
                    Debug.LogWarning($"CombatRules '{name}' has no row for {type} damage: it would land in full on everything.", this);
                }
            }

            for (int i = 0; i < _exceptions.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(_exceptions[i].Reason) || (_exceptions[i].Trait != EnemyTraits.Armoured && _exceptions[i].Trait != EnemyTraits.Airborne))
                {
                    Debug.LogWarning($"CombatRules '{name}': the exception for '{_exceptions[i].Weapon}' needs a reason and the trait Armoured or Airborne.", this);
                }
            }

            for (int i = 0; i < _families.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(_families[i].Reason) || _families[i].Family == CreatureFamily.None)
                {
                    Debug.LogWarning($"CombatRules '{name}': the family entry for {_families[i].Type} on {_families[i].Family} needs a reason and a family other than None.", this);
                }
            }

            for (int i = 0; i < _chill.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(_chill[i].Weapon) || string.IsNullOrWhiteSpace(_chill[i].Reason) || _chill[i].Family == CreatureFamily.None || _chill[i].Factor <= 0f)
                {
                    Debug.LogWarning($"CombatRules '{name}': chill exception {i} needs a weapon, a family other than None, a factor above zero and a reason.", this);
                }
            }

            for (int i = 0; i < _reach.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(_reach[i].Style) || string.IsNullOrWhiteSpace(_reach[i].Reason) || _reach[i].Cells <= 0f)
                {
                    Debug.LogWarning($"CombatRules '{name}': reach entry {i} needs an attack style, a reach above zero and a reason.", this);
                }
            }

            for (int i = 0; i < _duels.Length; i++)
            {
                string problem = _duels[i].Problem();
                if (problem != null)
                {
                    Debug.LogWarning($"CombatRules '{name}': duel {i} {problem}", this);
                }
            }

            if (_graceWaves.Length != DifficultyCount || _fallWithinWaves.Length != DifficultyCount)
            {
                Debug.LogWarning($"CombatRules '{name}' needs a grace window and a fall window for each of the {DifficultyCount} difficulties.", this);
            }
        }
    }
}
