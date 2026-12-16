using System;
using Game.Core;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// One thing a level does on its own over a span of waves (S5 1.5, 3.9): data on the level, read by the pure
    /// <see cref="LevelEventSchedule"/>; views and the HUD listen to the schedule. Lightning: every wave of the span a
    /// strike is marked on one of the cells (in turn) and lands after the mark's seconds; guns within its radius fall
    /// silent, a gun whose damage is of the feeding type is overcharged instead. Surge: the waves of the span follow each
    /// other without a countdown. Whiteout: the preview of the span's waves is blank. Supply drop: once a wave of the
    /// span has sent its last creature out, a pod is marked on a cell and lands with coins and drone energy. Quake: a
    /// rumble during a wave of the span, then one jolt; nothing takes damage. Boss cameo: during a wave of the span a
    /// cell is marked, the level's last boss surfaces there after the mark's seconds and stands exposed for a while.
    /// </summary>
    [Serializable]
    public sealed class LevelEvent
    {
        /// <summary>The strongest jolt a quake may ask of the camera (the camera's own scale, <see cref="ShakeCurve"/>).</summary>
        public const float MaxQuakeStrength = 1f;

        private const float DefaultQuakeStrength = 0.8f;
        private const float DefaultQuakeDelay = 8f;
        private const float DefaultQuakeRumble = 3f;
        private const float DefaultDropDelay = 4f;
        private const float DefaultDropSeconds = 5f;
        private const float DefaultCameoDelay = 8f;
        private const float DefaultCameoTelegraph = 6f;
        private const float DefaultCameoExposed = 2.5f;

        /// <summary>
        /// Waves at the end of a level that take no supply drop: a pod of the last waves lands when there is nothing
        /// left to buy with it, or not at all once the field is cleared.
        /// </summary>
        public const int DropFreeLastWaves = 2;

        [SerializeField] private LevelEventKind _kind;
        [Tooltip("The first wave of the span (1 is the level's first wave).")]
        [SerializeField] [Min(1)] private int _fromWave = 1;
        [Tooltip("The last wave of the span; zero runs to the level's last wave.")]
        [SerializeField] [Min(0)] private int _toWave;
        [Tooltip("Lightning, supply drop, boss cameo: the cells it can land on, taken in turn, one a wave. Quake: the cells the ground breaks at (may be empty).")]
        [SerializeField] private Vector2Int[] _cells = new Vector2Int[0];
        [Tooltip("Seconds before the cell is marked: after the wave starts (lightning, quake, boss cameo) or after its last creature is out (supply drop).")]
        [SerializeField] [Min(0f)] private float _delay = 6f;
        [Tooltip("Seconds the mark lies on the cell before the strike or the pod lands; for a quake, the rumble before the jolt; for a boss cameo, the telegraph before it surfaces.")]
        [SerializeField] [Min(0.1f)] private float _seconds = 2f;
        [Tooltip("Lightning: cells round the struck cell a gun is caught within.")]
        [SerializeField] [Min(0.1f)] private float _radius = 1.5f;
        [Tooltip("Lightning: seconds a gun caught by the strike fires nothing. Supply drop: the coins in the pod. Quake: the strength of the jolt (0 to 1). Boss cameo: seconds it stands exposed.")]
        [SerializeField] [Min(0f)] private float _amount = 3f;
        [Tooltip("Supply drop: the drone energy in the pod.")]
        [SerializeField] [Min(0)] private int _energy;
        [Tooltip("Supply drop: other coins on some difficulties; a difficulty not listed gets the amount above.")]
        [SerializeField] private LevelEventCoins[] _coinsPerDifficulty = new LevelEventCoins[0];

        // A pod built in code (a level spec) carries its coins by difficulty index, Easy to Psycho, until the
        // generator writes them against the difficulty assets (_coinsPerDifficulty).
        [NonSerialized] private int[] _specCoins = new int[0];
        [Tooltip("Lightning: guns of this damage type feed on the strike instead of falling silent.")]
        [SerializeField] private DamageType _feeds = DamageType.Arc;
        [Tooltip("Lightning: seconds a feeding gun stays overcharged.")]
        [SerializeField] [Min(0f)] private float _feedSeconds = 6f;
        [Tooltip("Lightning: how much faster an overcharged gun fires (1.5: half as fast again).")]
        [SerializeField] [Min(1f)] private float _feedRate = 1.5f;
        [Tooltip("Boss cameo: the game is held and the camera shows it (FocusDirector), so nobody misses it. Views read it, logic does not.")]
        [SerializeField] private bool _focus;
        [Tooltip("The colour of the mark and of what lands; views read it, logic does not.")]
        [ColorUsage(false)] [SerializeField] private Color _color = new Color(1f, 0.95f, 0.62f);

        [Tooltip("Whiteout: how thick the snow falls while the squall hangs (0 none, the fog alone; 1 the heaviest). Views read it, logic does not.")]
        [SerializeField] [Range(0f, 1f)] private float _snowfall;
        [Tooltip("Whiteout: for how many waves before the preview goes blank the HUD counts down to it; zero says nothing.")]
        [SerializeField] [Min(0)] private int _warnWaves;
        [Tooltip("Whiteout: how much of the squall's fog is left out (0 the full squall, 1 the level's own air), where the snow carries it and creatures must stay readable. Views read it, logic does not.")]
        [SerializeField] [Range(0f, 1f)] private float _fogThinned;

        public LevelEvent()
        {
        }

        /// <summary>An event built in code (the generator, tests); every number as the Inspector would hold it.</summary>
        public LevelEvent(LevelEventKind kind, int fromWave, int toWave, Vector2Int[] cells = null, float delay = 6f, float seconds = 2f, float radius = 1.5f, float amount = 3f, DamageType feeds = DamageType.Arc, float feedSeconds = 6f, float feedRate = 1.5f, int energy = 0)
        {
            _kind = kind;
            _fromWave = fromWave;
            _toWave = toWave;
            _cells = cells ?? new Vector2Int[0];
            _delay = delay;
            _seconds = seconds;
            _radius = radius;
            _amount = amount;
            _feeds = feeds;
            _feedSeconds = feedSeconds;
            _feedRate = feedRate;
            _energy = energy;
        }

        /// <summary>A squall over the waves of a span: their preview is blank.</summary>
        /// <param name="snowfall">How thick the snow falls meanwhile (0 to 1).</param>
        /// <param name="warnWaves">For how many waves beforehand the HUD counts down to it.</param>
        /// <param name="fogThinned">How much of the squall's fog is left out (0 to 1).</param>
        public static LevelEvent Whiteout(int fromWave, int toWave, float snowfall = 0f, int warnWaves = 0, float fogThinned = 0f) =>
            new LevelEvent(LevelEventKind.Whiteout, fromWave, toWave) { _snowfall = snowfall, _warnWaves = warnWaves, _fogThinned = fogThinned };

        /// <summary>A pod with coins and drone energy that lands on a cell once the wave has sent its last creature out.</summary>
        public static LevelEvent SupplyDrop(int wave, Vector2Int cell, int coins, int energy, float delay = DefaultDropDelay, float seconds = DefaultDropSeconds) =>
            new LevelEvent(LevelEventKind.SupplyDrop, wave, wave, new[] { cell }, delay, seconds, amount: coins, energy: energy);

        /// <summary>
        /// The same pod with coins that differ per difficulty (Easy to Psycho; specs v2, level 15): the amount the
        /// event itself holds is Medium's, the generator writes the others per difficulty asset.
        /// </summary>
        public static LevelEvent SupplyDrop(int wave, Vector2Int cell, int[] coinsPerDifficulty, int energy, float delay = DefaultDropDelay, float seconds = DefaultDropSeconds)
        {
            LevelEvent drop = SupplyDrop(wave, cell, coinsPerDifficulty[coinsPerDifficulty.Length > 1 ? 1 : 0], energy, delay, seconds);
            drop._specCoins = coinsPerDifficulty;
            return drop;
        }

        /// <summary>A quake during a wave: a rumble of some seconds, then one jolt of the given strength (0 to 1).</summary>
        public static LevelEvent Quake(int wave, float strength = DefaultQuakeStrength, float delay = DefaultQuakeDelay, float rumble = DefaultQuakeRumble, Vector2Int[] cells = null) =>
            new LevelEvent(LevelEventKind.Quake, wave, wave, cells, delay, rumble, amount: strength);

        /// <summary>
        /// The level's last boss shows itself during a wave: the cell is marked for the telegraph's seconds, it surfaces
        /// there and stands exposed for its window, then dives.
        /// </summary>
        /// <param name="focus">The game is held and the camera shows it (S5 M7a: nobody saw the one at Drillhead Prime).</param>
        public static LevelEvent BossCameo(int wave, Vector2Int cell, float delay = DefaultCameoDelay, float telegraph = DefaultCameoTelegraph, float exposed = DefaultCameoExposed, bool focus = false) =>
            new LevelEvent(LevelEventKind.BossCameo, wave, wave, new[] { cell }, delay, telegraph, amount: exposed) { _focus = focus };

        public LevelEventKind Kind => _kind;
        public int FromWave => _fromWave;
        public int ToWave => _toWave;
        public Vector2Int[] Cells => _cells;
        public float Delay => _delay;
        public float Seconds => _seconds;
        public float Radius => _radius;
        public float Amount => _amount;
        public DamageType Feeds => _feeds;
        public float FeedSeconds => _feedSeconds;
        public float FeedRate => _feedRate;
        public Color Color => _color;

        /// <summary>Whiteout: how thick the snow falls while it hangs (0 to 1).</summary>
        public float Snowfall => _snowfall;

        /// <summary>Whiteout: the waves before the preview goes blank that count down to it.</summary>
        public int WarnWaves => _warnWaves;

        /// <summary>Whiteout: how much of the squall's fog is left out (0 to 1).</summary>
        public float FogThinned => _fogThinned;

        /// <summary>Boss cameo: shown as a focus moment, the game held meanwhile.</summary>
        public bool Focus => _focus;

        /// <summary>Supply drop: the coins in the pod.</summary>
        public int Coins => (int)Math.Round(_amount);

        /// <summary>A spec-built pod's coins by difficulty index (Easy to Psycho); empty when it has one amount.</summary>
        public int[] CoinsPerDifficulty => _specCoins;

        /// <summary>Supply drop: the coins in the pod on a difficulty (its own entry, or the event's amount).</summary>
        public int CoinsFor(DifficultyProfile difficulty)
        {
            for (int i = 0; difficulty != null && _coinsPerDifficulty != null && i < _coinsPerDifficulty.Length; i++)
            {
                if (_coinsPerDifficulty[i].Difficulty == difficulty)
                {
                    return _coinsPerDifficulty[i].Coins;
                }
            }

            return Coins;
        }

        /// <summary>Supply drop: the drone energy in the pod.</summary>
        public int Energy => _energy;

        /// <summary>Quake: the strength of the jolt, held to what the camera may be asked.</summary>
        public float Strength => Math.Max(0f, Math.Min(MaxQuakeStrength, _amount));

        /// <summary>Boss cameo: the seconds the boss stands exposed after it surfaces.</summary>
        public float Exposed => Math.Max(0f, _amount);

        /// <summary>True for a wave inside the span (1-based; an open end runs to the last wave).</summary>
        public bool Covers(int waveNumber) => waveNumber >= _fromWave && (_toWave <= 0 || waveNumber <= _toWave);

        /// <summary>True when the event lands on a cell of its own every wave it covers (a strike, a pod, a boss's cameo).</summary>
        public bool NeedsCell => _kind == LevelEventKind.Lightning || _kind == LevelEventKind.SupplyDrop || _kind == LevelEventKind.BossCameo;

        /// <summary>
        /// The cell this wave's strike or pod is marked on: the cells in turn from the span's first wave. An event
        /// without cells (a quake that breaks no ground) has none: <see cref="NoCell"/>.
        /// </summary>
        public Vector2Int CellFor(int waveNumber) => _cells == null || _cells.Length == 0 ? NoCell : _cells[(waveNumber - _fromWave) % _cells.Length];

        /// <summary><see cref="CellFor"/> of an event that names no cell.</summary>
        public static readonly Vector2Int NoCell = new Vector2Int(-1, -1);

        /// <summary>What is wrong with the event on a level of this size and length, or null.</summary>
        public string Problem(int waveCount, GridMap grid)
        {
            if (_fromWave > waveCount || (_toWave > 0 && _toWave < _fromWave) || _toWave > waveCount)
            {
                return $"{_kind} spans waves {_fromWave} to {_toWave} on a level of {waveCount}";
            }

            if (_kind == LevelEventKind.Surge)
            {
                return _toWave > 0 && _toWave == _fromWave ? "a surge of one wave joins nothing" : null;
            }

            if (_kind == LevelEventKind.Whiteout)
            {
                return null;
            }

            if (NeedsCell && (_cells == null || _cells.Length == 0))
            {
                return $"a {Name} event names no cell";
            }

            for (int i = 0; _cells != null && i < _cells.Length; i++)
            {
                if (!grid.Contains(_cells[i]))
                {
                    return $"{Name} cell {_cells[i]} lies off the map";
                }
            }

            if (_kind == LevelEventKind.SupplyDrop && Coins <= 0 && _energy <= 0)
            {
                return "a supply drop brings nothing";
            }

            int lastCovered = _toWave > 0 ? _toWave : waveCount;
            if (_kind == LevelEventKind.SupplyDrop && lastCovered > waveCount - DropFreeLastWaves)
            {
                return $"a supply drop on wave {lastCovered} of {waveCount}: the last {DropFreeLastWaves} waves take none";
            }

            if (_kind == LevelEventKind.Quake && _amount <= 0f)
            {
                return "a quake of no strength shakes nothing";
            }

            if (_kind == LevelEventKind.BossCameo && _amount <= 0f)
            {
                return "a boss cameo that stands exposed for no time shows nothing";
            }

            return null;
        }

        private string Name => _kind == LevelEventKind.SupplyDrop ? "supply drop" : _kind == LevelEventKind.BossCameo ? "boss cameo" : _kind.ToString().ToLowerInvariant();
    }
}
