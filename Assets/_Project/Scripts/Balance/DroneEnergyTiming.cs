using System;
using System.Collections.Generic;

namespace Game.Balance
{
    /// <summary>
    /// When a level's drone energy first pays for a drone (S5 Pre-A, spec 1.3: the first repair drone must be affordable
    /// before a level's first wear source). The store as the game fills it (Game.Economy.DroneEnergy): nothing before the
    /// first wave starts, then so much a second of play and a lump for every wave that has come out in full, up to the cap.
    /// Pure: the wave clock comes in as numbers (the editor's WaveTiming reads it off a level).
    /// </summary>
    public static class DroneEnergyTiming
    {
        /// <summary>
        /// The wave (from 1) during which the store first holds <paramref name="price"/>; a wave lasts from its start to
        /// the next one's. 1 when the level starts with it; 0 when the level ends before the store gets there.
        /// </summary>
        /// <param name="waveStarts">The second each wave starts at, in order.</param>
        /// <param name="end">The second the level is over.</param>
        public static int FirstAffordableWave(int start, float perSecond, int perWave, int cap, int price, IReadOnlyList<float> waveStarts, float end)
        {
            if (waveStarts.Count == 0 || price > cap)
            {
                return 0;
            }

            float energy = Math.Min(Math.Max(0, start), cap);
            for (int w = 0; w < waveStarts.Count; w++)
            {
                if (energy >= price)
                {
                    return w + 1;
                }

                float until = w + 1 < waveStarts.Count ? waveStarts[w + 1] : end;
                energy = Math.Min(cap, energy + perSecond * Math.Max(0f, until - waveStarts[w]) + perWave);
                if (energy >= price)
                {
                    return w + 1;
                }
            }

            return 0;
        }
    }
}
