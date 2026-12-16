using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.Editor;
using Game.Enemies;
using Game.Levels;
using Game.Towers;
using NUnit.Framework;
using UnityEditor;
using static System.FormattableString;

namespace Game.Tests
{
    /// <summary>
    /// Round C3-F3: the two merged guns of Northern Crown. The effect is data of the gun and neutral for every other one; a
    /// slug lands twice on a chilled body only, a jump strikes each creature once and stops at its reach; each gun beats its
    /// two parents together in the fight it is made for and is not the best per coin in every row; its steps keep the
    /// upgrade rule; it has no upgrades of its own; and the proof map that offers both passes the validator.
    /// </summary>
    public sealed class RoundC3F3Tests
    {
        private const string TowerFolder = "Assets/_Project/Data/Towers";
        private const string UpgradesPath = "Assets/_Project/Data/Upgrades/UpgradeCatalog.asset";
        private const string CodexPath = "Assets/_Project/Data/Levels/CodexCatalog.asset";
        private const float Tolerance = 0.001f;
        private const float BigBody = 1000f;
        private const float Hit = 10f;

        private static readonly string[] Merged = { ProjectGenerator.ShatterId, ProjectGenerator.ArcLaserId, ProjectGenerator.StormFlakId };

        private static TowerDefinition Tower(string id) => AssetDatabase.LoadAssetAtPath<TowerDefinition>($"{TowerFolder}/{id}.asset");

        private static RoleFight.Body Body(float health) => new RoleFight.Body { Health = health, Layer = TargetLayers.Ground };

        private static float Seconds(ShotEffect effect, float chillSeconds, float body, int count, float spacing) =>
            RoleFight.ClearSeconds(new RoleFight.Shooter { Damage = Hit, Interval = 1f, Profile = DamageProfile.Full, Effect = effect, ChillSeconds = chillSeconds }, Body(body), count, spacing);

        private static RoleMatrix.Source Source(string id, int level) => RoleMatrix.Towers(RoleMatrix.Rules(), level).Find(s => s.Id == id);

        [Test]
        public void EveryGunTheParityTableLeavesOutForItsEffect_IsHeldHere()
        {
            // Ruling 273: TowerParityTests skips a gun whose first level jumps or breaks a chill. Whoever is skipped there
            // stands in Merged, whose tests below compare it with its two parents, so no later merged gun slips through both.
            var compared = new List<string>();
            foreach (TestCaseAttribute fight in typeof(RoundC3F3Tests).GetMethod(nameof(InItsOwnFight_AMergedGun_IsWorthMoreThanItsCoins_OverItsTwoParents)).GetCustomAttributes(typeof(TestCaseAttribute), false))
            {
                compared.Add((string)fight.Arguments[0]);
            }

            int skipped = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:TowerDefinition", new[] { TowerFolder }))
            {
                var tower = AssetDatabase.LoadAssetAtPath<TowerDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                ShotEffect effect = tower.EffectAt(0);
                if (effect.ChilledFactor > 1f || effect.Jumps > 0)
                {
                    skipped++;
                    Assert.Contains(tower.Id, Merged, tower.name + " is left out of the parity table and held by no test");
                    Assert.Contains(tower.Id, compared, tower.name + " is left out of the parity table and never compared with its parents");
                }
            }

            Assert.AreEqual(Merged.Length, skipped);
        }

        [Test]
        public void EveryOtherGun_HasNoEffect()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:TowerDefinition", new[] { TowerFolder }))
            {
                var tower = AssetDatabase.LoadAssetAtPath<TowerDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.IsNull(tower.EffectProblem(), tower.name);
                if (System.Array.IndexOf(Merged, tower.name) >= 0)
                {
                    continue;
                }

                for (int level = 0; level <= tower.MaxLevelIndex; level++)
                {
                    ShotEffect effect = tower.EffectAt(level);
                    Assert.AreEqual(1f, effect.ChilledFactor, tower.name);
                    Assert.AreEqual(0, effect.Jumps, tower.name);
                    Assert.IsEmpty(EffectRead.Label(tower, level), tower.name);
                }
            }
        }

