using System.Collections.Generic;
using System.Linq;
using Game.Levels;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// S5 M4, the causeway of an island map (Prism Causeway; the curator's ruling after M3: water against the road on
    /// the crossings, view only). A crossing is a straight stretch of road with the lake on both sides beyond a
    /// shoulder of dry, closed cells; those shoulders are written as the level's flooded cells and the ground is baked
    /// again. Build cells, paths, terrain and the layout's fingerprint do not move: a flooded cell was closed ground.
    /// </summary>
    public static partial class ProjectGenerator
    {
        // How far from the road's edge the lake may lie for the stretch to count as a crossing, in cells.
        private const int CausewayShoulderCells = 4;

        // A crossing shorter than this many rungs is a shore the road brushes.
        private const int CausewayMinRungs = 3;

        public static string ApplyCausewayWater(string key)
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>($"{DataRoot}/Levels/Level_{key}.asset");
            if (level == null)
            {
                return $"Level_{key} is missing";
            }

            return ApplyCausewayWater(level);
        }

        private static string ApplyCausewayWater(LevelDefinition level)
        {
            Vector2Int[] flooded = CausewayShoulders(level);
            var so = new SerializedObject(level);
            WriteCells(so.FindProperty("_floodedCells"), flooded);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(level);
            BakeTerrain(level);
            RememberBake(level);
            AssetDatabase.SaveAssets();
            return $"{level.name}: {flooded.Length} shoulder cell(s) drawn under water";
        }

        /// <summary>
        /// S5 M6, the spans of a level (Kestrel Drop): the closed cells between each span's road and the ravine, on
        /// both sides, are written as the level's flooded cells, so the ravine is drawn against the road and the
        /// span crosses it. View only, as the causeway's shoulders: a flooded cell was closed ground.
        /// </summary>
        public static string ApplySpanShoulders(string key)
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>($"{DataRoot}/Levels/Level_{key}.asset");
            if (level == null)
            {
                return $"Level_{key} is missing";
            }

            RoadCorridor road = level.Road;
            var closed = new HashSet<Vector2Int>(level.ClearedCells);
            var flooded = new HashSet<Vector2Int>();
            foreach (RoadSpan span in level.Spans)
            {
                Vector2Int step = span.To - span.From;
                int cells = Mathf.Max(Mathf.Abs(step.x), Mathf.Abs(step.y));
                step = cells > 0 ? new Vector2Int(step.x / cells, step.y / cells) : Vector2Int.zero;
                for (int i = 0; i <= cells; i++)
                {
                    Vector2Int[] rung = road.Rung(span.From + step * i);
                    if (rung.Length < 2)
                    {
                        continue;
                    }

                    Vector2Int across = rung[rung.Length - 1] - rung[rung.Length - 2];
                    flooded.UnionWith(SpanBank(rung[0], -across, level, road, closed));
                    flooded.UnionWith(SpanBank(rung[rung.Length - 1], across, level, road, closed));
                }
            }

            var so = new SerializedObject(level);
            WriteCells(so.FindProperty("_floodedCells"), flooded.OrderBy(cell => cell.x).ThenBy(cell => cell.y).ToArray());
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(level);
            BakeTerrain(level);
            RememberBake(level);
            AssetDatabase.SaveAssets();
            return $"{level.name}: {flooded.Count} bank cell(s) drawn as ravine under {level.Spans.Length} span(s)";
        }

        // The closed cells from the road's edge out to the ravine or the field's edge on one side.
        private static List<Vector2Int> SpanBank(Vector2Int edge, Vector2Int outward, LevelDefinition level, RoadCorridor road, HashSet<Vector2Int> closed)
        {
            var cells = new List<Vector2Int>();
            for (int i = 1; i <= CausewayShoulderCells; i++)
            {
                Vector2Int cell = edge + outward * i;
                if (!level.Grid.Contains(cell) || level.Terrain.IsLiquid(cell) || road.IsRoad(cell) || !closed.Contains(cell))
                {
                    break;
                }

                cells.Add(cell);
            }

            return cells;
        }

        private static Vector2Int[] CausewayShoulders(LevelDefinition level)
        {
            RoadCorridor road = level.Road;
            TerrainMap terrain = level.Terrain;
            var closed = new HashSet<Vector2Int>(level.ClearedCells);
            var rungs = new Dictionary<Vector2Int, List<Vector2Int>>();
            var steps = new Dictionary<Vector2Int, Vector2Int>();
            foreach (Vector2Int cell in road.Cells)
            {
                Vector3 direction = road.DirectionAt(cell);
                var step = new Vector2Int(Mathf.RoundToInt(direction.x), Mathf.RoundToInt(direction.z));
                Vector2Int[] rung = road.Rung(cell);
                if (step.sqrMagnitude != 1 || road.IsPlaza(cell) || rung.Length < 2 || rungs.ContainsKey(rung[0]))
                {
                    continue;
                }

                Vector2Int across = rung[rung.Length - 1] - rung[rung.Length - 2];
                List<Vector2Int> left = Shoulder(rung[0], -across, terrain, road, closed);
                List<Vector2Int> right = Shoulder(rung[rung.Length - 1], across, terrain, road, closed);
                if (left != null && right != null)
                {
                    rungs[rung[0]] = left.Concat(right).ToList();
                    steps[rung[0]] = step;
                }
            }

            // Only rungs that stand in a row of crossing rungs: one rung between two shores is no bridge.
            var flooded = new HashSet<Vector2Int>();
            foreach (KeyValuePair<Vector2Int, List<Vector2Int>> rung in rungs)
            {
                Vector2Int step = steps[rung.Key];
                int run = 1;
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int i = 1; i < CausewayMinRungs && rungs.ContainsKey(rung.Key + step * (side * i)); i++)
                    {
                        run++;
                    }
                }

                if (run >= CausewayMinRungs)
                {
                    flooded.UnionWith(rung.Value);
                }
            }

            return flooded.OrderBy(cell => cell.x).ThenBy(cell => cell.y).ToArray();
        }

        // The closed dry cells from the road's edge out to the lake on one side, or null when no lake lies within
        // reach or something other than closed ground (an island, a gate's ground, the second line) lies between.
        private static List<Vector2Int> Shoulder(Vector2Int edge, Vector2Int outward, TerrainMap terrain, RoadCorridor road, HashSet<Vector2Int> closed)
        {
            var cells = new List<Vector2Int>();
            for (int i = 1; i <= CausewayShoulderCells + 1; i++)
            {
                Vector2Int cell = edge + outward * i;
                if (terrain.IsLiquid(cell))
                {
                    return cells;
                }

                if (road.IsRoad(cell) || !closed.Contains(cell))
                {
                    return null;
                }

                cells.Add(cell);
            }

            return null;
        }
    }
}
