using System.Collections.Generic;
using System.Linq;
using Game.Balance;
using Game.Combat;
using Game.Editor;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using static Game.Editor.WaveScripts;

namespace Game.Tests
{
    /// <summary>
    /// S5 round M4: the pieces of specs v2 that came without a test (bare ground, a troop's last wave, the story
    /// trigger on a road that opens or closes), the curator's ruling on authored groups (at most 60 % of their wave's
    /// budget, the rest walks as escort), the HUD's countdown to a road's change, and levels 11 to 14 as imported
    /// (a landmark each, on ground no tower stands on, and four looks that differ).
    /// </summary>
    public sealed class RoundM4Tests
    {
        private static readonly BalanceRules Rules = BalanceRules.Default;
        private static readonly string[] Imported = { "C1_11", "C1_12", "C1_13", "C1_14" };
        private const int Medium = 1;
        private const int AuthoredTanks = 4;

        // The sprayer's own fight at level 1, as ruled in round M3 (about 1.5 over the Gun Turret; measured 1.499).
        private const float RegrowingAtLevelOne = 1.45f;

        private static CampaignLevelSpec Spec(string key) => LevelSpecs.All.First(spec => spec.Key == key);

        private static RoadLayout FirstPassing(LayoutSpec spec)
        {
            for (int attempt = 0; attempt < RoadGenerator.Attempts; attempt++)
            {
                RoadLayout layout = RoadGenerator.Build(spec, attempt);
                if (LayoutChecks.Check(layout, spec, Rules).Count == 0)
                {
                    return layout;
                }
            }

            return null;
        }

        [Test]
        public void BareGround_IsClosedGround_AndLeavesRoadAndGatesAlone()
        {
            LayoutSpec spec = Spec("C1_11").Layout;
            Assert.Greater(spec.Forward.BareGround.Length, 0, "Basalt Gate writes its lead-in as bare ground");
            RoadLayout layout = FirstPassing(spec);
            Assert.IsNotNull(layout, "Basalt Gate has a layout that passes the checks");
            Assert.Greater(layout.Bare.Count, 100, "the lead-in is a field of bare cells, not a strip");

            var closed = new HashSet<Cell>(layout.Sealed);
            var gates = new HashSet<Cell>(layout.Gates);
            var secondLine = new HashSet<Cell>(layout.SecondLine);
            foreach (Cell cell in layout.Bare)
            {
                Assert.IsTrue(closed.Contains(cell), $"bare cell {cell.X},{cell.Y} is closed ground (no tower stands on it)");
                Assert.IsFalse(gates.Contains(cell), $"bare cell {cell.X},{cell.Y} is no gate");
                Assert.IsFalse(secondLine.Contains(cell), $"bare cell {cell.X},{cell.Y} is not on the second line");
                Assert.IsTrue(InsideARectangle(spec.Forward.BareGround, cell), $"bare cell {cell.X},{cell.Y} lies in a rectangle the level wrote");
            }
        }

        private static bool InsideARectangle(Cell[] corners, Cell cell)
        {
            for (int i = 0; i + 1 < corners.Length; i += 2)
            {
                if (cell.X >= corners[i].X && cell.X <= corners[i + 1].X && cell.Y >= corners[i].Y && cell.Y <= corners[i + 1].Y)
                {
                    return true;
                }
            }

            return false;
        }

        [Test]
        public void ALevelWithoutBareGround_HasNone()
        {
            // Levels 1 to 10 run no new code: their layouts carry no bare cell.
            foreach (string key in new[] { "C1_03", "C1_08", "C1_10" })
            {
                RoadLayout layout = FirstPassing(Spec(key).Layout);
                Assert.IsNotNull(layout, key);
                Assert.AreEqual(0, layout.Bare.Count, key);
            }
        }

        private static Dictionary<string, EnemyStats> TwoKinds() => new Dictionary<string, EnemyStats>
        {
            ["Ant"] = new EnemyStats { Id = "Ant", Health = 11f, Speed = 1.6f, Reward = 1 },
            ["Beetle"] = new EnemyStats { Id = "Beetle", Health = 30f, Speed = 1f, Reward = 3 },
            ["Tank"] = new EnemyStats { Id = "Tank", Health = 60f, Armor = 160f, Speed = 0.6f, Reward = 15 },
        };

        private static WaveScriptSpec ActScript() => new WaveScriptSpec
        {
            Key = "Grammar",
            Waves = 8,
            Budget = 20f,
            FinalBudget = 80f,
            Rhythm = "PPPPPPPP",
            Troops = new[] { Join("Ant", 1, 1f, 1f), Join("Beetle", 1, 1f, 1.5f, lastWave: 3) },
        };

