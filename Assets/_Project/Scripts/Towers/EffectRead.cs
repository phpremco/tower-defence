using Game.Core;
using UnityEngine;

namespace Game.Towers
{
    /// <summary>
    /// What a merged gun's shot does beside its damage, in the words the tower menu, the upgrade preview and the Codex show
    /// (C3-F3). Read from the tower's data (<see cref="TowerDefinition.EffectAt"/>), the twin of <see cref="BlastRead"/>.
    /// </summary>
    public static class EffectRead
    {
        /// <summary>"Jumps on to 3 more creatures" or "x2 on chilled creatures" at a level; empty for every other gun.</summary>
        public static string Label(TowerDefinition tower, int levelIndex)
        {
            if (tower == null || levelIndex < 0 || levelIndex > tower.MaxLevelIndex)
            {
                return string.Empty;
            }

            Combat.ShotEffect effect = tower.EffectAt(levelIndex);
            if (effect.Jumps > 0)
            {
                return Loc.Format("tower.effect.jumps", effect.Jumps);
            }

            return effect.ChilledFactor > 1f ? Loc.Format("tower.effect.chilled", effect.ChilledFactor.ToString("0.#")) : string.Empty;
        }

        /// <summary>"jumps on to 3 > 4" when the step to the next level adds a jump; empty when it does not.</summary>
        public static string Step(TowerDefinition tower, int levelIndex)
        {
            if (tower == null || levelIndex < 0 || levelIndex >= tower.MaxLevelIndex)
            {
                return string.Empty;
            }

            int now = tower.EffectAt(levelIndex).Jumps;
            int next = tower.EffectAt(levelIndex + 1).Jumps;
            return next > now ? Loc.Format("tower.step.jumps", now, next) : string.Empty;
        }
    }
}
