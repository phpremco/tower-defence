using System.Collections.Generic;
using System.Linq;
using Game.Balance;
using Game.Combat;
using Game.Core;
using Game.Editor;
using Game.Enemies;
using Game.Hero;
using Game.Levels;
using Game.Towers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Round C3-B1: the rules of what Northern Crown's levels 6 to 10 bring. The mending threads in the balance model, the
    /// Corrosive Blast against its parents (ruling 278) and in the role table, the Arc Blade, the announced whiteout, the
    /// causeway and vein pieces, and the proof maps that wear the five looks. The creatures and the gun at work are the Play
    /// Mode half (RoundC3B1PlayTests).
    /// </summary>
    public sealed class RoundC3B1Tests
    {
        private const string Data = "Assets/_Project/Data/";
        private const float Near = 1e-4f;

        private static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(Data + path + ".asset");
            Assert.IsNotNull(asset, path);
            return asset;
        }

        private static EnemyDefinition Creature(string id) => Load<EnemyDefinition>("Enemies/" + id);

        private static TowerDefinition Gun(string id) => Load<TowerDefinition>("Towers/" + id);

        // ---- mending -------------------------------------------------------------------------------------------------

        [Test]
        public void OnlyTheWeaverAndItsMatron_Mend_AndNeverMoreThanAShareOfABody()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:EnemyDefinition", new[] { Data + "Enemies" }))
            {
                var enemy = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                bool weaver = enemy.name == ProjectGenerator.HoarweaverId || enemy.name == ProjectGenerator.HoarMatronId;
                Assert.AreEqual(weaver, enemy.Mend.Mends, enemy.name);
                if (weaver)
                {
                    Assert.That(enemy.Mend.LifeShare, Is.InRange(0.1f, 0.99f), "a wave can always be broken: no body comes back whole");
                    Assert.Less(enemy.Mend.SelfLifeShare, enemy.Mend.LifeShare);
                    Assert.Less(enemy.Mend.SelfSharePerThread * enemy.Mend.Threads, 0.06f, "every gun on the weaver outdoes what it gets back");
                }
            }
        }

        [Test]
        public void TheModel_AddsWhatTheThreadsGiveBack_AndNothingToAWaveWithoutAWeaver()
        {
            var rules = new BalanceRules();
            var easy = new DifficultyStats();
            EnemyStats prowler = BalanceLedger.Stats(Creature("Prowler"));
            EnemyStats weaver = BalanceLedger.Stats(Creature(ProjectGenerator.HoarweaverId));
            GroupSpec Pack(EnemyStats enemy, int count, int path = 0) => new GroupSpec { Enemy = enemy, Count = count, Interval = 0.8f, Path = path };

            var plain = new WaveSpec { Groups = { Pack(prowler, 5) } };
            Assert.IsFalse(MendRule.Mends(plain));
            Assert.AreEqual(1f, MendRule.BodyFactor(plain, plain.Groups[0], easy, rules), Near);

            var mended = new WaveSpec { Groups = { Pack(prowler, 5), Pack(weaver, 2) } };
            Assert.IsTrue(MendRule.Mends(mended));
            float factor = MendRule.BodyFactor(mended, mended.Groups[0], easy, rules);
            Assert.Greater(factor, 1.05f, "the pack is tougher");
            Assert.LessOrEqual(factor, 1f + weaver.MendLifeShare, "never past what the game's budget allows");

            var apart = new WaveSpec { Groups = { Pack(prowler, 5), Pack(weaver, 2, path: 1) } };
            Assert.AreEqual(1f, MendRule.BodyFactor(apart, apart.Groups[0], easy, rules), Near, "a weaver on another road mends nobody here");
        }

        [Test]
        public void TheInputHash_ReadsTheThreadsAndTheArc_OnlyWhereThereAreAny()
        {
            EnemyStats weaver = BalanceLedger.Stats(Creature(ProjectGenerator.HoarweaverId));
            EnemyStats prowler = BalanceLedger.Stats(Creature("Prowler"));
            Assert.AreEqual(5, weaver.MendThreads);
            Assert.AreEqual(0, prowler.MendThreads);
            Assert.AreEqual(0f, prowler.MendLifeShare);
        }

        // ---- the level bosses ----------------------------------------------------------------------------------------

        [Test]
        public void BothLevelBosses_AreBigSlowIce_ThatHurtGunsAndGates_AndShrugOffAFilm()
        {
            var rules = Load<CombatRules>("Balance/CombatRules");
            foreach (string id in new[] { ProjectGenerator.HoarMatronId, ProjectGenerator.FloebreakerId })
            {
                EnemyDefinition boss = Creature(id);
                Assert.IsTrue(boss.IsBoss, id);
                Assert.AreEqual(CreatureFamily.Ice, boss.Family, id);
                Assert.LessOrEqual(boss.Speed, 0.6f, id);
                Assert.Greater(boss.AttackDamage, 0f, id);
                Assert.Greater(boss.BlockadeDamage, 50f, id);
                Assert.AreEqual(rules.BossFilmDamageFactor, boss.FilmDamageFactor, Near, id);
                Assert.IsTrue(boss.Abilities.Any(a => a.HurtsStructures), id + " has a power that reaches the guns");
                Assert.IsTrue(boss.Abilities.Any(a => a.Kind == BossAbilityKind.Spawn), id + " never walks alone");
                Assert.IsNotNull(boss.Art, id);
            }

            Assert.IsFalse(Creature(ProjectGenerator.FloebreakerId).Mend.Mends);
        }

        // ---- the Corrosive Blast ---------------------------------------------------------------------------------------

        [Test]
        public void TheCorrosiveBlast_LeavesTheSprayersFilm_NoStronger_OnEveryBodyOfItsBlast()
        {
            TowerDefinition gun = Gun(ProjectGenerator.CorrosiveBlastId);
            TowerDefinition sprayer = Gun(ProjectGenerator.AcidSprayerId);
            Assert.IsNull(gun.ConditionProblem());
            Assert.IsNull(gun.SplashTargetsProblem());
            Assert.AreEqual(TargetLayers.Ground, gun.Targets);
            Assert.AreEqual(sprayer.FilmUpgradeShare, gun.FilmUpgradeShare, Near);
            for (int level = 0; level < 3; level++)
            {
                Assert.Greater(gun.SplashTargetsAt(level), Gun("Cannon").SplashTargetsAt(level), "a wider group than the Cannon's");
                Assert.LessOrEqual(gun.ConditionAt(level).Share, sprayer.ConditionAt(2).Share, "a film is a film: strongest wins, none adds up");
                Assert.LessOrEqual(gun.ConditionAt(level).Cap, sprayer.ConditionAt(2).Cap);
            }
        }

        [Test]
        public void TheModel_CountsAWettingBlast_AsMoreFilms_AndEveryOtherFilmGunAsBefore()
        {
            Assert.AreEqual(1f, ConditionRule.BodiesPerShot(0f, 5f, 4f), Near, "the sprayer wets one body a shot");
            Assert.AreEqual(1f, ConditionRule.BodiesPerShot(1.5f, 0.1f, 4f), Near, "a lone creature");
            Assert.AreEqual(3f, ConditionRule.BodiesPerShot(1.5f, 1f, 4f), Near, "a stream of one a cell");
            Assert.AreEqual(4f, ConditionRule.BodiesPerShot(1.5f, 9f, 4f), Near, "never past the blast's own count");
        }

        // Ruling 278: in its role about a quarter to a third more than the same coins in its parents, outside it no more.
        // The same measure as the Shatter's and the Arc Laser's (RoundC3A2Tests).
        [Test]
        public void InItsRole_TheCorrosiveBlast_IsWorthMoreThanTheSameCoinsInItsParents_AndOutsideItNoMore()
        {
            float packs = Mean(("Oozer", 5, 0.5f), ("Prowler", 6, 0.5f), ("Prowler", 12, 0.5f), ("Siftjaw", 4, 0.7f), (ProjectGenerator.HoarweaverId, 4, 0.8f), ("Lichenhide", 3, 0.8f));
            Assert.That(packs, Is.InRange(1.2f, 1.37f), "packs of middling bodies");
            foreach ((string creature, int count, float spacing) in new[]
            {
                ("Skitter", 12, 1.5f), ("Cragback", 2, 0.6f), ("Bulwark", 3, 2.5f), ("ShardCrawler", 1, 1f), ("Kilnstrider", 1, 1f), ("PackAlpha", 1, 1f), ("CrystalWarlord", 1, 1f),
            })
            {
                Assert.LessOrEqual(Mean((creature, count, spacing)), 1f, creature);
            }
        }

        private static float Mean(params (string Creature, int Count, float Spacing)[] fights)
        {
            float sum = 0f;
            foreach ((string creature, int count, float spacing) in fights)
            {
                for (int level = 0; level < 3; level++)
                {
                    sum += Worth(creature, count, spacing, level);
                }
            }

            return sum / (fights.Length * 3);
        }

        private static float Worth(string creature, int count, float spacing, int level)
        {
            CombatRules rules = RoleMatrix.Rules();
            EnemyDefinition enemy = Creature(creature);
            var fight = new RoleScenario { Enemy = creature, Count = count, Spacing = spacing, Moving = creature != "Oozer" && creature != "Cragback" };
            RoleMatrix.Source At(string id, int at) => RoleMatrix.Towers(rules, at).Find(s => s.Id == id);
            float Rate(RoleMatrix.Source gun)
            {
                float sum = 0f;
                foreach (float health in new[] { 0.75f, 1f, 1.5f, 2.25f })
                {
                    float seconds = RoleMatrix.ClearSeconds(gun, fight, enemy, health, RoleMatrix.Boost.None);
                    sum += float.IsInfinity(seconds) ? 0f : 1f / seconds;
                }

                return sum;
            }

            RoleMatrix.Source merged = At(ProjectGenerator.CorrosiveBlastId, level);
            float best = 0f;
            for (int a = 0; a < 3; a++)
            {
                for (int b = 0; b < 3; b++)
                {
                    RoleMatrix.Source cannon = At("Cannon", a);
                    RoleMatrix.Source sprayer = At(ProjectGenerator.AcidSprayerId, b);
                    best = Mathf.Max(best, (Rate(cannon) + Rate(sprayer)) * Mathf.Min(1f, merged.Coins / (float)(cannon.Coins + sprayer.Coins)));
                }
            }

            return Rate(merged) / best;
        }

        // ---- the Arc Blade -----------------------------------------------------------------------------------------------

        [Test]
        public void TheArcBlade_JumpsToTwoMore_AndIsTheOnlyPerkThatDoes()
        {
            var hero = Load<HeroDefinition>("Hero/Commander");
            foreach (HeroPerkDefinition perk in hero.Perks)
            {
                Assert.AreEqual(perk.name == ProjectGenerator.ArcBladeId ? ProjectGenerator.ArcBladeTargets : 0, perk.ArcTargets, perk.name);
            }

            HeroPerkModifiers none = HeroPerkModifiers.From(null);
            HeroPerkModifiers arc = HeroPerkModifiers.From(new[] { Load<HeroPerkDefinition>("Hero/Perks/" + ProjectGenerator.ArcBladeId) });
            Assert.AreEqual(0, none.ArcTargets);
            Assert.AreEqual(ProjectGenerator.ArcBladeTargets, arc.ArcTargets);
            Assert.AreEqual(ProjectGenerator.ArcBladeShare, arc.ArcShare, Near);
            Assert.AreEqual(ProjectGenerator.ArcBladeRadius, arc.ArcRadius, Near);
        }

        // ---- the whiteout ------------------------------------------------------------------------------------------------

        [Test]
        public void AnAnnouncedWhiteout_IsCountedDownTo_BeforeThePreviewGoesBlank()
        {
            var schedule = new LevelEventSchedule(new[] { LevelEvent.Whiteout(24, 26, 1f, 2) });
            Assert.AreEqual(0, schedule.WhiteoutCountdown(20));
            Assert.AreEqual(2, schedule.WhiteoutCountdown(21));
            Assert.AreEqual(1, schedule.WhiteoutCountdown(22));
            Assert.AreEqual(0, schedule.WhiteoutCountdown(23), "the snow says it now");
            Assert.AreEqual(0, schedule.WhiteoutCountdown(24));
            Assert.IsFalse(schedule.HidesPreview(23));
            Assert.IsTrue(schedule.HidesPreview(24));

            var silent = new LevelEventSchedule(new[] { LevelEvent.Whiteout(24, 26) });
            Assert.AreEqual(0, silent.WhiteoutCountdown(22), "Ironback Pass's squall comes as it always did");
            Assert.AreEqual(0f, LevelEvent.Whiteout(24, 26).Snowfall);
        }

        // ---- the art -----------------------------------------------------------------------------------------------------

        [Test]
        public void TheContinentsSet_HasTheSpansAndTheVeins_UnderItsOwnNames()
        {
            var set = AssetDatabase.LoadAssetAtPath<EnvironmentSet>(BlenderEnvironmentBuilder.SetFolder + "/NorthernCrown.asset");
            foreach (string piece in new[] { CausewayBuilder.SpanName, CausewayBuilder.HeadName, VeinLineBuilder.TipName, VeinLineBuilder.LineName, VeinLineBuilder.OtherLineName, VeinLineBuilder.JoinName })
            {
                Assert.IsNotNull(set.Piece(piece), piece);
            }

            Assert.IsNull(set.Piece("Vein_Of_Nothing"));
        }

        [Test]
        public void TheCrevasseIsBridged_AndTheVeinsRunToThePit_OnTheirProofMapsOnly()
        {
            foreach (string look in LevelSpecs.NorthProofLooks)
            {
                var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(ProjectGenerator.NorthProofLevelPathOf(look));
                EnvironmentSet set = level.Theme.Environment;
                var field = new GameObject("Field");
                try
                {
                    EnvironmentInstancer instancer = EnvironmentInstancer.Create(field.transform);
                    int tiles = CausewayBuilder.Build(level, set, instancer, false);
                    int veins = VeinLineBuilder.Build(level, set, new TerrainField(level, new RoadShape(level)), instancer, false);
                    Assert.AreEqual(look == "C3_07", tiles >= 3, $"{look}: {tiles} bridge tiles for one crossing");
                    Assert.AreEqual(look == "C3_09", veins >= 18, $"{look}: {veins} vein pieces");
                }
                finally
                {
                    Object.DestroyImmediate(field);
                }
            }
        }

        [Test]
        public void EveryLookOfLevels6To10_IsWornByAProofMap_WithItsLayersAndLandmark()
        {
            foreach (string look in LevelSpecs.NorthProofLooks)
            {
                LookSpec spec = LevelSpecs.NorthLook(look, new Cell(0, 0));
                Assert.IsNotNull(spec, look);
                var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(ProjectGenerator.NorthProofLevelPathOf(look));
                Assert.IsNotNull(level, look + ": run ApplyNorthProofLevels");
                Assert.IsNotNull(level.Theme.Environment.Landmark(level.Landmarks[0].Mesh), look);
                Assert.AreEqual(spec.Landmark.Mesh, level.Landmarks[0].Mesh, look);
                Assert.AreEqual(look == "C3_09" ? 9 : 0, level.Landmarks[0].VeinStarts.Length, look);
            }
        }

        [Test]
        public void NoCampaignLevel_ListsWhatThisRoundMade_Yet()
        {
            var made = new HashSet<string> { ProjectGenerator.HoarweaverId, ProjectGenerator.HoarMatronId, ProjectGenerator.FloebreakerId };
            foreach (MapNode node in Load<CampaignCatalog>("Levels/CampaignCatalog").Nodes)
            {
                if (node.Level == null || node.Level.name.CompareTo("Level_C3_06") >= 0 && node.Level.name.StartsWith("Level_C3"))
                {
                    continue;
                }

                Assert.IsFalse(node.Level.Recipes.Any(r => r.name == ProjectGenerator.CorrosiveBlastId), node.Level.name);
                Assert.IsFalse(node.Level.Landmarks.Any(l => l.VeinStarts != null && l.VeinStarts.Length > 0), node.Level.name);
                Assert.IsFalse(node.Level.Waves.Sets.SelectMany(s => s.Waves).SelectMany(w => w.Groups).Any(g => g.Enemy != null && made.Contains(g.Enemy.name)), node.Level.name);
            }
        }
    }
}
