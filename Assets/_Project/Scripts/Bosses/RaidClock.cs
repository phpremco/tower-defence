using UnityEngine;

namespace Game.Bosses
{
    /// <summary>
    /// When a raiding boss dives away (rulings 196, 205): once it has lost a share of the bar it came up with, and not
    /// before, however long that takes. Its seconds up are only counted, for whoever wants to know how long a raid lasted.
    /// </summary>
    public sealed class RaidClock
    {
        // Shares of a bar are single-precision: a bar that stands exactly at "its share gone" must not read as a hair short of it.
        private const float ShareRounding = 1e-5f;

        private readonly float _barShare;
        private readonly float _startBar;

        /// <param name="barShare">The share of the bar it came up with that ends the raid once it is lost.</param>
        /// <param name="startBar">The share of its full bar it came up with.</param>
        public RaidClock(float barShare, float startBar)
        {
            _barShare = barShare;
            _startBar = startBar;
        }

        /// <summary>Seconds up on the field so far.</summary>
        public float Up { get; private set; }

        public void Tick(float deltaTime) => Up += deltaTime;

        /// <summary>The share of its full bar it has lost in this raid.</summary>
        public float Lost(float bar) => _startBar > bar ? _startBar - bar : 0f;

        /// <summary>
        /// Round C2-F9: how far the player is towards driving it off, 0 when it came up and 1 once its share is gone, so the
        /// boss bar can show the way there and the leave is never a surprise at the last hit points.
        /// </summary>
        public float Progress(float bar)
        {
            float needed = _barShare * _startBar;
            return needed > 0f ? Mathf.Clamp01(Lost(bar) / needed) : 1f;
        }

        /// <summary>True when the raid is over: its share of the bar it came up with is gone.</summary>
        public bool IsOver(float bar) => Lost(bar) >= _barShare * _startBar - ShareRounding;
    }
}