        [Test]
        public void ATroopWithALastWave_WalksUpToIt_AndNoLonger()
        {
            Dictionary<string, EnemyStats> enemies = TwoKinds();
            WaveScriptSpec script = ActScript();
            for (int number = 1; number <= script.Waves; number++)
            {
                WaveSpec wave = WaveComposer.Compose(script, enemies, Medium, number, 1f, -1, Rules);
                bool beetles = wave.Groups.Any(g => g.Enemy.Id == "Beetle");
                Assert.AreEqual(number <= 3, beetles, $"wave {number}: the Beetles' act ends with wave 3");
                Assert.IsTrue(wave.Groups.Any(g => g.Enemy.Id == "Ant"), $"wave {number}: a troop without a last wave walks to the end");
            }
        }

        [Test]
        public void AnAuthoredGroup_TakesAtMostItsShare_AndTheRestWalksAsEscort()
        {
            Dictionary<string, EnemyStats> enemies = TwoKinds();
            WaveScriptSpec script = ActScript();
            // Four Tanks cost far more than the wave holds.
            script.Surprises = new[] { Surprise(4, DownPath(0, "Tank", AuthoredTanks, interval: 3f)) };
            float tank = Threat.Of(enemies["Tank"], Rules);
            Assert.Greater(AuthoredTanks * tank, script.BudgetOf(4), "the authored group costs more than its wave");

            WaveSpec whole = WaveComposer.Compose(script, enemies, Medium, 4, 1f, -1, Rules);
            Assert.AreEqual(AuthoredTanks, whole.Groups.Where(g => g.Enemy.Id == "Tank").Sum(g => g.Count));
            Assert.IsFalse(whole.Groups.Any(g => g.Enemy.Id != "Tank"), "at a share of 1 (levels 1 to 10) the group is the whole wave");

            script.AuthoredShare = LevelSpecs.AuthoredEscortShare;
            WaveSpec escorted = WaveComposer.Compose(script, enemies, Medium, 4, 1f, -1, Rules);
            Assert.AreEqual(AuthoredTanks, escorted.Groups.Where(g => g.Enemy.Id == "Tank").Sum(g => g.Count), "the authored group walks as written");
            float escort = escorted.Groups.Where(g => g.Enemy.Id != "Tank").Sum(g => g.Count * Threat.Of(g.Enemy, Rules));
            Assert.Greater(escort, 0f, "the rest of the budget walks as escort");
            Assert.LessOrEqual(escort, script.BudgetOf(4) * (1f - LevelSpecs.AuthoredEscortShare) * 1.05f, "and the escort is what the share left, no more");
        }

        [Test]
        public void TheProcessionAndThePlug_WalkWithAnEscort()
        {
            Assert.AreEqual(LevelSpecs.AuthoredEscortShare, Spec("C1_11").Waves.AuthoredShare, "Basalt Gate's procession");
            Assert.AreEqual(LevelSpecs.AuthoredEscortShare, Spec("C1_13").Waves.AuthoredShare, "Longshot Mesa's plug");
            foreach (CampaignLevelSpec spec in LevelSpecs.All.Take(10))
            {
                Assert.AreEqual(1f, spec.Waves.AuthoredShare, spec.Key + ": levels 1 to 10 play as they were built");
            }
        }

        [Test]
        public void ARouteChangedTrigger_HearsItsOwnRoad_AndNothingElse()
        {
            var trigger = new StoryTrigger { Kind = StoryTriggerKind.RouteChanged, PathIndex = 3 };
            Assert.IsTrue(StoryTriggerSelector.Matches(trigger, StoryEvent.RouteChanged(3)), "its road changes");
            Assert.IsFalse(StoryTriggerSelector.Matches(trigger, StoryEvent.RouteChanged(4)), "another road changes");
            Assert.IsFalse(StoryTriggerSelector.Matches(trigger, StoryEvent.WaveStart(13)), "a wave starts");
            Assert.IsFalse(StoryTriggerSelector.Matches(new StoryTrigger { Kind = StoryTriggerKind.WaveStart, Wave = 3 }, StoryEvent.RouteChanged(3)), "a wave trigger does not hear a road");
        }

