using System;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// A span that carries a road over a ravine (S5 M6, Kestrel Drop), view only: the stretch of the road from
    /// <see cref="From"/> to <see cref="To"/> and the pieces of the level's environment set it wears while it stands,
    /// while its road is about to close, and once the road has closed. <see cref="RouteSpanView"/> lays it; the game
    /// reads nothing of it (the road's <see cref="RouteWindow"/> is what closes the road).
    /// </summary>
    [Serializable]
    public sealed class RoadSpan
    {
        [Tooltip("Index into the level's paths of the road the span carries.")]
        [Min(0)] public int PathIndex;
        [Tooltip("The first and the last road cell over the ravine, on the road's centre line.")]
        public Vector2Int From;
        public Vector2Int To;
        [Tooltip("Mesh names among the environment set's landmarks: standing, warned (its road closes soon), fallen.")]
        public string Intact = string.Empty;
        public string Warned = string.Empty;
        public string Fallen = string.Empty;
        [Tooltip("The game is held and the camera shows it when it falls (FocusDirector).")]
        public bool Focus;
    }
}
