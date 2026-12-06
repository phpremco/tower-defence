using System;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>One kind of creature in a support pack, and how many of it.</summary>
    [Serializable]
    public struct BossSupportMember
    {
        public EnemyDefinition Enemy;

        [Min(1)] public int Count;
    }
}
