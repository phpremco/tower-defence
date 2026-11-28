namespace Game.Editor
{
    /// <summary>
    /// S5 (spec 3.9, levels 17 and 19): a road that opens or closes during the level, per difficulty (Easy to
    /// Psycho; a shorter array repeats its last entry, zero means "from the start" or "never"). The generator writes
    /// it into the level's <c>RouteWindow</c>s (<c>Game.Levels.RouteSchedule</c> runs them: only spawns read it, a
    /// creature on the road never re-paths). The wave script's own <c>RoadPlan</c> keeps the fronts of the waves off a
    /// closed road; <c>RouteChecks</c> holds the two together on the level as written.
    /// </summary>
    public sealed class RouteScheduleSpec
    {
        /// <summary>The road: 0 the main road, 1 the second road, 2 the third.</summary>
        public int Road = 1;
        public int[] OpensAtWave = { 0 };
        public int[] ClosesAtWave = { 0 };

        /// <summary>Waves ahead of the change the field shows it coming (cracks that brighten, a span that groans).</summary>
        public int WarnWaves = 3;

        /// <summary>
        /// Specs v2 (Ember Shelf): the last waves before the change on which the HUD counts it down in words
        /// ("The crust breaks in 2 waves"), as a raid is called, on top of the field's slow warning. Zero says nothing.
        /// </summary>
        public int CountdownWaves;

        /// <summary>The colour of the road's seal and of its warning, as hex ("#RRGGBB"); empty keeps the window's default.</summary>
        public string Colour = string.Empty;

        /// <summary>S5 M5: the landmarks of the level's environment set laid along the road while it is closed and once it is open (Ember Shelf's crust); empty lays none.</summary>
        public string SealedPiece = string.Empty;
        public string OpenedPiece = string.Empty;

        /// <summary>The level path a road number stands for: the generator writes the main road first, the flight routes, then the side roads.</summary>
        public static int PathOf(int road) =>
            road <= 0 ? Game.Balance.WaveComposer.Road : road == 1 ? Game.Balance.LayoutChecks.SecondRoadPath : Game.Balance.LayoutChecks.ThirdRoadPath + (road - 2);

        public int OpensFor(int difficulty) => OpensAtWave.Length == 0 ? 0 : OpensAtWave[difficulty < OpensAtWave.Length ? difficulty : OpensAtWave.Length - 1];

        public int ClosesFor(int difficulty) => ClosesAtWave.Length == 0 ? 0 : ClosesAtWave[difficulty < ClosesAtWave.Length ? difficulty : ClosesAtWave.Length - 1];

        /// <summary>True when creatures may be sent down the road on this wave of this difficulty.</summary>
        public bool OpenOn(int wave, int difficulty)
        {
            int opens = OpensFor(difficulty);
            int closes = ClosesFor(difficulty);
            return wave >= opens && (closes <= 0 || wave < closes);
        }
    }
}
