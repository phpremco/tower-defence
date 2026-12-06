using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Game.Balance;
using Game.Editor;
using Game.Enemies;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// S5 round P2 (rulings 178, 179) in data, with round B9's numbers (ruling 193) where that round moved them: the Gravemaw
    /// strikes the guns beside its road, its burrow numbers, its Medium bar at Drillhead Prime (55755) and level 20's spots, rocks and landings; the generator's own sources hold the same,
    /// so a later run writes what the assets hold.
    /// </summary>
    public sealed class RoundP2DataTests
    {
        private const string DataRoot = "Assets/_Project/Data";
        private const float Eps = 1e-4f;
        private static readonly string[] Difficulties = { "Easy", "Medium", "Hard", "Psycho" };

        private static EnemyDefinition Gravemaw => AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{DataRoot}/Enemies/Gravemaw.asset");

        private static LevelDefinition Drillhead => AssetDatabase.LoadAssetAtPath<LevelDefinition>($"{DataRoot}/Levels/Level_C1_20.asset");

        private static LevelWaves Waves => AssetDatabase.LoadAssetAtPath<LevelWaves>($"{DataRoot}/Waves/Waves_C1_20.asset");

        private static CampaignLevelSpec Spec => LevelSpecs.All.First(spec => spec.Key == "C1_20");

        // The last wave's continent boss multiplier of each difficulty, by the difficulty's name.
        private static Dictionary<string, float> FinaleMultipliers()
        {
            var found = new Dictionary<string, float>();
            foreach (DifficultyWaves set in Waves.Sets)
            {
                found[set.Difficulty.name] = set.Waves[set.Waves.Length - 1].ContinentBossHealth;
            }

            return found;
        }

        [Test]
        public void TheGravemaw_StrikesGuns_TwiceAStop_AndRestsFiveSeconds()
        {
            EnemyDefinition gravemaw = Gravemaw;
            Assert.AreEqual(56f, gravemaw.GunDamage, Eps, "round B9: a quarter harder");
            Assert.AreEqual(2, gravemaw.GunStrikes);
            Assert.AreEqual(1.6f, gravemaw.GunStrikeInterval, Eps);
            Assert.AreEqual(5f, gravemaw.StrikeRest, Eps);
            Assert.AreEqual(3.2f, gravemaw.StopSeconds, Eps);
            Assert.AreEqual(0.8f, gravemaw.StrikeWindUp, Eps, "the first blow 0.8 s after it stops, the second 1.6 s later");
            Assert.IsFalse(gravemaw.Flies);
            Assert.AreEqual(110f, gravemaw.BlockadeDamage, Eps, "gates and base as before");
            Assert.AreEqual(1.4f, gravemaw.AttackInterval, Eps);
            Assert.AreEqual(18f, gravemaw.Boss.Climb.GateWeightDamage, Eps);
            Assert.AreEqual(0.55f, gravemaw.Speed, Eps);
        }

        [Test]
        public void TheGravemaw_KeepsItsBodyArmourAndReward()
        {
            EnemyDefinition gravemaw = Gravemaw;
            // Round B9 (ruling 193): the same book sum, 40% of it armour.
            Assert.AreEqual(23895f, gravemaw.MaxHealth, Eps);
            Assert.AreEqual(15930f, gravemaw.Armor, Eps);
            Assert.AreEqual(6965, gravemaw.Reward);
            CollectionAssert.AreEqual(new[] { 0.75f, 0.5f, 0.25f }, gravemaw.Boss.Burrow.Thresholds);
        }

        [Test]
        public void TheGravemawsBurrowNumbers_AreTheNewOnes()
        {
            BurrowPower power = Gravemaw.Boss.Burrow;
            Assert.AreEqual(4f, power.MinAhead, Eps);
            // TEST FIX (ruling 206): the same points on the x2.5 bar of ruling 205.
            Assert.AreEqual(0.042f, power.WindowBreakShare, Eps, "ruling 206: the same points on a bar two and a half times as long");
            Assert.AreEqual(22f, power.MaxAhead, Eps, "as before");
            Assert.AreEqual(4, power.BreakSteps, "as before");
            Assert.AreEqual(3f, power.GateClearance, Eps, "as before");
            Assert.AreEqual(4f, power.SpotThrowReach, Eps, "as before");
        }

        [Test]
        // TEST FIX (ruling 205): x2.5 of the multipliers before round B9.
        public void Level20_MediumBossBar_Is39825_TheOthersInTheOldRatio()
        {
            Dictionary<string, float> stored = FinaleMultipliers();
            float[] want = { 0.75f, 1f, 1f, 1.5f };
            for (int i = 0; i < Difficulties.Length; i++)
            {
                Assert.AreEqual(want[i], stored[Difficulties[i]], Eps, Difficulties[i] + ": stored");
                Assert.AreEqual(want[i], LevelSpecs.DrillFinaleBoss[i], Eps, Difficulties[i] + ": the spec");
            }

            Assert.AreEqual(39825f, (Gravemaw.MaxHealth + Gravemaw.Armor) * stored["Medium"], 0.5f);
        }

        [Test]
        public void Level20_ItsSpotsRocksAndLandings_AreTheAgreedOnes()
        {
            LevelDefinition level = Drillhead;
            CollectionAssert.AreEqual(new[] { new Vector2Int(6, 15), new Vector2Int(10, 22), new Vector2Int(18, 20) }, level.BurrowSpots);
            CollectionAssert.AreEqual(new[] { new Vector2(4f, 14.5f), new Vector2(8.3f, 24.3f), new Vector2(17.5f, 24f) }, level.BurrowRocks);
            BurrowPower power = Gravemaw.Boss.Burrow;
            var landings = new BurrowLandings(level, power.SpotBesideRoad, power.GateClearance);
            CollectionAssert.AreEqual(new[] { 14f, 24f, 33f }, landings.All.Select(l => Mathf.Round(l.Progress)).ToArray());
            var gates = new List<float>();
            for (float at = landings.NextGateAfter(-1f); !float.IsPositiveInfinity(at); at = landings.NextGateAfter(at))
            {
                gates.Add(at);
            }

            Assert.AreEqual(3, gates.Count);
            foreach (BurrowLanding landing in landings.All)
            {
                Assert.IsTrue(landing.Rock.HasValue, $"spot {landing.Spot}: out of its rock");
                Assert.Less(landing.Progress, landings.LastGateProgress, $"spot {landing.Spot}: none beyond the last gate");
                foreach (float gate in gates)
                {
                    Assert.GreaterOrEqual(Mathf.Abs(landing.Progress - gate), power.GateClearance - 1e-3f, $"spot {landing.Spot}: clear of the gate at {gate}");
                }
            }

            var errors = new List<string>();
            Assert.IsTrue(LevelValidator.Validate(level, errors), string.Join("\n", errors));
        }

        [Test]
        public void TheGeneratorsOwnNumbers_AreTheAssets()
        {
            EnemyDefinition gravemaw = Gravemaw;
            Assert.AreEqual(ProjectGenerator.GravemawGunBlow, gravemaw.AttackDamage, Eps);
            Assert.AreEqual(ProjectGenerator.GravemawGunStrikes, gravemaw.GunStrikes);
            Assert.AreEqual(ProjectGenerator.GravemawGunStrikeInterval, gravemaw.GunStrikeInterval, Eps);
            Assert.AreEqual(ProjectGenerator.GravemawStrikeRest, gravemaw.StrikeRest, Eps);
            Assert.AreEqual(ProjectGenerator.GravemawMinAhead, gravemaw.Boss.Burrow.MinAhead, Eps);
            Assert.AreEqual(ProjectGenerator.GravemawWindowBreakShare, gravemaw.Boss.Burrow.WindowBreakShare, Eps);
            var rows = (System.Array)typeof(ProjectGenerator).GetField("WalkerStrikes", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
            var row = rows.Cast<(string Id, int Strikes, float Damage, float RestSeconds, float Interval, float WindUp)>().Single(r => r.Id == "Gravemaw");
            Assert.AreEqual(gravemaw.GunStrikes, row.Strikes, "the strikes row");
            Assert.AreEqual(gravemaw.StrikeRest, row.RestSeconds, Eps);
            Assert.AreEqual(gravemaw.GunStrikeInterval, row.Interval, Eps);

            Dictionary<string, float> stored = FinaleMultipliers();
            for (int i = 0; i < Difficulties.Length; i++)
            {
                Assert.AreEqual(LevelSpecs.DrillFinaleBoss[i], stored[Difficulties[i]], Eps, Difficulties[i]);
            }

            CampaignLevelSpec spec = Spec;
            LevelDefinition level = Drillhead;
            CollectionAssert.AreEqual(spec.BossSpots.Select(c => new Vector2Int(c.X, c.Y)).ToArray(), level.BurrowSpots, "the spec's spots");
            CollectionAssert.AreEqual(spec.BossRocks.Select(r => new Vector2(r[0], r[1])).ToArray(), level.BurrowRocks, "the spec's rocks");
        }
    }
}
