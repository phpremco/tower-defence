using Game.Balance;
using Game.Combat;
using Game.Core;
using Game.Editor;
using Game.Enemies;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests
{
    /// <summary>
    /// C3-F7: the sealed ice of the Glazeback and what breaks it (Thermal Shock: cold, then fire). The rule itself, its
    /// price in the balance model, and the creature's data. The creature in a level is the Play Mode half (RoundC3A2CreatureTests).
    /// </summary>
    public sealed class RoundC3F7Tests
    {
        private const string Enemies = "Assets/_Project/Data/Enemies";
        private const float Near = 1e-4f;
        private const float Share = 0.35f;

        private sealed class Source : IBurningSource
        {
            public bool Burns { get; set; }
        }

        [Test]
        public void WhileItHolds_AShareOfEveryHitLands()
        {
            SealedIce ice = Sealed();
            Assert.IsTrue(ice.Holds);
            Assert.AreEqual(Share, ice.DamageShare, Near);
        }

        [Test]
        public void OnlyFireOnAChilledBody_BreaksIt()
        {
            SealedIce ice = Sealed();
            Assert.IsFalse(ice.Crack(new Source { Burns = true }, chilled: false), "fire alone");
            Assert.IsFalse(ice.Crack(null, chilled: true), "cold alone");
            Assert.IsFalse(ice.Crack(new Source(), chilled: true), "a road object that does not burn");
            Assert.IsTrue(ice.Holds);
            Assert.IsTrue(ice.Crack(new Source { Burns = true }, chilled: true), "cold and fire together");
            Assert.IsFalse(ice.Holds);
            Assert.AreEqual(1f, ice.DamageShare, Near);
        }

        [Test]
        public void Broken_ItStaysBroken_AndANewLifeIsSealedAgain()
        {
            SealedIce ice = Sealed();
            var fire = new Source { Burns = true };
            Assert.IsTrue(ice.Crack(fire, true));
            Assert.IsFalse(ice.Crack(fire, true), "it breaks once");
            ice.Reset(Spec());
            Assert.IsTrue(ice.Holds);
            ice.Reset(default);
            Assert.IsFalse(ice.Holds, "a pooled body that comes back as another kind has no ice");
            Assert.AreEqual(1f, ice.DamageShare, Near);
        }

        [Test]
        public void TheColdStaysLonger_OnlyWhileItIsSealed()
        {
            SealedIce ice = Sealed();
            Assert.AreEqual(4f, ice.ChillSeconds(2f), Near);
            ice.Crack(new Source { Burns = true }, true);
            Assert.AreEqual(2f, ice.ChillSeconds(2f), Near);
            ice.Reset(default);
            Assert.AreEqual(2f, ice.ChillSeconds(2f), Near);
        }

        [Test]
        public void TheModel_PricesTheIce_LowerWhereTheLevelSellsTheAnswer()
        {
            var rules = new BalanceRules();
            var glazed = new EnemyStats { Id = "Glazed", SealShare = Share };
            var plain = new EnemyStats { Id = "Plain" };
            LevelInput both = Level(cold: true, fire: true);
            Assert.AreEqual(1f, SealRule.HealthFactor(plain, Level(cold: false, fire: false), rules), 0f);
            Assert.AreEqual(1f, SealRule.HealthFactor(plain, both, rules), 0f);
            Assert.AreEqual(1f / Share, SealRule.HealthFactor(glazed, Level(cold: true, fire: false), rules), Near, "no fire on sale: every hit at a share");
            Assert.AreEqual(1f / Share, SealRule.HealthFactor(glazed, Level(cold: false, fire: true), rules), Near, "no cold on sale");
            Assert.AreEqual(1f + (1f / Share - 1f) * rules.SealTakenShare, SealRule.HealthFactor(glazed, both, rules), Near);
            Assert.That(rules.SealTakenShare, Is.InRange(0.1f, 0.9f), "the pair helps, and it does not work at once");
        }

        [Test]
        public void AWaveWithASealedCreature_WeighsThatMuchMore_AndEveryOtherWaveTheSame()
        {
            var rules = new BalanceRules();
            LevelInput level = Level(cold: true, fire: true);
            WaveGroup plain = Load(level, 1f, rules);
            WaveGroup glazed = Load(level, Share, rules);
            float factor = SealRule.HealthFactor(new EnemyStats { SealShare = Share }, level, rules);
            Assert.AreEqual(100f, plain.Health, 0.01f, "a creature without ice is counted as it always was");
            Assert.AreEqual(50f, plain.Armour, 0.01f);
            Assert.AreEqual(plain.Health * factor, glazed.Health, 0.01f, "body");
            Assert.AreEqual(plain.Armour * factor, glazed.Armour, 0.01f, "plate");
        }

        [Test]
        public void OnlyTheGlazeback_IsSealed_AndItIsAToughSlowShardback()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:EnemyDefinition", new[] { Enemies }))
            {
                var enemy = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                bool sealedKind = enemy.name == ProjectGenerator.GlazebackId;
                Assert.AreEqual(sealedKind, enemy.Seal.Seals, enemy.name);
                Assert.AreEqual(sealedKind ? ProjectGenerator.GlazebackSeal.DamageShare : 1f, BalanceLedger.Stats(enemy).SealShare, Near, enemy.name);
            }

            EnemyDefinition glazeback = Creature(ProjectGenerator.GlazebackId);
            EnemyDefinition shardback = Creature(ProjectGenerator.ShardbackId);
            Assert.Greater(glazeback.Seal.DamageShare, 0.25f, "a player without the pair still brings it down");
            Assert.Greater(glazeback.MaxHealth, shardback.MaxHealth);
            Assert.Greater(glazeback.Armor, shardback.Armor);
            Assert.Less(glazeback.Speed, shardback.Speed);
            Assert.Greater(glazeback.Reward, shardback.Reward);
            Assert.AreEqual(CreatureFamily.Ice, glazeback.Family);
            Assert.IsNotNull(glazeback.Art, "its model");
            Assert.AreNotSame(shardback.Art, glazeback.Art, "a look of its own");
            Assert.IsNotNull(glazeback.Voice, "its voice");
        }

        private static EnemyDefinition Creature(string id)
        {
            var enemy = AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{Enemies}/{id}.asset");
            Assert.IsNotNull(enemy, $"{id}: run ProjectGenerator.ApplyRoundC3F7");
            return enemy;
        }

        private static SealSpec Spec() => new SealSpec { DamageShare = Share, ChillFactor = 2f };

        private static SealedIce Sealed()
        {
            var ice = new SealedIce();
            ice.Reset(Spec());
            return ice;
        }

        private static LevelInput Level(bool cold, bool fire)
        {
            var level = new LevelInput();
            level.Towers.Add(new TowerStats { Id = "Cold", Chills = cold });
            level.Gadgets.Add(new GadgetStats { Id = "Fire", Burns = fire });
            return level;
        }

        private static WaveGroup Load(LevelInput level, float share, BalanceRules rules)
        {
            var enemy = new EnemyStats { Id = "Walker", Health = 100f, Armor = 50f, SealShare = share };
            var wave = new WaveSpec { Groups = { new GroupSpec { Enemy = enemy, Count = 3, Interval = 1f } } };
            return WaveLoad.Of(level, wave, new DifficultyStats(), rules).Groups[0];
        }
    }
}
