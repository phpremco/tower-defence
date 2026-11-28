namespace Game.Balance
{
    /// <summary>
    /// Where a map's base stands (S5 round A). The roads enter on the opposite edge; <see cref="LayoutChecks"/> reads the
    /// edge from the layout instead of assuming the east. Values are only ever appended.
    /// </summary>
    public enum BaseEdge
    {
        East = 0,

        /// <summary>A map written with its base in the east and mirrored by <see cref="LayoutFlip"/>.</summary>
        West = 1,

        /// <summary>The base in the middle of the map, roads from both edges that share its last approach (level 16; ForwardDefenceSpec.CentreBase).</summary>
        Centre = 2,
    }
}
