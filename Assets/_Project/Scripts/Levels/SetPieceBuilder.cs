using System.Collections.Generic;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// Stands the dressing that shows for the whole level (<see cref="EnvironmentSet.SetPieces"/> that are not staged) on
    /// its ground, instanced with the rest of the environment. The staged ones are <see cref="SetPieceStageView"/>'s.
    /// A piece the set does not hold is left out. View only.
    /// </summary>
    public static class SetPieceBuilder
    {
        // A footprint is the reach to the mesh box's farthest corner; the piece itself fills about this much of that circle.
        private const float FootprintShare = 0.8f;

        /// <summary>
        /// Where the dressing stands on the field (every piece, staged or not), as circles: the loose decoration keeps off
        /// them. Empty without a set.
        /// </summary>
        public static List<(Vector3 Centre, float Radius)> Footprints(LevelDefinition level, EnvironmentSet set)
        {
            var footprints = new List<(Vector3, float)>();
            if (set == null)
            {
                return footprints;
            }

            foreach (EnvironmentSetPiece piece in set.SetPieces)
            {
                EnvironmentMesh mesh = piece != null ? set.Piece(piece.Mesh) : null;
                if (mesh != null)
                {
                    float reach = StructureClearance.Reach(mesh.Mesh, piece.Placement(level, 0f) * mesh.Node) * FootprintShare;
                    footprints.Add((piece.FlatPosition(level), reach + piece.Clearing * level.CellSize));
                }
            }

            return footprints;
        }

        /// <summary>Returns how many pieces were placed.</summary>
        public static int Build(LevelDefinition level, EnvironmentSet set, TerrainField field, EnvironmentInstancer instancer, bool low)
        {
            if (set == null || instancer == null)
            {
                return 0;
            }

            int placed = 0;
            foreach (EnvironmentSetPiece piece in set.SetPieces)
            {
                EnvironmentMesh mesh = piece != null && !piece.IsStaged ? set.Piece(piece.Mesh) : null;
                if (mesh == null)
                {
                    continue;
                }

                Vector3 flat = piece.FlatPosition(level);
                instancer.Add(mesh, piece.Placement(level, field.HeightAt(flat.x, flat.z)), low);
                placed++;
            }

            return placed;
        }
    }
}
