namespace Game.Core
{
    /// <summary>
    /// What one weapon's damage is worth against what changes a hit (round 67): the share that works on an armour pool,
    /// the share that lands on a creature in the air and, since round 87, the factor on a creature family. It is never
    /// typed on a weapon: every weapon gets it from the one rule table (<see cref="CombatRules.ProfileOf"/>) by its
    /// damage type, so a new weapon follows the rules without anyone remembering to.
    /// </summary>
    public readonly struct DamageProfile
    {
        /// <summary>A weapon without rules (a test fixture built in memory): every hit lands in full.</summary>
        public static readonly DamageProfile Full = new DamageProfile(1f, 1f);

        // Indexed by CreatureFamily; null while the damage type has no family row, so most weapons carry nothing.
        private readonly float[] _families;

        // Indexed by CreatureFamily; null for every weapon without a chill exception.
        private readonly float[] _chill;

        public DamageProfile(float armour, float air)
            : this(armour, air, null)
        {
        }

        /// <param name="families">The factor per <see cref="CreatureFamily"/> by its number, or null for one on every family.</param>
        public DamageProfile(float armour, float air, float[] families)
            : this(armour, air, families, false)
        {
        }

        /// <param name="bypassesArmour">True for a damage type whose hits go through an armour pool onto the body (the rule table's BypassesArmour).</param>
        public DamageProfile(float armour, float air, float[] families, bool bypassesArmour)
            : this(armour, air, families, bypassesArmour, null)
        {
        }

        /// <param name="chill">What the weapon's slow is multiplied by per <see cref="CreatureFamily"/> (the rules' named chill exceptions), or null for one on every family.</param>
        public DamageProfile(float armour, float air, float[] families, bool bypassesArmour, float[] chill)
            : this(armour, air, families, bypassesArmour, chill, false)
        {
        }

        /// <param name="blast">True for a damage type whose splash is a pressure wave (the rule table's Blast): a huddled pack shelters from it.</param>
        public DamageProfile(float armour, float air, float[] families, bool bypassesArmour, float[] chill, bool blast)
        {
            Armour = armour;
            Air = air;
            _families = families;
            BypassesArmour = bypassesArmour;
            _chill = chill;
            IsBlast = blast;
        }

        /// <summary>True when a splash of this weapon is a blast, which a huddle shelters from (C3, <c>Game.Combat.HuddleSpec</c>).</summary>
        public bool IsBlast { get; }

        /// <summary>
        /// Share of a hit that works on a creature's armour while it has any (Health.TakeDamage). Not read for a profile
        /// that bypasses armour: land or price a hit through <c>Hits.ArmourFactorOf</c>, never on this number alone.
        /// </summary>
        public float Armour { get; }

        /// <summary>
        /// True when the hit ignores an armour pool: it lands on the body in full and the pool stays as it was (S5
        /// decision D3). The Cannon strips plate for every gun; a slug ignores it on the one creature it hits.
        /// </summary>
        public bool BypassesArmour { get; }

        /// <summary>Share of a hit that lands on a creature only the sky guns are made for.</summary>
        public float Air { get; }

        /// <summary>The share that lands on a target of this layer: anything that touches the ground takes the hit in full.</summary>
        public float Against(TargetLayers layer) => (layer & TargetLayers.Ground) != 0 ? 1f : Air;

        /// <summary>The same weapon with rounds that work on armour at this share at least (Armor Piercing, C3); a weapon that already does better, or that bypasses armour, is left as it is.</summary>
        public DamageProfile WithArmourAtLeast(float share) =>
            BypassesArmour || share <= Armour ? this : new DamageProfile(share, Air, _families, false, _chill, IsBlast);

        /// <summary>What a hit is multiplied by on a creature of this family; one for a family the damage type has no row for.</summary>
        public float Against(CreatureFamily family)
        {
            int index = (int)family;
            return _families != null && index >= 0 && index < _families.Length ? _families[index] : 1f;
        }

        /// <summary>
        /// The speed factor this weapon's slow leaves a creature of this family (C2: cold bites fire): the weapon's own
        /// factor times its chill exception for the family, so a lower number is a deeper chill. A weapon that does not
        /// slow (a factor of one or more) slows nothing, whatever the table says.
        /// </summary>
        public float ChillOn(CreatureFamily family, float speedFactor)
        {
            int index = (int)family;
            return speedFactor < 1f && _chill != null && index >= 0 && index < _chill.Length ? speedFactor * _chill[index] : speedFactor;
        }

        /// <summary>
        /// The whole hit on a creature of this layer and family, before its armour: the family factor first, then the air
        /// share. Every place that lands or prices a hit reads this one line, so none can forget a factor.
        /// </summary>
        public float Against(TargetLayers layer, CreatureFamily family) => Against(family) * Against(layer);
    }
}
