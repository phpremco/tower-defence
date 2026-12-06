using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Game.Enemies;
using Game.Hero;
using UnityEngine;

namespace Game.Editor.PlayLog
{
    /// <summary>
    /// How the hero fared in each wave, for the play log (S5 M8g): the health shares, when it fell and got up, and what
    /// hurt it. It only reads. A creature's blow lands first and is told right after, in the same step, so what the hero
    /// lost just before is that creature's. A blow lands on the hero itself, who bars the road on foot
    /// (<see cref="Game.Levels.HeroTarget"/>), or on the structure it guards, which passes on the hero's share; both
    /// count. A hit nobody tells about (slime, a boss's laser, bolts or slam) is "other".
    /// </summary>
    public sealed class HeroHealthLog
    {
        private const string Other = "other";
        private const float SamePlace = 0.01f;

        // Hears one creature's blows: the event doesn't say whose they are.
        private sealed class Biter
        {
            public HeroHealthLog Log;
            public Enemy Enemy;

            public void OnAttacked(Vector3 at) => Log.Bitten(Enemy, at);
        }

        private readonly Func<float> _clock;
        private readonly Action _failed;
        private readonly Dictionary<Enemy, Biter> _biters = new Dictionary<Enemy, Biter>();
        private readonly SortedDictionary<string, float> _hurt = new SortedDictionary<string, float>(StringComparer.Ordinal);
        private readonly StringBuilder _falls = new StringBuilder();
        private Commander _hero;
        private float _health;
        private float _start;
        private float _low;
        private float _downSeconds;
        private float _downSince = -1f;
        private float _pending;
        private float _pendingAt;

        /// <param name="failed">Called when something goes wrong here: the game must never notice.</param>
        public HeroHealthLog(Func<float> clock, Action failed)
        {
            _clock = clock;
            _failed = failed;
        }

        public void Hear(Commander hero)
        {
            _hero = hero;
            _health = hero.Health.Current;
            _start = _low = hero.Health.Fraction;
            hero.Health.Changed += OnHealth;
            hero.Downed += OnDowned;
            hero.Revived += OnRevived;
        }

        /// <summary>Listens to a creature's blows, once however often it comes by.</summary>
        public void Hear(Enemy enemy)
        {
            if (!_biters.ContainsKey(enemy))
            {
                var biter = new Biter { Log = this, Enemy = enemy };
                _biters.Add(enemy, biter);
                enemy.Attacked += biter.OnAttacked;
            }
        }

        public void Release()
        {
            if (_hero != null && _hero.Health != null)
            {
                _hero.Health.Changed -= OnHealth;
                _hero.Downed -= OnDowned;
                _hero.Revived -= OnRevived;
            }

            foreach (KeyValuePair<Enemy, Biter> pair in _biters)
            {
                if (pair.Key != null)
                {
                    pair.Key.Attacked -= pair.Value.OnAttacked;
                }
            }

            _biters.Clear();
        }

        /// <summary>The wave that ends now as a JSON object ("null" without a hero); the next one starts counting.</summary>
        public string Take()
        {
            if (ReferenceEquals(_hero, null))
            {
                return "null";
            }

            float now = _clock();
            Claim(Other);
            if (_downSince >= 0f)
            {
                _downSeconds += now - _downSince;
                _downSince = now;
            }

            var hurt = new JsonLine();
            foreach (KeyValuePair<string, float> by in _hurt)
            {
                hurt.Add(by.Key, by.Value, 1);
            }

            float end = _hero.Health.Fraction;
            string line = new JsonLine()
                .Add("max", _hero.Health.Max, 1)
                .Add("start", _start, 3)
                .Add("end", end, 3)
                .Add("low", _low, 3)
                .Add("down_seconds", _downSeconds, 1)
                .Raw("falls", "[" + _falls + "]")
                .Raw("hurt", hurt.ToString())
                .ToString();
            _start = _low = end;
            _downSeconds = 0f;
            _falls.Clear();
            _hurt.Clear();
            return line;
        }

        // It also mends a little every frame, so nothing here may allocate.
        private void OnHealth(float share)
        {
            try
            {
                float health = _hero.Health.Current;
                float lost = _health - health;
                _health = health;
                _low = Mathf.Min(_low, _hero.Health.Fraction);
                if (lost > 0f)
                {
                    // Nobody told about the hit before this one.
                    Claim(Other);
                    _pending = lost;
                    _pendingAt = _clock();
                }
            }
            catch (Exception)
            {
                _failed();
            }
        }

        private void Bitten(Enemy enemy, Vector3 at)
        {
            try
            {
                if (_pending > 0f && _pendingAt == _clock() && (IsThere(at, _hero.transform.position) || IsThere(at, _hero.GuardedPosition)))
                {
                    Claim(enemy.Definition.name);
                }
            }
            catch (Exception)
            {
                _failed();
            }
        }

        private static bool IsThere(Vector3 at, Vector3 place) => (at - place).sqrMagnitude < SamePlace;

        private void Claim(string by)
        {
            if (_pending > 0f)
            {
                _hurt.TryGetValue(by, out float before);
                _hurt[by] = before + _pending;
                _pending = 0f;
            }
        }

        private void OnDowned()
        {
            try
            {
                _downSince = _clock();
                Tell("down");
            }
            catch (Exception)
            {
                _failed();
            }
        }

        private void OnRevived()
        {
            try
            {
                float now = _clock();
                _downSeconds += _downSince >= 0f ? now - _downSince : 0f;
                _downSince = -1f;
                Tell("up");
            }
            catch (Exception)
            {
                _failed();
            }
        }

        // [t, post, "down" or "up"]
        private void Tell(string what) =>
            _falls.Append(_falls.Length > 0 ? "," : string.Empty).Append('[').Append(JsonLine.Number(_clock()))
                .Append(',').Append(_hero.PostIndex.ToString(CultureInfo.InvariantCulture)).Append(',').Append(JsonLine.Quoted(what)).Append(']');
    }
}
