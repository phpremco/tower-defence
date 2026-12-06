namespace Game.Bosses
{
    /// <summary>Why a boss comes up.</summary>
    public enum BossRiseKind
    {
        /// <summary>Its entrance (under the rig).</summary>
        Entrance = 0,

        /// <summary>From its entrance to its road: at a rock or, without a line there, on the road.</summary>
        Return = 1,

        /// <summary>An ordinary burrow.</summary>
        Burrow = 2,

        /// <summary>The last burrow, beyond the last gate.</summary>
        PastGates = 3,

        /// <summary>A burrow a mine ended.</summary>
        CutShort = 4,
    }
}
