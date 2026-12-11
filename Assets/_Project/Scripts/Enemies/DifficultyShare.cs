using System;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// One share of something on one difficulty (round C2-F9: the share of its bar a raider must lose before it leaves),
    /// for a value that differs on one difficulty without touching the others.
    /// </summary>
    [Serializable]
    public struct DifficultyShare
    {
        /// <summary>The difficulty profile's asset name (Easy, Medium, Hard, Psycho).</summary>
        public string Difficulty;
        [Range(0.01f, 1f)] public float Share;

        public DifficultyShare(string difficulty, float share)
        {
            Difficulty = difficulty;
            Share = share;
        }
    }
}
