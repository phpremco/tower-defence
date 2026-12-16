namespace Game.Balance
{
    /// <summary>
    /// What clear ice (C3-F7, the Glazeback; the game's side is <c>Game.Combat.SealSpec</c>) costs a defence: every hit at a
    /// share, so the creature counts as that much more health, as a hidden one does (<see cref="HiddenRule"/>). Where the
    /// level sells both halves of Thermal Shock (a cold gun and something that burns) the ice is gone for part of the fight.
    /// One for every creature without ice.
    /// </summary>
    public static class SealRule
    {
        public static float HealthFactor(EnemyStats enemy, LevelInput level, BalanceRules rules)
        {
            if (!enemy.IsSealed)
            {
                return 1f;
            }

            float held = CanBreak(level) ? rules.SealTakenShare : 1f;
            return 1f + (1f / enemy.SealShare - 1f) * held;
        }

        /// <summary>True when the level sells a gun that chills and a road object that burns.</summary>
        public static bool CanBreak(LevelInput level) => level.Towers.Exists(t => t.Chills) && level.Gadgets.Exists(g => g.Burns);
    }
}
