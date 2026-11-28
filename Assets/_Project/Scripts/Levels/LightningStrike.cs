using Game.Combat;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// What a lightning strike does where it lands (S5, level 9): every standing gun within its radius falls silent for
    /// the seconds of the event, and a gun whose damage is of the feeding type is overcharged instead. Gates, the base
    /// and anything that is no gun are left alone; nothing loses health. Pure.
    /// </summary>
    public static class LightningStrike
    {
        /// <summary>Applies a strike at a point; returns how many guns it caught (silenced or fed).</summary>
        public static int Apply(StructureRegistry structures, LevelEvent lightning, Vector3 at, float cellSize)
        {
            float radius = lightning.Radius * cellSize;
            int caught = 0;
            for (int i = 0; i < structures.Count; i++)
            {
                IStructure structure = structures[i];
                if (!structure.IsAlive || structure.BlocksGround || structure.IsBase || !(structure is IChargeable gun))
                {
                    continue;
                }

                Vector3 way = structure.Position - at;
                way.y = 0f;
                if (way.sqrMagnitude > radius * radius)
                {
                    continue;
                }

                caught++;
                if (gun.DamageType == lightning.Feeds)
                {
                    gun.Overcharge(lightning.FeedRate, lightning.FeedSeconds);
                }
                else
                {
                    gun.Jam(lightning.Amount);
                }
            }

            return caught;
        }
    }
}
