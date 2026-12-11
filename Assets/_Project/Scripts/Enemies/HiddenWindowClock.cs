using System;

namespace Game.Enemies
{
    /// <summary>
    /// The clock of a hidden window (C2): open, telegraph, hidden, open again, for as long as the creature lives. Pure
    /// logic, so the rule is tested without a scene. A hold (the creature stands at a gate or strikes) keeps it in the
    /// open and brings a hidden one up at once: whoever stops to fight is a target.
    /// </summary>
    public sealed class HiddenWindowClock
    {
        private HiddenWindowSpec _spec;
        private float _left;

        public HiddenPhase Phase { get; private set; }

        /// <summary>Seconds left of the phase it is in.</summary>
        public float PhaseLeft => _left;

        /// <summary>Starts a creature's life in the open. <paramref name="shift"/> (0 to 1) moves its first dive by the spec's stagger.</summary>
        public void Reset(HiddenWindowSpec spec, float shift)
        {
            _spec = spec;
            Phase = HiddenPhase.Open;
            float clamped = shift < 0f ? 0f : shift > 1f ? 1f : shift;
            _left = spec.OpenSeconds * (1f + spec.Stagger * (clamped - 0.5f));
        }

        /// <summary>
        /// Runs the clock on. Returns true when the phase changed in this step (at most one change a step: a step
        /// longer than a phase starts the next phase fresh, so no telegraph is ever skipped).
        /// </summary>
        /// <param name="held">True while the creature may not hide: it never leaves the open, and a hidden one comes up.</param>
        public bool Tick(float deltaTime, bool held)
        {
            if (!_spec.Hides)
            {
                return false;
            }

            if (held)
            {
                return Phase != HiddenPhase.Open && Surface();
            }

            _left -= deltaTime;
            if (_left > 0f)
            {
                return false;
            }

            switch (Phase)
            {
                case HiddenPhase.Open:
                    Enter(_spec.WarnSeconds > 0f ? HiddenPhase.Warning : HiddenPhase.Hidden);
                    return true;
                case HiddenPhase.Warning:
                    Enter(HiddenPhase.Hidden);
                    return true;
                default:
                    return Surface();
            }
        }

        /// <summary>Brings it up now (a gate, a decoy) and starts a fresh open stretch. Returns true when it was not in the open.</summary>
        public bool Surface()
        {
            bool was = Phase != HiddenPhase.Open;
            Enter(HiddenPhase.Open);
            return was;
        }

        private void Enter(HiddenPhase phase)
        {
            Phase = phase;
            _left = Math.Max(0f, phase == HiddenPhase.Open ? _spec.OpenSeconds : phase == HiddenPhase.Warning ? _spec.WarnSeconds : _spec.HiddenSeconds);
        }
    }
}
