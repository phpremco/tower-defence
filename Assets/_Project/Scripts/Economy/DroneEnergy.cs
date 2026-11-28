using System;

namespace Game.Economy
{
    /// <summary>
    /// Drone energy (round 88t): what the base's bays charge up during a level, and the only thing a drone costs.
    /// It builds by itself, a little every second and a lump with every wave that has come out in full, up to a
    /// cap, and starts each level at what the difficulty says (nothing: no drone is free at the start). Money
    /// stays for the defence. Not the "power" of the upgrade screen: that one is kept between levels and pays for
    /// permanent drone upgrades; this one lives and dies with the level.
    /// </summary>
    public sealed class DroneEnergy
    {
        // Frame-sized gains add up a hair short of the whole number they make; a price is met when the sum is this near.
        private const float RoundingSlack = 0.001f;

        private readonly float _perSecond;
        private readonly int _perWave;
        private readonly int _cap;
        private readonly bool _infinite;
        private float _stored;

        public DroneEnergy(int start, float perSecond, int perWave, int cap, bool infinite = false)
        {
            _cap = Math.Max(0, cap);
            _perSecond = Math.Max(0f, perSecond);
            _perWave = Math.Max(0, perWave);
            _infinite = infinite;
            _stored = Math.Min(Math.Max(0, start), _cap);
        }

        /// <summary>A store that never fills, for a level without a difficulty profile (bare test contexts).</summary>
        public static DroneEnergy None() => new DroneEnergy(0, 0f, 0, 0);

        /// <summary>Whole points in store: what the HUD shows and what a price is compared with.</summary>
        public int Stored => (int)Math.Floor(_stored + RoundingSlack);

        /// <summary>The most the store holds.</summary>
        public int Cap => _cap;

        /// <summary>Points gained per second of play.</summary>
        public float PerSecond => _perSecond;

        /// <summary>Points gained when a wave has come out in full.</summary>
        public int PerWave => _perWave;

        /// <summary>How full the store is, 0 to 1 (for the bar).</summary>
        public float Fill => _cap > 0 ? Math.Min(1f, _stored / _cap) : 0f;

        /// <summary>Raised with the whole points in store whenever that number changes.</summary>
        public event Action<int> Changed;

        public bool CanAfford(int price) => _infinite || Stored >= price;

        /// <summary>The time of play since the last call: the bays charge.</summary>
        public void Tick(float deltaTime)
        {
            if (deltaTime > 0f)
            {
                Gain(_perSecond * deltaTime);
            }
        }

        /// <summary>A wave has come out in full: its lump is added.</summary>
        public void WaveFinished() => Gain(_perWave);

        /// <summary>Adds energy as it is, up to the cap (a test that must launch a drone now).</summary>
        public void Add(int amount) => Gain(Math.Max(0, amount));

        public bool TrySpend(int price)
        {
            if (price < 0 || !CanAfford(price))
            {
                return false;
            }

            if (!_infinite && price > 0)
            {
                _stored -= price;
                Changed?.Invoke(Stored);
            }

            return true;
        }

        private void Gain(float amount)
        {
            int before = Stored;
            _stored = Math.Min(_cap, _stored + amount);
            if (Stored != before)
            {
                Changed?.Invoke(Stored);
            }
        }
    }
}
