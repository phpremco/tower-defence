using System.Collections.Generic;

namespace Game.Bosses
{
    /// <summary>
    /// S5 P2 (ruling 178, layer B): the hunt burrow of a burrowing boss on a level with known spots, as plain arithmetic.
    /// When a burrow comes due on the road, its weak point was not broken and no spot lies in its reach, it dives for the
    /// gun that hurt it most, but only inside the stretch of road it may come up in: from the gate behind it plus the
    /// clearance to the next STANDING gate minus the clearance, and never further ahead than the reach its last window
    /// left it. So a hunt never carries it past a gate that holds, and it may go back inside the stretch.
    /// </summary>
    public static class HuntBurrow
    {
        /// <summary>How many guns are tried, best first, before it gives the hunt up and roars.</summary>
        public const int Tries = 3;

        /// <summary>The stretch of its road (road covered, from and to) a hunt may end in; empty when <c>to &lt; from</c>.</summary>
        /// <param name="progress">Road it has covered.</param>
        /// <param name="gateBehind">Road covered at the last gate of the level at or behind it, standing or fallen; negative without one.</param>
        /// <param name="nextStandingGate">Road covered at the first standing gate ahead of it, or infinity.</param>
        /// <param name="clearance">Road it keeps between where it stands and a gate.</param>
        /// <param name="reachAhead">The most road ahead it may come up, after its last window (<see cref="BurrowTarget.ReachAhead"/>).</param>
        /// <param name="roadLength">The length of its road.</param>
        public static void Stretch(float progress, float gateBehind, float nextStandingGate, float clearance, float reachAhead, float roadLength, out float from, out float to)
        {
            from = gateBehind >= 0f ? gateBehind + clearance : 0f;
            to = nextStandingGate - clearance;
            float most = progress + reachAhead;
            to = to < most ? to : most;
            to = to < roadLength ? to : roadLength;
        }

        /// <summary>
        /// The guns it may hunt, best first: those with damage done whose point on its road lies inside the stretch, by the
        /// damage they did (the first listed wins a tie), at most <see cref="Tries"/>. Indices into the lists given.
        /// </summary>
        public static void Ranked(IReadOnlyList<float> roadPoints, IReadOnlyList<float> damage, float from, float to, List<int> into)
        {
            into.Clear();
            if (to < from)
            {
                return;
            }

            for (int i = 0; i < roadPoints.Count; i++)
            {
                if (damage[i] <= 0f || roadPoints[i] < from || roadPoints[i] > to)
                {
                    continue;
                }

                int at = into.Count;
                while (at > 0 && damage[into[at - 1]] < damage[i])
                {
                    at--;
                }

                if (at < Tries)
                {
                    into.Insert(at, i);
                    if (into.Count > Tries)
                    {
                        into.RemoveAt(Tries);
                    }
                }
            }
        }
    }
}
