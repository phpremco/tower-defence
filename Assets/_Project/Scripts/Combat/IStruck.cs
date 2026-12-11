namespace Game.Combat
{
    /// <summary>
    /// A structure that remembers when it was last struck (round FB1). A repair crew waits out a pause after the last
    /// blow before it welds (DroneDefinition.RepairPauseSeconds), so damage stays on the bar while something is being
    /// mauled instead of being welded shut under the claws.
    /// </summary>
    public interface IStruck
    {
        /// <summary>Game seconds since the last blow that was dealt to it; very large when it was never struck.</summary>
        float SecondsSinceStruck { get; }
    }
}
