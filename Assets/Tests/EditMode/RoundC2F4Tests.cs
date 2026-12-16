using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Game.Balance;
using Game.Combat;
using Game.Core;
using Game.Editor;
using Game.Enemies;
using Game.Levels;
using Game.PathObjects;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Round C2-F4, the Decoy Beacon: the lure on live creatures (a walker in its radius leaves the road and bites it,
    /// one outside walks on, a spent beacon lets them go back to the road, flyers and bosses pass it, a dug-in Siftjaw
    /// comes up for it), the beacon itself (health, lifetime, supply), its price on paper, and its data (asset, looks,
    /// texts, the hooks of its debut). No level sells or rewards it yet.
    /// </summary>
    public sealed class RoundC2F4Tests
    {
        private const string EnemyFolder = "Assets/_Project/Data/Enemies";
        private const string LevelFolder = "Assets/_Project/Data/Levels";
        private const string DecoyPath = "Assets/_Project/Data/PathObjects/DecoyBeacon.asset";
        private const float Step = 0.1f;
        private const float RoadLength = 200f;

        // Ashen Reach's first level: its first waves are plain biters one gun can hurt, so a held second shows as pressure.
        private const string PlanLevel = "Level_C2_01";

        // The beacon stands beside a road that runs up +z from the origin: one and a half cells off it, ten cells in.
        private static readonly Vector3 BesideRoad = new Vector3(1.5f, 0f, 10f);
        private static readonly Vector3[] Road = { Vector3.zero, Vector3.forward * RoadLength };

        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object created in _created)
            {
                if (created != null)
                {
                    Object.DestroyImmediate(created);
                }
            }

            _created.Clear();
        }

        private static EnemyDefinition Creature(string id) => AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{EnemyFolder}/{id}.asset");

        private static PathObjectDefinition Decoy()
        {
            var decoy = AssetDatabase.LoadAssetAtPath<PathObjectDefinition>(DecoyPath);
            Assert.IsNotNull(decoy, "no Decoy Beacon asset (ProjectGenerator.ApplyRoundC2F4)");
            return decoy;
        }

        private Enemy Walker(EnemyDefinition definition, StructureRegistry structures, out HiddenWindow window)
        {
            Assert.IsNotNull(definition);
            var go = new GameObject(definition.name);
            _created.Add(go);
            var enemy = go.AddComponent<Enemy>();
            enemy.enabled = false;
            window = go.AddComponent<HiddenWindow>();
            window.enabled = false;
            // Edit mode runs no Awake: the window is wired the way the game wires it.
            typeof(HiddenWindow).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(window, null);
            enemy.Initialize(definition, Road, 1f, 1f, 0f, new TargetRegistry(), structures);
            return enemy;
        }

        private PathObject Beacon(Vector3 position, StructureRegistry structures)
        {
            var go = new GameObject("Beacon");
            _created.Add(go);
            go.transform.position = position;
            var beacon = go.AddComponent<PathObject>();
            beacon.enabled = false;
            beacon.Initialize(Decoy(), new TargetRegistry(), Road, 1, structures);
            return beacon;
        }

        private static void Walk(Enemy enemy, float seconds)
        {
            int steps = Mathf.RoundToInt(seconds / Step);
            for (int i = 0; i < steps; i++)
            {
                enemy.Step(Step);
            }
        }

        // ---- the lure on live creatures ---------------------------------------------------------------------------------

        [Test]
        public void AWalkerInTheRadius_LeavesTheRoad_AndBitesTheBeacon()
        {
            var structures = new StructureRegistry();
            PathObject beacon = Beacon(BesideRoad, structures);
            EnemyDefinition prowler = Creature("Prowler");
            Assert.IsTrue(prowler.FollowsLures);
            Enemy walker = Walker(prowler, structures, out _);
            int bites = 0;
            walker.Attacked += _ => bites++;

            Walk(walker, 3f);
            Assert.IsFalse(walker.IsLured, "far down the road it hears nothing");
            Assert.AreEqual(0f, walker.Position.x, 1e-4f);

            Walk(walker, 9f);
            Assert.IsTrue(walker.IsLured, "within the radius it turns to the beacon");
            Assert.IsTrue(walker.IsBesieging, "and it bites as it bites a gate");
            Assert.Greater(walker.Position.x, 0.3f, "it left the road for it");
            float away = Vector3.Distance(walker.Position, beacon.Lure.Position);
            Assert.AreEqual(Decoy().TriggerRadius, away, 0.05f, "it stands at the bite distance");
            Assert.Greater(bites, 0);
            Assert.AreEqual(1f - bites * prowler.BlockadeDamage / Decoy().Health, beacon.Lure.HealthFraction, 1e-4f, "every bite is its gate bite");
        }

        [Test]
        public void AWalkerOutsideTheRadius_WalksOn()
        {
            var structures = new StructureRegistry();
            // Just out of reach of the road: its radius ends short of it.
            PathObject beacon = Beacon(new Vector3(Decoy().Radius + 0.4f, 0f, 10f), structures);
            Enemy walker = Walker(Creature("Prowler"), structures, out _);
            Walk(walker, 14f);
            Assert.IsFalse(walker.IsLured);
            Assert.AreEqual(0f, walker.Position.x, 1e-4f, "it never left the road");
            Assert.Greater(walker.Position.z, 15f, "and it is past the beacon");
            Assert.AreEqual(1f, beacon.Lure.HealthFraction, "nothing bit it");
        }

        [Test]
        public void ASpentBeacon_LetsItsWalkersGo_BackToWhereTheyLeftTheRoad()
        {
            var structures = new StructureRegistry();
            PathObject beacon = Beacon(BesideRoad, structures);
            Enemy walker = Walker(Creature("Prowler"), structures, out _);
            Walk(walker, 12f);
            Assert.IsTrue(walker.IsLured);
            float left = walker.DistanceToGoal;

            beacon.Lure.TakeDamage(Decoy().Health);
            Assert.IsFalse(beacon.Lure.IsAlive);
            walker.Step(Step);
            Assert.IsFalse(walker.IsLured, "a dead beacon holds nobody");
            Assert.IsFalse(walker.IsBesieging);

            Walk(walker, 6f);
            Assert.AreEqual(0f, walker.Position.x, 1e-3f, "it is back on its road");
            Assert.Less(walker.DistanceToGoal, left, "and it walks on towards the base");
        }

        [Test]
        public void FlyersAndBosses_PassTheBeacon()
        {
            int flyers = 0;
            int bosses = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:EnemyDefinition", new[] { EnemyFolder }))
            {
                var enemy = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (enemy.Flies || enemy.IsBoss)
                {
                    Assert.IsFalse(enemy.FollowsLures, enemy.name);
                    flyers += enemy.Flies ? 1 : 0;
                    bosses += enemy.IsBoss ? 1 : 0;
                }
                else
                {
                    Assert.AreEqual(enemy.BlockadeDamage > 0f, enemy.FollowsLures, enemy.name + ": a walker that bites follows, one that cannot bite does not");
                }
            }

            Assert.Greater(flyers, 0);
            Assert.Greater(bosses, 0);

            var structures = new StructureRegistry();
            PathObject beacon = Beacon(BesideRoad, structures);
            EnemyDefinition king = Creature("RollerKing");
            Assert.IsTrue(king.IsBoss);
            Enemy boss = Walker(king, structures, out _);
            Walk(boss, 60f);
            Assert.IsFalse(boss.IsLured);
            Assert.AreEqual(0f, boss.Position.x, 1e-4f, "a boss keeps its road");
            Assert.AreEqual(1f, beacon.Lure.HealthFraction);
        }

        [Test]
        public void ADugInSiftjaw_ComesUpForTheBeacon_AndStaysUpWhileItBites()
        {
            var structures = new StructureRegistry();
            EnemyDefinition siftjaw = Creature(ProjectGenerator.SiftjawId);
            Enemy digger = Walker(siftjaw, structures, out HiddenWindow window);
            int forced = 0;
            window.Surfaced += by => forced += by ? 1 : 0;
            for (int i = 0; i < 600 && window.Phase != HiddenPhase.Hidden; i++)
            {
                window.Step(Step);
            }

            Assert.IsTrue(digger.IsConcealed, "it is underground");

            PathObject beacon = Beacon(digger.Position + new Vector3(1.5f, 0f, 0.5f), structures);
            digger.Step(Step);
            Assert.IsTrue(digger.IsLured);
            Assert.IsFalse(digger.IsConcealed, "the beacon's call brings it up within one step");
            Assert.AreEqual(1, forced);

            Walk(digger, 2f * siftjaw.Hidden.CycleSeconds);
            Assert.AreEqual(HiddenPhase.Open, window.Phase, "it never dives while it bites");
            Assert.Less(beacon.Lure.HealthFraction, 1f);
        }

        // ---- the beacon itself ------------------------------------------------------------------------------------------

        [Test]
        public void TheBeacon_LeavesWhenItsTimeIsUp_AndCallsNobodyAfter()
        {
            var structures = new StructureRegistry();
            PathObject beacon = Beacon(BesideRoad, structures);
            int finished = 0;
            int destroyed = 0;
            int pulses = 0;
            beacon.Finished += _ => finished++;
            beacon.Destroyed += _ => destroyed++;
            beacon.Pulsed += (_, radius) =>
            {
                pulses++;
                Assert.AreEqual(Decoy().Radius, radius);
            };
            Assert.AreSame(beacon.Lure, structures.FindLure(BesideRoad + Vector3.left * 1.5f));

            int steps = Mathf.RoundToInt((Decoy().Lifetime - 1f) / Step);
            for (int i = 0; i < steps; i++)
            {
                beacon.Step(Step);
            }

            Assert.AreEqual(0, finished, "a second before its time it still stands");
            Assert.IsTrue(beacon.Lure.IsAlive);
            Assert.Greater(pulses, 5, "it calls on its own beat while it stands");

            for (int i = 0; i < 20; i++)
            {
                beacon.Step(Step);
            }

            Assert.AreEqual(1, finished);
            Assert.AreEqual(0, destroyed, "timed out is not eaten");
            Assert.IsFalse(beacon.Lure.IsAlive);
            Assert.IsNull(structures.FindLure(BesideRoad), "and the level no longer knows it");
        }

        [Test]
        public void ABeaconThatIsEaten_BreaksAtOnce()
        {
            var structures = new StructureRegistry();
            PathObject beacon = Beacon(BesideRoad, structures);
            int finished = 0;
            int destroyed = 0;
            float bitten = 0f;
            beacon.Finished += _ => finished++;
            beacon.Destroyed += _ => destroyed++;
            beacon.Lure.Bitten += damage => bitten += damage;

            beacon.Lure.TakeDamage(Decoy().Health - 1f);
            beacon.Step(Step);
            Assert.AreEqual(0, finished);
            beacon.Lure.Repair(500f);
            Assert.AreEqual(1f / Decoy().Health, beacon.Lure.HealthFraction, 1e-5f, "nothing repairs a beacon");

            beacon.Lure.TakeDamage(50f);
            Assert.AreEqual(Decoy().Health, bitten, 1e-3f, "the view hears the damage that landed, not the bite's size");
            beacon.Step(Step);
            Assert.AreEqual(1, destroyed);
            Assert.AreEqual(1, finished);
            Assert.IsNull(structures.FindLure(BesideRoad));
        }

        [Test]
        public void ALure_IsNoStructureOfTheLevel()
        {
            var structures = new StructureRegistry();
            PathObject beacon = Beacon(BesideRoad, structures);
            Assert.IsFalse(beacon.Lure.BlocksGround);
            Assert.IsFalse(beacon.Lure.IsBase);
            Assert.IsNull(structures.FindBlocker(BesideRoad, 5f), "no creature is held by it as by a gate, no drone mends it, no boss shells it");
            Assert.IsNull(structures.FindLure(BesideRoad + Vector3.right * (Decoy().Radius + 0.1f)), "out of its radius it calls nobody");
            Assert.AreSame(beacon.Lure, structures.FindLure(BesideRoad + Vector3.right * (Decoy().Radius - 0.1f)));
        }

        [Test]
        public void TheSupply_HoldsOneAtATime_AndTheNextAfterItsCooldown()
        {
            PathObjectDefinition decoy = Decoy();
            var stock = new PathObjectStock();
            Assert.IsTrue(stock.CanPlace(decoy));
            stock.Placed(decoy);
            Assert.AreEqual(1, stock.Standing(decoy));
            Assert.IsFalse(stock.HasRoom(decoy), "one stands: no second");
            Assert.AreEqual(decoy.Cooldown, stock.CooldownLeft(decoy));

            Assert.IsFalse(stock.Tick(0.1f), "the same whole second: nothing to redraw");
            Assert.IsTrue(stock.Tick(1f), "a second on: the countdown reads differently");
            stock.Finished(decoy);
            Assert.IsTrue(stock.HasRoom(decoy));
            Assert.IsFalse(stock.CanPlace(decoy), "eaten early: the cooldown still runs from when it was set down");

            stock.Tick(decoy.Cooldown);
            Assert.AreEqual(0f, stock.CooldownLeft(decoy));
            Assert.IsTrue(stock.CanPlace(decoy));

            var mine = AssetDatabase.LoadAssetAtPath<PathObjectDefinition>("Assets/_Project/Data/PathObjects/Mine.asset");
            stock.Placed(mine);
            stock.Placed(mine);
            Assert.IsTrue(stock.CanPlace(mine), "a gadget without a limit or a cooldown is always in stock");
        }

        // ---- the price on paper -----------------------------------------------------------------------------------------

        [Test]
        public void ADecoy_HoldsTheQueue_ForItsHealthUnderTheBite_AtMostItsLifetime()
        {
            var decoy = new GadgetStats { Kind = GadgetKind.Decoy, Health = 300f, Lifetime = 20f };
            Assert.AreEqual(6f, DecoyRule.HoldSeconds(decoy, new WaveLoad { GateStrike = 50f }), 1e-5f);
            Assert.AreEqual(20f, DecoyRule.HoldSeconds(decoy, new WaveLoad { GateStrike = 5f }), 1e-5f, "stragglers never eat it: it leaves on its lifetime");
            Assert.AreEqual(0f, DecoyRule.HoldSeconds(decoy, new WaveLoad()), "nothing bites: nothing is held");
            Assert.AreEqual(0f, DecoyRule.HoldSeconds(new GadgetStats { Kind = GadgetKind.Decoy, Lifetime = 20f }, new WaveLoad { GateStrike = 50f }));

            BalanceRules rules = BalanceRules.Default;
            Assert.AreEqual(1f + 6f * rules.GateWindowShare / 30f, DecoyRule.Gain(6f, 30f, rules), 1e-6f, "the held seconds, at a gate queue's share, over the gun's own seconds");
            Assert.AreEqual(1f, DecoyRule.Gain(0f, 30f, rules));
            Assert.AreEqual(1f, DecoyRule.Gain(6f, 0f, rules));
        }

        [Test]
        public void TheLedger_ReadsTheDecoyFromItsData()
        {
            var level = Object.Instantiate(AssetDatabase.LoadAssetAtPath<LevelDefinition>($"{LevelFolder}/Level_C2_09.asset"));
            _created.Add(level);
            var so = new SerializedObject(level);
            SerializedProperty sold = so.FindProperty("_pathObjects");
            sold.arraySize++;
            sold.GetArrayElementAtIndex(sold.arraySize - 1).objectReferenceValue = Decoy();
            so.ApplyModifiedPropertiesWithoutUndo();

            GadgetStats decoy = BalanceLedger.Gadgets(level).Find(g => g.Kind == GadgetKind.Decoy);
            Assert.IsNotNull(decoy);
            Assert.AreEqual(LevelSpecs.AshenDecoyId, decoy.Id);
            Assert.AreEqual(ProjectGenerator.DecoyCost, decoy.Cost);
            Assert.AreEqual(ProjectGenerator.DecoyHealth, decoy.Health);
            Assert.AreEqual(ProjectGenerator.DecoySeconds, decoy.Lifetime);
            Assert.AreEqual(ProjectGenerator.DecoyRadius, decoy.Radius);
            foreach (GadgetStats other in BalanceLedger.Gadgets(level))
            {
                Assert.IsTrue(other.Kind == GadgetKind.Decoy || other.Health == 0f, other.Id + ": only a decoy has health");
            }
        }

        [Test]
        public void TheInputHash_MovesForADecoy_AndForNothingElse()
        {
            string plain = InputHash.Of(Model(GadgetKind.SlowField, 0f));
            Assert.AreEqual(plain, InputHash.Of(Model(GadgetKind.SlowField, 300f)), "health is no input of any other gadget: every stored hash stands");
            string decoy = InputHash.Of(Model(GadgetKind.Decoy, 300f));
            Assert.AreNotEqual(plain, decoy);
            Assert.AreNotEqual(decoy, InputHash.Of(Model(GadgetKind.Decoy, 200f)), "a decoy's health is an input");
        }

        private static CampaignModel Model(GadgetKind kind, float health)
        {
            var model = new CampaignModel();
            model.Towers["Gun"] = new TowerStats { Id = "Gun", Levels = new[] { new TowerLevelStats(120, 4f, 3.4f, 0.5f) } };
            var facts = new LevelFacts { Key = "Test" };
            facts.Gadgets.Add(new GadgetStats { Id = "Gadget", Kind = kind, Cost = 60, Radius = 2.6f, Lifetime = 20f, Health = health });
            model.Facts.Add(facts);
            return model;
        }

        [Test]
        public void APlanWithADecoy_PaysItsPrice_AndHoldsTheWaveBetterUnderTheGunThatReachesIt()
        {
            BalanceStages.Loaded loaded = BalanceStages.Load(true);
            Assert.IsNotNull(loaded.Catalog);
            const int Medium = 1;
            int index = -1;
            LevelDefinition level = null;
            foreach (MapNode node in loaded.Catalog.Nodes)
            {
                if (node.Level == null)
                {
                    continue;
                }

                index++;
                if (node.Level.name == PlanLevel)
                {
                    level = node.Level;
                    break;
                }
            }

            Assert.IsNotNull(level, PlanLevel + " is not on the map");
            LevelInput input = loaded.Model.InputFor(index, Medium);
            Assert.AreEqual(level.name, "Level_" + input.Key, "the model's level is the one read");
            var decoy = new GadgetStats { Id = LevelSpecs.AshenDecoyId, Kind = GadgetKind.Decoy, Cost = Decoy().Cost, Radius = Decoy().Radius, Lifetime = Decoy().Lifetime, Health = Decoy().Health };
            input.Gadgets = new List<GadgetStats>(input.Gadgets) { decoy };
            List<WaveSpec> waves = BalanceStages.Waves(loaded.Model, level, loaded.Catalog.Difficulties[Medium]);
            BalanceRules judge = loaded.Model.Rules.HumanWithHero();
            float cap = loaded.Model.Rules.HeroCapFor(Medium);

            TowerStats gun = input.Towers.Find(t => t.IsGun);
            Cell spot = input.Geometry.Rank(gun.Levels[0].Range, false, gun.Splash > 0f)[0];
            var build = new PlanStep { Kind = PlanStep.Build, Item = gun.Id, X = spot.X, Y = spot.Y, Wave = 1 };
            var lure = new PlanStep { Kind = PlanStep.Decoy, Item = decoy.Id, X = spot.X, Y = spot.Y, Wave = 1 };
            PlanOutcome without = PlanEvaluator.Evaluate(input, waves, loaded.Model.Difficulties[Medium], judge, new PlanSpec { Steps = new[] { build } }, cap);
            PlanOutcome with = PlanEvaluator.Evaluate(input, waves, loaded.Model.Difficulties[Medium], judge, new PlanSpec { Steps = new[] { build, lure } }, cap);

            Assert.AreEqual(without.StepsTaken + 1, with.StepsTaken, "the purse of wave 1 pays a gun and a beacon");
            Assert.AreEqual(without.Lines[0].Spent + decoy.Cost, with.Lines[0].Spent, "at its price");
            Assert.Less(with.Lines[0].GroundPressure, without.Lines[0].GroundPressure, "the held seconds are fire on the stream");
            Assert.AreEqual(without.Lines[0].AirPressure, with.Lines[0].AirPressure, "flyers pass it");
            if (without.Lines.Count > 1 && with.Lines[1].Money == without.Lines[1].Money - decoy.Cost)
            {
                Assert.AreEqual(without.Lines[1].GroundPressure, with.Lines[1].GroundPressure, 1e-4f, "a beacon is spent with its wave");
            }
        }

        // ---- the data ---------------------------------------------------------------------------------------------------

        [Test]
        public void TheDecoyBeacon_StandsOnTheNumbersOfItsRound()
        {
            PathObjectDefinition decoy = Decoy();
            Assert.AreEqual(LevelSpecs.AshenDecoyId, decoy.name);
            Assert.AreEqual(PathObjectKind.Decoy, decoy.Kind);
            Assert.AreEqual(PathObjectPlacement.Beside, decoy.Placement, "it is set down beside the road, as a barrel is");
            Assert.AreEqual(PathObjectEffect.Lure, decoy.Effect);
            Assert.AreEqual(PathObjectLook.Beacon, decoy.Look);
            Assert.AreEqual(ProjectGenerator.DecoyCost, decoy.Cost);
            Assert.AreEqual(ProjectGenerator.DecoyRadius, decoy.Radius);
            Assert.AreEqual(ProjectGenerator.DecoyBiteDistance, decoy.TriggerRadius);
            Assert.AreEqual(ProjectGenerator.DecoyHealth, decoy.Health);
            Assert.AreEqual(ProjectGenerator.DecoySeconds, decoy.Lifetime);
            Assert.AreEqual(ProjectGenerator.DecoyAtOnce, decoy.MaxActive);
            Assert.AreEqual(ProjectGenerator.DecoyCooldown, decoy.Cooldown);
            Assert.Greater(decoy.PulseSeconds, 0f);
            Assert.IsNull(decoy.DecoyProblem());
            Assert.IsNull(decoy.RollerProblem());
            Assert.AreEqual(0f, decoy.Damage, "it hurts nothing");
            Assert.IsNotNull(decoy.PulseVfx, "the look of its call");
            Assert.IsNotNull(decoy.ImpactVfx, "the look of its end");
            Assert.AreNotSame(decoy.PulseVfx, decoy.ImpactVfx);
            Assert.AreEqual("Decoy Beacon", decoy.DisplayName);
            StringAssert.Contains("Bosses and flyers ignore it", decoy.Description);
            Assert.Greater(decoy.Color.b + decoy.Color.g, decoy.Color.r, "a lamp of ours, not the aliens' orange");
        }

        [Test]
        public void NoOlderGadget_HasHealthOrASupply()
        {
            int others = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:PathObjectDefinition", new[] { "Assets/_Project/Data/PathObjects" }))
            {
                var gadget = AssetDatabase.LoadAssetAtPath<PathObjectDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (gadget.Kind == PathObjectKind.Decoy)
                {
                    continue;
                }

                others++;
                Assert.AreEqual(0f, gadget.Health, gadget.name);
                Assert.AreEqual(0, gadget.MaxActive, gadget.name);
                Assert.AreEqual(0f, gadget.Cooldown, gadget.name);
                Assert.IsNull(gadget.PulseVfx, gadget.name);
                Assert.AreNotEqual(PathObjectEffect.Lure, gadget.Effect, gadget.name);
            }

            Assert.AreEqual(5, others, "the five gadgets of the first continent");
        }

        [Test]
        public void NoLevelBeforeItsRewardLevel_NamesTheBeacon_AndItsDebutIsWrittenDown()
        {
            string guid = AssetDatabase.AssetPathToGUID(DecoyPath);
            Assert.IsNotEmpty(guid);
            int levels = 0;
            foreach (string path in Directory.GetFiles(LevelFolder, "Level_*.asset"))
            {
                // Batch C2-L3: Furnace Wells (C2_12) rewards it and levels 13 to 15 sell it; batch C2-L4's levels 16 to 19 sell it too (ruling 244).
                if (System.Array.Exists(ProjectGenerator.AshenBatchThree, key => path.EndsWith($"_{key}.asset", System.StringComparison.Ordinal))
                    || System.Array.Exists(ProjectGenerator.AshenBatchFour, key => path.EndsWith($"_{key}.asset", System.StringComparison.Ordinal))
                    || System.Array.Exists(ProjectGenerator.AshenBatchFive, key => path.EndsWith($"_{key}.asset", System.StringComparison.Ordinal))
                    || System.Array.Exists(ProjectGenerator.NorthBatchOne, key => path.EndsWith($"_{key}.asset", System.StringComparison.Ordinal)) // ruling 281
                    || System.Array.Exists(ProjectGenerator.NorthBatchTwo, key => path.EndsWith($"_{key}.asset", System.StringComparison.Ordinal))) // ruling 282
                {
                    continue;
                }

                levels++;
                StringAssert.DoesNotContain(guid, File.ReadAllText(path), Path.GetFileName(path) + " sells or rewards the beacon before batch C2-L3");
            }

            Assert.Greater(levels, 25);
            Assert.AreEqual("C2_12", LevelSpecs.AshenDecoyRewardLevel);
            Assert.AreEqual("C2_13", LevelSpecs.AshenDecoyDebutLevel);
            foreach (CampaignLevelSpec spec in LevelSpecs.Ashen)
            {
                Assert.AreEqual(spec.Key == LevelSpecs.AshenDecoyRewardLevel, System.Array.IndexOf(spec.RewardGadgets, LevelSpecs.AshenDecoyId) >= 0, spec.Key + ": only its reward level grants it");
            }

            StorySpec first = LevelSpecs.AshenDecoyFirstUse;
            Assert.AreEqual("FirstUse", first.Kind);
            Assert.AreEqual(LevelSpecs.AshenDecoyId, first.PathObject);
            var dialogue = AssetDatabase.LoadAssetAtPath<DialogueDefinition>($"Assets/_Project/Data/Story/Dialogues/{first.Dialogue}.asset");
            Assert.IsNotNull(dialogue, "the line for the first beacon set down");
            Assert.AreEqual(2, dialogue.Lines.Count);
            var errors = new List<string>();
            Assert.IsTrue(dialogue.Validate(errors), string.Join("; ", errors));
            StringAssert.Contains("Decoy Beacon", dialogue.LoadingTip);
        }
    }
}
