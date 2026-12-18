using System.Collections.Generic;
using Game.Editor;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Round ART: the hand-placed dressing of a level (<see cref="EnvironmentSetPiece"/>). Every piece is a mesh its set
    /// holds; none stands on a road (but a seal across a closed road), a cell a tower can take, the cell in front of one
    /// when it is tall, a gate, the base, a nest or an entrance, or in its level's landmark; staged pieces come and go
    /// within the level's waves; and the dressed levels are dressed.
    /// </summary>
    public sealed class RoundArtSetPieceTests
    {
        private const string LevelFolder = "Assets/_Project/Data/Levels";

        // Mesh bounds are boxes round snow aprons and tips: the inner part is checked, as the buried-decor rule does.
        private const float Core = 0.85f;
        private const int Samples = 9;

        // A piece at least this tall hides a gun on the cell behind it (rC3ART2: the props of 1.4 units and more).
        private const float TallHeight = 1.2f;

        [Test]
        public void DressedLevels_HaveTheirDressing()
        {
            foreach (string key in ProjectGenerator.RoundArtLevels)
            {
                EnvironmentSet set = Level(key).Theme.Environment;
                Assert.Greater(set.SetPieces.Length, 0, $"{key}: dressed");
            }
        }

        [Test]
        public void EveryPiece_IsInItsSet_AndShowsWithinTheLevel()
        {
            foreach (LevelDefinition level in DressedLevels())
            {
                EnvironmentSet set = level.Theme.Environment;
                int waves = level.DifficultyWaves[0].Waves.Length;
                foreach (EnvironmentSetPiece piece in set.SetPieces)
                {
                    string name = $"{level.name} {piece.Mesh} at {piece.Cell}";
                    Assert.IsNotNull(set.Piece(piece.Mesh), $"{name}: a mesh of the set");
                    Assert.LessOrEqual(piece.FromWave, waves, $"{name}: shows within the level");
                    Assert.LessOrEqual(piece.UntilWave, waves, $"{name}: goes within the level");
                    Assert.IsTrue(piece.UntilWave == 0 || piece.UntilWave > Mathf.Max(1, piece.FromWave), $"{name}: shows on at least one wave");
                }
            }
        }

        [Test]
        public void NoPiece_StandsWhereTheGameNeedsTheGround()
        {
            var failures = new List<string>();
            foreach (LevelDefinition level in DressedLevels())
            {
                Check(level, failures);
            }

            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        [Test]
        public void ShowsOn_FollowsItsWaves()
        {
            var piece = new EnvironmentSetPiece { FromWave = 30, UntilWave = 46 };
            Assert.IsFalse(piece.ShowsOn(29));
            Assert.IsTrue(piece.ShowsOn(30));
            Assert.IsTrue(piece.ShowsOn(45));
            Assert.IsFalse(piece.ShowsOn(46));
            var early = new EnvironmentSetPiece { UntilWave = 30 };
            Assert.IsTrue(early.ShowsOn(0), "before the first wave counts as the first");
            Assert.IsFalse(early.ShowsOn(30));
            Assert.IsFalse(new EnvironmentSetPiece().IsStaged);
        }

        private static void Check(LevelDefinition level, List<string> failures)
        {
            EnvironmentSet set = level.Theme.Environment;
            GridMap grid = level.Grid;
            var build = new BuildGrid(level);
            var road = new HashSet<Vector2Int>(level.Road.Cells);
            var zones = new List<StructureClearance.Zone>();
            foreach (StructureClearance.Zone zone in new StructureClearance(level).Zones)
            {
                // A landmark's zone keeps decoration off its feet; the piece itself is checked below.
                if (!zone.Name.StartsWith("Landmark", System.StringComparison.Ordinal))
                {
                    zones.Add(zone);
                }
            }

            var landmarks = new List<(Matrix4x4 Into, Bounds Box)>();
            foreach (LevelLandmark landmark in level.Landmarks)
            {
                EnvironmentMesh mesh = set.Landmark(landmark.Mesh);
                if (mesh != null)
                {
                    Matrix4x4 place = Matrix4x4.TRS(grid.CellToWorld(landmark.Cell), Quaternion.Euler(0f, landmark.Yaw, 0f), Vector3.one * landmark.Scale) * mesh.Node;
                    landmarks.Add((place.inverse, Shrunk(mesh.Mesh.bounds)));
                }
            }

            foreach (EnvironmentSetPiece piece in set.SetPieces)
            {
                EnvironmentMesh mesh = set.Piece(piece.Mesh);
                if (mesh == null)
                {
                    continue;
                }

                Matrix4x4 place = piece.Placement(level, 0f) * mesh.Node;
                bool tall = Height(mesh.Mesh.bounds, place) >= TallHeight;
                string name = $"{level.name} {piece.Mesh} at {piece.Cell}";
                foreach (Vector3 point in Footprint(mesh.Mesh.bounds, place))
                {
                    string why = Why(point, grid, build, road, zones, landmarks, piece.SealsRoad, tall);
                    if (why != null)
                    {
                        failures.Add($"{name}: {why}");
                        break;
                    }
                }
            }
        }

        private static string Why(Vector3 point, GridMap grid, BuildGrid build, HashSet<Vector2Int> road, List<StructureClearance.Zone> zones,
            List<(Matrix4x4 Into, Bounds Box)> landmarks, bool sealsRoad, bool tall)
        {
            Vector2Int cell = grid.WorldToCell(point);
            if (road.Contains(cell) && !sealsRoad)
            {
                return $"on the road cell {cell}";
            }

            if (build.CanBuild(cell))
            {
                return $"on the build cell {cell}";
            }

            if (tall && build.CanBuild(cell + Vector2Int.up))
            {
                return $"tall, in front of the build cell {cell + Vector2Int.up}";
            }

            foreach (StructureClearance.Zone zone in zones)
            {
                float dx = point.x - zone.Centre.x;
                float dz = point.z - zone.Centre.z;
                if (dx * dx + dz * dz < zone.Radius * zone.Radius)
                {
                    return $"in the ground of {zone.Name}";
                }
            }

            foreach ((Matrix4x4 into, Bounds box) in landmarks)
            {
                // Flat: the mesh axis that stands upright in the world is set to the box's middle.
                Vector3 local = into.MultiplyPoint3x4(point);
                Vector3 up = into.MultiplyVector(Vector3.up);
                int axis = Mathf.Abs(up.x) > Mathf.Abs(up.y) ? (Mathf.Abs(up.x) > Mathf.Abs(up.z) ? 0 : 2) : (Mathf.Abs(up.y) > Mathf.Abs(up.z) ? 1 : 2);
                local[axis] = box.center[axis];
                if (box.Contains(local))
                {
                    return "in the level's landmark";
                }
            }

            return null;
        }

        // A grid of points over the inner part of the mesh's box, at its middle height, in the world.
        private static IEnumerable<Vector3> Footprint(Bounds bounds, Matrix4x4 place)
        {
            Bounds core = Shrunk(bounds);
            for (int i = 0; i < Samples; i++)
            {
                for (int j = 0; j < Samples; j++)
                {
                    for (int k = 0; k < Samples; k++)
                    {
                        var local = new Vector3(
                            Mathf.Lerp(core.min.x, core.max.x, i / (Samples - 1f)),
                            Mathf.Lerp(core.min.y, core.max.y, j / (Samples - 1f)),
                            Mathf.Lerp(core.min.z, core.max.z, k / (Samples - 1f)));
                        yield return place.MultiplyPoint3x4(local);
                    }
                }
            }
        }

        // The world height of the mesh's box through its placement.
        private static float Height(Bounds bounds, Matrix4x4 place)
        {
            float low = float.MaxValue;
            float high = float.MinValue;
            for (int corner = 0; corner < 8; corner++)
            {
                var local = new Vector3((corner & 1) == 0 ? bounds.min.x : bounds.max.x, (corner & 2) == 0 ? bounds.min.y : bounds.max.y, (corner & 4) == 0 ? bounds.min.z : bounds.max.z);
                float y = place.MultiplyPoint3x4(local).y;
                low = Mathf.Min(low, y);
                high = Mathf.Max(high, y);
            }

            return high - low;
        }

        private static Bounds Shrunk(Bounds bounds) => new Bounds(bounds.center, bounds.size * Core);

        private static IEnumerable<LevelDefinition> DressedLevels()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:LevelDefinition", new[] { LevelFolder }))
            {
                var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (level.Theme != null && level.Theme.Environment != null && level.Theme.Environment.SetPieces.Length > 0)
                {
                    yield return level;
                }
            }
        }

        private static LevelDefinition Level(string key) => AssetDatabase.LoadAssetAtPath<LevelDefinition>($"{LevelFolder}/Level_{key}.asset");
    }
}
