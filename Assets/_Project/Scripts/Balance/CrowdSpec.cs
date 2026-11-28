namespace Game.Balance
{
    /// <summary>
    /// S5 round C4: the size of the crowd over a run of waves on some difficulties, as a share of the script's budget
    /// (<see cref="WaveScriptSpec.Crowd"/>). A level's own lever for a stretch that sends more bodies than the guns a
    /// player can afford there can answer: it thins the heads (and their kill money) and leaves how tough each
    /// creature is alone. Bosses are not bought from the budget and keep their bar.
    /// </summary>
    public sealed class CrowdSpec
    {
        /// <summary>The first and the last wave (from 1) it applies to.</summary>
        public int FromWave;
        public int ToWave;

        /// <summary>The easiest and the hardest difficulty index it applies to; the others keep the whole budget.</summary>
        public int MinDifficulty;
        public int MaxDifficulty = int.MaxValue;

        /// <summary>The share of the wave's budget that is spent.</summary>
        public float Share = 1f;

        public bool AppliesTo(int number, int difficulty) => FromWave <= number && number <= ToWave && MinDifficulty <= difficulty && difficulty <= MaxDifficulty;
    }
}
