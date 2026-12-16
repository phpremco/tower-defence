using System;
using Game.Balance;
using Game.Core;

namespace Game.Combat
{
    /// <summary>
    /// The reference fight of the role matrix as plain numbers (round 67; made a class of its own in the S5 follow-up so
    /// the film, the regrowth and the rollers can be held outside the editor as well): one source firing without a pause
    /// at a group of one kind of creature standing <c>spacing</c> cells apart, played on the game's own
    /// <see cref="Health"/> through <see cref="Hits.Deal"/>. A hit takes the lead creature, a blast the creatures
    /// nearest its burst point up to its cap, an unguided shell lands behind a group on the move. A source that lays a
    /// film (the Acid Sprayer) aims as the tower does, at the first creature that wears none, and the film then eats on
    /// between its shots; a kind that regrows knits back whenever the source leaves it alone for its delay.
    /// Editor/RoleMatrix reads the assets into these numbers; nothing here knows an asset.
    /// </summary>
    public static class RoleFight
    {
        /// <summary>Past this many shots a source is not clearing the group at all.</summary>
        public const int MaxShots = 50000;

        // The clock's step while a film or a regrowth runs between two shots. Both give the same at any step
        // (Afflictions counts a film in whole pulses and a regrowth from the end of its delay); a tenth of a second
        // only decides how finely the moment the last creature dies of a film is read.
        private const float TickSeconds = 0.1f;

        /// <summary>One damage source as the fight needs it.</summary>
        public struct Shooter
        {
            /// <summary>Damage of one hit before the creature's layer, family and armour are read (Hits.Deal reads them).</summary>
            public float Damage;
            public float Interval;
            public DamageProfile Profile;
            public float SplashRadius;

            /// <summary>Most creatures one blast hurts; zero for the whole radius.</summary>
            public int SplashTargets;

            /// <summary>Cells an unguided shell lands behind the creature it was fired at; zero for a guided shot or a group that stands.</summary>
            public float Lag;

            /// <summary>The film a hit leaves on what survives it; <see cref="Condition.None"/> for every source but the sprayer.</summary>
            public Condition Film;

            /// <summary>What a merged gun's shot does beside its damage; <see cref="ShotEffect.None"/> for every other source.</summary>
            public ShotEffect Effect;

            /// <summary>Seconds a cold hit holds what it struck; zero for a source that does not chill.</summary>
            public float ChillSeconds;
        }

        /// <summary>One creature of the group, and the two rules of the film it would wear.</summary>
        public struct Body
        {
            public float Health;
            public float Armour;
            public TargetLayers Layer;
            public CreatureFamily Family;
            public float RegrowShare;
            public float RegrowDelay;

            /// <summary>How its pack shelters it from blasts; default for a creature that never huddles.</summary>
            public HuddleSpec Huddle;

            /// <summary>Seconds between two pulses of a film (CombatRules.ConditionPulseSeconds); zero or less takes the rules' default.</summary>
            public float PulseSeconds;

            /// <summary>What healing is worth on it under a film (CombatRules.ConditionedHealFactor, or the creature's own).</summary>
            public float ConditionedHealFactor;

            /// <summary>What a film's damage is worth on it (CombatRules.BossFilmDamageFactor on a boss); zero or less is in full.</summary>
            public float FilmDamageFactor;
        }

