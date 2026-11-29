using System.Linq;
using Game.Bosses;
using Game.Editor;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// S5 round M6 (2026-11-28): Molten Stair, Kestrel Drop and Drillhead Prime in the campaign, which closes the
    /// continent's twenty. Drillhead Prime carries the Gravemaw's surfacing spots on its own road and the pieces that
    /// mark them, Kestrel Drop its two spans (the north one on the road that closes) under a dusk sky, Molten Stair
    /// its lava fall; and the story rulings of 2026-11-28 are in the data.
    /// </summary>
    public sealed class RoundM6Tests
    {
        private const string Stair = "C1_18";
        private const string Kestrel = "C1_19";
        private const string Drillhead = "C1_20";
        private static readonly string[] Imported = { Stair, Kestrel, Drillhead };

        private static CampaignLevelSpec Spec(string key) => LevelSpecs.All.First(spec => spec.Key == key);
        private static LevelDefinition Level(string key) => AssetDatabase.LoadAssetAtPath<LevelDefinition>($"Assets/_Project/Data/Levels/Level_{key}.asset");

        [Test]
        public void TheThreeLevels_AreInTheCampaign_AndNothingIsDraftedAnyMore()
        {
            foreach (string key in Imported)
            {
                Assert.IsNotNull(Level(key), key + ": its level asset");
                Assert.IsTrue(LevelSpecs.Crystal.Any(spec => spec.Key == key), key + ": in the campaign's specs");
            }

            Assert.AreEqual(20, LevelSpecs.Crystal.Length, "the continent's twenty levels");
            Assert.IsEmpty(LevelSpecs.CrystalDrafted);
        }

        [Test]
        public void DrillheadPrime_CarriesTheSurfacingSpots_OnTheGravemawsRoad()
        {
            LevelDefinition level = Level(Drillhead);
            CampaignLevelSpec spec = Spec(Drillhead);
            Assert.AreEqual(spec.BossSpots.Length, level.BurrowSpots.Length);
            Assert.GreaterOrEqual(level.BurrowSpots.Length, 3, "more than one place to come up");
            foreach (Vector2Int spot in level.BurrowSpots)
            {
                Assert.IsTrue(level.Road.IsRoad(spot), $"{spot}: on a road");
                Assert.IsTrue(LevelValidator.LandPathCells(level.Paths[0].Waypoints).Any(cell => (cell - spot).sqrMagnitude <= 2), $"{spot}: on the main road, the boss's own");
            }

            EnvironmentSet set = level.Theme.Environment;
            foreach (string piece in new[] { BurrowSpotView.DormantName, BurrowSpotView.TelegraphName, BurrowSpotView.BurstName, BurrowSpotView.StakeName, BurrowSpotView.BeaconName })
            {
                Assert.IsNotNull(set.Landmark(piece), "the level's set holds " + piece);
            }

            // Its cameo comes up on one of the spots, so the rock that heaves is the rock on the map.
            LevelEvent cameo = level.Events.First(e => e.Kind == LevelEventKind.BossCameo);
            CollectionAssert.Contains(level.BurrowSpots, cameo.CellFor(LevelSpecs.DrillCameoWave));
            Assert.AreEqual(4, level.Events.Count(e => e.Kind == LevelEventKind.Quake), "the tremor builds over four quakes");
        }

        [Test]
        public void NoOtherLevel_NamesBurrowSpots()
        {
            foreach (CampaignLevelSpec spec in LevelSpecs.All.Where(spec => spec.Key != Drillhead))
            {
                LevelDefinition level = Level(spec.Key);
                if (level != null)
                {
                    Assert.IsEmpty(level.BurrowSpots, spec.Key + ": its Gravemaw, if any, burrows as it always did");
                }
            }
        }

        [Test]
        public void KestrelDrop_HasASpanOnEachRoad_AndTheNorthOneIsOnTheRoadThatCloses()
        {
            LevelDefinition level = Level(Kestrel);
            Assert.AreEqual(2, level.Spans.Length);
            EnvironmentSet set = level.Theme.Environment;
            int closing = 0;
            foreach (RoadSpan span in level.Spans)
            {
                Assert.IsNotNull(set.Landmark(span.Intact), span.Intact);
                Assert.IsNotNull(set.Landmark(span.Warned), span.Warned);
                Assert.IsNotNull(set.Landmark(span.Fallen), span.Fallen);
                Assert.IsTrue(level.Road.IsRoad(span.From) && level.Road.IsRoad(span.To), "a span lies on its road");
                closing += level.Routes.Count(window => window.PathIndex == span.PathIndex);
            }

            Assert.AreEqual(1, closing, "one span is on a scheduled road");
            Assert.IsNotEmpty(level.FloodedCells, "the banks under the spans are drawn as ravine");
            foreach (Vector2Int cell in level.FloodedCells)
            {
                Assert.AreEqual(TerrainKind.Rift, level.ViewTerrain.KindAt(cell), $"{cell}: ravine, not water");
                Assert.AreEqual(TerrainKind.Ground, level.Terrain.KindAt(cell), $"{cell}: the game's own map does not know it");
                CollectionAssert.Contains(level.ClearedCells, cell, $"{cell}: no tower stands on a bank");
            }
        }

        [Test]
        public void TheCausewaysShoulders_AreStillWater()
        {
            LevelDefinition causeway = Level("C1_08");
            Assert.IsNotEmpty(causeway.FloodedCells);
            foreach (Vector2Int cell in causeway.FloodedCells)
            {
                Assert.AreEqual(TerrainKind.Water, causeway.ViewTerrain.KindAt(cell), cell.ToString());
            }
        }

        [Test]
        public void DuskAndNight_WearTheirOwnSky()
        {
            Cubemap plains = Level("C1_17").Theme.SkyCubemapFor(false);
            Cubemap dusk = Level(Kestrel).Theme.SkyCubemapFor(false);
            Cubemap night = Level(Drillhead).Theme.SkyCubemapFor(false);
            Assert.IsNotNull(dusk);
            Assert.IsNotNull(night);
            Assert.AreNotSame(plains, dusk);
            Assert.AreNotSame(plains, night);
            Assert.AreNotSame(dusk, night);
            Assert.AreSame(plains, Level(Stair).Theme.SkyCubemapFor(false), "Molten Stair keeps the continent's sky");
        }

        [Test]
        public void MoltenStair_HasItsLavaFall_InTheChannel_ClearOfTheGates()
        {
            LevelDefinition level = Level(Stair);
            Assert.AreEqual(1, level.Landmarks.Length);
            LevelLandmark fall = level.Landmarks[0];
            Assert.AreEqual("LavaFall", fall.Mesh);
            Assert.IsNotNull(level.Theme.Environment.Landmark(fall.Mesh));
            Assert.IsFalse(level.Road.IsRoad(fall.Cell));
            foreach (BlockadeSpot gate in level.Blockades)
            {
                Assert.Greater((gate.Cell - fall.Cell).magnitude, fall.ClearCells, $"clear of the gate at {gate.Cell}");
            }

            Assert.AreEqual(0, Level(Kestrel).Landmarks.Length, "the spans are Kestrel Drop's landmark");
            Assert.AreEqual(0, Level(Drillhead).Landmarks.Length, "the pit and its rocks are Drillhead Prime's");
        }

        [Test]
        public void EveryStoryLine_OfTheThreeLevels_IsOnItsLevel()
        {
            foreach (string key in Imported)
            {
                LevelDefinition level = Level(key);
                CampaignLevelSpec spec = Spec(key);
                Assert.AreEqual(spec.Story.Length, level.StoryTriggers.Length, key);
                for (int i = 0; i < spec.Story.Length; i++)
                {
                    Assert.IsNotNull(level.StoryTriggers[i].Dialogue, $"{key}: trigger {i + 1}");
                    Assert.AreEqual(spec.Story[i].Dialogue, level.StoryTriggers[i].Dialogue.name, key);
                }
            }
        }

        // Remco, 2026-11-28 (Tools/PlayTest/S5_decisions.md).
        [Test]
        public void TheStoryRulings_AreInTheData()
        {
            Assert.AreEqual(UnlockSource.StolenAlienTech, Level("C1_08").Reward.Source, "the Tesla runs on the planet's crystal");
            Assert.AreEqual(UnlockSource.HomePlanetIntel, Level("C1_15").Reward.Source, "Voss mixes the acid");
            Assert.AreEqual("Spencer's own blade drill", Spec("C1_09").Credit);
            StringAssert.Contains("data.level.Level_C1_09.reward.credit = Spencer's own blade drill", System.IO.File.ReadAllText("Assets/_Project/Resources/Localization/en.data.txt"));
            Assert.IsNull(Level("C1_10").Reward.NewTower, "level 10 keeps no weapon reward");
            Assert.IsNull(Level("C1_11").Reward.NewTower, "nor level 11");
            var down = AssetDatabase.LoadAssetAtPath<DialogueDefinition>("Assets/_Project/Data/Story/Dialogues/Dlg_L20_Down.asset");
            Assert.IsNotNull(down);
            var lab = AssetDatabase.LoadAssetAtPath<DialogueDefinition>("Assets/_Project/Data/Story/Dialogues/Dlg_L14_Between.asset");
            Assert.AreEqual(3, lab.Lines.Count, "the two lab lines of level 14 stay");
        }
    }
}
