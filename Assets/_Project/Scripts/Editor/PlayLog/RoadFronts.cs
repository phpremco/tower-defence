using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Game.Enemies;

namespace Game.Editor.PlayLog
{
    /// <summary>
    /// Where a wave's rush meets the tanks, as one "fronts" line per wave and road (S5 M8g). While the wave's rush and a
    /// tank are on the same road, it notes now and then how far the first of each has come, and once, as exactly as it
    /// is looked at, where the rush comes up to them. Tanks of the wave itself and of earlier waves are kept apart.
    /// The same walkers count as in the timing line. It only reads.
    /// </summary>
    public sealed class RoadFronts
    {
        private const float SampleSeconds = 2f;

        // The rush has met a tank once it is this close behind it, in cells, or past it.
        private const float MeetWithin = 2f;

        private sealed class Walker
        {
            public Front Front;
            public bool Tank;
        }

        // How far the first creature of a kind has come; none has when its progress is below zero.
        private struct Place
        {
            public float Progress;
            public float Share;
            public int Wave;

            public static readonly Place None = new Place { Progress = -1f };

            public bool Known => Progress >= 0f;

            public void Look(float progress, float share, int wave)
            {
                if (progress > Progress)
                {
                    Progress = progress;
                    Share = share;
                    Wave = wave;
                }
            }
        }

        private sealed class Front
        {
            public int Wave;
            public int Road;
            public float Start;
            public bool Sent;
            public int RushAlive;
            public float NextSample;
            public string Met = "null";
            public string MetEarlier = "null";
            public readonly StringBuilder Samples = new StringBuilder();
            public Place Tank;
            public Place Earlier;
            public Place Rush;
        }

        private readonly Action<string> _write;
        private readonly float _meetWithin;
        private readonly Dictionary<Enemy, Walker> _walkers = new Dictionary<Enemy, Walker>();
        private readonly List<Front> _open = new List<Front>();
        private int _wave;
        private float _waveStart;

        public RoadFronts(float cellSize, Action<string> write)
        {
            _meetWithin = MeetWithin * cellSize;
            _write = write;
        }

        public void WaveStarted(int wave, float now)
        {
            WaveSent();
            _wave = wave;
            _waveStart = now;
        }

        public void WaveSent()
        {
            for (int i = 0; i < _open.Count; i++)
            {
                _open[i].Sent = true;
            }
        }

        /// <summary>A walker (no boss) has come in at the start of a road.</summary>
        public void CameIn(Enemy enemy, int road, bool tank)
        {
            if (_wave == 0)
            {
                return;
            }

            Gone(enemy);
            Front front = FrontOf(road);
            front.RushAlive += tank ? 0 : 1;
            _walkers[enemy] = new Walker { Front = front, Tank = tank };
        }

        public void Gone(Enemy enemy)
        {
            if (_walkers.TryGetValue(enemy, out Walker walker))
            {
                _walkers.Remove(enemy);
                walker.Front.RushAlive -= walker.Tank ? 0 : 1;
            }
        }

        public void Look(float now)
        {
            if (_open.Count == 0)
            {
                return;
            }

            for (int i = 0; i < _open.Count; i++)
            {
                _open[i].Tank = _open[i].Earlier = _open[i].Rush = Place.None;
            }

            foreach (KeyValuePair<Enemy, Walker> pair in _walkers)
            {
                if (pair.Key != null && pair.Key.IsAlive)
                {
                    PlaceWalker(pair.Value, pair.Key.PathProgress, PlayLogRecorder.ShareOf(pair.Key));
                }
            }

            for (int i = _open.Count - 1; i >= 0; i--)
            {
                Front front = _open[i];
                Note(front, now);
                if (front.Sent && front.RushAlive == 0)
                {
                    Write(front);
                    _open.RemoveAt(i);
                }
            }
        }

        /// <summary>The level is over: every wave still open is written as it stands.</summary>
        public void Finish()
        {
            for (int i = 0; i < _open.Count; i++)
            {
                Write(_open[i]);
            }

            _open.Clear();
            _walkers.Clear();
        }

        private Front FrontOf(int road)
        {
            for (int i = 0; i < _open.Count; i++)
            {
                if (_open[i].Wave == _wave && _open[i].Road == road)
                {
                    return _open[i];
                }
            }

            var front = new Front { Wave = _wave, Road = road, Start = _waveStart };
            _open.Add(front);
            return front;
        }

        private void PlaceWalker(Walker walker, float progress, float share)
        {
            Front own = walker.Front;
            if (!walker.Tank)
            {
                own.Rush.Look(progress, share, own.Wave);
                return;
            }

            own.Tank.Look(progress, share, own.Wave);
            for (int i = 0; i < _open.Count; i++)
            {
                if (_open[i].Road == own.Road && _open[i].Wave > own.Wave)
                {
                    _open[i].Earlier.Look(progress, share, own.Wave);
                }
            }
        }

        // A sample is [seconds since the wave's start, share of the wave's first tank, of its first rush creature, of the
        // first tank of an earlier wave]; a meeting is [seconds, the tank's share, the rush's, the tank's wave].
        private void Note(Front front, float now)
        {
            if (!front.Rush.Known || (!front.Tank.Known && !front.Earlier.Known))
            {
                return;
            }

            string at = JsonLine.Number(now - front.Start, 1);
            if (front.Met == "null" && Meets(front.Rush, front.Tank))
            {
                front.Met = Meeting(at, front.Tank, front.Rush);
            }

            if (front.MetEarlier == "null" && Meets(front.Rush, front.Earlier))
            {
                front.MetEarlier = Meeting(at, front.Earlier, front.Rush);
            }

            if (now >= front.NextSample)
            {
                front.NextSample = now + SampleSeconds;
                front.Samples.Append(front.Samples.Length > 0 ? ",[" : "[").Append(at).Append(',').Append(ShareOf(front.Tank))
                    .Append(',').Append(ShareOf(front.Rush)).Append(',').Append(ShareOf(front.Earlier)).Append(']');
            }
        }

        private bool Meets(Place rush, Place tank) => tank.Known && rush.Progress >= tank.Progress - _meetWithin;

        private static string Meeting(string at, Place tank, Place rush) =>
            "[" + at + "," + ShareOf(tank) + "," + ShareOf(rush) + "," + tank.Wave.ToString(CultureInfo.InvariantCulture) + "]";

        private static string ShareOf(Place place) => place.Known ? JsonLine.Number(place.Share, 3) : "null";

        private void Write(Front front)
        {
            if (front.Samples.Length == 0)
            {
                return;
            }

            _write(new JsonLine()
                .Add("type", "fronts")
                .Add("wave", front.Wave)
                .Add("road", front.Road)
                .Add("t_wave_start", front.Start)
                .Raw("met", front.Met)
                .Raw("met_earlier", front.MetEarlier)
                .Raw("samples", "[" + front.Samples + "]")
                .ToString());
        }
    }
}
