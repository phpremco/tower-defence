using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// The level's own events over its waves (S5 3.9), without anything that is seen or heard: when a strike, a pod or
    /// a quake is marked and when it lands, which waves run as one surge, and which waves a squall hides. Pure; the
    /// level controller feeds it the waves and the clock, applies what lands, and views and the HUD listen to its events.
    /// </summary>
    public sealed class LevelEventSchedule
    {
        // One marked thing on its clock: a lightning strike, a supply pod, a quake, a boss's cameo.
        private struct Timed
        {
            public LevelEvent Event;
            public Vector2Int Cell;
            public float Wait;
            public float Fuse;
            public bool Marked;
        }

        private readonly IReadOnlyList<LevelEvent> _events;
        private readonly List<Timed> _timed = new List<Timed>(4);
        private readonly List<Timed> _landing = new List<Timed>(2);
        private LevelEvent _surge;
        private LevelEvent _whiteout;

        public LevelEventSchedule(IReadOnlyList<LevelEvent> events)
        {
            _events = events ?? new LevelEvent[0];
            // A squall over the first wave hangs over the field before anything starts; nobody listens yet, so no event.
            _whiteout = WhiteoutOver(0);
        }

        /// <summary>
        /// Raised when a cell is marked: the event, the cell and the seconds until it lands there. For a quake the
        /// mark is the rumble, and the cell is <see cref="LevelEvent.NoCell"/> when it names none. For a boss's cameo
        /// the mark is the telegraph of the spot it surfaces at.
        /// </summary>
        public event Action<LevelEvent, Vector2Int, float> Marked;

        /// <summary>Raised when a strike or a pod lands on its cell, when a quake's jolt comes and when a boss surfaces for its cameo.</summary>
        public event Action<LevelEvent, Vector2Int> Landed;

        /// <summary>Raised when a surge begins (true) and when the wave after it starts or the level ends (false).</summary>
        public event Action<LevelEvent, bool> SurgeChanged;

        /// <summary>Raised when a squall closes in (true) and when it lifts or the level ends (false).</summary>
        public event Action<LevelEvent, bool> WhiteoutChanged;

        /// <summary>The surge under way, or null.</summary>
        public LevelEvent Surge => _surge;

        /// <summary>
        /// The squall over the field, or null: from the start of the wave before its span (whose preview is the first
        /// it hides) until the wave after its span starts.
        /// </summary>
        public LevelEvent Whiteout => _whiteout;

        /// <summary>
        /// True when the preview of this wave (1-based) is blank: what comes, how it is split over the roads and the
        /// front it leans on. The wave itself is as written; only the telling is gone.
        /// </summary>
        public bool HidesPreview(int waveNumber)
        {
            for (int i = 0; i < _events.Count; i++)
            {
                if (_events[i].Kind == LevelEventKind.Whiteout && _events[i].Covers(waveNumber))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The countdown before a wave (1-based): nothing inside a surge, where a wave follows the last creature of the
        /// wave before it; the written delay everywhere else, the first wave of a surge included.
        /// </summary>
        public float StartDelay(int waveNumber, float written)
        {
            for (int i = 0; i < _events.Count; i++)
            {
                LevelEvent e = _events[i];
                if (e.Kind == LevelEventKind.Surge && waveNumber > e.FromWave && e.Covers(waveNumber))
                {
                    return 0f;
                }
            }

            return written;
        }

        /// <summary>A wave starts (1-based): its strikes and quakes are set on their clocks, a surge or a squall begins or is over.</summary>
        public void BeginWave(int waveNumber)
        {
            LevelEvent surge = null;
            for (int i = 0; i < _events.Count; i++)
            {
                LevelEvent e = _events[i];
                if (!e.Covers(waveNumber))
                {
                    continue;
                }

                if (e.Kind == LevelEventKind.Surge)
                {
                    surge = e;
                }
                else if (e.Kind == LevelEventKind.Quake || ((e.Kind == LevelEventKind.Lightning || e.Kind == LevelEventKind.BossCameo) && e.Cells.Length > 0))
                {
                    _timed.Add(new Timed { Event = e, Cell = e.CellFor(waveNumber), Wait = e.Delay, Fuse = e.Seconds });
                }
            }

            SetSurge(surge);
            SetWhiteout(WhiteoutOver(waveNumber));
        }

        /// <summary>A wave has sent its last creature out (1-based): a supply pod of the wave is set on its clock.</summary>
        public void EndWave(int waveNumber)
        {
            for (int i = 0; i < _events.Count; i++)
            {
                LevelEvent e = _events[i];
                if (e.Kind == LevelEventKind.SupplyDrop && e.Covers(waveNumber) && e.Cells.Length > 0)
                {
                    _timed.Add(new Timed { Event = e, Cell = e.CellFor(waveNumber), Wait = e.Delay, Fuse = e.Seconds });
                }
            }
        }

        /// <summary>
        /// The level is over: a surge or a squall under way ends and whatever is still on its clock is dropped, but
        /// for a supply pod of a level that is won: it lands at once (marked or not), so what it holds is the
        /// player's. The validator keeps pods out of the last waves; this is for a field cleared early.
        /// </summary>
        public void End(bool won = false)
        {
            _landing.Clear();
            for (int i = 0; won && i < _timed.Count; i++)
            {
                if (_timed[i].Event.Kind == LevelEventKind.SupplyDrop)
                {
                    _landing.Add(_timed[i]);
                }
            }

            _timed.Clear();
            // After the clock is empty: a listener may ask the schedule anything while a pod lands.
            for (int i = 0; i < _landing.Count; i++)
            {
                Landed?.Invoke(_landing[i].Event, _landing[i].Cell);
            }

            _landing.Clear();
            SetSurge(null);
            SetWhiteout(null);
        }

        /// <summary>
        /// False for a kind that is only a value yet: the schedule and the controller do nothing with it (none today;
        /// <see cref="LevelEventKind.BossCameo"/> was one until S5 M1 gave it its row). The validator warns of a
        /// level that uses one and a test holds the list of them to what is known to be pending.
        /// </summary>
        public static bool HasBehaviour(LevelEventKind kind) =>
            kind == LevelEventKind.Lightning || kind == LevelEventKind.Surge || kind == LevelEventKind.Whiteout
            || kind == LevelEventKind.SupplyDrop || kind == LevelEventKind.Quake || kind == LevelEventKind.BossCameo;

        /// <summary>The kinds among these events that have no behaviour yet, each once, in the order of the enum.</summary>
        public static void Pending(IReadOnlyList<LevelEvent> events, List<LevelEventKind> into)
        {
            for (int i = 0; events != null && i < events.Count; i++)
            {
                if (events[i] != null && !HasBehaviour(events[i].Kind) && !into.Contains(events[i].Kind))
                {
                    into.Add(events[i].Kind);
                }
            }

            into.Sort();
        }

        /// <summary>Marks a cell now, whatever the wave (tests, the debug tools): it lands after the seconds of the event.</summary>
        public void Trigger(LevelEvent timed, Vector2Int cell)
        {
            _timed.Add(new Timed { Event = timed, Cell = cell, Wait = 0f, Fuse = timed.Seconds });
        }

        public void Tick(float deltaTime)
        {
            for (int i = _timed.Count - 1; i >= 0; i--)
            {
                Timed timed = _timed[i];
                if (!timed.Marked)
                {
                    timed.Wait -= deltaTime;
                    if (timed.Wait > 0f)
                    {
                        _timed[i] = timed;
                        continue;
                    }

                    timed.Marked = true;
                    _timed[i] = timed;
                    Marked?.Invoke(timed.Event, timed.Cell, timed.Fuse);
                    continue;
                }

                timed.Fuse -= deltaTime;
                if (timed.Fuse > 0f)
                {
                    _timed[i] = timed;
                    continue;
                }

                _timed.RemoveAt(i);
                Landed?.Invoke(timed.Event, timed.Cell);
            }
        }

        /// <summary>
        /// Waves until the next announced squall blanks the preview, counted from this wave (1-based, zero before the
        /// first); zero when none is near enough to be told. The preview goes blank a wave before the span: what it
        /// shows is the wave to come.
        /// </summary>
        public int WhiteoutCountdown(int waveNumber)
        {
            for (int i = 0; i < _events.Count; i++)
            {
                LevelEvent e = _events[i];
                int left = e.FromWave - 1 - waveNumber;
                if (e.Kind == LevelEventKind.Whiteout && left > 0 && left <= e.WarnWaves)
                {
                    return left;
                }
            }

            return 0;
        }

        // The squall over the field while this wave runs (zero: before the first): the one that hides this wave or the next.
        private LevelEvent WhiteoutOver(int waveNumber)
        {
            for (int i = 0; i < _events.Count; i++)
            {
                LevelEvent e = _events[i];
                if (e.Kind == LevelEventKind.Whiteout && (e.Covers(waveNumber) || e.Covers(waveNumber + 1)))
                {
                    return e;
                }
            }

            return null;
        }

        private void SetSurge(LevelEvent surge)
        {
            if (ReferenceEquals(surge, _surge))
            {
                return;
            }

            LevelEvent was = _surge;
            _surge = surge;
            if (was != null)
            {
                SurgeChanged?.Invoke(was, false);
            }

            if (surge != null)
            {
                SurgeChanged?.Invoke(surge, true);
            }
        }

        private void SetWhiteout(LevelEvent whiteout)
        {
            if (ReferenceEquals(whiteout, _whiteout))
            {
                return;
            }

            LevelEvent was = _whiteout;
            _whiteout = whiteout;
            if (was != null)
            {
                WhiteoutChanged?.Invoke(was, false);
            }

            if (whiteout != null)
            {
                WhiteoutChanged?.Invoke(whiteout, true);
            }
        }
    }
}
