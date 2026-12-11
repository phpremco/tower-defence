using System;
using System.Collections.Generic;

namespace Game.PathObjects
{
    /// <summary>
    /// The supply of the path objects that have one (C2-F4, the Decoy Beacon): how many of a kind stand in the level
    /// and how long until the next may be placed, by the numbers on the definition. A definition without a limit and
    /// without a cooldown is always in stock. Plain class: the level ticks it with game time, the placement asks it,
    /// the HUD reads it.
    /// </summary>
    public sealed class PathObjectStock
    {
        private readonly Dictionary<PathObjectDefinition, int> _standing = new Dictionary<PathObjectDefinition, int>();
        private readonly Dictionary<PathObjectDefinition, float> _cooling = new Dictionary<PathObjectDefinition, float>();
        private readonly List<PathObjectDefinition> _keys = new List<PathObjectDefinition>();

        /// <summary>How many of it stand now.</summary>
        public int Standing(PathObjectDefinition definition) => _standing.TryGetValue(definition, out int count) ? count : 0;

        /// <summary>Seconds until the next one may be placed; zero when none are owed.</summary>
        public float CooldownLeft(PathObjectDefinition definition) => _cooling.TryGetValue(definition, out float left) ? left : 0f;

        /// <summary>True when its limit has room.</summary>
        public bool HasRoom(PathObjectDefinition definition) => definition.MaxActive <= 0 || Standing(definition) < definition.MaxActive;

        /// <summary>True when one more may be placed now.</summary>
        public bool CanPlace(PathObjectDefinition definition) => HasRoom(definition) && CooldownLeft(definition) <= 0f;

        /// <summary>One was placed: it stands, and its cooldown starts.</summary>
        public void Placed(PathObjectDefinition definition)
        {
            _standing[definition] = Standing(definition) + 1;
            if (definition.Cooldown > 0f)
            {
                if (!_cooling.ContainsKey(definition))
                {
                    _keys.Add(definition);
                }

                _cooling[definition] = definition.Cooldown;
            }
        }

        /// <summary>One is used up, eaten or timed out.</summary>
        public void Finished(PathObjectDefinition definition)
        {
            int standing = Standing(definition);
            if (standing > 0)
            {
                _standing[definition] = standing - 1;
            }
        }

        /// <summary>
        /// Runs the cooldowns on by game time. Returns true when one of them reads differently in whole seconds (or has
        /// ended), so whoever shows them redraws once a second and not every frame.
        /// </summary>
        public bool Tick(float deltaTime)
        {
            bool reads = false;
            for (int i = 0; i < _keys.Count; i++)
            {
                float left = _cooling[_keys[i]];
                if (left > 0f)
                {
                    float now = left > deltaTime ? left - deltaTime : 0f;
                    _cooling[_keys[i]] = now;
                    reads |= Math.Ceiling(now) < Math.Ceiling(left);
                }
            }

            return reads;
        }
    }
}
