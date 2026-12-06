using Game.Core;
using UnityEngine;

namespace Game.Bosses
{
    /// <summary>
    /// A boss has just started the clip that brings it up, for views. Told in the frame it starts, while the game goes
    /// on by itself: nothing in the game waits for what a view does with it.
    /// </summary>
    public readonly struct BossRise
    {
        public BossRise(BossRiseKind kind, ModelClipRole clip, Vector3 hole, Vector3? knownSpot = null)
        {
            Kind = kind;
            Clip = clip;
            Hole = hole;
            KnownSpot = knownSpot;
        }

        public BossRiseKind Kind { get; }
        public ModelClipRole Clip { get; }

        /// <summary>Where the ground breaks.</summary>
        public Vector3 Hole { get; }

        /// <summary>The known spot's own point, only when it really comes out of that spot's rock.</summary>
        public Vector3? KnownSpot { get; }

        /// <summary>True for a rise that can come again and again in one fight.</summary>
        public bool Repeats => Kind == BossRiseKind.Burrow || Kind == BossRiseKind.CutShort;

        /// <summary>
        /// True for the rise of a fight burrow (ruling 193): it plays live, without a held scene of its own. Only its
        /// entrance is shown as a scene.
        /// </summary>
        public bool PlaysLive => Kind == BossRiseKind.Burrow || Kind == BossRiseKind.PastGates || Kind == BossRiseKind.CutShort;
    }
}
