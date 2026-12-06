using System;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>The pace of one kind of boss scene, in seconds at the spot (the camera's glides come on top).</summary>
    [Serializable]
    public sealed class BossSceneLength
    {
        [Tooltip("The ground heaves this long with the camera already there.")]
        [SerializeField] [Min(0f)] private float _heaveSeconds;
        [Tooltip("Clip seconds of the rise per second of the scene.")]
        [SerializeField] [Min(0.1f)] private float _riseRate = 1f;
        [Tooltip("It stays reared up this long.")]
        [SerializeField] [Min(0f)] private float _standSeconds;

        // For Unity's serializer.
        public BossSceneLength() : this(0f, 1f, 0f)
        {
        }

        public BossSceneLength(float heaveSeconds, float riseRate, float standSeconds)
        {
            _heaveSeconds = heaveSeconds;
            _riseRate = riseRate;
            _standSeconds = standSeconds;
        }

        public float HeaveSeconds => _heaveSeconds;
        public float RiseRate => _riseRate;
        public float StandSeconds => _standSeconds;

        /// <summary>Seconds at the spot until it is reared up.</summary>
        public float RiseSeconds(float showTo) => _heaveSeconds + showTo / _riseRate;

        /// <summary>Seconds at the spot for a rise shown up to this clip time.</summary>
        public float SecondsFor(float showTo) => RiseSeconds(showTo) + _standSeconds;
    }
}
