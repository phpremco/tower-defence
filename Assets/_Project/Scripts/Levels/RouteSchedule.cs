using System;
using System.Collections.Generic;

namespace Game.Levels
{
    /// <summary>
    /// The roads of a level that open or close during it (S5 3.9, <see cref="RouteWindow"/>), without anything that is
    /// seen or heard. Pure; the level controller tells it every wave that starts and asks it where a spawn goes.
    /// Only spawns read it: a creature on a road that closes behind it walks on, nobody re-paths. Views (a crust that
    /// breaks, a span that falls) and the HUD listen to its events. Not to be confused with <see cref="RoadSchedule"/>,
    /// the validator of the roads a wave script writes per wave: the scripts keep their waves off a closed road
    /// themselves, the level validator holds the two together (<see cref="RouteChecks"/>), and this schedule is what
    /// the field shows and the last guard on a spawn: at a gate through <see cref="PathFor"/>, out of a nest or a pool
    /// through <c>OffRoadRoute</c>, which takes this schedule and joins no closed road.
    /// </summary>
    public sealed class RouteSchedule
    {
        private readonly IReadOnlyList<RouteWindow> _windows;
        private readonly DifficultyProfile _difficulty;
        private readonly bool[] _open;
        private readonly IReadOnlyList<int> _mainRoads;

        /// <summary><see cref="PathFor"/> of a spawn when every main road is closed: it has no road to come in on.</summary>
        public const int NoRoad = -1;

        private static readonly int[] FirstPathOnly = { 0 };

        /// <param name="pathCount">How many paths the level has; a window on a path past them is ignored.</param>
        /// <param name="mainRoads">
        /// The level's main ground roads in order (<see cref="FrontSplit.Roads"/>): a spawn whose own road is closed
        /// takes the first of them that is open. Null stands for a level whose only main road is its first path.
        /// </param>
        public RouteSchedule(IReadOnlyList<RouteWindow> windows, DifficultyProfile difficulty, int pathCount, IReadOnlyList<int> mainRoads = null)
        {
            _windows = windows ?? new RouteWindow[0];
            _difficulty = difficulty;
            _mainRoads = mainRoads != null && mainRoads.Count > 0 ? mainRoads : FirstPathOnly;
            _open = new bool[Math.Max(0, pathCount)];
            for (int i = 0; i < _open.Length; i++)
            {
                _open[i] = true;
            }

            // Before the first wave a road is as its first wave finds it; nobody listens yet, so no event.
            for (int i = 0; i < _windows.Count; i++)
            {
                if (Has(_windows[i]))
                {
                    _open[_windows[i].PathIndex] = _windows[i].OpenOn(1, difficulty);
                }
            }
        }

        /// <summary>Raised when a road opens (true) or closes (false) with the wave that starts.</summary>
        public event Action<RouteWindow, bool> RouteChanged;

        /// <summary>
        /// Raised at the start of a wave within the window's warning of a change: the waves left until the road opens
        /// or closes (from <see cref="RouteWindow.WarnWaves"/> down to one).
        /// </summary>
        public event Action<RouteWindow, int> RouteNearing;

        /// <summary>The level's windows, for a view that builds one seal per road.</summary>
        public IReadOnlyList<RouteWindow> Windows => _windows;

        /// <summary>True on a level that opens or closes a road at all.</summary>
        public bool Any => _windows.Count > 0;

        /// <summary>True while creatures are sent down the path; every path without a window is always open.</summary>
        public bool IsOpen(int pathIndex) => pathIndex < 0 || pathIndex >= _open.Length || _open[pathIndex];

        /// <summary>
        /// The path a spawn written for <paramref name="pathIndex"/> comes in on: its own while that is open, else the
        /// first main road of the level that is open, never a closed one; <see cref="NoRoad"/> when none is (the
        /// validator refuses such a level). The level's waves never ask for a closed road (the validator holds them
        /// to it); this is the guard for a tool that spawns by hand or a boss route written wrong.
        /// </summary>
        public int PathFor(int pathIndex)
        {
            if (IsOpen(pathIndex))
            {
                return pathIndex;
            }

            for (int i = 0; i < _mainRoads.Count; i++)
            {
                if (IsOpen(_mainRoads[i]))
                {
                    return _mainRoads[i];
                }
            }

            return NoRoad;
        }

        /// <summary>
        /// True when creatures may be sent down the path on the given wave (1-based) of this run's difficulty,
        /// whatever wave runs now: what a player who watches the seal can tell a wave ahead, and so what a bot may read.
        /// </summary>
        public bool IsOpenOn(int pathIndex, int waveNumber)
        {
            for (int i = 0; i < _windows.Count; i++)
            {
                if (Has(_windows[i]) && _windows[i].PathIndex == pathIndex)
                {
                    return _windows[i].OpenOn(waveNumber, _difficulty);
                }
            }

            return true;
        }

        /// <summary>
        /// How near a road is to its next change at the wave that runs now, for a view that builds up to it: zero
        /// outside the warning, rising to one at the last wave before the change.
        /// </summary>
        public float Nearness(RouteWindow window, int waveNumber)
        {
            int next = window.NextChange(waveNumber, _difficulty);
            int left = next - waveNumber;
            return next <= 0 || window.WarnWaves <= 0 || left > window.WarnWaves ? 0f : 1f - (left - 1) / (float)window.WarnWaves;
        }

        /// <summary>A wave starts (1-based): roads open or close with it, and a change that is near is announced.</summary>
        public void BeginWave(int waveNumber)
        {
            for (int i = 0; i < _windows.Count; i++)
            {
                RouteWindow window = _windows[i];
                if (!Has(window))
                {
                    continue;
                }

                bool open = window.OpenOn(waveNumber, _difficulty);
                if (open != _open[window.PathIndex])
                {
                    _open[window.PathIndex] = open;
                    RouteChanged?.Invoke(window, open);
                }

                int next = window.NextChange(waveNumber, _difficulty);
                if (next > 0 && next - waveNumber <= window.WarnWaves)
                {
                    RouteNearing?.Invoke(window, next - waveNumber);
                }
            }
        }

        /// <summary>
        /// S5 M4, the HUD's countdown in words: how many waves after <paramref name="waveNumber"/> the nearest road
        /// that counts down (<see cref="RouteWindow.CountdownWaves"/>) changes, and whether it opens then. Zero: no
        /// road is that near its change.
        /// </summary>
        public int Countdown(int waveNumber, out bool opens)
        {
            int nearest = 0;
            opens = false;
            for (int i = 0; i < _windows.Count; i++)
            {
                RouteWindow window = _windows[i];
                if (!Has(window) || window.CountdownWaves <= 0)
                {
                    continue;
                }

                int next = window.NextChange(waveNumber, _difficulty);
                int left = next - waveNumber;
                if (next > 0 && left <= window.CountdownWaves && (nearest == 0 || left < nearest))
                {
                    nearest = left;
                    opens = !window.OpenOn(waveNumber, _difficulty);
                }
            }

            return nearest;
        }

        private bool Has(RouteWindow window) => window != null && window.PathIndex >= 0 && window.PathIndex < _open.Length;
    }
}
