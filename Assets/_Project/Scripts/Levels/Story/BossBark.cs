using System;
using Game.Core;
using UnityEngine;
using UnityEngine.Serialization;

namespace Game.Levels
{
    /// <summary>One line the hero calls out when a boss shows one of its signature moments.</summary>
    [Serializable]
    public struct BossBark
    {
        public BossMoment Moment;

        [FormerlySerializedAs("Line")] [TextArea(1, 2)] [SerializeField] private string _line;

        [Tooltip("How often the line is said in one fight at the most; 0 for every time the moment shows.")]
        [SerializeField] [Min(0)] private int _maxPerFight;

        public BossBark(BossMoment moment, string line, int maxPerFight = 0)
        {
            Moment = moment;
            _line = line;
            _maxPerFight = maxPerFight;
        }

        /// <summary>How often the line is said in one fight at the most; 0 for no limit.</summary>
        public int MaxPerFight => _maxPerFight;

        /// <summary>The stored value: a localisation key once the tables are written (Docs/LOCALISATION.md).</summary>
        public string Key => _line;

        public string Line => Loc.Get(_line);
    }
}
