using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.Economy;
using Game.Editor.PlayLog;
using Game.Enemies;
using Game.Hero;
using Game.Levels;
using Game.Towers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>S5 round M8g: what format 3 of the play log adds: a line per tank, and where a rush meets the tanks.</summary>
    public sealed class RoundM8gPlayLogTests
    {
        private const float RoadLength = 100f;

        private readonly List<Object> _made = new List<Object>();
        private readonly List<string> _lines = new List<string>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object made in _made)
            {
                Object.DestroyImmediate(made);
            }

            _made.Clear();
            _lines.Clear();
        }

        [Test]
        public void ATank_TellsItsWholeWay_InTheOrderTheyCameIn()
        {
            var log = new TankLog(_lines.Add);
            Enemy first = Walker("Bulwark", 0f);
            first.SentBy(24);
            Enemy ant = Walker("Skitter", 0f);
            Enemy second = Walker("Bulwark", 0f);
            second.SentBy(25);
            log.Spawned(first, 100f);
            log.CameIn(first, 1, "[13,22]");
            log.Spawned(ant, 101f);
            log.CameIn(ant, 1, "[13,22]");
            log.Spawned(second, 102f);
            log.Arrived(first, 130f);
            log.Arrived(first, 140f);
            log.Gone(second, 0.25f, 150f, "killed");
            log.Gone(second, 0.5f, 151f, "gone");
            log.Finish();
            Assert.AreEqual(2, _lines.Count, "one line each, and none for an ant");
            StringAssert.Contains("\"id\":2,\"kind\":\"Bulwark\",\"wave\":25,\"road\":null,\"origin\":\"Gate\",\"gate\":null,\"t_spawn\":102,\"t_gate\":null,\"t_end\":150,\"end_share\":0.25,\"end\":\"killed\"", _lines[0]);
            StringAssert.Contains("\"id\":1,\"kind\":\"Bulwark\",\"wave\":24,\"road\":1,\"origin\":\"Gate\",\"gate\":[13,22],\"t_spawn\":100,\"t_gate\":130,\"t_end\":null,\"end_share\":null,\"end\":\"alive\"", _lines[1]);
        }

        [Test]
        public void APooledTank_GetsALineForEachTimeItComesIn()
        {
            var log = new TankLog(_lines.Add);
            Enemy tank = Walker("Bulwark", 0f);
            log.Spawned(tank, 1f);
            log.Gone(tank, 0.1f, 2f, "killed");
            log.Spawned(tank, 3f);
            log.Gone(tank, 1f, 4f, "base");
            Assert.AreEqual(2, _lines.Count);
            StringAssert.Contains("\"id\":2", _lines[1]);
            StringAssert.Contains("\"end\":\"base\"", _lines[1]);
        }

        [Test]
        public void ARush_TellsWhereItMeetsTheTanks_OfItsOwnWaveAndOfAnEarlierOne()
        {
            var fronts = new RoadFronts(1f, _lines.Add);
            fronts.WaveStarted(1, 0f);
            Enemy old = Walker("Bulwark", 40f);
            fronts.CameIn(old, 0, true);
            fronts.Look(1f);
            Assert.IsEmpty(_lines);
            fronts.WaveStarted(2, 10f);
            fronts.Look(10f);
            Assert.IsEmpty(_lines, "a wave without a rush has nothing to tell");
            Enemy tank = Walker("Bulwark", 20f);
            Enemy rush = Walker("Skitter", 10f);
            fronts.CameIn(tank, 0, true);
            fronts.CameIn(rush, 0, false);
            fronts.CameIn(Walker("Skitter", 90f), 1, false);
            fronts.Look(12f);
            fronts.Look(12.2f);
            Place(rush, 18f);
            fronts.Look(13f);
            Place(rush, 39f);
            fronts.Look(14f);
            fronts.WaveSent();
            fronts.Gone(rush);
            fronts.Look(15f);
            Assert.AreEqual(1, _lines.Count, "the other road had no tank");
            StringAssert.Contains("\"type\":\"fronts\",\"wave\":2,\"road\":0,\"t_wave_start\":10,\"met\":[3,0.2,0.18,2],\"met_earlier\":[4,0.4,0.39,1]", _lines[0]);
            StringAssert.Contains("\"samples\":[[2,0.2,0.1,0.4],[4,0.2,0.39,0.4]]", _lines[0], "every two seconds");
            fronts.Finish();
            Assert.AreEqual(1, _lines.Count);
        }

        // The game's own pieces: a real gate that shares its hits with the hero on guard, a real creature that bites it.
        [Test]
        public void TheHero_TellsWhatHurtThem_AndWhenTheyFellAndGotUp()
        {
            var gateGo = new GameObject("Gate");
            _made.Add(gateGo);
            var gate = gateGo.AddComponent<Tower>();
            gate.Initialize(AssetDatabase.LoadAssetAtPath<TowerDefinition>("Assets/_Project/Data/Towers/Blockade.asset"), new TargetRegistry(), null, PlayerModifiers.None);
            var structures = new StructureRegistry();
            structures.Add(gate);
            var heroDefinition = AssetDatabase.LoadAssetAtPath<LevelDefinition>("Assets/_Project/Data/Levels/Level_C1_20.asset").Hero;
            var heroGo = new GameObject("Hero");
            _made.Add(heroGo);
            var hero = heroGo.AddComponent<Commander>();
            hero.Initialize(heroDefinition, new TargetRegistry(), new List<HeroPost> { new HeroPost(gate, Vector3.left, Vector3.right) }, 0, PlayerModifiers.None);

            float now = 5f;
            bool failed = false;
            var log = new HeroHealthLog(() => now, () => failed = true);
            Assert.AreEqual("null", log.Take(), "no hero yet");
            log.Hear(hero);
            Enemy ant = Walker("Skitter", 0f);
            log.Hear(ant);
            log.Hear(ant);
            ant.Initialize(ant.Definition, new[] { gate.Position + Vector3.back * 0.3f, gate.Position + Vector3.forward * 20f }, 1f, 1f, 0f, new TargetRegistry(), structures);
            hero.TakeHazardDamage(2f);
            float afterSlime = hero.Health.Current;
            float slime = hero.Health.Max - afterSlime;
            for (int i = 0; i < 600 && hero.Health.Current >= afterSlime; i++)
            {
                ant.Step(0.02f);
            }

            float bite = afterSlime - hero.Health.Current;
            Assert.Greater(bite, 0f, "the ant bit the gate the hero guards");
            float low = hero.Health.Fraction;
            string line = log.Take();
            StringAssert.Contains("\"start\":1,", line);
            StringAssert.Contains("\"low\":" + JsonLine.Number(low, 3) + ",", line);
            StringAssert.Contains("\"hurt\":{\"Skitter\":" + JsonLine.Number(bite, 1) + ",\"other\":" + JsonLine.Number(slime, 1) + "}", line);

            // On foot the hero bars the road too: in a real game most creatures bite the hero itself, not the gate behind.
            structures.Remove(gate);
            structures.Add(new HeroTarget(hero));
            now = 7f;
            Enemy larva = Walker("FireLarva", 0f);
            log.Hear(larva);
            larva.Initialize(larva.Definition, new[] { hero.transform.position + Vector3.back * 0.3f, hero.transform.position + Vector3.forward * 20f }, 1f, 1f, 0f, new TargetRegistry(), structures);
            float before = hero.Health.Current;
            for (int i = 0; i < 600 && hero.Health.Current >= before; i++)
            {
                larva.Step(0.02f);
            }

            Assert.Less(hero.Health.Current, before, "the larva bit the hero");
            StringAssert.Contains("\"hurt\":{\"FireLarva\":" + JsonLine.Number(before - hero.Health.Current, 1) + "}", log.Take());

            now = 9f;
            hero.TakeHazardDamage(100000f);
            Assert.IsTrue(hero.IsDown);
            now = 12f;
            line = log.Take();
            StringAssert.Contains("\"end\":0,\"low\":0,\"down_seconds\":3,\"falls\":[[9,0,\"down\"]]", line);
            StringAssert.Contains("\"down_seconds\":0,\"falls\":[]", log.Take());

            log.Release();
            hero.Health.Heal(50f);
            hero.Health.TakeDamage(10f);
            StringAssert.Contains("\"hurt\":{}", log.Take(), "it has let go");
            Assert.IsFalse(failed);
        }

        private Enemy Walker(string kind, float walked)
        {
            var definition = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Project/Data/Enemies/" + kind + ".asset");
            var go = new GameObject(kind);
            _made.Add(go);
            var enemy = go.AddComponent<Enemy>();
            Initialize(enemy, definition, walked);
            return enemy;
        }

        // A stretch of road behind it and the rest ahead, so its share of the road follows from how far it has come.
        private static void Initialize(Enemy enemy, EnemyDefinition definition, float walked) =>
            enemy.Initialize(definition, new[] { Vector3.zero, new Vector3(0f, 0f, RoadLength - walked) }, 1f, 1f, 0f, new TargetRegistry(), new StructureRegistry(), 1f, EnemyOrigin.Gate, walked);

        private static void Place(Enemy enemy, float walked) => Initialize(enemy, enemy.Definition, walked);
    }
}
