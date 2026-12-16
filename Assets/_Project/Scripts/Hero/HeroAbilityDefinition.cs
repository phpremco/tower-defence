using Game.Combat;
using Game.Core;
using UnityEngine;

namespace Game.Hero
{
    /// <summary>
    /// One button of the hero: what it does, how long it cools down, what it costs and how it looks and sounds. The hero
    /// definition lists its abilities by slot, so a new ability or a retuned one is data. The id is the asset name.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Hero Ability", fileName = "HeroAbility")]
    public sealed class HeroAbilityDefinition : ScriptableObject
    {
        [SerializeField] private string _displayName = "Ability";
        [SerializeField] private HeroAbilityKind _kind;
        [SerializeField] [Min(1f)] private float _cooldown = 20f;

        /// <summary>Money paid when the ability is used, shown on its button. Zero is free.</summary>
        [SerializeField] [Min(0)] private int _moneyCost;

        /// <summary>Shockwave: damage to every target within the radius.</summary>
        [SerializeField] [Min(0f)] private float _damage;

        /// <summary>Shockwave: how far from the hero the ring reaches.</summary>
        [SerializeField] [Min(0f)] private float _radius;

        /// <summary>GateRepair and FieldRepair: share of the guarded structure's maximum health given back.</summary>
        [SerializeField] [Range(0f, 1f)] private float _fraction;

        [Tooltip("FieldRepair: share of its own full health every standing gun and base turret within the radius gets back.")]
        [SerializeField] [Range(0f, 1f)] private float _structureFraction;

        [SerializeField] private TargetLayers _targets = TargetLayers.Ground | TargetLayers.Air;

        [Tooltip("What the damage is made of; a shockwave is a blast, so armour does not reduce it (round 64).")]
        [SerializeField] private DamageType _damageType = DamageType.Explosive;

        [Tooltip("The one rule table every damage source reads (Data/Balance/CombatRules): what a hit is worth against armour and in the air follows from the damage type there, nothing is typed here (round 67).")]
        [SerializeField] private CombatRules _rules;

        [System.NonSerialized] private ProfileCache _profileCache;

        /// <summary>The perk the hero must have unlocked before this ability shows; null means it is always there.</summary>
        [SerializeField] private HeroPerkDefinition _requiresPerk;

        [Tooltip("The perk that upgrades this ability: once the hero owns it, the ability below takes this one's slot (Gate Repair becomes Field Repair). Empty: the ability is never replaced.")]
        [SerializeField] private HeroPerkDefinition _upgradedBy;

        [Tooltip("The ability that takes this one's slot once the perk above is owned.")]
        [SerializeField] private HeroAbilityDefinition _upgradedTo;

        [Tooltip("C2-F5b: the ability a held press of this one's button charges (Charged Slash), once its own perk is owned; a tap still uses this one. Empty: the button only taps.")]
        [SerializeField] private HeroAbilityDefinition _held;

        [Tooltip("ChargedSlash: how long the button must be held before the charge starts (a shorter press is a tap of the button's own ability).")]
        [SerializeField] [Min(0f)] private float _holdSeconds;

        [Tooltip("ChargedSlash: seconds of charge to the full blow, counted from the start of the charge.")]
        [SerializeField] [Min(0f)] private float _chargeSeconds;

        [Tooltip("ChargedSlash: the share of the full damage a charge released at once deals; it rises evenly to the whole at full charge.")]
        [SerializeField] [Range(0f, 1f)] private float _minChargeShare;

        [Tooltip("ChargedSlash: the width of the arc before the hero the blow sweeps, in degrees (360: all round).")]
        [SerializeField] [Range(0f, 360f)] private float _arcDegrees;

        [Tooltip("Dash: the jetpack flight's ground speed is multiplied by this while the dash carries him (above one).")]
        [SerializeField] [Min(1f)] private float _speedMultiplier = 1f;

        [Tooltip("Overclock: how much faster the guns in reach fire (0.5: half as fast again).")]
        [SerializeField] [Min(0f)] private float _rateBonus;

        [Tooltip("Overclock: seconds the guns in reach fire faster. Shorter than the cooldown, or it never ends.")]
        [SerializeField] [Min(0f)] private float _seconds;

        /// <summary>Optional button picture; without one the HUD draws its own icon for the kind.</summary>
        [SerializeField] private Sprite _icon;

        [SerializeField] private Color _tint = new Color(0.4f, 0.8f, 1f);
        [SerializeField] private SoundSet _sound = new SoundSet();
        [SerializeField] private ImpactVfxDefinition _impactVfx;
        [SerializeField] [TextArea] private string _description = string.Empty;

