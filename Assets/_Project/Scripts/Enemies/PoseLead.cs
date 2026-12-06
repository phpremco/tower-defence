namespace Game.Enemies
{
    /// <summary>
    /// The two clocks of a clip whose pose a scene shows ahead of the game: the game's own clip time, and the time the
    /// scene has shown. The pose never steps back: it waits on what was shown until the game's clock has caught up.
    /// Plain state. Any real game step ends the scene's part, so a scene that is gone can never freeze the pose.
    /// </summary>
    public sealed class PoseLead
    {
        // A held frame can come with a rounding rest of about 7e-9 s, either way (round M8d). The shortest real step, a
        // hundred-thousandth of a second, is far above this.
        private const float RoundingSeconds = 1e-6f;

        private bool _open;
        private float _sceneSeconds;

        public bool IsActive { get; private set; }

        /// <summary>The clip shown ahead, or -1.</summary>
        public int Clip { get; private set; } = -1;

        /// <summary>Clip seconds per game second.</summary>
        public float Rate { get; private set; }

        /// <summary>Where the game's own clock has the clip.</summary>
        public float Natural { get; private set; }

        /// <summary>Where the scene has shown the clip.</summary>
        public float Shown { get; private set; }

        public void Begin(int clip, float clipTime, float rate)
        {
            IsActive = true;
            _open = true;
            _sceneSeconds = 0f;
            Clip = clip;
            Rate = rate;
            Natural = clipTime;
            Shown = clipTime;
        }

        public void Clear()
        {
            IsActive = false;
            Clip = -1;
        }

        /// <summary>The scene plays on at its own rate, never past its stop and never back.</summary>
        public void Advance(float sceneSeconds, float sceneRate, float stop)
        {
            if (!IsActive || !_open || sceneSeconds <= 0f)
            {
                return;
            }

            _sceneSeconds += sceneSeconds;
            float next = Shown + sceneSeconds * sceneRate;
            if (next > stop)
            {
                next = stop;
            }

            if (next > Shown)
            {
                Shown = next;
            }
        }

        /// <summary>Scene seconds since the last call, for the blend into the clip.</summary>
        public float TakeSceneSeconds()
        {
            float seconds = _sceneSeconds;
            _sceneSeconds = 0f;
            return seconds;
        }

        /// <summary>The game's clock runs on. Returns true once it has caught up with what was shown.</summary>
        // The rounding rest still counts for the clip's own time, exactly as it does without a scene.
        public bool Follow(float gameSeconds)
        {
            if (gameSeconds > RoundingSeconds)
            {
                _open = false;
            }

            Natural += gameSeconds * Rate;
            if (Natural < 0f)
            {
                Natural = 0f;
            }

            return !_open && Natural >= Shown;
        }
    }
}
