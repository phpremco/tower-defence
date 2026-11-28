using System;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>The waves a road opens and closes on for one difficulty, where they differ from the road's own (<see cref="RouteWindow"/>).</summary>
    [Serializable]
    public struct RouteTiming
    {
        [Tooltip("The difficulty these waves are for.")]
        public DifficultyProfile Difficulty;

        [Tooltip("The first wave creatures are sent down the road; zero or one: from the start.")]
        [Min(0)] public int OpensAtWave;

        [Tooltip("The first wave no creature is sent down the road any more; zero: it never closes.")]
        [Min(0)] public int ClosesAtWave;
    }
}
