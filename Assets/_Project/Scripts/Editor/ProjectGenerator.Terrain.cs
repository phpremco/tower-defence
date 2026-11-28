using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Combat;
using Game.Enemies;
using Game.Levels;
using Game.PathObjects;
using Game.Towers;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>Generator part for level layouts: where rock formations and mining nodes stand, and the terrain bake.</summary>
    public static partial class ProjectGenerator
    {
        private const float BlockedFraction = 0.13f;

        // Rock formations that keep out of the way: never on or next to the road (so towers stay possible there),
        // never on terrain patches or blockades. The same seed always gives the same cells.
        private static Vector2Int[] ScatterBlocked(Vector2Int size, HashSet<Vector2Int> road, TerrainPatch[] terrain, Vector2Int[] blockades, int seed, float fraction)
        {
            var taken = new HashSet<Vector2Int>(terrain.Select(p => p.Cell));
            var result = new List<Vector2Int>();
            var random = new System.Random(seed);

            for (int x = 1; x < size.x - 1; x++)
            {
                for (int y = 1; y < size.y - 1; y++)
                {
                    var cell = new Vector2Int(x, y);
                    bool skip = random.NextDouble() > fraction || taken.Contains(cell) || NearAny(road, cell, 1) || NearAny(blockades, cell, 2);
                    if (!skip)
                    {
                        result.Add(cell);
                    }
                }
            }

            return result.ToArray();
        }


        private const string TerrainArtFolder = "Assets/_Project/Art/Terrain";
        private const int TerrainTextureMaxSize = 2048;

        // Lives in Library so it stays local: a fresh clone bakes once, then only changed levels bake again.
        private const string BakeCachePath = "Library/TerrainBakeCache.txt";
        private const string PainterSources = "Assets/_Project/Scripts/Levels";
        private static readonly string[] PainterPatterns = { "Terrain*.cs", "Road*.cs", "Liquid*.cs", "Prop*.cs" };

        // Painting the ground takes seconds per level, so it happens here and the level only loads the pictures. A level
        // whose map, theme and painter code are unchanged since its last bake keeps its pictures.
        private static void BakeAllTerrain(GeneratorContext context)
        {
            Dictionary<string, string> cache = ReadBakeCache();
            string painter = PainterHash();
            foreach (LevelDefinition baked in context.Levels)
            {
                string hash = BakeHash(baked, painter);
                bool fresh = cache.TryGetValue(baked.name, out string known) && known == hash && baked.TerrainAlbedo != null && baked.TerrainEmission != null;
                if (!fresh)
                {
                    BakeTerrain(baked);
                    cache[baked.name] = hash;
                }
            }

            File.WriteAllLines(BakeCachePath, cache.Select(pair => $"{pair.Key}={pair.Value}"));
        }

        private static Dictionary<string, string> ReadBakeCache()
        {
            var cache = new Dictionary<string, string>();
            if (!File.Exists(BakeCachePath))
            {
                return cache;
            }

            foreach (string line in File.ReadAllLines(BakeCachePath))
            {
                int split = line.IndexOf('=');
                if (split > 0)
                {
                    cache[line.Substring(0, split)] = line.Substring(split + 1);
                }
            }

            return cache;
        }

        // Everything the painter reads from a level (TerrainPainter, TerrainField, RoadShape): the map and the theme.
        private static string BakeHash(LevelDefinition level, string painter)
        {
            var text = new System.Text.StringBuilder(painter);
            text.Append('|').Append(level.GridSize).Append('|').Append(level.CellSize).Append('|').Append(level.RoadWidth);
            foreach (EnemyPath path in level.Paths)
            {
                text.Append('|').Append(path.Flying).Append(string.Join(",", path.Waypoints));
            }

            text.Append('|').Append(string.Join(",", level.PlazaCells)).Append('|').Append(string.Join(",", level.BlockedCells)).Append('|').Append(string.Join(",", level.MineCells));
            foreach (TerrainPatch patch in level.TerrainPatches)
            {
                text.Append(patch.Cell).Append((int)patch.Kind);
            }

            // S5 M4: only a level that floods cells hashes them.
            if (level.FloodedCells.Length > 0)
            {
                text.Append("|flooded").Append(string.Join(",", level.FloodedCells));
            }

            // Round 88i: only a level that has cleared cells hashes them, so every other level's hash stays what it was.
            if (level.ClearedCells.Length > 0)
            {
                text.Append("|cleared").Append(string.Join(",", level.ClearedCells));
            }

            if (level.SecondLineCells.Length > 0)
            {
                text.Append("|second").Append(string.Join(",", level.SecondLineCells));
            }

            text.Append('|').Append(EditorJsonUtility.ToJson(level.Theme));
            return Hash(text.ToString());
        }

        // The painter's own code counts too: a change to how the ground is painted rebakes every level.
        private static string PainterHash()
        {
            var text = new System.Text.StringBuilder();
            IEnumerable<string> sources = PainterPatterns.SelectMany(pattern => Directory.GetFiles(PainterSources, pattern));
            foreach (string path in sources.OrderBy(p => p, System.StringComparer.Ordinal))
            {
                text.Append(File.ReadAllText(path));
            }

            return Hash(text.ToString());
        }

        private static string Hash(string text) => Game.Balance.LayoutRandom.Fnv(text).ToString("x16");

        // Marks one level's bake as current in the cache, so the next full generator run does not bake it again.
        private static void RememberBake(LevelDefinition level)
        {
            Dictionary<string, string> cache = ReadBakeCache();
            cache[level.name] = BakeHash(level, PainterHash());
            File.WriteAllLines(BakeCachePath, cache.Select(pair => $"{pair.Key}={pair.Value}"));
        }

        private static void BakeTerrain(LevelDefinition level)
        {
            var road = new RoadShape(level);
            var field = new TerrainField(level, road);
            TerrainPainter.Result painted = TerrainPainter.Paint(level, level.Theme, field, road);

            var so = new SerializedObject(level);
            so.FindProperty("_terrainAlbedo").objectReferenceValue = SaveTerrainTexture(painted.Albedo, $"{level.name}_albedo");
            so.FindProperty("_terrainEmission").objectReferenceValue = SaveTerrainTexture(painted.Emission, $"{level.name}_emission");
            so.ApplyModifiedPropertiesWithoutUndo();
            Object.DestroyImmediate(painted.Albedo);
            Object.DestroyImmediate(painted.Emission);
        }

        private static Texture2D SaveTerrainTexture(Texture2D texture, string name)
        {
            if (!AssetDatabase.IsValidFolder(TerrainArtFolder))
            {
                AssetDatabase.CreateFolder("Assets/_Project/Art", "Terrain");
            }

            string path = $"{TerrainArtFolder}/{name}.png";
            File.WriteAllBytes(path, texture.EncodeToPNG());
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 8;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = TerrainTextureMaxSize;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }


        // Every tower and enemy wears a procedural model chosen by data; the pulse rifle keeps its hand-made gun.
        private static void SetShapes(Roster roster, TowerDefinition cannon, TowerDefinition rocket, TowerDefinition blockade)
        {
            SetShape(roster.Pulse, "_shape", (int)TowerShape.PulseRifle);
            SetShape(cannon, "_shape", (int)TowerShape.Cannon);
            SetShape(rocket, "_shape", (int)TowerShape.Flak);
            SetShape(roster.Laser, "_shape", (int)TowerShape.Laser);
            SetShape(roster.Cryo, "_shape", (int)TowerShape.Cryo);
            SetShape(roster.Tesla, "_shape", (int)TowerShape.Tesla);
            SetShape(roster.Railgun, "_shape", (int)TowerShape.Railgun);
            SetShape(roster.Support, "_shape", (int)TowerShape.Support);
            SetShape(roster.AcidSprayer, "_shape", (int)TowerShape.AcidSprayer);
            SetShape(roster.AcidSprayer, "_projectileStyle", (int)ProjectileStyle.AcidSpray);
            SetShape(roster.Artillery, "_shape", (int)TowerShape.Artillery);
            SetShape(roster.StormRifle, "_shape", (int)TowerShape.StormRifle);
            SetShape(roster.CryoBeam, "_shape", (int)TowerShape.CryoBeam);
            SetShape(blockade, "_shape", (int)TowerShape.GateGun);

            SetShape(roster.Pulse, "_projectileStyle", (int)ProjectileStyle.Bolt);
            SetShape(cannon, "_projectileStyle", (int)ProjectileStyle.Shell);
            SetShape(rocket, "_projectileStyle", (int)ProjectileStyle.Flak);
            SetShape(roster.Laser, "_projectileStyle", (int)ProjectileStyle.Laser);
            SetShape(roster.Cryo, "_projectileStyle", (int)ProjectileStyle.Frost);
            SetShape(roster.Tesla, "_projectileStyle", (int)ProjectileStyle.Lightning);
            SetShape(roster.Railgun, "_projectileStyle", (int)ProjectileStyle.Rail);
            SetShape(roster.Support, "_projectileStyle", (int)ProjectileStyle.Bolt);
            SetShape(roster.Artillery, "_projectileStyle", (int)ProjectileStyle.Mortar);
            SetShape(roster.StormRifle, "_projectileStyle", (int)ProjectileStyle.Lightning);
            SetShape(roster.CryoBeam, "_projectileStyle", (int)ProjectileStyle.Laser);
            SetShape(blockade, "_projectileStyle", (int)ProjectileStyle.Bolt);

            SetLooks();
        }

        // Look of each path object, by asset name.
        private static void SetLooks()
        {
            var looks = new (string Id, PathObjectLook Look)[]
            {
                ("SlowField", PathObjectLook.Chrono), ("Mine", PathObjectLook.Mine), ("LavaBall", PathObjectLook.LavaBall),
                ("ExplosiveBarrel", PathObjectLook.Barrel), ("GroundDrone", PathObjectLook.GroundDrone),
            };

            foreach ((string id, PathObjectLook look) in looks)
            {
                var asset = AssetDatabase.LoadAssetAtPath<PathObjectDefinition>($"{DataRoot}/PathObjects/{id}.asset");
                if (asset != null)
                {
                    SetShape(asset, "_look", (int)look);
                }
            }
        }

        private static void SetShape(Object asset, string field, int value)
        {
            var so = new SerializedObject(asset);
            so.FindProperty(field).enumValueIndex = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // A side road must carry on along the main road after the junction, so its enemies walk to the base too.
        // Every road cell of a level in the making: all rows of every road, plus the plazas.
        private static HashSet<Vector2Int> RoadCells(Vector2Int size, List<(string Name, bool Flying, Vector2Int[] Waypoints)> paths, int width, Vector2Int[] plazas)
        {
            var enemyPaths = new EnemyPath[paths.Count];
            for (int i = 0; i < enemyPaths.Length; i++)
            {
                enemyPaths[i] = new EnemyPath { Name = paths[i].Name, Flying = paths[i].Flying, Waypoints = paths[i].Waypoints };
            }

            return new HashSet<Vector2Int>(new RoadCorridor(new GridMap(size, 1f), enemyPaths, width, plazas).Cells);
        }

        private static Vector2Int[] MergeIntoMain(Vector2Int[] side, Vector2Int[] main)
        {
            Vector2Int junction = side[side.Length - 1];
            int index = System.Array.IndexOf(main, junction);
            if (index < 0)
            {
                return side;
            }

            var result = new List<Vector2Int>(side);
            for (int i = index + 1; i < main.Length; i++)
            {
                result.Add(main[i]);
            }

            return result.ToArray();
        }

        private const int MineCount = 3;
        private const int MineMinRoadDistance = 2;
        private const int MineMinSpacing = 5;

        // Resource nodes for the collector drones: a few free cells a little off the road, spread apart. The same seed
        // always gives the same cells.
        // Round 88i: with <paramref name="within"/> only those cells are candidates (the closed approach of a forward-defence map).
        private static Vector2Int[] PickMineCells(Vector2Int size, HashSet<Vector2Int> road, TerrainPatch[] terrain, Vector2Int[] blocked, Vector2Int[] blockades, int seed, Vector2Int[] within = null)
        {
            var taken = new HashSet<Vector2Int>(terrain.Select(p => p.Cell));
            taken.UnionWith(blocked);
            HashSet<Vector2Int> allowed = within != null ? new HashSet<Vector2Int>(within) : null;
            var candidates = new List<Vector2Int>();
            for (int x = 2; x < size.x - 2; x++)
            {
                for (int y = 2; y < size.y - 2; y++)
                {
                    var cell = new Vector2Int(x, y);
                    bool open = allowed == null || allowed.Contains(cell);
                    if (open && !taken.Contains(cell) && !NearAny(road, cell, MineMinRoadDistance - 1) && NearAny(road, cell, MineMinRoadDistance + 2) && !NearAny(blockades, cell, 2))
                    {
                        candidates.Add(cell);
                    }
                }
            }

            var random = new System.Random(seed);
            var chosen = new List<Vector2Int>();
            while (candidates.Count > 0 && chosen.Count < MineCount)
            {
                Vector2Int pick = candidates[random.Next(candidates.Count)];
                chosen.Add(pick);
                candidates.RemoveAll(c => Mathf.Abs(c.x - pick.x) < MineMinSpacing && Mathf.Abs(c.y - pick.y) < MineMinSpacing);
            }

            return chosen.ToArray();
        }

        private static bool NearAny(IEnumerable<Vector2Int> cells, Vector2Int cell, int distance) =>
            cells.Any(c => Mathf.Abs(c.x - cell.x) <= distance && Mathf.Abs(c.y - cell.y) <= distance);
    }
}
