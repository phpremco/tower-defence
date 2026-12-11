using System;
using Game.Core;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// A place where element creatures come up: a vent in the lava, a whirl in a pond, a hollow tree, a burrow in
    /// the sand. The cell must lie off the road; creatures rise there and make for the nearest road.
    /// A nest that opens at a later wave is a sinkhole (C2-F6): a field entrance that breaks open mid-level, on plain
    /// ground and possibly behind a gate. Its cracks warn <see cref="WarnWaves"/> waves ahead, as a road that opens does
    /// (<see cref="RouteWindow.DefaultWarnWaves"/>), and nothing comes out of it before its wave.
    /// </summary>
    [Serializable]
    public struct ElementNest
    {
        /// <summary>Waves ahead of its opening a sinkhole shows it coming: the route window's warning, reused.</summary>
        public const int WarnWaves = RouteWindow.DefaultWarnWaves;

        /// <summary>The earliest wave a sinkhole may open on: one quiet wave, then its whole warning.</summary>
        public const int FirstSinkholeWave = WarnWaves + 2;

        public Vector2Int Cell;
        public Element Element;

        [Tooltip("A sinkhole: the first wave anything may come out of it, warned three waves ahead by its cracks. Zero or one: open from the start, an ordinary nest.")]
        [Min(0)] public int OpensAtWave;

        /// <summary>True for a sinkhole: a nest that is shut, and unseen, until a later wave.</summary>
        public bool IsSinkhole => OpensAtWave > 1;

        /// <summary>True when creatures may come out of the nest on this wave (1-based); an ordinary nest always.</summary>
        public bool OpenOn(int waveNumber) => !IsSinkhole || waveNumber >= OpensAtWave;

        /// <summary>
        /// Waves left until a sinkhole opens, while its warning shows on this wave (from <see cref="WarnWaves"/> down to
        /// one); zero outside the warning, after the opening and for an ordinary nest.
        /// </summary>
        public int WarningOn(int waveNumber)
        {
            int left = OpensAtWave - waveNumber;
            return IsSinkhole && left > 0 && left <= WarnWaves ? left : 0;
        }
    }
}
