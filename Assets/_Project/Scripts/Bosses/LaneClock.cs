namespace Game.Bosses
{
    /// <summary>
    /// When a lane switch comes due (ruling 193): at a health threshold, or after a stay on one road, and never sooner
    /// than the least stay after a landing. So a strong player can't make the boss bounce between the roads and a weak
    /// one still sees it change lanes. Counts only the seconds it is given: its time up on a road or on a gate.
    /// </summary>
    public sealed class LaneClock
    {
        private readonly float _stay;
        private readonly float _minStay;

        public LaneClock(float staySeconds, float minStaySeconds)
        {
            _stay = staySeconds;
            _minStay = minStaySeconds < staySeconds ? minStaySeconds : staySeconds;
        }

        /// <summary>Seconds on the surface since it last landed (or since a dive was called off).</summary>
        public float Stayed { get; private set; }

        /// <summary>It stands on a road again, or a dive was called off: the stay starts over.</summary>
        public void Landed() => Stayed = 0f;

        public void Tick(float deltaTime) => Stayed += deltaTime;

        /// <summary>True when a dive is due.</summary>
        /// <param name="thresholdDue">A health threshold has been crossed that no dive has answered yet.</param>
        public bool IsDue(bool thresholdDue) => Stayed >= _minStay && (thresholdDue || Stayed >= _stay);
    }
}
