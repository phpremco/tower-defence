using System;

namespace Game.Balance
{
    /// <summary>
    /// What a merged gun's own effect is worth on paper (C3-F10): the shot that jumps on and the slug that strikes a chilled
    /// creature harder. Factors on the gun's damage, one for every gun without such an effect, so no number made before the
    /// combinations moves. The game's side is <c>Game.Combat.ShotEffect</c>.
    /// </summary>
    public static class ShotEffectRule
    {
        /// <summary>Damage of a shot with its jumps over the damage of the hit alone: every jump finds a neighbour within its radius with the stream's density.</summary>
        /// <param name="perUnit">Creatures per unit of road (<see cref="WaveLoad.GroundDensity"/>); infinite for a queue.</param>
        /// <param name="count">Creatures of the wave: a shot strikes each once.</param>
        public static float Chain(TowerStats tower, int towerLevel, float perUnit, float count)
        {
            int jumps = towerLevel >= 0 && towerLevel < tower.Levels.Length ? tower.Levels[towerLevel].Jumps : 0;
            jumps = Math.Min(jumps, Math.Max(0, (int)count - 1));
            if (jumps <= 0 || tower.JumpRadius <= 0f || tower.JumpShare <= 0f)
            {
                return 1f;
            }

            float next = Math.Min(1f, 2f * tower.JumpRadius * perUnit) * tower.JumpShare;
            float sum = 1f;
            float part = 1f;
            for (int jump = 0; jump < jumps; jump++)
            {
                part *= next;
                sum += part;
            }

            return sum;
        }

        /// <summary>
        /// Damage a second against a body over the plain hits: the first slug chills it, every later one counts
        /// <see cref="TowerStats.ChilledFactor"/> times while the chill outlasts the gun's interval. A body that falls to
        /// one hit gains nothing. The chill of other guns is left out, so the paper reads the combination on the safe side.
        /// </summary>
        /// <param name="interval">Seconds between two shots, with the permanent upgrades.</param>
        /// <param name="hit">What one plain hit takes off the body (the share its armour lets land).</param>
        public static float Break(TowerStats tower, float interval, float hit, float body)
        {
            if (tower.ChilledFactor <= 1f || tower.ChillSeconds <= interval || hit <= 0f || body <= hit)
            {
                return 1f;
            }

            float hits = body / hit;
            return hits / (1f + (hits - 1f) / tower.ChilledFactor);
        }
    }
}
