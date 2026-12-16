using System.Collections.Generic;
using Game.Combat;
using UnityEngine;

namespace Game.Hero
{
    /// <summary>
    /// What each ability kind does, in one switch: plain static code instead of a class per ability, so it stays
    /// IL2CPP-safe and a new kind is one case here plus its values on the definition.
    /// </summary>
    public static class HeroAbilityEffects
    {
        /// <summary>True when the ability could do something here, apart from its cooldown and its price.</summary>
        public static bool CanApply(HeroAbilityDefinition ability, IGuardable guarded, bool standing) =>
            CanApply(ability, guarded, standing, Vector3.zero, null);

        /// <summary>As above, for an ability that reaches the structures around the hero (Field Repair).</summary>
        /// <param name="position">Where the hero stands.</param>
        /// <param name="structures">The level's structures, or null for a hero without them: the ability then sees only what he guards.</param>
        public static bool CanApply(HeroAbilityDefinition ability, IGuardable guarded, bool standing, Vector3 position, StructureRegistry structures)
        {
            switch (ability.Kind)
            {
                case HeroAbilityKind.FieldRepair:
                    // Done by hand like the gate repair, so he must stand at his post; and it is paid only when something
                    // is mended: the gate he guards or a standing gun in his reach.
                    return standing && FieldRepair.HasWork(structures, position, ability.Radius, guarded);
                case HeroAbilityKind.Overclock:
                    // Standing, so the guns round his post are the ones it counts on; without a gun in reach it would cool
                    // down for nothing.
                    return standing && Overclock.HasWork(structures, position, ability.Radius);
                case HeroAbilityKind.GateRepair:
                    // The repair is done by hand at the gate, so the hero must stand at a post that has one, and a wreck or
                    // an unhurt gate would take the money and the cooldown for nothing.
                    return standing && guarded != null && guarded.CanRestore;
                case HeroAbilityKind.ChargedSlash:
                    // Never used by a tap: it is charged by holding a button and released (Commander.ReleaseCharge, Slash).
                    return false;
                case HeroAbilityKind.Dash:
                    // Never used by a tap either: it rides on the order to fly to a post (Commander.MoveTo).
                    return false;
                default:
                    return true;
            }
        }

        /// <summary>Applies the ability at the hero's position. The buffer is the caller's, reused between calls.</summary>
        public static void Apply(HeroAbilityDefinition ability, Vector3 position, TargetRegistry targets, List<ITargetable> buffer, IGuardable guarded) =>
            Apply(ability, position, targets, buffer, guarded, null, null);

        /// <summary>As above, for an ability that reaches the structures around the hero (Field Repair).</summary>
        /// <param name="mended">Filled with the guns a Field Repair mended, for the view's weld beams; the caller's, reused. May be null.</param>
        public static void Apply(HeroAbilityDefinition ability, Vector3 position, TargetRegistry targets, List<ITargetable> buffer, IGuardable guarded, StructureRegistry structures, List<IStructure> mended)
        {
            switch (ability.Kind)
            {
                case HeroAbilityKind.FieldRepair:
                    FieldRepair.Apply(structures, position, ability.Radius, ability.Fraction, ability.StructureFraction, guarded, mended);
                    break;
                case HeroAbilityKind.Shockwave:
                    targets.FindInRadius(position, ability.Radius, ability.Targets, buffer);
                    for (int i = 0; i < buffer.Count; i++)
                    {
                        Hits.Deal(buffer[i], ability.Damage, ability.Profile);
                    }

                    break;
                case HeroAbilityKind.GateRepair:
                    guarded?.Restore(ability.Fraction);
                    break;
                case HeroAbilityKind.Overclock:
                    Overclock.Apply(structures, position, ability.Radius, ability.RateBonus, ability.Seconds);
                    break;
            }
        }

        /// <summary>
        /// Releases a Charged Slash (C2-F5b): one blow at the damage of its charge on every target of its layers within its
        /// reach and in the arc before the hero. The buffer is the caller's, reused between calls.
        /// </summary>
        /// <returns>How many targets the blow struck.</returns>
        public static int Slash(HeroAbilityDefinition ability, Vector3 position, Vector3 facing, float share, TargetRegistry targets, List<ITargetable> buffer)
        {
            targets.FindInRadius(position, ability.Radius, ability.Targets, buffer);
            float damage = ChargedSlash.DamageAt(ability, share);
            int struck = 0;
            for (int i = 0; i < buffer.Count; i++)
            {
                if (ChargedSlash.InArc(position, facing, buffer[i].Position, ability.ArcDegrees))
                {
                    Hits.Deal(buffer[i], damage, ability.Profile);
                    struck++;
                }
            }

            return struck;
        }
    }
}
