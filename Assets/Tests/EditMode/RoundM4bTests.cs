using System.Collections.Generic;
using Game.Balance;
using Game.Editor;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests
{
    /// <summary>
    /// S5 round M4b (2026-11-28): the lean on a map of three fronts. Round88mTests and Round88nTests hold the rules of
    /// a map of two fronts (the heavy front takes more than half of the wave, two flight routes over two fronts);
    /// Hollow Strata has three, and its lean is read here: the heavy front takes more than its even third, the stored
    /// wave names that road, and the level writes no flight routes, so no raid leans.
    /// </summary>
    public sealed class RoundM4bTests
    {
        private const string HollowStrata = "C1_14";
        private const int Fronts = 3;
        private const int Difficulties = 4;

        [Test]
        public void AMapOfThreeFronts_LeansOnOneFrontAtATime_ByMoreThanItsEvenThird()
        {
            BalanceStages.Loaded loaded = BalanceStages.Load(true);
            CampaignModel model = loaded.Model;
            CampaignLevelSpec spec = LevelSpecs.ByKey(HollowStrata);
            WaveScriptSpec script = WaveScripts.ByKey(spec.Key);
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>($"Assets/_Project/Data/Levels/Level_{spec.Key}.asset");
            Assert.IsNotNull(level, spec.Key);
            // The solve sets the script's flyer floors (which waves are raids on a difficulty), as it did for the stored waves.
            model.BuildWaves(model.IndexOf(spec.Key), script, out _);
            int secondRoad = model.Facts[model.IndexOf(spec.Key)].SecondRoad;
            var roads = new List<int>();
            FrontSplit.Roads(level, roads);
            Assert.AreEqual(Fronts, roads.Count, "the preview shows three roads");
            Assert.AreEqual(Fronts, WaveGrammar.RoadCount(script, secondRoad), "the grammar deals over three roads");
            Assert.AreEqual(Fronts, script.FrontGround.Length, "the ground of every front");

            for (int d = 0; d < Difficulties; d++)
            {
                WaveDefinition[] waves = level.GetWaves(loaded.Catalog.Difficulties[d]);
                var visited = new HashSet<int>();
                for (int number = 1; number <= script.Waves; number++)
                {
                    string where = $"{spec.Key} difficulty {d} wave {number}";
                    WaveLean lean = WaveGrammar.LeanOn(script, d, number, secondRoad, model.Rules);
                    if (!lean.Leans)
                    {
                        Assert.AreEqual(WaveDefinition.NoLean, waves[number - 1].LeanPath, $"{where}: an even wave names no heavy road");
                        continue;
                    }

                    Assert.Greater(model.Rules.Grammar.FrontLeanFor(d), 0f, $"{where}: this difficulty does not lean");
                    Assert.IsNull(script.RoadsFor(number, d), $"{where}: a wave the level wrote onto its roads is its own plan");
                    Assert.IsNull(WaveComposer.BossOn(script, d, number), $"{where}: a boss's crowd is even");
                    Assert.AreNotEqual(WaveComposer.Kind.Air, WaveComposer.KindOf(script, d, number), $"{where}: a raid is even");
                    Assert.Greater(lean.Share, WaveLean.EvenOf(Fronts), $"{where}: the heavy front takes more than its even third");
                    Assert.LessOrEqual(lean.Share, 1f, where);
                    Assert.AreEqual(roads[lean.Lane], waves[number - 1].LeanPath, $"{where}: the stored wave's heavy road");
                    visited.Add(lean.Lane);
                }

                if (model.Rules.Grammar.FrontLeanFor(d) > 0f)
                {
                    Assert.GreaterOrEqual(visited.Count, 2, $"{spec.Key} difficulty {d}: the lean moves from front to front");
                }
            }
        }

        [Test]
        public void AMapOfThreeFronts_WritesNoFlightRoutes_AndNoRaidLeans()
        {
            BalanceStages.Loaded loaded = BalanceStages.Load(true);
            CampaignLevelSpec spec = LevelSpecs.ByKey(HollowStrata);
            WaveScriptSpec script = WaveScripts.ByKey(spec.Key);
            Assert.IsFalse(spec.Layout.Forward.AuthorsAirRoutes, "two routes cannot name three fronts");
            Assert.IsEmpty(script.AirRouteFronts);
            for (int d = 0; d < Difficulties; d++)
            {
                for (int number = 1; number <= script.Waves; number++)
                {
                    Assert.IsFalse(WaveGrammar.RaidLeanOn(script, d, number, loaded.Model.Rules.Grammar).Leans, $"{spec.Key} difficulty {d} wave {number}");
                }
            }
        }
    }
}
