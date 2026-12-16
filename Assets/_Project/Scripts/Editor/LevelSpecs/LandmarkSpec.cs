using Game.Balance;

namespace Game.Editor
{
    /// <summary>
    /// S5 draft (S5_look_variety.md, C10): one thing to know a level by. An enlarged piece or formation of the
    /// environment set, off the road and out of every kill zone, written unmirrored as the map is.
    /// TODO(unity): the placement (decor clearance, glow) is the brief's "small code" item 10; a landmark whose
    /// <see cref="NeedsArt"/> is true waits for its own model (brief D12) and stands in with <see cref="Mesh"/> until then.
    /// </summary>
    public sealed class LandmarkSpec
    {
        /// <summary>What it is, for the builder and the level guide.</summary>
        public string Name = string.Empty;

        /// <summary>A <c>PropKind</c> name of the environment set.</summary>
        public string Mesh = string.Empty;
        public Cell Cell;
        public float Scale = 3f;

        /// <summary>How many pieces stand together (a colonnade, a grove).</summary>
        public int Count = 1;
        public string Glow = string.Empty;
        public bool NeedsArt;

        /// <summary>Degrees round the up axis; 0 shows the piece's front to the camera.</summary>
        public float Yaw;

        /// <summary>Cells round the pivot kept free of decoration and closed to towers (the inventory: 3 units).</summary>
        public float ClearCells = 3f;

        /// <summary>
        /// S5 M7a: the corner of the piece's baked sheet its streams are painted in (x, y, width, height, 0 to 1), which
        /// then flow (<c>LandmarkFlowView</c>); none: nothing on the piece moves.
        /// </summary>
        public float[] FlowAtlas = new float[0];

        /// <summary>How fast the streams run, in the piece's own units a second.</summary>
        public float FlowSpeed;

        /// <summary>
        /// S5 M4e: the glow laid on the ground round the landmark in <see cref="Glow"/> (a point light did not light the
        /// ground): its brightness (0 lays none), the cells it reaches, and the cells of its dark middle (0 is a pool,
        /// more is a ring: the rim of a hole).
        /// </summary>
        public float GlowStrength;
        public float GlowRadius = 3f;
        public float GlowRing;

        /// <summary>The piece's own emission times this; 1 leaves it as modelled.</summary>
        public float EmissionGain = 1f;

        /// <summary>C3: the cells glowing veins run from to this landmark over the ground (VeinLineBuilder); none: no veins.</summary>
        public Cell[] VeinStarts = new Cell[0];
    }
}
