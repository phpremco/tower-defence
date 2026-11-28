namespace Game.Levels
{
    /// <summary>One main road of a level in the next-wave preview (round 88m): how many of the wave's walkers come down it.</summary>
    public readonly struct RoadShare
    {
        public RoadShare(int pathIndex, int count, bool heavy, int flyers = 0, float weight = 0f)
        {
            PathIndex = pathIndex;
            Count = count;
            Heavy = heavy;
            Flyers = flyers;
            Weight = weight;
        }

        /// <summary>The road, as an index into the level's paths.</summary>
        public int PathIndex { get; }

        /// <summary>Walkers of the wave that enter at this road's start on the level's difficulty.</summary>
        public int Count { get; }

        /// <summary>
        /// Flyers of the wave on the flight route that crosses this road's gates (round 88n,
        /// <see cref="FrontSplit.RoutesOver"/>); zero on a level whose flight routes cross no front.
        /// </summary>
        public int Flyers { get; }

        /// <summary>
        /// The health and armour of those walkers together, by their book values (round 88n): a wave leans by health, so
        /// the row's bar follows this and not the head count (three plated walkers outweigh a dozen runners).
        /// </summary>
        public float Weight { get; }

        /// <summary>True for the road the wave leans on (<see cref="WaveDefinition.LeanPath"/>).</summary>
        public bool Heavy { get; }
    }
}
