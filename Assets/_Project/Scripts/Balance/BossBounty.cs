using System;

namespace Game.Balance
{
    /// <summary>
    /// What a boss pays when it is killed, by the wave that sent it (S5 M8d, Remco): the coins of a level's last boss came
    /// after the last chance to spend them, so it pays <see cref="BalanceRules.FinalBossBountyShare"/> of its bounty. The
    /// same boss in an earlier wave pays in full, and so does everything else. One rule for the game, the ledger and the
    /// affordability table.
    /// </summary>
    public static class BossBounty
    {
        /// <summary>The share of its bounty a boss sent by this wave (1 is the first) pays.</summary>
        public static float ShareFor(int wave, int waveCount, BalanceRules rules) =>
            wave > 0 && wave == waveCount ? rules.FinalBossBountyShare : 1f;

        /// <summary>The coins one creature sent by this wave pays, before the difficulty's income: rounded as the game rounds it.</summary>
        public static int Of(int reward, bool isBoss, int wave, int waveCount, BalanceRules rules) =>
            isBoss ? (int)Math.Round(reward * ShareFor(wave, waveCount, rules)) : reward;
    }
}
