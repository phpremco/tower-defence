namespace Game.Balance
{
    /// <summary>
    /// Field Repair as the balance model sees it (S5 3.7): the hero's burst repair on the gate he guards, which a perk
    /// puts in the slot of his gate repair. The guns it mends beside him are not here: the paper model carries no gun wear.
    /// </summary>
    public sealed class FieldRepairStats
    {
        /// <summary>The perk that brings it (HeroAbilityDefinition.UpgradedBy).</summary>
        public string PerkId = string.Empty;

        /// <summary>Share of the guarded gate's full health one use restores.</summary>
        public float Fraction;

        /// <summary>Seconds between two uses.</summary>
        public float Cooldown = 1f;

        /// <summary>Coins one use costs, paid only when something is repaired.</summary>
        public int Cost;
    }
}
