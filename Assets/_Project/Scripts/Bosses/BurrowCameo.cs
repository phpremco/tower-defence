using System;

namespace Game.Bosses
{
    /// <summary>
    /// The timeline of a burrowing boss's cameo (S5 3.8, Drillhead Prime wave 10): the spot is announced, it surfaces
    /// there and roars, it stands exposed and takes fire for its window, and it dives. Plain state the level event
    /// drives with one <see cref="Tick"/>; the boss's views and the direction cue listen to the events. The cameo
    /// decides nothing about the final fight: what the fire in its window is worth is the caller's to set.
    /// </summary>
    public sealed class BurrowCameo
    {
        public enum Stage
        {
            Idle = 0,
            Announced = 1,
            Exposed = 2,
            Done = 3,
        }

        private float _remaining;
        private float _exposedSeconds;

        /// <summary>Raised with the seconds until it surfaces, when the spot is announced (ring, chevrons, the edge arrow).</summary>
        public event Action<float> Announced;

        /// <summary>Raised with the seconds it stands exposed, as it breaks out and roars.</summary>
        public event Action<float> Surfaced;

        /// <summary>Raised as it dives again.</summary>
        public event Action Dived;

        public Stage Current { get; private set; }

        /// <summary>True while it stands on the surface: guns may aim at it.</summary>
        public bool IsExposed => Current == Stage.Exposed;

        public void Begin(float telegraphSeconds, float exposedSeconds)
        {
            _exposedSeconds = exposedSeconds > 0f ? exposedSeconds : 0f;
            _remaining = telegraphSeconds > 0f ? telegraphSeconds : 0f;
            Current = Stage.Announced;
            Announced?.Invoke(_remaining);
        }

        /// <summary>It stays up until <see cref="Finish"/>: its body is shown on another clock (a focus moment).</summary>
        public void WaitForEnd()
        {
            if (IsExposed)
            {
                _remaining = float.PositiveInfinity;
            }
        }

        /// <summary>Ends it now: what showed it is done.</summary>
        public void Finish()
        {
            if (IsExposed)
            {
                Current = Stage.Done;
                _remaining = 0f;
                Dived?.Invoke();
            }
        }

        /// <summary>Lengthens the time it stands exposed (a mine went off under it).</summary>
        public void Extend(float seconds)
        {
            if (IsExposed && seconds > 0f)
            {
                _remaining += seconds;
            }
        }

        public void Tick(float deltaTime)
        {
            if (Current != Stage.Announced && Current != Stage.Exposed)
            {
                return;
            }

            _remaining -= deltaTime;
            if (_remaining > 0f)
            {
                return;
            }

            if (Current == Stage.Announced)
            {
                // The overshoot of the step is kept, so the cameo is as long at any frame length.
                Current = Stage.Exposed;
                _remaining += _exposedSeconds;
                Surfaced?.Invoke(_exposedSeconds);
                if (_remaining > 0f)
                {
                    return;
                }
            }

            Current = Stage.Done;
            _remaining = 0f;
            Dived?.Invoke();
        }
    }
}
