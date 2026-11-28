using UnityEngine;

namespace Game.Bosses
{
    /// <summary>
    /// The places a burrowing boss may surface (S5 3.8, decision D6): the level's rocks and cracks, which stand on the
    /// map from wave 1 so "build where it comes up" is a plan. Built once per fight from the level's spots and the
    /// boss's own road: each spot gets the road length at which the road passes it, and a spot that is not beside that
    /// road is left out. <see cref="BurrowTarget"/> then only compares numbers: no search and no delegate per burrow.
    /// </summary>
    public sealed class BurrowSpots
    {
        private readonly Vector3[] _positions;
        private readonly float[] _progress;

        private BurrowSpots(Vector3[] positions, float[] progress, int count, float roadLength)
        {
            _positions = positions;
            _progress = progress;
            Count = count;
            RoadLength = roadLength;
        }

        /// <summary>Spots beside the boss's road, in the order the road passes them.</summary>
        public int Count { get; }

        public float RoadLength { get; }

        public Vector3 PositionOf(int index) => _positions[index];

        /// <summary>Road covered from the road's start to where it passes this spot.</summary>
        public float ProgressOf(int index) => _progress[index];

        /// <summary>
        /// Lays the level's spots along a road. A spot further than <paramref name="besideRoad"/> cells from the road is
        /// another road's and is dropped; the rest are sorted by the road length at which the road passes them.
        /// </summary>
        public static BurrowSpots Along(Vector3[] road, Vector3[] spots, float besideRoad)
        {
            int capacity = spots != null ? spots.Length : 0;
            var positions = new Vector3[capacity];
            var progress = new float[capacity];
            int count = 0;
            float length = Length(road);
            for (int i = 0; i < capacity; i++)
            {
                float along = Project(road, spots[i], out float off);
                if (off > besideRoad)
                {
                    continue;
                }

                // Insertion keeps the few spots of a level sorted as they are added.
                int at = count;
                while (at > 0 && progress[at - 1] > along)
                {
                    progress[at] = progress[at - 1];
                    positions[at] = positions[at - 1];
                    at--;
                }

                progress[at] = along;
                positions[at] = spots[i];
                count++;
            }

            return new BurrowSpots(positions, progress, count, length);
        }

        private static float Length(Vector3[] road)
        {
            float length = 0f;
            for (int i = 1; road != null && i < road.Length; i++)
            {
                length += Flat(road[i] - road[i - 1]).magnitude;
            }

            return length;
        }

        // The road length at the point of the road nearest the spot, and how far the spot is from it.
        private static float Project(Vector3[] road, Vector3 spot, out float off)
        {
            off = float.PositiveInfinity;
            float best = 0f;
            float walked = 0f;
            for (int i = 1; road != null && i < road.Length; i++)
            {
                Vector3 leg = Flat(road[i] - road[i - 1]);
                float legLength = leg.magnitude;
                float t = legLength > 0.0001f ? Mathf.Clamp01(Vector3.Dot(Flat(spot - road[i - 1]), leg) / (legLength * legLength)) : 0f;
                float distance = Flat(spot - (road[i - 1] + leg * t)).magnitude;
                if (distance < off)
                {
                    off = distance;
                    best = walked + legLength * t;
                }

                walked += legLength;
            }

            return best;
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
