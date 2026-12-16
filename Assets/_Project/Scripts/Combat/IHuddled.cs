namespace Game.Combat
{
    /// <summary>A target that may be sheltered by its pack: <see cref="Hits.Deal"/> asks it how much of a blast gets through.</summary>
    public interface IHuddled
    {
        /// <summary>Share of a blast that lands on it where it stands now; one outside a huddle.</summary>
        float BlastShare { get; }
    }
}
