namespace Game.Balance
{
    /// <summary>
    /// The armour of a wave's creatures beside their health: how much of a weapon's damage counts against the wave as a
    /// whole. Armour is a pool in front of the body (<c>Game.Combat.Health</c>, round 24): a weapon with armour factor f
    /// spends 1/f points of damage per point of armour and then hurts the body point for point, so a wave with health H
    /// and armour A costs it H + A/f, while the ledger counts the wave as H + A (<see cref="EnemyStats.EffectiveHealth"/>).
    /// The share is the ratio of the two: one for a heavy shell (f = 1) or a soft wave, well under one for light fire on
    /// armoured creatures. A weapon that bypasses armour (S5, the Railgun's slug) pays for the body alone: its factor is
    /// <see cref="Bypass"/> and its share (H + A) / H, the same rule <c>Game.Combat.Health</c> lands a hit with.
    /// </summary>
    public sealed class ArmourMix
    {
        /// <summary>
        /// The armour factor of a weapon whose hits go through the plates onto the body (<c>Game.Combat.Health.IgnoreArmour</c>,
        /// the same value: this assembly references nothing, a test holds the two equal).
        /// </summary>
        public const float Bypass = float.PositiveInfinity;

        /// <summary>True for the armour factor of a weapon that bypasses armour.</summary>
        public static bool Bypasses(float armourFactor) => float.IsPositiveInfinity(armourFactor);

        /// <summary>
        /// Share of a weapon's damage that counts against creatures with this body and armour in all, by its armour
        /// factor: the one line of armour arithmetic the ledger, the route model and the wave groups read.
        /// </summary>
        public static float ShareOf(float health, float armour, float armourFactor)
        {
            if (armour <= 0f || health + armour <= 0f)
            {
                return 1f;
            }

            if (Bypasses(armourFactor))
            {
                // The slug never pays for a plate: the body is all it has to deal. A wave of plate alone cannot be (a creature always has a body).
                return health > 0f ? (health + armour) / health : 1f;
            }

            if (armourFactor <= 0f)
            {
                // A weapon that cannot work on armour never gets past it.
                return 0f;
            }

            return (health + armour) / (health + armour / armourFactor);
        }

        /// <summary>
        /// The size of creature a hit is measured against for overkill (<see cref="Ledger.Overkill(float, float)"/>):
        /// the whole bar, as the ledger counts a creature, and the body alone for a weapon that bypasses armour. A slug
        /// is spent when the body is gone, as in the game (the pool is not in its way and not its to strip): what it has
        /// over the body is wasted, while its share already credits it the plate that falls with the body.
        /// </summary>
        public static float HitCeiling(float health, float armour, float armourFactor) =>
            Bypasses(armourFactor) ? health : health + armour;

        private float _health;
        private float _armour;

        /// <summary>True when none of the creatures added wear armour.</summary>
        public bool IsSoft => _armour <= 0f;

        public float Health => _health;

        public float Armour => _armour;

        /// <summary>Adds creatures with this much body health and armour in total.</summary>
        public void Add(float health, float armour)
        {
            _health += System.Math.Max(0f, health);
            _armour += System.Math.Max(0f, armour);
        }

        /// <summary>
        /// <see cref="HitCeiling"/> for one mean creature of this mix, from its mean bar: the bar itself, and for a
        /// weapon that bypasses armour the body's part of it.
        /// </summary>
        public float MeanHitCeiling(float meanTotal, float armourFactor) =>
            Bypasses(armourFactor) && _armour > 0f && _health > 0f ? meanTotal * _health / (_health + _armour) : meanTotal;

        /// <summary>Share of a weapon's damage that counts against the wave's effective health, for its armour factor.</summary>
        public float Share(float armourFactor) => ShareOf(_health, _armour, armourFactor);
    }
}
