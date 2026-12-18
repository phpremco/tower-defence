namespace Game.Editor
{
    /// <summary>
    /// Round ART: one hand-placed piece of a level's dressing, written onto the level's environment variant as an
    /// <c>EnvironmentSetPiece</c> (view only; see there). X and Y are cells and may be fractions.
    /// </summary>
    public sealed class SetPieceSpec
    {
        public string Mesh = string.Empty;
        public float X;
        public float Y;
        public float Yaw;
        public float Scale = 1f;
        public float Lift;

        /// <summary>The first wave it shows on; 0: from the start.</summary>
        public int FromWave;

        /// <summary>The wave it is gone from; 0: it stays.</summary>
        public int UntilWave;

        /// <summary>A seal across a road that is closed while it shows (the only piece allowed on road cells).</summary>
        public bool SealsRoad;

        /// <summary>Round ART2: cells round the piece the loose decoration keeps clear, beyond its own footprint.</summary>
        public float Clearing;

        public SetPieceSpec(string mesh, float x, float y, float yaw = 0f, float scale = 1f)
        {
            Mesh = mesh;
            X = x;
            Y = y;
            Yaw = yaw;
            Scale = scale;
        }
    }
}
