using System;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// One hand-placed piece of a level's dressing (round ART): a story or decor model of the level's environment set, by
    /// name, on a point of the field, shown for good or only between two waves (the Warden's shadow under the lake ice, the
    /// hole he leaves). View only: the game reads nothing of it, it closes no ground and moves no creature or boss. It
    /// lives on the level's own environment variant, so dressing a map never touches its level or waves.
    /// </summary>
    [Serializable]
    public sealed class EnvironmentSetPiece
    {
        [Tooltip("Mesh name among the set's landmarks: exact (North_Lake_Hole) or without the continent's prefix (Lake_Hole).")]
        public string Mesh = string.Empty;

        [Tooltip("Where the pivot stands, in cells (fractions allowed: 8.5 is the edge between cells 8 and 9).")]
        public Vector2 Cell;

        [Tooltip("Degrees round the up axis; 0 shows the piece's front to the camera.")]
        public float Yaw;

        [Min(0.05f)] public float Scale = 1f;

        [Tooltip("World units above (or below, negative) the ground under the pivot.")]
        public float Lift;

        [Tooltip("The first wave it shows on; 0 or 1: from the start of the level.")]
        [Min(0)] public int FromWave;

        [Tooltip("The wave it is gone from; 0: it stays to the end.")]
        [Min(0)] public int UntilWave;

        [Tooltip("A seal laid across a road that is closed while it shows; the dressing check lets only such a piece stand on road cells.")]
        public bool SealsRoad;

        [Tooltip("Cells beyond its own footprint the loose decoration keeps clear (a landmark in the wilderness stands in an open patch).")]
        [Min(0f)] public float Clearing;

        /// <summary>True when the piece comes or goes during the level (it is drawn as an object of its own, not instanced).</summary>
        public bool IsStaged => FromWave > 1 || UntilWave > 0;

        /// <summary>Whether it shows during that wave (the waves before the first count as the first).</summary>
        public bool ShowsOn(int wave)
        {
            int at = Mathf.Max(1, wave);
            return at >= Mathf.Max(1, FromWave) && (UntilWave <= 0 || at < UntilWave);
        }

        /// <summary>The pivot on the flat field (y 0).</summary>
        public Vector3 FlatPosition(LevelDefinition level) =>
            level.Grid.CellToWorld(Vector2Int.zero) + new Vector3(Cell.x, 0f, Cell.y) * level.CellSize;

        /// <summary>The placement at that ground height, before the mesh's own node.</summary>
        public Matrix4x4 Placement(LevelDefinition level, float groundHeight)
        {
            Vector3 at = FlatPosition(level);
            at.y = groundHeight + Lift;
            return Matrix4x4.TRS(at, Quaternion.Euler(0f, Yaw, 0f), Vector3.one * Scale);
        }
    }
}
