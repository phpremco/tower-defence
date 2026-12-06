using System.Collections.Generic;

namespace Game.Editor.PlayLog
{
    /// <summary>
    /// When one wave's walkers reached the first standing gate of one road, for the play log's "timing" line
    /// (S5 M8e test plan): its tanks and the rest (its rush) apart. A creature counts for the wave that sent it, however
    /// far the next one is. Plain numbers, so it can be tested without a level.
    /// </summary>
    public sealed class GateTiming
    {
        /// <summary>One creature the wave sent down this road.</summary>
        public sealed class Walker
        {
            internal string Kind;
            internal bool Tank;
            internal bool Reached;
            internal bool Dead;
        }

        private readonly int _wave;
        private readonly int _road;
        private readonly float _start;
        private readonly string _gate;
        private readonly float _stand;
        private readonly List<Walker> _walkers = new List<Walker>();
        private int _alive;
        private int _tanks;
        private int _tanksReached;
        private int _tanksAtRush;
        private string _tankKind;
        private string _rushKind;
        private float? _tankAt;
        private float? _rushAt;
        private float? _tankDiedAt;
        private float _tankDiedShare;
        private float _gateAtTank;
        private float _gateAtRush;
        private float _gateLow = 1f;

        /// <param name="start">When the wave started, on the level's clock.</param>
        /// <param name="gate">The gate's cell as JSON.</param>
        /// <param name="stand">How far along the road a creature stands at the gate.</param>
        public GateTiming(int wave, int road, float start, string gate, float stand)
        {
            _wave = wave;
            _road = road;
            _start = start;
            _gate = gate;
            _stand = stand;
        }

        /// <summary>The wave has sent everything it will send.</summary>
        public bool AllSent { get; set; }

        /// <summary>Everything it will send is sent and dead: its line can be written.</summary>
        public bool Over => AllSent && _alive == 0;

        public bool IsEmpty => _walkers.Count == 0;

        public Walker Add(string kind, bool tank)
        {
            var walker = new Walker { Kind = kind, Tank = tank };
            _walkers.Add(walker);
            _alive++;
            _tanks += tank ? 1 : 0;
            return walker;
        }

        /// <summary>A walker's place along its road now, with the gate's health share.</summary>
        public void Look(Walker walker, float progress, float now, float gate)
        {
            if (walker.Dead || walker.Reached || progress < _stand)
            {
                return;
            }

            walker.Reached = true;
            if (walker.Tank)
            {
                _tanksReached++;
                if (!_tankAt.HasValue)
                {
                    _tankAt = now;
                    _tankKind = walker.Kind;
                    _gateAtTank = gate;
                }
            }
            else if (!_rushAt.HasValue)
            {
                _rushAt = now;
                _rushKind = walker.Kind;
                _gateAtRush = gate;
                for (int i = 0; i < _walkers.Count; i++)
                {
                    _tanksAtRush += _walkers[i].Tank && _walkers[i].Reached && !_walkers[i].Dead ? 1 : 0;
                }
            }
        }

        /// <summary>The gate's health share while one of the wave's walkers may still bite it.</summary>
        public void LookAtGate(float share)
        {
            if (_alive > 0 && share < _gateLow)
            {
                _gateLow = share;
            }
        }

        /// <param name="share">How far along its road it was.</param>
        public void Died(Walker walker, float share, float now)
        {
            if (walker.Dead)
            {
                return;
            }

            walker.Dead = true;
            _alive--;
            if (walker.Tank)
            {
                _tankDiedAt = now;
                _tankDiedShare = share;
            }
        }

        public string Line()
        {
            bool noneReached = _tanks > 0 && _tanksReached == 0 && _tankDiedAt.HasValue;
            bool allTanksDead = _tanks > 0 && TanksAlive() == 0;
            return new JsonLine()
                .Add("type", "timing")
                .Add("wave", _wave)
                .Add("road", _road)
                .Raw("gate", _gate)
                .Add("t_wave_start", _start)
                .Add("over", Over)
                .Add("tanks", _tanks)
                .Add("rush", _walkers.Count - _tanks)
                .Raw("t_tank", Since(_tankAt))
                .Add("tank_kind", _tankKind)
                .Add("tanks_reached", _tanksReached)
                .Raw("tank_died_share", noneReached ? JsonLine.Number(_tankDiedShare, 3) : "null")
                .Raw("t_tank_died", noneReached ? Since(_tankDiedAt) : "null")
                .Raw("t_rush", Since(_rushAt))
                .Add("rush_kind", _rushKind)
                .Raw("tanks_standing_at_rush", _rushAt.HasValue ? JsonLine.Number(_tanksAtRush, 0) : "null")
                .Raw("t_last_tank_dead", allTanksDead ? Since(_tankDiedAt) : "null")
                .Raw("gate_at_tank", _tankAt.HasValue ? JsonLine.Number(_gateAtTank, 3) : "null")
                .Raw("gate_at_rush", _rushAt.HasValue ? JsonLine.Number(_gateAtRush, 3) : "null")
                .Add("gate_low", _gateLow, 3)
                .ToString();
        }

        private int TanksAlive()
        {
            int alive = 0;
            for (int i = 0; i < _walkers.Count; i++)
            {
                alive += _walkers[i].Tank && !_walkers[i].Dead ? 1 : 0;
            }

            return alive;
        }

        private string Since(float? at) => at.HasValue ? JsonLine.Number(at.Value - _start) : "null";
    }
}
