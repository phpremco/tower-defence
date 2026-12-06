using System.Collections.Generic;
using Game.Levels;
using UnityEngine;

namespace Game.Bosses
{
    /// <summary>
    /// A burrowing boss's way out of the ground before a weak-point window (S5 M7b): from where its trip under the ground
    /// ends, out of the hole just ahead of it, to where it stands exposed. It is the boss's own position on every frame:
    /// its clip carries it along the first part, the rest it walks. Plain geometry: nothing here knows a view.
    /// </summary>
    public sealed class BurrowRise
    {
        private const float MinWay = 0.01f;

        private readonly List<Vector3> _way;
        private readonly float _travel;

        private BurrowRise(List<Vector3> way, Vector3 hole, Vector3 facing, Vector3 heading, float travel)
        {
            _way = way;
            _travel = travel;
            Hole = hole;
            Facing = facing;
            Heading = heading;
            Length = BossGeometry.PathLength(way);
            Carried = Mathf.Min(travel, Length);
        }

        /// <summary>Where it comes up: its position from the end of its trip until its clip carries it on.</summary>
        public Vector3 Start => _way[0];

        /// <summary>Where the ground breaks open, its clip's anchor ahead of <see cref="Start"/>.</summary>
        public Vector3 Hole { get; }

        /// <summary>Where it stands exposed, on its road.</summary>
        public Vector3 Stand => _way[_way.Count - 1];

        /// <summary>The way it faces as it comes up.</summary>
        public Vector3 Facing { get; }

        /// <summary>The way its road runs where it stands.</summary>
        public Vector3 Heading { get; }

        public float Length { get; }

        /// <summary>The part of the way its clip carries it; the rest it walks.</summary>
        public float Carried { get; }

        /// <summary>
        /// Out of a hole towards the landing: out of its rock, or without one out of the road behind the landing, so the
        /// clip ends where it must stand.
        /// </summary>
        /// <param name="anchor">World units from its position to the hole its clip breaks out of.</param>
        /// <param name="travel">World units its clip carries it.</param>
        public static BurrowRise At(in BurrowLanding landing, RoadLine road, float anchor, float travel)
        {
            if (landing.Rock.HasValue)
            {
                Vector3 way = BossGeometry.Flat3(landing.Stand - landing.Rock.Value);
                Vector3 towards = way.magnitude > MinWay ? way.normalized : landing.Heading;
                return From(landing.Rock.Value - towards * anchor, landing.Stand, landing.Heading, anchor, travel);
            }

            return From(road.At(landing.Progress - travel, out _), landing.Stand, landing.Heading, anchor, travel);
        }

        /// <summary>Straight from where it is to where it must stand.</summary>
        public static BurrowRise From(Vector3 start, Vector3 stand, Vector3 heading, float anchor, float travel) =>
            Along(new List<Vector3> { BossGeometry.Flat3(start), BossGeometry.Flat3(stand) }, heading, anchor, travel);

        /// <summary>Along a way that leads round what stands between.</summary>
        public static BurrowRise Along(List<Vector3> way, Vector3 heading, float anchor, float travel)
        {
            Vector3 first = BossGeometry.Flat3(way[1] - way[0]);
            Vector3 facing = first.magnitude > MinWay ? first.normalized : heading;
            return new BurrowRise(way, way[0] + facing * anchor, facing, heading, travel);
        }

        /// <summary>
        /// Its position when its clip has carried its body this far (world units of the clip's own travel). On a way
        /// shorter than the clip's travel the same clip covers less ground.
        /// </summary>
        public Vector3 CarriedTo(float clipTravel) =>
            _travel > 0f ? BossGeometry.PointAlong(_way, Carried * Mathf.Clamp01(clipTravel / _travel), out _) : Start;

        /// <summary>Its position and heading a share (0 to 1) through the walk after its clip, turning onto its road.</summary>
        public Vector3 WalkedTo(float share, out Vector3 heading)
        {
            Vector3 at = BossGeometry.PointAlong(_way, Mathf.Lerp(Carried, Length, share), out Vector3 along);
            Vector3 from = Length > MinWay ? along : Facing;
            heading = Quaternion.Euler(0f, Vector3.SignedAngle(from, Heading, Vector3.up) * share, 0f) * from;
            return at;
        }
    }
}
