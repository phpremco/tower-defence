using System.Collections.Generic;
using System.Linq;
using Game.Bosses;
using Game.Editor;
using Game.Enemies;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Round B9 (rulings 193, 194) in data: the Gravemaw's bar at Drillhead Prime (Medium x3.5, 40% of it armour), its
    /// harder blows, its lane numbers, its support packs and the cap on its burrow line; the generator's own sources
    /// hold the same; and on the real roads of level 20 a dive lands on the other road, in front of its first gate,
    /// among the guns there.
    /// </summary>
    public sealed class RoundB9DataTests
    {
        private const string DataRoot = "Assets/_Project/Data";
        private const float Eps = 1e-4f;
        private const float BesideRoad = 1.5f;
        private static readonly string[] Difficulties = { "Easy", "Medium", "Hard", "Psycho" };

        private static EnemyDefinition Gravemaw => AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{DataRoot}/Enemies/Gravemaw.asset");

        private static LevelDefinition Drillhead => AssetDatabase.LoadAssetAtPath<LevelDefinition>($"{DataRoot}/Levels/Level_C1_20.asset");

        private static LevelWaves Waves => AssetDatabase.LoadAssetAtPath<LevelWaves>($"{DataRoot}/Waves/Waves_C1_20.asset");

        private static DifficultyProfile Profile(string name) => AssetDatabase.LoadAssetAtPath<DifficultyProfile>($"{DataRoot}/Difficulty/{name}.asset");

        private static float Finale(string difficulty)
        {
            DifficultyWaves set = Waves.Sets.First(s => s.Difficulty.name == difficulty);
            return set.Waves[set.Waves.Length - 1].ContinentBossHealth;
        }

        [Test]
        // TEST FIX (ruling 205): the bar is x2.5 of the bar before round B9, not x3.5.
        // TEST FIX (ruling 236): Medium x2 of that bar (31860), not x2.5.
        public void TheMediumBar_IsTwiceTheOld_AndFortyPerCentOfItIsArmour()
        {
            EnemyDefinition gravemaw = Gravemaw;
            float book = gravemaw.MaxHealth + gravemaw.Armor;
            Assert.AreEqual(39825f, book, 0.5f, "the book sum is the finale stage's, as before");
            Assert.AreEqual(0.4f, gravemaw.Armor / book, 1e-3f);
            float bar = book * Finale("Medium") * Profile("Medium").BossHealthShare;
            Assert.AreEqual(31860f, bar, 1f);
            Assert.AreEqual(2f, bar / 15930f, 1e-3f);
            Assert.AreEqual(6965, gravemaw.Reward, "its reward as before");
        }

        [Test]
        public void TheOtherDifficulties_KeepTheirRatioToMedium()
        {
            float[] before = { 0.3f, 0.4f, 0.4f, 0.6f };
            // TEST FIX (ruling 236): Medium x2, the others x2.5 as ruling 205 set them.
            float[] factor = { 2.5f, 2f, 2.5f, 2.5f };
            for (int i = 0; i < Difficulties.Length; i++)
            {
                Assert.AreEqual(before[i] * factor[i], Finale(Difficulties[i]), Eps, Difficulties[i]);
                Assert.AreEqual(LevelSpecs.DrillFinaleBoss[i], Finale(Difficulties[i]), Eps, Difficulties[i] + ": the spec");
            }
        }

        [Test]
        public void ItsBlowsOnGuns_AreAQuarterHarder_AndItsThrowCostsHalfAGun()
        {
            EnemyDefinition gravemaw = Gravemaw;
            Assert.AreEqual(56f, gravemaw.GunDamage, Eps, "45 x 1.25, rounded");
            Assert.AreEqual(56f, gravemaw.AttackDamage, Eps);
            Assert.AreEqual(0.5f, gravemaw.Boss.Burrow.ThrowHealthShare, Eps, "0.4 x 1.25");
            Assert.AreEqual(110f, gravemaw.BlockadeDamage, Eps, "gates and base as before");
            Assert.AreEqual(2, gravemaw.GunStrikes, "as before");
        }

        [Test]
        public void AWeakPoint_BreaksOnThePointsItBrokeOnBefore()
        {
            BurrowPower power = Gravemaw.Boss.Burrow;
            // TEST FIX (ruling 206): the same points on the x2.5 bar of ruling 205 (39825 x 0.042).
            // TEST FIX (ruling 236): the share stays, so on the Medium bar of 31860 a window takes 31860 x 0.042.
            Assert.AreEqual(0.042f, power.WindowBreakShare, Eps);
            float bar = (Gravemaw.MaxHealth + Gravemaw.Armor) * Finale("Medium");
            Assert.AreEqual(1338f, bar * power.WindowBreakShare, 1f, "the window share of the Medium bar");
            Assert.AreEqual(4f, power.MinAhead, Eps, "as before");
            CollectionAssert.AreEqual(new[] { 0.75f, 0.5f, 0.25f }, power.Thresholds);
        }

        [Test]
        public void ItsLaneNumbers_AreTheAgreedOnes()
        {
            LaneSwitchPower lanes = Gravemaw.Boss.Burrow.Lanes;
            Assert.AreEqual(40f, lanes.StaySeconds, Eps);
            Assert.AreEqual(15f, lanes.MinStaySeconds, Eps);
            Assert.AreEqual(6f, lanes.MaxGainCells, Eps);
            Assert.AreEqual(0f, lanes.MaxLossCells, Eps, "ruling 198: a burrow never lands further from the base than where it went under");
            Assert.AreEqual(4.5f, lanes.AnswerReach, Eps);
            Assert.AreEqual(1, lanes.MinGuns, "ruling 194: one gun that shoots ground is enough, a gate alone never");
            Assert.AreEqual(8f, lanes.GateReach, Eps);
            Assert.AreEqual(2f, lanes.GateWorth, Eps);
            Assert.AreEqual(3.5f, lanes.WarnSeconds, Eps);
            Assert.AreEqual(1.5f, lanes.TravelFactor, Eps);
            Assert.IsNull(lanes.Problem());
        }

        [Test]
        public void ItsSupport_HasARowPerDifficulty_ModestOnMedium_OfCreaturesTheLevelSends()
        {
            BossSupportPower support = Gravemaw.Boss.Support;
            Assert.IsNull(support.Problem());
            Assert.AreEqual(4, support.Rows.Length);
            var sent = new HashSet<EnemyDefinition>();
            foreach (DifficultyWaves set in Waves.Sets)
            {
                foreach (WaveDefinition wave in set.Waves)
                {
                    foreach (SpawnGroup group in wave.Groups)
                    {
                        sent.Add(group.Enemy);
                    }
                }
            }

            float lastInterval = float.MaxValue;
            int lastLargest = 0;
            foreach (string difficulty in Difficulties)
            {
                BossSupportRow row = support.RowFor(difficulty);
                Assert.IsNotNull(row, difficulty);
                Assert.IsNotNull(Profile(difficulty), difficulty + ": the row's name is a profile's");
                int largest = row.Packs.Max(pack => pack.Size);
                Assert.Less(row.Interval, lastInterval, difficulty + ": each step up sends them sooner");
                Assert.GreaterOrEqual(largest, lastLargest, difficulty + ": and no smaller");
                Assert.GreaterOrEqual(row.MaxAlive, largest, difficulty + ": a pack fits under the cap");
                lastInterval = row.Interval;
                lastLargest = largest;
                foreach (BossSupportPack pack in row.Packs)
                {
                    foreach (BossSupportMember member in pack.Members)
                    {
                        Assert.IsFalse(member.Enemy.IsBoss, difficulty);
                        Assert.IsFalse(member.Enemy.Flies, difficulty + ": walkers, they come in on its road");
                        Assert.IsTrue(sent.Contains(member.Enemy), $"{difficulty}: {member.Enemy.name} is a creature of the level");
                    }
                }
            }

            BossSupportRow medium = support.RowFor("Medium");
            Assert.AreEqual(25f, medium.FirstDelay, Eps);
            Assert.AreEqual(32f, medium.Interval, Eps);
            Assert.AreEqual(10, medium.MaxAlive);
            CollectionAssert.AreEqual(new[] { 5, 4 }, medium.Packs.Select(pack => pack.Size).ToArray());
        }

        [Test]
        public void OnlyTheGravemaw_HasSupport()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:BossDefinition", new[] { DataRoot }))
            {
                var boss = AssetDatabase.LoadAssetAtPath<BossDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.AreEqual(boss == Gravemaw.Boss ? 4 : 0, boss.Support.Rows.Length, boss.name);
            }
        }

        [Test]
        public void SpencersBurrowLine_ComesOnceAFight_TheOthersAsBefore()
        {
            var intro = AssetDatabase.LoadAssetAtPath<BossIntroDefinition>($"{DataRoot}/Story/Intros/Intro_Gravemaw.asset");
            Assert.AreEqual(1, intro.BarkLimitFor(BossMoment.Burrow));
            Assert.AreEqual(0, intro.BarkLimitFor(BossMoment.Throw), "no limit");
            Assert.AreEqual(ProjectGenerator.GravemawBurrowBarks, intro.BarkLimitFor(BossMoment.Burrow));
        }

        [Test]
        public void TheGeneratorsOwnNumbers_AreTheAssets()
        {
            EnemyDefinition gravemaw = Gravemaw;
            Assert.AreEqual(ProjectGenerator.GravemawBody, gravemaw.MaxHealth, Eps);
            Assert.AreEqual(ProjectGenerator.GravemawArmour, gravemaw.Armor, Eps);
            Assert.AreEqual(ProjectGenerator.GravemawGunBlow, gravemaw.AttackDamage, Eps);
            Assert.AreEqual(ProjectGenerator.GravemawThrowHealthShare, gravemaw.Boss.Burrow.ThrowHealthShare, Eps);
            Assert.AreEqual(ProjectGenerator.GravemawWindowBreakShare, gravemaw.Boss.Burrow.WindowBreakShare, Eps);
            Assert.AreEqual("SURFACING", Game.Core.Loc.Get("boss.marker.surfacing"));
        }

        // ---------------------------------------------------------------- the real roads of level 20

        private sealed class Field
        {
            public readonly List<int> Paths = new List<int>();
            public readonly List<BurrowLandings> Roads = new List<BurrowLandings>();
            public readonly List<LaneAnchor> Guns = new List<LaneAnchor>();
            public LaneRules Rules;
            public float Clearance;
            public float Cell;

            // A gun beside a road, a cell and a half off it, seen from every road it is in reach of.
            public void Gun(int road, float cells)
            {
                Vector3 on = Roads[road].Road.At(cells * Cell, out Vector3 heading);
                Vector3 at = on + Vector3.Cross(Vector3.up, heading).normalized * BesideRoad * Cell;
                int gun = Guns.Count;
                for (int r = 0; r < Roads.Count; r++)
                {
                    float progress = Roads[r].Road.Project(at, out float off);
                    if (off <= Rules.AnswerReach)
                    {
                        Guns.Add(new LaneAnchor(r, gun, progress, off, 0f));
                    }
                }
            }

            // Every gate of the level standing (or none), no road stood on before.
            public LaneRoad[] Lanes(bool gatesStand) => Roads
                .Select(road => new LaneRoad(road.Road.Length, 0f, gatesStand ? road.NextGateAfter(-1f) : float.PositiveInfinity, Clearance, -1f))
                .ToArray();
        }

        private static Field Level20()
        {
            LevelDefinition level = Drillhead;
            BurrowPower power = Gravemaw.Boss.Burrow;
            LaneSwitchPower lanes = power.Lanes;
            float cell = level.CellSize;
            var field = new Field
            {
                Cell = cell,
                Clearance = power.GateClearance * cell,
                Rules = new LaneRules(lanes.MaxGainCells * cell, lanes.MaxLossCells * cell, lanes.AnswerReach * cell, lanes.MinGuns, lanes.GateReach * cell, lanes.GateWorth),
            };
            FrontSplit.Roads(level, field.Paths);
            foreach (int path in field.Paths)
            {
                field.Roads.Add(new BurrowLandings(level, power.SpotBesideRoad, power.GateClearance, path));
            }

            return field;
        }

        private static float[] Gates(BurrowLandings road, float cell)
        {
            var gates = new List<float>();
            for (float at = road.NextGateAfter(-1f); !float.IsPositiveInfinity(at); at = road.NextGateAfter(at))
            {
                gates.Add(Mathf.Round(at / cell));
            }

            return gates.ToArray();
        }

        [Test]
        public void Level20_HasTwoRoads_EachWithItsOwnGates()
        {
            Field field = Level20();
            CollectionAssert.AreEqual(new[] { 0, 3 }, field.Paths);
            Assert.AreEqual(75f, field.Roads[0].Road.Length / field.Cell, 1.5f, "the north road");
            Assert.AreEqual(61f, field.Roads[1].Road.Length / field.Cell, 1.5f, "the south road");
            float[] north = Gates(field.Roads[0], field.Cell);
            float[] south = Gates(field.Roads[1], field.Cell);
            Assert.AreEqual(3, north.Length, "three gates on the north road");
            Assert.AreEqual(2, south.Length, "two on the south road");
            Assert.AreEqual(27f, north[0], 1f);
            Assert.AreEqual(22f, south[0], 1f);
        }

        [Test]
        public void Level20_ADiveFromTheNorthRoad_LandsOnTheSouthRoad_InFrontOfItsFirstGate_AmongTheGuns()
        {
            Field field = Level20();
            foreach (float at in new[] { 14f, 17f, 20f, 23f, 26f })
            {
                field.Gun(0, at);
            }

            foreach (float at in new[] { 13f, 16f, 19f, 22f })
            {
                field.Gun(1, at);
            }

            float cell = field.Cell;
            float toGoal = field.Roads[0].Road.Length - 20f * cell;
            Assert.IsTrue(LaneSwitch.Pick(field.Lanes(true), 0, toGoal, field.Guns, field.Rules, out LaneLanding south));
            Assert.AreEqual(1, south.Road);
            float gate = field.Roads[1].NextGateAfter(-1f);
            Assert.LessOrEqual(south.Progress, gate - field.Clearance + 1e-3f, "clear of the south road's first gate");
            Assert.GreaterOrEqual(south.Guns, 1, "ruling 194: one gun that shoots ground is enough");
            bool gateAhead = gate - south.Progress <= field.Rules.GateReach;
            Assert.AreEqual(south.Guns + (gateAhead ? field.Rules.GateWorth : 0f), south.Score, Eps, "a gate in reach ahead counts");

            Assert.LessOrEqual(field.Roads[1].Road.Length - south.Progress, toGoal + 1e-3f, "ruling 198: never further from the base than where it dived");

            // Ruling 198: from there the north road's guns in front of its first gate all lie further from the base, so
            // while that gate stands there is no way back; once it has fallen the dive goes on to the guns beyond.
            float back = field.Roads[1].Road.Length - south.Progress;
            Assert.IsFalse(LaneSwitch.Pick(field.Lanes(true), 1, back, field.Guns, field.Rules, out _), "a dive back behind where it stands");
            Assert.IsTrue(LaneSwitch.Pick(field.Lanes(false), 1, back, field.Guns, field.Rules, out LaneLanding north));
            Assert.AreEqual(0, north.Road);
            Assert.LessOrEqual(field.Roads[0].Road.Length - north.Progress, back + 1e-3f, "forward only");
            Assert.GreaterOrEqual(north.Guns, 1);
        }

        [Test]
        public void Level20_WithoutAGunOnTheOtherRoad_ThereIsNoDive_GatesOrNot()
        {
            Field field = Level20();
            foreach (float at in new[] { 14f, 17f, 20f, 23f, 26f })
            {
                field.Gun(0, at);
            }

            float toGoal = field.Roads[0].Road.Length - 20f * field.Cell;
            Assert.IsFalse(LaneSwitch.Pick(field.Lanes(true), 0, toGoal, field.Guns, field.Rules, out _), "two standing gates, no gun: no dive");
            Assert.IsFalse(LaneSwitch.Pick(field.Lanes(false), 0, toGoal, field.Guns, field.Rules, out _));
        }

        [Test]
        public void Level20_PastTheLastGates_ItStillFindsTheGunsNearTheBase_ButNeverInItsLastCells()
        {
            Field field = Level20();
            field.Gun(1, 45f);
            field.Gun(1, 47f);
            float cell = field.Cell;
            float toGoal = field.Roads[0].Road.Length - 60f * cell;
            Assert.IsTrue(LaneSwitch.Pick(field.Lanes(false), 0, toGoal, field.Guns, field.Rules, out LaneLanding landing));
            Assert.AreEqual(1, landing.Road);
            Assert.LessOrEqual(field.Roads[1].Road.Length - landing.Progress, toGoal + field.Rules.MaxLoss + 1e-3f);
            Assert.GreaterOrEqual(field.Roads[1].Road.Length - landing.Progress, toGoal - field.Rules.MaxGain - 1e-3f);
            Assert.IsFalse(LaneSwitch.Pick(field.Lanes(true), 0, toGoal, field.Guns, field.Rules, out _), "behind a standing gate they are no landing");

            float last = field.Rules.MaxGain - 0.1f * cell;
            Assert.IsFalse(LaneSwitch.Pick(field.Lanes(false), 0, last, field.Guns, field.Rules, out _), "in its last cells it stays on the base");
        }
    }
}
