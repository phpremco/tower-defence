using System;
using System.Collections.Generic;
using System.Globalization;
using Game.Core;
using Game.Enemies;

namespace Game.Editor.PlayLog
{
    /// <summary>
    /// One "tank" line per tank (<see cref="GateTimingLog.IsTank"/>) for the play log, written as it leaves the field
    /// (S5 M8g). Its wave is the one it belongs to in the game, also for one that came out of a boss. Only a tank that comes
    /// in at the start of a road has a road and a gate here, the same gate as the timing line's; one out of a nest, a
    /// pool or a boss has neither, and so no arrival.
    /// </summary>
    public sealed class TankLog
    {
        private sealed class Tank
        {
            public int Id;
            public string Kind;
            public int Wave;
            public int Road = -1;
            public string Gate;
            public EnemyOrigin Origin;
            public float SpawnedAt;
            public float? ArrivedAt;
        }

        private readonly Action<string> _write;
        private readonly Dictionary<Enemy, Tank> _tanks = new Dictionary<Enemy, Tank>();
        private int _sent;

        public TankLog(Action<string> write) => _write = write;

        public void Spawned(Enemy enemy, float now)
        {
            if (enemy.Definition.IsBoss || enemy.Layer == TargetLayers.Air || !GateTimingLog.IsTank(enemy.Definition))
            {
                return;
            }

            // Numbered in the order they come in, so the same game gives the same numbers.
            _sent++;
            _tanks[enemy] = new Tank
            {
                Id = _sent,
                Kind = enemy.Definition.name,
                Wave = enemy.SentByWave,
                Origin = enemy.Origin,
                SpawnedAt = now,
            };
        }

        /// <param name="gate">The gate's cell as JSON; null when the road had none standing at the wave's start.</param>
        public void CameIn(Enemy enemy, int road, string gate)
        {
            if (enemy != null && _tanks.TryGetValue(enemy, out Tank tank))
            {
                tank.Road = road;
                tank.Gate = gate;
            }
        }

        public void Arrived(Enemy enemy, float now)
        {
            if (_tanks.TryGetValue(enemy, out Tank tank) && !tank.ArrivedAt.HasValue)
            {
                tank.ArrivedAt = now;
            }
        }

        /// <param name="end">"killed", "base" (it got through) or "gone" (taken off the field).</param>
        public void Gone(Enemy enemy, float share, float now, string end)
        {
            if (_tanks.TryGetValue(enemy, out Tank tank))
            {
                _tanks.Remove(enemy);
                Write(tank, JsonLine.Number(now), JsonLine.Number(share, 3), end);
            }
        }

        /// <summary>The level is over: every tank still on the field is written with no end of its own.</summary>
        public void Finish()
        {
            foreach (Tank tank in _tanks.Values)
            {
                Write(tank, "null", "null", "alive");
            }

            _tanks.Clear();
        }

        private void Write(Tank tank, string endedAt, string share, string end) => _write(new JsonLine()
            .Add("type", "tank")
            .Add("id", tank.Id)
            .Add("kind", tank.Kind)
            .Add("wave", tank.Wave)
            .Raw("road", tank.Road >= 0 ? tank.Road.ToString(CultureInfo.InvariantCulture) : "null")
            .Add("origin", tank.Origin.ToString())
            .Raw("gate", tank.Gate ?? "null")
            .Add("t_spawn", tank.SpawnedAt)
            .Raw("t_gate", tank.ArrivedAt.HasValue ? JsonLine.Number(tank.ArrivedAt.Value) : "null")
            .Raw("t_end", endedAt)
            .Raw("end_share", share)
            .Add("end", end)
            .ToString());
    }
}
