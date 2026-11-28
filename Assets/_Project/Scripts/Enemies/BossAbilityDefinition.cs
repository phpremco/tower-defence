using Game.Core;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>One special power of a boss, with its timing and strength. A boss lists the abilities it carries.</summary>
    [CreateAssetMenu(menuName = "Game/Boss Ability", fileName = "BossAbility")]
    public sealed class BossAbilityDefinition : ScriptableObject
    {
        [SerializeField] private string _displayName = "Ability";
        [SerializeField] private BossAbilityKind _kind;
        [SerializeField] [Min(0.5f)] private float _interval = 8f;
        [SerializeField] [Min(0f)] private float _firstDelay = 4f;
        [SerializeField] [Min(0f)] private float _damage = 20f;
        [SerializeField] [Min(0.1f)] private float _radius = 3f;
        [SerializeField] [Min(0.1f)] private float _sweepSeconds = 3f;
        [SerializeField] [Min(0.5f)] private float _range = 6f;
        [SerializeField] private EnemyDefinition _minion;
        [SerializeField] [Min(1)] private int _minionCount = 3;
        [SerializeField] [Min(1)] private int _targetCount = 3;
        [Tooltip("A volley with this set flies at the guns only (towers, turrets, drones): gates, the base and the hero are left to the boss's own blows (round 88b).")]
        [SerializeField] private bool _sparesBlockers;
        [Tooltip("Seconds a volley's bolts are in the air. The damage lands when they do, so the player sees the bolt arrive before the gun is hurt (round 88c). Zero lands at once.")]
        [SerializeField] [Min(0f)] private float _flightSeconds = 1.1f;
        [SerializeField] [Min(1f)] private float _speedFactor = 1.5f;
        [SerializeField] [Range(0.05f, 1f)] private float _triggerFraction = 0.25f;
        [SerializeField] private Color _color = new Color(1f, 0.4f, 0.3f);

        public string DisplayName => Loc.Get(_displayName);
        public BossAbilityKind Kind => _kind;

        /// <summary>Seconds between two uses.</summary>
        public float Interval => _interval;

        /// <summary>Seconds after the boss appears before the first use.</summary>
        public float FirstDelay => _firstDelay;

        /// <summary>Damage per pulse, per bolt, or per second while a laser touches a structure; armour per regrow.</summary>
        public float Damage => _damage;

        /// <summary>Reach of a pulse.</summary>
        public float Radius => _radius;

        /// <summary>How long one laser burn, one rally or one ward lasts.</summary>
        public float SweepSeconds => _sweepSeconds;

        /// <summary>
        /// For the balance ledger: the share of a fight a ward keeps the boss sealed (its duration over its interval), and the
        /// creatures a spawn power sends out per second of the fight. Both read only the timing fields.
        /// </summary>
        public float WardShare => _kind == BossAbilityKind.Ward && _interval > 0f ? Mathf.Clamp01(_sweepSeconds / _interval) : 0f;

        public float MinionsPerSecond => _kind == BossAbilityKind.Spawn && _minion != null && _interval > 0f ? _minionCount / _interval : 0f;

        /// <summary>How far a laser or a volley reaches.</summary>
        public float Range => _range;

        public EnemyDefinition Minion => _minion;
        public int MinionCount => _minionCount;

        /// <summary>How many structures one volley hits at most.</summary>
        public int TargetCount => _targetCount;

        /// <summary>Seconds between a volley's launch and its bolts landing on their targets.</summary>
        public float FlightSeconds => _flightSeconds;

        /// <summary>True for a volley that leaves everything that bars the road (gates, the base, the hero) alone.</summary>
        public bool SparesBlockers => _sparesBlockers;

        /// <summary>
        /// Cells from which this power hurts a structure beside the road: a pulse's radius, a volley's or a laser's range;
        /// zero for the powers that hurt none.
        /// </summary>
        public float StructureReach =>
            _damage <= 0f ? 0f : _kind == BossAbilityKind.Pulse ? _radius : _kind == BossAbilityKind.Volley || _kind == BossAbilityKind.Laser ? _range : 0f;

        /// <summary>Speed factor a rally gives.</summary>
        public float SpeedFactor => _speedFactor;

        /// <summary>Share of health lost between two splits: a quarter means minions at 75, 50 and 25 percent.</summary>
        public float TriggerFraction => _triggerFraction;

        /// <summary>
        /// True for a power that damages what the colony built (a pulse, a laser, a volley). Round 88r: views draw
        /// those in the boss's strike colour and theme, never in <see cref="Color"/>, which may be a cool one.
        /// </summary>
        public bool HurtsStructures => _damage > 0f && (_kind == BossAbilityKind.Pulse || _kind == BossAbilityKind.Laser || _kind == BossAbilityKind.Volley);

        /// <summary>Colour of the effect; audio and views read it, logic does not.</summary>
        public Color Color => _color;

        private void OnValidate()
        {
            if ((_kind == BossAbilityKind.Spawn || _kind == BossAbilityKind.Split) && _minion == null)
            {
                Debug.LogWarning($"BossAbility '{name}' spawns minions but names no enemy.", this);
            }

            if (_kind == BossAbilityKind.Ward && _sweepSeconds >= _interval)
            {
                Debug.LogWarning($"BossAbility '{name}': a ward must be down longer than it is up (duration {_sweepSeconds} s, interval {_interval} s).", this);
            }
        }
    }
}
