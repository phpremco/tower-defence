namespace Game.Bosses
{
    /// <summary>
    /// Where a burrowing boss surfaces (S5 3.8, decision D6), as plain arithmetic over the fight's
    /// <see cref="BurrowSpots"/>. It surfaces only on the level's known spots, forward only, between a least and a most
    /// distance ahead on its own road. How hard the player hit the weak point after the previous surfacing
    /// (<see cref="WeakPointWindow.Break"/>) shortens that reach step by step and, when the window was broken, cancels
    /// the burrow: the breach is a fight, never a script. The last burrow may pass the gates onto the second line,
    /// with a long telegraph, unless the window before it was broken: then it stays inside the zone.
    /// A plan that walks says why (S5 P2): a broken window (<see cref="BurrowPlan.Walk"/>) or no spot in its reach
    /// (<see cref="BurrowPlan.NoSpot"/>).
    /// </summary>
    public static class BurrowTarget
    {
        /// <param name="progress">Road the boss has covered on its own road, from the road's start.</param>
        /// <param name="last">True for the burrow at its lowest health share.</param>
        /// <param name="windowBreak">How far the weak point was broken in the window before this burrow, 0 to 1 (zero before the first burrow).</param>
        /// <param name="lastGateProgress">Road covered at the last gate of the boss's road; a spot beyond it is past the gates.</param>
        /// <param name="windowOffered">
        /// S5 M6c: false while no weak-point window has opened in this fight (every burrow before this one was cancelled
        /// for want of a spot ahead). Then the last burrow stays in front of the gates too: the players never had the
        /// window in which to earn that, and a breach they could not influence is a loss, not a fight (decision D6).
        /// </param>
        /// <param name="nextGateProgress">
        /// S5 M7b, P2: road covered at the first gate still STANDING ahead of the boss (a fallen gate stops no burrow);
        /// infinity without one. Only the last burrow that passes the gates comes up beyond it.
        /// </param>
        public static BurrowPlan Plan(BurrowSpots spots, float progress, bool last, float windowBreak, float lastGateProgress, in BurrowReach reach, bool windowOffered = true, float nextGateProgress = float.PositiveInfinity)
        {
            if (spots == null || spots.Count == 0 || windowBreak >= 1f)
            {
                return BurrowPlan.Walk;
            }

            if (last && reach.LastSurfacesPastGates && windowBreak <= 0f && windowOffered)
            {
                int beyond = FirstBeyond(spots, lastGateProgress, progress);
                if (beyond >= 0)
                {
                    return new BurrowPlan(beyond, true, reach.LastTelegraphSeconds);
                }
            }

            float most = progress + ReachAhead(reach, windowBreak);
            // The last burrow of a fight whose window was hit at all stays in front of the gates: the player earned that.
            if (last && (windowBreak > 0f || !windowOffered) && lastGateProgress < most)
            {
                most = lastGateProgress;
            }

            most = most < nextGateProgress ? most : nextGateProgress;
            int spot = FurthestWithin(spots, progress + reach.MinAhead, most);
            return spot < 0 ? BurrowPlan.NoSpot : new BurrowPlan(spot, spots.ProgressOf(spot) > lastGateProgress, reach.TelegraphSeconds);
        }

        /// <summary>
        /// The most cells ahead it may surface after a window broken this far: the whole reach untouched, the least
        /// reach just short of broken, in <see cref="BurrowReach.BreakSteps"/> equal steps so the player sees each one.
        /// </summary>
        public static float ReachAhead(in BurrowReach reach, float windowBreak)
        {
            if (windowBreak <= 0f)
            {
                return reach.MaxAhead;
            }

            int steps = reach.BreakSteps < 1 ? 1 : reach.BreakSteps;
            int taken = (int)(windowBreak * steps);
            taken = taken > steps ? steps : taken;
            return reach.MaxAhead - (reach.MaxAhead - reach.MinAhead) * taken / steps;
        }

        /// <summary>
        /// S5 decisions (2026-11-28): it keeps its tower throw on a known spot. The gun it throws there is the one
        /// nearest where it comes up, within <paramref name="reach"/> on the ground; -1 when none stands that near.
        /// </summary>
        public static int NearestWithin(System.Collections.Generic.IReadOnlyList<UnityEngine.Vector3> guns, UnityEngine.Vector3 spot, float reach)
        {
            int found = -1;
            float best = reach * reach;
            for (int i = 0; i < guns.Count; i++)
            {
                float dx = guns[i].x - spot.x;
                float dz = guns[i].z - spot.z;
                float distance = dx * dx + dz * dz;
                if (distance <= best)
                {
                    best = distance;
                    found = i;
                }
            }

            return found;
        }

        // The spot furthest along within the stretch: it travels as far as it may, like the burrow it replaces.
        private static int FurthestWithin(BurrowSpots spots, float from, float to)
        {
            int found = -1;
            for (int i = 0; i < spots.Count; i++)
            {
                float at = spots.ProgressOf(i);
                if (at >= from && at <= to)
                {
                    found = i;
                }
            }

            return found;
        }

        // The first spot beyond the last gate: the rock at the head of the second line. Forward only, as every burrow.
        private static int FirstBeyond(BurrowSpots spots, float lastGateProgress, float progress)
        {
            for (int i = 0; i < spots.Count; i++)
            {
                float at = spots.ProgressOf(i);
                if (at > lastGateProgress && at > progress)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
