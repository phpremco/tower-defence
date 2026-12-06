using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// Puts a level's environment kit on the field from its set: the pieces <see cref="EnvironmentLayout"/> asks for,
    /// small scatter on the natural ground (pebbles and splinters round the field, shells round the nests), crystal
    /// veins in the open and silhouettes far behind the field in the mist. Everything goes to the instancer; the
    /// placement is deterministic, so a level looks the same every time.
    /// </summary>
    public static class EnvironmentKitBuilder
    {
        private const float ScatterScaleMin = 0.7f;
        private const float ScatterScaleSpread = 0.6f;
        private const float ScatterJitter = 0.8f;
        private const float SlopeFitCells = 0.5f;
        private const float MaxVeinSlope = 0.45f;
        private const int ScatterReachCells = 6;
        private const float NestScatterMin = 0.7f;
        private const int NestScatterCount = 7;
        private const float PadHalf = 0.47f;
        private const float SilhouetteSpread = 1.4f;

        // A piece this many times as long as it is thin is a long one; this much of its way along the view is end-on.
        private const float LongPiece = 3f;
        private const float EndOnShare = 0.8f;

        /// <summary>Lays the kit, scatter, veins and silhouettes; returns the layout (for tests and reports).</summary>
        public static EnvironmentLayout Build(LevelDefinition level, EnvironmentSet set, TerrainField field, EnvironmentInstancer instancer, bool low)
        {
            EnvironmentLayout layout = new EnvironmentLayout(level, field).Build(set.CliffInsetCells, set.CliffSideReach);
            var clearance = new StructureClearance(level);
            bool sweptBanks = set.HasBankSweeps;
            foreach (EnvironmentPlacement placement in layout.Placements)
            {
                // Buildable ground is plain ground at rest; the free cells show on the ground only while placing (BuildPadHighlight).
                if (placement.Kind == EnvironmentPieceKind.BuildPad && !set.ShowBuildPads)
                {
                    continue;
                }

                // Pools with swept banks (round 24b) lose the square bank kit: the sweep follows their round shore.
                if (sweptBanks && IsSquareBank(placement.Kind))
                {
                    continue;
                }

                EnvironmentMesh piece = set.Piece(placement.Kind);
                if (piece == null || !piece.IsValid)
                {
                    continue;
                }

                if (!IsDecor(placement.Kind))
                {
                    instancer.Add(piece, placement.Matrix, low);
                }
                else if (!clearance.Blocks(placement.Position, StructureClearance.Reach(piece.Mesh, placement.Matrix * piece.Node)))
                {
                    instancer.AddDecor(piece, placement.Matrix, low);
                }
            }

            LiquidBankBuilder.Build(field, set, instancer, instancer.transform, low);
            var natural = new NaturalGround(level);
            PlaceScatter(level, set, field, instancer, low, natural, clearance);
            PlaceNestScatter(level, set, field, instancer, low, natural, clearance);
            PlaceSilhouettes(level, set, field, instancer, low, clearance);
            return layout;
        }

        // A decoration piece, unless it would reach into a structure; a nest's own shells may lie in its ring.
        private static void AddClear(EnvironmentInstancer instancer, StructureClearance clearance, EnvironmentMesh piece, Matrix4x4 matrix, bool low, bool nestDressing)
        {
            if (piece == null || !piece.IsValid || clearance.Blocks(matrix.GetColumn(3), StructureClearance.Reach(piece.Mesh, matrix * piece.Node), nestDressing))
            {
                return;
            }

            instancer.AddDecor(piece, matrix, low);
        }

        private static bool IsSquareBank(EnvironmentPieceKind kind) =>
            kind == EnvironmentPieceKind.BankStraight || kind == EnvironmentPieceKind.BankOuterCorner || kind == EnvironmentPieceKind.BankInnerCorner;

        // The road kit, the pads, the plinths and the burrows belong to the structures; everything else is decoration that keeps clear of them.
        private static bool IsDecor(EnvironmentPieceKind kind)
        {
            switch (kind)
            {
                case EnvironmentPieceKind.CliffStraight:
                case EnvironmentPieceKind.CliffOuterCorner:
                case EnvironmentPieceKind.CliffInnerCorner:
                case EnvironmentPieceKind.BankStraight:
                case EnvironmentPieceKind.BankOuterCorner:
                case EnvironmentPieceKind.BankInnerCorner:
                case EnvironmentPieceKind.TerraceStep:
                case EnvironmentPieceKind.TerraceStepOuter:
                case EnvironmentPieceKind.RiftShort:
                case EnvironmentPieceKind.RiftMedium:
                case EnvironmentPieceKind.RiftLong:
                case EnvironmentPieceKind.RiftCap:
                case EnvironmentPieceKind.CrystalVein:
                    return true;
                default:
                    return false;
            }
        }

        // Where small things may lie: not on the road, a pool or a build pad.
        private sealed class NaturalGround
        {
            private readonly LevelDefinition _level;
            private readonly BuildGrid _build;

            public NaturalGround(LevelDefinition level)
            {
                _level = level;
                _build = new BuildGrid(level);
            }

            public bool Free(Vector3 position)
            {
                GridMap grid = _level.Grid;
                Vector2Int cell = grid.WorldToCell(position);
                if (_level.Road.IsRoad(cell) || _level.ViewTerrain.IsLiquid(cell))
                {
                    return false;
                }

                // On a build cell only the thin seam between the pads is free.
                Vector3 local = position - grid.CellToWorld(cell);
                bool onPad = Mathf.Abs(local.x) < PadHalf * grid.CellSize && Mathf.Abs(local.z) < PadHalf * grid.CellSize;
                return !(_build.CanBuild(cell) && onPad);
            }
        }

        // One small piece per few cells of open ground round the field and on the blocked cells, a vein now and then.
        private static void PlaceScatter(LevelDefinition level, EnvironmentSet set, TerrainField field, EnvironmentInstancer instancer, bool low, NaturalGround natural, StructureClearance clearance)
        {
            if (set.Scatter.Length == 0)
            {
                return;
            }

            GridMap grid = level.Grid;
            EnvironmentMesh vein = set.Piece(EnvironmentPieceKind.CrystalVein);
            int reachX = Mathf.Min(ScatterReachCells, field.MarginCellsX - 1);
            int reachZ = Mathf.Min(ScatterReachCells, field.MarginCellsZ - 1);
            for (int x = -reachX; x < grid.Size.x + reachX; x++)
            {
                for (int y = -reachZ; y < grid.Size.y + reachZ; y++)
                {
                    float roll = TerrainNoise.Hash(x, y, 11);
                    Vector3 centre = grid.CellToWorld(new Vector2Int(x, y));
                    var spot = new Vector3(
                        centre.x + (TerrainNoise.Hash(x, y, 12) - 0.5f) * ScatterJitter * grid.CellSize,
                        0f,
                        centre.z + (TerrainNoise.Hash(x, y, 13) - 0.5f) * ScatterJitter * grid.CellSize);
                    if (!natural.Free(spot))
                    {
                        continue;
                    }

                    float yaw = TerrainNoise.Hash(x, y, 14) * 360f;
                    spot.y = field.HeightAt(spot.x, spot.z);
                    // Round 39: veins and scatter lie on the slope; flat on a bank a glowing vein stood out of it as a hard line.
                    Quaternion lying = OnSlope(field, spot, yaw);
                    if (vein != null && roll < set.VeinChance)
                    {
                        // A vein is a flat slab: on a steep bank no tilt hides its edge, so it grows only where the ground is gentle.
                        if (field.SlopeAt(spot.x, spot.z) > MaxVeinSlope)
                        {
                            continue;
                        }

                        AddClear(instancer, clearance, vein, Matrix4x4.TRS(spot, lying, Vector3.one), low, false);
                    }
                    else if (roll < set.VeinChance + set.ScatterChance)
                    {
                        EnvironmentMesh piece = set.Scatter[(int)(TerrainNoise.Hash(x, y, 15) * set.Scatter.Length) % set.Scatter.Length];
                        float scale = ScatterScaleMin + TerrainNoise.Hash(x, y, 16) * ScatterScaleSpread;
                        AddClear(instancer, clearance, piece, Matrix4x4.TRS(spot, lying, Vector3.one * scale), low, false);
                    }
                }
            }
        }

        // A turn about the vertical, then tipped onto the plane the ground makes round the spot (fitted over a cell's half).
        private static Quaternion OnSlope(TerrainField field, Vector3 spot, float yaw)
        {
            float radius = field.CellSize * SlopeFitCells;
            float dx = field.HeightAt(spot.x + radius, spot.z) - field.HeightAt(spot.x - radius, spot.z);
            float dz = field.HeightAt(spot.x, spot.z + radius) - field.HeightAt(spot.x, spot.z - radius);
            Vector3 normal = new Vector3(-dx, 2f * radius, -dz).normalized;
            return Quaternion.FromToRotation(Vector3.up, normal) * Quaternion.Euler(0f, yaw, 0f);
        }

        // Shell fragments in a loose ring round every nest.
        private static void PlaceNestScatter(LevelDefinition level, EnvironmentSet set, TerrainField field, EnvironmentInstancer instancer, bool low, NaturalGround natural, StructureClearance clearance)
        {
            if (set.NestScatter.Length == 0)
            {
                return;
            }

            foreach (ElementNest nest in level.Nests)
            {
                Vector3 centre = level.Grid.CellToWorld(nest.Cell);
                for (int i = 0; i < NestScatterCount; i++)
                {
                    float angle = TerrainNoise.Hash(nest.Cell.x, nest.Cell.y, 20 + i) * 360f;
                    float distance = Mathf.Lerp(NestScatterMin, set.NestScatterRadius, TerrainNoise.Hash(nest.Cell.x, nest.Cell.y, 40 + i));
                    Vector3 spot = centre + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * distance;
                    if (!natural.Free(spot))
                    {
                        continue;
                    }

                    spot.y = field.HeightAt(spot.x, spot.z);
                    EnvironmentMesh piece = set.NestScatter[i % set.NestScatter.Length];
                    float scale = ScatterScaleMin + TerrainNoise.Hash(nest.Cell.x, nest.Cell.y, 60 + i) * ScatterScaleSpread;
                    AddClear(instancer, clearance, piece, Matrix4x4.TRS(spot, Quaternion.Euler(0f, angle * 3f, 0f), Vector3.one * scale), low, true);
                }
            }
        }

        // True when a long piece (a ridge) would lie along the view. Its flat cut end then faces the camera, near the
        // field: over Kestrel Drop it read as a grey block hanging in the air.
        private static bool StandsEndOn(EnvironmentMesh piece, float yaw)
        {
            Vector3 size = piece.Mesh.bounds.size;
            Vector3 along = size.x >= size.y && size.x >= size.z ? new Vector3(size.x, 0f, 0f) : size.y >= size.z ? new Vector3(0f, size.y, 0f) : new Vector3(0f, 0f, size.z);
            float narrow = Mathf.Min(size.x, Mathf.Min(size.y, size.z));
            if (along.magnitude < narrow * LongPiece)
            {
                return false;
            }

            Vector3 way = Quaternion.Euler(0f, yaw, 0f) * piece.Node.MultiplyVector(along);
            way.y = 0f;
            return Mathf.Abs(way.normalized.z) > EndOnShare;
        }

        // Tall shapes far behind the back wall and the flanks, half lost in the mist, so the world reads as bigger.
        private static void PlaceSilhouettes(LevelDefinition level, EnvironmentSet set, TerrainField field, EnvironmentInstancer instancer, bool low, StructureClearance clearance)
        {
            int count = set.SilhouetteCount;
            if (set.Silhouettes.Length == 0 || count == 0)
            {
                return;
            }

            Vector2 half = level.WorldSize * 0.5f;
            float cell = level.CellSize;
            float far = Mathf.Min(set.SilhouetteDistance.y, field.MarginCellsZ - 1);
            for (int i = 0; i < count; i++)
            {
                float x = Mathf.Lerp(-half.x, half.x, (i + 0.5f) / count) * SilhouetteSpread;
                float depth = Mathf.Lerp(set.SilhouetteDistance.x, far, TerrainNoise.Hash(i, count, 30));
                var spot = new Vector3(x, 0f, half.y + depth * cell);
                spot.y = field.HeightAt(spot.x, spot.z);
                EnvironmentMesh piece = set.Silhouettes[(int)(TerrainNoise.Hash(i, 7, 31) * set.Silhouettes.Length) % set.Silhouettes.Length];
                float yaw = TerrainNoise.Hash(i, 7, 32) * 360f;
                if (StandsEndOn(piece, yaw))
                {
                    yaw += 90f;
                }

                AddClear(instancer, clearance, piece, Matrix4x4.TRS(spot, Quaternion.Euler(0f, yaw, 0f), Vector3.one), low, false);
            }
        }
    }
}
