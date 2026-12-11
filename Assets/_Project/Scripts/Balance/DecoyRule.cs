using System;

namespace Game.Balance
{
    /// <summary>
    /// The price of a Decoy Beacon on paper (C2-F4): a stall. Walkers that reach it stop and bite it as they bite a
    /// gate, so it is a small gate the player sets down where the guns are: it holds the queue for as long as its health
    /// lasts under the queue's bite, at most its lifetime, and the guns that reach it get those seconds on the stream
    /// at the share a gate's queue counts for. Bosses and flyers pass it, so it adds nothing against them. That it
    /// also brings diggers up while they bite is left out: the model errs on the cheap side.
    /// </summary>
    public static class DecoyRule
    {
        /// <summary>
        /// Seconds a decoy holds the wave's walkers: its health over the bite of the queue (<see cref="WaveLoad.GateStrike"/>,
        /// what a trunk gate takes a second), at most its lifetime. Nothing bites: nothing is held.
        /// </summary>
        public static float HoldSeconds(GadgetStats decoy, WaveLoad load)
        {
            if (decoy.Health <= 0f || load.GateStrike <= 0f)
            {
                return 0f;
            }

            float eaten = decoy.Health / load.GateStrike;
            return decoy.Lifetime > 0f ? Math.Min(decoy.Lifetime, eaten) : eaten;
        }

        /// <summary>
        /// What the hold is worth to a gun that reaches the decoy, as a factor on its fire at the stream: the held
        /// seconds, at the rules' gate-window share, over the seconds the gun has on the wave anyway.
        /// </summary>
        public static float Gain(float holdSeconds, float gunSeconds, BalanceRules rules) =>
            holdSeconds > 0f && gunSeconds > 0f ? 1f + holdSeconds * rules.GateWindowShare / gunSeconds : 1f;
    }
}
