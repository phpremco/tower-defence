namespace Game.Bosses
{
    /// <summary>One ground road of the level as a lane switch sees it at the moment of a dive.</summary>
    public readonly struct LaneRoad
    {
        public LaneRoad(float length, float floor, float standingGate, float clearance, float lastLeft)
        {
            Length = length;
            Floor = floor < 0f ? 0f : floor;
            StandingGate = standingGate;
            Clearance = clearance;
            LastLeft = lastLeft;
        }

        /// <summary>The road's length from its entrance to the base.</summary>
        public float Length { get; }

        /// <summary>Road covered where it may come up at the earliest: where it last left this road, or the road's start.</summary>
        public float Floor { get; }

        /// <summary>Road covered at the first gate still standing at or beyond <see cref="Floor"/>, or infinity.</summary>
        public float StandingGate { get; }

        /// <summary>Road it keeps between where it stands and that gate.</summary>
        public float Clearance { get; }

        /// <summary>When it last left this road (game time); negative when it never stood on it.</summary>
        public float LastLeft { get; }

        /// <summary>Road covered where it may come up at the latest: clear of the standing gate, or the road's end.</summary>
        public float Cap => float.IsPositiveInfinity(StandingGate) ? Length : StandingGate - Clearance;
    }
}
