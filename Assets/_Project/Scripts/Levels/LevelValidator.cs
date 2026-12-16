using System.Collections.Generic;
using Game.Balance;
using Game.Core;
using Game.Enemies;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// Checks a level for mistakes before it is played: paths stay on the grid and the road is axis aligned,
    /// blocked cells are valid, every spawn group has a path that suits its enemy, and every referenced definition exists.
    /// Used by the level bootstrapper and by tests.
    /// </summary>
    public static class LevelValidator
    {
        private static readonly Vector2Int[] Steps = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

        /// <summary>The screen shape the defence-zone rule assumes; wider screens only see more.</summary>
        private const float PlayAspect = 16f / 9f;

        /// <summary>Share of the play-zoomed screen counted as "in view": the HUD bars and a little slack are left out.</summary>
        private const float DefenceWindowShare = 0.85f;
        private const int MinPlotsPerGate = 8;

        // S5 M7b: how far from the road a burrow rock lies at the most, and how far from a gate it closes a cell at the least.
        private const float MostRockToRoadCells = 4f;
        private const float RockToGateCells = 4f;

        // How finely the way from a rock to the road is looked along.
        private const float WayStepCells = 0.1f;

        // How many road cells before its end the base model may cover (the deck reaches over the last rung).
        private const int BaseDoorstepCells = 1;

        public static bool Validate(LevelDefinition level, List<string> errors)
        {
            if (!ValidateLayout(level, errors) && !level.IsValid(out _))
            {
                return false;
            }

            CheckWaves(level, errors);
            CheckBossRaid(level, errors);
            CheckRoutes(level, errors);
            CheckBurrowLandings(level, errors);
            CheckContinentBossScale(level, errors);
            return errors.Count == 0;
        }

        // Round C2-F9b: a continent boss's bar is written as its own multipliers per difficulty (Docs/COMBAT_RULES.md, the
        // Gravemaw's and the Cinder Matriarch's bars), which assume the level's enemy health scale of 1. A level that sends one
        // (a finale, Matriarch's Caldera among them) and scales its creatures would scale her bar with them unseen.
        private static void CheckContinentBossScale(LevelDefinition level, List<string> errors)
        {
            if (Mathf.Approximately(level.EnemyHealthScale, 1f))
            {
                return;
            }

            foreach (DifficultyWaves set in level.DifficultyWaves)
            {
                foreach (WaveDefinition wave in set.Waves)
                {
                    foreach (SpawnGroup group in wave.Groups)
                    {
                        if (group.Enemy != null && group.Enemy.Boss != null)
                        {
                            errors.Add($"Level sends the continent boss {group.Enemy.name} with an enemy health scale of {level.EnemyHealthScale}: keep it 1, its bar is its own multipliers.");
                            return;
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Every check except the waves, for a level whose map is being generated: the waves are solved after the layout,
        /// once the whole campaign exists.
        /// </summary>
        public static bool ValidateLayout(LevelDefinition level, List<string> errors)
        {
            errors.Clear();

            if (!level.IsValid(out string basicError))
            {
                errors.Add(basicError);
                return false;
            }

            GridMap grid = level.Grid;
            CheckPaths(level, grid, errors);
            CheckBlockedCells(level, grid, errors);
            CheckTowers(level, errors);
            CheckRecipes(level, errors);
            CheckBlockades(level, errors);
            CheckTerrain(level, errors);
            CheckPlateaus(level, grid, errors);
            CheckMines(level, grid, errors);
            CheckBurrowRocks(level, grid, errors);
            CheckRoad(level, grid, errors);
            CheckRoadsReachBase(level, errors);
            CheckBaseFootprint(level, grid, errors);
            CheckBossEntrance(level, grid, errors);
            CheckNests(level, grid, errors);
            CheckSpawnProps(level, errors);
            CheckSpawnClearance(level, grid, errors);
            CheckDefenceZones(level, grid, errors);
            return errors.Count == 0;
        }

        // The game is played one screen at a time, so every gate must be a place the player can defend without
        // panning: enough build cells within one play-zoomed screen around it, every lane (ground and air) passing
        // through some gate's screen, and any two roads sharing a gate's screen so one defence covers both.
        private static void CheckDefenceZones(LevelDefinition level, GridMap grid, List<string> errors)
        {
            if (level.Blockades.Length == 0 || level.Paths.Length == 0)
            {
                return;
            }

            Vector2 half = FixedCameraRig.GroundFootprintFor(level, CameraPanZoom.PlayOrthoSize, PlayAspect) * DefenceWindowShare;
            var buildGrid = new BuildGrid(level);
            var lanes = new List<Vector3>[level.Paths.Length];
            for (int p = 0; p < lanes.Length; p++)
            {
                lanes[p] = LanePoints(level.Paths[p], grid);
            }

            var coveredBy = new List<int>[level.Blockades.Length];
            for (int g = 0; g < level.Blockades.Length; g++)
            {
                Vector3 centre = grid.CellToWorld(level.Blockades[g].Cell);
                int plots = 0;
                for (int x = 0; x < grid.Size.x; x++)
                {
                    for (int y = 0; y < grid.Size.y; y++)
                    {
                        var cell = new Vector2Int(x, y);
                        if (Inside(grid.CellToWorld(cell), centre, half) && buildGrid.CanBuild(cell))
                        {
                            plots++;
                        }
                    }
                }

                if (plots < MinPlotsPerGate)
                {
                    errors.Add($"Blockade at {level.Blockades[g].Cell} has only {plots} build cells within one screen; a gate needs at least {MinPlotsPerGate}.");
                }

                coveredBy[g] = new List<int>();
                for (int p = 0; p < lanes.Length; p++)
                {
                    if (PassesThrough(lanes[p], centre, half))
                    {
                        coveredBy[g].Add(p);
                    }
                }
            }

            for (int p = 0; p < lanes.Length; p++)
            {
                bool covered = false;
                for (int g = 0; g < coveredBy.Length && !covered; g++)
                {
                    covered = coveredBy[g].Contains(p);
                }

                if (!covered)
                {
                    errors.Add($"Path {p} '{level.Paths[p].Name}' never comes within one screen of a blockade, so no gate defence can cover it.");
                }
            }

            for (int p = 0; p < lanes.Length; p++)
            {
                for (int q = p + 1; q < lanes.Length; q++)
                {
                    if (level.Paths[p].Flying || level.Paths[q].Flying)
                    {
                        continue;
                    }

                    // Round 88i: two roads that each carry a gate the other never walks are two fronts by design.
                    bool shared = HasOwnGate(level, p, q) && HasOwnGate(level, q, p);
                    for (int g = 0; g < coveredBy.Length && !shared; g++)
                    {
                        shared = coveredBy[g].Contains(p) && coveredBy[g].Contains(q);
                    }

                    if (!shared)
                    {
                        errors.Add($"Roads {p} and {q} never come within one screen of the same blockade, so one defence cannot cover both lanes.");
                    }
                }
            }
        }

        private static bool HasOwnGate(LevelDefinition level, int path, int other)
        {
            foreach (BlockadeSpot spot in level.Blockades)
            {
                if (OnPath(level.Paths[path], spot.Cell) && !OnPath(level.Paths[other], spot.Cell))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool OnPath(EnemyPath path, Vector2Int cell)
        {
            for (int i = 1; i < path.Waypoints.Length; i++)
            {
                Vector2Int a = path.Waypoints[i - 1];
                Vector2Int b = path.Waypoints[i];
                bool between = cell.x >= Mathf.Min(a.x, b.x) && cell.x <= Mathf.Max(a.x, b.x) && cell.y >= Mathf.Min(a.y, b.y) && cell.y <= Mathf.Max(a.y, b.y);
                if (between && (a.x == b.x || a.y == b.y))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool Inside(Vector3 point, Vector3 centre, Vector2 half) =>
            Mathf.Abs(point.x - centre.x) <= half.x && Mathf.Abs(point.z - centre.z) <= half.y;

        private static bool PassesThrough(List<Vector3> lane, Vector3 centre, Vector2 half)
        {
            for (int i = 0; i < lane.Count; i++)
            {
                if (Inside(lane[i], centre, half))
                {
                    return true;
                }
            }

            return false;
        }

        // Points every half cell along a path, so a lane that only clips a screen still counts as passing through it.
        private static List<Vector3> LanePoints(EnemyPath path, GridMap grid)
        {
            var points = new List<Vector3>();
            if (path.Waypoints == null)
            {
                return points;
            }

            for (int i = 0; i < path.Waypoints.Length; i++)
            {
                Vector3 a = grid.CellToWorld(path.Waypoints[i]);
                points.Add(a);
                if (i + 1 < path.Waypoints.Length)
                {
                    Vector3 b = grid.CellToWorld(path.Waypoints[i + 1]);
                    int steps = Mathf.CeilToInt(Vector3.Distance(a, b) / (grid.CellSize * 0.5f));
                    for (int s = 1; s < steps; s++)
                    {
                        points.Add(Vector3.Lerp(a, b, s / (float)steps));
                    }
                }
            }

            return points;
        }

        // Raised ground would lift the road and liquids would drown it; the cells around a blockade hold the hero.
        private static void CheckTerrain(LevelDefinition level, List<string> errors)
        {
            RoadCorridor road = level.Road;
            TerrainMap terrain = level.Terrain;

            foreach (KeyValuePair<Vector2Int, TerrainKind> entry in terrain.Cells)
            {
                if (entry.Value == TerrainKind.Ground)
                {
                    continue;
                }

                if (road.IsRoad(entry.Key))
                {
                    errors.Add($"Terrain {entry.Value} at {entry.Key} lies on the road.");
                }

                if (!TerrainMap.IsLiquid(entry.Value))
                {
                    continue;
                }

                foreach (BlockadeSpot spot in level.Blockades)
                {
                    if (Mathf.Abs(spot.Cell.x - entry.Key.x) <= 1 && Mathf.Abs(spot.Cell.y - entry.Key.y) <= 1)
                    {
                        errors.Add($"Liquid at {entry.Key} is next to the blockade at {spot.Cell}, where the hero stands.");
                    }
                }
            }
        }

        // Round 65: raised ground slopes down over the ring of ground cells round it. Every cell round a raised cell is
        // raised or on that ring, the ring is plain ground off the road that holds no tower, mining node or nest, and no
        // tower can stand where its shots at the road would dip under the plateau's own lip.
        private static void CheckPlateaus(LevelDefinition level, GridMap grid, List<string> errors)
        {
            TerrainMap terrain = level.Terrain;
            var slope = new HashSet<Vector2Int>(level.SlopeCells);
            var ring = new HashSet<Vector2Int>(PlateauSkirt.Ring(terrain, level.GridSize));
            foreach (KeyValuePair<Vector2Int, TerrainKind> entry in terrain.Cells)
            {
                if (entry.Value != TerrainKind.Raised)
                {
                    continue;
                }

                foreach (Vector2Int step in PlateauSkirt.Neighbours)
                {
                    Vector2Int other = entry.Key + step;
                    if (grid.Contains(other) && terrain.KindAt(other) != TerrainKind.Raised && !slope.Contains(other))
                    {
                        errors.Add($"Raised ground at {entry.Key} has no slope cell at {other}: the plateau would end in a cliff there.");
                    }
                }
            }

            var mines = new HashSet<Vector2Int>(level.MineCells);
            var nests = new HashSet<Vector2Int>();
            foreach (ElementNest nest in level.Nests)
            {
                nests.Add(nest.Cell);
            }

            foreach (Vector2Int cell in level.SlopeCells)
            {
                if (!ring.Contains(cell))
                {
                    errors.Add($"Slope cell {cell} is not plain ground beside raised ground.");
                }
                else if (level.Road.IsRoad(cell) || mines.Contains(cell) || nests.Contains(cell))
                {
                    errors.Add($"Slope cell {cell} lies on the road, a mining node or a nest, which must stay level.");
                }
            }

            TerrainRules rules = level.TerrainRules;
            if (rules == null)
            {
                return;
            }

            var build = new BuildGrid(level);
            foreach (Vector2Int cell in PlateauSkirt.Shadowed(terrain, grid, level.Road.Cells, EnemySpawner.StrayPastRowCells(level.RoadWidth), GroundReach(level) * rules.HighGroundRange, rules.SightRatio))
            {
                if (build.CanBuild(cell))
                {
                    errors.Add($"A tower on the raised cell {cell} would fire at the road through the plateau's own lip; it must be a blocked cell.");
                }
            }
        }

        /// <summary>The longest reach of a gun this level sells against creatures on the ground, in world units.</summary>
        public static float GroundReach(LevelDefinition level)
        {
            float reach = 0f;
            foreach (Towers.TowerDefinition tower in level.AvailableTowers)
            {
                if (tower == null || tower.IsSupport || (tower.Targets & TargetLayers.Ground) == 0)
                {
                    continue;
                }

                reach = Mathf.Max(reach, tower.GetLevel(tower.MaxLevelIndex).Range);
            }

            return reach;
        }

        private static void CheckPaths(LevelDefinition level, GridMap grid, List<string> errors)
        {
            bool hasRoad = false;
            for (int p = 0; p < level.Paths.Length; p++)
            {
                EnemyPath path = level.Paths[p];
                string label = $"Path {p} '{path.Name}'";
                if (path.Waypoints == null || path.Waypoints.Length < 2)
                {
                    errors.Add($"{label} needs at least two waypoints.");
                    continue;
                }

                hasRoad |= !path.Flying;
                for (int i = 0; i < path.Waypoints.Length; i++)
                {
                    if (!grid.Contains(path.Waypoints[i]))
                    {
                        errors.Add($"{label} waypoint {i} {path.Waypoints[i]} is outside the grid.");
                    }

                    bool diagonal = i > 0 && path.Waypoints[i].x != path.Waypoints[i - 1].x && path.Waypoints[i].y != path.Waypoints[i - 1].y;
                    if (!path.Flying && diagonal)
                    {
                        errors.Add($"{label} segment {i - 1}-{i} is not axis aligned.");
                    }
                }
            }

            if (!hasRoad)
            {
                errors.Add("Level needs at least one road path.");
            }
        }

        private static void CheckBlockedCells(LevelDefinition level, GridMap grid, List<string> errors)
        {
            var seen = new HashSet<Vector2Int>();

            foreach (Vector2Int cell in level.BlockedCells)
            {
                if (!grid.Contains(cell))
                {
                    errors.Add($"Blocked cell {cell} is outside the grid.");
                }

                if (!seen.Add(cell))
                {
                    errors.Add($"Blocked cell {cell} is listed twice.");
                }
            }

            foreach (Vector2Int cell in level.ClearedCells)
            {
                if (!grid.Contains(cell) || level.Road.IsRoad(cell) || level.Terrain.IsLiquid(cell))
                {
                    errors.Add($"Cleared cell {cell} is outside the grid, on the road or in a liquid.");
                }

                if (!seen.Add(cell))
                {
                    errors.Add($"Cleared cell {cell} is listed twice, or is a blocked cell too.");
                }
            }

            if (level.GridSize.x * level.GridSize.y - level.Road.Cells.Count - seen.Count <= 0)
            {
                errors.Add("Level has no buildable cells.");
            }
        }

        // The imported base covers several cells past the road's end: no gate, mining node or nest may lie under it, and no
        // road but the main road's own last stretch (the base's doorstep) may run beneath it.
        private static void CheckBaseFootprint(LevelDefinition level, GridMap grid, List<string> errors)
        {
            BaseArtDefinition art = level.Theme != null ? level.Theme.BaseArt : null;
            Vector2Int[] main = level.MainRoad;
            if (art == null || main.Length == 0)
            {
                return;
            }

            Vector3 centre = LevelVisualBuilder.BasePosition(level);
            Quaternion facing = LevelVisualBuilder.BaseFacing(level);
            bool Under(Vector2Int cell) => art.Covers(grid.CellToWorld(cell), centre, facing, 0f);
            foreach (BlockadeSpot gate in level.Blockades)
            {
                if (art.Covers(level.Road.CentreOf(gate.Cell), centre, facing, 0f))
                {
                    errors.Add($"The gate at {gate.Cell} stands under the base.");
                }
            }

            foreach (Vector2Int mine in level.MineCells)
            {
                if (Under(mine))
                {
                    errors.Add($"The mining node at {mine} lies under the base.");
                }
            }

            foreach (ElementNest nest in level.Nests)
            {
                if (Under(nest.Cell))
                {
                    errors.Add($"The {nest.Element} nest at {nest.Cell} lies under the base.");
                }
            }

            // C2-F1: a split centre base has a doorstep on each of its roads.
            float doorstep = (BaseDoorstepCells + 0.5f) * level.CellSize;
            foreach (Vector2Int cell in level.Road.Cells)
            {
                if (Under(cell) && !BaseFronts.NearAnyDoorstep(level, cell, doorstep))
                {
                    errors.Add($"The road cell {cell} runs under the base beyond its doorstep.");
                }
            }
        }

        // A mining node on the road, on liquid or outside the grid could never be reached or built around.
        // S5 M7b: the rocks are gameplay: a burrowing boss comes up out of them.
        private static void CheckBurrowRocks(LevelDefinition level, GridMap grid, List<string> errors)
        {
            Vector2[] rocks = level.BurrowRocks;
            if (rocks.Length != 0 && rocks.Length != level.BurrowSpots.Length)
            {
                errors.Add($"{rocks.Length} burrow rocks for {level.BurrowSpots.Length} burrow spots.");
            }

            HashSet<Vector2Int> closed = ClosedCells(level);
            foreach (Vector2 rock in rocks)
            {
                float toRoad = float.PositiveInfinity;
                foreach (Vector2Int cell in level.Road.Cells)
                {
                    toRoad = Mathf.Min(toRoad, (cell - rock).magnitude);
                }

                if (toRoad > MostRockToRoadCells)
                {
                    errors.Add($"Burrow rock {rock} does not lie beside a road.");
                }

                for (int x = 0; x < grid.Size.x; x++)
                {
                    for (int y = 0; y < grid.Size.y; y++)
                    {
                        var cell = new Vector2Int(x, y);
                        if (LevelDefinition.UnderBurrowRock(rock, cell))
                        {
                            CheckRockCell(level, rock, cell, closed, errors);
                        }
                    }
                }
            }
        }

        private static void CheckRockCell(LevelDefinition level, Vector2 rock, Vector2Int cell, HashSet<Vector2Int> closed, List<string> errors)
        {
            if (level.Road.IsRoad(cell) || !closed.Contains(cell) || System.Array.IndexOf(level.SecondLineCells, cell) >= 0 || System.Array.IndexOf(level.MineCells, cell) >= 0)
            {
                errors.Add($"Burrow rock {rock} covers {cell}, which is road, open, second line or ore.");
            }

            foreach (BlockadeSpot gate in level.Blockades)
            {
                if ((gate.Cell - cell).magnitude <= RockToGateCells)
                {
                    errors.Add($"Burrow rock {rock} closes {cell} in the kill zone of the gate at {gate.Cell}.");
                }
            }
        }

        private static HashSet<Vector2Int> ClosedCells(LevelDefinition level)
        {
            var closed = new HashSet<Vector2Int>(level.BlockedCells);
            closed.UnionWith(level.ClearedCells);
            return closed;
        }

        // S5 M7b: where every burrowing boss of the level stands after a burrow: on its road, in front of the next gate,
        // reached from its rock over ground no gun can stand on.
        private static void CheckBurrowLandings(LevelDefinition level, List<string> errors)
        {
            if (level.BurrowSpots.Length == 0)
            {
                return;
            }

            HashSet<Vector2Int> closed = ClosedCells(level);
            foreach (EnemyDefinition boss in Burrowers(level))
            {
                BurrowPower power = boss.Boss.Burrow;
                var landings = new BurrowLandings(level, power.SpotBesideRoad, power.GateClearance);
                foreach (BurrowLanding landing in landings.All)
                {
                    Vector2Int cell = level.BurrowSpots[landing.Spot];
                    float spot = landings.Road.Project(landing.SpotPoint, out _);
                    if (!level.Road.IsRoad(level.Grid.WorldToCell(landing.Stand)))
                    {
                        errors.Add($"{boss.name} stands off its road after it came up at {cell}.");
                    }

                    if (landing.Progress > spot + WayStepCells || landings.NextGateAfter(landing.Progress) - landing.Progress < power.GateClearance * level.CellSize - WayStepCells)
                    {
                        errors.Add($"{boss.name} stands at or past a gate after it came up at {cell}.");
                    }

                    if (level.BurrowRocks.Length > 0 && !landing.Rock.HasValue)
                    {
                        errors.Add($"The rock of burrow spot {cell} lies more than {LevelDefinition.MostBurrowRockCells} cells from where {boss.name} stands.");
                    }
                    else if (landing.Rock.HasValue && !WayIsClear(level, landing.Rock.Value, landing.Stand, closed))
                    {
                        errors.Add($"Between the rock of burrow spot {cell} and the road lies a cell a gun can stand on.");
                    }
                }
            }
        }

        private static bool WayIsClear(LevelDefinition level, Vector3 from, Vector3 to, HashSet<Vector2Int> closed)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt((to - from).magnitude / (WayStepCells * level.CellSize)));
            for (int i = 0; i <= steps; i++)
            {
                Vector2Int cell = level.Grid.WorldToCell(Vector3.Lerp(from, to, i / (float)steps));
                if (level.Grid.Contains(cell) && !level.Road.IsRoad(cell) && !closed.Contains(cell))
                {
                    return false;
                }
            }

            return true;
        }

        private static HashSet<EnemyDefinition> Burrowers(LevelDefinition level)
        {
            var burrowers = new HashSet<EnemyDefinition>();
            foreach (DifficultyWaves set in level.DifficultyWaves)
            {
                foreach (WaveDefinition wave in set.Waves)
                {
                    foreach (SpawnGroup group in wave.Groups)
                    {
                        if (group.Enemy != null && group.Enemy.Boss != null && group.Enemy.Boss.Signature == BossSignature.Burrow)
                        {
                            burrowers.Add(group.Enemy);
                        }
                    }
                }
            }

            return burrowers;
        }

        private static void CheckMines(LevelDefinition level, GridMap grid, List<string> errors)
        {
            foreach (Vector2Int cell in level.MineCells)
            {
                if (!grid.Contains(cell) || level.Road.IsRoad(cell) || level.Terrain.IsLiquid(cell))
                {
                    errors.Add($"Mining node at {cell} is outside the grid, on the road or on liquid.");
                }
            }
        }

        // Every road must end where the main road ends, at the base. A side road that stops at a junction would
        // make its enemies count as having reached the base without walking there.
        private static void CheckRoadsReachBase(LevelDefinition level, List<string> errors)
        {
            Vector2Int[] main = level.MainRoad;
            if (main.Length == 0)
            {
                return;
            }

            // C2-F1: or, on a split centre base, at the base from its own side (BaseFronts).
            Vector2Int baseCell = main[main.Length - 1];
            List<int> approaches = BaseFronts.ApproachPaths(level);
            for (int p = 0; p < level.Paths.Length; p++)
            {
                EnemyPath path = level.Paths[p];
                if (!path.Flying && path.Waypoints != null && path.Waypoints.Length > 0 && path.Waypoints[path.Waypoints.Length - 1] != baseCell && !approaches.Contains(p))
                {
                    errors.Add($"Road path {p} '{path.Name}' does not end at the base {baseCell}.");
                }
            }
        }

        private static void CheckTowers(LevelDefinition level, List<string> errors)
        {
            if (level.AvailableTowers.Length == 0)
            {
                errors.Add("Level has no available towers.");
            }

            foreach (var tower in level.AvailableTowers)
            {
                if (tower == null)
                {
                    errors.Add("Available towers contains an empty entry.");
                }
            }
        }

        // C3-F1: a combination is made of two guns the level sells, and its merged gun is never sold itself.
        private static void CheckRecipes(LevelDefinition level, List<string> errors)
        {
            var seen = new HashSet<Towers.CombineRecipe>();
            foreach (Towers.CombineRecipe recipe in level.Recipes)
            {
                if (recipe == null || recipe.First == null || recipe.Second == null || recipe.Result == null)
                {
                    errors.Add("Recipes contains an empty entry or one without its two guns and its result.");
                    continue;
                }

                if (!seen.Add(recipe))
                {
                    errors.Add($"Recipe {recipe.name} is listed twice.");
                }

                foreach (Towers.TowerDefinition parent in new[] { recipe.First, recipe.Second })
                {
                    if (System.Array.IndexOf(level.AvailableTowers, parent) < 0)
                    {
                        errors.Add($"Recipe {recipe.name} needs the {parent.name}, which the level does not sell.");
                    }
                }

                if (System.Array.IndexOf(level.AvailableTowers, recipe.Result) >= 0)
                {
                    errors.Add($"The merged gun {recipe.Result.name} is on the build bar; it only comes from its recipe.");
                }
            }
        }

        private static void CheckBlockades(LevelDefinition level, List<string> errors)
        {
            RoadCorridor road = level.Road;
            var seen = new HashSet<Vector2Int>();

            foreach (BlockadeSpot spot in level.Blockades)
            {
                if (spot.Blockade == null || !spot.Blockade.BlocksGroundEnemies)
                {
                    errors.Add($"Blockade at {spot.Cell} has no blockade definition.");
                }

                // The gate is centred and turned from its cell, which only works on the row the route runs along.
                if (road.RowOf(spot.Cell) != 0 || road.IsPlaza(spot.Cell))
                {
                    errors.Add($"Blockade at {spot.Cell} is not on the first row of a road, or lies on a plaza.");
                }

                if (!seen.Add(spot.Cell))
                {
                    errors.Add($"Blockade at {spot.Cell} is listed twice.");
                }
            }
        }

        /// <summary>
        /// What a level may be generated with but a round must know of (S5 review, ruling 7): an event of a kind the
        /// schedule gives no behaviour yet does nothing on its wave (<see cref="LevelEventSchedule.HasBehaviour"/>).
        /// No error, so the level specs can name the kind before its mechanics land; the generator logs these and
        /// the tests hold the list to the kinds known to be pending.
        /// </summary>
        public static void Warnings(LevelDefinition level, List<string> warnings)
        {
            var pending = new List<LevelEventKind>();
            LevelEventSchedule.Pending(level.Events, pending);
            foreach (LevelEventKind kind in pending)
            {
                warnings.Add($"{level.name}: a {kind} event is written on the level, but the kind has no behaviour yet: nothing happens on its wave.");
            }
        }

        // S5: roads that open or close during the level, against its gates and the waves of every difficulty it stores.
        private static void CheckRoutes(LevelDefinition level, List<string> errors)
        {
            if (level.Routes.Length == 0)
            {
                return;
            }

            var difficulties = new List<DifficultyProfile>();
            foreach (DifficultyWaves set in level.DifficultyWaves)
            {
                if (set.Difficulty != null)
                {
                    difficulties.Add(set.Difficulty);
                }
            }

            RouteChecks.Check(level, difficulties, errors);
        }

        private static void CheckWaves(LevelDefinition level, List<string> errors)
        {
            if (level.DifficultyWaves.Length == 0)
            {
                errors.Add("Level has no waves.");
            }

            foreach (DifficultyWaves set in level.DifficultyWaves)
            {
                if (set.Difficulty == null || set.Waves == null || set.Waves.Length == 0)
                {
                    errors.Add("A difficulty entry has no difficulty or no waves.");
                    continue;
                }

                for (int i = 0; i < set.Waves.Length; i++)
                {
                    string wave = $"{set.Difficulty.name} {i + 1}";
                    foreach (SpawnGroup group in set.Waves[i].Groups)
                    {
                        CheckGroup(level, wave, i + 1, group, set.Difficulty, errors);
                    }

                    if (!WaveBounty.IsValid(set.Waves[i].BountyShare))
                    {
                        errors.Add($"Wave {wave} pays a share of {set.Waves[i].BountyShare} of its bounties: it must lie from 0 to 1.");
                    }

                    WaveShape.Check(wave, set.Waves[i], set.Difficulty, errors);
                }
            }
        }

        private static void CheckGroup(LevelDefinition level, string wave, int waveNumber, SpawnGroup group, DifficultyProfile difficulty, List<string> errors)
        {
            if (group.Enemy == null)
            {
                errors.Add($"Wave '{wave}' has a group without an enemy.");
                return;
            }

            if (group.PathIndex < 0 || group.PathIndex >= level.Paths.Length)
            {
                errors.Add($"Wave '{wave}' sends {group.Enemy.name} along path {group.PathIndex}, which does not exist.");
                return;
            }

            bool airEnemy = group.Enemy.Flies;
            if (!airEnemy && level.Paths[group.PathIndex].Flying)
            {
                errors.Add($"Wave '{wave}' sends ground enemy {group.Enemy.name} along flying path {group.PathIndex}.");
            }

            if (group.Source == SpawnSource.Gate)
            {
                return;
            }

            if (group.Source == SpawnSource.Entrance)
            {
                if (level.BossEntrance.Kind == EntranceKind.Gate)
                {
                    errors.Add($"Wave '{wave}' sends {group.Enemy.name} through the boss entrance, but the level has none.");
                }

                return;
            }

            if (group.Source == SpawnSource.Nest)
            {
                CheckNestGroup(level, wave, waveNumber, group, difficulty, errors);
                return;
            }

            // A pool spawn needs a pool of that kind to come out of, and only walkers climb out of pools.
            if (airEnemy)
            {
                errors.Add($"Wave '{wave}' sends flyer {group.Enemy.name} out of a {group.Source} pool.");
            }

            if (new LiquidPools(level).Count(LiquidPools.KindOf(group.Source)) == 0)
            {
                errors.Add($"Wave '{wave}' sends {group.Enemy.name} out of a {group.Source} pool, but the level has none.");
            }
        }

        /// <summary>
        /// A group of at most this many walkers out of a nest must have an authored nest when the level offers it more than one
        /// (round 74, Docs/BALANCE_CRITIC_2026-11-17.md): so few creatures decide alone whether a rift is used at all, and a draw
        /// made Landing Site's rift behind the gate a coin flip per run. Bigger groups average out over the nests and may draw.
        /// </summary>
        public const int SmallNestGroup = 2;

        // A nest spawn needs a creature with an element and a nest of that element to come out of; an authored nest must be
        // one of those, and a small group of walkers with a choice of nests must have one. A sinkhole (C2-F6) counts only
        // from the wave it opens on.
        private static void CheckNestGroup(LevelDefinition level, string wave, int waveNumber, SpawnGroup group, DifficultyProfile difficulty, List<string> errors)
        {
            if (group.Nest > 0 && group.Nest <= level.Nests.Length && !level.Nests[group.Nest - 1].OpenOn(waveNumber))
            {
                errors.Add($"Wave '{wave}' sends {group.Enemy.name} out of nest {group.Nest}, a sinkhole that opens only at wave {level.Nests[group.Nest - 1].OpensAtWave}.");
                return;
            }

            // S5 round A: a walker without an element may come out of the nest the level names for it, and of no other.
            if (group.Enemy.Element == Element.None)
            {
                bool named = group.Nest > 0 && group.Nest <= level.Nests.Length && NestAssignment.MaySend(level.Nests[group.Nest - 1].Element, group.Enemy);
                if (!named)
                {
                    errors.Add($"Wave '{wave}' sends {group.Enemy.name} out of a nest, but it has no element and the wave names no nest for it.");
                }

                return;
            }

            int candidates = 0;
            int shut = 0;
            foreach (ElementNest nest in level.Nests)
            {
                bool own = nest.Element == group.Enemy.Element;
                candidates += own && nest.OpenOn(waveNumber) ? 1 : 0;
                shut += own && !nest.OpenOn(waveNumber) ? 1 : 0;
            }

            if (candidates == 0)
            {
                errors.Add(shut > 0
                    ? $"Wave '{wave}' sends {group.Enemy.name} out of a {group.Enemy.Element} nest, but the level's only ones are sinkholes that open later."
                    : $"Wave '{wave}' sends {group.Enemy.name} out of a {group.Enemy.Element} nest, but the level has none.");
                return;
            }

            if (group.Nest > 0)
            {
                if (group.Nest > level.Nests.Length || level.Nests[group.Nest - 1].Element != group.Enemy.Element)
                {
                    errors.Add($"Wave '{wave}' sends {group.Enemy.name} out of nest {group.Nest}, which is not a {group.Enemy.Element} nest of the level.");
                }

                return;
            }

            int count = WaveScheduler.CountOf(group, difficulty);
            if (!group.Enemy.Flies && candidates > 1 && count <= SmallNestGroup)
            {
                errors.Add($"Wave '{wave}' draws a nest for {count} {group.Enemy.name} out of {candidates}: a nest group of at most {SmallNestGroup} walkers needs an authored nest (SpawnGroup.Nest).");
            }
        }

        /// <summary>Largest share of its road a creature from a nest or pool may skip; the rest it must walk under the guns.</summary>
        public const float MaxNestRoadShare = 0.6f;

        // A nest must leave the creatures a real walk: the point where they join the road may not lie past most of it.
        private static void CheckNestDistance(LevelDefinition level, ElementNest nest, List<string> errors)
        {
            Vector3 start = level.Grid.CellToWorld(nest.Cell);
            Vector3[] route = OffRoadRoute.Build(level, start, out float progress);
            float remaining = 0f;
            for (int i = 1; i < route.Length; i++)
            {
                remaining += Vector3.Distance(route[i - 1], route[i]);
            }

            float share = progress / Mathf.Max(0.01f, progress + remaining);
            if (share > MaxNestRoadShare)
            {
                errors.Add($"{nest.Element} nest at {nest.Cell} joins the road {share:P0} of the way to the base; at most {MaxNestRoadShare:P0} is allowed.");
            }
        }

        // Round 60 (Remco on Shard Ridge: "looks like a spawn inside a spawn"): the living spawn props (the route gates' mounds
        // on the ground, their pods at flight height, the nests) seen from the play camera may not cover one another. A pod is
        // judged where it shows: projected along the camera's view onto the ground, where a hovering pod over a lane's first
        // cell sits over the mound of a road that starts 1.5 cells beside it.
        private static void CheckSpawnProps(LevelDefinition level, List<string> errors)
        {
            List<SpawnProp> props = SpawnProps(level);
            for (int a = 0; a < props.Count; a++)
            {
                for (int b = a + 1; b < props.Count; b++)
                {
                    float apart = Vector2.Distance(props[a].Seen, props[b].Seen);
                    if (apart < props[a].Radius + props[b].Radius)
                    {
                        errors.Add($"{props[a].Name} and {props[b].Name} cover each other from the play camera ({apart:0.00} m apart, need {props[a].Radius + props[b].Radius:0.00}).");
                    }
                }
            }
        }

        /// <summary>A spawn prop as the play camera sees it: where on the ground it shows and how far round that it reaches.</summary>
        public readonly struct SpawnProp
        {
            public readonly string Name;
            public readonly Vector2 Seen;
            public readonly float Radius;

            public SpawnProp(string name, Vector2 seen, float radius)
            {
                Name = name;
                Seen = seen;
                Radius = radius;
            }
        }

        /// <summary>A route gate's footprint across (README round 25b: GateScale 1 keeps the old 1.9).</summary>
        public const float GateFootprint = 1.9f;

        /// <summary>A living nest's footprint across (the burrow's slabs, about two cells).</summary>
        public const float NestFootprint = 2.2f;

        /// <summary>The level's living spawn props (none without living spawn art), each placed where the play camera shows it.</summary>
        public static List<SpawnProp> SpawnProps(LevelDefinition level)
        {
            var props = new List<SpawnProp>();
            SpawnOriginDefinition art = level.SpawnOrigins;
            if (art == null)
            {
                return props;
            }

            CameraSettings camera = level.Camera;
            Vector3 view = Quaternion.Euler(camera.PitchDegrees, camera.YawDegrees, 0f) * Vector3.forward;
            for (int p = 0; p < level.Paths.Length; p++)
            {
                bool flying = level.Paths[p].Flying;
                Vector3 start = level.Road.Route(p)[0] + (flying ? Vector3.up * art.AirGateHeight : Vector3.zero);
                float scale = art.GateScale * (flying ? art.AirGateScale : 1f);
                props.Add(new SpawnProp($"{(flying ? "air" : "ground")} gate of '{level.Paths[p].Name}'", SeenOnGround(start, view), GateFootprint * scale * 0.5f));
            }

            foreach (ElementNest nest in level.Nests)
            {
                props.Add(new SpawnProp($"{nest.Element} nest at {nest.Cell}", SeenOnGround(level.Grid.CellToWorld(nest.Cell), view), NestFootprint * 0.5f));
            }

            return props;
        }

        /// <summary>Where a point shows on the ground, followed along the camera's view <paramref name="view"/> down to height zero.</summary>
        public static Vector2 SeenOnGround(Vector3 point, Vector3 view)
        {
            float along = view.y < 0f ? point.y / -view.y : 0f;
            return new Vector2(point.x + view.x * along, point.z + view.z * along);
        }

        // Round 88a (Remco built a tower on a nest's opening): nothing the player builds or the level places stands on or
        // in a spawn point, main or surprise. No cell under a nest's slabs, a route gate's mound or an air gate's pod is a
        // build cell, and no mining node lies there (a harvest drone would hover in the opening).
        private static void CheckSpawnClearance(LevelDefinition level, GridMap grid, List<string> errors)
        {
            var build = new BuildGrid(level);
            var mines = new HashSet<Vector2Int>(level.MineCells);
            var cells = new List<Vector2Int>();
            foreach (SpawnClearance.Prop prop in SpawnClearance.Props(level))
            {
                cells.Clear();
                SpawnClearance.Collect(prop, grid, cells);
                foreach (Vector2Int cell in cells)
                {
                    if (build.CanBuild(cell))
                    {
                        errors.Add($"Cell {cell} is a build cell on the {prop.Name}: a tower there would stand in the spawn point.");
                    }
                    else if (mines.Contains(cell))
                    {
                        errors.Add($"The mining node at {cell} lies on the {prop.Name}.");
                    }
                }
            }
        }

        // A nest lies on the grid, off the road, in terrain that suits its element: water, lava and sand nests in
        // that liquid, the rest on dry ground.
        private static void CheckNests(LevelDefinition level, GridMap grid, List<string> errors)
        {
            foreach (ElementNest nest in level.Nests)
            {
                if (!grid.Contains(nest.Cell) || level.Road.IsRoad(nest.Cell))
                {
                    errors.Add($"{nest.Element} nest at {nest.Cell} is off the grid or on the road.");
                    continue;
                }

                TerrainKind kind = level.Terrain.KindAt(nest.Cell);
                TerrainKind wanted = NestTerrain(nest.Element);
                bool liquidNest = TerrainMap.IsLiquid(wanted);
                if (nest.IsSinkhole)
                {
                    CheckSinkhole(level, nest, kind, errors);
                }
                else if (liquidNest ? kind != wanted : TerrainMap.IsLiquid(kind))
                {
                    errors.Add($"{nest.Element} nest at {nest.Cell} sits in {kind}, not in {wanted}.");
                }

                if (nest.IsSinkhole)
                {
                    CheckSinkholeJoin(level, nest, errors);
                }
                else
                {
                    CheckNestDistance(level, nest, errors);
                }
            }
        }

        // C2-F6: a sinkhole may open behind a gate by design (it is a front of its own), so the nests' rule of joining the
        // road early does not hold for it; a gate must still stand between where its creatures join the road and the base.
        // Measured as the walk left to the base, which every road shares.
        private static void CheckSinkholeJoin(LevelDefinition level, ElementNest nest, List<string> errors)
        {
            float left = WalkToBase(level, level.Grid.CellToWorld(nest.Cell));
            float lastGate = float.PositiveInfinity;
            foreach (BlockadeSpot gate in level.Blockades)
            {
                lastGate = Mathf.Min(lastGate, WalkToBase(level, level.Grid.CellToWorld(gate.Cell)));
            }

            if (left <= lastGate)
            {
                errors.Add($"The {nest.Element} sinkhole at {nest.Cell} joins the road behind its last gate: no gate holds what comes out of it.");
            }
        }

        // The way along the road from where a creature at this point joins it to the base.
        private static float WalkToBase(LevelDefinition level, Vector3 start)
        {
            Vector3[] route = OffRoadRoute.Build(level, start, out _);
            float left = 0f;
            for (int i = 2; i < route.Length; i++)
            {
                left += Vector3.Distance(route[i - 1], route[i]);
            }

            return left;
        }

        // C2-F6: a sinkhole breaks open in the field, so it lies on plain level ground whatever its element, and it opens
        // after a quiet wave and its whole warning, within the waves of every difficulty.
        private static void CheckSinkhole(LevelDefinition level, ElementNest nest, TerrainKind kind, List<string> errors)
        {
            if (kind != TerrainKind.Ground)
            {
                errors.Add($"The {nest.Element} sinkhole at {nest.Cell} sits in {kind}: a sinkhole breaks open in plain ground.");
            }

            if (nest.OpensAtWave < ElementNest.FirstSinkholeWave)
            {
                errors.Add($"The {nest.Element} sinkhole at {nest.Cell} opens at wave {nest.OpensAtWave}: its warning needs it to open at wave {ElementNest.FirstSinkholeWave} or later.");
            }

            foreach (DifficultyWaves set in level.DifficultyWaves)
            {
                if (set.Difficulty != null && set.Waves != null && nest.OpensAtWave > set.Waves.Length)
                {
                    errors.Add($"The {nest.Element} sinkhole at {nest.Cell} opens at wave {nest.OpensAtWave}, after the last wave of {set.Difficulty.name} ({set.Waves.Length}).");
                }
            }
        }

        /// <summary>The terrain a nest of an element belongs in; plain ground for elements without a liquid.</summary>
        public static TerrainKind NestTerrain(Element element)
        {
            switch (element)
            {
                case Element.Water:
                    return TerrainKind.Water;
                case Element.Fire:
                    return TerrainKind.Lava;
                case Element.Sand:
                    return TerrainKind.Quicksand;
                case Element.Ice:
                    return TerrainKind.Ice;
                case Element.Bog:
                    return TerrainKind.Bog;
                case Element.Stone:
                    return TerrainKind.Rift;
                default:
                    return TerrainKind.Ground;
            }
        }

        // A pool entrance must name a liquid cell; a ground entrance a plain cell off the road, inside the grid.
        // Ruling 196: a raid lies before the last wave, on a ground road, and the last wave brings the boss it sends.
        private static void CheckBossRaid(LevelDefinition level, List<string> errors)
        {
            string problem = level.RaidProblem();
            if (problem != null)
            {
                errors.Add(char.ToUpperInvariant(problem[0]) + problem.Substring(1));
            }
        }

        private static void CheckBossEntrance(LevelDefinition level, GridMap grid, List<string> errors)
        {
            BossEntrance entrance = level.BossEntrance;
            switch (entrance.Kind)
            {
                case EntranceKind.Pool:
                    if (!level.Terrain.IsLiquid(entrance.Cell))
                    {
                        errors.Add($"Boss entrance names pool cell {entrance.Cell}, which holds no liquid.");
                    }

                    break;
                case EntranceKind.Ground:
                    if (!grid.Contains(entrance.Cell) || level.Road.IsRoad(entrance.Cell) || level.Terrain.IsLiquid(entrance.Cell))
                    {
                        errors.Add($"Boss entrance names ground cell {entrance.Cell}, which is off the grid, on the road or liquid.");
                    }

                    CheckEntranceThreshold(level, entrance.Cell, errors);
                    CheckGateFootprint(level, grid, entrance, errors);
                    break;
            }
        }

        // Round 55: the ruin gate rises on its footprint mid-fight, so a tower standing there would stand through the stone; the
        // footprint must be plain ground on the grid (no road, no liquid) that the build grid never offers.
        private static void CheckGateFootprint(LevelDefinition level, GridMap grid, BossEntrance entrance, List<string> errors)
        {
            if (entrance.Footprint == null || entrance.Footprint.Length == 0)
            {
                return;
            }

            var build = new BuildGrid(level);
            foreach (Vector2Int cell in entrance.Footprint)
            {
                if (!grid.Contains(cell) || level.Road.IsRoad(cell) || level.Terrain.IsLiquid(cell))
                {
                    errors.Add($"The boss entrance's gate footprint names cell {cell}, which is off the grid, on the road or liquid.");
                }
                else if (build.CanBuild(cell))
                {
                    errors.Add($"The boss entrance's gate footprint cell {cell} is a build cell: a tower there would stand through the gate.");
                }
            }
        }

        // A giant breaks out of the ground through a sealed ruin gate (RuinGateView, about six cells wide) and walks out of
        // its threshold: a nest mound there stands in the arch's mouth (round 53, Arena_Ruins), so nests keep their distance.
        private static void CheckEntranceThreshold(LevelDefinition level, Vector2Int entrance, List<string> errors)
        {
            foreach (ElementNest nest in level.Nests)
            {
                if (GroundEntranceRules.CrowdsThreshold(entrance, nest.Cell))
                {
                    errors.Add($"The {nest.Element} nest at {nest.Cell} stands in the threshold of the ground boss entrance at {entrance}.");
                }
            }
        }

        // Every road cell, second rows included, must be on the grid, and a plaza must touch a road through its own
        // cells, or enemies could never walk onto it.
        private static void CheckRoad(LevelDefinition level, GridMap grid, List<string> errors)
        {
            RoadCorridor road = level.Road;
            foreach (Vector2Int cell in road.Cells)
            {
                if (!grid.Contains(cell))
                {
                    errors.Add($"Road cell {cell} is outside the grid.");
                }
            }

            var reached = new HashSet<Vector2Int>();
            var open = new Queue<Vector2Int>();
            foreach (Vector2Int cell in road.PlazaCells)
            {
                if (road.RowOf(cell) >= 0 || TouchesRoad(road, cell))
                {
                    reached.Add(cell);
                    open.Enqueue(cell);
                }
            }

            while (open.Count > 0)
            {
                Vector2Int cell = open.Dequeue();
                foreach (Vector2Int step in Steps)
                {
                    Vector2Int next = cell + step;
                    if (road.IsPlaza(next) && reached.Add(next))
                    {
                        open.Enqueue(next);
                    }
                }
            }

            foreach (Vector2Int cell in road.PlazaCells)
            {
                if (!reached.Contains(cell))
                {
                    errors.Add($"Plaza cell {cell} is not connected to a road.");
                }
            }
        }

        private static bool TouchesRoad(RoadCorridor road, Vector2Int cell)
        {
            foreach (Vector2Int step in Steps)
            {
                if (road.RowOf(cell + step) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Every cell one road path crosses, including the cells between waypoints.</summary>
        public static IEnumerable<Vector2Int> LandPathCells(Vector2Int[] path)
        {
            for (int i = 0; i < path.Length; i++)
            {
                if (i == 0)
                {
                    yield return path[0];
                    continue;
                }

                Vector2Int from = path[i - 1];
                Vector2Int to = path[i];
                if (from.x != to.x && from.y != to.y)
                {
                    // Not axis aligned: reported by CheckPaths, and stepping would never reach the target.
                    yield return to;
                    continue;
                }

                var step = new Vector2Int(System.Math.Sign(to.x - from.x), System.Math.Sign(to.y - from.y));
                Vector2Int cell = from;

                while (cell != to)
                {
                    cell += step;
                    yield return cell;
                }
            }
        }
    }
}