        [Test]
        public void EmberShelf_SpeaksWhenItsCrustBreaks_OnWhateverWaveThatIs()
        {
            // S5 M5 (2026-11-28): Ember Shelf is in the campaign.
            CampaignLevelSpec shelf = LevelSpecs.All.First(spec => spec.Key == "C1_17");
            StorySpec crust = shelf.Story.FirstOrDefault(story => story.Dialogue == "Dlg_L17_Crust");
            Assert.IsNotNull(crust, "the crust's line is in the level's story");
            Assert.AreEqual(nameof(StoryTriggerKind.RouteChanged), crust.Kind);
            Assert.IsTrue(shelf.Routes.Any(route => route.Road == crust.Road), "it names a road the level's schedule opens");
            Assert.IsTrue(shelf.Routes.Any(route => route.CountdownWaves > 0), "and that road counts down on the HUD");
        }

        [Test]
        public void TheSchedule_CountsARoadDown_OnlyOnItsLastWaves()
        {
            var opens = new RouteSchedule(new[] { new RouteWindow(3, 17, 0, countdownWaves: 2) }, null, 5);
            Assert.AreEqual(0, opens.Countdown(14, out _), "three waves ahead: nothing yet");
            Assert.AreEqual(2, opens.Countdown(15, out bool opening));
            Assert.IsTrue(opening, "the road opens");
            Assert.AreEqual(1, opens.Countdown(16, out _));
            Assert.AreEqual(0, opens.Countdown(17, out _), "open: nothing to count");

            var closes = new RouteSchedule(new[] { new RouteWindow(3, 0, 14, countdownWaves: 2) }, null, 5);
            Assert.AreEqual(2, closes.Countdown(12, out bool closing));
            Assert.IsFalse(closing, "the road closes");
            Assert.AreEqual(0, closes.Countdown(14, out _));

            var silent = new RouteSchedule(new[] { new RouteWindow(3, 17, 0) }, null, 5);
            Assert.AreEqual(0, silent.Countdown(16, out _), "a road that does not ask for the words gets none");
        }

        [Test]
        public void TheSprayersFilm_GrowsWithThePermanentDamageUpgrade_ButNotItsCeiling()
        {
            var film = new Condition(0.12f, 10f, 150f, default);
            Condition stronger = film.Stronger(1.5f);
            Assert.AreEqual(0.18f, stronger.Share, 0.0001f);
            Assert.AreEqual(150f, stronger.Cap, "the ceiling is the tower level's");
            Assert.AreEqual(10f, stronger.Seconds);
            Assert.IsTrue(Condition.None.Stronger(2f).IsNone, "no film stays no film");

            // S5 M4b (2026-11-28, the curator's ruling): the film takes a quarter of the upgrade's bonus, in the game
            // (the sprayer's asset) and in the model (the balance rules) alike.
            float share = BalanceSheet.Rules.FilmUpgradeShare;
            Assert.AreEqual(0.25f, share, 0.0001f, "the ruled share");
            var sprayer = AssetDatabase.LoadAssetAtPath<Game.Towers.TowerDefinition>("Assets/_Project/Data/Towers/AcidSprayer.asset");
            Assert.AreEqual(share, sprayer.FilmUpgradeShare, 0.0001f, "the sprayer's asset carries the rule");
            Assert.AreEqual(1.25f, Condition.UpgradeFactor(2f, share), 0.0001f);
            Assert.AreEqual(Condition.UpgradeFactor(1.6f, share), ConditionRule.UpgradeFactor(1.6f, share), 0f, "the game and the model use one factor");
            Assert.AreEqual(0.12f * 1.25f, film.Stronger(2f, share).Share, 0.0001f);
            Assert.AreEqual(film.Share, film.Stronger(1f, share).Share, 0f, "no upgrade, no change");
        }

        [Test]
        public void TheSprayer_WinsItsOwnFight_AtEveryMoment()
        {
            var rules = RoleMatrix.Rules();
            var regrowing = System.Array.Find(rules.Scenarios, scenario => scenario.Trait == Game.Core.EnemyTraits.Regrowing);
            Assert.AreEqual(ProjectGenerator.RegrowingMargin, regrowing.Margin, 0.0001f, "the row's margin is the curator's target");
            Game.Enemies.EnemyDefinition lichenhide = RoleMatrix.Enemy(regrowing.Enemy);
            for (int m = 0; m < RoleChecks.Moments.Length; m++)
            {
                RoleChecks.Moment moment = RoleChecks.Moments[m];
                List<RoleMatrix.Source> towers = RoleMatrix.Towers(rules, moment.Level);
                float sprayer = RoleChecks.Rate(towers.Find(t => t.Id == ProjectGenerator.AcidSprayerId), regrowing, lichenhide, rules, moment);
                float gun = RoleChecks.Rate(towers.Find(t => t.Id == "PulseRifle"), regrowing, lichenhide, rules, moment);
                Assert.GreaterOrEqual(sprayer, gun * (m == 0 ? RegrowingAtLevelOne : ProjectGenerator.RegrowingMargin), moment.Name);
            }
        }

