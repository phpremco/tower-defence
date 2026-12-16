using Game.Core;
using UnityEngine;

namespace Game.PathObjects
{
    /// <summary>Data of one purchasable object that is placed on or beside the road: mine, slow field, lava ball and so on.</summary>
    [CreateAssetMenu(menuName = "Game/Path Object Definition", fileName = "PathObjectDefinition")]
    public sealed class PathObjectDefinition : ScriptableObject, Game.Combat.IBurningSource
    {
        [SerializeField] private string _displayName = "Path object";
        [SerializeField] private PathObjectKind _kind;
        [SerializeField] private PathObjectPlacement _placement = PathObjectPlacement.Road;
        [SerializeField] private TargetLayers _targets = TargetLayers.Ground;
        [SerializeField] [Min(0)] private int _cost = 40;

        /// <summary>Area of effect: the blast of a mine, the field of a slow field, the contact size of a roller, the call of a decoy.</summary>
        [SerializeField] [Min(0.2f)] private float _radius = 1.2f;

        /// <summary>How close an enemy must come to set off a mine, or how near a decoy a walker stands to bite it.</summary>
        [SerializeField] [Min(0.1f)] private float _triggerRadius = 0.6f;

        /// <summary>Blast damage of a mine, or damage per second of a roller.</summary>
        [SerializeField] [Min(0f)] private float _damage = 100f;

        [Tooltip("What the damage is made of: a mine or a barrel explodes, a lava ball burns, a ground drone rams. Armour reduces all but the explosion (round 64).")]
        [SerializeField] private DamageType _damageType = DamageType.Explosive;

        [Tooltip("The one rule table every damage source reads (Data/Balance/CombatRules): what a hit is worth against armour and in the air follows from the damage type there, nothing is typed here (round 67).")]
        [SerializeField] private CombatRules _rules;

        [System.NonSerialized] private ProfileCache _profileCache;

        [SerializeField] [Range(0.1f, 1f)] private float _slowFactor = 0.5f;

        [Tooltip("It burns what it hits (a lava ball): ice armour cracks under it.")]
        [SerializeField] private bool _burns;

        /// <summary>Movement speed of a roller, in cells per second.</summary>
        [SerializeField] [Min(0f)] private float _speed = 2f;

        /// <summary>Seconds the object lasts. Zero means until it is used up.</summary>
        [SerializeField] [Min(0f)] private float _lifetime;

        [Header("Roller with a gun (the R.A.T.); zero is off, so every other roller drives as it always did")]
        [Tooltip("Damage of one shot at the creature nearest its goal within the shot range. Zero: it has no gun.")]
        [SerializeField] [Min(0f)] private float _shotDamage;
        [Tooltip("Seconds between two shots.")]
        [SerializeField] [Min(0f)] private float _shotInterval;
        [Tooltip("Cells its gun reaches.")]
        [SerializeField] [Min(0f)] private float _shotRange;
        [Tooltip("What its shots are made of (its ram has the damage type above).")]
        [SerializeField] private DamageType _shotDamageType = DamageType.Bullet;
        [System.NonSerialized] private ProfileCache _shotProfileCache;
        [Tooltip("Seconds it is inert after it is placed (the carrier drone brings it in): it does not move, ram or shoot.")]
        [SerializeField] [Min(0f)] private float _dropSeconds;
        [Tooltip("It never drives past the foremost creature within this many cells: it keeps that creature's pace and escorts the head of a leak. Zero: it drives through everything.")]
        [SerializeField] [Min(0f)] private float _paceRange;
        [Tooltip("Seconds in all it may be held back by a leader (walking at its pace or standing with it at a gate). When they are spent it drives through to the end of its road, so it never stands on the road as a turret for good. Needed with a pace range.")]
        [SerializeField] [Min(0f)] private float _escortSeconds;
        [Tooltip("Seconds it stays at the end of its road as a turret before it is used up. Zero: used up on arrival.")]
        [SerializeField] [Min(0f)] private float _parkSeconds;
        [Tooltip("Metres a roller that parks keeps between itself and the base's footprint: its road ends on the base's doorstep, so it never parks inside the base.")]
        [SerializeField] [Min(0f)] private float _parkClearance = 1f;

        [Header("Decoy (the Decoy Beacon); zero for every other kind")]
        [Tooltip("Hit points the walkers have to bite through. A decoy needs them and a lifetime.")]
        [SerializeField] [Min(0f)] private float _health;
        [Tooltip("Seconds between two pulses of its call. Only shown: it calls all the time.")]
        [SerializeField] [Min(0f)] private float _pulseSeconds;
        [Tooltip("What a pulse of its call looks like; empty shows none.")]
        [SerializeField] private Game.Combat.ImpactVfxDefinition _pulseVfx;

        [Header("Supply; zero is no limit, as every gadget had until C2-F4")]
        [Tooltip("How many of it may stand in the level at once.")]
        [SerializeField] [Min(0)] private int _maxActive;
        [Tooltip("Seconds after one is placed before the next can be.")]
        [SerializeField] [Min(0f)] private float _cooldown;

        [SerializeField] private Color _color = new Color(1f, 0.6f, 0.2f);
        [SerializeField] private PathObjectLook _look;
        [Tooltip("The imported (Blender) model with its clips; empty keeps the procedural look.")]
        [SerializeField] private ModelArtDefinition _art;

