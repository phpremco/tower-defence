using System;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>A supply pod's coins on one difficulty, where they differ from the event's own amount (<see cref="LevelEvent"/>).</summary>
    [Serializable]
    public struct LevelEventCoins
    {
        [Tooltip("The difficulty these coins are for.")]
        public DifficultyProfile Difficulty;

        [Tooltip("The coins in the pod on that difficulty.")]
        [Min(0)] public int Coins;
    }
}
