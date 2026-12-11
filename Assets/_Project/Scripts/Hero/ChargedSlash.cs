using UnityEngine;

namespace Game.Hero
{
    /// <summary>
    /// The numbers of a Charged Slash (C2-F5b), as plain functions so they can be tested without a scene: how far a
    /// charge has come, what a blow at that charge deals, and whether a creature stands in the arc the blade sweeps.
    /// The damage climbs evenly from the definition's minimum share at the start of the charge to the whole at full
    /// charge and stays there; holding on gives nothing more.
    /// </summary>
    public static class ChargedSlash
    {
        // A creature closer than this (in world units, on the ground) stands on the hero's feet: in every arc.
        private const float OnTheSpot = 0.01f;

        /// <summary>The share of the full charge after this many seconds of charging, from zero to one.</summary>
        public static float Share(HeroAbilityDefinition ability, float chargedSeconds) =>
            ability.ChargeSeconds > 0f ? Mathf.Clamp01(chargedSeconds / ability.ChargeSeconds) : 1f;

        /// <summary>The damage of a blow released at this share of the full charge.</summary>
        public static float DamageAt(HeroAbilityDefinition ability, float share) =>
            ability.Damage * Mathf.Lerp(ability.MinChargeShare, 1f, Mathf.Clamp01(share));

        /// <summary>True when the target stands within the arc the blow sweeps before the hero, on the ground plane.</summary>
        public static bool InArc(Vector3 from, Vector3 facing, Vector3 target, float arcDegrees)
        {
            Vector3 to = target - from;
            to.y = 0f;
            facing.y = 0f;
            if (arcDegrees >= 360f || to.sqrMagnitude < OnTheSpot || facing.sqrMagnitude < OnTheSpot)
            {
                return true;
            }

            return Vector3.Angle(facing, to) <= arcDegrees * 0.5f;
        }
    }
}