        /// <summary>
        /// Seconds the source needs to kill a group of <paramref name="count"/> of these bodies standing
        /// <paramref name="spacing"/> cells apart, firing without a pause; infinity when it never does.
        /// </summary>
        public static float ClearSeconds(Shooter shooter, Body body, int count, float spacing)
        {
            RoleFighter[] group = Group(body, count);
            bool film = !shooter.Film.IsNone;
            // Without a film and without regrowth nothing happens between two shots: the fight is counted in shots, as it always was.
            bool clock = film || body.RegrowShare > 0f || shooter.ChillSeconds > 0f && shooter.Effect.ChilledFactor > 1f;
            for (int shot = 0; shot < MaxShots; shot++)
            {
                int lead = Lead(group);
                if (lead < 0)
                {
                    return shot * shooter.Interval;
                }

                // The sprayer's aim (Tower, TargetRegistry.FindBestUnconditioned): the foremost creature without a film, else the foremost.
                int aim = film ? Unconditioned(group, lead) : lead;
                if (shooter.SplashRadius <= 0f)
                {
                    Hit(group[aim], shooter);
                    Jump(group, spacing, aim, shooter);
                }
                else
                {
                    Blast(group, spacing, -aim * spacing - shooter.Lag, shooter, body.Huddle);
                }

                if (!clock)
                {
                    continue;
                }

                float cleared = Advance(group, shooter.Interval);
                if (cleared >= 0f)
                {
                    return shot * shooter.Interval + cleared;
                }
            }

            return float.PositiveInfinity;
        }

        /// <summary>
        /// Share of a group's bar (body plus armour) one use of a path object takes: a mine bursts under the first
        /// creature and reaches what stands within its radius; a roller touches every creature for as long as it needs
        /// to get past it. Both rollers of the game drive with the creatures towards the base, so on a group that moves
        /// that is the roller's width over the difference of the two speeds (<see cref="RollerRule.ContactSeconds"/>),
        /// and a roller that is no faster than the group never reaches it at all.
        /// </summary>
        /// <param name="damage">A mine's blast, or a roller's damage a second.</param>
        /// <param name="rollSpeed">A roller's speed along the road; zero for a mine.</param>
        /// <param name="creatureSpeed">The group's speed when it is on the move, zero for a queue at a gate.</param>
        public static float SingleUseShare(float damage, DamageProfile profile, float radius, float rollSpeed, float creatureSpeed, Body body, int count, float spacing)
        {
            RoleFighter[] group = Group(body, count);
            float perCreature = damage;
            if (rollSpeed > 0f)
            {
                // RollerRule.ContactSeconds, written out so a queue that stands reads to the last bit what it read
                // before the ruling: the damage a second over twice the radius at the speed the roller closes at.
                float closing = rollSpeed - creatureSpeed;
                perCreature = closing > 0f ? damage * 2f * radius / closing : 0f;
            }

            float total = 0f;
            float taken = 0f;
            for (int i = 0; i < group.Length; i++)
            {
                Health health = group[i].Health;
                total += health.Max + health.ArmorMax;
                if (perCreature > 0f && (rollSpeed > 0f || i * spacing <= radius))
                {
                    // What the hit took off the bar as the game counts it (armour chipped plus body hurt), as before.
                    taken += health.TakeDamage(perCreature * profile.Against(body.Layer, body.Family), Hits.ArmourFactorOf(profile));
                }
            }

            return total > 0f ? taken / total : 0f;
        }

        private static RoleFighter[] Group(Body body, int count)
        {
            float pulse = body.PulseSeconds > 0f ? body.PulseSeconds : CombatRules.DefaultConditionPulseSeconds;
            var group = new RoleFighter[Math.Max(1, count)];
            for (int i = 0; i < group.Length; i++)
            {
                group[i] = new RoleFighter(body.Health, body.Armour, body.Layer, body.Family, body.RegrowShare, body.RegrowDelay, pulse, body.ConditionedHealFactor, body.FilmDamageFactor);
            }

            return group;
        }

        private static int Lead(RoleFighter[] group)
        {
            for (int i = 0; i < group.Length; i++)
            {
                if (group[i].IsAlive)
                {
                    return i;
                }
            }

            return -1;
        }

        private static int Unconditioned(RoleFighter[] group, int lead)
        {
            for (int i = lead; i < group.Length; i++)
            {
                if (group[i].IsAlive && !group[i].IsConditioned)
                {
                    return i;
                }
            }

            return lead;
        }

