using System.Collections.Generic;
using System.Linq;
using Game.Editor;
using Game.Enemies;
using Game.Levels;
using Game.Towers;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests
{
    /// <summary>
    /// S5 round M5 (2026-11-28): Lichen Terraces, Corroded Basin and Ember Shelf in the campaign. A gun a level rewards
    /// that is not in the continent's roster is sold from the level after it, Ember Shelf's crust is the pieces its
    /// route names, the Lichenhide has its Codex row, and the three looks differ from each other and from 11 to 14.
    /// </summary>
    public sealed class RoundM5Tests
    {
        private const string EmberShelf = "C1_17";
        private const string AcidSprayer = "AcidSprayer";
        private static readonly string[] Imported = { "C1_15", "C1_16", "C1_17" };
        private static readonly string[] WithLandmark = { "C1_15", "C1_16" };
        private static readonly string[] Earlier = { "C1_11", "C1_12", "C1_13", "C1_14" };

        private static CampaignLevelSpec Spec(string key) => LevelSpecs.All.First(spec => spec.Key == key);
        private static LevelDefinition Level(string key) => AssetDatabase.LoadAssetAtPath<LevelDefinition>($"Assets/_Project/Data/Levels/Level_{key}.asset");

        [Test]
        public void TheThreeLevels_AreInTheCampaign_AndTheDraftedListHoldsTheRest()
        {
            foreach (string key in Imported)
            {
                Assert.IsNotNull(Level(key), key + ": its level asset");
                Assert.IsTrue(LevelSpecs.Crystal.Any(spec => spec.Key == key), key + ": in the campaign's specs");
                Assert.IsFalse(LevelSpecs.CrystalDrafted.Any(spec => spec.Key == key), key + ": no longer drafted");
            }
        }

        [Test]
        public void ARewardedGun_OutsideTheRoster_IsSoldFromTheLevelThatRewardsIt()
        {
            CampaignLevelSpec[] continent = LevelSpecs.Crystal;
            int rewardedAt = System.Array.FindIndex(continent, spec => spec.RewardTower == AcidSprayer);
            Assert.GreaterOrEqual(rewardedAt, 0, "a level of the continent rewards the sprayer");
            CollectionAssert.DoesNotContain(LevelSpecs.CrystalRoster, AcidSprayer, "it is not one of the roster's guns");
            for (int i = 0; i < continent.Length; i++)
            {
                LevelDefinition level = Level(continent[i].Key);
                bool sold = level.AvailableTowers.Any(tower => tower != null && tower.Id == AcidSprayer);
                // A level sells what it grants (WorldContentTests); the bar shows only what is unlocked.
                Assert.AreEqual(i >= rewardedAt, sold, $"{continent[i].Key}: the sprayer on its bar");
            }

            Assert.AreEqual(AcidSprayer, Level(continent[rewardedAt].Key).Reward.NewTower.Id);
        }

        [Test]
        public void EmberShelfsCrust_IsThePiecesItsRouteNames_AndItsSetHoldsThem()
        {
            LevelDefinition level = Level(EmberShelf);
            RouteScheduleSpec spec = Spec(EmberShelf).Routes[0];
            Assert.AreEqual(1, level.Routes.Length);
            RouteWindow window = level.Routes[0];
            Assert.IsNotEmpty(window.SealedPiece, "a crust while the road is closed");
            Assert.AreEqual(spec.SealedPiece, window.SealedPiece);
            Assert.AreEqual(spec.OpenedPiece, window.OpenedPiece);
            Assert.IsNotNull(level.Theme.Environment.Landmark(window.SealedPiece), "the level's set holds the sealed crust");
            Assert.IsNotNull(level.Theme.Environment.Landmark(window.OpenedPiece), "and the broken one");
            Assert.AreEqual(0, level.Landmarks.Length, "the crust is the level's landmark: no piece beside it");
        }

        [Test]
        public void ARouteWithoutPieces_LaysNoCrust()
        {
            var plain = new RouteWindow(3, 17, 0);
            Assert.IsEmpty(plain.SealedPiece);
            Assert.IsEmpty(plain.OpenedPiece);
        }

        [Test]
        public void TheTerracesAndTheBasin_HaveTheirLandmark_OnGroundNoTowerStandsOn()
        {
            foreach (string key in WithLandmark)
            {
                LevelDefinition level = Level(key);
                Assert.AreEqual(1, level.Landmarks.Length, key + ": one landmark");
                LevelLandmark landmark = level.Landmarks[0];
                Assert.IsNotNull(level.Theme.Environment.Landmark(landmark.Mesh), $"{key}: the level's set holds '{landmark.Mesh}'");
                Assert.AreEqual(Spec(key).Look.Landmark.Mesh, landmark.Mesh, key);
                Assert.IsFalse(level.Road.IsRoad(landmark.Cell), key + ": off the road");
                Assert.Greater(landmark.GlowStrength, 0f, key + ": it glows on the ground");
                var closed = new HashSet<UnityEngine.Vector2Int>(level.ClearedCells);
                Assert.IsTrue(closed.Any(cell => (cell - landmark.Cell).magnitude <= landmark.ClearCells), key + ": its ground is closed");
                foreach (BlockadeSpot gate in level.Blockades)
                {
                    Assert.Greater((gate.Cell - landmark.Cell).magnitude, landmark.ClearCells, $"{key}: clear of the gate at {gate.Cell}");
                }
            }
        }

        [Test]
        public void TheThreeLooks_DifferFromEachOther_AndFromTheFourBeforeThem()
        {
            var grounds = new HashSet<string>();
            var props = new List<string[]>();
            foreach (string key in Earlier.Concat(Imported))
            {
                LookSpec look = Spec(key).Look;
                Assert.IsNotNull(look, key);
                Assert.IsNotEmpty(look.GroundLayer, key + ": a ground of its own");
                Assert.IsTrue(grounds.Add(look.GroundLayer), key + ": no two of the seven wear the same ground");
                Assert.AreEqual($"Environment_{key}", Level(key).Theme.Environment.name, key + ": its own variant of the continent's set");
                foreach (string[] other in props)
                {
                    CollectionAssert.AreNotEqual(other, look.Props, key + ": another decor family than every level before it");
                }

                props.Add(look.Props);
            }

            string[] order = Earlier.Concat(Imported).ToArray();
            for (int i = Earlier.Length; i < order.Length; i++)
            {
                LookSpec a = Spec(order[i - 1]).Look;
                LookSpec b = Spec(order[i]).Look;
                float pitch = UnityEngine.Mathf.Abs(a.SunPitch.Value - b.SunPitch.Value);
                float yaw = UnityEngine.Mathf.Abs(UnityEngine.Mathf.DeltaAngle(a.SunYaw.Value, b.SunYaw.Value));
                Assert.IsTrue(pitch >= 15f || yaw >= 15f, $"{order[i - 1]} and {order[i]}: the sun stands 15 degrees apart on one axis");
            }
        }

        [Test]
        public void TheLichenhide_HasItsCodexRow_AndItsScan()
        {
            var codex = AssetDatabase.LoadAssetAtPath<CodexCatalog>("Assets/_Project/Data/Levels/CodexCatalog.asset");
            var lichenhide = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Project/Data/Enemies/Lichenhide.asset");
            Assert.IsNotNull(lichenhide);
            CollectionAssert.Contains(codex.Enemies, lichenhide, "the Codex lists it");
            var scan = AssetDatabase.LoadAssetAtPath<DialogueDefinition>("Assets/_Project/Data/Story/Dialogues/Dlg_L15_Regrow.asset");
            Assert.IsNotNull(scan, "its scan is the level's line");
            Assert.AreEqual(lichenhide, scan.CodexEntry, "the scan opens its Codex row");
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
    }
}
