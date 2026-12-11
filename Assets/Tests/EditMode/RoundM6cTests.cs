using System.Collections.Generic;
using Game.Balance;
using Game.Bosses;
using Game.Enemies;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// S5 round M6c (2026-11-29): the Gravemaw's finale at Drillhead Prime made a fight. Its dive from the rig to the
    /// road's start failed on this map (the return point is a turn of the road), so it walked from the rig to the road's
    /// end by the base with all its health; it takes a multiplier of its own instead of wave 60's; it keeps its tower
    /// throw on a known spot; and the scalar-per-length rule credits no level more than 36 waves.
    /// </summary>
    public sealed class RoundM6cTests
    {
        private const string LevelFolder = "Assets/_Project/Data/Levels";
        private const string ArenaPath = LevelFolder + "/BossArena.asset";

        [Test]
        public void TheLegThatLeavesATurn_IsWhereABossSentToTheTurnComesUp()
        {
            var road = new[] { new Vector3(0f, 0f, 0f), new Vector3(6f, 0f, 0f), new Vector3(6f, 0f, 0f), new Vector3(6f, 0f, 14f), new Vector3(18f, 0f, 14f) };
            Assert.IsTrue(RoadLeg.LeavingNearest(road, new Vector3(6.2f, 0f, 0.1f), out Vector3 start, out Vector3 heading, out float length));
            Assert.AreEqual(new Vector3(6f, 0f, 0f), start);
            Assert.AreEqual(Vector3.forward, heading, "the leg out of the turn, past a waypoint doubled on one cell");
            Assert.AreEqual(14f, length, 1e-4f);

            Assert.IsTrue(RoadLeg.LeavingNearest(road, new Vector3(0.3f, 0f, 0f), out start, out heading, out length));
            Assert.AreEqual(Vector3.right, heading, "the first leg from the road's start");
            Assert.IsFalse(RoadLeg.LeavingNearest(road, new Vector3(18f, 0f, 14f), out _, out _, out _), "no leg leaves the road's end");
            Assert.IsFalse(RoadLeg.LeavingNearest(new Vector3[0], Vector3.zero, out _, out _, out _));
        }

        /// <summary>
        /// On every campaign level a burrowing boss closes, the point it returns to after its entrance has road ahead
        /// of it on the leg it is searched along: the leg into the point, or the leg out of the turn it lies on.
        /// </summary>
        [Test]
        public void ABurrowersReturnPoint_HasRoadAheadOfIt_OnEveryLevelItCloses()
        {
            int judged = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:LevelDefinition", new[] { LevelFolder }))
            {
                var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                EnemyDefinition boss = level.name.StartsWith("Level_") ? BurrowerOf(level) : null;
                if (boss == null)
                {
                    continue;
                }

                Vector2Int[] road = level.MainRoad;
                int index = Mathf.Clamp(Mathf.RoundToInt(boss.Boss.Burrow.ReturnToRoadShare * (road.Length - 1)), 0, road.Length - 1);
                var centres = new Vector3[road.Length];
                for (int i = 0; i < road.Length; i++)
                {
                    centres[i] = level.Road.CentreOf(road[i]);
                }

                Vector3 along = level.Road.DirectionAt(road[index]);
                bool ahead = RoadAhead(level, centres[index], along);
                if (!ahead && RoadLeg.LeavingNearest(centres, centres[index], out Vector3 turn, out Vector3 heading, out _))
                {
                    ahead = RoadAhead(level, turn, heading);
                }

                Assert.IsTrue(ahead, $"{level.name}: {boss.name} returns to {road[index]} and finds no road ahead of it");
                judged++;
            }

            Assert.Greater(judged, 0, "Drillhead Prime sends the Gravemaw");
        }

        [Test]
        public void TheGunNearestAKnownSpot_IsTheOneThrown()
        {
            var spot = new Vector3(2f, 0f, 2f);
            var guns = new List<Vector3> { new Vector3(5f, 0f, 2f), new Vector3(2f, 0f, 4f), new Vector3(2f, 0f, 7f) };
            Assert.AreEqual(1, BurrowTarget.NearestWithin(guns, spot, 4f));
            Assert.AreEqual(-1, BurrowTarget.NearestWithin(guns, spot, 1.5f), "none within its reach");
            Assert.AreEqual(-1, BurrowTarget.NearestWithin(new List<Vector3>(), spot, 4f));
        }

        /// <summary>
        /// Drillhead Prime, both difficulties played: the guns began to bite when the boss had passed the last rock in
        /// front of the first gate, so its first two burrows found no spot ahead and no window ever opened; at a quarter
        /// of its bar it went under every gate to the rock by the base, where nothing could reach it.
        /// </summary>
        [Test]
        public void TheLastBurrow_PassesTheGates_OnlyWhenAWindowWasOfferedAndLeftAlone()
        {
            var road = new[] { new Vector3(0f, 0f, 0f), new Vector3(80f, 0f, 0f) };
            var spots = BurrowSpots.Along(road, new[] { new Vector3(10f, 0f, 0f), new Vector3(24f, 0f, 0f), new Vector3(69f, 0f, 0f) }, 3f);
            var reach = new BurrowReach(6f, 22f, 4, true, 3f, 6f);
            const float LastGate = 54f;

            BurrowPlan offered = BurrowTarget.Plan(spots, 38f, true, 0f, LastGate, reach);
            Assert.IsTrue(offered.PastGates, "a window left alone: it comes up behind the gates");
            Assert.AreEqual(69f, spots.ProgressOf(offered.Spot), 1e-3f);

            BurrowPlan never = BurrowTarget.Plan(spots, 38f, true, 0f, LastGate, reach, windowOffered: false);
            Assert.IsTrue(never.Cancelled, "no window was ever offered and no rock lies ahead in front of the gates: it walks");

            BurrowPlan inFront = BurrowTarget.Plan(spots, 14f, true, 0f, LastGate, reach, windowOffered: false);
            Assert.IsFalse(inFront.PastGates);
            Assert.AreEqual(24f, spots.ProgressOf(inFront.Spot), 1e-3f, "a rock in front of the gates is still its to take");
        }

        [Test]
        public void AContinentBoss_TakesItsOwnMultiplier_OnlyWhereTheWaveWritesOne()
        {
            var wave = new WaveSpec { HealthMultiplier = 3f };
            Assert.AreEqual(1f, wave.ContinentBossOverWave, "none written: the wave's multiplier, as the boss arena fights it");
            wave.ContinentBossHealth = 0.6f;
            Assert.AreEqual(0.2f, wave.ContinentBossOverWave, 1e-5f, "its own in place of the wave's");
            Assert.AreEqual(0f, new WaveScriptSpec().FinaleBossHealthFor(1), "a level writes none by default");
            var script = new WaveScriptSpec { FinaleBossHealth = new[] { 0.5f, 0.4f } };
            Assert.AreEqual(0.4f, script.FinaleBossHealthFor(1));
            Assert.AreEqual(0.4f, script.FinaleBossHealthFor(3), "a shorter list repeats its last entry");

            // The boss arena (the fight of before this round) writes none, on any boss.
            var arena = AssetDatabase.LoadAssetAtPath<BossArenaDefinition>(ArenaPath);
            Assert.IsNotNull(arena);
            foreach (EnemyDefinition boss in arena.Bosses)
            {
                foreach (WaveDefinition arenaWave in arena.WavesFor(boss))
                {
                    Assert.AreEqual(0f, arenaWave.ContinentBossHealth, $"the arena's {boss.name}");
                }
            }
        }

        [Test]
        public void OnlyAWaveWithAContinentBoss_CarriesAMultiplierForOne()
        {
            int carried = 0;
            // TEST FIX (ruling 251, batch C2-L5): every level that sends a continent boss carries it on its four difficulties
            // (Drillhead Prime and Matriarch's Caldera so far), counted from the levels rather than written as a number.
            var finales = new HashSet<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:LevelDefinition", new[] { LevelFolder }))
            {
                var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                foreach (DifficultyWaves set in level.DifficultyWaves)
                {
                    foreach (WaveDefinition wave in set.Waves)
                    {
                        bool continentBoss = false;
                        foreach (SpawnGroup group in wave.Groups)
                        {
                            continentBoss |= group.Enemy != null && group.Enemy.Boss != null;
                        }

                        if (!continentBoss)
                        {
                            Assert.AreEqual(0f, wave.ContinentBossHealth, level.name);
                        }
                        else
                        {
                            finales.Add(level.name);
                        }

                        carried += wave.ContinentBossHealth > 0f ? 1 : 0;
                    }
                }
            }

            CollectionAssert.IsSubsetOf(new[] { "Level_C1_20", "Level_C2_20" }, finales, "both continent finales send their boss");
            Assert.AreEqual(4 * finales.Count, carried, "each finale's last wave on its four difficulties: " + string.Join(", ", finales));
        }

        [Test]
        public void ALongLevel_IsCreditedNoMoreLengthThanTheLongestTheRuleWasAcceptedOn()
        {
            BalanceRules rules = BalanceRules.Default;
            Assert.AreEqual(36, rules.LevelScalarWavesMost);
            Assert.AreEqual(2.1f * 16f / 36f, rules.LevelScalarPerLength(2.1f, 36), 1e-5f, "Thousand Steps, as before");
            Assert.AreEqual(1.8f * 16f / 36f, rules.LevelScalarPerLength(1.8f, 60), 1e-5f, "sixty waves count as thirty-six");
            Assert.AreEqual(rules.LevelScalarPerLength(2f, 36), rules.LevelScalarPerLength(2f, 50), 1e-5f);
        }

        private static EnemyDefinition BurrowerOf(LevelDefinition level)
        {
            foreach (DifficultyWaves set in level.DifficultyWaves)
            {
                foreach (WaveDefinition wave in set.Waves)
                {
                    foreach (SpawnGroup group in wave.Groups)
                    {
                        if (group.Enemy != null && group.Enemy.Boss != null && group.Enemy.Boss.Signature == BossSignature.Burrow)
                        {
                            return group.Enemy;
                        }
                    }
                }
            }

            return null;
        }

        // A road cell within the cells the dive searches ahead of a point (BurrowSignature.DestinationSearchCells).
        private static bool RoadAhead(LevelDefinition level, Vector3 from, Vector3 heading)
        {
            const int SearchCells = 4;
            for (int d = 2; d <= SearchCells; d++)
            {
                Vector2Int cell = level.Grid.WorldToCell(from + heading * (d * level.Grid.CellSize));
                if (level.Grid.Contains(cell) && level.Road.IsRoad(cell))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
