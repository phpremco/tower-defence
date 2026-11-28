namespace Game.Core
{
    /// <summary>
    /// Round 88r: the edge of the mark a blow lays under its target (<see cref="GlowDecal.StrikeMarkMaterial(MarkEdge)"/>),
    /// so the mark says what is coming and not only where: every one is a ring at the same radius on its card.
    /// </summary>
    public enum MarkEdge
    {
        /// <summary>Uneven fangs pointing inward, a maw closing (teeth, claws, spines).</summary>
        Fangs = 0,

        /// <summary>A thick wandering crust with cracks running inward and a glow under it (lava).</summary>
        Molten = 1,

        /// <summary>A thin zigzag with spurs (charge).</summary>
        Arc = 2,

        /// <summary>A wet band with drips hanging inward and loose drops (acid, slime, venom).</summary>
        Drip = 3,

        /// <summary>Many thin slivers of uneven length (crystal, ice).</summary>
        Shards = 4,

        /// <summary>Swaying tongues licking inward (fire).</summary>
        Flames = 5,

        /// <summary>A loose ring of grains of uneven size (spores, grit).</summary>
        Dots = 6,
    }
}
