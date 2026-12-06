using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Game.Balance;
using Game.Core;
using Game.Enemies;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests
{
    /// <summary>
    /// S5 round M8g, in a real level with the game's own spawner and wallet: a creature pays by the wave that sent it, also
    /// after the next one has started, and whatever comes out of a creature belongs to that creature's wave.
    /// </summary>
    public sealed class RoundM8gSpawnTests
    {
        private const float Half = 0.5f;
        private const string EnemyFolder = "Assets/_Project/Data/Enemies/";

        private LevelContext _context;
        private EnemySpawner _spawner;

        [UnityTest]
        public IEnumerator EveryCreature_PaysByTheWaveItComesFrom()
        {
            yield return LoadLevel();
            Assert.AreEqual(1f, _context.Difficulty.IncomeMultiplier, 0.2f, "near one, so the sums below are readable");
            EnemyDefinition ant = Load("Skitter");
            EnemyDefinition king = Load("RollerKing");
            EnemyDefinition larva = Load("FireLarva");
            Vector3 place = _spawner.PathPoints(0)[1];

            _spawner.BeginWave(1, Half);
            for (int i = 0; i < 8; i++)
            {
                _spawner.Spawn(ant, 0);
            }

            _spawner.Spawn(king, 0);
            Enemy boss = Last();
            Assert.AreEqual(1, boss.SentByWave);

            _spawner.BeginWave(2, WaveBounty.Full);
            _spawner.Spawn(ant, 0);
            Assert.AreEqual(2, Last().SentByWave, "the wave under way sends it");
            Enemy ofWaveTwo = Last();

            // Everything that can come out of a creature, sent while wave 2 is under way by a boss of wave 1.
            Enemy egg = _spawner.SpawnAt(ant, place, boss);
            Assert.AreEqual(1, egg.SentByWave, "an egg or a pod");
            _spawner.SpawnFromCrack(larva, place, _spawner.CallLimits(egg), egg);
            Assert.AreEqual(1, Last().SentByWave, "a hatchling of that egg");
            _spawner.Withdraw(egg);
            Assert.AreEqual(1, _spawner.SpawnOnPath(ant, place, 0, boss).SentByWave, "a part a boss splits into");
            Call("SpawnMinion", larva, boss);
            Assert.AreEqual(1, Last().SentByWave, "a called creature");
            Assert.Greater(Last().Reward, 0);
            Call("SpawnEscort", larva, boss, 1f, BalanceRules.Default.EscortBountyShare);
            Assert.AreEqual(1, Last().SentByWave, "a level boss's brood");
            Assert.AreEqual(0, Last().Reward, "which pays nothing on its own rule");

            // A pooled creature forgets the wave it was in before.
            Kill(ofWaveTwo, 1);
            _spawner.BeginWave(3, WaveBounty.Full);
            _spawner.Spawn(ant, 0);
            Assert.AreEqual(3, Last().SentByWave);

            // Wave 1 pays half of all its bounties together, whole and in whichever wave they fall; the rest pays in full.
            int full = 0;
            int half = 0;
            foreach (Enemy enemy in new List<Enemy>(_spawner.Living))
            {
                if (enemy.SentByWave == 1)
                {
                    half += enemy.Reward;
                }
                else
                {
                    full += enemy.Reward;
                }
            }

            Assert.Greater(half, 0);
            Assert.Greater(full, 0);
            int before = _context.Wallet.Money;
            foreach (Enemy enemy in new List<Enemy>(_spawner.Living))
            {
                Kill(enemy, null);
            }

            float due = (full + WaveBounty.Paid(half, Half)) * _context.Difficulty.IncomeMultiplier;
            Assert.AreEqual(due, _context.Wallet.Money - before, 1f, "with the fraction of a coin the wallet may hold");
            Assert.AreEqual(0, _spawner.Alive);
        }

        [UnityTest]
        public IEnumerator TheLastWavesBoss_StillPaysNothing_WhateverItsWavesShare()
        {
            yield return LoadLevel();
            EnemyDefinition king = Load("RollerKing");
            _spawner.BeginWave(4, Half);
            _spawner.WaveBossBountyShare = BossBounty.ShareFor(4, 4, BalanceRules.Default);
            _spawner.Spawn(king, 0);
            Enemy boss = Last();
            Assert.AreEqual(0, boss.Reward);
            Kill(boss, 0);

            _spawner.WaveBossBountyShare = BossBounty.ShareFor(4, 5, BalanceRules.Default);
            _spawner.Spawn(king, 0);
            boss = Last();
            Assert.AreEqual(king.Reward, boss.Reward, "in an earlier wave it keeps its bounty until it is paid out");
            int before = _context.Wallet.Money;
            Kill(boss, null);
            Assert.AreEqual(WaveBounty.Paid(king.Reward, Half) * _context.Difficulty.IncomeMultiplier, _context.Wallet.Money - before, 1f);
        }

        private IEnumerator LoadLevel()
        {
            SceneManager.LoadScene(SceneNames.Boot);
            yield return null;
            yield return null;
            var catalog = Services.Get<CampaignCatalog>();
            Services.Register(new LevelSession(catalog.Nodes[0].Level, catalog.Difficulties[1]));
            SceneManager.LoadScene(SceneNames.Level);
            yield return null;
            yield return null;
            _context = null;
            for (int i = 0; i < 600 && !Services.TryGet(out _context); i++)
            {
                yield return null;
            }

            Assert.IsNotNull(_context, "the level did not load");
            var controller = Object.FindAnyObjectByType<LevelController>();
            _spawner = (EnemySpawner)typeof(LevelController).GetField("_spawner", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(controller);
            // No waves of its own: the test starts and fills them.
            controller.enabled = false;
        }

        private static EnemyDefinition Load(string id)
        {
            var definition = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(EnemyFolder + id + ".asset");
            Assert.IsNotNull(definition, id);
            return definition;
        }

        private Enemy Last() => _spawner.Living[_spawner.Living.Count - 1];

        private void Call(string method, params object[] arguments) =>
            typeof(EnemySpawner).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public).Invoke(_spawner, arguments);

        // Dead at once, armour and all; with what it should have paid, when that is known to the coin.
        private void Kill(Enemy enemy, int? coins)
        {
            int before = _context.Wallet.Money;
            enemy.Health.TakeDamage(enemy.Health.Max + enemy.Health.ArmorMax + 1f, Game.Combat.Health.IgnoreArmour);
            Assert.IsFalse(enemy.IsAlive, enemy.name);
            if (coins.HasValue)
            {
                Assert.AreEqual(coins.Value, _context.Wallet.Money - before, 1);
            }
        }
    }
}
