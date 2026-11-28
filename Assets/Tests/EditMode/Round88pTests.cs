using Game.Balance;
using Game.Enemies;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Round 88p. Remco on Shard Ridge Hard: "a bit easy on hard ... give the rock creatures and the bosses a bit more
    /// HP": Hard's level bosses carry more (<see cref="BalanceRules.BossDifficulty"/>) and Hard's plated creatures
    /// that are no boss walk in with their own factor (<see cref="BalanceRules.PlatedHealth"/>), which the ledger
    /// reads as the spawner does. And the look of a blow on a gun: warm strike colours in data, a body that moves.
    /// </summary>
    public sealed class Round88pTests
    {
        private const string EnemyFolder = "Assets/_Project/Data/Enemies";
        private const string CampaignPath = "Assets/_Project/Data/Levels/CampaignCatalog.asset";
        private const int Hard = 2;
        private const float HardPlated = 1.3f;
        private const float HardBoss = 1.22f;
        private const float MainLength = 40f;

        private static CampaignCatalog Catalog => AssetDatabase.LoadAssetAtPath<CampaignCatalog>(CampaignPath);

        private static EnemyDefinition Enemy(string id) => AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{EnemyFolder}/{id}.asset");

        [Test]
        public void HardBosses_CarryMore_AndNoOtherDifficultyMoved()
        {
            BalanceRules rules = BalanceRules.Default;
            Assert.AreEqual(0.7f, rules.BossDifficultyFor(0), 0.0001f, "Easy");
            Assert.AreEqual(1f, rules.BossDifficultyFor(1), 0.0001f, "Medium");
            Assert.AreEqual(HardBoss, rules.BossDifficultyFor(Hard), 0.0001f, "Hard");
            Assert.AreEqual(1.8f, rules.BossDifficultyFor(3), 0.0001f, "Psycho");
        }

        [Test]
        public void PlatedHealth_IsHardsAlone_InTheRulesAndOnTheProfiles()
        {
            BalanceRules rules = BalanceRules.Default;
            CampaignCatalog catalog = Catalog;
            for (int d = 0; d < catalog.Difficulties.Count; d++)
            {
                float expected = d == Hard ? HardPlated : 1f;
                Assert.AreEqual(expected, rules.PlatedHealthFor(d), 0.0001f, $"the rule, difficulty {d}");
                Assert.AreEqual(expected, catalog.Difficulties[d].PlatedHealth, 0.0001f, $"the profile {catalog.Difficulties[d].name} (run the solve stage: ApplyWaves.cs)");
            }
        }

        [Test]
        public void PlatedHealth_ReachesArmouredCreaturesThatAreNoBoss_AndNothingElse()
        {
            DifficultyProfile hard = Catalog.Difficulties[Hard];
            Assert.AreEqual(HardPlated, hard.PlatedHealthFor(Enemy("Cragback")), 0.0001f, "a plated walker");
            Assert.AreEqual(HardPlated, hard.PlatedHealthFor(Enemy("Shardback")), 0.0001f, "a plated walker");
            Assert.AreEqual(1f, hard.PlatedHealthFor(Enemy("Skitter")), 0.0001f, "bare flesh");
            Assert.AreEqual(1f, hard.PlatedHealthFor(Enemy("BroodMother")), 0.0001f, "a level boss has its own formula");
            Assert.AreEqual(1f, hard.PlatedHealthFor(Enemy("CrystalWarlord")), 0.0001f, "a plated boss is a boss");
        }

        [Test]
        public void TheModelReadsThePlatedFactor_AsTheSpawnerDoes_ForEveryCreatureAndDifficulty()
        {
            CampaignCatalog catalog = Catalog;
            int plated = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:EnemyDefinition", new[] { EnemyFolder }))
            {
                var enemy = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                EnemyStats stats = BalanceLedger.Stats(enemy);
                for (int d = 0; d < catalog.Difficulties.Count; d++)
                {
                    DifficultyProfile profile = catalog.Difficulties[d];
                    float game = profile.PlatedHealthFor(enemy);
                    Assert.AreEqual(game, BalanceLedger.Stats(profile, d).PlatedFor(stats), 0.0001f, $"{enemy.name} on {profile.name}: model and game disagree");
                    plated += game > 1f ? 1 : 0;
                }
            }

            Assert.Greater(plated, 0, "no creature takes the factor at all");
        }

        [Test]
        public void TheLedgersLoad_CarriesThePlatedFactor_OnBodyAndArmour()
        {
            var crag = new EnemyStats { Id = "Plated", Health = 60f, Armor = 160f, Speed = 0.6f };
            var bare = new EnemyStats { Id = "Bare", Health = 60f, Speed = 0.6f };
            var boss = new EnemyStats { Id = "Boss", Health = 600f, Armor = 300f, Speed = 0.6f, IsBoss = true };
            var hard = new DifficultyStats { PlatedHealth = HardPlated };

            WaveLoad plain = Load(crag, new DifficultyStats());
            WaveLoad tough = Load(crag, hard);
            Assert.AreEqual(plain.StreamHealth * HardPlated, tough.StreamHealth, 0.01f, "body plus armour");
            Assert.AreEqual(plain.Groups[0].Armour * HardPlated, tough.Groups[0].Armour, 0.01f, "the armour pool");
            Assert.AreEqual(plain.Groups[0].Health * HardPlated, tough.Groups[0].Health, 0.01f, "the body");
            Assert.AreEqual(Load(bare, new DifficultyStats()).StreamHealth, Load(bare, hard).StreamHealth, 0.01f, "bare flesh is untouched");
            Assert.AreEqual(Load(boss, new DifficultyStats()).BossHealth, Load(boss, hard).BossHealth, 0.01f, "a boss is untouched");
        }

        [Test]
        public void EveryCreatureStrikesInAWarmColour_NeverTheColonysTealOrBlue()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:EnemyDefinition", new[] { EnemyFolder }))
            {
                var enemy = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.IsTrue(EnemyDefinition.IsAlienWarm(enemy.StrikeColor), $"{enemy.name} strikes in {enemy.StrikeColor}");
            }

            Assert.IsFalse(EnemyDefinition.IsAlienWarm(new Color(0.4f, 0.95f, 1f)), "the Skyray's teal accent, which the first version struck in");
            Assert.AreEqual(StrikeStyle.Slam, Enemy("Cragback").StrikeStyle);
            Assert.AreEqual(StrikeStyle.Lash, Enemy("Skyray").StrikeStyle);
            Assert.AreEqual(StrikeStyle.Volley, Enemy("Shardback").StrikeStyle);
        }

        [Test]
        public void AStrikingBody_PullsBackFromItsTarget_ThenGoesOutAtIt()
        {
            foreach (StrikeStyle style in new[] { StrikeStyle.Lunge, StrikeStyle.Slam, StrikeStyle.Lash })
            {
                StrikePose pose = StrikePose.For(style);
                Assert.Less(pose.Along(1f, 0f), -0.1f, $"{style}: pulled back, in body lengths");
                Assert.Greater(pose.Along(0f, 1f), 0.15f, $"{style}: out at the gun");
            }

            Assert.GreaterOrEqual(StrikePose.For(StrikeStyle.Lunge).Along(0f, 1f), 0.3f, "a lunge reaches about a third of the body");
            Assert.Less(StrikePose.For(StrikeStyle.Volley).Along(0f, 1f), 0f, "a volley kicks its shooter back");
        }

        private static WaveLoad Load(EnemyStats enemy, DifficultyStats difficulty)
        {
            var level = new LevelInput();
            level.Shape.Lanes.Add(new LevelShape.Lane { PathIndex = 0, Length = MainLength, TrunkShare = 1f });
            var wave = new WaveSpec();
            wave.Groups.Add(new GroupSpec { Enemy = enemy, Count = enemy.IsBoss ? 1 : 4 });
            return WaveLoad.Of(level, wave, difficulty, BalanceRules.Default);
        }
    }
}
