using Game.Balance;
using Game.Combat;
using Game.Core;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// The armour bypass (S5 decision D3): a damage type flagged <see cref="DamageRule.BypassesArmour"/> lands on the body
    /// and leaves the armour pool as it was. Held in the three places the rule lives: the hit itself
    /// (<see cref="Hits.Deal"/> into <see cref="Health"/>), the budget a gun plans its hit with
    /// (<see cref="Health.HitToKill"/>) and the pure armour arithmetic of the balance model (<see cref="ArmourMix"/>),
    /// which must agree with what the game does to one creature. No assets: these run without the editor.
    /// </summary>
    public sealed class ArmourBypassTests
    {
        private static readonly DamageProfile Slug = new DamageProfile(1f, 0.5f, null, true);
        private static readonly DamageProfile Shell = new DamageProfile(1f, 1f);
        private static readonly DamageProfile Bullet = new DamageProfile(0.2f, 0.2f);

        [Test]
        public void ABypassingHit_LandsOnTheBody_AndLeavesThePoolUntouched()
        {
            var plated = new Health(155f, 405f);
            int armourEvents = 0;
            bool broken = false;
            plated.ArmorChanged += _ => armourEvents++;
            plated.ArmorBroken += () => broken = true;

            float dealt = plated.TakeDamage(80f, Hits.ArmourFactorOf(Slug));

            Assert.AreEqual(80f, dealt, 1e-4f, "the hit is worth all of itself");
            Assert.AreEqual(75f, plated.Current, 1e-4f);
            Assert.AreEqual(405f, plated.Armor, 1e-4f, "the pool is as it was");
            Assert.AreEqual(0, armourEvents, "no armour event for a hit that never touched it");
            Assert.IsFalse(broken);
        }

        [Test]
        public void ABypassingHit_KillsThroughStandingArmour()
        {
            var plated = new Health(155f, 405f);
            bool died = false;
            plated.Died += () => died = true;

            plated.TakeDamage(80f, Health.IgnoreArmour);
            float last = plated.TakeDamage(80f, Health.IgnoreArmour);

            Assert.IsTrue(died, "two slugs of 80 kill a body of 155");
            Assert.AreEqual(75f, last, 1e-4f, "the last hit is worth what the body had left");
            Assert.AreEqual(405f, plated.Armor, 1e-4f, "it dies in its plates");
            Assert.IsTrue(plated.HasArmor);
        }

        [Test]
        public void TheShellStillStrips_AndLightFireStillChips()
        {
            var shelled = new Health(155f, 405f);
            shelled.TakeDamage(100f, Hits.ArmourFactorOf(Shell));
            Assert.AreEqual(305f, shelled.Armor, 1e-4f);
            Assert.AreEqual(155f, shelled.Current, 1e-4f);

            var chipped = new Health(155f, 405f);
            float dealt = chipped.TakeDamage(100f, Hits.ArmourFactorOf(Bullet));
            Assert.AreEqual(20f, dealt, 1e-4f);
            Assert.AreEqual(385f, chipped.Armor, 1e-4f);
        }

        [Test]
        public void OnASoftBody_ABypassIsAnOrdinaryHit()
        {
            var soft = new Health(60f);
            Assert.AreEqual(60f, soft.TakeDamage(80f, Health.IgnoreArmour), 1e-4f);
            Assert.IsTrue(soft.IsDead);
            Assert.AreEqual(0f, Health.ArmourShareOfHit(80f, 0f, Health.IgnoreArmour), 0f);
            Assert.AreEqual(0f, Health.ArmourShareOfHit(80f, 405f, Health.IgnoreArmour), 0f, "the pool takes no share of a hit that bypasses it");
        }

        [Test]
        public void TheHitToKill_OfABypass_IsTheBodyAlone()
        {
            var plated = new Health(155f, 405f);
            Assert.AreEqual(155f, plated.HitToKill(Health.IgnoreArmour), 1e-4f);
            Assert.AreEqual(560f, plated.HitToKill(1f), 1e-4f, "a shell still pays for the plates");
            plated.TakeDamage(plated.HitToKill(Health.IgnoreArmour), Health.IgnoreArmour);
            Assert.IsTrue(plated.IsDead, "the budget is exactly the hit that kills");
        }

        [Test]
        public void HitsDeal_SendsTheRuleToTheTarget_WithTheLayerShareFirst()
        {
            var ground = new Probe(TargetLayers.Ground);
            Hits.Deal(ground, 80f, Slug, null, false);
            Assert.AreEqual(80f, ground.Amount, 1e-4f);
            Assert.IsTrue(Health.Bypasses(ground.ArmourFactor), "the slug arrives as a bypass");

            var air = new Probe(TargetLayers.Air);
            Hits.Deal(air, 80f, Slug, null, false);
            Assert.AreEqual(40f, air.Amount, 1e-4f, "half of a slug lands in the air, as before");

            var shelled = new Probe(TargetLayers.Ground);
            Hits.Deal(shelled, 80f, Shell, null, true);
            Assert.AreEqual(1f, shelled.ArmourFactor, 0f, "every other type travels with its share");
            Assert.IsFalse(Shell.BypassesArmour);
            Assert.IsFalse(DamageProfile.Full.BypassesArmour, "a weapon without rules does not bypass");
        }

        [Test]
        public void TheRuleTable_HandsTheFlagToTheProfile()
        {
            var rules = ScriptableObject.CreateInstance<CombatRules>();
            try
            {
                Assert.IsFalse(rules.ProfileOf(DamageType.Piercing, "Railgun").BypassesArmour, "an empty table bypasses nothing");
                Assert.IsFalse(new DamageRule { Type = DamageType.Explosive, Armour = 1f, Air = 1f }.BypassesArmour);
            }
            finally
            {
                Object.DestroyImmediate(rules);
            }
        }

        [Test]
        public void TheModel_AndTheGame_ShareOneValue()
        {
            Assert.AreEqual(Health.IgnoreArmour, ArmourMix.Bypass, "Game.Balance references nothing, so the constant is held equal here");
            Assert.IsTrue(ArmourMix.Bypasses(Hits.ArmourFactorOf(Slug)));
            Assert.IsFalse(ArmourMix.Bypasses(3f), "a large factor is not a bypass");
        }

        [TestCase(155f, 405f)]
        [TestCase(60f, 160f)]
        [TestCase(80f, 210f)]
        [TestCase(300f, 0f)]
        public void TheModelsShare_IsWhatTheGameDoesToOneCreature(float body, float armour)
        {
            // The ledger counts a creature as body + armour and a weapon's damage at ArmourMix.Share of itself. So the
            // damage the game needs to kill it, times the share, must be body + armour, for every kind of weapon.
            foreach (float factor in new[] { 1f, 0.2f, 0.5f, ArmourMix.Bypass })
            {
                var mix = new ArmourMix();
                mix.Add(body, armour);
                var health = new Health(body, armour);
                float needed = health.HitToKill(factor);
                Assert.AreEqual(body + armour, needed * mix.Share(factor), 1e-2f, $"factor {factor}");
                Assert.AreEqual(mix.Share(factor), ArmourMix.ShareOf(body, armour, factor), 0f);
                Assert.AreEqual(mix.Share(factor), new WaveGroup { Health = body, Armour = armour }.Share(factor), 1e-5f, "the route model's groups read the same line");
            }
        }

        [Test]
        public void TheModelsShare_OfABypass_OnAMixedWave()
        {
            var mix = new ArmourMix();
            mix.Add(155f, 405f);
            mix.Add(110f, 0f);
            // 670 effective health, of which the slug must deal the 265 of body.
            Assert.AreEqual(670f / 265f, mix.Share(ArmourMix.Bypass), 1e-4f);
            Assert.AreEqual(1f, mix.Share(1f), 1e-5f);
            Assert.Less(mix.Share(0.2f), 1f);

            var soft = new ArmourMix();
            soft.Add(110f, 0f);
            Assert.AreEqual(1f, soft.Share(ArmourMix.Bypass), 0f, "on a soft wave a slug is an ordinary hit");
        }

        // ---- what a slug is worth: overkill and the bar (review M4) ---------------------------------------------------

        [TestCase(60f, 160f, 80f)]
        [TestCase(60f, 160f, 66f)]
        [TestCase(60f, 160f, 40f)]
        [TestCase(155f, 405f, 66f)]
        [TestCase(155f, 405f, 40f)]
        [TestCase(110f, 0f, 132f)]
        public void TheModelCreditsOneSlug_WithWhatItTakesOffTheBarInTheGame(float body, float armour, float slug)
        {
            // The game: the slug hurts the body alone, and the plate falls with the body. A slug bigger than the body
            // is spent on the body; what it has over is wasted. The old 80 slug on a Cragback (60 body, 160 plate)
            // kills 220 points of creature, not the 293 the ledger credited while it measured the slug against body
            // plus plate.
            var health = new Health(body, armour);
            float game = health.WorthOnBar(health.TakeDamage(slug, Health.IgnoreArmour), Health.IgnoreArmour);

            float model = slug * ArmourMix.ShareOf(body, armour, ArmourMix.Bypass) * Ledger.Overkill(slug, ArmourMix.HitCeiling(body, armour, ArmourMix.Bypass));
            Assert.AreEqual(game, model, 1e-2f, "the route model's line (RouteKill)");
            Assert.LessOrEqual(model, body + armour + 1e-2f, "a slug is never worth more than the creature it kills");

            // The ledger and the leak model read the same through the wave's mix and its mean creature.
            var mix = new ArmourMix();
            mix.Add(3f * body, 3f * armour);
            Assert.AreEqual(game, slug * mix.Share(ArmourMix.Bypass) * Ledger.Overkill(slug, mix.MeanHitCeiling(body + armour, ArmourMix.Bypass)), 1e-2f, "the ledger's line (Ledger, Leak)");
        }

        [Test]
        public void ForAWeaponThatWorksOnThePool_TheOverkillMeasureIsWhatItWas()
        {
            // Levels 1 to 10 do not move: only a bypass is measured against the body.
            var mix = new ArmourMix();
            mix.Add(155f, 405f);
            foreach (float factor in new[] { 1f, 0.2f, 0.5f, 1.5f, 0f })
            {
                Assert.AreEqual(560f, ArmourMix.HitCeiling(155f, 405f, factor), 0f);
                Assert.AreEqual(560f, mix.MeanHitCeiling(560f, factor), 0f);
            }

            Assert.AreEqual(155f, ArmourMix.HitCeiling(155f, 405f, ArmourMix.Bypass), 0f);
            Assert.AreEqual(155f, mix.MeanHitCeiling(560f, ArmourMix.Bypass), 1e-3f);
            Assert.AreEqual(110f, new ArmourMix().MeanHitCeiling(110f, ArmourMix.Bypass), 0f, "a soft wave: the bar is the body");
        }

        [Test]
        public void TheStreamsOverkill_MeasuresASlugAgainstTheBody()
        {
            // Three Cragbacks: 220 a creature, 60 of it body.
            var load = new WaveLoad { StreamHealth = 660f, MeanHealth = 220f };
            load.StreamArmour.Add(180f, 480f);
            Assert.AreEqual(1f, load.StreamOverkill(80f, 1f), 0f, "a shell of 80 wastes nothing on 220");
            Assert.AreEqual(0.75f, load.StreamOverkill(80f, ArmourMix.Bypass), 1e-4f, "a slug of 80 wastes 20 on a body of 60");
            Assert.AreEqual(1f, load.StreamOverkill(40f, ArmourMix.Bypass), 0f);
        }

        [Test]
        public void KillingOneBulwark_IsTheSameBar_ForASlugAndAShell()
        {
            // The stream duel counts the bar a tower takes off (StreamDuel.Land reads Health.WorthOnBar). A Railgun that
            // kills a Bulwark must be credited what a Cannon is for the same kill, and each of its slugs the share the
            // ledger gives it (ArmourMix.ShareOf), or no comparison on plated creatures holds.
            const float body = 155f;
            const float armour = 405f;
            var slugged = new Health(body, armour);
            float bySlug = 0f;
            int slugs = 0;
            while (!slugged.IsDead)
            {
                float worth = slugged.WorthOnBar(slugged.TakeDamage(66f, Hits.ArmourFactorOf(Slug)), Hits.ArmourFactorOf(Slug));
                if (!slugged.IsDead)
                {
                    Assert.AreEqual(66f * ArmourMix.ShareOf(body, armour, ArmourMix.Bypass), worth, 1e-2f, "one slug, as the ledger counts it");
                }

                bySlug += worth;
                slugs++;
            }

            var shelled = new Health(body, armour);
            float byShell = 0f;
            while (!shelled.IsDead)
            {
                byShell += shelled.WorthOnBar(shelled.TakeDamage(118f, Hits.ArmourFactorOf(Shell)), Hits.ArmourFactorOf(Shell));
            }

            Assert.AreEqual(3, slugs, "66, 66 and the rest of the body");
            Assert.AreEqual(body + armour, bySlug, 1e-2f);
            Assert.AreEqual(body + armour, byShell, 1e-2f);
            Assert.AreEqual(405f, slugged.Armor, 0f, "and the plate was never touched");
        }

        private sealed class Probe : ITargetable, ISourcedTarget
        {
            public Probe(TargetLayers layer)
            {
                Layer = layer;
            }

            public Vector3 Position => Vector3.zero;
            public TargetLayers Layer { get; }
            public float DistanceToGoal => 0f;
            public bool IsAlive => true;
            public float Amount { get; private set; }
            public float ArmourFactor { get; private set; }

            public void TakeDamage(float amount) => Amount += amount;

            public void ApplySlow(float speedFactor, float seconds)
            {
            }

            public void TakeDamageFrom(float amount, object source, bool splash, float armourFactor = 1f)
            {
                Amount += amount;
                ArmourFactor = armourFactor;
            }
        }
    }
}
