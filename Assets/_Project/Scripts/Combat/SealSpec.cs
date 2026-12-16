using System;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// The clear ice a creature is sealed in, in data (C3-F7, the Glazeback): while it holds, only a share of every hit comes
    /// through, whatever the weapon. Fire on a chilled body breaks it for good (Thermal Shock, <see cref="SealedIce"/>).
    /// All zero for a creature without it.
    /// </summary>
    [Serializable]
    public struct SealSpec
    {
        [Tooltip("Share of every hit that comes through while the ice holds. Zero: the creature is not sealed.")]
        [Range(0f, 1f)] public float DamageShare;

        [Tooltip("How many times longer a cold hit counts as a chill on it while the ice holds, so a slow Lava Ball still finds it cold. The slow itself is not longer.")]
        [Min(0f)] public float ChillFactor;

        public bool Seals => DamageShare > 0f && DamageShare < 1f;
    }
}
