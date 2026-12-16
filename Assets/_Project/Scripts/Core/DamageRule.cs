using System;
using UnityEngine;

namespace Game.Core
{
    /// <summary>One row of the combat rule table: what a damage type is worth against armour and in the air, and why.</summary>
    [Serializable]
    public struct DamageRule
    {
        public DamageType Type;

        [Tooltip("Share of a hit that works on an armour pool. One strips it point for point, under one only chips it, over one is made for it.")]
        [Range(0f, 3f)] public float Armour;

        [Tooltip("True: a hit of this type goes through an armour pool onto the body and leaves the pool as it was (the Railgun's slug). The Armour share above is then not read.")]
        public bool BypassesArmour;

        [Tooltip("Share of a hit that lands on a creature in the air. Zero: this kind of damage never reaches the sky (no weapon of the type may aim up).")]
        [Range(0f, 1f)] public float Air;

        [Tooltip("True: a splash of this type is a blast, a pressure wave from one point. A huddled pack shelters from it (HuddleSpec); an arc that jumps or a cloud does not press and is taken in full.")]
        public bool Blast;

        [Tooltip("One line for the rules page: why the row is what it is.")]
        public string Reason;
    }
}
