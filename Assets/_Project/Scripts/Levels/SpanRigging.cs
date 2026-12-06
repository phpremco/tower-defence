using Game.Core;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// What makes a span read as a bridge from the play camera (S5 M7a): a lit pylon on each corner, cables slung
    /// between them over the deck, hangers and a parapet along each side. Three meshes, one per state: whole; warned
    /// (parapet stones gone, a cable snapped and hanging, a pylon leaning); fallen (no deck, leaning pylons, the cables
    /// hanging into the hole). Local x runs along the bridge, z across it; y = 0 is the road.
    /// </summary>
    public static class SpanRigging
    {
        public enum State
        {
            Whole = 0,
            Warned = 1,
            Fallen = 2,
        }

        /// <summary>The submeshes: stone, cable, lamp.</summary>
        public const int Submeshes = 3;

        private const int Stone = 0;
        private const int Cable = 1;
        private const int Lamp = 2;
        private const float PylonHeight = 2.3f;
        private const float PylonWidth = 0.5f;
        private const float PylonOut = 0.36f;
        private const float PylonPast = 0.3f;
        private const float CableRadius = 0.055f;
        private const float HangerRadius = 0.025f;
        private const float CableSag = 0.75f;
        private const float ParapetHeight = 0.42f;
        private const float ParapetWidth = 0.24f;
        private const float ParapetOut = 0.14f;
        private const int Stones = 7;
        private const int CablePoints = 9;
        private const float LeanWarned = 9f;
        private const float LeanFallen = 17f;

        /// <param name="halfLength">Half the length of the hole along the bridge.</param>
        /// <param name="halfRoad">Half the width of the road.</param>
        public static Mesh Build(State state, float halfLength, float halfRoad)
        {
            var builder = new PropMeshBuilder(Submeshes);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int end = -1; end <= 1; end += 2)
                {
                    Pylon(builder, end, side, halfLength, halfRoad, LeanOf(state, end, side), state == State.Fallen && end > 0 && side < 0);
                }

                if (state != State.Fallen)
                {
                    Parapet(builder, side, halfLength, halfRoad, state);
                }

                Cables(builder, side, halfLength, halfRoad, state);
            }

            return builder.ToMesh($"SpanRigging_{state}");
        }

        // Degrees a pylon leans towards the hole.
        private static float LeanOf(State state, int end, int side)
        {
            if (state == State.Fallen)
            {
                return end > 0 ? LeanFallen : LeanFallen * 0.5f * (side > 0 ? 1f : 0.4f);
            }

            return state == State.Warned && end < 0 && side < 0 ? LeanWarned : 0f;
        }

        private static Vector3 Foot(int end, int side, float halfLength, float halfRoad) =>
            new Vector3(end * (halfLength + PylonPast), 0f, side * (halfRoad + PylonOut));

        private static Vector3 Top(int end, int side, float halfLength, float halfRoad, State state, float share = 0.94f)
        {
            Vector3 foot = Foot(end, side, halfLength, halfRoad);
            return foot + Lean(end, LeanOf(state, end, side)) * (Vector3.up * (PylonHeight * share));
        }

        // Towards the middle of the hole.
        private static Quaternion Lean(int end, float degrees) => Quaternion.AngleAxis(degrees * end, Vector3.forward);

        private static void Pylon(PropMeshBuilder builder, int end, int side, float halfLength, float halfRoad, float lean, bool broken)
        {
            Vector3 foot = Foot(end, side, halfLength, halfRoad);
            Quaternion tilt = Lean(end, lean);
            float height = broken ? PylonHeight * 0.45f : PylonHeight;
            Vector3 up = tilt * Vector3.up;
            // A basalt column: a wide root of broken rock, a tapering six-sided shaft, a metal collar the cables hang
            // from, and a lit crystal on top.
            int seed = end * 3 + side * 7;
            builder.AddBlob(foot + up * 0.05f, new Vector3(PylonWidth, 0.36f, PylonWidth), 4, 7, 0.3f, seed, Stone, true);
            builder.AddBlob(foot + up * 0.1f + new Vector3(-end * 0.3f, 0f, side * 0.25f), new Vector3(0.28f, 0.3f, 0.24f), 4, 6, 0.3f, seed + 1, Stone, true);
            float share = height / PylonHeight;
            builder.AddTube(
                new[] { foot, foot + up * (0.3f * height), foot + up * (0.34f * height), foot + up * (0.72f * height), foot + up * height },
                new[] { PylonWidth * 0.66f, PylonWidth * 0.56f, PylonWidth * 0.5f, PylonWidth * Mathf.Lerp(0.5f, 0.42f, share), PylonWidth * (broken ? 0.3f : 0.36f) },
                6, Stone, true);
            if (broken)
            {
                builder.AddBlob(foot + up * height, new Vector3(0.2f, 0.16f, 0.22f), 3, 5, 0.4f, seed, Stone, true);
                return;
            }

            builder.AddTube(new[] { foot + up * (0.88f * height), foot + up * (0.96f * height) }, new[] { PylonWidth * 0.5f, PylonWidth * 0.5f }, 6, Cable, true);
            builder.AddTube(
                new[] { foot + up * (height - 0.05f), foot + up * (height + 0.2f), foot + up * (height + 0.62f) },
                new[] { 0.1f, 0.19f, 0.01f }, 5, Lamp, true);
        }

        private static void Parapet(PropMeshBuilder builder, int side, float halfLength, float halfRoad, State state)
        {
            float stone = 2f * halfLength / Stones;
            for (int i = 0; i < Stones; i++)
            {
                bool warned = state == State.Warned;
                // The middle of the near side and one stone of the far side have already gone down.
                if (warned && (side < 0 ? i >= 2 && i <= 4 : i == 3))
                {
                    continue;
                }

                bool loose = warned && (side < 0 ? i == 1 || i == 5 : i == 2);
                float x = -halfLength + stone * (i + 0.5f);
                // A whole deck's parapet runs level; every other stone stands a little taller, as masonry does.
                float height = ParapetHeight * (i % 2 == 0 ? 1f : 0.84f);
                Quaternion turn = loose ? Quaternion.Euler(0f, 12f, side * 16f) : Quaternion.identity;
                var at = new Vector3(x, height * 0.42f, side * (halfRoad + ParapetOut));
                builder.AddBox(at, new Vector3(stone * 0.86f, height * 0.84f, ParapetWidth), Stone, turn);
                // A rough coping stone, so the row is no line of blocks.
                builder.AddBlob(at + turn * (Vector3.up * (height * 0.45f)), new Vector3(stone * 0.48f, height * 0.22f, ParapetWidth * 0.72f), 4, 6, 0.25f, i * 5 + side, Stone, true);
            }
        }

        private static void Cables(PropMeshBuilder builder, int side, float halfLength, float halfRoad, State state)
        {
            Vector3 left = Top(-1, side, halfLength, halfRoad, state);
            Vector3 right = Top(1, side, halfLength, halfRoad, state);
            if (state == State.Fallen)
            {
                Hanging(builder, left, 1f, side > 0 ? 3.4f : 2.6f);
                if (side > 0)
                {
                    Hanging(builder, right, -1f, 2.9f);
                }

                return;
            }

            if (state == State.Warned && side < 0)
            {
                // Snapped in the middle: both ends hang down.
                Hanging(builder, left, 1f, 1.7f);
                Hanging(builder, right, -1f, 2.1f);
                return;
            }

            var path = new Vector3[CablePoints];
            var radii = new float[CablePoints];
            for (int i = 0; i < CablePoints; i++)
            {
                float t = i / (float)(CablePoints - 1);
                path[i] = Vector3.Lerp(left, right, t) + Vector3.down * (4f * t * (1f - t) * (PylonHeight * CableSag));
                radii[i] = CableRadius;
                if (i > 0 && i < CablePoints - 1)
                {
                    var foot = new Vector3(path[i].x, ParapetHeight * 0.8f, path[i].z);
                    if (path[i].y > foot.y + 0.1f)
                    {
                        builder.AddTube(new[] { path[i], foot }, new[] { HangerRadius, HangerRadius }, 4, Cable, true);
                    }
                }
            }

            builder.AddTube(path, radii, 6, Cable, false);
        }

        // A loose end: out over the hole a little and down.
        private static void Hanging(PropMeshBuilder builder, Vector3 top, float towards, float length)
        {
            var path = new Vector3[5];
            var radii = new float[5];
            for (int i = 0; i < path.Length; i++)
            {
                float t = i / 4f;
                path[i] = top + new Vector3(towards * (0.55f * Mathf.Sin(t * Mathf.PI * 0.5f)), -length * t * t, 0f);
                radii[i] = CableRadius * (1f - 0.3f * t);
            }

            builder.AddTube(path, radii, 6, Cable, false);
        }
    }
}
