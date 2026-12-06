namespace Game.Levels
{
    /// <summary>
    /// The clock of one focus moment: the camera glides there, stays, and glides back; a skip goes straight to a quicker
    /// glide back. S5 P2: a told moment stays until it is told to leave (or its longest time is up), and after its glide
    /// back it waits at home, the game still held, until it is told it is over. Plain state without a scene, so its
    /// length and its skip can be tested.
    /// </summary>
    public sealed class FocusTimeline
    {
        public enum Stage
        {
            Idle = 0,
            GlidingThere = 1,
            Showing = 2,
            GlidingBack = 3,
            Home = 4,
        }

        private readonly float _glideSeconds;
        private readonly float _skipGlideSeconds;
        private float _showSeconds;
        private float _stageSeconds;
        private float _age;
        private bool _told;

        public FocusTimeline(float glideSeconds, float skipGlideSeconds)
        {
            _glideSeconds = glideSeconds;
            _skipGlideSeconds = skipGlideSeconds;
        }

        public Stage Current { get; private set; }

        /// <summary>True while the moment under way is a told one.</summary>
        public bool IsTold => _told;

        /// <summary>How far the current stage is, 0 to 1.</summary>
        public float Share => _stageSeconds <= 0f || _age >= _stageSeconds ? 1f : _age / _stageSeconds;

        public void Begin(float showSeconds)
        {
            _told = false;
            _showSeconds = showSeconds;
            Enter(Stage.GlidingThere, _glideSeconds);
        }

        /// <summary>A told moment: it shows until <see cref="Leave"/>, or for <paramref name="longestSeconds"/> at the most.</summary>
        public void BeginTold(float longestSeconds)
        {
            _told = true;
            _showSeconds = longestSeconds;
            Enter(Stage.GlidingThere, _glideSeconds);
        }

        /// <summary>Ends the moment early; a moment already on its way back is left alone. Returns whether it was cut short.</summary>
        public bool Skip()
        {
            if (Current != Stage.GlidingThere && Current != Stage.Showing)
            {
                return false;
            }

            Enter(Stage.GlidingBack, _skipGlideSeconds);
            return true;
        }

        /// <summary>A told moment's camera starts home at the normal pace. Returns whether it left now.</summary>
        public bool Leave()
        {
            if (!_told || (Current != Stage.GlidingThere && Current != Stage.Showing))
            {
                return false;
            }

            Enter(Stage.GlidingBack, _glideSeconds);
            return true;
        }

        /// <summary>A told moment is over, wherever it is: the next step finds it idle.</summary>
        public void Over()
        {
            if (_told && Current != Stage.Idle)
            {
                Enter(Stage.Idle, 0f);
            }
        }

        /// <summary>One step. Returns true when the stage changed: at most one change a step, so no stage is ever jumped over.</summary>
        public bool Tick(float deltaTime)
        {
            if (Current == Stage.Idle || Current == Stage.Home)
            {
                return false;
            }

            _age += deltaTime;
            if (_age < _stageSeconds)
            {
                return false;
            }

            switch (Current)
            {
                case Stage.GlidingThere:
                    Enter(Stage.Showing, _showSeconds);
                    break;
                case Stage.Showing:
                    Enter(Stage.GlidingBack, _glideSeconds);
                    break;
                default:
                    Enter(_told ? Stage.Home : Stage.Idle, 0f);
                    break;
            }

            return true;
        }

        private void Enter(Stage stage, float seconds)
        {
            Current = stage;
            _stageSeconds = seconds;
            _age = 0f;
        }
    }
}
