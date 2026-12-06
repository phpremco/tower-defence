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
        [Tooltip("Share of the bar it came up with that, once lost in the raid, makes it dive away. Nothing else ends a raid.")]
        [SerializeField] [Range(0.01f, 1f)] private float _barShare = 0.2f;
        [Tooltip("Seconds between the boss alarm at the start of the raid wave and the moment the ground starts to crack.")]
        [SerializeField] [Min(0f)] private float _alarmSeconds = 4f;

        public float AlarmSeconds => _alarmSeconds;
        public float BarShare => _barShare;

        /// <summary>Null when the numbers make sense, otherwise what is wrong (BossDefinition's validation asks).</summary>
        public string Problem()
        {
            if (_barShare <= 0f || _barShare > 1f)
            {
                return "its raid ends at a share of its bar outside 0 to 1.";
            }

            return null;
        }
    }
}
