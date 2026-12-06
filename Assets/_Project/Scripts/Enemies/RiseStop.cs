using System;
using Game.Core;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>How much of one rise clip a boss scene may show: up to just before the body travels or attacks.</summary>
    [Serializable]
    public struct RiseStop
    {
        public ModelClipRole Clip;
        [Tooltip("Clip seconds. Before the clip's main moment (the throw, the landing) and before the body leaves its hole.")]
        [Min(0f)] public float ShowTo;
    }
}
