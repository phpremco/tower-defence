using System.Collections.Generic;
using Game.Balance;
using Game.Editor;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// C2-F1, the split centre base as built (the test map <c>Level_SplitProof</c>, no campaign level): the game reads two
    /// approaches from its roads (<see cref="BaseFronts"/>), the balance model holds two fronts that never merge (one per
    /// road, no shared trunk), the waves walk both roads, the validator passes it, and every campaign level still has the
    /// one approach it always had.
    /// </summary>
    public sealed class SplitBaseLedgerTests
    {
        private const int Fronts = 2;
        private const string Levels = "Assets/_Project/Data/Levels";
        private static readonly BalanceRules Rules = BalanceRules.Default;

        private static LevelDefinition Proof()
        {
            LevelDefinition level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(ProjectGenerator.SplitProofLevelPath);
            Assert.IsNotNull(level, "the proof map is made by ProjectGenerator.ApplySplitProofLevel");
            return level;
        }

        [Test]
        public void ProofMap_HasTwoApproaches_TheMainRoadFirst()
        {
            LevelDefinition level = Proof();
            List<int> approaches = BaseFronts.ApproachPaths(level);
            Assert.AreEqual(Fronts, approaches.Count);
            Assert.AreEqual(0, approaches[0]);
            Assert.IsFalse(level.Paths[approaches[1]].Flying);
            Assert.IsTrue(BaseFronts.IsSplit(level));
            Vector2Int main = BaseFronts.EndOf(level, approaches[0]);
            Vector2Int far = BaseFronts.EndOf(level, approaches[1]);
            Assert.Less(Vector3.Dot(BaseFronts.InboundAt(level, approaches[0]), BaseFronts.InboundAt(level, approaches[1])), 0f, "the two roads come at the base from opposite sides");
            Assert.AreNotEqual(main, far);
        }

        [Test]
        public void ProofMap_LedgerHoldsTwoFronts_OnePerRoad()
        {
            LevelDefinition level = Proof();
            List<int> approaches = BaseFronts.ApproachPaths(level);
            LevelShape shape = BalanceLedger.Shape(level);
            Assert.AreEqual(Fronts, shape.GroundFronts(Rules.TrunkReference));
            foreach (LevelShape.Gate gate in shape.Gates)
            {
                Assert.IsFalse(gate.OnTrunk, "no gate on a shared stretch: the roads share none");
            }

            LevelGeometry geometry = BalanceLedger.Geometry(level);
            Assert.AreEqual(Fronts, geometry.Fronts.Count);
            Assert.IsTrue(geometry.SplitFronts);
            Assert.AreNotEqual(geometry.FrontOfPath(approaches[0]), geometry.FrontOfPath(approaches[1]));
        }

        [Test]
        public void ProofMap_WavesWalkBothRoads()
        {
            LevelDefinition level = Proof();
            List<int> approaches = BaseFronts.ApproachPaths(level);
            Assert.IsNotEmpty(level.DifficultyWaves);
            foreach (DifficultyWaves set in level.DifficultyWaves)
            {
                var walked = new HashSet<int>();
                foreach (WaveDefinition wave in set.Waves)
                {
                    foreach (SpawnGroup group in wave.Groups)
                    {
                        if (group.Source == SpawnSource.Gate && group.Enemy != null && !group.Enemy.Flies)
                        {
                            walked.Add(group.PathIndex);
                        }
                    }
                }

                Assert.IsTrue(walked.Contains(approaches[0]) && walked.Contains(approaches[1]), $"{(set.Difficulty != null ? set.Difficulty.name : "?")}: ground creatures walk both roads");
            }
        }

        [Test]
        public void ProofMap_PassesTheValidator()
        {
            var errors = new List<string>();
            Assert.IsTrue(LevelValidator.Validate(Proof(), errors), string.Join("\n", errors));
        }

        [Test]
        public void CampaignLevels_EachHaveOneApproach_ButTheSplitMaps()
        {
            // Ruling 244 (batch C2-L4): the levels whose spec splits the base have two approaches, read from the spec.
            // C3-H4 (F6 three doors): plus one door when the third road ends beside the base.
            var split = new Dictionary<string, int>();
            foreach (CampaignLevelSpec spec in LevelSpecs.All)
            {
                if (spec.Layout.Forward != null && spec.Layout.Forward.SplitBase)
                {
                    RoadLayout layout = RoadGenerator.Build(spec.Layout, 0);
                    split.Add("Level_" + spec.Key, 2 + (SplitBase.EndsBeside(layout.Road, spec.Layout.Forward.ThirdRoad, layout.RoadWidth) ? 1 : 0));
                }
            }

            string[] guids = AssetDatabase.FindAssets("t:LevelDefinition", new[] { Levels });
            Assert.IsNotEmpty(guids);
            foreach (string guid in guids)
            {
                LevelDefinition level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.AreEqual(split.TryGetValue(level.name, out int doors) ? doors : 1, BaseFronts.ApproachPaths(level).Count, level.name);
            }
        }
    }
}
