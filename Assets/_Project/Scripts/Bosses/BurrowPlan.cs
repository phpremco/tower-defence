namespace Game.Bosses
{
    /// <summary>What a burrowing boss does at a burrow that has come due (<see cref="BurrowTarget.Plan"/>).</summary>
    public readonly struct BurrowPlan
    {
        public BurrowPlan(int spot, bool pastGates, float telegraphSeconds)
            : this(spot, pastGates, telegraphSeconds, false)
        {
        }

        private BurrowPlan(int spot, bool pastGates, float telegraphSeconds, bool noSpotInReach)
        {
            Spot = spot;
            PastGates = pastGates;
            TelegraphSeconds = telegraphSeconds;
            NoSpotInReach = noSpotInReach;
        }

        /// <summary>The burrow does not happen: the player broke the weak point (or the level has no spots). It walks.</summary>
        public static readonly BurrowPlan Walk = new BurrowPlan(-1, false, 0f);

        /// <summary>
        /// S5 P2: no spot lies in its reach before the next standing gate. The spot burrow does not happen; a hunt for the
        /// gun that hurt it most may take its place (<see cref="HuntBurrow"/>).
        /// </summary>
        public static readonly BurrowPlan NoSpot = new BurrowPlan(-1, false, 0f, true);

        /// <summary>Index into the fight's <see cref="BurrowSpots"/> of the spot it surfaces on; -1 when it walks.</summary>
        public int Spot { get; }

        public bool Cancelled => Spot < 0;

        /// <summary>True when the spot burrow was called off for want of a spot in reach, not for a broken weak point.</summary>
        public bool NoSpotInReach { get; }

        /// <summary>True for the last burrow when it comes up beyond the last gate, at the head of the second line.</summary>
        public bool PastGates { get; }

        /// <summary>Seconds the spot is announced before it breaks out there (longer for the burrow that passes the gates).</summary>
        public float TelegraphSeconds { get; }
    }
}
