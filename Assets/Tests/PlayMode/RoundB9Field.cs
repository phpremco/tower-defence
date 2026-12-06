using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Game.Bosses;
using Game.Core;
using Game.Enemies;
using Game.Levels;
using Game.Towers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    /// <summary>
    /// Round B9 (rulings 193, 194): what the lane-switch cases add to <see cref="RoundP2Field"/>, which is used as it is:
    /// level 20's two roads laid out the way the boss's burrow lays them, a gun that shoots ground built as a player
    /// builds one beside either road, and where the boss stands in those terms.
    /// </summary>
    internal sealed class RoundB9Field
    {
        private const string GroundGunPath = "Assets/_Project/Data/Towers/PulseRifle.asset";
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        private readonly RoundP2Field _f;
        private readonly List<int> _paths = new List<int>();
        private BurrowLandings[] _lanes;

        public RoundB9Field(RoundP2Field field) => _f = field;

        /// <summary>After a load: the lanes are read again from the level in play.</summary>
        public void Reset() => _lanes = null;

        /// <summary>The level's ground roads (north first on level 20), each with its own gates.</summary>
        public BurrowLandings[] Lanes
        {
            get
            {
                if (_lanes == null)
                {
                    BurrowPower power = RoundP2Field.GravemawDefinition.Boss.Burrow;
                    FrontSplit.Roads(_f.Context.Level, _paths);
                    _lanes = new BurrowLandings[_paths.Count];
                    for (int i = 0; i < _lanes.Length; i++)
                    {
                        _lanes[i] = new BurrowLandings(_f.Context.Level, power.SpotBesideRoad, power.GateClearance, _paths[i]);
                    }
                }

                return _lanes;
            }
        }

        /// <summary>The level's path index of a lane.</summary>
        public int PathOf(int lane)
        {
            _ = Lanes;
            return _paths[lane];
        }

        public static LaneSwitchPower Rules => RoundP2Field.GravemawDefinition.Boss.Burrow.Lanes;

        /// <summary>The lane a point lies on (the nearer road) and the road covered there.</summary>
        public int LaneOf(Vector3 at, out float progress)
        {
            int best = -1;
            float least = float.PositiveInfinity;
            progress = 0f;
            for (int i = 0; i < Lanes.Length; i++)
            {
                float on = Lanes[i].Road.Project(at, out float off);
                if (off < least)
                {
                    least = off;
                    best = i;
                    progress = on;
                }
            }

            return best;
        }

        /// <summary>The lane the boss stands on and the road covered there.</summary>
        public int BossLane(out float progress) => LaneOf(_f.Boss.transform.position, out progress);

        /// <summary>The first gate of a lane beyond a place, as the level lays it (standing or not).</summary>
        public float FirstGate(int lane) => Lanes[lane].NextGateAfter(-1f);

        public float Clearance => RoundP2Field.GravemawDefinition.Boss.Burrow.GateClearance * _f.Cell;

        /// <summary>How many of the guns answer a place on a lane, by the lane switch's own rule.</summary>
        public int Answering(int lane, float progress, IEnumerable<Tower> guns)
        {
            float reach = Rules.AnswerReach * _f.Cell;
            int count = 0;
            foreach (Tower gun in guns)
            {
                float at = Lanes[lane].Road.Project(gun.Position, out float off);
                if (gun.IsAlive && LaneSwitch.Answers(new LaneAnchor(lane, 0, at, off, 0f), progress, reach))
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>
        /// A gun that shoots ground (the pulse rifle every player starts with), built as a player builds one on the free
        /// cell beside a lane nearest a place on it (in cells), between one and a half and three cells off the road.
        /// </summary>
        public Tower PlantGroundGun(int lane, float cells)
        {
            var placement = Object.FindAnyObjectByType<PlacementController>();
            Type type = typeof(PlacementController);
            MethodInfo canBuild = type.GetMethod("CanBuildTower", Hidden);
            GridMap grid = _f.Context.Level.Grid;
            float cell = _f.Cell;
            Vector2Int best = new Vector2Int(-1, -1);
            float bestScore = float.PositiveInfinity;
            for (int x = 0; x < grid.Size.x; x++)
            {
                for (int y = 0; y < grid.Size.y; y++)
                {
                    var at = new Vector2Int(x, y);
                    float on = Lanes[lane].Road.Project(grid.CellToWorld(at), out float off);
                    if (off < 1.5f * cell || off > 3f * cell || !(bool)canBuild.Invoke(placement, new object[] { at }))
                    {
                        continue;
                    }

                    float score = Mathf.Abs(on - cells * cell);
                    if (score < bestScore)
                    {
                        bestScore = score;
                        best = at;
                    }
                }
            }

            Assert.Less(bestScore, 1.5f * cell, "no free cell beside the road there");
            var gun = AssetDatabase.LoadAssetAtPath<TowerDefinition>(GroundGunPath);
            Assert.AreNotEqual(TargetLayers.None, gun.Targets & TargetLayers.Ground, "the planted gun must shoot ground");
            _f.Context.Wallet.Add(gun.BuildCost);
            _f.Context.SelectedPlacedTower = null;
            type.GetField("_cursor", Hidden).SetValue(placement, best);
            _f.Context.SelectTower(gun);
            type.GetMethod("TryPlace", Hidden).Invoke(placement, null);
            var placed = (Dictionary<Vector2Int, Tower>)type.GetField("_towers", Hidden).GetValue(placement);
            Assert.IsTrue(placed.TryGetValue(best, out Tower tower), "the gun was not built");
            _f.Context.SelectTower(null);
            _f.Context.Mode = PlacementMode.Browsing;
            return tower;
        }

        /// <summary>
        /// Why no dive comes, in words for a failure: where the boss stands, its lane clock, and what the lane rule answers
        /// from here for these guns (a landing the rule gives while no dive follows means no line could be planned to it).
        /// </summary>
        public string WhyNoDive(IEnumerable<Tower> guns)
        {
            float cell = _f.Cell;
            int lane = BossLane(out float at);
            var clock = (LaneClock)RoundP2Field.Get(_f.Signature, "_laneClock");
            var lanes = (BurrowLandings[])RoundP2Field.Get(_f.Signature, "_laneLandings");
            var floors = (float[])RoundP2Field.Get(_f.Signature, "_laneFloors");
            MethodInfo standingGate = typeof(BurrowSignature).GetMethod("NextStandingGate", Hidden);
            LaneSwitchPower power = Rules;
            var rules = new LaneRules(power.MaxGainCells * cell, power.MaxLossCells * cell, power.AnswerReach * cell, power.MinGuns, power.GateReach * cell, power.GateWorth);
            var roads = new List<LaneRoad>();
            string text = $"state {_f.Brain.State} lane {lane} at {at / cell:0.0} cells, bar {_f.Boss.Health.BarFraction:0.000}, stayed {clock.Stayed:0.0} s;";
            for (int i = 0; i < lanes.Length; i++)
            {
                float gate = (float)standingGate.Invoke(_f.Signature, new object[] { lanes[i], floors[i] });
                roads.Add(new LaneRoad(lanes[i].Road.Length, floors[i], gate, Clearance, -1f));
                text += $" road {i} length {lanes[i].Road.Length / cell:0.0} floor {floors[i] / cell:0.0} standing gate {gate / cell:0.0};";
            }

            var anchors = new List<LaneAnchor>();
            int index = 0;
            foreach (Tower gun in guns)
            {
                for (int i = 0; i < lanes.Length; i++)
                {
                    float on = lanes[i].Road.Project(gun.Position, out float off);
                    text += $" gun {index} alive {gun.IsAlive} road {i} at {on / cell:0.0} off {off / cell:0.0};";
                    if (gun.IsAlive && off <= rules.AnswerReach)
                    {
                        anchors.Add(new LaneAnchor(i, index, on, off, 0f));
                    }
                }

                index++;
            }

            float toGoal = lanes[lane].Road.Length - at;
            bool picked = LaneSwitch.Pick(roads, lane, toGoal, anchors, rules, out LaneLanding landing);
            return text + (picked ? $" the rule lands it on road {landing.Road} at {landing.Progress / cell:0.0} with {landing.Guns} gun(s)" : " the rule gives no landing");
        }

        /// <summary>The boss's lane clock is put forward, as if it had stood that long (its least stay is a wait, not a rule under test).</summary>
        public void Stayed(float seconds)
        {
            var clock = (LaneClock)RoundP2Field.Get(_f.Signature, "_laneClock");
            Assert.IsNotNull(clock, "no lane clock: the level has one road");
            clock.Tick(seconds);
        }

        /// <summary>How often Spencer said the line of a moment in this fight (the intro director's own count).</summary>
        public int Said(BossMoment moment)
        {
            var watches = (IList)RoundP2Field.Get(_f.Intro, "_watches");
            int said = 0;
            foreach (object watch in watches)
            {
                said += ((int[])watch.GetType().GetField("Said", Hidden).GetValue(watch))[(int)moment];
            }

            return said;
        }

        public IEnumerator WaitGameSeconds(float seconds)
        {
            float until = Time.time + seconds;
            yield return _f.SkippingLinesUntil(() => Time.time >= until, seconds + " game seconds");
        }
    }
}
