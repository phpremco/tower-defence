using System.Collections.Generic;
using UnityEngine;

namespace Game.Bosses
{
    /// <summary>
    /// Which guns the Frost Warden's freeze ring takes (round F9): the guns within its reach, the nearest first, at most a
    /// share of them (rounded down, but one when any gun is in reach) and never more than a cap. Remco's rule that an
    /// effect never switches off more than about a quarter of the defence is the share. Pure logic: the same guns in the
    /// same order give the same answer.
    /// </summary>
    public static class FreezeRing
    {
        private static readonly List<(int Id, float Distance)> InReach = new List<(int Id, float Distance)>(32);

        /// <summary>How many guns a ring freezes when this many stand in reach.</summary>
        public static int CountFor(int inReach, float share, int cap)
        {
            if (inReach <= 0 || share <= 0f || cap <= 0)
            {
                return 0;
            }

            return Mathf.Min(cap, Mathf.Max(1, Mathf.FloorToInt(share * inReach)));
        }

        /// <summary>The ids of the guns to freeze, nearest first (ties keep their input order).</summary>
        /// <param name="guns">Every gun that may be frozen now, with its distance to the boss.</param>
        public static int[] Pick(IReadOnlyList<(int Id, float Distance)> guns, float reach, float share, int cap)
        {
            InReach.Clear();
            for (int i = 0; i < guns.Count; i++)
            {
                if (guns[i].Distance <= reach)
                {
                    InReach.Add(guns[i]);
                }
            }

            int count = CountFor(InReach.Count, share, cap);
            var picked = new int[count];
            for (int n = 0; n < count; n++)
            {
                int best = 0;
                for (int i = 1; i < InReach.Count; i++)
                {
                    if (InReach[i].Distance < InReach[best].Distance)
                    {
                        best = i;
                    }
                }

                picked[n] = InReach[best].Id;
                InReach.RemoveAt(best);
            }

            return picked;
        }
    }
}
