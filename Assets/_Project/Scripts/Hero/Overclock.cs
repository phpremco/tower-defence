using Game.Combat;
using UnityEngine;

namespace Game.Hero
{
    /// <summary>
    /// The hero's Overclock (C3-F8): for some seconds every standing gun and base turret within his reach fires faster. It
    /// uses what a lightning strike does to a gun that feeds on it (<see cref="IChargeable.Overcharge"/>), so the rate, the
    /// clock and the glow are one rule: using it again starts the clock anew and never adds up, and on a gun a strike
    /// already feeds the stronger of the two holds. Whatever bars the road (a gate, the base, the hero) and wrecks are left
    /// alone, and a silenced or frozen gun stays silent while its seconds run.
    /// Plain statics over the structure registry, as <see cref="FieldRepair"/>, so the question the HUD asks allocates nothing.
    /// </summary>
    public static class Overclock
    {
        /// <summary>True for a standing gun or base turret within the radius.</summary>
        public static bool Reaches(IStructure structure, Vector3 position, float radius)
        {
            if (structure == null || !structure.IsAlive || structure.BlocksGround || structure.IsBase || !(structure is IChargeable))
            {
                return false;
            }

            float dx = structure.Position.x - position.x;
            float dz = structure.Position.z - position.z;
            return dx * dx + dz * dz <= radius * radius;
        }

        /// <summary>True when at least one gun is in reach: the ability only cools down when this holds.</summary>
        public static bool HasWork(StructureRegistry structures, Vector3 position, float radius)
        {
            for (int i = 0; structures != null && i < structures.Count; i++)
            {
                if (Reaches(structures[i], position, radius))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Speeds up every gun in reach by <paramref name="rateBonus"/> (a half: half as fast again) and returns how many it reached.</summary>
        public static int Apply(StructureRegistry structures, Vector3 position, float radius, float rateBonus, float seconds)
        {
            int count = 0;
            for (int i = 0; structures != null && i < structures.Count; i++)
            {
                if (Reaches(structures[i], position, radius))
                {
                    ((IChargeable)structures[i]).Overcharge(1f + rateBonus, seconds);
                    count++;
                }
            }

            return count;
        }
    }
}
