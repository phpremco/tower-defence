using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// The glowing veins that run over the ground to a landmark (C3 level 9: every road shows that the crystal points at the
    /// pit): one line of pieces from each of the landmark's start cells to its rim. The pieces are the set's landmarks of
    /// these names; a level without starts, or a set without the pieces, gets nothing. A piece that would lie on a road (with
    /// its gates), liquid, a mine or a nest is left out: the line goes on behind it. Most open ground is build cells, so
    /// there a vein lies nearly flat: a tower stands on it and the cell reads as any other. View only: nothing here is read
    /// by the game.
    /// </summary>
    public static class VeinLineBuilder
    {
        public const string TipName = "Vein_Tip";
        public const string LineName = "Vein_Line_A";
        public const string OtherLineName = "Vein_Line_B";
        public const string JoinName = "Vein_Join";

        // From the pit's pivot to its rim at scale 1, and the length every piece is modelled at (rC3ART IMPORT.md).
        private const float RimCells = 2.1f;
        private const float PieceCells = 2f;

        // A line of this many pieces or more takes one join in its middle; the side arm would crowd a shorter one.
        private const int JoinFromPieces = 4;

        // Clear of the ground's own bumps; the veins' feet reach below their pivot.
        private const float Lift = 0.01f;

        // How much of its height a piece keeps on a build cell: under the foot of any tower.
        private const float BuildCellRise = 0.35f;

        /// <summary>Lays every landmark's veins; returns how many pieces were placed.</summary>
        public static int Build(LevelDefinition level, EnvironmentSet set, TerrainField field, EnvironmentInstancer instancer, bool low)
        {
            EnvironmentMesh line = set != null ? set.Piece(LineName) : null;
            if (line == null || instancer == null)
            {
                return 0;
            }

            EnvironmentMesh tip = set.Piece(TipName) ?? line;
            EnvironmentMesh other = set.Piece(OtherLineName) ?? line;
            EnvironmentMesh join = set.Piece(JoinName) ?? line;
            BuildGrid build = null;
            int placed = 0;
            foreach (LevelLandmark landmark in level.Landmarks)
            {
                Vector3 pit = level.Grid.CellToWorld(landmark.Cell);
                for (int v = 0; landmark.VeinStarts != null && v < landmark.VeinStarts.Length; v++)
                {
                    Vector3 start = level.Grid.CellToWorld(landmark.VeinStarts[v]);
                    Vector3 way = pit - start;
                    float run = way.magnitude - RimCells * landmark.Scale * level.CellSize;
                    int pieces = Mathf.Max(1, Mathf.RoundToInt(run / (PieceCells * level.CellSize)));
                    if (run <= 0f)
                    {
                        continue;
                    }

                    build ??= new BuildGrid(level);
                    way.Normalize();
                    float stretch = run / pieces / PieceCells;
                    for (int i = 0; i < pieces; i++)
                    {
                        Vector3 at = start + way * (run * (i + 0.5f) / pieces);
                        Vector2Int cell = level.Grid.WorldToCell(at);
                        if (IsTaken(level, cell))
                        {
                            continue;
                        }

                        EnvironmentMesh piece = i == 0 ? tip : pieces >= JoinFromPieces && i == pieces / 2 ? join : i % 2 == 0 ? other : line;
                        at.y = field.HeightAt(at.x, at.z) + Lift;
                        instancer.Add(piece, CausewayBuilder.Frame(at, way, 1f) * Matrix4x4.Scale(new Vector3(stretch, build.CanBuild(cell) ? BuildCellRise : 1f, 1f)), low);
                        placed++;
                    }
                }
            }

            return placed;
        }

        // Where something else shows on the ground: a road, a pool, a mine or a nest.
        private static bool IsTaken(LevelDefinition level, Vector2Int cell)
        {
            if (level.Road.IsRoad(cell) || level.ViewTerrain.IsLiquid(cell) || System.Array.IndexOf(level.MineCells, cell) >= 0)
            {
                return true;
            }

            foreach (ElementNest nest in level.Nests)
            {
                if (nest.Cell == cell)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
