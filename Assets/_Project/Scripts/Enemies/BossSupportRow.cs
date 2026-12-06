using System;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>The support a boss gets on one difficulty: when its packs come and what they are, sent in turn.</summary>
    [Serializable]
    public sealed class BossSupportRow
    {
        [Tooltip("The difficulty profile's asset name.")]
        [SerializeField] private string _difficulty = string.Empty;
        [Tooltip("Seconds after the boss first stands on its road before the first pack comes.")]
        [SerializeField] [Min(0f)] private float _firstDelay = 25f;
        [Tooltip("Seconds between packs.")]
        [SerializeField] [Min(1f)] private float _interval = 30f;
        [Tooltip("No new pack comes while this many support creatures still live.")]
        [SerializeField] [Min(1)] private int _maxAlive = 10;
        [Tooltip("The packs, sent one after the other and then from the first again.")]
        [SerializeField] private BossSupportPack[] _packs = new BossSupportPack[0];

        public string Difficulty => _difficulty;
        public float FirstDelay => _firstDelay;
        public float Interval => _interval;
        public int MaxAlive => _maxAlive;
        public BossSupportPack[] Packs => _packs ?? new BossSupportPack[0];
    }
}
