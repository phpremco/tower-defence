namespace Game.Bosses
{
    /// <summary>A standing gun that shoots ground, seen from one road: an answer to a landing near it.</summary>
    public readonly struct LaneAnchor
    {
        public LaneAnchor(int road, int gun, float progress, float off, float damage)
        {
            Road = road;
            Gun = gun;
            Progress = progress;
            Off = off;
            Damage = damage;
        }

        /// <summary>Index of the road in the list given to <see cref="LaneSwitch.Pick"/>.</summary>
        public int Road { get; }

        /// <summary>The caller's own index of the gun.</summary>
        public int Gun { get; }

        /// <summary>Road covered at the point of that road nearest the gun.</summary>
        public float Progress { get; }

        /// <summary>How far the gun stands from that point.</summary>
        public float Off { get; }

        /// <summary>The damage the gun did to the boss so far.</summary>
        public float Damage { get; }
    }
}
