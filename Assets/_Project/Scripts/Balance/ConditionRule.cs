using System;

namespace Game.Balance
{
    /// <summary>
    /// The arithmetic of condition damage and regrowth (S5 3.3 and 3.4), in one pure place with three callers: the game
    /// (<c>Game.Combat.Afflictions</c>), the ledger and the stream duel. A condition is a film that eats a share of a
    /// creature's maximum body every second, never more than a ceiling, so it is nothing on a swarm creature, the answer
    /// to a big soft body and no way to melt a boss. Regrowth gives a share of the maximum body back every second once a
    /// creature has been left alone; a heal factor of zero (the film's heal block) switches it off.
    /// </summary>
    public static class ConditionRule
    {
        /// <summary>
        /// The factor on a film's rate for a permanent damage multiplier (S5 M4b): the film takes
        /// <see cref="BalanceRules.FilmUpgradeShare"/> of the bonus, as the game does (Condition.UpgradeFactor).
        /// </summary>
        public static float UpgradeFactor(float multiplier, float bonusShare) => 1f + bonusShare * (multiplier - 1f);

        /// <summary>Damage a second of a film on a body: the share of its maximum, at most the ceiling (zero or less: no ceiling).</summary>
        /// <param name="share">Share of the maximum body per second (0.04 is four percent).</param>
        /// <param name="cap">The most damage a second the film does, whatever the body.</param>
        public static float Dps(float share, float cap, float maxBody)
        {
            if (share <= 0f || maxBody <= 0f)
            {
                return 0f;
            }

            float dps = share * maxBody;
            return cap > 0f && dps > cap ? cap : dps;
        }

        /// <summary>
        /// Damage a second of a film on a boss (round PT2): the film's own, ceiling and all, times the one factor for every
        /// boss (CombatRules.BossFilmDamageFactor), so a film gun is about another gun of its price on it and no more.
        /// </summary>
        public static float BossDps(float share, float cap, float maxBody, float bossFactor) => Dps(share, cap, maxBody) * bossFactor;

        /// <summary>The damage of one pulse of the film: its damage a second over the pulse's length.</summary>
        /// <param name="factor">What the film's damage is worth on this body: one, or the boss factor on a boss.</param>
        public static float PulseDamage(float share, float cap, float maxBody, float pulseSeconds, float factor = 1f) =>
            Dps(share, cap, maxBody) * factor * Math.Max(0f, pulseSeconds);

        /// <summary>
        /// Pulses a film of this length lands: the game counts a condition in whole pulses, never in seconds, so the
        /// same film does the same damage whatever the frame length (a film of 6 s in pulses of 0.5 s is twelve).
        /// </summary>
        public static int Pulses(float seconds, float pulseSeconds) =>
            seconds > 0f && pulseSeconds > 0f ? Math.Max(1, (int)Math.Round(seconds / pulseSeconds)) : 0;

        /// <summary>Everything one film does to a body that outlives it.</summary>
        public static float TotalDamage(float share, float cap, float maxBody, float seconds, float pulseSeconds) =>
            PulseDamage(share, cap, maxBody, pulseSeconds) * Pulses(seconds, pulseSeconds);

        /// <summary>
        /// True when a new film takes over from the one a body already wears: the stronger on this body wins, and of two
        /// equals the newer (its tower gets the kill). Films never stack.
        /// </summary>
        public static bool Replaces(float newShare, float newCap, float oldShare, float oldCap, float maxBody) =>
            Dps(newShare, newCap, maxBody) >= Dps(oldShare, oldCap, maxBody);

        /// <summary>
        /// Bodies of a stream that wear one gun's film at a time, for the ledger: every creature that walks through its
        /// reach is marked once (the gun aims at what wears none) and keeps the film for its seconds after it has left,
        /// so the film lies on the road in reach and on the stretch walked in those seconds; the gun can keep no more
        /// films alive than it fires shots in one film's length. At least one body while there is a stream at all.
        /// </summary>
        /// <param name="perCell">Creatures per cell of road (WaveLoad.GroundDensity).</param>
        /// <param name="cellsInReach">Cells of the route the gun reaches (SpotCover.GroundPass).</param>
        public static float BodiesUnderFilm(float filmSeconds, float shotInterval, float perCell, float cellsInReach, float speed)
        {
            if (filmSeconds <= 0f || shotInterval <= 0f)
            {
                return 0f;
            }

            float onTheRoad = Math.Max(0f, perCell) * (Math.Max(0f, cellsInReach) + Math.Max(0f, speed) * filmSeconds);
            return Math.Min(filmSeconds / shotInterval, Math.Max(1f, onTheRoad));
        }

        /// <summary>
        /// Bodies one shot of a film gun wets: one, or for a shell that bursts (C3-B1, the Corrosive Blast) the creatures
        /// of the stream that stand inside its blast, at most as many as the blast hurts.
        /// </summary>
        /// <param name="splash">The blast's radius in cells; zero for a gun without one.</param>
        /// <param name="perCell">Creatures per cell of road; a queue has no end of them.</param>
        /// <param name="splashCap">The most creatures one blast of the gun hurts (Ledger.SplashCap).</param>
        public static float BodiesPerShot(float splash, float perCell, float splashCap) =>
            splash <= 0f ? 1f : Math.Max(1f, Math.Min(splashCap, perCell * 2f * splash));

        /// <summary>Body a regrower knits back a second while it is left alone; nothing under a heal block.</summary>
        /// <param name="regrowShare">Share of the maximum body per second (EnemyDefinition's regrowth).</param>
        /// <param name="healFactor">What healing is worth on it now: one, or the film's heal factor while conditioned.</param>
        public static float RegrowPerSecond(float regrowShare, float maxBody, float healFactor) =>
            regrowShare > 0f && maxBody > 0f && healFactor > 0f ? regrowShare * maxBody * healFactor : 0f;

        /// <summary>
        /// Body a wounded regrower has back after this many seconds out of every gun's reach: nothing during the delay,
        /// then its rate, and never more than it had lost.
        /// </summary>
        public static float Regrown(float regrowShare, float delay, float maxBody, float missing, float secondsUnheld, float healFactor)
        {
            float seconds = secondsUnheld - Math.Max(0f, delay);
            if (seconds <= 0f || missing <= 0f)
            {
                return 0f;
            }

            return Math.Min(missing, RegrowPerSecond(regrowShare, maxBody, healFactor) * seconds);
        }

        /// <summary>
        /// The ledger's reading of a regrower: the body the defence must deal in all, as a factor on its own body. It
        /// grows with the seconds of its walk no gun holds it and with the share of the defence that does not block
        /// healing; a creature cannot regrow more than a whole body per stretch, so the growth of one stretch is capped
        /// at one. <paramref name="uncounteredShare"/> is <c>BalanceRules.RegrowSpreadShare</c> times the share of the
        /// defence without the Corrosion role; zero when every zone has its sprayer.
        /// </summary>
        public static float BodyFactor(float regrowShare, float delay, float secondsUnheld, float uncounteredShare)
        {
            float seconds = secondsUnheld - Math.Max(0f, delay);
            if (regrowShare <= 0f || seconds <= 0f || uncounteredShare <= 0f)
            {
                return 1f;
            }

            return 1f + Math.Min(1f, regrowShare * seconds) * Math.Min(1f, uncounteredShare);
        }
    }
}
