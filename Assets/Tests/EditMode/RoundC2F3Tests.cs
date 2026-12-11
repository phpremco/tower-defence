using System.Collections.Generic;
using System.Reflection;
using Game.Balance;
using Game.Combat;
using Game.Core;
using Game.Editor;
using Game.Enemies;
using Game.Levels;
using Game.Towers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Round C2-F3: the Cryo Turret back in Ashen Reach (research budget, its control role against fire bodies, the
    /// bot's cold rule), and the C2-F2 follow-ups: the kill purse and the finale model read the hidden rule, a creature
    /// stepped by hand steps its hidden window, no scan names the Cryo before its debut line does, and the Oozer's scan.
    /// The debut level itself is checked in <see cref="Continent2ContentTests"/>.
    /// </summary>
    public sealed class RoundC2F3Tests
    {
        private const string EnemyFolder = "Assets/_Project/Data/Enemies";
        private const string TowerFolder = "Assets/_Project/Data/Towers";
        private const string StoryPath = "Assets/_Project/Data/Story/Story.asset";
        private const string DialogueFolder = "Assets/_Project/Data/Story/Dialogues";
        private const string CryoId = "Cryo";
        private const int Ashen = 1;
        private const float Step = 0.1f;

        private static EnemyDefinition Creature(string id) => AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{EnemyFolder}/{id}.asset");

        private static TowerDefinition Tower(string id) => AssetDatabase.LoadAssetAtPath<TowerDefinition>($"{TowerFolder}/{id}.asset");

        // ---- the research budget --------------------------------------------------------------------------------------

        [Test]
        public void AshenReachsBudget_PaysForTheCryoUpgrades_ByTheRoundSixtySixRule()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<Game.Economy.UpgradeCatalog>(BalanceStages.UpgradesPath);
            var upgrades = new List<UpgradeStats>();
            var cryo = new List<UpgradeStats>();
            foreach (Game.Economy.UpgradeDefinition upgrade in catalog.Upgrades)
            {
                UpgradeStats stats = BalanceLedger.Stats(upgrade);
                upgrades.Add(stats);
                if (upgrade.TowerId == CryoId)
                {
                    Assert.AreEqual(Ashen, upgrade.Continent, upgrade.name + ": the Cryo's research is Ashen Reach's");
                    cryo.Add(stats);
                }
            }

            BalanceRules rules = BalanceSheet.Rules;
            Assert.AreEqual(3, cryo.Count, "damage, rate and range");
            int cryoCost = UpgradeEconomy.Opened(cryo, Ashen, power: false, rules);
            int opened = UpgradeEconomy.Opened(upgrades, Ashen, power: false, rules);
            Assert.AreEqual(390, cryoCost, "122 + 146 + 122 over the six tiers Ashen Reach opens");
            Assert.AreEqual(2350, opened);
            Assert.AreEqual(1293, BalanceSheet.Continents[Ashen].ResearchBudget, "2350 x 0.55, ruling 216");
            Assert.AreEqual(UpgradeEconomy.ResearchBudget(opened, rules), BalanceSheet.Continents[Ashen].ResearchBudget);
        }

        // ---- the Cryo's role and the bot's cold rule --------------------------------------------------------------------

        [Test]
        public void TheCryo_IsAControlGun_ThatChillsAFireBodyDeeper_AndNoOtherAshenGunDoes()
        {
            TowerDefinition cryo = Tower(CryoId);
            Assert.IsNotNull(cryo);
            Assert.AreEqual(TowerRole.Control, cryo.Role);
            Assert.IsFalse(cryo.IsSupport);
            Assert.That(cryo.SlowFactor, Is.GreaterThan(0f).And.LessThan(1f), "it slows");
            Assert.Less(cryo.Profile.ChillOn(CreatureFamily.Fire, cryo.SlowFactor), cryo.SlowFactor, "a fire body is chilled deeper");
            Assert.AreEqual(cryo.SlowFactor, cryo.Profile.ChillOn(CreatureFamily.None, cryo.SlowFactor), 1e-6f);

            // The bot's pick (BalanceProbeTests.ColdGun) is the owned gun that chills fire deeper: on Ashen Reach's bar
            // that must be the Cryo alone, or a cheaper gun would steal the cold slot.
            foreach (string id in LevelSpecs.AshenRoster)
            {
                TowerDefinition tower = Tower(id);
                bool chills = tower.SlowFactor > 0f && tower.SlowFactor < 1f && tower.Profile.ChillOn(CreatureFamily.Fire, tower.SlowFactor) < tower.SlowFactor;
                Assert.IsFalse(chills, id + " is no cold gun");
            }
        }

        [Test]
        public void TheColdRule_WantsOneCryoPerTenFireWalkers_AndNoneWithoutFire()
        {
            Assert.AreEqual(0, ColdCounter.Wanted(0));
            Assert.AreEqual(1, ColdCounter.Wanted(1));
            Assert.AreEqual(1, ColdCounter.Wanted(ColdCounter.FireWalkersPerCold));
            Assert.AreEqual(2, ColdCounter.Wanted(ColdCounter.FireWalkersPerCold + 1));
            Assert.IsFalse(ColdCounter.WantsAnother(0, 0), "no fire in sight: no cold gun");
            Assert.IsTrue(ColdCounter.WantsAnother(4, 0));
            Assert.IsFalse(ColdCounter.WantsAnother(4, 1), "one is enough for a small pack");
            Assert.IsTrue(ColdCounter.WantsAnother(25, 2));
        }

        // ---- follow-up b: the kill purse and the finale model read the hidden rule ------------------------------------

        [Test]
        public void ThePurse_CarriesAHidersBody_AtTheHiddenRulesFactor()
        {
            BalanceRules rules = BalanceRules.Default;
            EnemyStats plain = Walker(0f, false);
            EnemyStats hider = Walker(0.4f, false);
            float factor = HiddenRule.HealthFactor(hider, rules);
            Assert.Greater(factor, 1.2f);
            Assert.Greater(Carried(plain, rules), 0f, "the first creature meets the second wave");
            Assert.AreEqual(Carried(plain, rules) * factor, Carried(hider, rules), Carried(plain, rules) * 1e-4f);
        }

        [Test]
        public void TheFinale_CountsTheFireAHidingBossCosts()
        {
            BalanceRules rules = BalanceRules.Default;
            Assert.AreEqual(0f, FinaleModel.BossHiddenLoss(Wave(Walker(0.4f, false)), rules), "a hiding troop is the waves' price, not the boss's");
            Assert.AreEqual(0f, FinaleModel.BossHiddenLoss(Wave(Walker(0f, true)), rules));
            Assert.AreEqual(HiddenRule.LostFireShare(0.4f, 0.5f, rules.HiddenSplashCredit), FinaleModel.BossHiddenLoss(Wave(Walker(0.4f, true)), rules), 1e-6f);

            var line = new FinaleLine { MechanicShare = 0.3f, HiddenLoss = 0.25f };
            Assert.AreEqual(0.55f, line.FireLost, 1e-6f);
            line.HiddenLoss = 0.9f;
            Assert.AreEqual(1f, line.FireLost, "never more than all of it");
        }

        private static EnemyStats Walker(float hiddenShare, bool boss) => new EnemyStats
        {
            Id = boss ? "Boss" : "Walker", Health = 100f, Armor = 0f, Speed = 1f, Layer = Layer.Ground, IsBoss = boss,
            HiddenShare = hiddenShare, HiddenBlastShare = hiddenShare > 0f ? 0.5f : 0f,
        };

        private static WaveSpec Wave(EnemyStats enemy)
        {
            // No countdown: the next wave starts as this one does, so its creature reaches the defence with this one's.
            var wave = new WaveSpec { StartDelay = 0f };
            wave.Groups.Add(new GroupSpec { Enemy = enemy, Count = 1 });
            return wave;
        }

        // One creature, then a wave that reaches the defence at the same moment: what the second wave meets of the first.
        private static float Carried(EnemyStats enemy, BalanceRules rules)
        {
            var level = new LevelInput();
            level.Shape.Lanes.Add(new LevelShape.Lane { PathIndex = 0, Length = 50f, TrunkShare = 1f });
            var purse = new KillPurse(level, new DifficultyStats(), rules);
            WaveSpec first = Wave(enemy);
            purse.Begin(first);
            purse.Add(first, new WaveLine());
            WaveSpec second = Wave(Walker(0f, false));
            purse.Begin(second);
            return purse.Carried(second);
        }

        // ---- follow-up c: a creature stepped by hand steps its hidden window -------------------------------------------

        [Test]
        public void ASiftjawSteppedByHand_DivesAndSurfaces_OnItsOwnClock()
        {
            Assert.IsNull(typeof(HiddenWindow).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public),
                "the window runs on its creature's step only, so a probe that steps creatures by hand never steps it twice");
            EnemyDefinition siftjaw = Creature(ProjectGenerator.SiftjawId);
            Assert.IsNotNull(siftjaw);
            var go = new GameObject("Hider");
            try
            {
                var enemy = go.AddComponent<Enemy>();
                enemy.enabled = false;
                var window = go.AddComponent<HiddenWindow>();
                window.enabled = false;
                typeof(HiddenWindow).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(window, null);
                enemy.Initialize(siftjaw, new[] { Vector3.zero, Vector3.forward * 500f }, 1f, 1f, 0f, new TargetRegistry(), new StructureRegistry());

                float open = StepUntil(enemy, window, HiddenPhase.Hidden);
                Assert.IsTrue(enemy.IsConcealed);
                float first = siftjaw.Hidden.OpenSeconds * (1f + siftjaw.Hidden.Stagger) + siftjaw.Hidden.WarnSeconds;
                Assert.LessOrEqual(open, first + Step, "it dives within its first open stretch and telegraph, stepped through Enemy.Step");
                float hidden = StepUntil(enemy, window, HiddenPhase.Open);
                Assert.AreEqual(siftjaw.Hidden.HiddenSeconds, hidden, Step + 1e-4f, "and surfaces after its hidden seconds");
                Assert.IsFalse(enemy.IsConcealed);

                enemy.Deactivate();
                HiddenPhase before = window.Phase;
                enemy.Step(10f);
                Assert.AreEqual(before, window.Phase, "an inactive creature steps nothing");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        private static float StepUntil(Enemy enemy, HiddenWindow window, HiddenPhase phase)
        {
            int steps = 0;
            while (window.Phase != phase && steps < 1000)
            {
                enemy.Step(Step);
                steps++;
            }

            Assert.AreEqual(phase, window.Phase);
            return steps * Step;
        }

        // ---- follow-ups d and e: the scans ------------------------------------------------------------------------------

        [Test]
        public void NoScanNamesTheCryo_AndItsDebutLineDoes()
        {
            var story = AssetDatabase.LoadAssetAtPath<StoryDefinition>(StoryPath);
            foreach (ScanHint hint in story.ScanHints)
            {
                StringAssert.DoesNotContain(CryoId, Spoken(hint.Dialogue), hint.Dialogue.name + ": a first sighting may come before the Cryo is owned");
                StringAssert.DoesNotContain(CryoId, hint.Dialogue.LoadingTip, hint.Dialogue.name + "'s tip");
            }

            var debut = AssetDatabase.LoadAssetAtPath<DialogueDefinition>($"{DialogueFolder}/{LevelSpecs.AshenCryoDebutDialogue}.asset");
            Assert.IsNotNull(debut, LevelSpecs.AshenCryoDebutDialogue);
            StringAssert.Contains("Cryo", Spoken(debut));
        }

        [Test]
        public void TheOozer_HasItsScan_LinkedToItsCodexPage_WithItsTip()
        {
            EnemyDefinition oozer = Creature(ProjectGenerator.OozerId);
            Assert.IsNotNull(oozer);
            var story = AssetDatabase.LoadAssetAtPath<StoryDefinition>(StoryPath);
            int found = 0;
            foreach (ScanHint hint in story.ScanHints)
            {
                if (hint.Enemy != oozer)
                {
                    continue;
                }

                found++;
                Assert.AreEqual(ProjectGenerator.OozerScanId, hint.Dialogue.name);
                Assert.AreSame(oozer, hint.Dialogue.CodexEntry, "the scan links to its Codex page");
                string spoken = Spoken(hint.Dialogue);
                StringAssert.Contains("Tesla", spoken, "Voss names the counter");
                Assert.IsFalse(spoken.Contains("data."), "the lines are in the text table");
                Assert.Greater(hint.Dialogue.LoadingTip.Length, 20);
                Assert.IsFalse(hint.Dialogue.LoadingTip.StartsWith("data."));
            }

            Assert.AreEqual(1, found, "one scan for the Oozer");
        }

        private static string Spoken(DialogueDefinition dialogue)
        {
            string spoken = string.Empty;
            foreach (DialogueLine line in dialogue.Lines)
            {
                foreach (DialogueSegment segment in line.Segments)
                {
                    spoken += segment.Text + " ";
                }
            }

            return spoken;
        }
    }
}
