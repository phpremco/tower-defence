using System.Collections.Generic;
using Game.Balance;
using Game.Combat;
using Game.Core;
using Game.Editor;
using Game.Enemies;
using Game.Levels;
using Game.Towers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Round C3-F5: the Storm Flak (Flak Turret and Tesla Coil). It strikes one flyer and jumps on, never bursts and never
    /// touches what only walks; in its role it is worth a quarter to a third more than its parents' coins, on one big flyer
    /// less than them; the ledger, the route walk, the bot's strategies and the planner read it as a gun of the sky, and
    /// every term they gained is exactly one for a gun that does not jump.
    /// </summary>
    public sealed class RoundC3F5Tests
    {
        private const string TowerFolder = "Assets/_Project/Data/Towers";
        private const string EnemyFolder = "Assets/_Project/Data/Enemies";
        private const float Near = 0.0001f;
        private static readonly float[] HealthLadder = { 0.75f, 1f, 1.5f, 2.25f };

        private static TowerDefinition Gun(string id) => AssetDatabase.LoadAssetAtPath<TowerDefinition>($"{TowerFolder}/{id}.asset");

        private static EnemyDefinition Creature(string id) => AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{EnemyFolder}/{id}.asset");

        private static RoleMatrix.Source At(string id, int level) => RoleMatrix.Towers(RoleMatrix.Rules(), level).Find(s => s.Id == id);

        // ---- the gun ---------------------------------------------------------------------------------------------------

        [Test]
        public void ItAimsUpOnly_DoesNotBurst_AndLandsInFullInTheSky_ButNotOnArmour()
        {
            TowerDefinition gun = Gun(ProjectGenerator.StormFlakId);
            Assert.AreEqual(TargetLayers.Air, gun.Targets);
            Assert.AreEqual(0f, gun.SplashRadius);
            Assert.IsNull(gun.EffectProblem());
            Assert.AreEqual(DamageType.Arc, gun.DamageType);
            Assert.AreEqual(1f, gun.Profile.Air, Near);
            Assert.AreEqual(Gun("Tesla").Profile.Armour, gun.Profile.Armour, Near, "on armour it is the arc it carries");
            Assert.Less(Gun("Tesla").Profile.Air, 1f, "the exception is the Storm Flak's alone");
            Assert.AreEqual(Gun("Rocket").GetLevel(0).Range, gun.GetLevel(0).Range, Near, "it reaches as far as the Flak");
            for (int level = 1; level <= gun.MaxLevelIndex; level++)
            {
                Assert.Greater(gun.EffectAt(level).Jumps, gun.EffectAt(level - 1).Jumps);
            }
        }

        [Test]
        public void OnFlocks_ItIsWorthMoreThanItsParentsCoins_AndOnOneBigFlyerLess()
        {
            float tight = Worth("Frostbat", 10, 0.45f);
            float wing = Worth("Skyray", 4, 0.8f);
            float strungOut = Worth("Skyray", 8, 1.04f);
            Assert.That((tight + wing + strungOut) / 3f, Is.InRange(1.2f, 1.35f), "ruling 278, over its three flocks");
            Assert.Greater(strungOut, tight, "it is made for the gaps a burst does not cross");
            Assert.Less(Worth("Skyray", 1, 1f), 1f, "one flyer");
            Assert.Less(Worth("SkySovereign", 1, 1f), 0.75f, "one big plated flyer");
            Assert.Less(Worth("StormMatriarch", 1, 1f), 0.75f, "one big plated flyer");
        }

        // As RoundC3A2Tests.Worth, with a parent that cannot aim up counted for nothing; the mean over the three levels.
        private static float Worth(string creature, int count, float spacing)
        {
            EnemyDefinition enemy = Creature(creature);
            var fight = new RoleScenario { Enemy = creature, Count = count, Spacing = spacing, Moving = true };
            float Rate(RoleMatrix.Source gun)
            {
                float sum = 0f;
                foreach (float health in HealthLadder)
                {
                    float seconds = RoleMatrix.ClearSeconds(gun, fight, enemy, health, RoleMatrix.Boost.None);
                    sum += float.IsInfinity(seconds) ? 0f : health / seconds;
                }

                return sum;
            }

            float best = 0f;
            for (int a = 0; a < TowerDefinition.LevelCount; a++)
            {
                for (int b = 0; b < TowerDefinition.LevelCount; b++)
                {
                    RoleMatrix.Source flak = At("Rocket", a);
                    RoleMatrix.Source tesla = At("Tesla", b);
                    best = Mathf.Max(best, (Rate(flak) + Rate(tesla)) / (flak.Coins + tesla.Coins));
                }
            }

            float mean = 0f;
            for (int level = 0; level < TowerDefinition.LevelCount; level++)
            {
                RoleMatrix.Source own = At(ProjectGenerator.StormFlakId, level);
                mean += Rate(own) / own.Coins / best / TowerDefinition.LevelCount;
            }

            return mean;
        }

        // ---- the models, in plain numbers ------------------------------------------------------------------------------

        [Test]
        public void TheLedger_CountsTheJumps_InTheSky_AndAPlainGunReadsAsBefore()
        {
            WaveLoad flock = Load(Flyer());
            SpotCover cover = SpotCover.Ideal(5.5f);
            float Air(TowerStats gun) => Ledger.Capacity(new LevelInput(), flock, BalanceRules.Default, gun, 0, cover).Air;
            TowerStats storm = Sky(4);
            Assert.Greater(Air(storm), Air(Sky(0)));
            Assert.AreEqual(Air(Sky(0)) * ShotEffectRule.Chain(storm, 0, flock.AirDensity, flock.AirCount), Air(storm), Air(storm) * Near);
            TowerStats plain = Sky(0);
            plain.JumpRadius = 0f;
            plain.JumpShare = 0f;
            Assert.AreEqual(Air(plain), Air(Sky(0)), "without a jump the terms are exactly one");
        }

        [Test]
        public void TheLedger_GivesItNothingOnTheRoad_ButTheCreaturesThatFloatOnBothLayers()
        {
            SpotCover cover = SpotCover.Ideal(5.5f);
            float Stream(WaveLoad load) => Ledger.Capacity(new LevelInput(), load, BalanceRules.Default, Sky(4), 0, cover).Stream;
            Assert.AreEqual(0f, Stream(Load(Walker())));
            WaveLoad wisps = Load(Wisp());
            WaveLoad mixed = Load(Wisp(), Walker());
            Assert.Greater(Stream(wisps), 0f);
            Assert.Less(mixed.StreamShareFor(Layer.Air), 1f);
            Assert.AreEqual(1f, ShotEffectRule.Chain(Sky(4), 0, mixed.GroundDensity * 0f, mixed.GroundCount * 0f), "a chain with nobody it can reach");
            Assert.IsFalse(float.IsNaN(Stream(Load(Walker()))));
        }

        [Test]
        public void TheStrategies_CountAStandingMergedSkyGun_AgainstARaid_ThoughNobodyCanBuyIt()
        {
            TowerStats merged = Sky(4).AsMerged(1f);
            var level = new LevelInput { Towers = new List<TowerStats> { Sky(0), merged } };
            var standing = new List<(int Tower, int Level, Cell Cell)> { (1, 0, new Cell(5, 5)) };
            WaveLoad flock = Load(Flyer());
            float with = StrategyExecutor.Pressure(level, flock, BalanceRules.Default, standing, new List<int> { 0 }).Air;
            float without = StrategyExecutor.Pressure(level, flock, BalanceRules.Default, new List<(int, int, Cell)>(), new List<int> { 0 }).Air;
            Assert.IsFalse(merged.IsGun, "the list of sky guns on sale leaves it out");
            Assert.Less(with, without);

            TowerStats onTheGround = Sky(4).AsMerged(1f);
            onTheGround.Targets = Layer.Ground | Layer.Air;
            level.Towers[1] = onTheGround;
            Assert.AreEqual(without, StrategyExecutor.Pressure(level, flock, BalanceRules.Default, standing, new List<int> { 0 }).Air, "a merged gun of both layers counts as it did");
        }

        [Test]
        public void TheInputHash_MovesForTheAirShareOfAMergedSkyGun_AndNotForOneThatAimsDown()
        {
            Assert.AreNotEqual(Hash(Layer.Air, 0.4f), Hash(Layer.Air, 1f));
            Assert.AreEqual(Hash(Layer.Ground, 0.4f), Hash(Layer.Ground, 1f), "every stored hash without a merged sky gun stays");
        }

        private static string Hash(int targets, float airFactor)
        {
            TowerStats result = Sky(4);
            result.Targets = targets;
            result.AirFactor = airFactor;
            var model = new CampaignModel();
            model.Levels.Add(new CampaignLevel { Key = "A" });
            var facts = new LevelFacts { Key = "A" };
            facts.Merges.Add(new MergeStats { Id = "M", First = "A", Second = "B", Result = result, Cost = 100 });
            model.Facts.Add(facts);
            return InputHash.Of(model);
        }

        private static TowerStats Sky(int jumps)
        {
            var level = new TowerLevelStats(100, 32f, 5.5f, 0.5f) { Jumps = jumps };
            return new TowerStats { Id = "Sky" + jumps, Targets = Layer.Air, JumpRadius = 1.6f, JumpShare = 0.9f, Levels = new[] { level } };
        }

        private static EnemyStats Flyer() => new EnemyStats { Id = "Bat", Health = 60f, Speed = 1.4f, Flies = true, Layer = Layer.Air, BlockadeDamage = 2f, AttackInterval = 1f };

        private static EnemyStats Wisp() => new EnemyStats { Id = "Wisp", Health = 60f, Speed = 1.2f, Layer = Layer.Ground | Layer.Air, BlockadeDamage = 2f, AttackInterval = 1f };

        private static EnemyStats Walker() => new EnemyStats { Id = "Walker", Health = 100f, Speed = 1f, BlockadeDamage = 5f, AttackInterval = 1f };

        private static WaveLoad Load(params EnemyStats[] kinds)
        {
            var level = new LevelInput();
            level.Shape.Lanes.Add(new LevelShape.Lane { PathIndex = 0, Length = 60f, TrunkShare = 1f });
            var wave = new WaveSpec();
            foreach (EnemyStats kind in kinds)
            {
                wave.Groups.Add(new GroupSpec { Enemy = kind, Count = 10, Interval = 0.5f });
            }

            return WaveLoad.Of(level, wave, new DifficultyStats(), BalanceRules.Default);
        }
    }
}
