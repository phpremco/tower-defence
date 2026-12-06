using System;
using System.Collections.Generic;
using Game.Balance;
using Game.Economy;
using Game.Enemies;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>S5 round M8g: the bounty share of a wave, in the game's sums and on paper.</summary>
    public sealed class RoundM8gBountyTests
    {
        private const string Data = "Assets/_Project/Data/";
        private const string LongLevel = "Level_C1_20";

        [TestCase(1f)]
        [TestCase(0.695f)]
        [TestCase(0.5f)]
        [TestCase(0f)]
        public void AWavePaysItsShareToTheNearestCoin_InAnyOrder(float share)
        {
            int[] bounties = { 1, 1, 43, 1, 6, 0, 1, 43, 1, 1, 18, 1 };
            long whole = 0;
            int paid = 0;
            var book = new WaveBountyBook();
            book.Open(7, share);
            foreach (int bounty in bounties)
            {
                whole += bounty;
                int coins = book.Pay(7, bounty);
                Assert.GreaterOrEqual(coins, 0);
                paid += coins;
                Assert.AreEqual(whole * (double)share, paid, 0.5001, "never more than half a coin off on the way");
            }

            var reversed = new WaveBountyBook();
            reversed.Open(7, share);
            Array.Reverse(bounties);
            int other = 0;
            foreach (int bounty in bounties)
            {
                other += reversed.Pay(7, bounty);
            }

            Assert.AreEqual(WaveBounty.Paid(whole, share), paid);
            Assert.AreEqual(paid, other);
        }

        [Test]
        public void AFullShare_PaysEveryBountyAsItIs()
        {
            var book = new WaveBountyBook();
            book.Open(1, WaveBounty.Full);
            for (int bounty = 0; bounty < 7000; bounty += 37)
            {
                Assert.AreEqual(bounty, book.Pay(1, bounty));
                Assert.AreEqual(bounty, book.Pay(0, bounty), "no wave sent it");
                Assert.AreEqual(bounty, book.Pay(999, bounty), "a wave that never started");
            }
        }

        [Test]
        public void AnEarlierWavesCreature_PaysByItsOwnWave_AndLeavesTheOthersRemainderAlone()
        {
            var book = new WaveBountyBook();
            book.Open(1, 0.5f);
            Assert.AreEqual(1, book.Pay(1, 1), "half a coin, rounded up");
            book.Open(2, WaveBounty.Full);
            book.Open(3, 0.25f);
            Assert.AreEqual(10, book.Pay(2, 10));
            Assert.AreEqual(0, book.Pay(3, 1));
            Assert.AreEqual(0, book.Pay(1, 1), "wave 1 has paid its one coin for two");
            Assert.AreEqual(1, book.Pay(3, 1), "wave 3 counts its own two ants");
            Assert.AreEqual(5, book.Pay(1, 10));
            book.Open(500, 0.5f);
            Assert.AreEqual(50, book.Pay(500, 100), "an endless level fits too");
            Assert.AreEqual(1, book.Pay(1, 2), "and the book keeps the older waves");
        }

        [Test]
        public void APaymentOfNothing_LeavesTheWalletAlone()
        {
            var wallet = new Wallet(10, false, 0.95f);
            int changes = 0;
            wallet.Changed += _ => changes++;
            Assert.AreEqual(0, wallet.Earn(0));
            Assert.AreEqual(10, wallet.Money);
            Assert.AreEqual(0, changes);
        }

        [Test]
        public void EveryStoredWave_ReadsAsPayingInFull()
        {
            int read = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:LevelWaves", new[] { Data + "Waves" }))
            {
                var waves = AssetDatabase.LoadAssetAtPath<LevelWaves>(AssetDatabase.GUIDToAssetPath(guid));
                foreach (DifficultyWaves set in waves.Sets)
                {
                    foreach (WaveDefinition wave in set.Waves)
                    {
                        Assert.AreEqual(WaveBounty.Full, wave.BountyShare, $"{waves.name} {set.Difficulty.name}");
                        read++;
                    }
                }
            }

            Assert.Greater(read, 1000);
        }

        [Test]
        public void AStoredShare_ComesThroughTheSerializer_AndIntoTheModel()
        {
            var wave = JsonUtility.FromJson<WaveDefinition>("{\"_bountyShare\":0.695}");
            Assert.AreEqual(0.695f, wave.BountyShare);
            Assert.AreEqual(WaveBounty.Full, JsonUtility.FromJson<WaveDefinition>("{\"_startDelay\":3}").BountyShare, "data without the field");
            Assert.AreEqual(0.695f, BalanceLedger.Spec(wave, new Dictionary<string, EnemyStats>()).BountyShare);
        }

        [TestCase(0f, true)]
        [TestCase(1f, true)]
        [TestCase(-0.01f, false)]
        [TestCase(1.01f, false)]
        [TestCase(float.NaN, false)]
        public void AShareLiesFromZeroToOne(float share, bool valid) => Assert.AreEqual(valid, WaveBounty.IsValid(share));

        [Test]
        public void TheValidator_ReportsAShareOutsideItsRange()
        {
            LevelDefinition level = UnityEngine.Object.Instantiate(Load<LevelDefinition>("Levels/" + LongLevel));
            LevelWaves waves = UnityEngine.Object.Instantiate(Load<LevelWaves>("Waves/Waves_C1_20"));
            try
            {
                var so = new SerializedObject(level);
                so.FindProperty("_waves").objectReferenceValue = waves;
                so.ApplyModifiedPropertiesWithoutUndo();
                var clean = new List<string>();
                LevelValidator.Validate(level, clean);
                var waveSo = new SerializedObject(waves);
                waveSo.FindProperty("_difficultyWaves").GetArrayElementAtIndex(1).FindPropertyRelative("Waves").GetArrayElementAtIndex(4)
                    .FindPropertyRelative("_bountyShare").floatValue = 1.5f;
                UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("wave 5 pays a share of 1"));
                waveSo.ApplyModifiedPropertiesWithoutUndo();
                typeof(LevelWaves).GetMethod("OnValidate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(waves, null);
                var errors = new List<string>();
                Assert.IsFalse(LevelValidator.Validate(level, errors));
                Assert.AreEqual(clean.Count + 1, errors.Count, string.Join("\n", errors));
                Assert.IsTrue(errors.Exists(e => e.Contains("pays a share of")));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(level);
                UnityEngine.Object.DestroyImmediate(waves);
            }
        }

        // Two overlapping waves of the longest level, with shares of their own, killed to the last creature: what the game
        // pays, in a random order, against the two tables and the ledger's load.
        [TestCase(0.695f, 0.554f)]
        [TestCase(0.5f, 1f)]
        [TestCase(0f, 0.9f)]
        public void GameAndModel_PayTheSame(float firstShare, float secondShare)
        {
            var level = Load<LevelDefinition>("Levels/" + LongLevel);
            foreach (string name in new[] { "Easy", "Medium", "Hard", "Psycho" })
            {
                var difficulty = Load<DifficultyProfile>("Difficulty/" + name);
                WaveDefinition[] stored = level.GetWaves(difficulty);
                var waves = new[]
                {
                    new WaveDefinition(stored[23].Groups, bountyShare: firstShare),
                    new WaveDefinition(stored[24].Groups, bountyShare: secondShare),
                    stored[0],
                };
                var due = new List<(int Wave, int Bounty)>();
                var book = new WaveBountyBook();
                for (int w = 0; w < 2; w++)
                {
                    book.Open(w + 1, waves[w].BountyShare);
                    foreach (SpawnGroup group in waves[w].Groups)
                    {
                        for (int i = 0; i < WaveScheduler.CountOf(group, difficulty); i++)
                        {
                            due.Add((w + 1, group.Enemy.Reward));
                        }
                    }
                }

                var random = new System.Random(5);
                var wallet = new Wallet(0, false, difficulty.IncomeMultiplier);
                while (due.Count > 0)
                {
                    int next = random.Next(due.Count);
                    wallet.Earn(book.Pay(due[next].Wave, due[next].Bounty));
                    due.RemoveAt(next);
                }

                Assert.AreEqual(CounterAffordability.KillCoins(waves, difficulty, 2), wallet.Money, 1, $"{name}: the affordability table (the wallet counts its fraction in floats)");
            }
        }

        [Test]
        public void ALoad_TakesTheWavesShareOnce_AfterWhatItsBossPays()
        {
            var wave = new WaveSpec { BountyShare = 0.5f };
            wave.Groups.Add(new GroupSpec { Enemy = Creature("Boss", 500, true), Count = 1 });
            wave.Groups.Add(new GroupSpec { Enemy = Creature("Walker", 3, false), Count = 11 });
            var level = new LevelInput();
            level.Shape.Lanes.Add(new LevelShape.Lane { PathIndex = 0, Length = 50f, TrunkShare = 1f });
            BalanceRules rules = BalanceRules.Default;

            WaveLoad Of() => WaveLoad.Of(level, wave, new DifficultyStats(), rules);

            Assert.AreEqual(267, Of().KillMoney, "half of 533, to the nearest coin");
            Assert.AreEqual(267, Of().SentBy(1, 2, rules).KillMoney);
            Assert.AreEqual(17, Of().SentBy(2, 2, rules).KillMoney, "the last wave: half of its walkers' 33, nothing of its boss");
            Assert.AreEqual(17, Of().SentBy(2, 2, rules).SentBy(2, 2, rules).KillMoney, "taken off once");
            wave.BountyShare = WaveBounty.Full;
            Assert.AreEqual(533, Of().KillMoney);
            Assert.AreEqual(33, Of().SentBy(2, 2, rules).KillMoney);
        }

        [Test]
        public void ThePurse_BooksAWavesKillsAtItsShare()
        {
            float Paid(float share)
            {
                var wave = new WaveSpec { StartDelay = 10f, BountyShare = share };
                wave.Groups.Add(new GroupSpec { Enemy = Creature("Walker", 4, false), Count = 10, Interval = 1f });
                var level = new LevelInput();
                level.Shape.Lanes.Add(new LevelShape.Lane { PathIndex = 0, Length = 50f, TrunkShare = 1f });
                var purse = new KillPurse(level, new DifficultyStats(), BalanceRules.Default);
                purse.Begin(wave);
                purse.Add(wave, new WaveLine());
                purse.Begin(new WaveSpec { StartDelay = 10000f });
                return purse.Paid;
            }

            Assert.Greater(Paid(1f), 0f);
            Assert.AreEqual(Paid(1f) * 0.25f, Paid(0.25f), 0.001f);
        }

        [Test]
        public void TheInputHash_CountsAShareOnlyWhenItIsNotOne()
        {
            string Hash(params float[][] shares)
            {
                var model = new CampaignModel { Rules = BalanceRules.Default };
                model.Facts.Add(new LevelFacts { Key = "Level", BountyShares = shares });
                return InputHash.Of(model);
            }

            string plain = Hash();
            Assert.AreEqual(plain, Hash(new[] { 1f, 1f }, new[] { 1f }));
            Assert.AreNotEqual(plain, Hash(new[] { 1f, 0.5f }, new[] { 1f }));
            Assert.AreNotEqual(Hash(new[] { 0.5f, 1f }), Hash(new[] { 1f, 0.5f }), "which wave it is counts");
            Assert.AreNotEqual(Hash(new[] { 0.5f }, new[] { 1f }), Hash(new[] { 1f }, new[] { 0.5f }), "and so does the difficulty");
        }

        private static EnemyStats Creature(string id, int reward, bool boss) => new EnemyStats
        {
            Id = id, Health = 100f, Speed = 1f, Reward = reward, IsBoss = boss, Layer = Layer.Ground, AttackInterval = 1f,
        };

        private static T Load<T>(string path) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(Data + path + ".asset");
    }
}
