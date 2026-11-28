using System.Collections.Generic;
using Game.Combat;
using UnityEngine;

namespace Game.Hero
{
    /// <summary>
    /// The hero's Field Repair (S5 3.7, decision D9): one burst, on a button, only where he stands. The gate (or base)
    /// he guards gets a share of its health back and every standing gun and base turret within his reach a share of its
    /// own. It is not a second repair drone: the drone is slow, automatic and everywhere; this is instant, costs a
    /// cooldown and coins, and never raises a wreck (that stays the crew's and the player's work). On the guns it
    /// heals and nothing else (<see cref="IMendable"/>): it does not thaw a frozen gun or burn vines off one, so it is
    /// no answer to a boss's freeze or overgrowth. The gate he guards is repaired as the gate repair it replaces
    /// always repaired it (<see cref="IGuardable.Restore"/>).
    /// Plain statics over the structure registry, without a list of their own and without a scene, so the "is there
    /// anything to mend" question the HUD asks every frame allocates nothing.
    /// </summary>
    public static class FieldRepair
    {
        /// <summary>
        /// True for a structure the burst mends beside the guarded one: a standing gun or base turret within the radius
        /// that is below its full health (a whole gun that is frozen or overgrown is no work for it). Whatever bars the road (a gate, the base, the hero himself) is left out here:
        /// the gate he guards is mended at its own share, another gate is another post's.
        /// </summary>
        public static bool Mends(IStructure structure, Vector3 position, float radius, IGuardable guarded)
        {
            if (structure == null || !structure.IsAlive || structure.BlocksGround || structure.IsBase || ReferenceEquals(structure, guarded))
            {
                return false;
            }

            if (!(structure is IMendable mendable) || !mendable.CanMend)
            {
                return false;
            }

            float dx = structure.Position.x - position.x;
            float dz = structure.Position.z - position.z;
            return dx * dx + dz * dz <= radius * radius;
        }

        /// <summary>
        /// True when the burst would give anything back here: the guarded structure or any gun in reach is hurt and
        /// standing. The ability is only paid for and only cools down when this holds.
        /// </summary>
        public static bool HasWork(StructureRegistry structures, Vector3 position, float radius, IGuardable guarded)
        {
            if (guarded != null && guarded.CanRestore)
            {
                return true;
            }

            for (int i = 0; structures != null && i < structures.Count; i++)
            {
                if (Mends(structures[i], position, radius, guarded))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The burst: the guarded structure gets <paramref name="guardedShare"/> of its full health back and every gun
        /// in reach <paramref name="structureShare"/> of its own, at once. Returns how many structures it mended.
        /// </summary>
        /// <param name="mended">Filled with the guns that were mended (not the guarded structure), for one weld beam each; the caller's, reused. May be null.</param>
        public static int Apply(StructureRegistry structures, Vector3 position, float radius, float guardedShare, float structureShare, IGuardable guarded, List<IStructure> mended)
        {
            mended?.Clear();
            int count = 0;
            if (guarded != null && guarded.CanRestore && guardedShare > 0f)
            {
                guarded.Restore(guardedShare);
                count++;
            }

            for (int i = 0; structures != null && structureShare > 0f && i < structures.Count; i++)
            {
                IStructure structure = structures[i];
                if (!Mends(structure, position, radius, guarded))
                {
                    continue;
                }

                ((IMendable)structure).Mend(structureShare);
                mended?.Add(structure);
                count++;
            }

            return count;
        }
    }
}
