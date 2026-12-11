using Game.Combat;
using Game.Core;
using UnityEngine;

namespace Game.Drones
{
    /// <summary>What a drone does on its own once it is in the level. One drone type per job.</summary>
    public enum DroneKind
    {
        /// <summary>Flies to the most damaged tower, gate or base and repairs it for free.</summary>
        Repair,

        /// <summary>Mines a resource node and carries the yield to the base.</summary>
        Harvest,

        /// <summary>Hunts the enemy that is furthest along the road and shoots it from the air.</summary>
        Attack,
    }

    /// <summary>
    /// Stats and look of one drone type. Drones are bought in the level with drone energy, which the base builds
    /// up by itself during the level (round 88t; money is for the defence only); a permanent upgrade adds speed.
    /// Only the fields of the drone's own kind matter.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Drone Definition", fileName = "DroneDefinition")]
    public sealed class DroneDefinition : ScriptableObject
    {
        /// <summary>The longest role that fits on a card at the readable text size.</summary>
        public const int MaxRoleLength = 8;

        [SerializeField] private string _displayName = "Drone";

        [Tooltip("Round 60: the drone's job in one short word, shown on its card in the level (\"Repair\", \"Harvest\").")]
        [SerializeField] private string _role = string.Empty;

        [Tooltip("Round 60: what the drone does, in one short sentence, shown while its card is focused or pointed at.")]
        [SerializeField] [TextArea(2, 3)] private string _summary = string.Empty;

        [SerializeField] private DroneKind _kind;
        [SerializeField] [Min(0.5f)] private float _speed = 3.5f;
        [SerializeField] [Min(1f)] private float _maxHealth = 40f;

        [Tooltip("Seconds a knocked-out drone charges at home before it flies out again.")]
        [SerializeField] [Min(1f)] private float _rechargeSeconds = 12f;

        [Tooltip("What the drone is worth in money: the weight the balance sheets give it (role matrix, the repair drone's price rule). Nobody pays it since round 88t: a drone costs energy.")]
        [SerializeField] [Min(0)] private int _cost = 120;

        [Tooltip("Round 88t: drone energy a drone of this type costs to launch. Energy builds up during the level (DifficultyProfile, drone energy); it is not money and not the upgrade screen's power.")]
        [SerializeField] [Min(0)] private int _energyCost;

        /// <summary>How many may fly at once; 0 is no limit (the harvest drone since 2026-11-28: its drone energy is the limit).</summary>
        [SerializeField] [Min(0)] private int _maxActive = 3;

        [Header("Repair")]
        [SerializeField] [Min(0f)] private float _repairPerSecond = 8f;

        [Tooltip("Round FB1: seconds after the last blow on a structure before a repair drone welds it (again). The drone takes quiet work first and otherwise waits over its job, so damage stays visible while something is being mauled. Zero: no pause.")]
        [SerializeField] [Min(0f)] private float _repairPauseSeconds;

        [Header("Harvest")]
        /// <summary>Seconds spent at a resource node, and the money one trip brings home.</summary>
        [SerializeField] [Min(0.5f)] private float _harvestSeconds = 4f;
        [SerializeField] [Min(0)] private int _harvestValue = 12;

        [Header("Attack")]
        [SerializeField] [Min(0f)] private float _damage = 6f;
        [SerializeField] [Min(0.05f)] private float _fireInterval = 0.5f;
        [SerializeField] [Min(0.5f)] private float _range = 3f;
        [SerializeField] [Min(1f)] private float _projectileSpeed = 14f;
        [SerializeField] private TargetLayers _targets = TargetLayers.Ground | TargetLayers.Air;
        [SerializeField] private ProjectileStyle _projectileStyle = ProjectileStyle.Bolt;

        [Tooltip("What the attack drone's shots are made of: bullets, which armour reduces (round 64).")]
        [SerializeField] private DamageType _damageType = DamageType.Bullet;

        [Tooltip("The one rule table every damage source reads (Data/Balance/CombatRules): what a hit is worth against armour and in the air follows from the damage type there, nothing is typed here (round 67).")]
        [SerializeField] private CombatRules _rules;

        [System.NonSerialized] private ProfileCache _profileCache;

        [Header("Look")]
        [SerializeField] private Color _color = new Color(0.4f, 0.9f, 1f);

        /// <summary>The skin on the hull and the colour of its markings (cross, stripes, chevrons).</summary>
        [SerializeField] private CreatureSkin.Kind _skin = CreatureSkin.Kind.Plate;
        [SerializeField] private Color _accentColor = Color.white;

        [Tooltip("The imported (Blender) model with its Idle, Fly and Work clips; empty keeps the procedural drone.")]
        [SerializeField] private ModelArtDefinition _art;

        public string DisplayName => Loc.Get(_displayName);
        public string Role => Loc.Get(_role);
        public string Summary => Loc.Get(_summary);
        public DroneKind Kind => _kind;
        public float Speed => _speed;
        public float MaxHealth => _maxHealth;
        public float RechargeSeconds => _rechargeSeconds;

        /// <summary>The drone's worth in money on the balance sheets; not a price anybody pays (see <see cref="EnergyCost"/>).</summary>
        public int Cost => _cost;

        /// <summary>Drone energy one launch costs (round 88t): the drone's only price.</summary>
        public int EnergyCost => _energyCost;
        public int MaxActive => _maxActive;
        public float RepairPerSecond => _repairPerSecond;

        /// <summary>Seconds a struck structure is left alone by this drone's welder after its last blow (round FB1).</summary>
        public float RepairPauseSeconds => _repairPauseSeconds;
        public float HarvestSeconds => _harvestSeconds;
        public int HarvestValue => _harvestValue;
        public float Damage => _damage;
        public float FireInterval => _fireInterval;
        public float Range => _range;
        public float ProjectileSpeed => _projectileSpeed;
        public TargetLayers Targets => _targets;
        public ProjectileStyle ProjectileStyle => _projectileStyle;
        public DamageType DamageType => _damageType;

        /// <summary>What a hit is worth against armour and in the air, from the rule table (and its named exceptions).</summary>
        public DamageProfile Profile => _profileCache.Get(_rules, _damageType, this);
        public Color Color => _color;
        public CreatureSkin.Kind Skin => _skin;
        public Color AccentColor => _accentColor;
        public ModelArtDefinition Art => _art;

        private void OnValidate()
        {
            // The asset holds a localisation key; the length limit is on the text the card shows.
            string role = Role;
            if (string.IsNullOrWhiteSpace(role) || role.Length > MaxRoleLength)
            {
                Debug.LogWarning($"Drone '{name}' needs a role of 1 to {MaxRoleLength} letters for its card, not '{role}'.", this);
            }

            if (_energyCost <= 0)
            {
                Debug.LogWarning($"Drone '{name}' costs no drone energy: it would be free from the first second of every level.", this);
            }

            _profileCache.Clear();
            if (_kind == DroneKind.Attack && _rules == null)
            {
                Debug.LogWarning($"Drone '{name}' has no combat rules: its shots would land in full on everything.", this);
            }

            if (string.IsNullOrWhiteSpace(_summary))
            {
                Debug.LogWarning($"Drone '{name}' has no summary: its card cannot say what it does.", this);
            }

            if (_kind == DroneKind.Attack && _targets == 0)
            {
                Debug.LogWarning($"Drone '{name}' attacks nothing: no target layers set.", this);
            }
        }
    }
}
