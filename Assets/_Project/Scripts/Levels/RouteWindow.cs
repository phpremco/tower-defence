using System;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// A road of a level that is not open for the whole level (S5 3.9: a road sealed under a crust that breaks, a span
    /// that falls): the wave it opens on and the wave it closes on, with other waves per difficulty where the level
    /// writes them. Data on the level, read by the pure <see cref="RouteSchedule"/>. Only spawns read it: a creature
    /// already on the road walks on. Views (the crust, the span) and the HUD listen to the schedule.
    /// </summary>
    [Serializable]
    public sealed class RouteWindow
    {
        /// <summary>Waves ahead of a change the field warns of it; a sinkhole (<see cref="ElementNest.OpensAtWave"/>) warns as long.</summary>
        public const int DefaultWarnWaves = 3;

        /// <summary>The colour of a seal the level gives none: the generator writes it where a spec leaves the colour empty.</summary>
        public static readonly Color DefaultColor = new Color(1f, 0.48f, 0.12f);

        [Tooltip("The ground path this is about, as an index into the level's paths.")]
        [SerializeField] [Min(0)] private int _pathIndex;
        [Tooltip("The first wave creatures are sent down the road; zero or one: from the start.")]
        [SerializeField] [Min(0)] private int _opensAtWave;
        [Tooltip("The first wave no creature is sent down the road any more; zero: it never closes.")]
        [SerializeField] [Min(0)] private int _closesAtWave;
        [Tooltip("Other waves on some difficulties; a difficulty not listed uses the two above.")]
        [SerializeField] private RouteTiming[] _perDifficulty = new RouteTiming[0];
        [Tooltip("Waves ahead of the change the field shows it coming (cracks that brighten, a span that groans); zero gives no warning.")]
        [SerializeField] [Min(0)] private int _warnWaves = DefaultWarnWaves;
        [Tooltip("The last waves before the change on which the HUD counts it down in words; zero says nothing.")]
        [SerializeField] [Min(0)] private int _countdownWaves;
        [Tooltip("The colour of the road's seal and of its warning; views read it, logic does not.")]
        [ColorUsage(false)] [SerializeField] private Color _color = DefaultColor;
        [Tooltip("The landmark of the level's environment set laid along the road while it is closed (a crust); empty lays none. View only.")]
        [SerializeField] private string _sealedPiece = string.Empty;
        [Tooltip("The landmark that takes the sealed piece's place once the road is open (the broken crust); empty leaves the road bare. View only.")]
        [SerializeField] private string _openedPiece = string.Empty;

        public RouteWindow()
        {
        }

        /// <summary>A window built in code (tests, tools); every number as the Inspector would hold it.</summary>
        public RouteWindow(int pathIndex, int opensAtWave, int closesAtWave, int warnWaves = DefaultWarnWaves, RouteTiming[] perDifficulty = null, int countdownWaves = 0)
        {
            _pathIndex = pathIndex;
            _opensAtWave = opensAtWave;
            _closesAtWave = closesAtWave;
            _warnWaves = warnWaves;
            _perDifficulty = perDifficulty ?? new RouteTiming[0];
            _countdownWaves = countdownWaves;
        }

        public int PathIndex => _pathIndex;
        public int WarnWaves => _warnWaves;

        /// <summary>The last waves before the change on which the HUD says it in words ("breaks in 2 waves"); zero says nothing.</summary>
        public int CountdownWaves => _countdownWaves;
        public Color Color => _color;

        /// <summary>S5 M5: the piece laid along the road while it is closed, by its name in the level's environment set; views read it, logic does not.</summary>
        public string SealedPiece => _sealedPiece ?? string.Empty;

        /// <summary>The piece in the sealed one's place once the road is open.</summary>
        public string OpenedPiece => _openedPiece ?? string.Empty;
        public RouteTiming[] PerDifficulty => _perDifficulty;

        /// <summary>The first wave the road is open on this difficulty (one: from the start).</summary>
        public int OpensFor(DifficultyProfile difficulty) => Math.Max(1, Find(difficulty, out RouteTiming own) ? own.OpensAtWave : _opensAtWave);

        /// <summary>The first wave the road is closed again on this difficulty; zero: never.</summary>
        public int ClosesFor(DifficultyProfile difficulty) => Find(difficulty, out RouteTiming own) ? own.ClosesAtWave : _closesAtWave;

        /// <summary>True when creatures may be sent down the road on this wave (1-based) of this difficulty.</summary>
        public bool OpenOn(int waveNumber, DifficultyProfile difficulty)
        {
            int closes = ClosesFor(difficulty);
            return waveNumber >= OpensFor(difficulty) && (closes <= 0 || waveNumber < closes);
        }

        /// <summary>
        /// The next wave after this one on which the road opens or closes on this difficulty, or zero when it stays as
        /// it is for the rest of the level.
        /// </summary>
        public int NextChange(int waveNumber, DifficultyProfile difficulty)
        {
            int opens = OpensFor(difficulty);
            int closes = ClosesFor(difficulty);
            if (waveNumber < opens && (closes <= 0 || opens < closes))
            {
                return opens;
            }

            return closes > waveNumber && closes > opens ? closes : 0;
        }

        /// <summary>What is wrong with the window's own numbers, or null (<see cref="RouteChecks"/> holds it to the level's roads and waves).</summary>
        public string Problem()
        {
            if (_closesAtWave > 0 && _closesAtWave <= Math.Max(1, _opensAtWave))
            {
                return $"road {_pathIndex} closes at wave {_closesAtWave}, before it has opened (wave {Math.Max(1, _opensAtWave)})";
            }

            for (int i = 0; _perDifficulty != null && i < _perDifficulty.Length; i++)
            {
                RouteTiming timing = _perDifficulty[i];
                if (timing.Difficulty == null)
                {
                    return $"road {_pathIndex}: a timing without a difficulty";
                }

                if (timing.ClosesAtWave > 0 && timing.ClosesAtWave <= Math.Max(1, timing.OpensAtWave))
                {
                    return $"road {_pathIndex} closes at wave {timing.ClosesAtWave} on {timing.Difficulty.name}, before it has opened";
                }

                for (int j = 0; j < i; j++)
                {
                    if (_perDifficulty[j].Difficulty == timing.Difficulty)
                    {
                        return $"road {_pathIndex}: {timing.Difficulty.name} is listed twice";
                    }
                }
            }

            return null;
        }

        private bool Find(DifficultyProfile difficulty, out RouteTiming timing)
        {
            for (int i = 0; difficulty != null && _perDifficulty != null && i < _perDifficulty.Length; i++)
            {
                if (_perDifficulty[i].Difficulty == difficulty)
                {
                    timing = _perDifficulty[i];
                    return true;
                }
            }

            timing = default;
            return false;
        }
    }
}
