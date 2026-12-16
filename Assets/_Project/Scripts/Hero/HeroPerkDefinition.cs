using Game.Core;
using UnityEngine;

namespace Game.Hero
{
    /// <summary>
    /// A hero unlock a level grants on its first clear, such as Quick Reload or Crysium Rounds. It is saved, shown on the result screen and,
    /// once unlocked, folded into <see cref="HeroPerkModifiers"/> when a level starts. A multiplier of one changes nothing.
    /// The id is the asset name.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Hero Perk", fileName = "HeroPerk")]
    public sealed class HeroPerkDefinition : ScriptableObject
    {
        [SerializeField] private string _displayName = "Perk";
        [SerializeField] private HeroPerkSlot _slot;
        [SerializeField] [TextArea] private string _description = string.Empty;

        /// <summary>Scales the time between two shots of the hero's ranged weapon.</summary>
        [SerializeField] [Range(0.2f, 1f)] private float _rangedIntervalMultiplier = 1f;

        /// <summary>Scales the time the hero's ranged weapon needs to reload.</summary>
        [SerializeField] [Range(0.1f, 1f)] private float _reloadMultiplier = 1f;

        [Tooltip("Creatures one cut of the blade hits (Wide Slash): the one he aims at and the next nearest their goal within his reach. One: a single target, as without the perk.")]
        [SerializeField] [Min(1)] private int _meleeTargets = 1;

        [Tooltip("Scales the reach of the blade: a wider sweep reaches further.")]
        [SerializeField] [Min(1f)] private float _meleeReachMultiplier = 1f;

        [Tooltip("The share of the blade's damage every creature after the first takes from one cut.")]
        [SerializeField] [Range(0f, 1f)] private float _extraTargetShare = 1f;

        [Tooltip("Creatures one pistol shot hits (Crysium Rounds): the one he aims at and the next ones behind it on the line of fire. One: the shot stops in its target, as without the perk.")]
        [SerializeField] [Min(1)] private int _rangedTargets = 1;

        [Tooltip("The share of the pistol's damage every creature behind the first takes from one shot.")]
        [SerializeField] [Range(0f, 1f)] private float _rangedExtraShare = 1f;

        [Tooltip("Half the width of the line of fire, in world units: how far beside the shot's line a creature may stand and still be hit.")]
        [SerializeField] [Min(0.05f)] private float _pierceHalfWidth = 0.5f;

        [Tooltip("Share of a pistol hit that works on armour (Armor Piercing), where it is more than the combat rules give the pistol. Zero: the rules' own share.")]
        [SerializeField] [Range(0f, 1f)] private float _rangedArmourShare;

        [Tooltip("Arc Blade: creatures the cut's charge jumps on to after the ones the blade itself struck. Zero: no jump.")]
        [SerializeField] [Min(0)] private int _arcTargets;

        [Tooltip("Arc Blade: how far one jump reaches, in cells, from the creature it leaves.")]
        [SerializeField] [Min(0f)] private float _arcRadius;

        [Tooltip("Arc Blade: the share of the blade's damage every creature the charge jumps to takes.")]
        [SerializeField] [Range(0f, 1f)] private float _arcShare;

        public string Id => name;
        public string DisplayName => Loc.Get(_displayName);
        public HeroPerkSlot Slot => _slot;
        public string Description => Loc.Get(_description);
        public float RangedIntervalMultiplier => _rangedIntervalMultiplier;
        public float ReloadMultiplier => _reloadMultiplier;
        public int MeleeTargets => _meleeTargets;
        public float MeleeReachMultiplier => _meleeReachMultiplier;
        public float ExtraTargetShare => _extraTargetShare;
        public int RangedTargets => _rangedTargets;
        public float RangedExtraShare => _rangedExtraShare;
        public float PierceHalfWidth => _pierceHalfWidth;
        public float RangedArmourShare => _rangedArmourShare;
        public int ArcTargets => _arcTargets;
        public float ArcRadius => _arcRadius;
        public float ArcShare => _arcShare;

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(_displayName) || string.IsNullOrWhiteSpace(_description))
            {
                Debug.LogWarning($"Hero perk '{name}' needs a display name and a description.", this);
            }
        }
    }
}
