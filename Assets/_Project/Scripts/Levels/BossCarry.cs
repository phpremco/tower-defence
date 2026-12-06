using System.Collections.Generic;
using Game.Enemies;

namespace Game.Levels
{
    /// <summary>
    /// What a boss took away from its raid (ruling 196): the body and the armour it left the field with, per boss, for
    /// as long as the level lasts. Its fight in the last wave starts with these and no more. Plain numbers: the
    /// difficulty and the bar's multiplier are the same in both appearances, so they carry to the unit.
    /// </summary>
    public sealed class BossCarry
    {
        private readonly Dictionary<EnemyDefinition, (float Body, float Armour)> _left = new Dictionary<EnemyDefinition, (float, float)>();

        /// <summary>A boss leaves the field alive with this much body and armour.</summary>
        public void Leave(EnemyDefinition boss, float body, float armour)
        {
            if (boss != null)
            {
                _left[boss] = (body < 0f ? 0f : body, armour < 0f ? 0f : armour);
            }
        }

        /// <summary>What this boss left with, when it was on the field before in this level.</summary>
        public bool TryGet(EnemyDefinition boss, out float body, out float armour)
        {
            body = armour = 0f;
            if (boss == null || !_left.TryGetValue(boss, out (float Body, float Armour) left))
            {
                return false;
            }

            body = left.Body;
            armour = left.Armour;
            return true;
        }
    }
}
