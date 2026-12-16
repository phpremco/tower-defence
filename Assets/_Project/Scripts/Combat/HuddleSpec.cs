using System;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// How a creature shelters in its pack, in data (C3, the Shiverling): while enough of its own kind stand close around
    /// it, only a share of a blast gets through to it. An aimed shot, a beam, an arc that jumps and a film are taken in
    /// full. All zero for a creature that never huddles.
    /// </summary>
    [Serializable]
    public struct HuddleSpec
    {
        [Tooltip("Cells around it in which its own kind counts.")]
        [Min(0f)] public float Radius;

        [Tooltip("How many others must stand within the radius. Zero: it never huddles.")]
        [Min(0)] public int Mates;

        [Tooltip("Share of a blast that still lands on it while it is huddled.")]
        [Range(0f, 1f)] public float BlastShare;

        public bool Huddles => Mates > 0 && Radius > 0f;

        /// <summary>The share of a blast it takes with this many of its kind around it.</summary>
        public float ShareWith(int mates) => Huddles && mates >= Mates ? BlastShare : 1f;
    }
}