        // One hit, and the film on what lived through it (Projectile lays it after the hit, on the survivors).
        private static void Hit(RoleFighter fighter, Shooter shooter, bool splash = false)
        {
            Hits.Deal(fighter, shooter.Damage * shooter.Effect.FactorOn(fighter), shooter.Profile, null, splash);
            if (shooter.ChillSeconds > 0f)
            {
                fighter.NoteChill(shooter.ChillSeconds);
            }

            if (!shooter.Film.IsNone)
            {
                fighter.ApplyCondition(shooter.Film, null);
            }
        }

        // The shot runs on from the creature it struck to the nearest living one beside it, each once (Projectile.Jump).
        private static void Jump(RoleFighter[] group, float spacing, int from, Shooter shooter)
        {
            float damage = shooter.Damage;
            int low = from;
            int high = from;
            int at = from;
            for (int jump = 0; jump < shooter.Effect.Jumps; jump++)
            {
                // The struck ones lie between low and high, so the nearest of the others is the first living one past either end.
                int up = high + 1;
                while (up < group.Length && !group[up].IsAlive)
                {
                    up++;
                }

                int down = low - 1;
                while (down >= 0 && !group[down].IsAlive)
                {
                    down--;
                }

                bool upIn = up < group.Length && (up - at) * spacing <= shooter.Effect.JumpRadius;
                bool downIn = down >= 0 && (at - down) * spacing <= shooter.Effect.JumpRadius;
                if (!upIn && !downIn)
                {
                    return;
                }

                at = upIn && (!downIn || up - at <= at - down) ? up : down;
                low = Math.Min(low, at);
                high = Math.Max(high, at);
                damage *= shooter.Effect.JumpShare;
                Hits.Deal(group[at], damage * shooter.Effect.FactorOn(group[at]), shooter.Profile, null, false);
            }
        }

        // Hurts the living creatures within the radius of the burst point, nearest first, up to the cap (zero: all of them).
        private static void Blast(RoleFighter[] group, float spacing, float centre, Shooter shooter, HuddleSpec huddle)
        {
            int hit = 0;
            int cap = shooter.SplashTargets;
            // Creature i stands at -i * spacing; walk outwards from the burst point so the nearest are taken first.
            int nearest = Clamp((int)Math.Round(-centre / spacing, MidpointRounding.ToEven), 0, group.Length - 1);
            for (int ring = 0; ring < group.Length && (cap <= 0 || hit < cap); ring++)
            {
                for (int side = -1; side <= 1 && (cap <= 0 || hit < cap); side += 2)
                {
                    int i = nearest + side * ring;
                    if ((ring == 0 && side > 0) || i < 0 || i >= group.Length || !group[i].IsAlive || Math.Abs(-i * spacing - centre) > shooter.SplashRadius)
                    {
                        continue;
                    }

                    group[i].BlastShare = huddle.Huddles ? huddle.ShareWith(MatesOf(group, i, spacing, huddle.Radius)) : 1f;
                    Hit(group[i], shooter, true);
                    hit++;
                }
            }
        }

        private static int MatesOf(RoleFighter[] group, int of, float spacing, float radius)
        {
            int mates = 0;
            for (int i = 0; i < group.Length; i++)
            {
                mates += i != of && group[i].IsAlive && Math.Abs(i - of) * spacing <= radius ? 1 : 0;
            }

            return mates;
        }

        // Runs the clock to the next shot; returns the seconds into the stretch at which the last creature died, or -1.
        private static float Advance(RoleFighter[] group, float seconds)
        {
            if (Lead(group) < 0)
            {
                // The shot itself killed the last one: the fight ends with the next shot, as a fight without a clock is counted.
                return seconds;
            }

            int steps = Math.Max(1, (int)Math.Ceiling(seconds / TickSeconds));
            float step = seconds / steps;
            for (int s = 1; s <= steps; s++)
            {
                bool alive = false;
                foreach (RoleFighter fighter in group)
                {
                    fighter.Tick(step);
                    alive |= fighter.IsAlive;
                }

                if (!alive)
                {
                    return s * step;
                }
            }

            return -1f;
        }

        private static int Clamp(int value, int low, int high) => value < low ? low : value > high ? high : value;
    }
}
