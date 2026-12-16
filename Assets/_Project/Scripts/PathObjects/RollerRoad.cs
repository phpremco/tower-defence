using System.Collections.Generic;
using Game.Combat;
using UnityEngine;

namespace Game.PathObjects
{
    /// <summary>
    /// A roller's own road as a line it can measure creatures on (S5 3.6, the R.A.T.). A creature's
    /// <see cref="ITargetable.DistanceToGoal"/> is the length of that creature's own route, which may be another road, a
    /// nest's spur or the second row of a wide road, so it cannot be compared with the roller's road left. The roller
    /// therefore lays each creature near it on its own road: the road length still ahead of the point of the road
    /// nearest the creature, and how far beside the road the creature is. A creature that is not in the roller's lane
    /// is another road's and never its leader. Plain arithmetic without a scene; measured once per placed roller.
    /// </summary>
    public sealed class RollerRoad
    {
        private const float MinLegLength = 0.0001f;

        private Vector3[] _road;

        /// <summary>Flat length of the whole road.</summary>
        public float Length { get; private set; }

        /// <summary>Takes the road a placed roller follows (a pooled object placed again takes its new one).</summary>
        public void Reset(Vector3[] road)
        {
            _road = road;
            Length = 0f;
            for (int i = 1; road != null && i < road.Length; i++)
            {
                Length += Flat(road[i] - road[i - 1]).magnitude;
            }
        }

        /// <summary>
        /// Road still ahead, to the road's end, of the point of this road nearest <paramref name="point"/>.
        /// </summary>
        /// <param name="off">How far the point is from the road, flat.</param>
        public float ToGoal(Vector3 point, out float off)
        {
            off = float.PositiveInfinity;
            float best = 0f;
            float walked = 0f;
            for (int i = 1; _road != null && i < _road.Length; i++)
            {
                Vector3 leg = Flat(_road[i] - _road[i - 1]);
                float legLength = leg.magnitude;
                float t = legLength > MinLegLength ? Mathf.Clamp01(Vector3.Dot(Flat(point - _road[i - 1]), leg) / (legLength * legLength)) : 0f;
                float distance = Flat(point - (_road[i - 1] + leg * t)).magnitude;
                if (distance < off)
                {
                    off = distance;
                    best = walked + legLength * t;
                }

                walked += legLength;
            }

            return Length - best;
        }

        /// <summary>
        /// The road still ahead of the foremost of these creatures that walks in the roller's lane, measured on the
        /// roller's own road, or <see cref="RollerDrive.NoLeader"/> when none of them does.
        /// </summary>
        /// <param name="near">The creatures within the roller's pace range (the caller's buffer).</param>
        /// <param name="lane">Cells beside the road within which a creature is on this road: the roller's contact radius.</param>
        public float LeaderToGoal(List<ITargetable> near, float lane)
        {
            float leader = RollerDrive.NoLeader;
            bool any = false;
            for (int i = 0; i < near.Count; i++)
            {
                float toGoal = ToGoal(near[i].Position, out float off);
                if (off > lane || (any && toGoal >= leader))
                {
                    continue;
                }

                leader = toGoal;
                any = true;
            }

            return leader;
        }

        /// <summary>
        /// Round FIX1 (Remco 2026-12-15, C2_01: "the R.A.T. sits in the base"): a roller's road ends at the base, and the
        /// last stretch of the main road runs under the base model, so a roller that parks at its road's end parked inside
        /// the base. This cuts the road where it first comes onto the covered ground, at the last free point before it:
        /// the waypoints before that point are kept as they are and that point becomes the last one. A road that never
        /// reaches covered ground is returned as it is; one that starts on it ends where the roller stands.
        /// </summary>
        /// <param name="route">The road's waypoints.</param>
        /// <param name="start">Where the roller stands.</param>
        /// <param name="next">The waypoint it heads for first.</param>
        /// <param name="covered">True for a ground point the roller must not stand on (the base's footprint and its margin).</param>
        /// <param name="step">How far apart the road is looked at, in metres.</param>
        public static Vector3[] StopShortOf(Vector3[] route, Vector3 start, int next, System.Func<Vector3, bool> covered, float step)
        {
            if (route == null || route.Length == 0 || covered == null || step <= 0f)
            {
                return route;
            }

            Vector3 from = start;
            for (int i = Mathf.Max(0, next); i < route.Length; i++)
            {
                Vector3 to = route[i];
                int samples = Mathf.Max(1, Mathf.CeilToInt(Flat(to - from).magnitude / step));
                for (int s = i == next ? 0 : 1; s <= samples; s++)
                {
                    if (!covered(Vector3.Lerp(from, to, s / (float)samples)))
                    {
                        continue;
                    }

                    var cut = new Vector3[i + 1];
                    System.Array.Copy(route, cut, i);
                    cut[i] = s == 0 ? from : Vector3.Lerp(from, to, (s - 1) / (float)samples);
                    return cut;
                }

                from = to;
            }

            return route;
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
