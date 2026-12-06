using System;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// One thing in the level the player must not miss: where it happens and how long it takes. Whoever causes it asks
    /// <see cref="FocusDirector"/> to show it and moves its own pieces on <see cref="FocusDirector.DeltaTime"/>, because
    /// the game's clock stands still meanwhile.
    /// </summary>
    public sealed class FocusMoment
    {
        /// <param name="at">Where the camera goes.</param>
        /// <param name="seconds">How long it stays there, the two glides not counted.</param>
        /// <param name="started">Called once the camera is there: the thing happens now. Not called when the player skips the glide.</param>
        /// <param name="finished">
        /// Called once the camera is back where the player had it, shown or skipped, with the game still held. Not called
        /// when the level is left in the middle of it.
        /// </param>
        /// <param name="stillValid">
        /// Asked while an urgent moment waits and while any moment plays; null for always. Once false, the waiting moment
        /// is dropped, and the one under way is cut short as by a skip.
        /// </param>
        /// <param name="dropped">Called when an urgent moment is dropped before it began; then neither started nor finished is.</param>
        public FocusMoment(Vector3 at, float seconds, Action started, Action finished, Func<bool> stillValid = null, Action dropped = null)
        {
            StillValid = stillValid;
            Dropped = dropped;
            At = at;
            Seconds = Mathf.Max(0f, seconds);
            Started = started;
            Finished = finished;
        }

        /// <summary>
        /// S5 P2: a moment whose end is told (<see cref="FocusDirector.Leave"/>, then <see cref="FocusDirector.Over"/>), whose
        /// camera follows a moving target, and that any button skips after a guard. <paramref name="longest"/> is a guard
        /// only: a told moment never told to end is over after that many seconds on its own clock.
        /// </summary>
        public static FocusMoment Told(Func<Vector3> follow, float longest, float skipGuard, Action started, Action finished, Func<bool> stillValid, Action dropped) =>
            new FocusMoment(follow(), longest, started, finished, stillValid, dropped)
            {
                Follow = follow,
                IsTold = true,
                AnyButtonSkips = true,
                SkipGuardSeconds = Mathf.Max(0f, skipGuard),
            };

        public Vector3 At { get; }
        public float Seconds { get; }
        public Action Started { get; }
        public Action Finished { get; }
        public Func<bool> StillValid { get; }
        public Action Dropped { get; }

        /// <summary>Where the camera keeps to while it is there; null for the fixed <see cref="At"/>.</summary>
        public Func<Vector3> Follow { get; private set; }

        /// <summary>True when its end is told; then <see cref="Seconds"/> is its longest time.</summary>
        public bool IsTold { get; private set; }

        /// <summary>True when any button skips it, not only Cancel.</summary>
        public bool AnyButtonSkips { get; private set; }

        /// <summary>Seconds on its own clock in which no press skips it, so the click that was placing a gun never does.</summary>
        public float SkipGuardSeconds { get; private set; }
    }
}
