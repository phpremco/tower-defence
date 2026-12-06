using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Game.Bosses;
using Game.Combat;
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
    /// S5 round M7b-1 (2026-11-29): one place for a burrowing boss. It stands exposed on its road in front of the next
    /// gate, it comes up out of its rock and goes there with its own position, its throw starts from where it is, and the
    /// harvest drones' choice of ore has a random stream of its own.
    /// </summary>
    public sealed class RoundM7bTests
    {
        private const string DataRoot = "Assets/_Project/Data";
        private const float BossScale = 0.8f;
        private const float GunsWithinCells = 6f;

        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object made in _made)
            {
                Object.DestroyImmediate(made);
            }

            _made.Clear();
        }

        private static LevelDefinition Level(string key) => AssetDatabase.LoadAssetAtPath<LevelDefinition>($"{DataRoot}/Levels/Level_{key}.asset");

        private static LevelDefinition Drillhead => Level("C1_20");

        private static EnemyDefinition Gravemaw => AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{DataRoot}/Enemies/Gravemaw.asset");

        private static BurrowPower Power => Gravemaw.Boss.Burrow;

        private static ModelClip RiseClip
        {
            get
            {
                var art = AssetDatabase.LoadAssetAtPath<ModelArtDefinition>($"{DataRoot}/Art/Gravemaw.asset");
                return art.Clips[art.IndexOf(ModelClipRole.SurfaceThrow)];
            }
        }

        private static BurrowLandings Landings(LevelDefinition level) => new BurrowLandings(level, Power.SpotBesideRoad, Power.GateClearance);

        // RETARGET (S5 P2, ruling 179 q1): level 20 as it was laid out before, in memory only (its third spot (37, 16) and rock
        // (39.3, 16) put back), for the cases about the last burrow past the gates: that rule stays in the code for later levels.
        private LevelDefinition OldLayout() => Copy(Drillhead, so =>
        {
            so.FindProperty("_burrowSpots").GetArrayElementAtIndex(2).vector2IntValue = new Vector2Int(37, 16);
            so.FindProperty("_burrowRocks").GetArrayElementAtIndex(2).vector2Value = new Vector2(39.3f, 16f);
        });

        private static BurrowRise Rise(BurrowLandings landings, BurrowLanding landing) =>
            BurrowRise.At(landing, landings.Road, RiseClip.AnchorForward * BossScale, RiseClip.EndOffset.x * BossScale);

        private LevelDefinition Copy(LevelDefinition level, System.Action<SerializedObject> change)
        {
            LevelDefinition copy = Object.Instantiate(level);
            _made.Add(copy);
            var so = new SerializedObject(copy);
            change(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            return copy;
        }

        private BossField Field(LevelDefinition level)
        {
            var medium = AssetDatabase.LoadAssetAtPath<DifficultyProfile>($"{DataRoot}/Difficulty/Medium.asset");
            var root = new GameObject("Field");
            _made.Add(root);
            var targets = new TargetRegistry();
            var context = new LevelContext(level, medium, new Wallet(0, false), null, targets, new StructureRegistry(), new ProjectilePool(targets, root.transform), null, null, null, 16, false);
            return new BossField(context, null, null, null, null, root.transform);
        }

        private static bool CanHoldAGun(LevelDefinition level, Vector2Int cell) =>
            level.Grid.Contains(cell) && !level.Road.IsRoad(cell) && !level.BlockedCells.Contains(cell) && !level.ClearedCells.Contains(cell)
            && !level.MineCells.Contains(cell) && !level.Terrain.IsLiquid(cell);

        // ------------------------------------------------------------ where it stands

        [Test]
        public void EverySpot_LandsOnTheRoad_InFrontOfTheNextGate()
        {
            LevelDefinition level = Drillhead;
            BurrowLandings landings = Landings(level);
            Assert.AreEqual(3, landings.All.Count);
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, landings.All.Select(l => l.Spot));
            foreach (BurrowLanding landing in landings.All)
            {
                string at = level.BurrowSpots[landing.Spot].ToString();
                float spot = landings.Road.Project(level.BurrowSpotAt(landing.Spot), out _);
                landings.Road.Project(landing.Stand, out float off);
                Assert.IsTrue(level.Road.IsRoad(level.Grid.WorldToCell(landing.Stand)), $"{at}: on the road");
                Assert.AreEqual(0f, off, 1e-3f, $"{at}: on the middle of its own road");
                Assert.AreEqual(spot, landing.Progress, 1e-3f, $"{at}: at the spot itself, which is clear of the gates");
                Assert.AreEqual(landings.NextGateAfter(spot), landings.NextGateAfter(landing.Progress), $"{at}: in front of the same gate as its spot");
                Assert.GreaterOrEqual(landings.NextGateAfter(landing.Progress) - landing.Progress, Power.GateClearance - 1e-3f, $"{at}: clear of that gate");
                Assert.IsTrue(landing.Rock.HasValue, $"{at}: out of its rock");
            }

            // CHANGED (S5 P2, rulings 178 and 179 q1): the spot past the last gate is gone; the third lies between gates 1 and 2.
            CollectionAssert.AreEqual(new[] { 14f, 24f, 33f }, landings.All.Select(l => Mathf.Round(l.Progress)).ToArray(), "the three landings");
            Assert.Less(landings.All[2].Progress, landings.LastGateProgress, "none lies behind every gate any more");
            Assert.Less(landings.All[1].Progress, landings.NextGateAfter(0f), "the second in front of the first gate");
        }

        [TestCase(false, true)]
        [TestCase(false, false)]
        [TestCase(true, true)]
        [TestCase(true, false)]
        public void GunsAndAFallenGate_ChangeNoLanding_AndLeaveAWayToIt(bool guns, bool gateStands)
        {
            LevelDefinition level = Drillhead;
            BossField field = Field(level);
            BurrowLandings landings = Landings(level);
            foreach (BurrowLanding landing in landings.All)
            {
                BurrowRise rise = Rise(landings, landing);
                field.Climb.ClearStructures();
                int built = guns ? MarkGunsRound(field, level, landing.Stand) + MarkGunsRound(field, level, landing.Rock.Value) : 0;
                Assert.AreEqual(guns, built > 0, "guns all round it");
                if (gateStands)
                {
                    foreach (Vector2Int rung in level.Road.Rung(level.Blockades[0].Cell))
                    {
                        field.Climb.MarkGate(rung);
                    }
                }

                Assert.AreEqual(landing.Stand, rise.Stand);
                Assert.IsTrue(BossRoutes.ClearOfFootprints(field, rise.Start, rise.Stand), $"{landing.Spot}: no gun and no gate between its rock and where it stands");
                var crack = new List<Vector3>();
                Vector3 from = landings.Road.At(Mathf.Max(0f, landing.Progress - 10f), out _);
                Assert.IsTrue(BossRoutes.CrackBeyondField(field, from, rise.Hole, Power.QuicksandFactor, crack), $"{landing.Spot}: a line to its rock");
                Assert.AreEqual(0f, BossGeometry.FlatDistance(rise.Hole, crack[crack.Count - 1]), 1e-3f, "the crack ends where the ground breaks");
            }
        }

        private static int MarkGunsRound(BossField field, LevelDefinition level, Vector3 at)
        {
            int built = 0;
            for (int x = 0; x < level.GridSize.x; x++)
            {
                for (int y = 0; y < level.GridSize.y; y++)
                {
                    var cell = new Vector2Int(x, y);
                    // Every other cell: a field without any way between its guns is the fallback's, not the landing's.
                    bool every = (x + y) % 2 == 0 || BossGeometry.FlatDistance(level.Grid.CellToWorld(cell), at) < 2.5f;
                    if (every && CanHoldAGun(level, cell) && BossGeometry.FlatDistance(level.Grid.CellToWorld(cell), at) <= GunsWithinCells)
                    {
                        field.Climb.MarkTower(cell);
                        built++;
                    }
                }
            }

            return built;
        }

        [TestCase(12, 22)]
        [TestCase(13, 22)]
        [TestCase(14, 22)]
        public void ASpotAtAGate_OnEitherSide_LandsInFrontOfIt(int x, int y)
        {
            LevelDefinition level = Copy(Drillhead, so => so.FindProperty("_burrowSpots").GetArrayElementAtIndex(1).vector2IntValue = new Vector2Int(x, y));
            BurrowLandings landings = Landings(level);
            BurrowLanding landing = landings.All.Single(l => l.Spot == 1);
            Assert.AreEqual(landings.NextGateAfter(0f) - Power.GateClearance, landing.Progress, 1e-3f);
            Assert.IsTrue(level.Road.IsRoad(level.Grid.WorldToCell(landing.Stand)));
        }

        [Test]
        public void ABurrowAMineCutShort_LeavesItOnItsRoad_InFrontOfTheNextGate()
        {
            LevelDefinition level = Drillhead;
            BurrowLandings landings = Landings(level);
            const float dived = 3f;
            float planned = landings.All[1].Progress;
            for (int x = 0; x < level.GridSize.x; x++)
            {
                for (int y = 0; y < level.GridSize.y; y++)
                {
                    Vector3 stand = landings.StandNear(level.Grid.CellToWorld(new Vector2Int(x, y)), dived, planned, out _);
                    float at = landings.Road.Project(stand, out float off);
                    Assert.AreEqual(0f, off, 1e-3f);
                    Assert.That(at, Is.InRange(dived - 1e-3f, planned + 1e-3f), $"struck at ({x}, {y})");
                    Assert.GreaterOrEqual(landings.NextGateAfter(at) - at, Power.GateClearance - 1e-3f);
                }
            }
        }

        [Test]
        public void OnlyTheLastBurrow_PassesTheNextGate()
        {
            BurrowLandings landings = Landings(OldLayout());
            BurrowSpots spots = BurrowSpots.Of(landings);
            var reach = new BurrowReach(Power.MinAhead, Power.MaxAhead, Power.BreakSteps, Power.LastSurfacesPastGates, Power.TelegraphSeconds, Power.LastTelegraphSeconds);
            float last = landings.LastGateProgress;
            for (float at = 0f; at < landings.Road.Length; at += 0.5f)
            {
                BurrowPlan plan = BurrowTarget.Plan(spots, at, false, 0f, last, reach, true, landings.NextGateAfter(at));
                Assert.IsTrue(plan.Cancelled || spots.ProgressOf(plan.Spot) < landings.NextGateAfter(at), $"from {at}");
            }

            BurrowPlan passes = BurrowTarget.Plan(spots, 24f, true, 0f, last, reach, true, landings.NextGateAfter(24f));
            Assert.AreEqual(2, landings.All[passes.Spot].Spot, "D6: its last burrow, with an untouched window behind it");
            Assert.IsTrue(passes.PastGates);
            Assert.IsTrue(BurrowTarget.Plan(spots, 24f, true, 0f, last, reach, false, landings.NextGateAfter(24f)).Cancelled, "never without a window offered");
        }

        // ------------------------------------------------------------ one place for the boss

        [Test]
        public void ItsPositionOnTheWayUp_IsWhatIsAimedAt_AndWhereItThrowsFrom()
        {
            LevelDefinition level = Drillhead;
            BurrowLandings landings = Landings(level);
            ModelClip clip = RiseClip;
            var body = new GameObject("Boss");
            _made.Add(body);
            var enemy = body.AddComponent<Enemy>();
            foreach (BurrowLanding landing in landings.All)
            {
                BurrowRise rise = Rise(landings, landing);
                Vector3 previous = rise.Start;
                for (float seconds = 0f; seconds <= clip.Length; seconds += 1f / 60f)
                {
                    Vector3 at = rise.CarriedTo(clip.TravelAt(seconds) * BossScale);
                    enemy.Place(at, rise.Facing);
                    Assert.AreEqual(at, ((ITargetable)enemy).Position, "guns aim at its position");
                    Assert.Less(BossGeometry.FlatDistance(previous, at), 0.15f, "it never jumps");
                    previous = at;
                }

                Vector3 throwsFrom = rise.CarriedTo(clip.TravelAt(clip.EventSeconds) * BossScale);
                Assert.Less(BossGeometry.FlatDistance(throwsFrom, rise.Start), 0.1f, "it still rears over its hole as it throws");
                Assert.AreEqual(RiseClip.AnchorForward * BossScale, BossGeometry.FlatDistance(rise.Start, rise.Hole), 1e-3f);
                Assert.Less(BossGeometry.FlatDistance(landing.Rock.Value, rise.Hole), 1e-3f, "the ground breaks at its rock");
                Assert.Less(BossGeometry.FlatDistance(previous, rise.WalkedTo(0f, out _)), 0.15f, "the walk starts where the clip ends");
                Assert.AreEqual(0f, BossGeometry.FlatDistance(landing.Stand, rise.WalkedTo(1f, out Vector3 heading)), 1e-3f, "and ends on the landing");
                Assert.Greater(Vector3.Dot(heading, landing.Heading), 0.999f, "facing down its road");
                Assert.LessOrEqual((rise.Length - rise.Carried) / Power.OntoRoadSpeed, Power.OntoRoadSeconds, "near enough to open its window at once");
            }
        }

        [Test]
        public void TheClipsMeasuredTravel_KeepsTheDrawnBodyOverThePosition()
        {
            var art = AssetDatabase.LoadAssetAtPath<ModelArtDefinition>($"{DataRoot}/Art/Gravemaw.asset");
            ModelClip clip = RiseClip;
            Assert.IsTrue(clip.HasTravel, "run Tools/Generate/Boss Clip Travel");
            Assert.AreEqual(0f, clip.TravelAt(0f), 1e-4f);
            Assert.AreEqual(clip.EndOffset.x, clip.TravelAt(clip.Length), 1e-3f);
            var holder = new GameObject("Probe");
            _made.Add(holder);
            ArtModel model = ArtModel.CreateSampled(holder.transform, art, ownMaterial: false);
            float Middle() => new[] { "Seg_1", "Seg_2", "Seg_3", "Seg_5" }.Average(bone => -model.Root.InverseTransformPoint(model.Find(bone).position).z);
            model.Sample(ModelClipRole.Idle, 0f, true);
            float rest = Middle();
            for (float seconds = clip.CueSeconds; seconds <= clip.Length; seconds += 1f / 30f)
            {
                model.Sample(ModelClipRole.SurfaceThrow, seconds, false);
                // Rearing up it leans back over its pivot a little (0.17), which its position does not follow.
                Assert.AreEqual(clip.TravelAt(seconds), Middle() - rest, 0.2f, $"{seconds:0.00} s");
            }
        }

        [Test]
        public void WithoutARock_ItComesUpOutOfItsRoad_AndItsClipEndsWhereItStands()
        {
            LevelDefinition level = Copy(Drillhead, so => so.FindProperty("_burrowRocks").arraySize = 0);
            BurrowLandings landings = Landings(level);
            foreach (BurrowLanding landing in landings.All)
            {
                Assert.IsFalse(landing.Rock.HasValue);
                BurrowRise rise = Rise(landings, landing);
                Assert.AreEqual(rise.Length, rise.Carried, 1e-3f);
                for (float share = 0f; share <= 1f; share += 0.1f)
                {
                    Vector3 at = rise.CarriedTo(share * RiseClip.EndOffset.x * BossScale);
                    Assert.IsTrue(level.Road.IsRoad(level.Grid.WorldToCell(at)), $"{landing.Spot}: on the road at {share:0.0}");
                }
            }
        }

        // ------------------------------------------------------------ the return to the road (M7b-1b)

        private static BurrowReach Reach =>
            new BurrowReach(Power.MinAhead, Power.MaxAhead, Power.BreakSteps, Power.LastSurfacesPastGates, Power.TelegraphSeconds, Power.LastTelegraphSeconds);

        [Test]
        public void TheReturn_ComesUpAtTheFirstSpotPastItsShare_InFrontOfTheFirstGate()
        {
            LevelDefinition level = Drillhead;
            BurrowLandings landings = Landings(level);
            Assert.IsTrue(landings.TryReturn(Power.ReturnToRoadShare, out BurrowLanding back));
            Assert.AreEqual(0, back.Spot, "the first spot (RoundM7cTests: one before the share is passed over)");
            Assert.GreaterOrEqual(back.Progress, Power.ReturnToRoadShare * landings.Road.Length);
            Assert.AreEqual(14f, back.Progress, 1e-3f, "the road position hardly moves (it joined the road at 13.4)");
            Assert.Less(back.Progress, landings.NextGateAfter(0f));
            Assert.IsTrue(back.Rock.HasValue);

            Assert.IsTrue(landings.TryReturn(0f, out BurrowLanding first));
            Assert.AreEqual(0, first.Spot);
            Assert.IsFalse(landings.TryReturn((landings.NextGateAfter(0f) - 1f) / landings.Road.Length, out _), "never behind the first gate");
        }

        [Test]
        public void TheReturnsWay_FromItsRockToItsRoad_TakesNoGun_AndALineLeadsThereBetweenGuns()
        {
            LevelDefinition level = Drillhead;
            BurrowLandings landings = Landings(level);
            Assert.IsTrue(landings.TryReturn(Power.ReturnToRoadShare, out BurrowLanding back));
            BurrowRise rise = Rise(landings, back);
            for (float share = 0f; share <= 1f; share += 0.02f)
            {
                Vector2Int cell = level.Grid.WorldToCell(Vector3.Lerp(rise.Start, rise.Stand, share));
                Assert.IsFalse(CanHoldAGun(level, cell), $"{cell} on its way can hold a gun");
            }

            BossField field = Field(level);
            MarkGunsRound(field, level, back.Stand);
            MarkGunsRound(field, level, back.Rock.Value);
            var crack = new List<Vector3>();
            Assert.IsTrue(BossRoutes.CrackBeyondField(field, landings.Road.At(landings.Road.Length, out _), rise.Hole, Power.QuicksandFactor, crack));
        }

        [TestCase("C1_06")]
        [TestCase("arena")]
        public void ALevelWithoutSpots_HasNoReturnLanding(string key)
        {
            LevelDefinition level = key == "arena"
                ? AssetDatabase.LoadAssetAtPath<BossArenaDefinition>($"{DataRoot}/Levels/BossArena.asset").Level
                : Level(key);
            Assert.IsFalse(Landings(level).TryReturn(Power.ReturnToRoadShare, out _));
        }

        // A window of a 1000 bar that 4% breaks (40), hit for this much, then closed.
        private static void PlayWindow(WeakPointWindow window, BurrowWindows windows, bool afterBurrow, float hit)
        {
            windows.Opened(afterBurrow);
            window.Open(2.5f, 1000f, 0.04f);
            window.Hit(hit);
            window.Tick(3f);
        }

        private static BurrowPlan PlanNext(BurrowWindows windows, float progress, bool last, LevelDefinition level = null)
        {
            BurrowLandings landings = Landings(level != null ? level : Drillhead);
            return BurrowTarget.Plan(BurrowSpots.Of(landings), progress, last, windows.TakeBreak(), landings.LastGateProgress, Reach, windows.Offered, landings.NextGateAfter(progress));
        }

        // A road with spots 8, 12 and 20 cells ahead: untouched the furthest, half broken (reach 14) the second, three
        // quarters (reach 10) the first, broken none.
        [TestCase(0f, 2)]
        [TestCase(20f, 1)]
        [TestCase(30f, 0)]
        [TestCase(40f, -1)]
        public void AHitInTheReturnsWindow_ShortensOrCancelsTheNextBurrow(float hit, int spot)
        {
            var window = new WeakPointWindow();
            var windows = new BurrowWindows(window);
            windows.Reset();
            PlayWindow(window, windows, false, hit);
            BurrowSpots spots = BurrowSpots.Along(new[] { Vector3.zero, new Vector3(60f, 0f, 0f) }, new[] { new Vector3(18f, 0f, 0f), new Vector3(22f, 0f, 0f), new Vector3(30f, 0f, 0f) }, 1f);
            Assert.AreEqual(spot, BurrowTarget.Plan(spots, 10f, false, windows.TakeBreak(), 50f, Reach, windows.Offered, 50f).Spot);
        }

        // On level 20 only the second spot can be reached from where it joins the road, 10 cells ahead and nearer with every
        // step it walks: only a broken window cancels that burrow.
        // RETARGET (design change ruling 178, _minAhead 4): the reach steps follow _minAhead, so a window hit for 39 of 40 (3 of
        // 4 steps) leaves 22 - 18 x 3/4 = 8.5 cells: from 14 the spot at 24 is out of reach (no spot: a hunt in the game), from
        // 16 and 18 it is still taken.
        [TestCase(0f, 1)]
        [TestCase(39f, 1)]
        [TestCase(40f, -1)]
        public void OnLevel20_OnlyABrokenReturnWindow_ChangesTheNextBurrow(float hit, int spot)
        {
            foreach (float at in new[] { 14f, 16f, 18f })
            {
                var window = new WeakPointWindow();
                var windows = new BurrowWindows(window);
                windows.Reset();
                PlayWindow(window, windows, false, hit);
                int want = hit == 39f && at == 14f ? -1 : spot;
                Assert.AreEqual(want, PlanNext(windows, at, false).Spot, $"from {at}");
            }
        }

        [Test]
        public void ABrokenReturnWindow_CancelsOnlyTheNextBurrow()
        {
            var window = new WeakPointWindow();
            var windows = new BurrowWindows(window);
            windows.Reset();
            PlayWindow(window, windows, false, 40f);
            Assert.IsTrue(PlanNext(windows, 14f, false).Cancelled, "the first burrow pays for it");
            Assert.AreEqual(1, PlanNext(windows, 16f, false).Spot, "the second does not");
            Assert.IsFalse(windows.Offered);
            Assert.IsTrue(PlanNext(windows, 24f, true).Cancelled, "and none of it lets the last one past the gates");
        }

        [Test]
        public void AnUntouchedReturnWindowAlone_NeverLetsTheLastBurrowPassTheGates()
        {
            BurrowLandings landings = Landings(Drillhead);
            for (float at = 0f; at < landings.Road.Length; at += 0.5f)
            {
                foreach (int before in new[] { 0, 1, 2 })
                {
                    var window = new WeakPointWindow();
                    var windows = new BurrowWindows(window);
                    windows.Reset();
                    PlayWindow(window, windows, false, 0f);
                    for (int burrow = 0; burrow < before; burrow++)
                    {
                        windows.TakeBreak();
                    }

                    Assert.IsFalse(windows.Offered);
                    BurrowPlan plan = PlanNext(windows, at, true);
                    Assert.IsTrue(plan.Cancelled || !plan.PastGates || at > landings.LastGateProgress, $"last burrow from {at} after {before} others");
                }
            }
        }

        [Test]
        public void AnUntouchedWindowAfterAnOrdinaryBurrow_StillLetsTheLastOnePass_AndAHitOneDoesNot()
        {
            foreach (float returnHit in new[] { 0f, 20f, 40f })
            {
                var window = new WeakPointWindow();
                var windows = new BurrowWindows(window);
                windows.Reset();
                PlayWindow(window, windows, false, returnHit);
                windows.TakeBreak();
                PlayWindow(window, windows, true, 0f);
                BurrowPlan passes = PlanNext(windows, 24f, true, OldLayout());
                Assert.IsTrue(passes.PastGates, $"return window hit for {returnHit}");
                Assert.AreEqual(Power.LastTelegraphSeconds, passes.TelegraphSeconds);
            }

            var hitWindow = new WeakPointWindow();
            var hit = new BurrowWindows(hitWindow);
            hit.Reset();
            PlayWindow(hitWindow, hit, false, 0f);
            hit.TakeBreak();
            PlayWindow(hitWindow, hit, true, 1f);
            // CHANGED (S5 P2, ruling 178): a break counts for one burrow only.
            Assert.AreEqual(hitWindow.Break, hit.TakeBreak(), "the first burrow after the window pays for it");
            Assert.AreEqual(0f, hit.TakeBreak(), "the second does not");
            Assert.IsTrue(PlanNext(hit, 24f, true).Cancelled, "hit at all: it stays in front of the gates");

            hit.Reset();
            Assert.IsFalse(hit.Offered, "a pooled boss starts its next fight afresh");
            Assert.AreEqual(0f, hit.TakeBreak());
        }

        // ------------------------------------------------------------ the rocks are gameplay data

        [Test]
        public void TheValidator_TakesTheRocks_AndRefusesMisplacedOnes()
        {
            var errors = new List<string>();
            Assert.IsTrue(LevelValidator.Validate(Drillhead, errors), string.Join("\n", errors));
            // On the road; on open ground; too far from its landing; one too few.
            AssertRefused(0, new Vector2(3f, 8f), "covers");
            AssertRefused(0, new Vector2(3.7f, 9.8f), "covers");
            AssertRefused(1, new Vector2(2.5f, 24.3f), "lies more than");
            LevelDefinition fewer = Copy(Drillhead, so => so.FindProperty("_burrowRocks").arraySize = 2);
            Assert.IsFalse(LevelValidator.Validate(fewer, errors));
            Assert.IsTrue(errors.Any(e => e.Contains("2 burrow rocks for 3")), string.Join("\n", errors));
        }

        private void AssertRefused(int rock, Vector2 at, string because)
        {
            var errors = new List<string>();
            LevelDefinition moved = Copy(Drillhead, so => so.FindProperty("_burrowRocks").GetArrayElementAtIndex(rock).vector2Value = at);
            Assert.IsFalse(LevelValidator.Validate(moved, errors), $"rock {rock} at {at}");
            Assert.IsTrue(errors.Any(e => e.Contains(because)), string.Join("\n", errors));
        }

        // ------------------------------------------------------------ level 6 and the arena

        // Where the return dive came up before this round, from the frame logs of the old code (rM7b1_boss.sh, seed 7).
        // Those logs, with and without guns, were also compared frame by frame with this round's.
        [TestCase("C1_06", -16.5f, 10.5f)]
        [TestCase("arena", -15.5f, 9.5f)]
        public void ALevelWithoutSpots_KeepsItsBurrows(string key, float x, float z)
        {
            LevelDefinition level = key == "arena"
                ? AssetDatabase.LoadAssetAtPath<BossArenaDefinition>($"{DataRoot}/Levels/BossArena.asset").Level
                : Level(key);
            Assert.IsEmpty(level.BurrowSpots);
            Assert.IsEmpty(level.BurrowRocks);
            Assert.IsEmpty(Landings(level).All);
            BossField field = Field(level);
            Vector2Int[] road = level.MainRoad;
            Vector2Int cell = road[Mathf.RoundToInt(Power.ReturnToRoadShare * (road.Length - 1))];
            Vector3 from = level.Road.CentreOf(cell);
            Vector3 along = level.Road.DirectionAt(level.Grid.WorldToCell(from));
            bool found = BossRoutes.SurfaceOnRoad(field, from, along, 4f, RiseClip.EndOffset.x * BossScale, out Vector3 pivot)
                || (RoadLeg.LeavingNearest(road.Select(level.Road.CentreOf).ToArray(), from, out Vector3 turn, out along, out float leg)
                    && BossRoutes.SurfaceOnRoad(field, turn, along, Mathf.Min(4f, leg), RiseClip.EndOffset.x * BossScale, out pivot));
            Assert.IsTrue(found);
            Assert.AreEqual(0f, BossGeometry.FlatDistance(new Vector3(x, 0f, z), pivot), 1e-3f, pivot.ToString());
        }

        // ------------------------------------------------------------ the harvest drones' own stream

        [Test]
        public void AHarvestDrone_ChoosesTheSameOreFromTheSameSeed_AndLeavesTheGlobalStreamAlone()
        {
            LevelDefinition level = Drillhead;
            var medium = AssetDatabase.LoadAssetAtPath<DifficultyProfile>($"{DataRoot}/Difficulty/Medium.asset");
            System.Random Stream(int seed) => new LevelSession(level, medium, seed: seed).RandomFor(LevelSession.OreStream);
            string before = JsonUtility.ToJson(Random.state);
            int[] first = Choices(Stream(7));
            CollectionAssert.AreEqual(first, Choices(Stream(7)), "the same seed, the same ore");
            CollectionAssert.AreNotEqual(first, Choices(Stream(8)), "another seed draws otherwise");
            Assert.Greater(first.Distinct().Count(), 1, "near nodes are still mixed");
            Assert.AreEqual(before, JsonUtility.ToJson(Random.state), "the global stream was not touched");
        }

        private int[] Choices(System.Random stream)
        {
            var structures = new StructureRegistry();
            var nodes = new[] { new Vector3(5f, 0f, 0f), new Vector3(0f, 0f, 5.1f), new Vector3(-5.2f, 0f, 0f) };
            var body = new GameObject("Drone");
            _made.Add(body);
            var drone = body.AddComponent<Drone>();
            var harvest = AssetDatabase.LoadAssetAtPath<DroneDefinition>($"{DataRoot}/Drones/HarvestDrone.asset");
            drone.Initialize(harvest, Vector3.zero, DroneModifiers.None, new DroneWorld(Vector3.zero, structures, new RepairDispatcher(structures), new TargetRegistry(), null, nodes, stream));
            MethodInfo nearest = typeof(Drone).GetMethod("NearestNode", BindingFlags.Instance | BindingFlags.NonPublic);
            return Enumerable.Range(0, 30).Select(i => (int)nearest.Invoke(drone, null)).ToArray();
        }
    }
}
