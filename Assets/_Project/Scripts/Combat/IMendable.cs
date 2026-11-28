namespace Game.Combat
{
    /// <summary>
    /// A structure the hero's Field Repair can patch up where it stands (S5 3.7): health only. A side interface beside
    /// <see cref="IGuardable"/>, whose Restore is the repair of the one gate the hero guards and also breaks its ice
    /// and burns off its vines; a burst over every gun in reach must not be a free answer to a boss's freeze or
    /// overgrowth, so it has this narrower door.
    /// </summary>
    public interface IMendable
    {
        /// <summary>True when a mend would give anything back: the structure stands and is below its full health.</summary>
        bool CanMend { get; }

        /// <summary>Gives back a share of the full health, and nothing else: what holds or hampers the structure stays.</summary>
        void Mend(float fraction);
    }
}
