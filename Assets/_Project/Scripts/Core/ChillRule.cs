using System;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// A named chill exception of the combat rules (C2, "cold bites fire"): one weapon whose slow is deeper on one
    /// creature family, with the reason. A slow is a weapon's own number everywhere else; the rules page lists every row.
    /// </summary>
    [Serializable]
    public struct ChillRule
    {
        [Tooltip("The weapon's asset name (a tower id), as the damage exceptions list it.")]
        public string Weapon;
        public CreatureFamily Family;
        [Tooltip("What the weapon's speed factor is multiplied by on a creature of this family: below one is a deeper chill.")]
        [Range(0.1f, 2f)] public float Factor;
        [Tooltip("One line for the rules page: why the pair is what it is.")]
        public string Reason;
    }
}
