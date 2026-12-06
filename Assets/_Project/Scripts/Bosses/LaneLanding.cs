namespace Game.Bosses
{
    /// <summary>Where a lane switch brings a burrowing boss up (<see cref="LaneSwitch.Pick"/>).</summary>
    public readonly struct LaneLanding
    {
        public LaneLanding(int road, float progress, int guns, float score)
        {
            Road = road;
            Progress = progress;
            Guns = guns;
            Score = score;
        }

        /// <summary>Index of the road in the list given to <see cref="LaneSwitch.Pick"/>.</summary>
        public int Road { get; }

        /// <summary>Road covered on that road where it stands.</summary>
        public float Progress { get; }

        /// <summary>How many guns answer it there.</summary>
        public int Guns { get; }

        /// <summary>Those guns plus what a standing gate ahead adds.</summary>
        public float Score { get; }
    }
}
