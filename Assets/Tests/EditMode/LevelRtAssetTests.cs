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
    /// S5 level runtime, on the generated assets (editor only; not part of Tools/LevelRtLab): what the wave scripts
    /// assume about a level's roads holds for the level as built, and a level's road windows agree with its gates and
    /// its stored waves. Written outside Unity: run it first in the round that generates levels 11 to 20.
    /// </summary>
    public sealed class LevelRtAssetTests
    {
        private const string LevelsFolder = "Assets/_Project/Data/Levels";
        private const string CatalogPath = "Assets/_Project/Data/Levels/CampaignCatalog.asset";

        [Test]
        public void ExtraRoads_OfEveryScript_AreMainGroundRoadsOfTheLevelAsBuilt()
        {
            foreach (CampaignLevelSpec spec in LevelSpecs.All)
            {
                var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>($"{LevelsFolder}/Level_{spec.Key}.asset");
                if (level == null)
                {
                    continue;
                }

                var roads = new List<int>();
                FrontSplit.Roads(level, roads);
                Assert.AreEqual(spec.Waves.ExtraRoads.Length, Mathf.Max(0, roads.Count - 2), $"{spec.Key}: the script names every main road after the second");
                for (int i = 0; i < spec.Waves.ExtraRoads.Length; i++)
                {
                    Assert.AreEqual(roads[2 + i], spec.Waves.ExtraRoads[i], $"{spec.Key}: extra road {i + 1} is the level's main road {i + 3}");
                }

                if (spec.Waves.SplitFronts && roads.Count >= 2)
                {
                    Assert.AreEqual(roads.Count, spec.Waves.FrontGround.Length, $"{spec.Key}: a ground per front");
                }
            }
        }

        [Test]
        public void RoadWindows_OfEveryLevel_AgreeWithItsGatesAndItsWaves()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>(CatalogPath);
            Assert.IsNotNull(catalog, CatalogPath);
            foreach (string guid in AssetDatabase.FindAssets("t:LevelDefinition", new[] { LevelsFolder }))
            {
                var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                var errors = new List<string>();
                RouteChecks.Check(level, catalog.Difficulties, errors);
                Assert.IsEmpty(errors, string.Join("\n", errors));
            }
        }

        [Test]
        public void RoadWindows_AreWrittenAsTheSpecHasThem()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>(CatalogPath);
            foreach (CampaignLevelSpec spec in LevelSpecs.All)
            {
                var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>($"{LevelsFolder}/Level_{spec.Key}.asset");
                if (level == null)
                {
                    continue;
                }

                Assert.AreEqual(spec.Routes.Length, level.Routes.Length, spec.Key);
                for (int r = 0; r < spec.Routes.Length; r++)
                {
                    Assert.AreEqual(RouteScheduleSpec.PathOf(spec.Routes[r].Road), level.Routes[r].PathIndex, $"{spec.Key}: the road's path");
                    for (int d = 0; d < catalog.Difficulties.Count; d++)
                    {
                        for (int wave = 1; wave <= spec.Waves.Waves; wave++)
                        {
                            Assert.AreEqual(spec.Routes[r].OpenOn(wave, d), level.Routes[r].OpenOn(wave, catalog.Difficulties[d]), $"{spec.Key} difficulty {d} wave {wave}");
                        }
                    }
                }
            }
        }

        // Review ruling 1: a base has one front on every level, the centre map (C1_16) included. Every ground road
        // that reaches the base walks the main road's last cells, so it arrives from the same side: the base's
        // facing, turret sides, drone docks and the hero's post need no second front, and the validator's footprint
        // rule (the base set back past the road's end, one cell of doorstep) holds as it does everywhere.
        [Test]
        public void EveryGroundRoad_ReachesTheBaseFromTheSameSide_TheCentreMapIncluded()
        {
            foreach (CampaignLevelSpec spec in LevelSpecs.All)
            {
                var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>($"{LevelsFolder}/Level_{spec.Key}.asset");
                if (level == null)
                {
                    continue;
                }

                Vector2Int[] main = level.MainRoad;
                Vector2Int baseCell = main[main.Length - 1];
                Vector2Int mainStep = StepOf(main[main.Length - 2], baseCell);
                for (int p = 0; p < level.Paths.Length; p++)
                {
                    Vector2Int[] road = level.Paths[p].Waypoints;
                    if (level.Paths[p].Flying || road == null || road.Length < 2 || road[road.Length - 1] != baseCell)
                    {
                        continue;
                    }

                    Assert.AreEqual(mainStep, StepOf(road[road.Length - 2], baseCell), $"{spec.Key} path {p}: one front, every road comes in along the main road's last leg");
                }

                if (spec.Layout.Forward != null && spec.Layout.Forward.CentreBase)
                {
                    var errors = new List<string>();
                    LevelValidator.ValidateLayout(level, errors);
                    Assert.IsEmpty(errors, $"{spec.Key}: " + string.Join("\n", errors));
                }
            }
        }

        private static Vector2Int StepOf(Vector2Int from, Vector2Int to) =>
            new Vector2Int(System.Math.Sign(to.x - from.x), System.Math.Sign(to.y - from.y));

        /// <summary>
        /// The event kinds a generated level may carry that do nothing yet: none since S5 M1 gave
        /// <see cref="LevelEventKind.BossCameo"/> its row (level 20, wave <c>LevelSpecs.DrillCameoWave</c>, 33). The
        /// same list is in <c>LevelRtEventsTests</c>, on the specs.
        /// </summary>
        private static readonly LevelEventKind[] KnownPendingKinds = { };

        // Review ruling 7: the validator warns of every event kind without behaviour, and what it warns of is exactly
        // what is known to be pending: a new kind without behaviour, or a level that carries one unseen, fails here.
        [Test]
        public void TheValidatorWarns_OfEventKindsWithoutBehaviour_AndOnlyOfTheKnownOnes()
        {
            foreach (CampaignLevelSpec spec in LevelSpecs.All)
            {
                var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>($"{LevelsFolder}/Level_{spec.Key}.asset");
                if (level == null)
                {
                    continue;
                }

                var expected = new List<LevelEventKind>();
                LevelEventSchedule.Pending(spec.Events, expected);
                var pending = new List<LevelEventKind>();
                LevelEventSchedule.Pending(level.Events, pending);
                Assert.AreEqual(string.Join(",", expected), string.Join(",", pending), $"{spec.Key}: the level carries the pending kinds its spec writes");
                foreach (LevelEventKind kind in pending)
                {
                    Assert.Contains(kind, KnownPendingKinds, $"{spec.Key}: {kind} has no behaviour and is not known to be pending");
                }

                var warnings = new List<string>();
                LevelValidator.Warnings(level, warnings);
                Assert.AreEqual(pending.Count, warnings.Count, $"{spec.Key}: one warning per pending kind\n" + string.Join("\n", warnings));
            }
        }

        // Review ruling 2: one gate for a hidden wave. Whoever reads the coming wave reads LevelContext.PreviewWave.
        [Test]
        public void ASquall_HidesTheNextWave_ThroughTheContextsOneGate()
        {
            var level = ScriptableObject.CreateInstance<LevelDefinition>();
            var context = new LevelContext(level, null, null, null, null, null, null, null, null, null, 6, true);
            var wave = new WaveDefinition(new SpawnGroup[0]);
            context.NextWave = wave;
            Assert.AreSame(wave, context.PreviewWave, "a level without events hides nothing");

            context.Events = new LevelEventSchedule(new[] { LevelEvent.Whiteout(3, 4) });
            foreach (int started in new[] { 0, 1, 4, 5 })
            {
                context.WaveNumber = started;
                Assert.IsFalse(context.NextWaveHidden, $"{started} waves started");
                Assert.AreSame(wave, context.PreviewWave, $"{started} waves started");
            }

            foreach (int started in new[] { 2, 3 })
            {
                context.WaveNumber = started;
                Assert.IsTrue(context.NextWaveHidden, $"{started} waves started: the next wave is inside the squall");
                Assert.IsNull(context.PreviewWave, $"{started} waves started");
            }

            context.NextWave = null;
            Assert.IsFalse(context.NextWaveHidden, "after the last wave nothing is hidden: there is nothing");
            Assert.IsNull(context.PreviewWave);
            Object.DestroyImmediate(level);
        }
    }
}
