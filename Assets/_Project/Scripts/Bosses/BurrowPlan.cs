namespace Game.Bosses
{
    /// <summary>What a burrowing boss does at a burrow that has come due (<see cref="BurrowTarget.Plan"/>).</summary>
    public readonly struct BurrowPlan
    {
        public BurrowPlan(int spot, bool pastGates, float telegraphSeconds)
        {
            Spot = spot;
            PastGates = pastGates;
            TelegraphSeconds = telegraphSeconds;
        }

        /// <summary>The burrow does not happen: the player broke the weak point, or no spot lies ahead. It walks.</summary>
        public static readonly BurrowPlan Walk = new BurrowPlan(-1, false, 0f);

        /// <summary>Index into the fight's <see cref="BurrowSpots"/> of the spot it surfaces on; -1 when it walks.</summary>
        public int Spot { get; }

        public bool Cancelled => Spot < 0;

        /// <summary>True for the last burrow when it comes up beyond the last gate, at the head of the second line.</summary>
        public bool PastGates { get; }

        /// <summary>Seconds the spot is announced before it breaks out there (longer for the burrow that passes the gates).</summary>
        public float TelegraphSeconds { get; }
    }
}
