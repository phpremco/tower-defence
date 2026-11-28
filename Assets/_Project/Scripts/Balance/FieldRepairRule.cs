using System;

namespace Game.Balance
{
    /// <summary>
    /// The arithmetic of Field Repair in the plan model (S5 3.7): a burst against a wear spike, on a cooldown and paid
    /// per use, apart from the repair drone's busy share. The hero uses it only for damage that is there, as the game
    /// lets him (HeroAbilityEffects.CanApply), and only while the purse pays.
    /// </summary>
    public static class FieldRepairRule
    {
        /// <summary>Uses a wave has room for: one per cooldown.</summary>
        public static int Uses(float waveSeconds, float cooldown) =>
            cooldown > 0f && waveSeconds > 0f ? (int)Math.Floor(waveSeconds / cooldown) : 0;

        /// <summary>
        /// Uses the hero takes: as many as the missing health asks for (the last one may be partly wasted), no more
        /// than the wave has room for and the purse can pay.
        /// </summary>
        /// <param name="missing">Health the guarded gate lacks.</param>
        /// <param name="perUse">Health one use restores.</param>
        public static int UsesTaken(float missing, float perUse, int available, int money, int cost)
        {
            if (missing <= 0f || perUse <= 0f || available <= 0)
            {
                return 0;
            }

            int wanted = (int)Math.Ceiling(missing / perUse);
            int paid = cost > 0 ? Math.Max(0, money) / cost : wanted;
            return Math.Min(wanted, Math.Min(available, paid));
        }
    }
}
