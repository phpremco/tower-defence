using System;

namespace Game.Balance
{
    /// <summary>
    /// What a blast is worth on a pack that huddles (C3, the Shiverling; the game's side is <c>Game.Combat.HuddleSpec</c>).
    /// Only a plan that reads what each gun is worth on each creature prices it (<see cref="LevelInput.ReadsFamilies"/>),
    /// as it does the family table: the pack costs a defence nothing that brought the right gun.
    /// </summary>
    public static class HuddleRule
    {
        /// <summary>
        /// Share of a blast that lands on the creatures of a group, on average along the road: the creature's blast share
        /// once its pack walks close enough, in full for a group too small or too loose, and a straight line between.
        /// </summary>
        /// <param name="gapCells">Cells of road between two creatures of the group.</param>
        public static float BlastFactor(EnemyStats enemy, int count, float gapCells)
        {
            if (!enemy.Huddles || count <= enemy.HuddleMates)
            {
                return 1f;
            }

            float around = gapCells > 0f ? 2f * enemy.HuddleRadius / gapCells : float.PositiveInfinity;
            return 1f - (1f - enemy.HuddleBlastShare) * Math.Min(1f, around / enemy.HuddleMates);
        }
    }
}
