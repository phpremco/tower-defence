using System;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// One thing to know a level by (S5 M4, Tools/PlayTest/S5_look_variety.md C10): a piece of the level's environment
    /// set by mesh name, standing on a cell off the road. View only: the game reads nothing of it but the ground it
    /// keeps free of decoration (<see cref="StructureClearance"/>); the generator closes that ground to towers.
    /// </summary>
    [Serializable]
    public sealed class LevelLandmark
    {
        [Tooltip("Mesh name among the environment set's landmarks (EnvironmentSet.Landmark).")]
        public string Mesh = string.Empty;
        public Vector2Int Cell;
        [Min(0.1f)] public float Scale = 1f;
        [Tooltip("Degrees round the up axis; 0 shows the piece's front to the camera.")]
        public float Yaw;
        [Tooltip("Cells round the pivot no decoration stands on.")]
        [Min(0f)] public float ClearCells = 3f;
        [Tooltip("Part of the piece's baked sheet (0 to 1) whose larger islands are streams that flow; no size: nothing on the piece moves.")]
        public Rect FlowAtlas;
        [Tooltip("How fast those streams run, in the piece's own units a second.")]
        [Min(0f)] public float FlowSpeed;
        [Tooltip("The colour of the landmark's glow on the ground and of its own emission.")]
        public Color Glow = Color.white;
        [Tooltip("Brightness of the glow laid on the ground round the landmark; 0 lays none.")]
        [Min(0f)] public float GlowStrength;
        [Tooltip("Cells from the pivot to where the ground glow is gone.")]
        [Min(0f)] public float GlowRadius = 3f;
        [Tooltip("Cells from the pivot to the inner edge of the glow: 0 is a pool, more is a ring (the rim of a hole).")]
        [Min(0f)] public float GlowRing;
        [Tooltip("The piece's own emission times this; 1 leaves it as modelled.")]
        [Min(0f)] public float EmissionGain = 1f;
        [Tooltip("Cells from which a glowing vein runs over the ground to this landmark; none: no veins.")]
        public Vector2Int[] VeinStarts = new Vector2Int[0];
    }
}
