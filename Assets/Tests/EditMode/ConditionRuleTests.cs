using System.Collections.Generic;
using Game.Balance;
using Game.Combat;
using Game.Core;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// The pure rules around the film and regrowth (S5 3.3, 3.4): <see cref="ConditionRule"/>'s arithmetic with the
    /// spec's first numbers, <see cref="Health.HealFactor"/> as the one door of every heal, the trait and the role that
    /// answers it in <see cref="CombatRules"/>, the sprayer's aim in <see cref="TargetRegistry"/>, and the model's
    /// input hash, which may not move for anything that lays no film and regrows nothing. No assets.
    /// </summary>
    public sealed class ConditionRuleTests
    {
        // ---- the arithmetic -----------------------------------------------------------------------------------------

        [TestCase(11f, 0.44f)]
        [TestCase(300f, 12f)]
        [TestCase(750f, 30f)]
        [TestCase(8000f, 30f)]
        public void AFilmsDamageASecond_IsItsShareOfTheBody_UpToTheCeiling(float body, float expected)
        {
            Assert.AreEqual(expected, ConditionRule.Dps(0.04f, 30f, body), 1e-4f);
        }

        [Test]
        public void WithoutACeiling_OrAShare_TheRuleSaysSo()
        {
            Assert.AreEqual(320f, ConditionRule.Dps(0.04f, 0f, 8000f), 1e-3f, "zero is no ceiling");
            Assert.AreEqual(0f, ConditionRule.Dps(0f, 30f, 300f), 0f);
            Assert.AreEqual(0f, ConditionRule.Dps(0.04f, 30f, 0f), 0f);
        }

        [Test]
        public void AFilmIsCountedInWholePulses()
        {
            Assert.AreEqual(12, ConditionRule.Pulses(6f, 0.5f));
            Assert.AreEqual(20, ConditionRule.Pulses(10f, 0.5f));
            Assert.AreEqual(1, ConditionRule.Pulses(0.1f, 0.5f), "the shortest film still lands once");
            Assert.AreEqual(0, ConditionRule.Pulses(0f, 0.5f));
            Assert.AreEqual(0, ConditionRule.Pulses(6f, 0f));
            Assert.AreEqual(6f, ConditionRule.PulseDamage(0.04f, 30f, 300f, 0.5f), 1e-4f);
            Assert.AreEqual(72f, ConditionRule.TotalDamage(0.04f, 30f, 300f, 6f, 0.5f), 1e-3f);
        }

        [Test]
        public void TheStrongerFilmOnThisBodyReplaces_AndOfTwoEqualsTheNewer()
        {
            Assert.IsTrue(ConditionRule.Replaces(0.06f, 45f, 0.04f, 30f, 300f));
            Assert.IsFalse(ConditionRule.Replaces(0.04f, 30f, 0.06f, 45f, 300f));
            Assert.IsTrue(ConditionRule.Replaces(0.04f, 30f, 0.04f, 30f, 300f), "equal: the newer, so its tower is credited");
            // On a boss both sit on their ceilings: the higher ceiling wins, not the higher share.
            Assert.IsTrue(ConditionRule.Replaces(0.04f, 45f, 0.06f, 30f, 8000f));
        }

        [Test]
        public void Regrowth_IsAShareOfTheBodyASecond_AndNothingUnderABlock()
        {
            Assert.AreEqual(15f, ConditionRule.RegrowPerSecond(0.05f, 300f, 1f), 1e-4f);
            Assert.AreEqual(0f, ConditionRule.RegrowPerSecond(0.05f, 300f, 0f), 0f, "the film's heal block");
            Assert.AreEqual(7.5f, ConditionRule.RegrowPerSecond(0.05f, 300f, 0.5f), 1e-4f, "a boss's own heal factor");
            Assert.AreEqual(0f, ConditionRule.RegrowPerSecond(0f, 300f, 1f), 0f);
        }

        [Test]
        public void WhatLeavesAKillZoneWounded_ArrivesAtTheNextOneWhole()
        {
            // Level 15: about 35 cells of bare road between the gate pairs; a Lichenhide walks 0.7 cells a second.
            float seconds = 35f / 0.7f;
            Assert.AreEqual(200f, ConditionRule.Regrown(0.05f, 1.2f, 300f, 200f, seconds, 1f), 0f, "never more than it had lost");
            Assert.AreEqual(0f, ConditionRule.Regrown(0.05f, 1.2f, 300f, 200f, 1f, 1f), 0f, "nothing during the delay");
            Assert.AreEqual(15f * 2f, ConditionRule.Regrown(0.05f, 1.2f, 300f, 200f, 3.2f, 1f), 1e-3f);
            Assert.AreEqual(0f, ConditionRule.Regrown(0.05f, 1.2f, 300f, 200f, seconds, 0f), 0f, "under a film it arrives as it left");
        }

        [Test]
        public void TheLedgersBodyFactor_GrowsWithTheSecondsUnheld_AndWithTheShareWithoutASprayer()
        {
            var rules = new BalanceRules();
            Assert.AreEqual(1f, ConditionRule.BodyFactor(0f, 0f, 50f, 1f), 0f, "a creature that does not regrow");
            Assert.AreEqual(1f, ConditionRule.BodyFactor(0.05f, 1.2f, 50f, 0f), 0f, "a sprayer in every zone: the trait is answered");
            Assert.AreEqual(1f, ConditionRule.BodyFactor(0.05f, 1.2f, 1f, 1f), 0f, "never out of reach longer than the delay");
            Assert.AreEqual(1f + 0.05f * 8.8f * rules.RegrowSpreadShare, ConditionRule.BodyFactor(0.05f, 1.2f, 10f, rules.RegrowSpreadShare), 1e-4f);
            Assert.AreEqual(1f + rules.RegrowSpreadShare, ConditionRule.BodyFactor(0.05f, 1.2f, 500f, rules.RegrowSpreadShare), 1e-4f, "a stretch never gives back more than one whole body");
            Assert.Greater(ConditionRule.BodyFactor(0.05f, 1.2f, 10f, 1f), ConditionRule.BodyFactor(0.05f, 1.2f, 10f, 0.5f));
        }

        // ---- the heal factor --------------------------------------------------------------------------------------------

        [Test]
        public void TheHealFactor_IsOneByDefault_AndScalesEveryHeal()
        {
            var health = new Health(100f, 50f);
            Assert.AreEqual(1f, health.HealFactor, 0f);
            health.TakeDamage(120f);
            Assert.AreEqual(30f, health.Current, 1e-4f);

            health.HealFactor = 0.5f;
            health.Heal(20f);
            health.RestoreArmor(20f);
            Assert.AreEqual(40f, health.Current, 1e-4f);
            Assert.AreEqual(10f, health.Armor, 1e-4f);

            health.HealFactor = 0f;
            int changes = 0;
            health.Changed += _ => changes++;
            health.ArmorChanged += _ => changes++;
            float body = health.Current;
            float plates = health.Armor;
            health.Heal(20f);
            health.RestoreArmor(20f);
            Assert.AreEqual(body, health.Current, 0f);
            Assert.AreEqual(plates, health.Armor, 0f);
            Assert.AreEqual(0, changes, "a blocked heal raises nothing: no bar flickers");

            health.HealFactor = -3f;
            Assert.AreEqual(0f, health.HealFactor, 0f, "never below zero: a heal cannot hurt");
        }

        [Test]
        public void ExtendAndRefill_AreNotHealing_AndIgnoreTheFactor()
        {
            // Towers, gates, Spencer, drones and the base never have the factor set; and what is not a heal ignores it anyway.
            var health = new Health(100f);
            health.TakeDamage(60f);
            health.HealFactor = 0f;
            health.Extend(50f);
            Assert.AreEqual(150f, health.Max, 0f);
            Assert.AreEqual(90f, health.Current, 0f, "an upgrade's extra health comes whatever the factor");
            health.Refill(80f);
            Assert.AreEqual(80f, health.Current, 0f);
            health.Refill(60f, 40f);
            Assert.AreEqual(40f, health.Armor, 0f);
            Assert.AreEqual(0f, health.HealFactor, 0f, "and none of them touches the factor");
        }

        [Test]
        public void AFreshHealth_RepairsInFull()
        {
            // A structure's repair is Health.Heal: with the default factor it is exactly what it was before S5.
            var gun = new Health(180f);
            gun.TakeDamage(100f);
            gun.Heal(30f);
            Assert.AreEqual(110f, gun.Current, 0f);
            gun.Heal(500f);
            Assert.AreEqual(180f, gun.Current, 0f);
        }

        // ---- the trait and its answer ---------------------------------------------------------------------------------------

        [Test]
        public void ACreatureThatRegrows_IsRegrowing_ThroughTheOverloadOnly()
        {
            var rules = ScriptableObject.CreateInstance<CombatRules>();
            try
            {
                EnemyTraits plain = rules.TraitsOf(300f, 0f, 0.7f, TargetLayers.Ground, false);
                Assert.AreEqual(plain, rules.TraitsOf(300f, 0f, 0.7f, TargetLayers.Ground, false, 0f), "no regrowth: the same traits as ever");
                Assert.AreEqual(plain | EnemyTraits.Regrowing, rules.TraitsOf(300f, 0f, 0.7f, TargetLayers.Ground, false, 0.05f));
                Assert.AreEqual(EnemyTraits.None, plain & EnemyTraits.Regrowing, "the ten existing callers never see the new trait");
                Assert.AreEqual(EnemyTraits.Tough, plain, "a Lichenhide is one big soft body besides");
            }
            finally
            {
                Object.DestroyImmediate(rules);
            }
        }

        [Test]
        public void Corrosion_AnswersRegrowing_AndNothingElseDoes()
        {
            Assert.AreEqual(EnemyTraits.Regrowing, CombatRules.Answers(TowerRole.Corrosion));
            foreach (TowerRole role in new[] { TowerRole.Helper, TowerRole.LightFire, TowerRole.Splash, TowerRole.AntiArmour, TowerRole.AntiAir, TowerRole.Control, TowerRole.Booster })
            {
                Assert.AreEqual(EnemyTraits.None, CombatRules.Answers(role) & EnemyTraits.Regrowing, role + " is no answer to regrowth");
            }
        }

        [Test]
        public void TheNewEnumValues_AreAppended()
        {
            Assert.AreEqual(8, (int)DamageType.Acid);
            Assert.AreEqual(7, (int)TowerRole.Corrosion);
            Assert.AreEqual(64, (int)EnemyTraits.Regrowing);
            Assert.AreEqual(9, (int)ProjectileStyle.AcidSpray);
        }

        [Test]
        public void TheRulesAndTheModel_AgreeOnTheFilm()
        {
            var rules = ScriptableObject.CreateInstance<CombatRules>();
            try
            {
                var model = new BalanceRules();
                Assert.AreEqual(rules.ConditionPulseSeconds, model.ConditionPulseSeconds, 0f, "Game.Balance references nothing, so the two defaults are held equal here");
                Assert.AreEqual(rules.ConditionedHealFactor, model.ConditionedHealFactor, 0f);
                Assert.AreEqual(0f, rules.ConditionedHealFactor, 0f, "the headline: under a film nothing heals");
            }
            finally
            {
                Object.DestroyImmediate(rules);
            }
        }

        // ---- the sprayer's aim --------------------------------------------------------------------------------------------------

        [Test]
        public void TheSprayer_AimsAtTheLeaderWithoutAFilm_AndFallsBackToTheLeader()
        {
            var registry = new TargetRegistry();
            var leader = new Walker(2f, 5f);
            var second = new Walker(1f, 8f);
            var third = new Walker(0f, 11f);
            var gate = new Plain(1.5f, 1f);
            registry.Add(third);
            registry.Add(leader);
            registry.Add(second);

            Assert.AreSame(leader, registry.FindBestUnconditioned(Vector3.zero, 4f, TargetLayers.Ground));
            leader.IsConditioned = true;
            Assert.AreSame(second, registry.FindBestUnconditioned(Vector3.zero, 4f, TargetLayers.Ground), "the film is spread over the group");
            second.IsConditioned = true;
            third.IsConditioned = true;
            Assert.AreSame(leader, registry.FindBestUnconditioned(Vector3.zero, 4f, TargetLayers.Ground), "all marked: plain nearest-goal");

            // Something that cannot wear a film is only shot when nothing else is left to mark.
            registry.Add(gate);
            third.IsConditioned = false;
            Assert.AreSame(third, registry.FindBestUnconditioned(Vector3.zero, 4f, TargetLayers.Ground));
            Assert.AreSame(gate, registry.FindBest(Vector3.zero, 4f, TargetLayers.Ground), "every other gun still aims as it did");
        }

        [Test]
        public void TheSprayersAim_KeepsToReach_Layer_AndTheLiving()
        {
            var registry = new TargetRegistry();
            var far = new Walker(9f, 1f);
            var dead = new Walker(1f, 2f) { Alive = false };
            var hidden = new Walker(1f, 3f);
            var near = new Walker(1f, 9f);
            registry.Add(far);
            registry.Add(dead);
            registry.Add(hidden);
            registry.Add(near);
            registry.SetConcealed(hidden, true);
            Assert.AreSame(near, registry.FindBestUnconditioned(Vector3.zero, 4f, TargetLayers.Ground));
            Assert.IsNull(registry.FindBestUnconditioned(Vector3.zero, 4f, TargetLayers.Air));
        }

        // ---- the model's inputs -------------------------------------------------------------------------------------------------------

        [Test]
        public void TheInputHash_MovesOnlyForAFilmOrRegrowth()
        {
            string before = InputHash.Of(Model(0f, 0f));
            Assert.AreEqual(before, InputHash.Of(Model(0f, 0f)), "the same inputs, the same hash");
            Assert.AreNotEqual(before, InputHash.Of(Model(0.04f, 0f)), "a level that lays a film is a new input");
            Assert.AreNotEqual(before, InputHash.Of(Model(0f, 0.05f)), "and so is a creature that regrows");
        }

        private static CampaignModel Model(float conditionShare, float regrow)
        {
            var model = new CampaignModel();
            var level = new TowerLevelStats(120, 4f, 3.4f, 0.5f) { ConditionShare = conditionShare, ConditionSeconds = conditionShare > 0f ? 6f : 0f, ConditionCap = conditionShare > 0f ? 30f : 0f };
            model.Towers["Gun"] = new TowerStats { Id = "Gun", Levels = new List<TowerLevelStats> { level }.ToArray() };
            model.Enemies["Walker"] = new EnemyStats { Id = "Walker", Health = 300f, Speed = 0.7f, RegrowPerSecond = regrow, RegrowDelay = regrow > 0f ? 1.2f : 0f };
            return model;
        }

        private sealed class Walker : ITargetable, IConditionable
        {
            public Walker(float x, float toGoal)
            {
                Position = new Vector3(x, 0f, 0f);
                DistanceToGoal = toGoal;
            }

            public Vector3 Position { get; }
            public TargetLayers Layer => TargetLayers.Ground;
            public float DistanceToGoal { get; }
            public bool Alive = true;
            public bool IsAlive => Alive;
            public bool IsConditioned { get; set; }

            public void TakeDamage(float amount)
            {
            }

            public void ApplySlow(float speedFactor, float seconds)
            {
            }

            public void ApplyCondition(Condition condition, object source) => IsConditioned = true;
        }

        private sealed class Plain : ITargetable
        {
            public Plain(float x, float toGoal)
            {
                Position = new Vector3(x, 0f, 0f);
                DistanceToGoal = toGoal;
            }

            public Vector3 Position { get; }
            public TargetLayers Layer => TargetLayers.Ground;
            public float DistanceToGoal { get; }
            public bool IsAlive => true;

            public void TakeDamage(float amount)
            {
            }

            public void ApplySlow(float speedFactor, float seconds)
            {
            }
        }
    }
}
