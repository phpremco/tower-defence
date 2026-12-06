using UnityEngine;

namespace Game.Levels
{
    /// <summary>A burrowing boss is about to break out of the ground: where, and in how many seconds.</summary>
    public readonly struct SurfaceWarning
    {
        public SurfaceWarning(Vector3 point, float seconds)
        {
            Point = point;
            Seconds = seconds;
        }

        public Vector3 Point { get; }

        public float Seconds { get; }
    }
}
