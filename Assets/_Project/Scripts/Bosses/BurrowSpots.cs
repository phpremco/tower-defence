using System.Collections.Generic;
using Game.Levels;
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
        /// The places a level's boss stands after a burrow, in road order (S5 M7b): what the plan reaches for is where it
        /// will stand, index for index the landing.
        /// </summary>
        public static BurrowSpots Of(BurrowLandings landings)
        {
            IReadOnlyList<BurrowLanding> all = landings.All;
            var positions = new Vector3[all.Count];
            var progress = new float[all.Count];
            for (int i = 0; i < all.Count; i++)
            {
                positions[i] = all[i].Stand;
                progress[i] = all[i].Progress;
            }

            return new BurrowSpots(positions, progress, all.Count, landings.Road.Length);
        }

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
            var line = new RoadLine(road);
            for (int i = 0; i < capacity; i++)
            {
                float along = line.Project(spots[i], out float off);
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

            return new BurrowSpots(positions, progress, count, line.Length);
        }
    }
}