        public string Id => name;
        public string DisplayName => Loc.Get(_displayName);
        public HeroAbilityKind Kind => _kind;
        public float Cooldown => _cooldown;
        public int MoneyCost => _moneyCost;
        public float Damage => _damage;
        public float Radius => _radius;
        public float Fraction => _fraction;

        /// <summary>FieldRepair: the share of its own full health a gun near the hero gets back.</summary>
        public float StructureFraction => _structureFraction;

        /// <summary>The perk that swaps this ability for <see cref="UpgradedTo"/> in its slot, or null.</summary>
        public HeroPerkDefinition UpgradedBy => _upgradedBy;

        /// <summary>The ability that replaces this one in its slot once <see cref="UpgradedBy"/> is owned, or null.</summary>
        public HeroAbilityDefinition UpgradedTo => _upgradedTo;

        /// <summary>The ability a held press of this one's button charges (Charged Slash), or null: the button only taps.</summary>
        public HeroAbilityDefinition Held => _held;

        /// <summary>ChargedSlash: seconds the button is held before the charge starts.</summary>
        public float HoldSeconds => _holdSeconds;

        /// <summary>ChargedSlash: seconds of charge to the full blow.</summary>
        public float ChargeSeconds => _chargeSeconds;

        /// <summary>ChargedSlash: the share of the full damage at the very start of the charge.</summary>
        public float MinChargeShare => _minChargeShare;

        /// <summary>ChargedSlash: the arc before the hero the blow sweeps, in degrees.</summary>
        public float ArcDegrees => _arcDegrees;

        /// <summary>Dash: how many times faster than an ordinary flight the dash flies.</summary>
        public float SpeedMultiplier => _speedMultiplier;

        /// <summary>Overclock: how much faster the guns in reach fire, as a share on top of their own rate.</summary>
        public float RateBonus => _rateBonus;

        /// <summary>Overclock: seconds the guns in reach fire faster.</summary>
        public float Seconds => _seconds;

        public TargetLayers Targets => _targets;
        public DamageType DamageType => _damageType;
        /// <summary>What a hit is worth against armour and in the air, from the rule table (and its named exceptions).</summary>
        public DamageProfile Profile => _profileCache.Get(_rules, _damageType, this);
        public HeroPerkDefinition RequiresPerk => _requiresPerk;
        public Sprite Icon => _icon;
        public Color Tint => _tint;
        public SoundSet Sound => _sound;
        public ImpactVfxDefinition ImpactVfx => _impactVfx;
        public string Description => Loc.Get(_description);

        /// <summary>Null when the ability has every value its kind needs, otherwise what is missing.</summary>
        public string Problem()
        {
            switch (_kind)
            {
                case HeroAbilityKind.Shockwave when _damage <= 0f || _radius <= 0f || _targets == TargetLayers.None:
                    return "is a shockwave without damage, radius or targets.";
                case HeroAbilityKind.GateRepair when _fraction <= 0f:
                    return "is a gate repair that restores nothing.";
                case HeroAbilityKind.FieldRepair when _fraction <= 0f || _structureFraction <= 0f || _radius <= 0f:
                    return "is a field repair without a share for the gate, a share for the guns or a radius.";
                case HeroAbilityKind.ChargedSlash when _damage <= 0f || _radius <= 0f || _targets == TargetLayers.None || _arcDegrees <= 0f:
                    return "is a charged slash without damage, reach, targets or arc.";
                case HeroAbilityKind.ChargedSlash when _holdSeconds <= 0f || _chargeSeconds <= 0f:
                    return "is a charged slash without a hold or a charge time.";
                case HeroAbilityKind.Dash when _speedMultiplier <= 1f:
                    return "is a dash no faster than an ordinary flight.";
                case HeroAbilityKind.Overclock when _rateBonus <= 0f || _seconds <= 0f || _radius <= 0f:
                    return "is an overclock without a rate, a time or a radius.";
                case HeroAbilityKind.Overclock when _seconds >= _cooldown:
                    return "is an overclock that is ready again before it ends.";
            }

            if (_held != null && (_held == this || _held.Kind != HeroAbilityKind.ChargedSlash || _held.Held != null))
            {
                return "holds an ability that is not a charged slash of its own.";
            }

            if ((_upgradedBy == null) != (_upgradedTo == null))
            {
                return "names a perk that upgrades it or the ability it becomes, but not both.";
            }

            if (_upgradedTo == this)
            {
                return "is upgraded to itself.";
            }

            return string.IsNullOrWhiteSpace(_displayName) ? "has no display name." : null;
        }

        private void OnValidate()
        {
            _profileCache.Clear();
            string problem = Problem();
            if (problem != null)
            {
                Debug.LogWarning($"Hero ability '{name}' {problem}", this);
            }
        }
    }
}
