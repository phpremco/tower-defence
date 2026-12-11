using System.Collections.Generic;
using Game.Balance;
using Game.Editor;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests
{
    /// <summary>
    /// Batch C2-L2: Ashen Reach's levels 6 to 10 as imported (TowerDefenseWorkers rC2P/PLAN_C2.md, section 2), and the
    /// model's three preparations for them. Each level exists on its map site with a valid map, its nests and sinkholes,
    /// four wave sets of its length, and the tint, look and story rows written for it; Kiln Run grants the Cryo Turret
    /// and Sinkhole Basin the Charged Slash; lava lies where the plan's table says; the two new creatures come as a
    /// teaser first and as troops a level later; the teasers are the same on every difficulty. The model: a creature out
    /// of a sinkhole loads and fights the sinkhole's own front, drawn or authored; the Charged Slash is priced once owned.
    /// </summary>
    public sealed class RoundC2L2Tests
    {
        private const string CampaignPath = "Assets/_Project/Data/Levels/CampaignCatalog.asset";
        private const string LevelFolder = "Assets/_Project/Data/Levels";
        private const string UnlocksPath = "Assets/_Project/Data/Unlocks/UnlockTable.asset";
        private const int Ashen = 1;
        private const int Difficulties = 4;
        private const int ShortestLevel = 24;
        private const int LongestLevel = 56;
        private const string LavaElement = "Fire";
        private const string FireWalker = "Slagstrider";
        private const string Digger = "Siftjaw";
        private const string CryoLevel = "C2_06";
        private const string FireTroopsLevel = "C2_07";
        private const string DiggerTeaserLevel = "C2_08";
        private const string SinkholeLevel = "C2_09";
        private const string LastLevel = "C2_10";
        private const string SlashPerk = "Perk_ChargedSlash";
        private const float LastThird = 2f / 3f;
        private const int NestSource = WaveComposer.NestSource;

        private static readonly string[] LavaLevels = { "C2_06", "C2_07", "C2_10" };

        // ---- The imported levels -------------------------------------------------------------------------------------

        [Test]
        public void EveryLevelOfTheBatch_StandsOnItsSite_WithAValidMap_ItsNestsAndSinkholes_AndItsWaves()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>(CampaignPath);
            Assert.IsNotNull(catalog, CampaignPath);
            for (int i = 0; i < ProjectGenerator.AshenBatchTwo.Length; i++)
            {
                string key = ProjectGenerator.AshenBatchTwo[i];
                LevelDefinition level = Level(key);
                int site = catalog.FirstNode(Ashen) + ProjectGenerator.AshenBatchOne.Length + i;
                Assert.AreSame(level, catalog.Nodes[site].Level, $"{key}: site {site - catalog.FirstNode(Ashen) + 1} of Ashen Reach");
                Assert.IsNotNull(level.SpawnOrigins, $"{key}: without spawn origins the game ignores its nests");
                var errors = new List<string>();
                LevelValidator.Validate(level, errors);
                CollectionAssert.IsEmpty(errors, $"{key}: the level validator");
                CampaignLevelSpec spec = LevelSpecs.ByKey(key);
                Assert.AreEqual(spec.Layout.Forward.Nests.Length + spec.Layout.Sinkholes.Length, level.Nests.Length, $"{key}: every written nest and sinkhole is on the map");
                Assert.IsNotNull(level.Waves, $"{key}: waves");
                Assert.AreEqual(Difficulties, level.Waves.Sets.Length, $"{key}: a wave set per difficulty");
                foreach (DifficultyProfile difficulty in catalog.Difficulties)
                {
                    Assert.AreEqual(spec.Waves.Waves, level.Waves.For(difficulty).Length, $"{key} {difficulty.name}: waves");
                }
            }
        }

        [Test]
        public void EveryLevel_WearsItsTintLookAndStory_WithOneSetPiece()
        {
            var meshes = new HashSet<string>();
            foreach (string key in ProjectGenerator.AshenBatchTwo)
            {
                CampaignLevelSpec spec = LevelSpecs.ByKey(key);
                Assert.AreEqual(LevelSpecs.AshenTint(key), spec.Tint, $"{key}: tint");
                Assert.IsNotNull(spec.Look, $"{key}: look");
                string mesh = LevelSpecs.AshenLook(key, default).Landmark.Mesh;
                Assert.IsTrue(meshes.Add(mesh), $"{key}: a set piece no other level of the batch has");
                LevelDefinition level = Level(key);
                Assert.AreEqual(1, level.Landmarks.Length, $"{key}: one set piece");
                Assert.AreEqual(mesh, level.Landmarks[0].Mesh, $"{key}: the landmark on the map");
                Assert.IsFalse(new BuildGrid(level).CanBuild(level.Landmarks[0].Cell), $"{key}: no gun is built where the set piece stands");

                StorySpec[] rows = LevelSpecs.AshenStory(key);
                Assert.Greater(rows.Length, 0, $"{key}: story rows");
                Assert.AreEqual(rows.Length, spec.Story.Length, $"{key}: its story is its rows");
                Assert.AreEqual(rows.Length, level.StoryTriggers.Length, $"{key}: every row is a trigger of the level");
            }

            foreach (string key in ProjectGenerator.AshenBatchOne)
            {
                Assert.IsFalse(meshes.Contains(LevelSpecs.AshenLook(key, default).Landmark.Mesh), $"{key}: its set piece is not reused in levels 6 to 10");
            }
        }

        [Test]
        public void KilnRun_CrossesItsRiverOnTwoSpans_AndNoGunStandsInTheRiver()
        {
            LevelDefinition level = Level(ProjectGenerator.AshenSpanLevel);
            Assert.AreEqual(2, level.Spans.Length, "two crossings");
            var grid = new BuildGrid(level);
            foreach (RoadSpan span in level.Spans)
            {
                Assert.IsNotEmpty(span.Intact, "a span piece of the set");
                UnityEngine.Vector2Int step = span.To - span.From;
                int cells = UnityEngine.Mathf.Max(UnityEngine.Mathf.Abs(step.x), UnityEngine.Mathf.Abs(step.y));
                step = new UnityEngine.Vector2Int(step.x / cells, step.y / cells);
                var across = new UnityEngine.Vector2Int(step.y, step.x);
                for (int i = 0; i <= cells; i++)
                {
                    for (int side = -2; side <= 2; side++)
                    {
                        Assert.IsFalse(grid.CanBuild(span.From + step * i + across * side), $"no build cell beside the span at {span.From + step * i}");
                    }
                }
            }
        }

        [Test]
        public void KilnRunGrantsTheCryoTurret_SinkholeBasinTheChargedSlash_AndNoOtherLevelAnything()
        {
            foreach (string key in ProjectGenerator.AshenBatchTwo)
            {
                LevelDefinition level = Level(key);
                if (key == CryoLevel)
                {
                    Assert.IsNotNull(level.Reward.NewTower, $"{key}: the Cryo Turret");
                    Assert.AreEqual(LevelSpecs.AshenCryo.Tower, level.Reward.NewTower.name);
                    Assert.AreEqual(key, LevelSpecs.AshenCryo.RewardLevel);
                }
                else
                {
                    Assert.IsNull(level.Reward.NewTower, $"{key}: no new gun");
                }

                if (key == SinkholeLevel)
                {
                    Assert.IsNotNull(level.Reward.HeroPerk, $"{key}: the Charged Slash");
                    Assert.AreEqual(SlashPerk, level.Reward.HeroPerk.name);
                }
                else
                {
                    Assert.IsNull(level.Reward.HeroPerk, $"{key}: no perk");
                }
            }
        }

        [Test]
        public void TheLengths_StayInThePlansBand_AndNeverShrink()
        {
            int before = LevelSpecs.ByKey(ProjectGenerator.AshenBatchOne[ProjectGenerator.AshenBatchOne.Length - 1]).Waves.Waves;
            foreach (string key in ProjectGenerator.AshenBatchTwo)
            {
                int waves = LevelSpecs.ByKey(key).Waves.Waves;
                Assert.That(waves, Is.InRange(ShortestLevel, LongestLevel), $"{key}: Ashen Reach runs 24 to 56 waves");
                Assert.GreaterOrEqual(waves, before, $"{key}: no shorter than the level before it");
                before = waves;
            }
        }

        [Test]
        public void LavaLies_WhereThePlansTableSays()
        {
            foreach (string key in ProjectGenerator.AshenBatchTwo)
            {
                ForwardDefenceSpec forward = LevelSpecs.ByKey(key).Layout.Forward;
                bool lava = forward.Islands.Length > 0 && forward.IslandLiquid == LavaElement;
                foreach (LiquidRect liquid in forward.Liquids)
                {
                    lava |= liquid.Element == LavaElement;
                }

                Assert.AreEqual(System.Array.IndexOf(LavaLevels, key) >= 0, lava, $"{key}: lava");
            }
        }

        [Test]
        public void TheNewCreatures_ComeAsATeaserFirst_AndAsTroopsALevelLater()
        {
            foreach (string key in ProjectGenerator.AshenBatchTwo)
            {
                WaveScriptSpec script = LevelSpecs.ByKey(key).Waves;
                bool fireTroops = System.Array.Exists(script.Troops, t => t.Enemy == FireWalker);
                bool diggerTroops = System.Array.Exists(script.Troops, t => t.Enemy == Digger);
                Assert.AreEqual(key == FireTroopsLevel || key == LastLevel, fireTroops, $"{key}: fire walkers as troops");
                Assert.AreEqual(key == SinkholeLevel || key == LastLevel, diggerTroops, $"{key}: diggers as troops");
                Assert.AreEqual(key == CryoLevel, System.Array.Exists(script.Teasers, t => t.Enemy == FireWalker), $"{key}: the fire walker's teaser");
                Assert.AreEqual(key == DiggerTeaserLevel, System.Array.Exists(script.Teasers, t => t.Enemy == Digger), $"{key}: the digger's teaser");
            }
        }

        // A teaser is outside the wave's budget and the same on every difficulty: the stored waves hold the spec's count on
        // each (the game multiplies a group's count by the difficulty's as it spawns it, as it does every group's).
        [Test]
        public void EveryTeaserOfTheBatch_IsStoredOnItsWave_TheSameOnEveryDifficulty_AndNowhereElse()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>(CampaignPath);
            foreach (string key in new[] { CryoLevel, DiggerTeaserLevel })
            {
                CampaignLevelSpec spec = LevelSpecs.ByKey(key);
                LevelDefinition level = Level(key);
                Assert.Greater(spec.Waves.Teasers.Length, 0, key);
                string creature = spec.Waves.Teasers[0].Enemy;
                foreach (DifficultyProfile difficulty in catalog.Difficulties)
                {
                    WaveDefinition[] waves = level.Waves.For(difficulty);
                    for (int w = 0; w < waves.Length; w++)
                    {
                        TeaserSpec teaser = System.Array.Find(spec.Waves.Teasers, t => t.Wave == w + 1);
                        int stored = 0;
                        foreach (SpawnGroup group in waves[w].Groups)
                        {
                            if (group.Enemy != null && group.Enemy.name == creature)
                            {
                                stored += group.Count;
                                Assert.IsNotNull(teaser, $"{key} {difficulty.name} wave {w + 1}: {creature} outside its teaser waves");
                                Assert.AreEqual(teaser.Nest > 0 ? SpawnSource.Nest : SpawnSource.Gate, group.Source, $"{key} wave {w + 1}: where the teaser comes from");
                                Assert.AreEqual(teaser.Nest, group.Nest, $"{key} wave {w + 1}: its nest");
                            }
                        }

                        Assert.AreEqual(teaser != null ? teaser.Count : 0, stored, $"{key} {difficulty.name} wave {w + 1}: {creature}");
                    }
                }

                foreach (TeaserSpec teaser in spec.Waves.Teasers)
                {
                    Assert.GreaterOrEqual(teaser.Wave, spec.Waves.Waves * LastThird, $"{key}: in the last third");
                }
            }
        }

        [Test]
        public void TheFireWalkersTeaser_WadesOutOfTheRiversNest()
        {
            CampaignLevelSpec spec = LevelSpecs.ByKey(CryoLevel);
            LevelDefinition level = Level(CryoLevel);
            foreach (TeaserSpec teaser in spec.Waves.Teasers)
            {
                Assert.Greater(teaser.Nest, 0, "from a nest");
                ElementNest nest = level.Nests[teaser.Nest - 1];
                Assert.AreEqual(Game.Core.Element.Fire, nest.Element, "the river's own");
                Assert.IsTrue(level.Terrain.IsLiquid(nest.Cell), "the nest lies in the lava");
            }
        }

        [Test]
        public void SinkholeBasin_HasTwoSinkholesBehindItsFirstGate_AndThreeFronts()
        {
            CampaignLevelSpec spec = LevelSpecs.ByKey(SinkholeLevel);
            LevelDefinition level = Level(SinkholeLevel);
            int sinkholes = 0;
            foreach (ElementNest nest in level.Nests)
            {
                sinkholes += nest.IsSinkhole ? 1 : 0;
            }

            Assert.AreEqual(2, sinkholes);
            Assert.AreEqual(LevelSpecs.SinkFirstSinkhole, level.Nests[level.Nests.Length - 2].OpensAtWave);
            Assert.AreEqual(LevelSpecs.SinkSecondSinkhole, level.Nests[level.Nests.Length - 1].OpensAtWave);
            LevelGeometry geometry = BalanceLedger.Geometry(level);
            Assert.AreEqual(spec.Layout.MaxFronts, geometry.Fronts.Count, "the long road, the track and the sinkholes");
            Assert.IsTrue(geometry.KnowsNests);
            int front = geometry.FrontOfNest(level.Nests.Length);
            Assert.Greater(front, 0, "the sinkholes are a front of their own");
            Assert.AreEqual(front, geometry.FrontOfNest(level.Nests.Length - 1), "one front for both: they come up behind the same gate");
            Assert.AreEqual(0, geometry.FrontOfNest(1), "the sand pit joins the long road's front");

            // No troop comes out of a sinkhole before it opens.
            foreach (TroopSpec troop in spec.Waves.Troops)
            {
                if (troop.Nest > level.Nests.Length - 2)
                {
                    Assert.GreaterOrEqual(troop.FirstWave, level.Nests[troop.Nest - 1].OpensAtWave, $"{troop.Enemy} out of sinkhole {troop.Nest}");
                }
            }
        }

        // ---- The model: sinkhole fronts (ruling 229, gap b) ------------------------------------------------------------

        private const int RoadLength = 40;
        private const int FirstGate = 10;
        private const int SecondGate = 30;
        private const int Sand = 4;
        private const int Fire = 1;
        private const int SinkholeOpens = 9;
        private const float Body = 100f;
        private const int Pack = 10;

        // One road, two gates, a sand pit before the first gate (nest 1), a sinkhole between the gates (nest 2, opens at
        // wave 9) and a fire nest before the first gate (nest 3).
        private static LevelInput SinkholeMap(bool knowsNests)
        {
            var roads = new List<RoadInput> { new RoadInput { PathIndex = 0, Waypoints = new[] { new Cell(0, 5), new Cell(RoadLength, 5) } } };
            var gates = new List<Cell> { new Cell(FirstGate, 5), new Cell(SecondGate, 5) };
            var level = new LevelInput { BaseHealth = 600f, GateHealth = 500f, Towers = new List<TowerStats>() };
            level.Geometry = LevelGeometry.Build(roads, new List<RoadInput>(), gates, gates[0], new List<Cell>(), 1f);
            var sinkholes = new List<Cell> { new Cell(20, 8) };
            level.Geometry.AddSinkholeFronts(FrontLedger.SinkholeFronts(level.Geometry.MainRoad, level.Geometry.Gates, sinkholes), new[] { 2 });
            if (knowsNests)
            {
                level.Geometry.SetNests(new[] { Sand, Sand, Fire }, new[] { 0, SinkholeOpens, 0 });
            }

            level.Shape.Gates.Add(new LevelShape.Gate { OnTrunk = true, Progress = FirstGate / (float)RoadLength });
            level.Shape.Gates.Add(new LevelShape.Gate { OnTrunk = true, Progress = SecondGate / (float)RoadLength });
            level.Shape.Lanes.Add(new LevelShape.Lane { PathIndex = 0, Length = RoadLength, TrunkShare = 1f });
            level.Shape.NestRemaining.Add(1f - 5f / RoadLength);
            level.Shape.NestRemaining.Add(1f - 20f / RoadLength);
            level.Shape.NestRemaining.Add(1f - 3f / RoadLength);
            return level;
        }

        private static WaveLoad NestWave(int number, int element, int nest)
        {
            var load = new WaveLoad { Number = number, StreamHealth = Pack * Body, GroundCount = Pack, MeanHealth = Body, GroundSpeed = 1f, Span = 30f, Window = 30f, GroundStrike = 2f };
            load.Groups.Add(new WaveGroup { Count = Pack, Health = Body, Speed = 1f, Source = NestSource, Nest = nest, Element = element });
            return load;
        }

        private static float[] StreamLoads(LevelInput level, WaveLoad load)
        {
            var stream = new float[level.Geometry.Fronts.Count];
            FrontLedger.Loads(level.Geometry, load, stream, new float[stream.Length]);
            return stream;
        }

        [Test]
        public void ADrawnGroup_LoadsTheFrontsOfTheNestsItIsDrawnFrom()
        {
            LevelInput level = SinkholeMap(true);
            Assert.AreEqual(2, level.Geometry.Fronts.Count, "the road and the sinkhole");
            CollectionAssert.AreEqual(new[] { 1 }, level.Geometry.NestsDrawnFor(Sand, SinkholeOpens - 1), "the sinkhole is shut");
            CollectionAssert.AreEqual(new[] { 1, 2 }, level.Geometry.NestsDrawnFor(Sand, SinkholeOpens));
            CollectionAssert.AreEqual(new[] { 1, 2 }, level.Geometry.NestsDrawnFor(Sand, 0), "a wave without a number counts every sinkhole as open");
            CollectionAssert.AreEqual(new[] { 3 }, level.Geometry.NestsDrawnFor(Fire, SinkholeOpens));

            float[] before = StreamLoads(level, NestWave(SinkholeOpens - 1, Sand, 0));
            Assert.AreEqual(Pack * Body, before[0], 0.01f, "before the sinkhole opens the sand's creatures all come out of the pit");
            Assert.AreEqual(0f, before[1], 0.01f);
            float[] after = StreamLoads(level, NestWave(SinkholeOpens, Sand, 0));
            Assert.AreEqual(Pack * Body / 2f, after[0], 0.01f, "then half of them");
            Assert.AreEqual(Pack * Body / 2f, after[1], 0.01f, "and half out of the sinkhole, on its front");
            float[] fire = StreamLoads(level, NestWave(SinkholeOpens, Fire, 0));
            Assert.AreEqual(0f, fire[1], 0.01f, "a fire creature never comes out of a sand sinkhole");
            float[] authored = StreamLoads(level, NestWave(SinkholeOpens, 0, 2));
            Assert.AreEqual(Pack * Body, authored[1], 0.01f, "an authored group is where it is written");
        }

        [Test]
        public void AMapThatDoesNotKnowItsNests_LoadsADrawnGroupOnTheRoadsFront_AsBefore()
        {
            LevelInput level = SinkholeMap(false);
            Assert.IsFalse(level.Geometry.KnowsNests);
            float[] loads = StreamLoads(level, NestWave(SinkholeOpens, Sand, 0));
            Assert.AreEqual(Pack * Body, loads[0], 0.01f);
            Assert.AreEqual(0f, loads[1], 0.01f);
        }

        [Test]
        public void TheRouteModel_FightsASinkholesCreatures_AtTheSinkholesGate()
        {
            LevelInput level = SinkholeMap(true);
            BalanceRules rules = BalanceRules.Default.HumanWithHero();
            RouteResult authored = RouteKill.Walk(level, NestWave(SinkholeOpens, 0, 2), rules, new List<RouteGun>());
            Assert.AreEqual(Pack * Body, authored.FrontStream[1], 0.01f, "all of it reaches the sinkhole front's gate");
            Assert.AreEqual(0f, authored.FrontStream[0], 0.01f);
            Assert.AreEqual(0f, authored.PassedStream, 0.01f, "none of it counts as past every queue");

            RouteResult drawn = RouteKill.Walk(level, NestWave(SinkholeOpens, Sand, 0), rules, new List<RouteGun>());
            Assert.AreEqual(Pack * Body / 2f, drawn.FrontStream[0], 0.01f, "the pit's half walks up to the first gate");
            Assert.AreEqual(Pack * Body / 2f, drawn.FrontStream[1], 0.01f, "the sinkhole's half to the second");

            RouteResult shut = RouteKill.Walk(level, NestWave(SinkholeOpens - 1, Sand, 0), rules, new List<RouteGun>());
            Assert.AreEqual(Pack * Body, shut.FrontStream[0], 0.01f, "a shut sinkhole sends nothing");
            Assert.AreEqual(0f, shut.FrontStream[1], 0.01f);
        }

        // ---- The model: the Charged Slash (ruling 229, gap a) ----------------------------------------------------------

        private const float SlashDamage = 150f;
        private const float SlashCooldown = 15f;
        private const float SlashBusy = 1.5f;
        private const float Crowd = 4f;

        private static HeroStats SlashHero() => new HeroStats
        {
            BladeDamage = 20f, BladeInterval = 1f,
            SlashPerkId = SlashPerk, SlashDamage = SlashDamage, SlashPeriod = SlashCooldown + SlashBusy, SlashBusySeconds = SlashBusy,
        };

        [Test]
        public void TheChargedSlash_IsPriced_OnlyOnceItsPerkIsOwned()
        {
            HeroStats hero = SlashHero();
            var none = new HashSet<string>();
            var owned = new HashSet<string> { SlashPerk };
            Assert.AreEqual(0f, hero.SlashDps(none, Crowd), "not owned: nothing");
            Assert.AreEqual(1f, hero.BladeShare(none), "and the blade never rests");
            Assert.AreEqual(0f, hero.SlashDps(null, Crowd));
            Assert.AreEqual(SlashDamage * Crowd / (SlashCooldown + SlashBusy), hero.SlashDps(owned, Crowd), 0.001f, "the full cut on the crowd, once a period");
            Assert.AreEqual(0f, hero.SlashDps(owned, 0f), "nothing to cut");
            Assert.AreEqual(1f - SlashBusy / (SlashCooldown + SlashBusy), hero.BladeShare(owned), 0.0001f, "the blade is still while the cut charges");
            Assert.AreEqual(0f, new HeroStats().SlashDps(owned, Crowd), "a hero whose data has no slash");
        }

        [Test]
        public void TheCampaignsHero_CarriesTheSlashOfHisData_AndOwnsItOnAshenCrossroadsOnly()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>(CampaignPath);
            var upgrades = AssetDatabase.LoadAssetAtPath<Game.Economy.UpgradeCatalog>(BalanceStages.UpgradesPath);
            var unlocks = AssetDatabase.LoadAssetAtPath<Game.Economy.UnlockTable>(UnlocksPath);
            CampaignModel model = BalanceLedger.Campaign(catalog, upgrades, unlocks.StartingTowerIds, BalanceSheet.Rules);
            Assert.AreEqual(SlashPerk, model.Hero.SlashPerkId);
            Assert.Greater(model.Hero.SlashDamage, 0f);
            Assert.Greater(model.Hero.SlashPeriod, model.Hero.SlashBusySeconds);
            Assert.Greater(model.Hero.SlashBusySeconds, 0f, "the hold and the charge");
            int first = catalog.FirstNode(Ashen);
            int basin = first + ProjectGenerator.AshenBatchOne.Length + System.Array.IndexOf(ProjectGenerator.AshenBatchTwo, SinkholeLevel);
            const int medium = 1;
            Assert.IsFalse(model.Hero.HasSlash(model.InputFor(basin, medium).HeroPerks), "the level that grants it is played without it");
            Assert.IsTrue(model.Hero.HasSlash(model.InputFor(basin + 1, medium).HeroPerks), "the next level has it");
            Assert.IsFalse(model.Hero.HasSlash(model.InputFor(first, medium).HeroPerks));
        }

        [Test]
        public void ATeaserFromANest_IsComposedAsANestGroup()
        {
            TeaserSpec teaser = WaveScripts.TeaserFromNest(FireWalker, 24, 2, 1);
            Assert.AreEqual(FireWalker, teaser.Enemy);
            Assert.AreEqual(24, teaser.Wave);
            Assert.AreEqual(2, teaser.Count);
            Assert.AreEqual(1, teaser.Nest);
            Assert.AreEqual(0, WaveScripts.Teaser(Digger, 25, 2).Nest, "a plain teaser walks in at the road's start");
        }

        private static LevelDefinition Level(string key)
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>($"{LevelFolder}/Level_{key}.asset");
            Assert.IsNotNull(level, $"Level_{key}: run ProjectGenerator.ApplyRoundC2L2");
            return level;
        }
    }
}
