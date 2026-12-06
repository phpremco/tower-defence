using System.Collections.Generic;

namespace Game.Bosses
{
    /// <summary>
    /// Where a burrow brings a burrowing boss up on a level with more than one ground road (ruling 193), as plain
    /// arithmetic. A burrow is a lane switch: it comes up on another road than the one it dove from, and only where the
    /// player can answer it, among guns that shoot ground (a gate adds to a place's worth but is never enough alone).
    /// On a road it has stood on it comes back where it left or further, never behind; it never comes up past a gate
    /// that still stands; and a dive carries it neither much nearer to the base nor far back. Where no such place exists
    /// on any other road there is no dive.
    /// </summary>
    public static class LaneSwitch
    {
        // Places on a road are single-precision sums of its legs: a stand exactly as far as the dive must not read as further.
        private const float StandRounding = 1e-3f;

        /// <summary>The stretch of a road (road covered, from and to) a landing may lie in; empty when <c>to &lt; from</c>.</summary>
        /// <param name="toGoal">How far the boss still has to the base from where it dives.</param>
        public static void Stretch(in LaneRoad road, float toGoal, in LaneRules rules, out float from, out float to)
        {
            float furthestBack = road.Length - (toGoal + rules.MaxLoss);
            float furthestOn = road.Length - (toGoal - rules.MaxGain);
            from = road.Floor > furthestBack ? road.Floor : furthestBack;
            to = road.Cap < furthestOn ? road.Cap : furthestOn;
            to = to < road.Length ? to : road.Length;
        }

        /// <summary>
        /// True when a place to stand on a road is no further from the base than a dive may carry it (ruling 207): the
        /// place it really comes to stand, after a gate's clearance or a gun's side has moved it, measured against where
        /// it really dives.
        /// </summary>
        /// <param name="toGoal">How far the boss still has to the base from where it dives.</param>
        public static bool HoldsGround(in LaneRoad road, float standProgress, float toGoal, in LaneRules rules) =>
            road.Length - standProgress <= toGoal + rules.MaxLoss + StandRounding;

        /// <summary>True when the gun answers a landing at a place on its road.</summary>
        public static bool Answers(in LaneAnchor gun, float progress, float reach)
        {
            float along = gun.Progress - progress;
            return along * along + gun.Off * gun.Off <= reach * reach;
        }

        /// <summary>
        /// The landing of a dive, or false when there is none. Of the other roads the one left longest ago (never stood on
        /// first) that has an answerable place wins; on it the place with the highest score, then the one nearest the gun
        /// that hurt the boss most, then the one furthest along.
        /// </summary>
        /// <param name="current">Index of the road it dives from: never a candidate.</param>
        /// <param name="toGoal">How far it still has to the base.</param>
        public static bool Pick(IReadOnlyList<LaneRoad> roads, int current, float toGoal, IReadOnlyList<LaneAnchor> guns, in LaneRules rules, out LaneLanding landing)
        {
            landing = default;
            // In its last cells before the base it has arrived: it no longer leaves.
            if (toGoal < rules.MaxGain)
            {
                return false;
            }

            bool found = false;
            float foundLeft = 0f;
            for (int r = 0; r < roads.Count; r++)
            {
                if (r == current || (found && roads[r].LastLeft >= foundLeft) || !Best(roads[r], r, toGoal, guns, rules, out LaneLanding best))
                {
                    continue;
                }

                landing = best;
                found = true;
                foundLeft = roads[r].LastLeft;
            }

            return found;
        }

        // The best place on one road: every gun's own point on the road and the end of the stretch are tried.
        private static bool Best(in LaneRoad road, int index, float toGoal, IReadOnlyList<LaneAnchor> guns, in LaneRules rules, out LaneLanding best)
        {
            best = default;
            Stretch(road, toGoal, rules, out float from, out float to);
            if (to < from)
            {
                return false;
            }

            float hurtMost = MostHurtAt(index, guns);
            bool found = false;
            float bestNear = 0f;
            for (int g = -1; g < guns.Count; g++)
            {
                if (g >= 0 && guns[g].Road != index)
                {
                    continue;
                }

                float at = g < 0 ? to : guns[g].Progress;
                at = at < from ? from : at > to ? to : at;
                int count = Count(index, guns, at, rules.AnswerReach);
                if (count < rules.MinGuns)
                {
                    continue;
                }

                bool gate = road.StandingGate >= at && road.StandingGate - at <= rules.GateReach;
                float score = count + (gate ? rules.GateWorth : 0f);
                float near = hurtMost < 0f ? 0f : (at > hurtMost ? at - hurtMost : hurtMost - at);
                bool better = !found || score > best.Score
                    || (score == best.Score && (near < bestNear || (near == bestNear && at > best.Progress)));
                if (better)
                {
                    best = new LaneLanding(index, at, count, score);
                    bestNear = near;
                    found = true;
                }
            }

            return found;
        }

        private static int Count(int road, IReadOnlyList<LaneAnchor> guns, float at, float reach)
        {
            int count = 0;
            for (int i = 0; i < guns.Count; i++)
            {
                if (guns[i].Road == road && Answers(guns[i], at, reach))
                {
                    count++;
                }
            }

            return count;
        }

        // Road covered at the gun of this road that hurt the boss most; negative when none did.
        private static float MostHurtAt(int road, IReadOnlyList<LaneAnchor> guns)
        {
            float at = -1f;
            float most = 0f;
            for (int i = 0; i < guns.Count; i++)
            {
                if (guns[i].Road == road && guns[i].Damage > most)
                {
                    most = guns[i].Damage;
                    at = guns[i].Progress;
                }
            }

            return at;
        }
    }
}
