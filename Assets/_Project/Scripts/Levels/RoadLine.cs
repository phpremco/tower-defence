using UnityEngine;

namespace Game.Levels
{
    /// <summary>The middle of a road as one line on the ground: how far along it a point lies, and the point that far along.</summary>
    public sealed class RoadLine
    {
        private const float MinLeg = 0.0001f;

        private readonly Vector3[] _points;

        public RoadLine(Vector3[] points)
        {
            _points = points ?? new Vector3[0];
            for (int i = 1; i < _points.Length; i++)
            {
                Length += Flat(_points[i] - _points[i - 1]).magnitude;
            }
        }

        public float Length { get; }

        /// <summary>The road length at the point of the road nearest <paramref name="at"/>, and how far off the road it is.</summary>
        public float Project(Vector3 at, out float off) => Project(at, 0f, float.PositiveInfinity, out off);

        /// <summary>The same for the stretch of the road between two lengths.</summary>
        public float Project(Vector3 at, float from, float to, out float off)
        {
            off = float.PositiveInfinity;
            float best = 0f;
            float walked = 0f;
            for (int i = 1; i < _points.Length; i++)
            {
                Vector3 leg = Flat(_points[i] - _points[i - 1]);
                float length = leg.magnitude;
                float first = Mathf.Max(0f, from - walked);
                float last = Mathf.Min(length, to - walked);
                if (first <= last)
                {
                    float along = length > MinLeg ? Mathf.Clamp(Vector3.Dot(Flat(at - _points[i - 1]), leg) / length, first, last) : 0f;
                    float distance = Flat(at - Along(i, along, length)).magnitude;
                    if (distance < off)
                    {
                        off = distance;
                        best = walked + along;
                    }
                }

                walked += length;
            }

            return best;
        }

        /// <summary>The point a length along the road, and the direction of the leg it lies on (at a turn, the leg into it).</summary>
        public Vector3 At(float progress, out Vector3 heading)
        {
            heading = Vector3.forward;
            float left = Mathf.Max(0f, progress);
            for (int i = 1; i < _points.Length; i++)
            {
                float length = Flat(_points[i] - _points[i - 1]).magnitude;
                if (length <= MinLeg)
                {
                    continue;
                }

                heading = Flat(_points[i] - _points[i - 1]) / length;
                if (left <= length)
                {
                    return Along(i, left, length);
                }

                left -= length;
            }

            return _points.Length > 0 ? Flat(_points[_points.Length - 1]) : Vector3.zero;
        }

        private Vector3 Along(int leg, float distance, float length) =>
            Vector3.Lerp(Flat(_points[leg - 1]), Flat(_points[leg]), length > MinLeg ? distance / length : 0f);

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
