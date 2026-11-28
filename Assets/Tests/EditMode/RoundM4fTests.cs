using Game.Balance;
using Game.Core;
using Game.Drones;
using Game.Economy;
using Game.Enemies;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// S5 round M4f (2026-11-28, Remco's playtest of Ironback Pass): the Crystal Warlord swings its sword at what bars
    /// its way and its plate grows back as a share of itself, and the additive glow cards wear a shader of their own
    /// that adds no fog. Round M5b put the harvest drone's cap back (M4f had read Remco's words the wrong way round):
    /// the drone has a limit, the money it brings home has none.
    /// </summary>
    public sealed class RoundM4fTests
    {
        private const string DataRoot = "Assets/_Project/Data";
        // A pulse of regrowth is at least this share of the plate, or nobody sees it grow.
        private const float LeastRegrowShare = 0.1f;
        private const int HarvesterBays = 2;
        private const int ManyWaves = 400;

        private static DroneDefinition Drone(string id) => AssetDatabase.LoadAssetAtPath<DroneDefinition>($"{DataRoot}/Drones/{id}.asset");

        private static LevelContext Context()
        {
            var medium = AssetDatabase.LoadAssetAtPath<DifficultyProfile>($"{DataRoot}/Difficulty/Medium.asset");
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>($"{DataRoot}/Levels/Level_C1_03.asset");
            return new LevelContext(level, medium, new Wallet(0, false), null, null, null, null, null, null, null, 16, false);
        }

        // Remco 2026-11-28: harvest drone keeps its cap; harvested money has no limit.
        [Test]
        public void TheHarvestDrone_KeepsItsCap()
        {
            DroneDefinition harvest = Drone("HarvestDrone");
            Assert.AreEqual(HarvesterBays, harvest.MaxActive, "the harvest drone's bays, as before round M4f");

            LevelContext context = Context();
            Assert.AreEqual(HarvesterBays, context.MaxDrones(harvest), "no upgrade bought: the drone's own bays");
            context.DroneEnergy.Add(harvest.EnergyCost);
            context.SetActiveDrones(harvest, HarvesterBays - 1);
            Assert.IsTrue(context.CanLaunch(harvest), "a bay free and the energy there");
            context.SetActiveDrones(harvest, HarvesterBays);
            Assert.IsFalse(context.CanLaunch(harvest), "every harvest bay taken, however much energy there is");

            var extra = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>($"{DataRoot}/Upgrades/HarvestDrone_Count.asset");
            Assert.IsNotNull(extra, "the upgrade that adds a harvester");
            Assert.AreEqual(UpgradeTarget.DroneCount, extra.Target);
            Assert.AreEqual(harvest.name, extra.DroneId);
        }

        // Remco 2026-11-28: harvest drone keeps its cap; harvested money has no limit.
        [Test]
        public void HarvestedMoney_HasNoLimit()
        {
            var rules = BalanceRules.Default;
            var level = new LevelInput { StartingMoney = 0, MineCount = 3, Harvest = true };
            int late = Ledger.MoneyAt(level, ManyWaves, ManyWaves, 0f, rules);
            int emptiedOnce = Ledger.MoneyAt(level, (int)(ManyWaves * rules.MineDepletionShare) + rules.MinesOpenFromWave, ManyWaves, 0f, rules);
            Assert.AreEqual(level.MineCount * rules.MineYield, emptiedOnce, "the pace: a node's yield over this share of the waves");
            Assert.Greater(late, emptiedOnce, "and the ore keeps coming after the wave the nodes used to be empty");
            Assert.IsNull(typeof(LevelDefinition).GetField("_mineStock", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic), "a level holds no ore stock");
        }

        [Test]
        public void TheCrystalWarlord_SwingsItsSword_AtEveryBlow()
        {
            var warlord = AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{DataRoot}/Enemies/CrystalWarlord.asset");
            int strike = warlord.Art.IndexOf(ModelClipRole.Attack);
            int sweep = warlord.Art.IndexOfTrigger("Pulse");
            Assert.GreaterOrEqual(strike, 0, "without a strike clip it stands at a gate with the sword at its side");
            Assert.GreaterOrEqual(sweep, 0, "the sweep power keeps its clip");
            Assert.AreSame(warlord.Art.Clips[sweep].Clip, warlord.Art.Clips[strike].Clip, "the blow is the sword's swing");
            Assert.Greater(warlord.Art.Clips[strike].EventSeconds, 0f, "the swing has a hit frame");
        }

        [Test]
        public void TheCrystalWarlordsPlate_GrowsBackAShareWorthSeeing()
        {
            var warlord = AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{DataRoot}/Enemies/CrystalWarlord.asset");
            float perPulse = 0f;
            bool volley = false;
            bool sweep = false;
            foreach (BossAbilityDefinition ability in warlord.Abilities)
            {
                perPulse += ability.Kind == BossAbilityKind.Regrow ? ability.Damage : 0f;
                volley |= ability.Kind == BossAbilityKind.Volley;
                sweep |= ability.Kind == BossAbilityKind.Pulse;
            }

            Assert.GreaterOrEqual(perPulse / warlord.Armor, LeastRegrowShare, "one pulse of regrowth against the plate as defined");
            Assert.IsTrue(volley && sweep, "the shard volley stands beside the sword sweep, not in its place");
        }

        [Test]
        public void AdditiveCards_WearTheirOwnShader_NotTheLitOne()
        {
            Assert.IsNotNull(Shader.Find(GlowDecal.AdditiveShaderName), "the shader is in the project");
            Material material = GlowDecal.Additive(Texture2D.whiteTexture, Color.white);
            try
            {
                // The lit shader set to additive mixed the fog colour into the card: a pale square round every effect.
                Assert.AreEqual(GlowDecal.AdditiveShaderName, material.shader.name);
                Assert.AreSame(Texture2D.whiteTexture, material.GetTexture("_EmissionMap"));
            }
            finally
            {
                Object.DestroyImmediate(material);
            }
        }
    }
}
