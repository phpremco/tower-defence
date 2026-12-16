namespace Game.Combat
{
    /// <summary>
    /// A target that remembers a cold gun's grip (C3-F3): a merged gun that breaks what is frozen asks for it. A side
    /// interface, like <see cref="IConditionable"/>. Only a weapon's chill counts (<see cref="Hits.Chill"/>): a Chrono
    /// Field slows time, it freezes nothing.
    /// </summary>
    public interface IChillable
    {
        /// <summary>True while a cold hit still holds the creature.</summary>
        bool IsChilled { get; }

        /// <summary>A cold hit landed: the grip lasts at least this many seconds of walking, as its slow does.</summary>
        void NoteChill(float seconds);
    }
}
