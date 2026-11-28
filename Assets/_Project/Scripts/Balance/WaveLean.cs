namespace Game.Balance
{
    /// <summary>
    /// The front a wave of a split map leans on (round 88m, <see cref="WaveGrammar.LeanOn"/>): which of the main roads
    /// gets the larger share of the wave's walkers, how large that share is, and whether the lean has just swung over
    /// from the other front. A wave that does not lean deals its walkers evenly.
    /// </summary>
    public readonly struct WaveLean
    {
        /// <summary>The share of an even wave on two fronts, and of an even raid on the two flight routes.</summary>
        public const float Even = 0.5f;

        /// <summary>The share of an even wave on so many fronts (S5: a map of three fronts deals thirds).</summary>
        public static float EvenOf(int fronts) => fronts <= 2 ? Even : 1f / fronts;

        public WaveLean(int lane, float share, bool swing)
        {
            Lane = lane;
            Share = share;
            Swing = swing;
        }

        /// <summary>The heavy front: 0 the first road, 1 the second road, 2 the third, -1 for a wave that does not lean.</summary>
        public int Lane { get; }

        /// <summary>The share of the wave's walkers the heavy front gets (<see cref="Even"/> for none).</summary>
        public float Share { get; }

        /// <summary>True for the first wave of a run on another front than the run before it.</summary>
        public bool Swing { get; }

        public bool Leans => Lane >= 0;

        public static WaveLean None => new WaveLean(-1, Even, false);
    }
}
