namespace Game.Bosses
{
    /// <summary>
    /// When the next support pack of a boss comes (ruling 193): the first one a delay after it first stands on its road,
    /// then one every interval, in turn through the row's packs. A pack that comes due while too many support creatures
    /// still live waits until enough are dead. Counts only the seconds it is given. Plain state without a scene.
    /// </summary>
    public sealed class BossSupportClock
    {
        private readonly float _interval;
        private readonly int _maxAlive;
        private readonly int _packs;
        private float _wait;
        private int _next;

        public BossSupportClock(float firstDelay, float interval, int maxAlive, int packs)
        {
            _interval = interval;
            _maxAlive = maxAlive;
            _packs = packs;
            _wait = firstDelay;
        }

        /// <summary>How many packs were sent.</summary>
        public int Sent { get; private set; }

        /// <summary>True when a pack comes now; <paramref name="pack"/> is its index in the row.</summary>
        /// <param name="alive">Support creatures of this boss still alive.</param>
        public bool Tick(float deltaTime, int alive, out int pack)
        {
            pack = -1;
            if (_packs <= 0)
            {
                return false;
            }

            _wait -= deltaTime;
            if (_wait > 0f || alive >= _maxAlive)
            {
                return false;
            }

            pack = _next;
            _next = (_next + 1) % _packs;
            _wait = _interval;
            Sent++;
            return true;
        }
    }
}
