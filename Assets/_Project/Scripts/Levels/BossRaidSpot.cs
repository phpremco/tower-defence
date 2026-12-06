using System;
using Game.Enemies;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// The raid of a level (ruling 196): the wave on which the level's last boss breaks out once before its fight, and
    /// the ground road it does so on. Wave zero: the level has no raid.
    /// </summary>
    [Serializable]
    public struct BossRaidSpot
    {
        [Tooltip("The wave (counted from 1) that brings the raid; 0 for a level without one. It must lie before the last wave.")]
        [Min(0)] public int Wave;

        [Tooltip("Index of the ground path whose start it breaks out at.")]
        [Min(0)] public int PathIndex;

        public BossRaidSpot(int wave, int pathIndex)
        {
            Wave = wave;
            PathIndex = pathIndex;
        }

        /// <summary>True when the level has a raid.</summary>
        public bool Exists => Wave > 0;

        /// <summary>
        /// The boss a raid sends: the continent boss (one with a fight of its own) the last wave brings, or null. The raid
        /// names no boss of its own, so the wave list keeps meaning what it says.
        /// </summary>
        public static EnemyDefinition FinaleBoss(WaveDefinition[] waves)
        {
            if (waves == null || waves.Length == 0 || waves[waves.Length - 1] == null)
            {
                return null;
            }

            foreach (SpawnGroup group in waves[waves.Length - 1].Groups)
            {
                if (group.Enemy != null && group.Enemy.Boss != null)
                {
                    return group.Enemy;
                }
            }

            return null;
        }

        /// <summary>Null when the raid fits a level with this many waves and these paths, otherwise what is wrong.</summary>
        public string Problem(int waves, EnemyPath[] paths)
        {
            if (!Exists)
            {
                return null;
            }

            if (Wave >= waves)
            {
                return $"the boss raid on wave {Wave} must lie before the last wave ({waves}).";
            }

            if (paths == null || PathIndex < 0 || PathIndex >= paths.Length || paths[PathIndex].Flying)
            {
                return $"the boss raid names path {PathIndex}, which is not a ground road of the level.";
            }

            return null;
        }
    }
}
