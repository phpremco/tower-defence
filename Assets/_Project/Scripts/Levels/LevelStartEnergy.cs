using System;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// The drone energy one level starts with on one difficulty, set by hand (S5 Pre-A). A level that carries an entry
    /// for a difficulty starts with exactly this much in store; without one it starts on the difficulty's own figure
    /// (<see cref="StartEnergyRule"/>). It is how a level brings its first repair drone a wave forward without moving
    /// the shared energy rates.
    /// </summary>
    [Serializable]
    public struct LevelStartEnergy
    {
        [Tooltip("The difficulty this store is for.")]
        public DifficultyProfile Difficulty;

        [Tooltip("Drone energy in store when the level starts on that difficulty. Nothing is added to it; the difficulty's cap still holds.")]
        [Min(0)] public int Energy;
    }
}
