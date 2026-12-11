using System;
using System.Collections.Generic;

namespace Game.Levels
{
    /// <summary>
    /// The cycle of every spawn origin (the level's nests), driven by the wave data: an origin any wave sends creatures
    /// through is <see cref="OriginState.Marked"/> from the start, the rest stay <see cref="OriginState.Closed"/>. In a
    /// wave that uses it, it starts opening <see cref="OriginTiming.OpenLead"/> before its first creature is due, bursts,
    /// lets the creatures out once the maw is up, and then stays open for the rest of the level (Remco 2026-11-04: a
    /// side gate that sinks shut again reads like a sphincter); later waves may send more through it or none, as their
    /// data says. Pure logic with
    /// its own clock; views listen to <see cref="Signalled"/>. Origins cannot be hit, targeted or destroyed.
    /// A sinkhole (C2-F6, <see cref="ElementNest.IsSinkhole"/>) stays closed, plain ground, until its warning: from
    /// <see cref="ElementNest.WarnWaves"/> waves before its opening it is marked and warns once a wave
    /// (<see cref="OriginSignal.Warned"/>), and its first opening bursts as any origin's does.
    /// </summary>
    public sealed class OriginDirector
    {
        private readonly OriginTiming _timing;
        private readonly OriginState[] _states;
        private readonly float[] _stateStart;
        private readonly float[] _openAt;
        private readonly bool[] _burst;
        private readonly int[] _planned;
        private readonly int[] _emerged;
        private readonly NestAssignment[] _waves;
        private readonly int[] _opensAt;
        private readonly int[] _warning;
        private float _clock;
        private float _waveClock;

        /// <param name="nests">The level's nests: origin i is nest i.</param>
        /// <param name="waves">The nest of every nest spawn of every wave, drawn at the level start.</param>
        public OriginDirector(int nests, IReadOnlyList<NestAssignment> waves, OriginTiming timing)
            : this(nests, waves, timing, null)
        {
        }

        /// <param name="nests">The level's nests: origin i is nest i.</param>
        /// <param name="waves">The nest of every nest spawn of every wave, drawn at the level start.</param>
        /// <param name="nestData">The level's nests themselves, for the sinkholes among them; null: none is one.</param>
        public OriginDirector(int nests, IReadOnlyList<NestAssignment> waves, OriginTiming timing, IReadOnlyList<ElementNest> nestData)
        {
            _timing = timing;
            _states = new OriginState[nests];
            _stateStart = new float[nests];
            _openAt = new float[nests];
            _burst = new bool[nests];
            _planned = new int[nests];
            _emerged = new int[nests];
            _opensAt = new int[nests];
            _warning = new int[nests];
            _waves = new NestAssignment[waves.Count];
            for (int w = 0; w < waves.Count; w++)
            {
                _waves[w] = waves[w];
            }

            for (int i = 0; i < nests; i++)
            {
                _opensAt[i] = nestData != null && i < nestData.Count ? nestData[i].OpensAtWave : 0;
                _states[i] = UsedByAnyWave(i) && !IsSinkhole(i) ? OriginState.Marked : OriginState.Closed;
                _openAt[i] = float.PositiveInfinity;
            }

            // Before the first wave a sinkhole is as the first wave finds it; nobody listens yet, so no signal.
            Warn(1, false);
        }

        /// <summary>An origin changed state, burst open or let a creature out.</summary>
        public event Action<int, OriginSignal> Signalled;

        public int Count => _states.Length;

        public OriginState StateOf(int origin) => _states[origin];

        /// <summary>Seconds since the origin entered its state.</summary>
        public float TimeInState(int origin) => _clock - _stateStart[origin];

        /// <summary>The nest assignment of a wave (0-based), for the controller to route each nest spawn.</summary>
        public NestAssignment Wave(int index) => _waves[index];

        /// <summary>True when the origin is a sinkhole: shut and unseen until its warning, open from a later wave.</summary>
        public bool IsSinkhole(int origin) => _opensAt[origin] > 1;

        /// <summary>The waves left until a sinkhole opens while its warning shows (three down to one), else zero.</summary>
        public int WarningOf(int origin) => _warning[origin];

        /// <summary>
        /// How near a sinkhole's opening is on the wave under way, for a view that builds up to it: zero outside its
        /// warning, rising to one on the last wave before it opens (the route window's measure).
        /// </summary>
        public float Nearness(int origin) =>
            _warning[origin] <= 0 ? 0f : 1f - (_warning[origin] - 1) / (float)ElementNest.WarnWaves;

