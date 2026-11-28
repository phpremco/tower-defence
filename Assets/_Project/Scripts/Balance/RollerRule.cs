using System;

namespace Game.Balance
{
    /// <summary>
    /// The arithmetic of a roller that travels with the creatures towards the base (the Lava Ball, the R.A.T.; S5 3.5
    /// and 3.6). Both drive the same way as what they hurt, so a creature is touched for as long as the roller needs to
    /// overtake it: its width over the difference of the two speeds, not over their sum. A roller that is no faster
    /// than a creature never overtakes it; one that keeps a creature's pace touches it for as long as the escort lasts.
    /// </summary>
    public static class RollerRule
    {
        /// <summary>
        /// Seconds a roller touches one creature it overtakes: twice its contact radius over the speed it closes at.
        /// Infinite when it is not the faster of the two (it never gets past, or never reaches it).
        /// </summary>
        public static float ContactSeconds(float radius, float rollerSpeed, float creatureSpeed)
        {
            float closing = rollerSpeed - creatureSpeed;
            return radius > 0f && closing > 0f ? 2f * radius / closing : float.PositiveInfinity;
        }

        /// <summary>
        /// Damage a roller does to one creature it overtakes, before armour: its damage a second over the contact.
        /// Zero for a roller that does no damage. Infinite when it is not the faster of the two (it keeps the creature's
        /// company for as long as both are on the road): the caller caps that by the time the two share.
        /// </summary>
        public static float PassDamage(float damagePerSecond, float radius, float rollerSpeed, float creatureSpeed) =>
            damagePerSecond <= 0f ? 0f : damagePerSecond * ContactSeconds(radius, rollerSpeed, creatureSpeed);

        /// <summary>
        /// Creatures of a file a roller reaches before the road ends: it starts <paramref name="gap"/> cells behind the
        /// file's tail, closes at the difference of the speeds and has the seconds its own road takes.
        /// </summary>
        /// <param name="spacing">Cells between two creatures of the file.</param>
        /// <param name="road">Cells of road the roller has left when it starts.</param>
        public static int Reached(int count, float spacing, float gap, float road, float rollerSpeed, float creatureSpeed)
        {
            float closing = rollerSpeed - creatureSpeed;
            if (count <= 0 || closing <= 0f || rollerSpeed <= 0f)
            {
                return 0;
            }

            float gained = closing * (road / rollerSpeed) - Math.Max(0f, gap);
            if (gained < 0f)
            {
                return 0;
            }

            return spacing > 0f ? Math.Min(count, 1 + (int)Math.Floor(gained / spacing)) : count;
        }
    }
}
