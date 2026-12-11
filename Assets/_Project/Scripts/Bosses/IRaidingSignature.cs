namespace Game.Bosses
{
    /// <summary>
    /// A signature that can run a raid (ruling 196): the boss comes up once before its fight and dives away when it has lost
    /// its share of the bar it came up with. What the director and the boss bar ask of a raider, whichever boss it is (the
    /// Gravemaw's burrow, the Cinder Matriarch's hunt; round C2-F9).
    /// </summary>
    public interface IRaidingSignature
    {
        /// <summary>True from the moment its raid is over and it dives away: nothing keeps it on the field any more.</summary>
        bool LeavingRaid { get; }

        /// <summary>Seconds it has been up in its raid; zero outside a raid (for tests and probes).</summary>
        float RaidSecondsUp { get; }

        /// <summary>How far the player is towards driving it off (0 to 1), or a negative number outside a raid.</summary>
        float RaidProgress { get; }

        /// <summary>Ruling 207: its own wave has come while it was still up. Its raid is its fight from here on.</summary>
        void EndRaid();
    }
}
