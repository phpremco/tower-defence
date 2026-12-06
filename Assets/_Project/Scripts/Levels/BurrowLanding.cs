using UnityEngine;

namespace Game.Levels
{
    /// <summary>One of a level's burrow spots as a burrowing boss uses it: where it comes up and where it then stands.</summary>
    public readonly struct BurrowLanding
    {
        public BurrowLanding(int spot, Vector3 spotPoint, float progress, Vector3 stand, Vector3 heading, Vector3? rock)
        {
            Spot = spot;
            SpotPoint = spotPoint;
            Progress = progress;
            Stand = stand;
            Heading = heading;
            Rock = rock;
        }

        /// <summary>Index into <see cref="LevelDefinition.BurrowSpots"/>.</summary>
        public int Spot { get; }

        /// <summary>The spot's own road point: what the rocks and their cues are known by.</summary>
        public Vector3 SpotPoint { get; }

        /// <summary>Road covered from the road's start to <see cref="Stand"/>.</summary>
        public float Progress { get; }

        /// <summary>Where it stands exposed: on its road, in front of the next gate.</summary>
        public Vector3 Stand { get; }

        /// <summary>The way its road runs there.</summary>
        public Vector3 Heading { get; }

        /// <summary>The middle of the rock it comes up out of, or null when none lies near: then it comes up on its road.</summary>
        public Vector3? Rock { get; }
    }
}
