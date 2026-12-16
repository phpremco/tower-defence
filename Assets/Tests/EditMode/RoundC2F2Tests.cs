using System.Collections.Generic;
using System.Reflection;
using Game.Balance;
using Game.Combat;
using Game.Core;
using Game.Editor;
using Game.Enemies;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Round C2-F2: the hidden window (its clock, and the trait on a live creature: no aim, an aimed shot misses, a
    /// blast lands at its share, up at once when forced), the ledger's price of lost fire time, the fire body's rule
    /// rows, and the data of the four creatures (traits, art, voice, scans, Codex, texts). No level sends them yet.
    /// </summary>
    public sealed class RoundC2F2Tests
    {
        private const string EnemyFolder = "Assets/_Project/Data/Enemies";
        private const float Step = 0.1f;
        private static readonly HiddenWindowSpec Window = new HiddenWindowSpec { OpenSeconds = 4f, WarnSeconds = 1f, HiddenSeconds = 3f, BlastShare = 0.5f, Stagger = 0.5f };

        private static EnemyDefinition Creature(string id) => AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{EnemyFolder}/{id}.asset");

        // ---- the clock ------------------------------------------------------------------------------------------------

        [Test]
        public void TheSpec_KnowsItsShareOfTheWalk()
        {
            Assert.IsTrue(Window.Hides);
            Assert.AreEqual(8f, Window.CycleSeconds, 1e-5f);
            Assert.AreEqual(3f / 8f, Window.HiddenShare, 1e-5f);
            Assert.IsFalse(default(HiddenWindowSpec).Hides, "all zero: it never hides");
            Assert.AreEqual(0f, default(HiddenWindowSpec).HiddenShare);
        }

        [Test]
        public void TheClock_WalksOpen_Telegraph_Hidden_AndRoundAgain()
        {
            var clock = new HiddenWindowClock();
            // The middle of the stagger: the first open stretch is the spec's own.
            clock.Reset(Window, 0.5f);
            Assert.AreEqual(HiddenPhase.Open, clock.Phase);
            RunTo(clock, HiddenPhase.Warning, 4f, "after its open seconds it telegraphs");
            RunTo(clock, HiddenPhase.Hidden, 1f, "after the telegraph it is gone");
            RunTo(clock, HiddenPhase.Open, 3f, "and it comes up when its hidden seconds are over");
            RunTo(clock, HiddenPhase.Warning, 4f, "every later open stretch is the spec's, whatever the stagger");
        }

        [Test]
        public void TheStagger_ShiftsOnlyTheFirstOpenStretch()
        {
            var early = new HiddenWindowClock();
            var late = new HiddenWindowClock();
            early.Reset(Window, 0f);
            late.Reset(Window, 1f);
            // Half of the open seconds as stagger: the first stretch runs from three quarters to five quarters of it.
            Assert.AreEqual(HiddenPhase.Warning, PhaseAfter(early, 3.1f));
            Assert.AreEqual(HiddenPhase.Open, PhaseAfter(late, 3.1f));
            Assert.AreEqual(HiddenPhase.Warning, PhaseAfter(late, 2f));
        }

        [Test]
        public void ACreatureThatIsHeld_StaysUp_AndAHiddenOneComesUp()
        {
            var clock = new HiddenWindowClock();
            clock.Reset(Window, 0.5f);
            for (float t = 0f; t < 20f; t += Step)
            {
                clock.Tick(Step, true);
            }

            Assert.AreEqual(HiddenPhase.Open, clock.Phase, "at a gate it never dives");
            RunTo(clock, HiddenPhase.Warning, 4f, "let go, it telegraphs after its open seconds");
            RunTo(clock, HiddenPhase.Hidden, 1f, "and dives");
            Assert.AreEqual(HiddenPhase.Hidden, clock.Phase);
            Assert.IsTrue(clock.Tick(Step, true), "a hidden creature that reaches a gate changes phase");
            Assert.AreEqual(HiddenPhase.Open, clock.Phase);
            Assert.IsFalse(clock.Surface(), "already up: nothing to force");
        }

        [Test]
        public void ASpecThatNeverHides_NeverLeavesTheOpen()
        {
            var clock = new HiddenWindowClock();
            clock.Reset(default, 0.5f);
            Assert.AreEqual(HiddenPhase.Open, PhaseAfter(clock, 30f));
        }

        // Ticks until the phase is reached and holds the time it took to the expected seconds within one step: a
        // countdown in float steps crosses its boundary on the step at it or the one after (ruling 222).
        private static void RunTo(HiddenWindowClock clock, HiddenPhase phase, float expectedSeconds, string message)
        {
            int steps = 0;
            int most = Mathf.RoundToInt(expectedSeconds / Step) + 20;
            while (clock.Phase != phase && steps < most)
            {
                clock.Tick(Step, false);
                steps++;
            }

            Assert.AreEqual(phase, clock.Phase, message);
            Assert.AreEqual(expectedSeconds, steps * Step, Step + 1e-4f, message + " (seconds)");
        }

        private static HiddenPhase PhaseAfter(HiddenWindowClock clock, float seconds)
        {
            int steps = Mathf.RoundToInt(seconds / Step);
            for (int i = 0; i < steps; i++)
            {
                clock.Tick(Step, false);
            }

            return clock.Phase;
        }

        // ---- the trait on a live creature ---------------------------------------------------------------------------

        [Test]
        public void AHiddenSiftjaw_IsOutOfEveryAim_AnAimedShotMisses_ABlastLandsAtItsShare()
        {
            EnemyDefinition siftjaw = Creature(ProjectGenerator.SiftjawId);
            Live(siftjaw, (enemy, window, registry) =>
            {
                int warned = 0;
                int hid = 0;
                int surfaced = 0;
                window.Warned += _ => warned++;
                window.Hid += _ => hid++;
                window.Surfaced += _ => surfaced++;
                Assert.AreSame(enemy, registry.FindBest(enemy.Position, 5f, TargetLayers.Ground), "in the open it is a target");

                RunUntil(window, HiddenPhase.Warning);
                Assert.AreEqual(1, warned);
                Assert.IsFalse(enemy.IsConcealed, "the telegraph is still a target");
                Assert.AreSame(enemy, registry.FindBest(enemy.Position, 5f, TargetLayers.Ground));

                RunUntil(window, HiddenPhase.Hidden);
                Assert.AreEqual(1, hid);
                Assert.IsTrue(enemy.IsConcealed);
                Assert.IsNull(registry.FindBest(enemy.Position, 5f, TargetLayers.Ground), "no gun, drone or hero aims at it");

                float body = enemy.Health.Current;
                enemy.TakeDamageFrom(40f, null, false);
                Assert.AreEqual(body, enemy.Health.Current, 1e-4f, "a shot already on its way misses");
                enemy.TakeDamageFrom(40f, null, true);
                Assert.AreEqual(body - 40f * siftjaw.Hidden.BlastShare, enemy.Health.Current, 1e-3f, "a blast on the spot lands at its share");

                RunUntil(window, HiddenPhase.Open);
                Assert.AreEqual(1, surfaced);
                Assert.IsFalse(enemy.IsConcealed);
                Assert.AreSame(enemy, registry.FindBest(enemy.Position, 5f, TargetLayers.Ground), "up again, a target again");
            });
        }

        [Test]
        public void AHiddenSiftjaw_ComesUpAtOnce_WhenForced_AndWhenItIsHeld()
        {
            Live(Creature(ProjectGenerator.SiftjawId), (enemy, window, registry) =>
            {
                bool forced = false;
                window.Surfaced += by => forced = by;
                Assert.IsFalse(window.ForceUp(), "in the open there is nothing to force");

                RunUntil(window, HiddenPhase.Hidden);
                Assert.IsTrue(window.ForceUp(), "the decoy's call");
                Assert.IsTrue(forced);
                Assert.IsFalse(enemy.IsConcealed);
                Assert.AreEqual(HiddenPhase.Open, window.Phase);

                RunUntil(window, HiddenPhase.Hidden);
                // A boss moving it stands for everything that holds a creature in the open (a gate, the base, a gun it strikes).
                enemy.SetDirected(true);
                window.Step(Step);
                Assert.IsFalse(enemy.IsConcealed, "held: it is up within one step");
                for (float t = 0f; t < 20f; t += Step)
                {
                    window.Step(Step);
                }

                Assert.AreEqual(HiddenPhase.Open, window.Phase, "and it stays up while it is held");
            });
        }

        [Test]
        public void ASiftjawThatLeavesTheFieldHidden_StartsItsNextLifeInTheOpen()
        {
            EnemyDefinition siftjaw = Creature(ProjectGenerator.SiftjawId);
            Live(siftjaw, (enemy, window, registry) =>
            {
                RunUntil(window, HiddenPhase.Hidden);
                enemy.Deactivate();
                Assert.IsFalse(enemy.IsConcealed);
                Assert.AreEqual(HiddenPhase.Open, window.Phase);
                enemy.Initialize(siftjaw, new[] { Vector3.zero, Vector3.forward * 200f }, 1f, 1f, 0f, registry, new StructureRegistry());
                Assert.AreEqual(HiddenPhase.Open, window.Phase);
                Assert.AreSame(enemy, registry.FindBest(enemy.Position, 5f, TargetLayers.Ground));
            });
        }

        private static void RunUntil(HiddenWindow window, HiddenPhase phase)
        {
            for (int i = 0; i < 600 && window.Phase != phase; i++)
            {
                window.Step(Step);
            }

            Assert.AreEqual(phase, window.Phase);
        }

        private static void Live(EnemyDefinition definition, System.Action<Enemy, HiddenWindow, TargetRegistry> test)
        {
            Assert.IsNotNull(definition);
            var go = new GameObject("Hider");
            try
            {
                var enemy = go.AddComponent<Enemy>();
                enemy.enabled = false;
                var window = go.AddComponent<HiddenWindow>();
                window.enabled = false;
                // Edit mode runs no Awake: the window is wired the way the game wires it.
                typeof(HiddenWindow).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(window, null);
                var registry = new TargetRegistry();
                enemy.Initialize(definition, new[] { Vector3.zero, Vector3.forward * 200f }, 1f, 1f, 0f, registry, new StructureRegistry());
                test(enemy, window, registry);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        // ---- the ledger: lost fire time -----------------------------------------------------------------------------

        [Test]
        public void LostFireTime_IsTheHiddenShare_LessWhatBlastsStillDeliver()
        {
            Assert.AreEqual(0f, HiddenRule.LostFireShare(0f, 0.5f, 0.3f));
            Assert.AreEqual(1f, HiddenRule.HealthFactor(0f, 0.5f, 0.3f), "a creature that never hides costs what it always cost");
            Assert.AreEqual(0.4f, HiddenRule.LostFireShare(0.4f, 0f, 0.3f), 1e-6f, "no blast reaches it: all of its hidden time is lost");
            // Hidden 40 % of the walk, blasts at half, three tenths of the fire is a blast: 0.4 x (1 - 0.15) = 0.34.
            Assert.AreEqual(0.34f, HiddenRule.LostFireShare(0.4f, 0.5f, 0.3f), 1e-6f);
            Assert.AreEqual(1f / 0.66f, HiddenRule.HealthFactor(0.4f, 0.5f, 0.3f), 1e-5f);
            Assert.AreEqual(HiddenRule.MostLostShare, HiddenRule.LostFireShare(1f, 0f, 0f), "capped: never endless health");
        }

        [Test]
        public void AWaveOfHiders_CostsTheLedgerTheLostFire_BodyAndPlate()
        {
            BalanceRules rules = BalanceRules.Default;
            WaveLoad plain = Load(Walker(0f), rules);
            WaveLoad hiding = Load(Walker(0.4f), rules);
            float factor = HiddenRule.HealthFactor(0.4f, 0.5f, rules.HiddenSplashCredit);
            Assert.Greater(factor, 1.2f);
            Assert.AreEqual(plain.StreamHealth * factor, hiding.StreamHealth, plain.StreamHealth * 1e-4f);
            WaveGroup plainGroup = plain.Groups[0];
            WaveGroup hidingGroup = hiding.Groups[0];
            Assert.AreEqual(plainGroup.Total * factor, hidingGroup.Total, plainGroup.Total * 1e-4f, "body and plate alike");
            Assert.AreEqual(plainGroup.Count, hidingGroup.Count, "the same creatures, only dearer");
        }

        [Test]
        public void AHider_PaysForTheFireItCosts_AndMovesTheInputHashOnlyWhereOneExists()
        {
            BalanceRules rules = BalanceRules.Default;
            Assert.Greater(Threat.Of(Walker(0.4f), rules), Threat.Of(Walker(0f), rules));
            Assert.GreaterOrEqual(Threat.Reward(Walker(0.4f), rules), Threat.Reward(Walker(0f), rules));

            string before = InputHash.Of(Model(0f));
            Assert.AreEqual(before, InputHash.Of(Model(0f)), "the same inputs, the same hash");
            Assert.AreNotEqual(before, InputHash.Of(Model(0.4f)), "a creature that hides is a new input");
        }

        [Test]
        public void TheLedger_ReadsTheWindowFromTheCreaturesData()
        {
            EnemyDefinition siftjaw = Creature(ProjectGenerator.SiftjawId);
            EnemyStats stats = BalanceLedger.Stats(siftjaw);
            Assert.AreEqual(ProjectGenerator.SiftjawWindow.HiddenShare, stats.HiddenShare, 1e-5f);
            Assert.AreEqual(ProjectGenerator.SiftjawWindow.BlastShare, stats.HiddenBlastShare, 1e-5f);
            Assert.AreEqual(0f, BalanceLedger.Stats(Creature(ProjectGenerator.SlagstriderId)).HiddenShare);
            Assert.AreEqual(0f, BalanceLedger.Stats(Creature("Cragback")).HiddenShare, "no older creature hides");
            Assert.AreEqual(Threat.Reward(stats, BalanceRules.Default), siftjaw.Reward, "its kill money follows its threat, hidden time and all");
        }

        private static EnemyStats Walker(float hiddenShare) => new EnemyStats
        {
            Id = "Walker", Health = 100f, Armor = 50f, Speed = 1f, BlockadeDamage = 5f, AttackInterval = 1f,
            HiddenShare = hiddenShare, HiddenBlastShare = hiddenShare > 0f ? 0.5f : 0f,
        };

        private static WaveLoad Load(EnemyStats enemy, BalanceRules rules)
        {
            var level = new LevelInput();
            level.Shape.Lanes.Add(new LevelShape.Lane { PathIndex = 0, Length = 60f, TrunkShare = 1f });
            var wave = new WaveSpec();
            wave.Groups.Add(new GroupSpec { Enemy = enemy, Count = 6 });
            return WaveLoad.Of(level, wave, new DifficultyStats(), rules);
        }

        private static CampaignModel Model(float hiddenShare)
        {
            var model = new CampaignModel();
            model.Towers["Gun"] = new TowerStats { Id = "Gun", Levels = new[] { new TowerLevelStats(120, 4f, 3.4f, 0.5f) } };
            model.Enemies["Walker"] = Walker(hiddenShare);
            return model;
        }

        // ---- the rule rows ------------------------------------------------------------------------------------------

        [Test]
        public void AFireBody_ResistsABurn_AndIsBittenByTheColdGunsOnly()
        {
            CombatRules rules = RoleMatrix.Rules();
            Assert.AreEqual(ProjectGenerator.FireBurnFactor, rules.FamilyFactor(DamageType.Burn, CreatureFamily.Fire), 1e-6f, "the Lava Ball lands at half");
            Assert.AreEqual(1f, rules.FamilyFactor(DamageType.Burn, CreatureFamily.None), "and in full on everything else");
            Assert.AreEqual(1f, rules.FamilyFactor(DamageType.Beam, CreatureFamily.Fire), "cold bites through its slow, not its damage");
            Assert.AreEqual(1f, rules.FamilyFactor(DamageType.Explosive, CreatureFamily.Fire));

            foreach (string cold in new[] { "Cryo", "CryoBeam" })
            {
                DamageProfile profile = rules.ProfileOf(DamageType.Beam, cold);
                Assert.AreEqual(0.6f * ProjectGenerator.FireChillFactor, profile.ChillOn(CreatureFamily.Fire, 0.6f), 1e-6f, cold + " slows a fire body harder");
                Assert.AreEqual(0.6f, profile.ChillOn(CreatureFamily.None, 0.6f), 1e-6f, cold + " slows everything else as ever");
                Assert.AreEqual(0.6f, profile.ChillOn(CreatureFamily.Energy, 0.6f), 1e-6f);
                Assert.AreEqual(1f, profile.ChillOn(CreatureFamily.Fire, 1f), "a shot that does not slow slows nothing");
            }

            Assert.AreEqual(0.6f, rules.ProfileOf(DamageType.Beam, "Laser").ChillOn(CreatureFamily.Fire, 0.6f), 1e-6f, "a named exception: no other beam chills harder");
            Assert.AreEqual(0.6f, rules.ProfileOf(DamageType.Explosive, "Cannon").ChillOn(CreatureFamily.Fire, 0.6f), 1e-6f);
        }

        [Test]
        public void AChillingHit_LandsItsDeeperSlowOnAFireBody()
        {
            DamageProfile cryo = RoleMatrix.Rules().ProfileOf(DamageType.Beam, "Cryo");
            var fire = new Body { Family = CreatureFamily.Fire };
            var flesh = new Body();
            Hits.Chill(fire, 0.5f, 2f, cryo);
            Hits.Chill(flesh, 0.5f, 2f, cryo);
            Assert.AreEqual(0.5f * ProjectGenerator.FireChillFactor, fire.Slow, 1e-6f);
            Assert.AreEqual(0.5f, flesh.Slow, 1e-6f);
            Assert.AreEqual(2f, fire.Seconds, "the chill is deeper, not longer");
        }

        private sealed class Body : ITargetable, IFamilyMember
        {
            public Vector3 Position => Vector3.zero;
            public TargetLayers Layer => TargetLayers.Ground;
            public float DistanceToGoal => 1f;
            public bool IsAlive => true;
            public CreatureFamily Family { get; set; }
            public float Slow { get; private set; } = 1f;
            public float Seconds { get; private set; }

            public void TakeDamage(float amount)
            {
            }

            public void ApplySlow(float speedFactor, float seconds)
            {
                Slow = speedFactor;
                Seconds = seconds;
            }
        }

        // ---- the data -----------------------------------------------------------------------------------------------

        [Test]
        public void TheRoleMatrix_ReadsTheFourCreaturesAsMeant()
        {
            CombatRules rules = RoleMatrix.Rules();
            EnemyDefinition strider = Creature(ProjectGenerator.SlagstriderId);
            EnemyDefinition siftjaw = Creature(ProjectGenerator.SiftjawId);
            EnemyDefinition kiln = Creature(ProjectGenerator.KilnstriderId);
            EnemyDefinition reaver = Creature(ProjectGenerator.SandreaverId);

            // A soft runner: light fire that keeps up (and cold to stop the run). No plate, no flight.
            Assert.AreEqual(EnemyTraits.Mob | EnemyTraits.Fast, RoleMatrix.TraitsOf(rules, strider));
            Assert.AreEqual(CreatureFamily.Fire, strider.Family);
            Assert.AreEqual(Element.Fire, strider.Element, "it rises out of lava");
            Assert.IsTrue(strider.WadesLava);
            Assert.Greater(strider.BurnTrailSeconds, 0f);
            Assert.IsFalse(strider.Hidden.Hides);

            // An ordinary body that bunches at a gate: a blast is its answer twice over (the queue, and under the sand).
            Assert.AreEqual(EnemyTraits.Mob, RoleMatrix.TraitsOf(rules, siftjaw));
            Assert.AreEqual(CreatureFamily.None, siftjaw.Family);
            Assert.IsTrue(siftjaw.Hidden.Hides);
            Assert.Greater(siftjaw.Hidden.WarnSeconds, 0.5f, "the dive is telegraphed long enough to read");
            Assert.Greater(siftjaw.Hidden.OpenSeconds, siftjaw.Hidden.HiddenSeconds, "more seen than unseen");
            Assert.AreEqual(0.5f, siftjaw.Hidden.BlastShare, 1e-6f);

            foreach (EnemyDefinition boss in new[] { kiln, reaver })
            {
                Assert.IsTrue(boss.IsBoss);
                Assert.IsNull(boss.Boss, boss.name + " is a level boss, no continent boss");
                EnemyTraits traits = RoleMatrix.TraitsOf(rules, boss);
                Assert.AreEqual(EnemyTraits.Tough | EnemyTraits.Armoured, traits & (EnemyTraits.Tough | EnemyTraits.Armoured), boss.name + " walks in the rule's plate");
                Assert.AreEqual(BalanceSheet.Rules.BossArmourFor(boss.MaxHealth, 0f), boss.Armor, 1e-3f);
                Assert.AreEqual(1, CountOf(boss, BossAbilityKind.Spawn), boss.name + " carries one escort power for the rule");
                Assert.AreEqual(1, CountOf(boss, BossAbilityKind.Pulse));
                Assert.AreEqual(0, CountOf(boss, BossAbilityKind.Laser) + CountOf(boss, BossAbilityKind.Volley), "no power that needs a beam socket its model lacks");
            }

            Assert.AreEqual(CreatureFamily.Fire, kiln.Family);
            Assert.IsTrue(reaver.Hidden.Hides);
            Assert.Less(reaver.Hidden.HiddenShare, siftjaw.Hidden.HiddenShare, "a boss is seen more than its troops");
            Assert.AreSame(strider, EscortOf(kiln));
            Assert.AreSame(siftjaw, EscortOf(reaver));
        }

        [Test]
        public void EachOfTheFour_WearsItsModel_HasAVoice_ALookForItsBlow_AndItsTexts()
        {
            var library = AssetDatabase.LoadAssetAtPath<SfxLibrary>("Assets/_Project/Data/Audio/SfxLibrary.asset");
            var voices = new SerializedObject(library).FindProperty("_voices");
            var codex = AssetDatabase.LoadAssetAtPath<CodexCatalog>("Assets/_Project/Data/Levels/CodexCatalog.asset");
            foreach (string id in new[] { ProjectGenerator.SlagstriderId, ProjectGenerator.SiftjawId, ProjectGenerator.KilnstriderId, ProjectGenerator.SandreaverId })
            {
                EnemyDefinition enemy = Creature(id);
                Assert.IsNotNull(enemy, id);
                Assert.IsNotNull(enemy.Art, id + " wears a model");
                Assert.AreEqual(BlenderArtCatalog.EnemyArt[id], enemy.Art.name);
                Assert.IsNotNull(enemy.Voice, id + " has a voice");
                Assert.IsTrue(Lists(voices, enemy.Voice), id + ": the library lists its voice");
                Assert.IsTrue(ProjectGenerator.HasStrikeLook(id), id + ": its blow has a look");
                Assert.IsNotNull(enemy.Rules, id + " reads the one rule table");
                Assert.IsTrue(Lists(new SerializedObject(codex).FindProperty("_enemies"), enemy), id + " is in the Codex");
                Assert.Greater(enemy.DisplayName.Length, 0);
                Assert.IsFalse(enemy.DisplayName.StartsWith("data."), id + ": its name is in the text table");
                Assert.IsFalse(Loc.Get(new SerializedObject(enemy).FindProperty("_description").stringValue).StartsWith("data."), id + ": its Codex text is in the table");
                Assert.Greater(Loc.Get(new SerializedObject(enemy).FindProperty("_description").stringValue).Length, 40);
            }

            ModelArtDefinition digger = Creature(ProjectGenerator.SiftjawId).Art;
            Assert.IsTrue(HasClip(digger, ModelClipRole.Burrow), "the dive is the model's own clip");
            Assert.IsTrue(HasClip(digger, ModelClipRole.Emerge));
        }

        [Test]
        public void VossScansBoth_AndNamesTheCounter()
        {
            var story = AssetDatabase.LoadAssetAtPath<StoryDefinition>("Assets/_Project/Data/Story/Story.asset");
            (string Enemy, string Dialogue, string Counter)[] scans =
            {
                (ProjectGenerator.SlagstriderId, ProjectGenerator.SlagstriderScanId, "Laser"), // ruling 225: no Cryo before its debut
                (ProjectGenerator.SiftjawId, ProjectGenerator.SiftjawScanId, "Cannon"),
            };
            foreach ((string enemyId, string dialogueId, string counter) in scans)
            {
                EnemyDefinition enemy = Creature(enemyId);
                DialogueDefinition found = null;
                foreach (ScanHint hint in story.ScanHints)
                {
                    found = hint.Enemy == enemy ? hint.Dialogue : found;
                }

                Assert.IsNotNull(found, enemyId + " has a scan");
                Assert.AreEqual(dialogueId, found.name);
                Assert.AreSame(enemy, found.CodexEntry, "the scan links to its Codex page");
                string spoken = string.Empty;
                foreach (DialogueLine line in found.Lines)
                {
                    foreach (DialogueSegment segment in line.Segments)
                    {
                        spoken += segment.Text + " ";
                    }
                }

                StringAssert.Contains(counter, spoken, enemyId + ": Voss names the counter");
                Assert.IsFalse(spoken.Contains("data."), "the lines are in the text table");
                Assert.Greater(found.LoadingTip.Length, 20, "and the scan has its loading tip");
                Assert.IsFalse(found.LoadingTip.StartsWith("data."));
            }
        }

        // The teaser rule (TeaserTests) asks a first sighting of a teased species; both have their scan (above). Batch
        // C2-L2 placed them on levels 6 to 10 (C2-L3 sends them on 11 to 15); no level, wave or spec before those may send any of the four.
        [Test]
        public void NoLevelBeforeBatchL2_SendsThem()
        {
            var paths = new HashSet<string>();
            foreach (string id in new[] { ProjectGenerator.SlagstriderId, ProjectGenerator.SiftjawId, ProjectGenerator.KilnstriderId, ProjectGenerator.SandreaverId })
            {
                paths.Add($"{EnemyFolder}/{id}.asset");
            }

            foreach (string guid in AssetDatabase.FindAssets("t:WaveDefinition t:LevelDefinition", new[] { "Assets/_Project/Data/Waves", "Assets/_Project/Data/Levels" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (System.Array.Exists(ProjectGenerator.AshenBatchTwo, key => path.EndsWith($"_{key}.asset", System.StringComparison.Ordinal))
                    || System.Array.Exists(ProjectGenerator.AshenBatchThree, key => path.EndsWith($"_{key}.asset", System.StringComparison.Ordinal))
                    || System.Array.Exists(ProjectGenerator.AshenBatchFour, key => path.EndsWith($"_{key}.asset", System.StringComparison.Ordinal))
                    || System.Array.Exists(ProjectGenerator.AshenBatchFive, key => path.EndsWith($"_{key}.asset", System.StringComparison.Ordinal))
                    || System.Array.Exists(ProjectGenerator.NorthBatchOne, key => path.EndsWith($"_{key}.asset", System.StringComparison.Ordinal)) // ruling 281
                    || System.Array.Exists(ProjectGenerator.NorthBatchTwo, key => path.EndsWith($"_{key}.asset", System.StringComparison.Ordinal))) // ruling 282
                {
                    continue;
                }

                foreach (string dependency in AssetDatabase.GetDependencies(path, true))
                {
                    Assert.IsFalse(paths.Contains(dependency), $"{path} sends {dependency} before batch L2");
                }
            }

            foreach (CampaignLevelSpec spec in LevelSpecs.All)
            {
                if (System.Array.IndexOf(ProjectGenerator.AshenBatchTwo, spec.Key) >= 0 || System.Array.IndexOf(ProjectGenerator.AshenBatchThree, spec.Key) >= 0
                    || System.Array.IndexOf(ProjectGenerator.AshenBatchFour, spec.Key) >= 0 || System.Array.IndexOf(ProjectGenerator.AshenBatchFive, spec.Key) >= 0 || System.Array.IndexOf(ProjectGenerator.NorthBatchOne, spec.Key) >= 0
                    || System.Array.IndexOf(ProjectGenerator.NorthBatchTwo, spec.Key) >= 0)
                {
                    continue;
                }

                foreach (TeaserSpec teaser in spec.Waves.Teasers)
                {
                    Assert.IsFalse(paths.Contains($"{EnemyFolder}/{teaser.Enemy}.asset"), $"{spec.Key} teases {teaser.Enemy} before batch L2");
                }
            }
        }

        private static bool HasClip(ModelArtDefinition art, ModelClipRole role)
        {
            foreach (ModelClip clip in art.Clips)
            {
                if (clip.Role == role)
                {
                    return true;
                }
            }

            return false;
        }

        private static int CountOf(EnemyDefinition boss, BossAbilityKind kind)
        {
            int count = 0;
            foreach (BossAbilityDefinition ability in boss.Abilities)
            {
                count += ability.Kind == kind ? 1 : 0;
            }

            return count;
        }

        private static EnemyDefinition EscortOf(EnemyDefinition boss)
        {
            foreach (BossAbilityDefinition ability in boss.Abilities)
            {
                if (ability.Kind == BossAbilityKind.Spawn)
                {
                    return ability.Minion;
                }
            }

            return null;
        }

        private static bool Lists(SerializedProperty list, Object item)
        {
            for (int i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == item)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
