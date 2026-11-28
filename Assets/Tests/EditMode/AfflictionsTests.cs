using Game.Balance;
using Game.Combat;
using Game.Core;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Slow, condition and regrowth in their one pure class (S5 3.3 and 3.4), on a stand-in creature wired the way
    /// <c>Enemy</c> wires it: a film in whole pulses at any frame length, the strongest film winning without stacking,
    /// the heal block through <see cref="Health.HealFactor"/>, regrowth after its delay, reset by a hit, never above the
    /// maximum, and nothing left over when a pooled creature is sent out again. No assets, no scene.
    /// </summary>
    public sealed class AfflictionsTests
    {
        private const float Pulse = 0.5f;

        // The sprayer's first numbers (spec 3.4): 4 % of the maximum body a second for 6 s, at most 30 a second.
        private static readonly DamageProfile Soft = new DamageProfile(1f, 0f);
        private static readonly Condition Film = new Condition(0.04f, 6f, 30f, Soft);

        private static Creature Lichenhide() => new Creature(300f, 0f, 0.05f, 1.2f);

        private static void Run(Creature creature, float seconds, float step)
        {
            int steps = Mathf.RoundToInt(seconds / step);
            for (int i = 0; i < steps; i++)
            {
                creature.Step(step);
            }
        }

        // ---- the film -----------------------------------------------------------------------------------------------

        [TestCase(0.02f)]
        [TestCase(0.2f)]
        [TestCase(0.5f)]
        [TestCase(1.5f)]
        public void AFilm_DoesItsShareOfTheBody_WhateverTheFrameLength(float step)
        {
            var creature = new Creature(300f, 0f, 0f, 0f);
            creature.ApplyCondition(Film, "tower");
            Run(creature, 12f, step);

            // 4 % of 300 is 12 a second, for 6 s: 72, in twelve pulses of 6.
            Assert.AreEqual(300f - 72f, creature.Health.Current, 1e-3f);
            Assert.AreEqual(12, creature.Hits, "twelve pulses, each one aimed hit");
            Assert.IsFalse(creature.IsConditioned, "the film is gone after its last pulse");
        }

        [Test]
        public void TheFirstPulse_LandsOnePulseLengthAfterTheFilm()
        {
            var creature = new Creature(300f, 0f, 0f, 0f);
            creature.ApplyCondition(Film, "tower");
            creature.Step(0.4f);
            Assert.AreEqual(300f, creature.Health.Current, 1e-4f, "nothing yet");
            creature.Step(0.2f);
            Assert.AreEqual(294f, creature.Health.Current, 1e-4f, "the first pulse");
        }

        [Test]
        public void TheCeiling_KeepsAFilmFromMeltingABoss()
        {
            var boss = new Creature(8000f, 0f, 0f, 0f);
            boss.ApplyCondition(Film, "tower");
            Run(boss, 7f, 0.1f);
            // 4 % of 8000 would be 320 a second; the ceiling holds it at 30: 180 over the film.
            Assert.AreEqual(8000f - 180f, boss.Health.Current, 1e-2f);
        }

        [Test]
        public void OnASwarmCreature_AFilmIsNothing()
        {
            var skitter = new Creature(11f, 0f, 0f, 0f);
            skitter.ApplyCondition(Film, "tower");
            Run(skitter, 7f, 0.1f);
            Assert.AreEqual(11f - 11f * 0.04f * 6f, skitter.Health.Current, 1e-3f, "0.44 a second: the sprayer is no swarm gun");
            Assert.IsTrue(skitter.IsAlive);
        }

        [Test]
        public void FilmsNeverStack_TheStrongerWins_AndTheTimerStartsAgain()
        {
            var creature = new Creature(300f, 0f, 0f, 0f);
            var strong = new Condition(0.06f, 6f, 45f, Soft);
            creature.ApplyCondition(Film, "first");
            // Every look is taken between two pulses, never on one, so a rounding of the step cannot move it.
            Run(creature, 3.2f, 0.1f);
            Assert.AreEqual(300f - 36f, creature.Health.Current, 1e-3f);

            // A second sprayer of the same level: no more damage a second, the film is only renewed.
            creature.ApplyCondition(Film, "second");
            Assert.AreEqual(12, creature.Afflictions.PulsesLeft, "the timer starts again");
            Run(creature, 1f, 0.1f);
            Assert.AreEqual(300f - 48f, creature.Health.Current, 1e-3f, "still 12 a second, not 24");
            Assert.AreEqual("second", creature.LastSource, "of two equal films the newer one's tower is credited");

            // A stronger reagent takes over; the weaker one laid after it only renews the timer.
            creature.ApplyCondition(strong, "upgraded");
            Run(creature, 1f, 0.1f);
            Assert.AreEqual(300f - 48f - 18f, creature.Health.Current, 1e-3f, "6 % of 300 is 18 a second");
            creature.ApplyCondition(Film, "weak");
            Run(creature, 1f, 0.1f);
            Assert.AreEqual(300f - 48f - 36f, creature.Health.Current, 1e-3f, "the stronger film stays on");
            Assert.AreEqual("upgraded", creature.LastSource);
        }

        [Test]
        public void ALongerFilm_IsNotShortenedByAShorterOne()
        {
            var creature = new Creature(300f, 0f, 0f, 0f);
            creature.ApplyCondition(new Condition(0.04f, 10f, 30f, Soft), "clinging");
            creature.ApplyCondition(Film, "plain");
            Assert.AreEqual(20, creature.Afflictions.PulsesLeft);
        }

        [Test]
        public void TheFilm_IsAnAimedHit_CreditedToItsTower()
        {
            var creature = new Creature(300f, 0f, 0f, 0f);
            object tower = new object();
            creature.ApplyCondition(Film, tower);
            Run(creature, 1f, 0.1f);
            Assert.AreSame(tower, creature.LastSource, "the bounty goes to the tower that laid the film");
            Assert.IsFalse(creature.LastSplash, "a pulse is no blast: a boss under the ground is not burnt");
        }

        [Test]
        public void AFilm_CanKill_AndNothingClingsToTheDead()
        {
            var creature = new Creature(10f, 0f, 0.05f, 0f);
            creature.Health.TakeDamage(9.9f);
            creature.ApplyCondition(new Condition(0.5f, 6f, 0f, Soft), "tower");
            Run(creature, 2f, 0.1f);
            Assert.IsTrue(creature.Health.IsDead);
            Assert.AreEqual(0f, creature.Health.Current, 0f, "the dead do not regrow");
            int hits = creature.Hits;
            Run(creature, 2f, 0.1f);
            Assert.AreEqual(hits, creature.Hits, "no pulse lands on a body that is gone");
        }

        [Test]
        public void TheEvents_TellAViewWhenTheFilmTakesHoldAndEnds()
        {
            var creature = new Creature(300f, 0f, 0f, 0f);
            int began = 0, ended = 0;
            creature.Afflictions.Conditioned += () => began++;
            creature.Afflictions.ConditionEnded += () => ended++;
            creature.ApplyCondition(Film, "a");
            creature.ApplyCondition(Film, "b");
            Assert.AreEqual(1, began, "a renewed film is not a new one");
            Run(creature, 7f, 0.1f);
            Assert.AreEqual(1, ended);
            creature.ApplyCondition(Film, "c");
            Assert.AreEqual(2, began);
        }

        // ---- the heal block -------------------------------------------------------------------------------------------

        [Test]
        public void WhileConditioned_NothingHeals_AndAfterwardsItDoes()
        {
            var creature = new Creature(300f, 200f, 0f, 0f);
            creature.Health.TakeDamage(250f);
            creature.ApplyCondition(new Condition(0.0001f, 6f, 0f, Soft), "tower");
            Assert.AreEqual(0f, creature.Health.HealFactor, 0f);

            float body = creature.Health.Current;
            float plates = creature.Health.Armor;
            creature.Health.Heal(100f);
            creature.Health.RestoreArmor(100f);
            Assert.AreEqual(body, creature.Health.Current, 0f, "a boss's regeneration is void under the film");
            Assert.AreEqual(plates, creature.Health.Armor, 0f, "and so is its regrowing plate");

            Run(creature, 7f, 0.1f);
            Assert.AreEqual(1f, creature.Health.HealFactor, 0f, "the block ends with the film");
            creature.Health.RestoreArmor(100f);
            Assert.Greater(creature.Health.Armor, plates);
        }

        [Test]
        public void ABossMayCarryItsOwnHealFactor()
        {
            var boss = new Creature(8000f, 0f, 0f, 0f);
            boss.Afflictions.ConditionedHealFactor = 0.5f;
            boss.Health.TakeDamage(1000f);
            boss.ApplyCondition(new Condition(0.0001f, 6f, 0f, Soft), "tower");
            float before = boss.Health.Current;
            boss.Health.Heal(100f);
            Assert.AreEqual(before + 50f, boss.Health.Current, 1e-3f, "the lever if one sprayer trivialises a boss");
        }

        // ---- regrowth ---------------------------------------------------------------------------------------------------

        [TestCase(0.02f)]
        [TestCase(0.2f)]
        public void Regrowth_WaitsOutItsDelay_ThenKnitsItsShareASecond(float step)
        {
            Creature creature = Lichenhide();
            creature.TakeDamageFrom(150f, null, false);
            Run(creature, 1.2f, step);
            Assert.AreEqual(150f, creature.Health.Current, 0.35f, "nothing during the delay");

            Run(creature, 2f, step);
            // 5 % of 300 is 15 a second: 30 in the two seconds after the delay.
            Assert.AreEqual(180f, creature.Health.Current, 0.35f);
            Assert.IsTrue(creature.Afflictions.IsRegrowing);
        }

        [Test]
        public void Regrowth_IsTheSameTotal_AtAnyFrameLength()
        {
            Creature fine = Lichenhide();
            Creature coarse = Lichenhide();
            fine.TakeDamageFrom(200f, null, false);
            coarse.TakeDamageFrom(200f, null, false);
            Run(fine, 6f, 0.02f);
            Run(coarse, 6f, 0.5f);
            Assert.AreEqual(fine.Health.Current, coarse.Health.Current, 0.05f);
            Assert.AreEqual(100f + 15f * 4.8f, coarse.Health.Current, 0.05f);
        }

        [Test]
        public void AHit_StartsTheDelayAgain()
        {
            Creature creature = Lichenhide();
            creature.TakeDamageFrom(150f, null, false);
            Run(creature, 2.2f, 0.1f);
            float knit = creature.Health.Current;
            Assert.Greater(knit, 150f);

            creature.TakeDamageFrom(1f, null, false);
            Assert.IsFalse(creature.Afflictions.IsRegrowing);
            Run(creature, 1f, 0.1f);
            Assert.AreEqual(knit - 1f, creature.Health.Current, 1e-3f, "held under fire it regrows nothing");
        }

        [Test]
        public void Regrowth_NeverGoesAboveTheMaximum_AndStops()
        {
            Creature creature = Lichenhide();
            int started = 0, stopped = 0;
            creature.Afflictions.RegrowthChanged += on => { if (on) started++; else stopped++; };
            creature.TakeDamageFrom(10f, null, false);
            Run(creature, 10f, 0.1f);
            Assert.AreEqual(300f, creature.Health.Current, 0f);
            Assert.IsFalse(creature.Afflictions.IsRegrowing, "a whole body is not regrowing");
            Assert.AreEqual(1, started);
            Assert.AreEqual(1, stopped);
        }

        [Test]
        public void TheFilm_SwitchesRegrowthOff_ForAsLongAsItLasts()
        {
            // A Lichenhide regrows 15 a second; the film eats 12. Without the block it would outgrow the film.
            Creature creature = Lichenhide();
            creature.TakeDamageFrom(150f, null, false);
            creature.ApplyCondition(Film, "tower");
            Run(creature, 6.2f, 0.1f);
            Assert.AreEqual(150f - 72f, creature.Health.Current, 1e-2f, "the film's whole damage stays: the headline");
            Assert.IsFalse(creature.Afflictions.IsRegrowing);

            // The film is gone (its last pulse at 6 s was its last hit): after the delay the body knits again.
            Run(creature, 3f, 0.1f);
            // Two seconds of knitting at 15 a second; one step's worth of slack for the step the last pulse fell in.
            Assert.AreEqual(78f + 30f, creature.Health.Current, 1.6f);
        }

        [Test]
        public void ACreatureThatDoesNotRegrow_NeverHeals()
        {
            var creature = new Creature(300f, 0f, 0f, 0f);
            creature.TakeDamageFrom(100f, null, false);
            Run(creature, 10f, 0.1f);
            Assert.AreEqual(200f, creature.Health.Current, 0f);
            Assert.IsFalse(creature.Afflictions.Regrows);
        }

        // ---- slow (moved out of Enemy unchanged: its clock runs only while the creature walks) -----------------------------

        [Test]
        public void TheStrongestSlowWins_AndAWeakerOneNeverShortensIt()
        {
            var afflictions = new Afflictions();
            afflictions.Reset(0f, 0f, Pulse, 0f);
            int chilled = 0;
            afflictions.Slowed += () => chilled++;

            afflictions.ApplySlow(0.5f, 2f);
            afflictions.ApplySlow(0.8f, 1f);
            Assert.AreEqual(0.5f, afflictions.ConsumeSlow(0.1f), 0f);
            Assert.AreEqual(1, chilled, "the chill plays once");

            afflictions.ApplySlow(0.05f, 0.5f);
            Assert.AreEqual(0.1f, afflictions.ConsumeSlow(0.1f), 0f, "never slower than a tenth");

            for (int i = 0; i < 30; i++)
            {
                afflictions.ConsumeSlow(0.1f);
            }

            Assert.AreEqual(1f, afflictions.ConsumeSlow(0.1f), 0f);
            Assert.IsFalse(afflictions.IsSlowed);
        }

        [Test]
        public void ASlow_RunsDownOnlyWhileTheCreatureWalks()
        {
            // Review H2, the curator's ruling: today's clock stays. A creature chilled as it reaches a gate keeps its
            // whole slow for the walk after the gate falls; a boss slowed before a dive surfaces still slowed.
            var creature = new Creature(300f, 0f, 0f, 0f);
            creature.ApplySlow(0.5f, 2f);
            for (int i = 0; i < 100; i++)
            {
                // Ten seconds held at a gate: stepped, but not walking.
                creature.Step(0.1f);
            }

            Assert.IsTrue(creature.Afflictions.IsSlowed, "standing still costs the slow nothing");
            float walkedSlowed = 0f;
            for (int i = 0; i < 100 && creature.Afflictions.IsSlowed; i++)
            {
                creature.Step(0.1f);
                Assert.AreEqual(0.5f, creature.Walk(0.1f), 0f);
                walkedSlowed += 0.1f;
            }

            Assert.AreEqual(2f, walkedSlowed, 0.11f, "the whole two seconds are walked slowed");
            Assert.AreEqual(1f, creature.Walk(0.1f), 0f);
        }

        [Test]
        public void TheStepASlowRunsOutIn_IsStillSlowed()
        {
            var afflictions = new Afflictions();
            afflictions.Reset(0f, 0f, Pulse, 0f);
            afflictions.ApplySlow(0.5f, 0.25f);
            Assert.AreEqual(0.5f, afflictions.ConsumeSlow(0.2f), 0f);
            Assert.AreEqual(0.5f, afflictions.ConsumeSlow(0.2f), 0f, "as it was while the creature kept the clock itself");
            Assert.AreEqual(1f, afflictions.ConsumeSlow(0.2f), 0f);
        }

        // ---- who a film is credited to (review M5) and the order of the events (L1) -----------------------------------

        [Test]
        public void AFilmWhoseTowerIsGone_GoesOn_ButIsCreditedToNobody()
        {
            var creature = new Creature(300f, 0f, 0f, 0f);
            var tower = ScriptableObject.CreateInstance<StandIn>();
            creature.ApplyCondition(Film, tower);
            Run(creature, 1f, 0.1f);
            Assert.AreSame(tower, creature.LastSource, "while the tower stands its film is its own");

            // Sold or scrapped while its film is still on the creature.
            Object.DestroyImmediate(tower);
            int hits = creature.Hits;
            Run(creature, 1f, 0.1f);
            Assert.Greater(creature.Hits, hits, "the film is on the creature and goes on");
            Assert.IsNull(creature.LastSource, "but no tally is handed a tower that is gone");
        }

        [Test]
        public void ACreatureTakenOffTheField_LetsGoOfItsFilmAndItsTower()
        {
            var creature = new Creature(300f, 0f, 0f, 0f);
            creature.ApplyCondition(Film, "tower");
            int ended = 0;
            creature.Afflictions.ConditionEnded += () => ended++;
            creature.Afflictions.Release();
            Assert.IsFalse(creature.IsConditioned);
            Assert.AreEqual(0, ended, "no event: its view clears on the creature's own Deactivated");
            int hits = creature.Hits;
            Run(creature, 3f, 0.1f);
            Assert.AreEqual(hits, creature.Hits, "nothing pulses on a creature that is gone");
        }

        [Test]
        public void AKillingHit_StopsTheRegrowthBeforeTheDeathIsAnnounced()
        {
            Creature creature = Lichenhide();
            creature.TakeDamageFrom(100f, null, false);
            Run(creature, 2f, 0.1f);
            Assert.IsTrue(creature.Afflictions.IsRegrowing);

            var order = new System.Collections.Generic.List<string>();
            creature.Afflictions.RegrowthChanged += on => order.Add(on ? "regrows" : "stops");
            creature.Health.Died += () => order.Add("died");
            creature.TakeDamageFrom(1000f, null, false);
            Assert.AreEqual(2, order.Count);
            Assert.AreEqual("stops", order[0], "a view hears the stop while the creature is still its own");
            Assert.AreEqual("died", order[1]);
        }

        // ---- pool reuse ---------------------------------------------------------------------------------------------------------

        [Test]
        public void APooledCreature_StartsItsNextLifeClean()
        {
            Creature creature = Lichenhide();
            creature.TakeDamageFrom(100f, null, false);
            creature.Afflictions.ApplySlow(0.5f, 10f);
            creature.ApplyCondition(Film, "tower");
            creature.Afflictions.ConditionedHealFactor = 0.5f;
            Run(creature, 1f, 0.1f);

            int events = 0;
            creature.Afflictions.Conditioned += () => events++;
            creature.Afflictions.ConditionEnded += () => events++;
            creature.Afflictions.RegrowthChanged += _ => events++;
            creature.Reuse(40f, 0f, 0f);

            Assert.AreEqual(0, events, "a reset raises nothing: the view starts afresh with the creature");
            Assert.IsFalse(creature.IsConditioned);
            Assert.IsFalse(creature.Afflictions.IsSlowed);
            Assert.IsFalse(creature.Afflictions.Regrows, "it has its new kind's regrowth: none");
            Assert.AreEqual(0f, creature.Afflictions.ConditionedHealFactor, 0f, "and the rules' heal factor again");
            Assert.AreEqual(1f, creature.Health.HealFactor, 0f);
            creature.Step(0.1f);
            Assert.AreEqual(1f, creature.Walk(0.1f), 0f);
            int hits = creature.Hits;
            Run(creature, 3f, 0.1f);
            Assert.AreEqual(hits, creature.Hits, "the old film does not follow it");
            Assert.AreEqual(40f, creature.Health.Current, 0f);
        }

        [Test]
        public void TheModelAndTheGame_CountOneFilmAlike()
        {
            var creature = new Creature(300f, 0f, 0f, 0f);
            creature.ApplyCondition(Film, "tower");
            Run(creature, 8f, 0.2f);
            Assert.AreEqual(ConditionRule.TotalDamage(Film.Share, Film.Cap, 300f, Film.Seconds, Pulse), 300f - creature.Health.Current, 1e-3f);
        }

        /// <summary>A creature as <c>Enemy</c> wires its afflictions: hits pass through, a hit holds the regrowth off, a film clings.</summary>
        private sealed class Creature : ITargetable, ISourcedTarget, IConditionable
        {
            public Creature(float body, float armour, float regrowShare, float regrowDelay)
            {
                Afflictions = new Afflictions();
                Reuse(body, regrowShare, regrowDelay, armour);
            }

            public Afflictions Afflictions { get; }
            public Health Health { get; private set; }
            public int Hits { get; private set; }
            public object LastSource { get; private set; }
            public bool LastSplash { get; private set; }
            public Vector3 Position => Vector3.zero;
            public TargetLayers Layer => TargetLayers.Ground;
            public float DistanceToGoal => 0f;
            public bool IsAlive => !Health.IsDead;
            public bool IsConditioned => Afflictions.IsConditioned;

            public void Reuse(float body, float regrowShare, float regrowDelay, float armour = 0f)
            {
                Health = new Health(body, armour);
                Afflictions.Reset(regrowShare, regrowDelay, Pulse, 0f);
                Hits = 0;
            }

            public void Step(float deltaTime) => Afflictions.Tick(deltaTime, Health, this);

            /// <summary>A stretch walked, as <c>Enemy.CurrentSpeedFactor</c> asks for it: the share of its speed, and that stretch off the slow's clock.</summary>
            public float Walk(float deltaTime) => Afflictions.ConsumeSlow(deltaTime);

            public void TakeDamage(float amount) => TakeDamageFrom(amount, null, true);

            public void ApplySlow(float speedFactor, float seconds) => Afflictions.ApplySlow(speedFactor, seconds);

            public void ApplyCondition(Condition condition, object source) => Afflictions.ApplyCondition(condition, source, Health);

            public void TakeDamageFrom(float amount, object source, bool splash, float armourFactor = 1f)
            {
                Hits++;
                LastSource = source;
                LastSplash = splash;
                Afflictions.NoteHit();
                Health.TakeDamage(amount, armourFactor);
            }
        }

        /// <summary>A tower as the film sees it: an engine object that can be destroyed under it.</summary>
        private sealed class StandIn : ScriptableObject
        {
        }
    }
}