        [Test]
        public void ASlug_LandsTwice_OnlyOnAChilledBody()
        {
            var effect = new ShotEffect(2f, 0, 0f, 0f);
            var body = new RoleFighter(BigBody, 0f, TargetLayers.Ground, CreatureFamily.None, 0f, 0f, 0f, 0f);
            Assert.AreEqual(1f, effect.FactorOn(body), "a warm body takes the slug once");
            Hits.Chill(body, 1f, 2f, DamageProfile.Full);
            Assert.AreEqual(1f, effect.FactorOn(body), "a hit that does not slow does not chill");
            Hits.Chill(body, 0.5f, 2f, DamageProfile.Full);
            Assert.AreEqual(2f, effect.FactorOn(body));
            Assert.AreEqual(1f, ShotEffect.None.FactorOn(body), "any other gun's hit is worth the same on a chilled body");
        }

        [Test]
        public void ItsOwnCold_BreaksTheSecondSlug_OnlyWhenItOutlastsTheReload()
        {
            // Ten hits of ten on a hundred; with the cold holding: ten, then twenty each.
            Assert.AreEqual(10f, Seconds(ShotEffect.None, 0f, 100f, 1, 1f), Tolerance);
            Assert.AreEqual(6f, Seconds(new ShotEffect(2f, 0, 0f, 0f), 1.2f, 100f, 1, 1f), 1f + Tolerance);
            Assert.AreEqual(10f, Seconds(new ShotEffect(2f, 0, 0f, 0f), 0.5f, 100f, 1, 1f), 1f + Tolerance);
            TowerDefinition shatter = Tower(ProjectGenerator.ShatterId);
            Assert.Greater(shatter.SlowSeconds, shatter.GetLevel(0).FireInterval, "the Shatter's cold outlasts its own reload");
        }

        [Test]
        public void AJump_StrikesEachCreatureOnce_AndStopsAtItsReach()
        {
            var effect = new ShotEffect(1f, 3, 2f, 1f);
            Assert.AreEqual(1f, Seconds(effect, 0f, Hit, 4, 1.5f), Tolerance, "one shot and three jumps take four creatures");
            Assert.AreEqual(2f, Seconds(effect, 0f, Hit, 5, 1.5f), Tolerance, "the fifth is out of jumps");
            Assert.AreEqual(4f, Seconds(effect, 0f, Hit, 4, 2.5f), Tolerance, "a gap wider than the reach stops the chain");
            Assert.AreEqual(Seconds(ShotEffect.None, 0f, 100f, 1, 1f), Seconds(effect, 0f, 100f, 1, 1f), Tolerance, "on one creature it is a plain shot");
        }

        // The two fights the story names: heavy creatures for the Shatter, long streams for the Arc Laser. Both parents fire at once.
        [TestCase(ProjectGenerator.ShatterId, "Railgun", "Cryo", EnemyTraits.Tough)]
        [TestCase(ProjectGenerator.ArcLaserId, "Laser", "Tesla", EnemyTraits.Swarm)]
        [TestCase(ProjectGenerator.StormFlakId, "Rocket", "Tesla", EnemyTraits.Airborne)]
        public void InItsOwnFight_AMergedGun_IsWorthMoreThanItsCoins_OverItsTwoParents(string id, string first, string second, EnemyTraits trait)
        {
            CombatRules rules = RoleMatrix.Rules();
            RoleScenario fight = System.Array.Find(new List<RoleScenario>(rules.Scenarios).ToArray(), s => s.Trait == trait);
            EnemyDefinition enemy = RoleMatrix.Enemy(fight.Enemy);
            for (int level = 0; level < 3; level++)
            {
                float Rate(string gun) => 1f / RoleMatrix.ClearSeconds(Source(gun, level), fight, enemy, 1f, RoleMatrix.Boost.None);
                float pair = Rate(first) + Rate(second);
                float coins = Source(id, level).Coins / (float)(Source(first, level).Coins + Source(second, level).Coins);
                Assert.Greater(Rate(id) / pair, coins, Invariant($"{id} level {level + 1}: {Rate(id) / pair:0.00} times its parents for {coins:0.00} times their coins"));
            }
        }

