using Game.Balance;
using Game.Core;
using Game.Editor;
using Game.Enemies;
using Game.Levels;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode
{
    /// <summary>
    /// S5 follow-up (2026-11-28), the part that needs the editor: a boss's own heal factor under a film on the
    /// definitions, the model reading it, and the role matrix's creature read from a definition. Compiled outside
    /// Unity, never run there.
    /// </summary>
    public sealed class S5FollowupEditorTests
    {
        [Test]
        public void ABossesHealFactor_IsItsOwn_OrTheRulesValue()
        {
            Assert.AreEqual(0f, BossDefinition.HealFactorOr(BossDefinition.RulesHealFactor, 0f), 0f, "-1 takes the rules' value");
            Assert.AreEqual(0.25f, BossDefinition.HealFactorOr(BossDefinition.RulesHealFactor, 0.25f), 0f);
            Assert.AreEqual(0.5f, BossDefinition.HealFactorOr(0.5f, 0f), 0f, "its own factor wins");
            Assert.AreEqual(0f, BossDefinition.HealFactorOr(0f, 0.25f), 0f, "zero is a factor, not 'unset'");
            Assert.IsNull(BossDefinition.HealFactorProblem(BossDefinition.RulesHealFactor));
            Assert.IsNull(BossDefinition.HealFactorProblem(0.4f));
            Assert.IsNotNull(BossDefinition.HealFactorProblem(-0.5f));
        }

        [Test]
        public void ADefinitionWithoutAFactor_ReadsTheRules_AndTheModelSeesTheSame()
        {
            var enemy = ScriptableObject.CreateInstance<EnemyDefinition>();
            var boss = ScriptableObject.CreateInstance<BossDefinition>();
            try
            {
                Assert.AreEqual(0.3f, enemy.ConditionHealFactorOr(0.3f), 0f, "a creature names none");
                Assert.Less(enemy.OwnConditionHealFactor, 0f);
                Assert.AreEqual(0.3f, boss.ConditionHealFactorOr(0.3f), 0f, "a boss names none until its data does");
                EnemyStats stats = BalanceLedger.Stats(enemy);
                Assert.Less(stats.ConditionHealFactor, 0f);
                Assert.AreEqual(0f, stats.ArmourRegrowPerSecond, 0f, "no Regrow power, no regrowing plate");
                Assert.AreEqual(BalanceRules.Default.ConditionedHealFactor, stats.HealFactorUnderFilm(BalanceRules.Default), 0f);
            }
            finally
            {
                Object.DestroyImmediate(enemy);
                Object.DestroyImmediate(boss);
            }
        }

        [Test]
        public void TheMatrixsCreature_CarriesItsRegrowthAndTheFilmsRules()
        {
            var enemy = ScriptableObject.CreateInstance<EnemyDefinition>();
            try
            {
                Game.Combat.RoleFight.Body body = RoleMatrix.BodyOf(enemy, 2f);
                Assert.AreEqual(enemy.MaxHealth * 2f, body.Health, 0f);
                Assert.AreEqual(enemy.RegrowPerSecond, body.RegrowShare, 0f);
                Assert.AreEqual(CombatRules.DefaultConditionPulseSeconds, body.PulseSeconds, 0f, "a creature without a rules asset reads the default pulse");
            }
            finally
            {
                Object.DestroyImmediate(enemy);
            }
        }

        [Test]
        public void ALevelWithoutBurrowSpots_NamesNone()
        {
            var level = ScriptableObject.CreateInstance<LevelDefinition>();
            try
            {
                Assert.AreEqual(0, level.BurrowSpots.Length, "the Gravemaw then burrows to the tower that hurt it most, as before");
            }
            finally
            {
                Object.DestroyImmediate(level);
            }
        }
    }
}
