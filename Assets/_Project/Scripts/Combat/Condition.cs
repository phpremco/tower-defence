using Game.Core;

namespace Game.Combat
{
    /// <summary>
    /// A condition a hit leaves behind (S5 3.4, the Acid Sprayer's film): damage over time as a share of the creature's
    /// maximum body with a ceiling, for a while, and no healing while it lasts. The numbers are the firing tower's level
    /// data; what the film's damage is worth against armour and in the air is the weapon's own profile, as for its hit.
    /// </summary>
    public readonly struct Condition
    {
        /// <summary>No condition: what every weapon but the sprayer carries.</summary>
        public static readonly Condition None = default;

        public Condition(float share, float seconds, float cap, DamageProfile profile)
        {
            Share = share;
            Seconds = seconds;
            Cap = cap;
            Profile = profile;
        }

        /// <summary>Share of the maximum body the film eats a second.</summary>
        public float Share { get; }

        /// <summary>How long one application lasts; a new one refreshes it.</summary>
        public float Seconds { get; }

        /// <summary>The most damage a second the film does on any body (so a boss is not melted); zero for no ceiling.</summary>
        public float Cap { get; }

        public DamageProfile Profile { get; }

        public bool IsNone => Share <= 0f || Seconds <= 0f;

        /// <summary>
        /// S5 M4 (curator): the firing tower's permanent damage upgrade makes the reagent stronger too. The share a
        /// second is multiplied; the ceiling is the tower level's and stays.
        /// </summary>
        public Condition Stronger(float factor) => IsNone || factor == 1f ? this : new Condition(Share * factor, Seconds, Cap, Profile);

        /// <summary>
        /// S5 M4b (curator, 2026-11-28): the film takes only a share of the permanent damage upgrade's bonus
        /// (TowerDefinition.FilmUpgradeShare, a quarter on the sprayer): with the whole of it the sprayer beat the
        /// Tesla's price on a late pack of Oozers.
        /// </summary>
        public Condition Stronger(float multiplier, float bonusShare) => Stronger(UpgradeFactor(multiplier, bonusShare));

        /// <summary>The factor on a film's rate for a damage multiplier of which the film takes <paramref name="bonusShare"/> of the bonus.</summary>
        public static float UpgradeFactor(float multiplier, float bonusShare) => 1f + bonusShare * (multiplier - 1f);
    }
}
