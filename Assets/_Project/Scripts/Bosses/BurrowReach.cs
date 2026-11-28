namespace Game.Bosses
{
    /// <summary>
    /// The numbers <see cref="BurrowTarget"/> plans a burrow with, read once per fight from the boss's data
    /// (<c>Game.Enemies.BurrowPower</c>): how far ahead it may surface, in how many steps a hit weak point shortens
    /// that, whether its last burrow passes the gates, and how long each surfacing is announced.
    /// </summary>
    public readonly struct BurrowReach
    {
        public BurrowReach(float minAhead, float maxAhead, int breakSteps, bool lastSurfacesPastGates, float telegraphSeconds, float lastTelegraphSeconds)
        {
            MinAhead = minAhead;
            MaxAhead = maxAhead < minAhead ? minAhead : maxAhead;
            BreakSteps = breakSteps;
            LastSurfacesPastGates = lastSurfacesPastGates;
            TelegraphSeconds = telegraphSeconds;
            LastTelegraphSeconds = lastTelegraphSeconds;
        }

        /// <summary>Cells ahead on its own road it surfaces at the least.</summary>
        public float MinAhead { get; }

        /// <summary>Cells ahead it surfaces at the most, with an untouched weak point.</summary>
        public float MaxAhead { get; }

        /// <summary>Steps in which damage in the weak-point window shortens the next reach from the most to the least.</summary>
        public int BreakSteps { get; }

        public bool LastSurfacesPastGates { get; }

        public float TelegraphSeconds { get; }

        /// <summary>The telegraph of the last burrow when it passes the gates: long and clear.</summary>
        public float LastTelegraphSeconds { get; }
    }
}