        [Test]
        public void NoMergedGun_IsTheBestPerCoin_InMoreThanTwoRows_AndEachHasARowItCannotWin()
        {
            CombatRules rules = RoleMatrix.Rules();
            for (int level = 0; level < 3; level++)
            {
                List<RoleMatrix.Source> guns = RoleMatrix.Towers(rules, level);
                foreach (string id in Merged)
                {
                    int best = 0;
                    int hopeless = 0;
                    foreach (RoleScenario fight in rules.Scenarios)
                    {
                        EnemyDefinition enemy = RoleMatrix.Enemy(fight.Enemy);
                        float own = RoleMatrix.ClearRate(guns.Find(g => g.Id == id), fight, enemy, 1f, RoleMatrix.Boost.None);
                        float top = 0f;
                        foreach (RoleMatrix.Source gun in guns)
                        {
                            top = gun.Id == id || gun.IsHelper ? top : UnityEngine.Mathf.Max(top, RoleMatrix.ClearRate(gun, fight, enemy, 1f, RoleMatrix.Boost.None));
                        }

                        best += own > top ? 1 : 0;
                        hopeless += own < top * 0.25f ? 1 : 0;
                    }

                    Assert.LessOrEqual(best, 2, $"{id} level {level + 1} is the best gun per coin in {best} fights");
                    Assert.GreaterOrEqual(hopeless, 1, $"{id} level {level + 1} has a fight it is useless in");
                }
            }
        }

        [Test]
        public void ItsSteps_KeepTheUpgradeRule_AndCostWhatItsParentsStepsCost()
        {
            foreach (RecipeSpec recipe in LevelSpecs.NorthRecipes)
            {
                TowerDefinition gun = Tower(recipe.Result);
                int spent = recipe.Cost + Tower(recipe.First).BuildCost + Tower(recipe.Second).BuildCost;
                Assert.AreEqual(0, gun.GetLevel(0).Cost, "the recipe is its price");
                for (int level = 1; level <= gun.MaxLevelIndex; level++)
                {
                    TowerLevel low = gun.GetLevel(level - 1);
                    TowerLevel high = gun.GetLevel(level);
                    Assert.AreEqual(Tower(recipe.First).GetLevel(level).Cost + Tower(recipe.Second).GetLevel(level).Cost, high.Cost, $"{gun.name} step {level}");
                    float ratio = (spent + high.Cost) / (float)spent;
                    Assert.GreaterOrEqual(high.Damage / high.FireInterval, ratio * BalanceSheet.Rules.UpgradeMargin * low.Damage / low.FireInterval - Tolerance, $"{gun.name} step {level}");
                    spent += high.Cost;
                }
            }
        }

        [Test]
        public void ItsWords_NameTheEffect()
        {
            TowerDefinition arc = Tower(ProjectGenerator.ArcLaserId);
            StringAssert.Contains("3", EffectRead.Label(arc, 0));
            StringAssert.Contains("4", EffectRead.Step(arc, 0));
            Assert.IsEmpty(EffectRead.Step(arc, arc.MaxLevelIndex));
            StringAssert.Contains("2", EffectRead.Label(Tower(ProjectGenerator.ShatterId), 0));
        }

        [Test]
        public void AMergedGun_WearsAModel_AndHasNoUpgradesOfItsOwn()
        {
            var upgrades = AssetDatabase.LoadAssetAtPath<Game.Economy.UpgradeCatalog>(UpgradesPath);
            foreach (string id in Merged)
            {
                Assert.IsNotNull(Tower(id).Art, id);
                foreach (Game.Economy.UpgradeDefinition upgrade in upgrades.Upgrades)
                {
                    StringAssert.DoesNotStartWith(id, upgrade.name, "a merged gun wears its parents' upgrades (ruling 267)");
                }
            }
        }

        [Test]
        public void EveryRecipeOfTheContinent_IsAnAsset_InTheCodex()
        {
            var codex = AssetDatabase.LoadAssetAtPath<CodexCatalog>(CodexPath);
            foreach (RecipeSpec spec in LevelSpecs.NorthRecipes)
            {
                CombineRecipe recipe = null;
                foreach (CombineRecipe listed in codex.Recipes)
                {
                    recipe = listed.name == spec.Id ? listed : recipe;
                }

                Assert.IsNotNull(recipe, spec.Id);
                Assert.AreEqual(Tower(spec.First), recipe.First);
                Assert.AreEqual(Tower(spec.Second), recipe.Second);
                Assert.AreEqual(Tower(spec.Result), recipe.Result);
                Assert.AreEqual(spec.Cost, recipe.Cost);
            }
        }

        [Test]
        public void TheProofMap_OffersBothRecipes_TeachesOne_AndIsValid()
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(ProjectGenerator.MergeProofLevelPath);
            Assert.IsNotNull(level);
            Assert.AreEqual(2, level.Recipes.Length);
            Assert.AreEqual(ProjectGenerator.ShatterId, level.Reward.NewRecipe.name);
            var errors = new List<string>();
            LevelValidator.Validate(level, errors);
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }
    }
}
