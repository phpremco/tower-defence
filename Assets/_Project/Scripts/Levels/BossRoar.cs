using Game.Core;
using Game.Enemies;
using UnityEngine;

namespace Game.Levels
{
    /// <summary>A boss has just begun to roar (ruling 197): whose roar it is and where, for whoever makes it heard.</summary>
    public readonly struct BossRoar
    {
        public BossRoar(EnemyDefinition boss, Vector3 position)
        {
            Boss = boss;
            Position = position;
        }

        public EnemyDefinition Boss { get; }
        public Vector3 Position { get; }

        /// <summary>Its recorded roars, or null when its voice has none: such a boss roars in silence.</summary>
        public SoundSet Roars => Boss != null && Boss.Voice != null && !Boss.Voice.Roars.IsEmpty ? Boss.Voice.Roars : null;
    }
}