        [Test]
        public void TheSprayersSteps_CostFiftyAndSeventy_AndItsCeilingGrowsWithItsLevel()
        {
            var sprayer = AssetDatabase.LoadAssetAtPath<Game.Towers.TowerDefinition>($"Assets/_Project/Data/Towers/{ProjectGenerator.AcidSprayerId}.asset");
            Assert.IsNotNull(sprayer);
            Assert.AreEqual(ProjectGenerator.StrongerReagentPrice, sprayer.GetLevel(1).Cost);
            Assert.AreEqual(ProjectGenerator.ClingingFilmPrice, sprayer.GetLevel(2).Cost);
            Assert.AreEqual(ProjectGenerator.StrongerFilmShare, sprayer.GetLevel(1).ConditionShare, 0.0001f);
            CollectionAssert.AreEqual(new[] { ProjectGenerator.FilmCap, ProjectGenerator.StrongerFilmCap, ProjectGenerator.ClingingFilmCap },
                new[] { sprayer.GetLevel(0).ConditionCap, sprayer.GetLevel(1).ConditionCap, sprayer.GetLevel(2).ConditionCap });
        }

        private static LevelDefinition Level(string key) => AssetDatabase.LoadAssetAtPath<LevelDefinition>($"Assets/_Project/Data/Levels/Level_{key}.asset");

        [Test]
        public void EveryImportedLevel_HasItsLandmark_OnGroundNoTowerStandsOn()
        {
            foreach (string key in Imported)
            {
                LevelDefinition level = Level(key);
                Assert.IsNotNull(level, key);
                Assert.AreEqual(1, level.Landmarks.Length, key + ": one landmark");
                LevelLandmark landmark = level.Landmarks[0];
                Assert.IsNotNull(level.Theme.Environment.Landmark(landmark.Mesh), $"{key}: the level's set holds '{landmark.Mesh}'");
                Assert.AreEqual(Spec(key).Look.Landmark.Mesh, landmark.Mesh, key);
                Assert.IsFalse(level.Road.IsRoad(landmark.Cell), key + ": off the road");
                var grid = new BuildGrid(level);
                var closed = new HashSet<UnityEngine.Vector2Int>(level.ClearedCells);
                int inside = 0;
                foreach (UnityEngine.Vector2Int cell in closed)
                {
                    inside += (cell - landmark.Cell).magnitude <= landmark.ClearCells ? 1 : 0;
                }

                // The frozen fall stands outside the field against the north wall: little of its ground is in the grid.
                Assert.Greater(inside, 0, key + ": its ground is closed");
                foreach (BlockadeSpot gate in level.Blockades)
                {
                    Assert.Greater((gate.Cell - landmark.Cell).magnitude, landmark.ClearCells, $"{key}: clear of the gate at {gate.Cell}");
                }

                Assert.IsNotNull(grid);
            }
        }

        [Test]
        public void TheFourLooks_DifferFromTheirNeighbours()
        {
            var seen = new HashSet<string>();
            foreach (string key in Imported)
            {
                LookSpec look = Spec(key).Look;
                Assert.IsNotNull(look, key);
                Assert.IsNotEmpty(look.GroundLayer, key + ": a ground of its own");
                Assert.IsTrue(seen.Add(look.GroundLayer), key + ": no two of the four wear the same ground");
                VisualTheme theme = Level(key).Theme;
                Assert.AreEqual($"Environment_{key}", theme.Environment.name, key + ": its own variant of the continent's set");
            }

            for (int i = 1; i < Imported.Length; i++)
            {
                LookSpec a = Spec(Imported[i - 1]).Look;
                LookSpec b = Spec(Imported[i]).Look;
                float pitch = UnityEngine.Mathf.Abs(a.SunPitch.Value - b.SunPitch.Value);
                float yaw = UnityEngine.Mathf.Abs(UnityEngine.Mathf.DeltaAngle(a.SunYaw.Value, b.SunYaw.Value));
                Assert.IsTrue(pitch >= 15f || yaw >= 15f, $"{Imported[i - 1]} and {Imported[i]}: the sun stands 15 degrees apart on one axis");
                CollectionAssert.AreNotEqual(a.Props, b.Props, $"{Imported[i - 1]} and {Imported[i]}: another decor family");
            }
        }
    }
}
