namespace Game.Enemies
{
    /// <summary>Where a creature is in its hidden window (<see cref="HiddenWindowClock"/>).</summary>
    public enum HiddenPhase
    {
        /// <summary>In the open: every gun that reaches it may aim at it.</summary>
        Open = 0,

        /// <summary>The telegraph: it is going under and shows it; still a target.</summary>
        Warning = 1,

        /// <summary>Gone from every aim; only a blast on the spot reaches it, at a share.</summary>
        Hidden = 2,
    }
}
