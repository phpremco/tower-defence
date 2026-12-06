namespace Game.Bosses
{
    /// <summary>
    /// What the weak-point windows of a fight so far mean for its next burrow. Three things, kept apart: which window was
    /// the last one, how far that one was broken (<see cref="WeakPointWindow.Break"/>), and whether a window has opened
    /// after an ordinary burrow. The window after the return to the road (S5 M7b-1b) is only the first two: what the
    /// players did in it counts for the first burrow after it, and it never permits the burrow past the gates. Without
    /// that split one broken return window would cancel every burrow of the fight, and an untouched one would permit a
    /// breach the players never had a burrow to answer (decision D6). S5 P2 (ruling 178): every window's break counts for
    /// one burrow only, the next one that comes due; what stays is whether the last window opened was touched at all,
    /// because the burrow past the gates still needs that window untouched. Plain state without a scene.
    /// </summary>
    public sealed class BurrowWindows
    {
        private enum Last
        {
            None = 0,
            AfterReturn = 1,
            AfterBurrow = 2,
        }

        private readonly WeakPointWindow _window;
        private Last _last;
        private bool _lastTouched;

        public BurrowWindows(WeakPointWindow window)
        {
            _window = window;
        }

        /// <summary>True once a window has opened after an ordinary burrow: only that permits the last one past the gates.</summary>
        public bool Offered { get; private set; }

        /// <summary>A fresh fight.</summary>
        public void Reset()
        {
            _window.Reset();
            _last = Last.None;
            _lastTouched = false;
            Offered = false;
        }

        /// <summary>A window opens.</summary>
        /// <param name="afterBurrow">False after the return to the road.</param>
        public void Opened(bool afterBurrow)
        {
            _last = afterBurrow ? Last.AfterBurrow : Last.AfterReturn;
            _lastTouched = false;
            Offered |= afterBurrow;
        }

        /// <summary>How far the window before the next burrow was broken, 0 to 1, without using it up.</summary>
        public float BreakBefore => _last == Last.None ? 0f : _window.Break;

        /// <summary>
        /// True when the last window opened was hit at all, whether a burrow has used its break up or not; false before
        /// any window and while the last one is untouched.
        /// </summary>
        public bool LastTouched => _lastTouched || BreakBefore > 0f;

        /// <summary>
        /// True when the last burrow may pass the gates as far as the windows go: a window opened after an ordinary
        /// burrow, and the last window opened was never touched.
        /// </summary>
        public bool PassPermitted => Offered && !LastTouched;

        /// <summary>
        /// How far the window before the burrow now due was broken, 0 to 1. Every window's break is that for one burrow
        /// only (S5 P2, ruling 178): after it is taken the next burrow is planned as if untouched, until a new window opens.
        /// </summary>
        public float TakeBreak()
        {
            float broken = BreakBefore;
            _lastTouched |= broken > 0f;
            _last = Last.None;
            return broken;
        }
    }
}
