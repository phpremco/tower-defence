using System;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// The numbers of a boss's raid (rulings 196, 205): on a level that names a raid wave, the level's last boss breaks
    /// out once before its fight and goes for the gates and the base as in its fight, until it has lost its share of
    /// the bar it came up with: only then does it dive away. The health it lost stays lost for its fight.
    /// </summary>
    [Serializable]
    public sealed class BossRaidPower
    {
        /// <summary>The share a raid ends at unless a boss's data says otherwise (ruling 211: 0.2 kept it on the field too long).</summary>
        public const float DefaultBarShare = 0.15f;

        [Tooltip("Share of the bar it came up with that, once lost in the raid, makes it dive away. Nothing else ends a raid.")]
        [SerializeField] [Range(0.01f, 1f)] private float _barShare = DefaultBarShare;
        [Tooltip("Round C2-F9: its own share on a difficulty, in place of the one above (none listed: that one everywhere). Lets one difficulty's margin be kinder without touching the others.")]
        [SerializeField] private DifficultyShare[] _barShareOn = new DifficultyShare[0];
        [Tooltip("Seconds between the boss alarm at the start of the raid wave and the moment the ground starts to crack.")]
        [SerializeField] [Min(0f)] private float _alarmSeconds = 4f;

        public float AlarmSeconds => _alarmSeconds;
        public float BarShare => _barShare;

        /// <summary>The share that ends its raid on this difficulty (the profile's asset name): its own when listed, else <see cref="BarShare"/>.</summary>
        public float BarShareOn(string difficulty)
        {
            if (_barShareOn != null)
            {
                foreach (DifficultyShare entry in _barShareOn)
                {
                    if (entry.Difficulty == difficulty)
                    {
                        return entry.Share;
                    }
                }
            }

            return _barShare;
        }

        /// <summary>Null when the numbers make sense, otherwise what is wrong (BossDefinition's validation asks).</summary>
        public string Problem()
        {
            if (_barShare <= 0f || _barShare > 1f)
            {
                return "its raid ends at a share of its bar outside 0 to 1.";
            }

            if (_barShareOn != null)
            {
                foreach (DifficultyShare entry in _barShareOn)
                {
                    if (string.IsNullOrEmpty(entry.Difficulty) || entry.Share <= 0f || entry.Share > 1f)
                    {
                        return "its raid names a difficulty share without a difficulty or outside 0 to 1.";
                    }
                }
            }

            return null;
        }
    }
}
