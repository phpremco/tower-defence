using System;
using System.Collections;
using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.Enemies;
using Game.Levels;
using Game.PathObjects;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    /// <summary>
    /// C3-A2 in Play Mode, on Northern Crown's proof map (<c>Level_C3_Proof</c>, no campaign level): Shiverlings walk in
    /// packs that shelter from a blast, the Shardback carries its plate to the gate, both attack and die with their own clips,
    /// and the Siftjaw wears its winter coat there.
    /// </summary>
    public sealed class RoundC3A2CreatureTests
    {
        private const string LevelPath = "Assets/_Project/Data/TestLevels/Level_C3_Proof.asset";
        private const string Data = "Assets/_Project/Data/";
        private const float Step = 0.05f;
        private const float GameSecondsLimit = 300f;
        private const int FrameLimit = 30000;
        private const int Seed = 7;
        private const float Blast = 4f;
        private const float Deadly = 100000f;

        private LevelContext _context;

        [TearDown]
        public void TearDown() => Time.captureDeltaTime = 0f;

        [UnityTest]
        public IEnumerator APackOfShiverlings_WalksHuddled_AndABlastGetsPartlyThrough()
        {
            yield return Load(Wave("Shiverling", 14, 0.35f, 1f));
            Enemy inside = null;
            yield return Until(() => (inside = Find("Shiverling", e => e.BlastShare < 1f)) != null, "a huddled Shiverling");
            var rules = AssetDatabase.LoadAssetAtPath<CombatRules>(Data + "Balance/CombatRules.asset");
            DamageProfile shell = rules.ProfileOf(DamageType.Explosive, "Cannon");
            Assert.AreEqual(inside.Definition.Huddle.BlastShare, inside.BlastShare, 0.001f);
            float before = inside.Health.Current;
            Hits.Deal(inside, Blast, shell);
            Assert.AreEqual(Blast * shell.Against(inside.Layer, inside.Family) * inside.Definition.Huddle.BlastShare, before - inside.Health.Current, 0.01f);

            Vector3 from = inside.transform.position;
            yield return Until(() => !inside.IsAlive || (inside.transform.position - from).magnitude > 1f, "the pack to walk on");
            Assert.IsTrue(inside.IsAlive);
        }

        [UnityTest]
        public IEnumerator BothCreatures_AttackWhatBarsThem_AndDie([Values("Shiverling", "Shardback", "Glazeback")] string creature)
        {
            yield return Load(Wave(creature, 4, 0.6f, 1f));
            var biting = new HashSet<Enemy>();
            int bites = 0;
            _context.EnemySpawned.Subscribe(enemy => enemy.Attacked += _ => { biting.Add(enemy); bites++; });
            yield return Until(() => bites >= 2, $"two bites of a {creature}");
            Enemy biter = null;
            foreach (Enemy enemy in biting)
            {
                biter = enemy.IsAlive ? enemy : biter;
            }

            biter = biter != null ? biter : Find(creature, _ => true);
            Assert.IsNotNull(biter, "one of the pack still stands");
            Transform model = biter.transform;
            foreach (ModelClipRole role in new[] { ModelClipRole.Move, ModelClipRole.Attack, ModelClipRole.Death })
            {
                Assert.IsTrue(biter.GetComponent<EnemyView>().HasClip(role), $"{creature} has its own {role}");
            }

            Assert.AreEqual(0f, model.position.y, 0.25f, "on the ground, not over it");
            biter.Health.TakeDamage(Deadly, Health.IgnoreArmour);
            Assert.IsFalse(biter.IsAlive);
            yield return null;
            Assert.IsNotNull(Object.FindAnyObjectByType<ModelCorpse>(), "it leaves its own body, not a shape");
        }

        [UnityTest]
        public IEnumerator TheGlazebacksIce_BreaksUnderColdThenFire_AndUnderNothingElse()
        {
            yield return Load(Wave("Glazeback", 1, 1f, 1f));
            Enemy glazed = null;
            yield return Until(() => (glazed = Find("Glazeback", _ => true)) != null, "the Glazeback");
            var rules = AssetDatabase.LoadAssetAtPath<CombatRules>(Data + "Balance/CombatRules.asset");
            var lava = AssetDatabase.LoadAssetAtPath<PathObjectDefinition>(Data + "PathObjects/LavaBall.asset");
            Assert.IsNotNull(lava);
            Assert.IsTrue(glazed.IsSealed);
            DamageProfile shell = rules.ProfileOf(DamageType.Explosive, "Cannon");
            float share = glazed.Definition.Seal.DamageShare;
            Assert.AreEqual(Blast * shell.Against(glazed.Layer, glazed.Family) * share, Lost(glazed, () => Hits.Deal(glazed, Blast, shell)), 0.01f, "a shell on the ice");

            int broke = 0;
            glazed.SealBroke += _ => broke++;
            Hits.Deal(glazed, Blast, lava.Profile, lava);
            Assert.IsTrue(glazed.IsSealed, "fire alone only wets it");
            glazed.NoteChill(1f);
            Hits.Deal(glazed, Blast, shell);
            Assert.IsTrue(glazed.IsSealed, "cold alone does nothing to it");
            Hits.Deal(glazed, Blast, lava.Profile, lava);
            Assert.IsFalse(glazed.IsSealed, "cold, then fire");
            Assert.AreEqual(1, broke);
            Assert.AreEqual(Blast * shell.Against(glazed.Layer, glazed.Family), Lost(glazed, () => Hits.Deal(glazed, Blast, shell)), 0.01f, "from here a Shardback like any other");
            yield return null;
            Assert.IsTrue(glazed.IsAlive);
        }

        // What a hit takes from the body and the plate together.
        private static float Lost(Enemy enemy, Action hit)
        {
            float before = enemy.Health.Current + enemy.Health.Armor;
            hit();
            return before - enemy.Health.Current - enemy.Health.Armor;
        }

        [UnityTest]
        public IEnumerator TheSiftjaw_WearsItsWinterCoat_OnSnow()
        {
            yield return Load(Wave("Siftjaw", 1, 1f, 1f));
            Enemy digger = null;
            yield return Until(() => (digger = Find("Siftjaw", _ => true)) != null, "the Siftjaw");
            ModelArtDefinition coat = _context.Level.Theme.Environment.CoatOf(digger.Definition);
            Assert.IsNotNull(coat, "the continent has a coat for it");
            Assert.AreNotSame(digger.Definition.Art, coat);
            yield return Until(() => !digger.IsConcealed, "the Siftjaw above the ground");
            yield return null;
            bool worn = false;
            string maps = string.Empty;
            foreach (Renderer part in digger.GetComponentsInChildren<Renderer>(true))
            {
                string map = part.sharedMaterial != null ? part.sharedMaterial.name : string.Empty;
                maps += $"{part.name}:{map} ";
                worn |= map.StartsWith(coat.Material.name, StringComparison.Ordinal);
                Assert.AreNotEqual(digger.Definition.Art.Material.name, map, "no part keeps the sand coat");
            }

            Assert.IsTrue(worn, "its body wears the winter maps: " + maps);
        }

        private static Enemy Find(string creature, Predicate<Enemy> fits)
        {
            foreach (Enemy enemy in Object.FindObjectsByType<Enemy>())
            {
                if (enemy.IsAlive && enemy.Definition.name == creature && fits(enemy))
                {
                    return enemy;
                }
            }

            return null;
        }

        private IEnumerator Load(WaveDefinition wave)
        {
            SaveGuard.AssertIsolated();
            SceneManager.LoadScene(SceneNames.Boot);
            yield return null;
            yield return null;
            SaveGuard.UseMemoryProgress();
            var catalog = Services.Get<CampaignCatalog>();
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(LevelPath);
            Assert.IsNotNull(level, "the proof map is made by ProjectGenerator.ApplyNorthProofLevel");
            Services.Register(new LevelSession(level, catalog.Difficulties[1], false, null, new[] { wave }, -1, Seed));
            Time.captureDeltaTime = Step;
            _context = null;
            SceneManager.LoadScene(SceneNames.Level);
            yield return Until(() => Services.TryGet(out _context) && _context.Level != null && _context.Base != null, "the level");
            yield return Until(() => !_context.InputBlocked && !_context.FocusActive, "the player's turn");
        }

        private static WaveDefinition Wave(string enemy, int count, float interval, float startDelay)
        {
            var creature = AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{Data}Enemies/{enemy}.asset");
            Assert.IsNotNull(creature, enemy);
            var group = new SpawnGroup { Enemy = creature, Count = count, Interval = interval, Delay = 0f, Source = SpawnSource.Gate, PathIndex = 0 };
            return new WaveDefinition(new List<SpawnGroup> { group }, 0f, startDelay);
        }

        private void SkipTalk()
        {
            if (_context != null && _context.Dialogue != null && _context.Dialogue.IsPlaying)
            {
                _context.Dialogue.SkipConversation();
            }
        }

        private IEnumerator Until(Func<bool> done, string what)
        {
            float waited = 0f;
            for (int frame = 0; !done(); frame++)
            {
                Assert.Less(frame, FrameLimit, $"no {what} after {FrameLimit} frames");
                SkipTalk();
                Assert.IsTrue(_context == null || _context.Outcome == LevelOutcome.Running, $"the level ended before {what}");
                waited += Time.deltaTime;
                Assert.Less(waited, GameSecondsLimit, $"waited too long for {what}");
                yield return null;
            }
        }
    }
}
