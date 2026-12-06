using System;
using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.Economy;
using Game.Editor.PlayLog;
using Game.Levels;
using Game.Towers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>S5 round M8d: what format 2 of the play log adds (hero, repairs, timing lines).</summary>
    public sealed class RoundM8dPlayLogTests
    {
        private readonly List<UnityEngine.Object> _made = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (UnityEngine.Object made in _made)
            {
                UnityEngine.Object.DestroyImmediate(made);
            }

            _made.Clear();
        }

        [Test]
        public void AWave_TellsWhatItsTanksAndItsRushDidAtTheGate()
        {
            var timing = new GateTiming(26, 0, 100f, "[13,22]", 25f);
            GateTiming.Walker tank = timing.Add("Bulwark", true);
            GateTiming.Walker other = timing.Add("Bulwark", true);
            GateTiming.Walker rush = timing.Add("Skitter", false);
            timing.Look(tank, 24.9f, 110f, 1f);
            timing.Look(tank, 25f, 111f, 0.9f);
            timing.LookAtGate(0.8f);
            timing.Look(rush, 26f, 115f, 0.7f);
            timing.Died(other, 0.2f, 116f);
            timing.Died(rush, 0.4f, 117f);
            timing.AllSent = true;
            Assert.IsFalse(timing.Over, "a tank still stands");
            timing.LookAtGate(0.6f);
            timing.Died(tank, 0.4f, 120f);
            timing.Died(tank, 0.4f, 130f);
            Assert.IsTrue(timing.Over);
            timing.LookAtGate(0.1f);
            string line = timing.Line();
            foreach (string part in new[]
            {
                "\"type\":\"timing\",\"wave\":26,\"road\":0,\"gate\":[13,22],\"t_wave_start\":100", "\"tanks\":2,\"rush\":1", "\"t_tank\":11,",
                "\"tank_kind\":\"Bulwark\"", "\"tanks_reached\":1", "\"tank_died_share\":null", "\"t_rush\":15,", "\"rush_kind\":\"Skitter\"",
                "\"tanks_standing_at_rush\":1", "\"t_last_tank_dead\":20", "\"gate_at_tank\":0.9", "\"gate_at_rush\":0.7", "\"gate_low\":0.6",
            })
            {
                StringAssert.Contains(part, line);
            }
        }

        [Test]
        public void TanksThatNeverReachTheGate_SayWhereTheLastOneDied()
        {
            var timing = new GateTiming(3, 1, 10f, "[1,1]", 25f);
            GateTiming.Walker tank = timing.Add("Stinger", true);
            timing.Look(tank, 12f, 15f, 1f);
            timing.Died(tank, 0.25f, 18f);
            string line = timing.Line();
            StringAssert.Contains("\"over\":false", line, "it may still send more");
            StringAssert.Contains("\"t_tank\":null", line);
            StringAssert.Contains("\"tank_died_share\":0.25,\"t_tank_died\":8", line);
            StringAssert.Contains("\"t_rush\":null", line);
            StringAssert.Contains("\"tanks_standing_at_rush\":null", line);
            StringAssert.Contains("\"gate_low\":1", line);
        }

        [Test]
        public void ARepair_IsLoggedWithItsCoins_AndOnlyOnce()
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>("Assets/_Project/Data/Levels/Level_C1_03.asset");
            var difficulty = AssetDatabase.LoadAssetAtPath<DifficultyProfile>("Assets/_Project/Data/Difficulty/Medium.asset");
            var definition = AssetDatabase.LoadAssetAtPath<TowerDefinition>("Assets/_Project/Data/Towers/Blockade.asset");
            var structures = new StructureRegistry();
            var wallet = new Wallet(1000, false);
            var context = new LevelContext(level, difficulty, wallet, new Health(800f), new TargetRegistry(), structures, null, null, null, null, 16, false);
            var go = new GameObject("Gate");
            _made.Add(go);
            go.transform.position = level.Grid.CellToWorld(new Vector2Int(4, 5));
            var gate = go.AddComponent<Tower>();
            gate.Initialize(definition, new TargetRegistry(), null, PlayerModifiers.None);
            var lines = new List<string>();
            float now = 0f;
            var recorder = new PlayLogRecorder(context, () => now, lines.Add);
            recorder.Start(level.name, "Medium", null, "0.1");
            StringAssert.Contains("\"format\":3", lines[0]);
            context.WaveNumber = 1;
            context.WaveStarted.Raise();

            gate.Health.TakeDamage(gate.Health.Max * 0.5f);
            context.SelectedPlacedTower = gate;
            now = 7f;
            int cost = gate.RepairCost;
            Assert.IsTrue(wallet.TrySpend(cost));
            gate.RepairFully();
            context.TowerRepaired.Raise();
            wallet.TrySpend(20);
            context.WaveNumber = 2;
            context.WaveStarted.Raise();
            string wave = lines[1];
            StringAssert.Contains("\"repair_spent\":" + cost + ",\"repairs\":[[7,\"Blockade\",4,5," + cost + ",0.5,false]]", wave);
            StringAssert.Contains("\"spent\":" + (cost + 20), wave);
            StringAssert.Contains("\"hero\":{\"post\":-1,\"post_end\":-1,\"moves\":[],\"abilities\":[]}", wave, "a level without a hero");

            recorder.Finish(PlayLogRecorder.Left);
            StringAssert.Contains("\"repair_spent\":0,\"repairs\":[]", lines[2]);
        }
    }
}
