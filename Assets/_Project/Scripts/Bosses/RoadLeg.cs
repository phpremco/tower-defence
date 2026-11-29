using UnityEngine;

namespace Game.Bosses
{
    /// <summary>
    /// The leg of a road that leaves a turn (S5 M6c): where a boss that is sent to a point on a turn can come up, since
    /// the road cell of a turn carries the direction of the leg into it.
    /// </summary>
    public static class RoadLeg
    {
        private const float MinLeg = 0.01f;

        /// <summary>
        /// The leg that leaves the waypoint nearest <paramref name="from"/>: where it starts, its direction on the ground
        /// and its length. False for the road's last waypoint or a road without legs.
        /// </summary>
        public static bool LeavingNearest(Vector3[] road, Vector3 from, out Vector3 start, out Vector3 heading, out float length)
        {
            start = from;
            heading = Vector3.forward;
            length = 0f;
            int nearest = -1;
            float best = float.PositiveInfinity;
            for (int i = 0; road != null && i < road.Length; i++)
            {
                float distance = BossGeometry.Flat3(road[i] - from).sqrMagnitude;
                if (distance < best)
                {
                    best = distance;
                    nearest = i;
                }
            }

            // Two waypoints on one cell make a leg without a direction: the next one that has a length is the leg.
            for (int i = nearest; i >= 0 && i + 1 < road.Length; i++)
            {
                Vector3 leg = BossGeometry.Flat3(road[i + 1] - road[i]);
                if (leg.magnitude > MinLeg)
                {
                    start = road[i];
                    heading = leg.normalized;
                    length = leg.magnitude;
                    return true;
                }
            }

            return false;
        }
    }
}