        /// <summary>The fewest waves until a sinkhole the level uses opens, while one warns (the HUD's words); zero: none warns.</summary>
        public int Countdown
        {
            get
            {
                int nearest = 0;
                foreach (int left in _warning)
                {
                    nearest = left > 0 && (nearest == 0 || left < nearest) ? left : nearest;
                }

                return nearest;
            }
        }

        /// <summary>A new wave starts: each origin it uses opens its lead time before that origin's first creature.</summary>
        public void BeginWave(int waveIndex, WaveScheduler scheduler)
        {
            _waveClock = 0f;
            Warn(waveIndex + 1, true);
            NestAssignment wave = _waves[waveIndex];
            for (int i = 0; i < _states.Length; i++)
            {
                _planned[i] = 0;
                _emerged[i] = 0;
                _openAt[i] = float.PositiveInfinity;
            }

            for (int g = 0; g < wave.GroupCount && g < scheduler.GroupCount; g++)
            {
                for (int k = 0; k < wave.CountOf(g) && k < scheduler.Total(g); k++)
                {
                    int nest = wave.NestOf(g, k);
                    if (nest < 0 || nest >= _states.Length)
                    {
                        continue;
                    }

                    _planned[nest]++;
                    _openAt[nest] = Math.Min(_openAt[nest], Math.Max(0f, scheduler.PlannedTime(g, k) - _timing.OpenLead));
                }
            }
        }

        /// <summary>Advances the clocks and moves every origin on through its cycle.</summary>
        public void Advance(float deltaTime)
        {
            _clock += deltaTime;
            _waveClock += deltaTime;
            for (int i = 0; i < _states.Length; i++)
            {
                Step(i);
            }
        }

        /// <summary>Whether a creature can come out of the origin now (the maw is up).</summary>
        public bool IsReady(int origin)
        {
            OriginState state = _states[origin];
            return state == OriginState.Open || (state == OriginState.Opening && TimeInState(origin) >= _timing.Emerge);
        }

        /// <summary>A creature came out (the view swells the maw for it).</summary>
        public void NotifyEmerged(int origin)
        {
            _emerged[origin]++;
            Signalled?.Invoke(origin, OriginSignal.Emerged);
        }

        /// <summary>Opens an origin at once (a wave called early sends its creatures out without waiting).</summary>
        public void ForceOpen(int origin)
        {
            if (IsReady(origin))
            {
                return;
            }

            if (!_burst[origin])
            {
                _burst[origin] = true;
                Signalled?.Invoke(origin, OriginSignal.Burst);
            }

            SetState(origin, OriginState.Open);
        }

        private void Step(int i)
        {
            switch (_states[i])
            {
                case OriginState.Marked:
                    if (_emerged[i] < _planned[i] && _waveClock >= _openAt[i])
                    {
                        _burst[i] = false;
                        SetState(i, OriginState.Opening);
                    }

                    break;
                case OriginState.Opening:
                    if (!_burst[i] && TimeInState(i) >= _timing.Burst)
                    {
                        _burst[i] = true;
                        Signalled?.Invoke(i, OriginSignal.Burst);
                    }

                    if (TimeInState(i) >= _timing.Open)
                    {
                        SetState(i, OriginState.Open);
                    }

                    break;
            }
        }

        private void SetState(int origin, OriginState state)
        {
            _states[origin] = state;
            _stateStart[origin] = _clock;
            Signalled?.Invoke(origin, OriginSignal.StateChanged);
        }

        // A sinkhole some wave uses is marked from the first wave of its warning and warns on every one of them.
        private void Warn(int waveNumber, bool signal)
        {
            for (int i = 0; i < _states.Length; i++)
            {
                int left = _opensAt[i] - waveNumber;
                bool warns = IsSinkhole(i) && left > 0 && left <= ElementNest.WarnWaves && UsedByAnyWave(i);
                _warning[i] = warns ? left : 0;
                if (!warns)
                {
                    continue;
                }

                if (_states[i] == OriginState.Closed)
                {
                    _states[i] = OriginState.Marked;
                    _stateStart[i] = _clock;
                    if (signal)
                    {
                        Signalled?.Invoke(i, OriginSignal.StateChanged);
                    }
                }

                if (signal)
                {
                    Signalled?.Invoke(i, OriginSignal.Warned);
                }
            }
        }

        private bool UsedByAnyWave(int nest)
        {
            foreach (NestAssignment wave in _waves)
            {
                if (wave.Uses(nest))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
