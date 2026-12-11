using System;
using System.Reflection;
using Game.Levels;

namespace Game.Tests
{
    /// <summary>
    /// Ruling 252: a probe's health multiple on a level that sends a continent boss. Since C2-F9b such a level must keep its
    /// enemy health scale at 1 (LevelValidator), so the multiple rides on the difficulty instead: its health multiplier is
    /// raised in memory for one run and put back after it. A copy of the profile would not do: waves, start money, boss bars
    /// and raid powers find their row by the profile's reference. Every creature, the boss among them, takes the difficulty's
    /// multiplier as it took the level's scale, so a rung means what it meant before. Never saved: the asset is not marked
    /// dirty, and the ladders run on the measuring clones only (ruling 252b).
    /// </summary>
    internal sealed class ContinentBossLift : IDisposable
    {
        private static readonly FieldInfo HealthField = typeof(DifficultyProfile).GetField("_healthMultiplier", BindingFlags.NonPublic | BindingFlags.Instance);

        private static ContinentBossLift _active;

        private readonly DifficultyProfile _profile;
        private readonly float _was;

        private ContinentBossLift(DifficultyProfile profile, float factor)
        {
            _profile = profile;
            _was = profile.HealthMultiplier;
            Write(profile, _was * factor);
            _active = this;
        }

        /// <summary>A lift for a level that sends a continent boss; null for every other level (its copy carries the multiple).</summary>
        internal static ContinentBossLift For(LevelDefinition level, DifficultyProfile profile, float factor)
        {
            Restore();
            return SendsContinentBoss(level) ? new ContinentBossLift(profile, factor) : null;
        }

        internal static bool SendsContinentBoss(LevelDefinition level)
        {
            foreach (DifficultyWaves set in level.DifficultyWaves)
            {
                foreach (WaveDefinition wave in set.Waves)
                {
                    foreach (SpawnGroup group in wave.Groups)
                    {
                        if (group.Enemy != null && group.Enemy.Boss != null)
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        /// <summary>Puts back a lift a run left behind (a test that stopped between its lift and its end).</summary>
        internal static void Restore() => _active?.Dispose();

        public void Dispose()
        {
            if (_active != this)
            {
                return;
            }

            Write(_profile, _was);
            _active = null;
        }

        // Ruling 252b: set by reflection, not through a SerializedObject, so the asset is never marked dirty and nothing can save it.
        private static void Write(DifficultyProfile profile, float value)
        {
            HealthField.SetValue(profile, value);
            UnityEngine.Assertions.Assert.AreApproximatelyEqual(value, profile.HealthMultiplier, 1e-5f);
        }
    }
}
