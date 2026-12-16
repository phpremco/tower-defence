using Game.Core;

namespace Game.Combat
{
    /// <summary>
    /// The one place a hit lands on a target (round 67): every damage source in the game (a tower's shot, the hero's blow
    /// or shockwave, a drone's shot, a mine, a lava ball) comes through here with its <see cref="DamageProfile"/> from the
    /// combat rules. The factor for the target's family (round 87) and the share for its layer are taken here, on the
    /// creature actually hit (a blast that catches a flyer and a walker lands on each at its own share), and the armour
    /// share travels on to the creature's armour pool through <see cref="ISourcedTarget"/>.
    /// A damage type that bypasses armour (S5 decision D3, the Railgun's slug) is the one rule beside the shares: its
    /// hit is sent to the body with the pool untouched (<see cref="ArmourFactorOf"/>).
    /// </summary>
    public static class Hits
    {
        /// <param name="profile">What the weapon's hits are worth against armour and in the air (its definition's Profile).</param>
        /// <param name="splash">True for a blast that caught the target (it reaches a hidden boss in part), false for an aimed blow.</param>
        public static void Deal(ITargetable target, float damage, DamageProfile profile, object source = null, bool splash = true)
        {
            CreatureFamily family = target is IFamilyMember member ? member.Family : CreatureFamily.None;
            damage *= profile.Against(target.Layer, family);
            if (splash && profile.IsBlast && target is IHuddled huddled)
            {
                damage *= huddled.BlastShare;
            }

            if (target is ISourcedTarget sourced)
            {
                sourced.TakeDamageFrom(damage, source, splash, ArmourFactorOf(profile));
                return;
            }

            target.TakeDamage(damage);
        }

        /// <summary>
        /// The one place a weapon's slow lands on a target (C2): the weapon's own speed factor, made deeper by its
        /// named chill exception for the target's family (<see cref="DamageProfile.ChillOn"/>: cold bites fire).
        /// </summary>
        public static void Chill(ITargetable target, float speedFactor, float seconds, DamageProfile profile)
        {
            CreatureFamily family = target is IFamilyMember member ? member.Family : CreatureFamily.None;
            target.ApplySlow(profile.ChillOn(family, speedFactor), seconds);
            if (speedFactor < 1f && seconds > 0f && target is IChillable body)
            {
                body.NoteChill(seconds);
            }
        }

        /// <summary>
        /// The armour factor a hit of this profile lands with: its share on a pool, or <see cref="Health.IgnoreArmour"/>
        /// when the damage type bypasses armour, so the pool is neither chipped nor in the way. Everything that lands
        /// or prices a hit on a <see cref="Health"/> reads this (the game here, the role matrix and the stream duel).
        /// </summary>
        public static float ArmourFactorOf(DamageProfile profile) => profile.BypassesArmour ? Health.IgnoreArmour : profile.Armour;
    }
}