        /// <summary>What it does, as the player reads it: the badge on its card and the words in the loadout.</summary>
        [SerializeField] private PathObjectEffect _effect;
        [Tooltip("What its blast looks like; empty uses the mine entry of the VfxLibrary.")]
        [SerializeField] private Game.Combat.ImpactVfxDefinition _impactVfx;

        /// <summary>One or two lines for the loadout screen on what this weapon does and where it goes.</summary>
        [SerializeField] [TextArea] private string _description = string.Empty;

        public string DisplayName => Loc.Get(_displayName);
        public PathObjectKind Kind => _kind;
        public PathObjectPlacement Placement => _placement;
        public TargetLayers Targets => _targets;
        public int Cost => _cost;
        public float Radius => _radius;
        public float TriggerRadius => _triggerRadius;
        public float Damage => _damage;
        public DamageType DamageType => _damageType;

        /// <summary>What a hit is worth against armour and in the air, from the rule table (and its named exceptions).</summary>
        public DamageProfile Profile => _profileCache.Get(_rules, _damageType, this);
        public float SlowFactor => _slowFactor;
        public bool Burns => _burns;
        public float Speed => _speed;
        public float Lifetime => _lifetime;

        /// <summary>True for a roller that carries a gun: all three of its shot numbers are set.</summary>
        public bool HasGun => _shotDamage > 0f && _shotInterval > 0f && _shotRange > 0f;
        public float ShotDamage => _shotDamage;
        public float ShotInterval => _shotInterval;
        public float ShotRange => _shotRange;
        public DamageType ShotDamageType => _shotDamageType;

        /// <summary>What a shot of its gun is worth against armour and in the air, from the rule table.</summary>
        public DamageProfile ShotProfile => _shotProfileCache.Get(_rules, _shotDamageType, this);
        public float DropSeconds => _dropSeconds;
        public float PaceRange => _paceRange;
        public float EscortSeconds => _escortSeconds;
        public float ParkSeconds => _parkSeconds;

        /// <summary>Metres a parking roller stops short of the base's footprint (round FIX1).</summary>
        public float ParkClearance => _parkClearance;

        /// <summary>Hit points of a decoy.</summary>
        public float Health => _health;
        public float PulseSeconds => _pulseSeconds;
        public Game.Combat.ImpactVfxDefinition PulseVfx => _pulseVfx;

        /// <summary>How many may stand at once; zero for no limit.</summary>
        public int MaxActive => _maxActive;

        /// <summary>Seconds after one is placed before the next can be; zero for none.</summary>
        public float Cooldown => _cooldown;

        /// <summary>Null when the decoy's numbers make sense, otherwise what is wrong (for validation and the tests).</summary>
        public string DecoyProblem()
        {
            if (_kind != PathObjectKind.Decoy)
            {
                return _health > 0f || _pulseSeconds > 0f || _pulseVfx != null ? "is no decoy but has a decoy's health or pulse." : null;
            }

            if (_health <= 0f || _lifetime <= 0f)
            {
                return "is a decoy without health or without a lifetime: it would hold walkers for ever or not at all.";
            }

            if (_triggerRadius >= _radius)
            {
                return "is a decoy whose biters stand outside its own call.";
            }

            return _placement != PathObjectPlacement.Beside ? "is a decoy on the road: walkers would be called to where they already are." : null;
        }

        /// <summary>Null when the roller's extras make sense, otherwise what is wrong (for validation and the level validator).</summary>
        public string RollerProblem()
        {
            bool anyShot = _shotDamage > 0f || _shotInterval > 0f || _shotRange > 0f;
            if (anyShot && !HasGun)
            {
                return "has a gun with a damage, an interval or a range missing.";
            }

            if (_kind != PathObjectKind.Roller && (anyShot || _dropSeconds > 0f || _paceRange > 0f || _escortSeconds > 0f || _parkSeconds > 0f))
            {
                return "is no roller but has a roller's gun, drop, pace range, escort time or park time.";
            }

            if ((_paceRange > 0f) != (_escortSeconds > 0f))
            {
                return _paceRange > 0f
                    ? "keeps a leader's pace without an escort time: it would never hold back (an escort without a limit is a turret that never leaves)."
                    : "has an escort time without a pace range: it keeps nobody's pace.";
            }

            if (_parkSeconds > 0f && !HasGun)
            {
                return "parks at the end of its road without a gun: it would stand there and do nothing.";
            }

            return null;
        }
        public Color Color => _color;
        public PathObjectLook Look => _look;
        public ModelArtDefinition Art => _art;
        public PathObjectEffect Effect => _effect;
        public Game.Combat.ImpactVfxDefinition ImpactVfx => _impactVfx;
        public string Description => Loc.Get(_description);

        private void OnValidate()
        {
            _profileCache.Clear();
            _shotProfileCache.Clear();
            string roller = RollerProblem();
            if (roller != null)
            {
                Debug.LogWarning($"Path object '{name}' {roller}", this);
            }

            string decoy = DecoyProblem();
            if (decoy != null)
            {
                Debug.LogWarning($"Path object '{name}' {decoy}", this);
            }

            if (_damage > 0f && _rules == null)
            {
                Debug.LogWarning($"Path object '{name}' has no combat rules: its damage would land in full on everything.", this);
            }
        }
    }
}
