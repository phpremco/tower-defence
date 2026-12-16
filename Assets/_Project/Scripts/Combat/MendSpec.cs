using System;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// How a creature mends the ones beside it (C3, the Hoarweaver's frost threads): it ties a thread to a wounded creature
    /// near it, and while the thread holds that body knits back, under fire too, and the weaver knits back a little from
    /// each. Every body has a budget: no creature gets more back in its life than its share, however many weavers stand by,
    /// so a wave is at most that much tougher and can always be broken. A film that blocks healing blocks this. All zero:
    /// it mends nobody.
    /// </summary>
    [Serializable]
    public struct MendSpec
    {
        [Tooltip("How far a thread reaches, in cells.")]
        [Min(0f)] public float Radius;

        [Tooltip("The most creatures it mends at a time.")]
        [Min(0)] public int Threads;

        [Tooltip("Share of its own maximum body a tied creature gets back a second.")]
        [Range(0f, 1f)] public float SharePerSecond;

        [Tooltip("The most any creature gets back from threads in its whole life, as a share of its maximum body.")]
        [Range(0f, 1f)] public float LifeShare;

        [Tooltip("Share of the weaver's own maximum body it gets back a second from each thread that mends.")]
        [Range(0f, 1f)] public float SelfSharePerThread;

        [Tooltip("The most the weaver gets back in its whole life, as a share of its maximum body.")]
        [Range(0f, 1f)] public float SelfLifeShare;

        public bool Mends => Radius > 0f && Threads > 0 && SharePerSecond > 0f && LifeShare > 0f;
    }
}
