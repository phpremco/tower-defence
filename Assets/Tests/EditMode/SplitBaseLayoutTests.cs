using System.Collections.Generic;
using Game.Balance;
using Game.Editor;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>
    /// C2-F1, the split centre base in the layout and the balance model's shape: where the road from the far side ends
    /// (<see cref="SplitBase"/>), the proof map as built and its checks (<see cref="LayoutChecks"/>), the broken maps the
    /// checks turn down, the two lanes that share no trunk (<see cref="LevelShape"/>), and every campaign map read as
    /// before. Pure: no assets, no editor (the same file runs under the worker's LayoutLab).
    /// </summary>
    public sealed class SplitBaseLayoutTests
    {
        private const int MainPath = 0;
        private const int SecondPath = 1;
        private const int ProofApproaches = 2;
        private static readonly BalanceRules Rules = BalanceRules.Default;
        private static readonly Cell East = new Cell(1, 0);

        // A fresh copy of the proof map's layout with the forward spec changed by the caller: the shared spec stays as written.
        private static LayoutSpec Proof(System.Action<ForwardDefenceSpec, LayoutSpec> change = null)
        {
            LayoutSpec source = LevelSpecs.SplitProof.Layout;
            ForwardDefenceSpec from = source.Forward;
            var spec = new LayoutSpec
            {
                Key = source.Key, Template = source.Template, Seed = source.Seed, Width = source.Width, Height = source.Height,
                RoadWidth = source.RoadWidth, Legs = source.Legs, Gates = source.Gates, Terrain = source.Terrain,
                Forward = new ForwardDefenceSpec
                {
                    Road = (Cell[])from.Road.Clone(),
                    SecondRoad = (Cell[])from.SecondRoad.Clone(),
                    SplitBase = from.SplitBase,
                    MainGateShares = from.MainGateShares,
                    SecondGateShares = from.SecondGateShares,
                    SecondLine = from.SecondLine,
                    ApproachFlats = from.ApproachFlats,
                },
            };
            change?.Invoke(spec.Forward, spec);
            return spec;
        }

        private static List<string> Errors(LayoutSpec spec) => LayoutChecks.Check(RoadGenerator.Build(spec, 0), spec, Rules);

        private static bool AnyContains(List<string> errors, string part) => errors.Exists(e => e.Contains(part));

        private static LevelShape Shape(RoadLayout layout)
        {
            var roads = new List<RoadInput> { new RoadInput { PathIndex = MainPath, Waypoints = layout.Road } };
            if (layout.SecondRoad != null)
            {
                roads.Add(new RoadInput { PathIndex = SecondPath, Waypoints = layout.SecondRoad });
            }

            return LevelShape.Build(roads, layout.Gates, new Cell[0], null);
        }

        // ---- where the far road ends -----------------------------------------------------------------------------------

        [Test]
        public void FacingEnd_LiesPastTheBaseByTheGap_ShiftedAcrossByTheRoadWidth()
        {
            Assert.IsTrue(LayoutGeometry.Same(new Cell(21, 12), SplitBase.FacingEnd(new Cell(19, 13), East, 2)));
            Assert.IsTrue(LayoutGeometry.Same(new Cell(21, 13), SplitBase.FacingEnd(new Cell(19, 13), East, 1)));
        }

        [Test]
        public void EndsFacing_TakesOnlyTheEndCellWalkedAgainstTheMainRoad()
        {
            Cell[] main = { new Cell(0, 13), new Cell(19, 13) };
            Assert.IsTrue(SplitBase.EndsFacing(main, new[] { new Cell(43, 12), new Cell(21, 12) }, 2));
            Assert.IsFalse(SplitBase.EndsFacing(main, new[] { new Cell(43, 12), new Cell(22, 12) }, 2), "one cell short of the base");
            Assert.IsFalse(SplitBase.EndsFacing(main, new[] { new Cell(21, 0), new Cell(21, 12) }, 2), "walking south into the end cell");
            Assert.IsFalse(SplitBase.EndsFacing(main, new[] { new Cell(43, 13), new Cell(21, 13) }, 2), "the row of a road one cell wide");
        }

        [Test]
        public void EndsAtBaseApart_TurnsDownARoadThatJoinsOrEndsAway()
        {
            Cell[] main = { new Cell(0, 13), new Cell(19, 13) };
            Cell[] apart = { new Cell(43, 12), new Cell(21, 12) };
            Cell[] joins = { new Cell(10, 0), new Cell(10, 13) };
            Cell[] far = { new Cell(43, 2), new Cell(30, 2) };
            Assert.IsTrue(SplitBase.EndsAtBaseApart(LayoutGeometry.Walk(main), main, LayoutGeometry.Walk(apart), apart));
            Assert.IsFalse(SplitBase.EndsAtBaseApart(LayoutGeometry.Walk(main), main, LayoutGeometry.Walk(joins), joins));
            Assert.IsFalse(SplitBase.EndsAtBaseApart(LayoutGeometry.Walk(main), main, LayoutGeometry.Walk(far), far));
        }

        [Test]
        public void SplitBaseRoad_AddsTheFacingEndToTheAuthoredCorners()
        {
            Cell[] main = LevelSpecs.SplitProof.Layout.Forward.Road;
            Cell[] road = LevelSpecs.SplitBaseRoad(main, 2, new Cell(43, 12));
            Assert.AreEqual(2, road.Length);
            Assert.IsTrue(LayoutGeometry.Same(new Cell(21, 12), road[1]));
        }

        // ---- the proof map ---------------------------------------------------------------------------------------------

        [Test]
        public void ProofMap_IsFairOnTheFirstAttempt_WithTwoApproachesAndASplitBase()
        {
            LayoutSpec spec = Proof();
            RoadLayout layout = RoadGenerator.Build(spec, 0);
            List<string> errors = LayoutChecks.Check(layout, spec, Rules);
            Assert.IsEmpty(errors, string.Join("\n", errors));
            Assert.AreEqual(BaseEdge.CentreSplit, layout.BaseEdge);
            Assert.IsTrue(layout.IsSplitBase);
            Assert.AreEqual(ProofApproaches, layout.Approaches.Count);
            Assert.AreEqual(ProofApproaches, layout.RoadsToBase.Count);
            Assert.AreEqual(spec.Forward.EmergencySpots * ProofApproaches, layout.EmergencySpots.Count, "emergency spots on each approach");
        }

        [Test]
        public void ProofMap_RoadsShareNoCell_AndEnterFromOppositeEdges()
        {
            RoadLayout layout = RoadGenerator.Build(Proof(), 0);
            var main = new HashSet<long>();
            foreach (Cell cell in LayoutGeometry.Walk(layout.Road))
            {
                main.Add(LayoutGeometry.Key(cell));
            }

            foreach (Cell cell in LayoutGeometry.Walk(layout.SecondRoad))
            {
                Assert.IsFalse(main.Contains(LayoutGeometry.Key(cell)), $"{cell} lies on both roads");
            }

            Assert.AreEqual(0, layout.Road[0].X);
            Assert.AreEqual(layout.Width - 1, layout.SecondRoad[0].X);
        }

        [Test]
        public void ProofMap_HasGatesOfItsOwnOnEachRoad_NoneOnATrunk()
        {
            RoadLayout layout = RoadGenerator.Build(Proof(), 0);
            LevelShape shape = Shape(layout);
            Assert.AreEqual(ProofApproaches, shape.Lanes.Count);
            Assert.AreEqual(0f, shape.LaneFor(MainPath).TrunkShare, 0f);
            Assert.AreEqual(0f, shape.LaneFor(SecondPath).TrunkShare, 0f);
            Assert.AreEqual(ProofApproaches, shape.GroundFronts(Rules.TrunkReference));
            int[] perRoad = new int[ProofApproaches];
            foreach (LevelShape.Gate gate in shape.Gates)
            {
                Assert.IsFalse(gate.OnTrunk);
                perRoad[gate.PathIndex]++;
            }

            Assert.Greater(perRoad[MainPath], 0, "gates on the main road");
            Assert.Greater(perRoad[SecondPath], 0, "gates on the second road");
        }

        // ---- broken split maps ----------------------------------------------------------------------------------------

        [Test]
        public void SecondRoadThatMissesTheBase_IsAProblem()
        {
            LayoutSpec spec = Proof((f, s) =>
            {
                Cell end = f.SecondRoad[f.SecondRoad.Length - 1];
                f.SecondRoad[f.SecondRoad.Length - 1] = new Cell(end.X + 1, end.Y);
            });
            RoadLayout layout = RoadGenerator.Build(spec, 0);
            StringAssert.Contains("not at the base from its own side", layout.Problem);
        }

        [Test]
        public void FlippedSplitMap_IsAProblem()
        {
            RoadLayout layout = RoadGenerator.Build(Proof((f, s) => f.Flip = true), 0);
            StringAssert.Contains("split centre base", layout.Problem);
        }

        [Test]
        public void ShortSecondRoad_BreaksTheLengthShare()
        {
            List<string> errors = Errors(Proof((f, s) => f.SecondRoad = LevelSpecs.SplitBaseRoad(f.Road, 2, new Cell(43, 12))));
            Assert.IsTrue(AnyContains(errors, "second road to the split base is"), string.Join("\n", errors));
        }

        [Test]
        public void SecondRoadFromTheNorth_BreaksTheEastEdgeRule()
        {
            List<string> errors = Errors(Proof((f, s) => f.SecondRoad = LevelSpecs.SplitBaseRoad(f.Road, 2, new Cell(30, 0), new Cell(30, 12))));
            Assert.IsTrue(AnyContains(errors, "second road enters at the east edge"), string.Join("\n", errors));
        }

        [Test]
        public void BaseFarFromTheMiddle_BreaksTheCentreRule()
        {
            const int wide = 70;
            List<string> errors = Errors(Proof((f, s) =>
            {
                s.Width = wide;
                f.SecondRoad[0] = new Cell(wide - 1, f.SecondRoad[0].Y);
            }));
            Assert.IsTrue(AnyContains(errors, "does not stand in the middle"), string.Join("\n", errors));
        }

        [Test]
        public void OneApproachWithoutItsPockets_BreaksItsSecondLine()
        {
            List<string> errors = Errors(Proof((f, s) => f.SecondLine = new[] { f.SecondLine[0], f.SecondLine[1], f.SecondLine[2], f.SecondLine[3] }));
            Assert.IsTrue(AnyContains(errors, "second line of the second road"), string.Join("\n", errors));
            Assert.IsFalse(AnyContains(errors, "second line of the road holds"), string.Join("\n", errors));
        }

        // ---- every campaign map as before -----------------------------------------------------------------------------

        [Test]
        public void EveryCampaignMap_IsSplitOnlyByItsSpec()
        {
            // Ruling 244 (batch C2-L4): a campaign map is split when its spec says so, and then it has two approaches.
            foreach (CampaignLevelSpec level in LevelSpecs.All)
            {
                bool split = level.Layout.Forward != null && level.Layout.Forward.SplitBase;
                RoadLayout layout = RoadGenerator.Build(level.Layout, 0);
                if (split)
                {
                    Assert.AreEqual(BaseEdge.CentreSplit, layout.BaseEdge, level.Key);
                    // C3-H4 (F6 three doors): a side road that ends beside the base has a door of its own.
                    int doors = 2 + (SplitBase.EndsBeside(layout.Road, level.Layout.Forward.ThirdRoad, layout.RoadWidth) ? 1 : 0);
                    Assert.AreEqual(doors, layout.Approaches.Count, level.Key);
                    continue;
                }

                Assert.AreNotEqual(BaseEdge.CentreSplit, layout.BaseEdge, level.Key);
                Assert.AreEqual(1, layout.Approaches.Count, level.Key);
            }
        }
    }
}
