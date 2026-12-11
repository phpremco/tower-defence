using System.Collections;
using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.Enemies;
using Game.Levels;
using Game.Towers;
using UnityEngine;

namespace Game.Bosses
{
    /// <summary>
    /// Burrow (Gravemaw, Docs/BOSSES.md): its entrance through a crack to the colony rig, which it smashes; at each
    /// threshold it dives under, runs a crack line round towers and gates to the tower that hurt it most and throws that
    /// tower; a mine going off on it while it burrows leaves it dazed on the surface; below its last threshold it rages,
    /// faster, and its cracks send creatures up.
    /// Round B9 (ruling 193): only its entrance is a held scene; every burrow plays live. On a level with more than one
    /// ground road a burrow is a lane switch (<see cref="LaneSwitch"/>): it comes up on another road, among the player's
    /// guns, marked a short moment before, and a dive comes due at a threshold or after a stay on one road.
    /// Ruling 196: a boss whose arrival is the start of its road breaks out a few cells into that road, in one held
    /// scene that ends with its roar. On a raid (<see cref="ContinentBossBrain.IsRaid"/>, ruling 205) it fights as in its
    /// own wave, lane switches and all, until its share of the bar is gone: then it dives away and leaves the field alive.
    /// </summary>
    public sealed class BurrowSignature : IBossSignature, IRaidingSignature
    {
        private const float EntranceCrackCells = 7f;
        private const float RevealLead = 2.5f;
        private const float MinTravelMargin = 0.5f;
        private const float StunWobbleDegrees = 9f;
        private const float StunWobbleSpeed = 7f;
        private const float StunIdleRate = 0.4f;
        private const float RoadSurfaceAhead = 7f;
        private const float DestinationSearchCells = 4f;
        private const float ThrowBurstRadius = 1.4f;
        private const float BreakoutBurstRadius = 1.8f;
        private const float RumbleRise = 1.5f;
        // An old crack the new one would touch cools away this fast, before the new one opens over that ground.
        private const float CrossedFadeSeconds = 0.8f;
        // How far either side of its line a crack's footprint reaches beyond its painted half width.
        private const float CrackClearanceMargin = 0.5f;
        // The planned line must start this far ahead of the dive hole along the dive, else the hole replaces its start.
        private const float MinStartLead = 0.3f;
        // On a gate, with a burrow planned but no line for it: how long before a line is searched again.
        private const float LineRetrySeconds = 1f;
        private const float RigDustRadius = 3.4f;
        private const float RigSparkRadius = 1.8f;
        private const float RigSparkHeight = 1.6f;
        private const float RigSecondDustShare = 0.7f;
        // The debris flies up between the hole and the derrick.
        private const float RigDebrisShare = 0.5f;
        private const float OntoRoadClipRate = 1.6f;
        // S5 P2 (ruling 180): under a held scene the trip under the ground runs this much faster, and without the live
        // telegraph's least time: the warning is for a player who can act, and under the hold nobody can.
        private const float SceneTravelSpeedUp = 2f;
        private const string RoadState = "Road";
        // A road it never stood on is left "before the fight": it goes first when two roads can be chosen.
        private const float NeverLeft = -1f;
        private static readonly Color RigDust = new Color(0.55f, 0.48f, 0.4f);
        private static readonly Color RigSparks = new Color(1f, 0.6f, 0.2f);

        // README round 28: what the throw flings stands about this far (model units) to the right of the hole.
        private const float ThrowSideCells = 1f;
        private static readonly Color Earth = new Color(1f, 0.55f, 0.25f);
        private static readonly float[] Turns = { 0f, 25f, -25f, 50f, -50f, 80f, -80f, 120f, -120f, 180f };

        private readonly ContinentBossBrain _brain;
        private readonly List<Vector3> _route = new List<Vector3>(64);
        private readonly List<Vector3> _crack = new List<Vector3>(64);
        // The cracks still on the field and the lines they were laid along: a new one keeps off them, or they go first.
        private readonly List<CrackLineView> _lines = new List<CrackLineView>(4);
        private readonly List<List<Vector3>> _linePaths = new List<List<Vector3>>(4);
        private readonly HashSet<Vector2Int> _scarred = new HashSet<Vector2Int>();
        private readonly WeakPointWindow _window = new WeakPointWindow();
        private readonly BurrowWindows _windows;
        private ThresholdTracker _burrows = new ThresholdTracker(new float[0]);
        private BurrowLandings _landings;
        private BurrowSpots _spots;
        private readonly List<Tower> _guns = new List<Tower>();
        private readonly List<Vector3> _gunPositions = new List<Vector3>();
        private readonly List<float> _gunRoadPoints = new List<float>();
        private readonly List<float> _gunDamage = new List<float>();
        private readonly List<int> _hunted = new List<int>(HuntBurrow.Tries + 1);
        private BurrowReach _reach;
        private WeakPointView _weakPoint;
        private GateBurrow _gateBurrow;
        private Vector3 _keptHeading;
        private BurrowRise _keptRise;
        private float _nextLineSearch;
        private bool _struck;
        private bool _enraged;
        private float _riseAge;
        private bool _leftScene;

        // Round B9 (ruling 193): on a level with more than one ground road a burrow is a lane switch.
        private sealed class LanePlan
        {
            public int Lane;
            public float From;
            public float To;
            public float At;
            public Vector3 Stand;
            public Vector3 Heading;
            public Vector3 Pivot;
            public Vector3 Hole;
            public Tower Target;
            public BurrowRise Rise;
        }

        private readonly List<int> _lanePaths = new List<int>(4);
        private readonly List<LaneRoad> _laneRoads = new List<LaneRoad>(4);
        private readonly List<LaneAnchor> _laneAnchors = new List<LaneAnchor>(64);
        private BurrowLandings[] _laneLandings;
        private float[] _laneFloors;
        private float[] _laneLeft;
        private LaneClock _laneClock;
        private LaneRules _laneRules;
        private LanePlan _keptLane;
        private int _lane;
        private float _nextLaneSearch;

        // Ruling 196: the road it came up on at its entrance, and its raid's clock (null outside a raid).
        private BurrowLandings _entranceRoad;
        private RaidClock _raid;
        private bool _entered;
        // Seconds a scene goes on after the clip that brings it up (its entrance roar).
        private float _sceneTail;

        /// <summary>
        /// Raised when a trip to a known spot begins: where it will come up and how long that is announced (the
        /// long telegraph for the burrow that passes the gates). For the cue on the ground and at the screen's edge,
        /// which know a place by its spot's own road point.
        /// </summary>
        public event System.Action<Vector3, float> SurfaceAnnounced;

        /// <summary>
        /// Raised with where it broke out of the ground after a burrow (not at its entrance under the rig): the known
        /// spot's own point when it came up at one.
        /// </summary>
        public event System.Action<Vector3> Surfaced;

        /// <summary>
        /// Round B9: raised a short moment before it breaks out of the ground after a lane switch, with the place and the
        /// seconds left. Its burrows play live; this is what tells the player where to look.
        /// </summary>
        public event System.Action<Vector3, float> SurfaceWarned;

        /// <summary>The weak point that shows after each surfacing on a known spot; a view listens to its events.</summary>
        public WeakPointWindow Window => _window;

        public BurrowSignature(ContinentBossBrain brain)
        {
            _brain = brain;
            _windows = new BurrowWindows(_window);
            // The brain and its creature live and die together, so the subscription lives as long as the signature.
            brain.Enemy.StruckWhileHidden += (enemy, amount) => _struck = true;
            // Only damage taken while the window is open counts against it (WeakPointWindow.Hit).
            brain.Enemy.DamagedBy += (enemy, source, dealt) => _window.Hit(dealt);
        }

        private BossField Field => _brain.Field;
        private Enemy Enemy => _brain.Enemy;
        private EnemyView View => _brain.View;
        private BossDefinition Boss => _brain.Boss;
        private bool Alive => _brain.Alive;
        private Vector3 Position => _brain.transform.position;

        public bool WantsOffStructure => RaidOver || (HasLanes ? LaneDue && LaneToGoal() >= _laneRules.MaxGain : _burrows.IsDue(Enemy.Health.BarFraction));

        // S5 M7b-3: on a level with known spots the burrow itself decides (GateBurrow); elsewhere any burrow that is due
        // calls it off, as before.
        public bool TryLeaveGate(Vector3 land)
        {
            if (RaidOver)
            {
                // Its raid is over: it climbs down and dives away where it lands.
                return true;
            }

            if (HasLanes)
            {
                return TryLeaveGateForLane(land);
            }

            if (!HasSpots)
            {
                return true;
            }

            return Time.time >= _nextLineSearch
                && _gateBurrow.TryLeave(_burrows, Enemy.Health.BarFraction, Enemy.PathProgress, plan => HasLineFrom(land, plan));
        }

        public void Begin()
        {
            _burrows = new ThresholdTracker(Boss.Burrow.Thresholds);
            _struck = false;
            _enraged = false;
            _windows.Reset();
            ReadSpots();
            ReadLanes();
            _entranceRoad = null;
            _entered = false;
            _sceneTail = 0f;
            _raid = _brain.IsRaid ? new RaidClock(_brain.RaidShare, Enemy.Health.BarFraction) : null;
            LeavingRaid = false;
        }

        // The level's rocks and cracks laid along the boss's own road, once per fight; none on a level that names none.
        private void ReadSpots()
        {
            BurrowPower power = Boss.Burrow;
            _spots = null;
            _landings = null;
            _gateBurrow = null;
            _nextLineSearch = 0f;
            if (Field.Level.BurrowSpots.Length == 0)
            {
                return;
            }

            // S5 M7b: the plan, the landing, the cue and the throw all take the spot's one landing.
            _landings = new BurrowLandings(Field.Level, power.SpotBesideRoad, power.GateClearance);
            _spots = BurrowSpots.Of(_landings);
            // S5 M6: the window's glow and ring, once for this boss (a pooled boss keeps its signature).
            if (_weakPoint == null)
            {
                _weakPoint = WeakPointView.Create(Field.Effects, _window, View);
            }

            _reach = new BurrowReach(power.MinAhead, power.MaxAhead, power.BreakSteps, power.LastSurfacesPastGates, power.TelegraphSeconds, power.LastTelegraphSeconds);
            _gateBurrow = new GateBurrow(_landings, _spots, _reach, _windows, NextStandingGateOnMain);
        }

        private float NextStandingGateOnMain(float progress) => NextStandingGate(_landings, progress);

        // S5 P2: road covered at the first gate still standing beyond a place on a road (the gates on the field, laid
        // along that road the way BurrowLandings lays the level's), or infinity.
        private float NextStandingGate(BurrowLandings landings, float progress)
        {
            float next = float.PositiveInfinity;
            float beside = Boss.Burrow.SpotBesideRoad * Field.Grid.CellSize;
            StructureRegistry structures = Field.Context.Structures;
            for (int i = 0; i < structures.Count; i++)
            {
                if (!(structures[i] is Tower gate) || !gate.Definition.BlocksGroundEnemies || !gate.IsAlive)
                {
                    continue;
                }

                float at = landings.Road.Project(Field.Grid.CellToWorld(Field.Grid.WorldToCell(gate.Position)), out float off);
                if (off <= beside && at > progress && at < next)
                {
                    next = at;
                }
            }

            return next;
        }

        // Road covered at the last gate of the level at or behind a place on a road, standing or fallen; -1 without one.
        private static float GateBehind(BurrowLandings landings, float progress)
        {
            float behind = -1f;
            for (float gate = landings.NextGateAfter(-1f); gate <= progress; gate = landings.NextGateAfter(gate))
            {
                behind = gate;
            }

            return behind;
        }

        public IEnumerator Entrance() => Boss.Arrival == BossArrival.ColonyRig ? RigEntrance() : RoadEntrance();

        public IEnumerator NextAct()
        {
            if (RaidOver)
            {
                return RaidLeave();
            }

            if (HasLanes)
            {
                return NextLaneAct();
            }

            if (_gateBurrow != null && _gateBurrow.TryTake(out BurrowPlan kept))
            {
                return KeptBurrow(kept);
            }

            return _burrows.TryCross(Enemy.Health.BarFraction) ? Burrow(true) : null;
        }

        public IEnumerator AtStructure(IStructure structure) => null;

        public void OnRoad(float deltaTime) => CheckRage();

        public void Always(float deltaTime)
        {
            _window.Tick(deltaTime);
            // A raid's length counts every second it is up, from the end of its entrance.
            if (_raid != null && _entered && !_brain.Hidden)
            {
                _raid.Tick(deltaTime);
            }

            // Its stay on a road counts while it is up on it or on one of its gates.
            if (HasLanes && (_brain.OnStructure || _brain.State == RoadState))
            {
                _laneClock.Tick(deltaTime);
            }
        }

        public void End()
        {
        }

        // ---------------------------------------------------------------- lane switch (round B9, ruling 193)

        private bool HasLanes => _laneLandings != null;

        private bool LaneDue => _laneClock.IsDue(_burrows.IsDue(Enemy.Health.BarFraction));

        // The ground roads of a level with more than one, each laid out with its own gates, once per fight.
        private void ReadLanes()
        {
            _laneLandings = null;
            _keptLane = null;
            _laneClock = null;
            _nextLaneSearch = 0f;
            _lane = 0;
            FrontSplit.Roads(Field.Level, _lanePaths);
            if (_lanePaths.Count < 2)
            {
                return;
            }

            BurrowPower power = Boss.Burrow;
            LaneSwitchPower lanes = power.Lanes;
            float cell = Field.Grid.CellSize;
            _laneLandings = new BurrowLandings[_lanePaths.Count];
            _laneFloors = new float[_lanePaths.Count];
            _laneLeft = new float[_lanePaths.Count];
            for (int i = 0; i < _lanePaths.Count; i++)
            {
                _laneLandings[i] = new BurrowLandings(Field.Level, power.SpotBesideRoad, power.GateClearance, _lanePaths[i]);
                _laneLeft[i] = NeverLeft;
            }

            _laneClock = new LaneClock(lanes.StaySeconds, lanes.MinStaySeconds);
            _laneRules = new LaneRules(lanes.MaxGainCells * cell, lanes.MaxLossCells * cell, lanes.AnswerReach * cell, lanes.MinGuns, lanes.GateReach * cell, lanes.GateWorth);
        }

        // The road it stands on, by the road cell under it; off every road it keeps the one it last stood on.
        private void FindLane()
        {
            if (OffRoadRoute.TryProgress(Field.Level.Road, Field.Grid.WorldToCell(Position), out int path, out _))
            {
                int lane = _lanePaths.IndexOf(path);
                _lane = lane >= 0 ? lane : _lane;
            }
        }

        private float LaneProgress() => _laneLandings[_lane].Road.Project(Position, out _);

        // How far it still has to the base along the road it stands on.
        private float LaneToGoal() => _laneLandings[_lane].Road.Length - LaneProgress();

        // A broken weak point calls the dive that is due off: it is used up, and its stay on this road starts over.
        private bool TakeBrokenWindow()
        {
            if (_windows.BreakBefore < 1f)
            {
                return false;
            }

            TakeDue();
            _laneClock.Landed();
            return true;
        }

        // The dive that is due is answered: a crossed threshold and the window before it are used up.
        private void TakeDue()
        {
            _burrows.TryCross(Enemy.Health.BarFraction);
            _windows.TakeBreak();
        }

        private IEnumerator NextLaneAct()
        {
            if (_keptLane != null)
            {
                LanePlan kept = _keptLane;
                _keptLane = null;
                return LaneBurrow(kept);
            }

            if (!LaneDue || Time.time < _nextLaneSearch)
            {
                return null;
            }

            bool threshold = _burrows.IsDue(Enemy.Health.BarFraction);
            if (TakeBrokenWindow())
            {
                _brain.Record.Burrows++;
                return CalledOff();
            }

            FindLane();
            LanePlan plan = PlanLane(Position);
            if (plan != null)
            {
                TakeDue();
                return LaneBurrow(plan);
            }

            _nextLaneSearch = Time.time + LineRetrySeconds;
            if (!threshold)
            {
                // Its stay is over but no other road has a place the player can answer: it stays, and asks again.
                return null;
            }

            // A threshold with nowhere to go is the roar it always was.
            TakeDue();
            _laneClock.Landed();
            _brain.Record.Burrows++;
            return CalledOff();
        }

        private IEnumerator CalledOff()
        {
            yield return _brain.Roar();
            yield return _brain.BackToRoad();
        }

        // On a gate: it leaves only for a lane switch that really happens, planned from where it climbs down and kept
        // until it is off the gate.
        private bool TryLeaveGateForLane(Vector3 land)
        {
            if (Time.time < _nextLaneSearch || TakeBrokenWindow())
            {
                return false;
            }

            FindLane();
            LanePlan plan = PlanLane(land);
            if (plan == null)
            {
                _nextLaneSearch = Time.time + LineRetrySeconds;
                return false;
            }

            TakeDue();
            _keptLane = plan;
            return true;
        }

        // Where a dive from here would bring it up on another road (LaneSwitch), and the line there: beside the gun in
        // reach that hurt it most when there is room (it throws that gun), else on the road itself. Null when no other road
        // has an answerable place, or no line leads there.
        private LanePlan PlanLane(Vector3 from)
        {
            Field.Refresh();
            MarkScarred();
            // Ruling 207: measured from where it really dives, which after a climb down is past its gate.
            RoadLine under = _laneLandings[_lane].Road;
            float toGoal = under.Length - under.Project(from, out _);
            float clearance = Boss.Burrow.GateClearance * Field.Grid.CellSize;
            _laneRoads.Clear();
            for (int i = 0; i < _laneLandings.Length; i++)
            {
                BurrowLandings road = _laneLandings[i];
                _laneRoads.Add(new LaneRoad(road.Road.Length, _laneFloors[i], NextStandingGate(road, _laneFloors[i]), clearance, _laneLeft[i]));
            }

            AnsweringGuns();
            if (!LaneSwitch.Pick(_laneRoads, _lane, toGoal, _laneAnchors, _laneRules, out LaneLanding landing))
            {
                return null;
            }

            BurrowLandings to = _laneLandings[landing.Road];
            LaneSwitch.Stretch(_laneRoads[landing.Road], toGoal, _laneRules, out float first, out _);
            Vector3 stand = to.StandNear(to.Road.At(landing.Progress, out _), first, landing.Progress, out Vector3 along);
            float at = to.Road.Project(stand, out _);
            if (!LaneSwitch.HoldsGround(_laneRoads[landing.Road], at, toGoal, _laneRules))
            {
                // The place it would really stand lies behind the dive: no dive.
                return null;
            }

            var plan = new LanePlan { Lane = landing.Road, From = first, To = landing.Progress, At = at, Stand = stand };
            BossClip down = BossClip.Of(View, ModelClipRole.BurrowDown, Boss.MechanicClipRate);
            BossClip up = BossClip.Of(View, ModelClipRole.SurfaceThrow, Boss.MechanicClipRate);
            RankAnswering(landing);
            foreach (int index in _hunted)
            {
                if (PlanBurrow(from, _guns[index], null, null, down, up, true, out plan.Heading, out plan.Pivot, out Vector3 forward, out bool throws) && throws)
                {
                    plan.Target = _guns[index];
                    plan.Hole = plan.Pivot + forward * up.Anchor;
                    return plan;
                }
            }

            BurrowRise rise = BurrowRise.From(to.Road.At(at - up.Forward, out _), stand, along, up.Anchor, up.Forward);
            if (PlanBurrow(from, null, rise.Start, rise, down, up, false, out plan.Heading, out plan.Pivot, out _, out _))
            {
                plan.Rise = rise;
                plan.Hole = rise.Hole;
                return plan;
            }

            return null;
        }

        // Every standing gun that shoots ground (never a gate or a base turret), seen from each road it stands near.
        private void AnsweringGuns()
        {
            _guns.Clear();
            _laneAnchors.Clear();
            StructureRegistry structures = Field.Context.Structures;
            for (int i = 0; i < structures.Count; i++)
            {
                if (!(structures[i] is Tower tower) || !tower.CanBeSold || !StillStanding(tower) || (tower.Definition.Targets & TargetLayers.Ground) == 0)
                {
                    continue;
                }

                float damage = _brain.Tally.Of(tower);
                for (int lane = 0; lane < _laneLandings.Length; lane++)
                {
                    float at = _laneLandings[lane].Road.Project(tower.Position, out float off);
                    if (off <= _laneRules.AnswerReach)
                    {
                        _laneAnchors.Add(new LaneAnchor(lane, _guns.Count, at, off, damage));
                    }
                }

                _guns.Add(tower);
            }
        }

        // The guns that answer a landing, the one that hurt it most first, as many as a hunt tries.
        private void RankAnswering(in LaneLanding landing)
        {
            _hunted.Clear();
            for (int i = 0; i < _laneAnchors.Count; i++)
            {
                LaneAnchor gun = _laneAnchors[i];
                if (gun.Road != landing.Road || !LaneSwitch.Answers(gun, landing.Progress, _laneRules.AnswerReach))
                {
                    continue;
                }

                int at = _hunted.Count;
                while (at > 0 && _brain.Tally.Of(_guns[_hunted[at - 1]]) < gun.Damage)
                {
                    at--;
                }

                if (at < HuntBurrow.Tries)
                {
                    _hunted.Insert(at, gun.Gun);
                    if (_hunted.Count > HuntBurrow.Tries)
                    {
                        _hunted.RemoveAt(HuntBurrow.Tries);
                    }
                }
            }
        }

        // The dive to another road, live: the place is marked a short moment before it breaks out there; it throws the gun
        // it comes up beside, stands on that road and walks. A mine on its line ends the trip where it is, and it stands
        // on the nearer of the two roads, inside the stretch it may stand in there.
        private IEnumerator LaneBurrow(LanePlan plan)
        {
            _brain.State = "Burrow";
            _brain.Record.Burrows++;
            Enemy.SetDirected(true);
            int from = _lane;
            float dived = LaneProgress();
            float clearance = Boss.Burrow.GateClearance * Field.Grid.CellSize;
            LeaveLane(dived, clearance);
            BossClip down = BossClip.Of(View, ModelClipRole.BurrowDown, Boss.MechanicClipRate);
            BossClip up = BossClip.Of(View, ModelClipRole.SurfaceThrow, Boss.MechanicClipRate);
            Enemy.SetReturnsTo(plan.Stand);
            _lane = plan.Lane;
            yield return DiveAndTravel(down, plan.Heading, plan.Rise != null ? plan.Rise.Start : plan.Pivot, plan.Target, true, Boss.Burrow.Lanes.TravelFactor, plan.Hole);
            if (_struck)
            {
                BurrowLandings back = _laneLandings[from];
                HuntBurrow.Stretch(dived, GateBehind(back, dived), NextStandingGate(back, dived), clearance, 0f, back.Road.Length, out float backFrom, out float backTo);
                back.Road.Project(Position, Mathf.Min(backFrom, backTo), backTo, out float offBack);
                _laneLandings[plan.Lane].Road.Project(Position, plan.From, plan.To, out float offOn);
                bool stays = offBack < offOn;
                _lane = stays ? from : plan.Lane;
                BurrowRise cut = stays ? RiseWhereStruck(back, backFrom, backTo, up) : RiseWhereStruck(_laneLandings[plan.Lane], plan.From, plan.To, up);
                yield return RiseOntoRoad(cut, up, null, cut.Hole, true, new BossRise(BossRiseKind.CutShort, up.Role, cut.Hole));
                yield break;
            }

            BurrowRise rise = plan.Rise ?? RiseWhereStruck(_laneLandings[plan.Lane], plan.At, plan.At, up);
            yield return RiseOntoRoad(rise, up, plan.Target, rise.Hole, true, new BossRise(BossRiseKind.Burrow, up.Role, rise.Hole));
        }

        // It leaves a road: it will come back to it where it left or further. Left from on or past a gate that still
        // stands (it climbed down for this dive), that place is in front of the gate.
        private void LeaveLane(float dived, float clearance)
        {
            float gate = NextStandingGate(_laneLandings[_lane], _laneFloors[_lane]);
            float left = !float.IsPositiveInfinity(gate) && dived > gate - clearance ? gate - clearance : dived;
            _laneFloors[_lane] = Mathf.Max(_laneFloors[_lane], left);
            _laneLeft[_lane] = Time.time;
        }

        // ---------------------------------------------------------------- raid (ruling 196)

        // The road it is on: its lane on a level with several roads, else the road it came up on (the main road).
        private BurrowLandings RoadUnder()
        {
            if (HasLanes)
            {
                FindLane();
                return _laneLandings[_lane];
            }

            return _entranceRoad ?? (_entranceRoad = _landings ?? new BurrowLandings(Field.Level, Boss.Burrow.SpotBesideRoad, Boss.Burrow.GateClearance));
        }

        // Its raid ends at its share of the bar and at nothing else (ruling 205): until then the gates and the base are its to take.
        private bool RaidOver => _raid != null && _raid.IsOver(Enemy.Health.BarFraction);

        /// <summary>True from the moment its raid is over and it dives away: nothing keeps it on the field any more.</summary>
        public bool LeavingRaid { get; private set; }

        /// <summary>Ruling 207: its own wave has come while it was still up. Its raid is its fight from here on: nothing ends it but its death.</summary>
        public void EndRaid() => _raid = null;

        /// <summary>Seconds it has been up in its raid, and the share of its bar it lost there; zero outside a raid (for tests and probes).</summary>
        public float RaidSecondsUp => _raid != null ? _raid.Up : 0f;

        /// <summary>Round C2-F9: how far the player is towards driving it off, or -1 outside a raid (the boss bar shows it).</summary>
        public float RaidProgress => _raid != null ? _raid.Progress(Enemy.Health.BarFraction) : -1f;

        // It dives where it stands, live, and is gone: the brain tells whoever runs the raid, who takes it off the field.
        private IEnumerator RaidLeave()
        {
            LeavingRaid = true;
            _brain.State = "Burrow";
            Enemy.SetDirected(true);
            BossClip down = BossClip.Of(View, ModelClipRole.BurrowDown, Boss.MechanicClipRate);
            Vector3 heading = Enemy.Heading;
            Enemy.Place(Position, heading);
            View.PlayScripted(ModelClipRole.BurrowDown, down.Rate, true);
            yield return _brain.Wait(down.Moment);
            _brain.Impact(Position + heading * down.Anchor, BreakoutBurstRadius, Earth);
            Enemy.SetConcealed(true, 0f);
            _brain.Record.WentUnder++;
            yield return _brain.Wait(down.Seconds - down.Moment);
            if (Alive)
            {
                _brain.LeaveRaid();
            }
        }

        // ---------------------------------------------------------------- entrance

        // The lane whose line runs nearest to where it is: the road it was sent out on, before it has stood anywhere.
        private int NearestLane()
        {
            int nearest = 0;
            float least = float.PositiveInfinity;
            for (int lane = 0; lane < _laneLandings.Length; lane++)
            {
                _laneLandings[lane].Road.Project(Position, out float off);
                if (off < least)
                {
                    least = off;
                    nearest = lane;
                }
            }

            return nearest;
        }

        // Ruling 196: the ground cracks open from beyond the field's edge along the first cells of its road; it breaks out
        // there and roars, in one held scene (where a focus director shows it), and from then on everything is live.
        private IEnumerator RoadEntrance()
        {
            _brain.State = "Entrance";
            Enemy.SetDirected(true);
            Enemy.SetConcealed(true, 0f);
            Field.Refresh();
            if (HasLanes)
            {
                _lane = NearestLane();
            }

            _entranceRoad = HasLanes ? _laneLandings[_lane] : RoadUnder();
            RoadLine road = _entranceRoad.Road;
            float cell = Field.Grid.CellSize;
            BossClip up = BossClip.Of(View, ModelClipRole.SurfaceThrow, Boss.MechanicClipRate);
            // The hole lies the data's cells into the road; its clip starts its anchor short of it and carries it on.
            float startAt = Mathf.Max(0f, Boss.Burrow.EntranceRoadCells * cell - up.Anchor);
            Vector3 start = road.At(startAt, out Vector3 along);
            Vector3 stand = road.At(startAt + up.Forward, out Vector3 heading);
            BurrowRise rise = BurrowRise.From(start, stand, heading, up.Anchor, up.Forward);
            Vector3 origin = start - along * (EntranceCrackCells * cell);
            _crack.Clear();
            _crack.Add(origin);
            _crack.Add(rise.Hole);
            _route.Clear();
            _route.Add(origin);
            _route.Add(rise.Start);
            Enemy.SetReturnsTo(stand);
            Enemy.Place(origin, BossGeometry.Flat(rise.Start - origin));
            yield return TravelUnder(_crack, _route, null, false);
            _brain.BeginScene(true);
            yield return RiseOntoRoad(rise, up, null, rise.Hole, false, new BossRise(BossRiseKind.Entrance, up.Role, rise.Hole), true);
        }

        // The ground cracks open along the field's edge towards the colony rig; the boss breaks out under it, flings the
        // derrick over and roars, then makes for the road.
        private IEnumerator RigEntrance()
        {
            _brain.State = "Entrance";
            Enemy.SetDirected(true);
            Enemy.SetConcealed(true, 0f);
            Enemy.SetReturnsTo(TryReturn(out BurrowLanding back) ? back.Stand : RoadPoint(Boss.Burrow.ReturnToRoadShare));
            Field.Refresh();
            Vector3 rig = Field.RigPosition;
            Vector3 towards = BossGeometry.Flat(OffRoadRoute.NearestRoadCellWorld(Field.Level, rig) - rig);
            BossClip throwClip = BossClip.Of(View, ModelClipRole.SurfaceThrow, Boss.MechanicClipRate);
            Vector3 inward = towards;
            Vector3 hole = rig;
            Vector3 pivot = rig;
            // It comes up facing the field, the rig on its right where the throw lands; it turns until its body has room.
            foreach (float turn in Turns)
            {
                inward = Quaternion.Euler(0f, turn, 0f) * towards;
                hole = rig - Vector3.Cross(Vector3.up, inward) * (ThrowSideCells * _brain.Scale);
                pivot = hole - inward * throwClip.Anchor;
                if (BossRoutes.ClearOfFootprints(Field, pivot, pivot + inward * throwClip.Forward))
                {
                    break;
                }
            }

            Vector3 origin = EntranceOrigin(rig);
            _crack.Clear();
            _crack.Add(origin);
            _crack.Add(hole);
            _route.Clear();
            _route.Add(origin);
            _route.Add(pivot);
            Enemy.Place(origin, BossGeometry.Flat(pivot - origin));
            yield return TravelUnder(_crack, _route, null, false);
            // S5 P2: from the break-out to its landing on the road, one held scene (where a focus director shows it).
            _brain.BeginScene(true);
            yield return Breakout(pivot, inward, null, true, BossRiseKind.Entrance);
            yield return Burrow(false);
            // However the way back went (a rock, the road, a roar), the scene is over once it is on its road.
            _brain.EndScene();
        }

        // Where the entrance crack begins: along the field's edge from the rig, on the side that stays outside the field.
        private Vector3 EntranceOrigin(Vector3 rig)
        {
            Vector3 outward = rig;
            outward.y = 0f;
            Vector3 along = Vector3.Cross(Vector3.up, outward.normalized) * (EntranceCrackCells * Field.Grid.CellSize);
            Vector2 half = Field.Level.WorldSize * 0.5f;
            Vector3 first = rig + along;
            return ColonyRigPlacement.OutsideField(first, half, 0f) ? first : rig - along;
        }

        // ---------------------------------------------------------------- burrow

        // The signature dive at a threshold goes for the tower that hurt it most; the dive after the entrance (not a
        // signature one) only carries it from the rig to the start of the road, so the fight runs the whole road. On a
        // level with known spots that dive comes up at one too.
        private IEnumerator Burrow(bool signature)
        {
            _brain.State = "Burrow";
            if (signature)
            {
                _brain.Record.Burrows++;
            }

            Enemy.SetDirected(true);
            Field.Refresh();
            Tower target = signature ? _brain.Tally.Top(StillStanding) : null;
            MarkScarred();
            Vector3? destination = signature ? (Vector3?)null : RoadPoint(Boss.Burrow.ReturnToRoadShare);
            if (!signature && TryReturn(out BurrowLanding back))
            {
                if (PlanToSpot(back, Position, out Vector3 dive, out BurrowRise rise))
                {
                    yield return BurrowTo(back, dive, rise, Boss.Burrow.TelegraphSeconds, false, BossRiseKind.Return);
                    yield break;
                }

                Debug.Log($"[Boss] {Boss.name}: no line to the rock of {Field.Level.BurrowSpots[back.Spot]} for its return; it comes up on the road instead.");
            }

            if (signature && HasSpots)
            {
                // S5 decision D6: on a level with known spots it surfaces on one of them, forward on its own road, and
                // what the players did to its weak point since the last surfacing shortens or cancels the trip.
                BurrowPlan plan = _gateBurrow.PlanOnRoad(Enemy.PathProgress, _burrows.Done);
                if (plan.NoSpotInReach)
                {
                    // S5 P2, layer B: no spot in reach and the weak point not broken: it hunts a gun instead.
                    yield return Hunt();
                    yield break;
                }

                if (plan.Cancelled)
                {
                    yield return _brain.Roar();
                    yield return _brain.BackToRoad();
                    yield break;
                }

                yield return BurrowToSpot(_landings.All[plan.Spot], plan.TelegraphSeconds, KindOf(plan));
                yield break;
            }

            BossClip down = BossClip.Of(View, ModelClipRole.BurrowDown, Boss.MechanicClipRate);
            BossClip up = BossClip.Of(View, ModelClipRole.SurfaceThrow, Boss.MechanicClipRate);
            if (!PlanBurrow(Position, target, destination, null, down, up, false, out Vector3 heading, out Vector3 pivot, out Vector3 forward, out bool throws)
                && (signature || !PlanStraightReturn(destination.Value, down, up, out heading, out pivot, out forward)))
            {
                // Nowhere to go under without crossing a structure: it roars and keeps walking.
                yield return _brain.Roar();
                yield return _brain.BackToRoad();
                yield break;
            }

            Enemy.SetReturnsTo(pivot + forward * up.Forward);
            yield return DiveAndTravel(down, heading, pivot, throws ? target : null, signature, signature ? 1f : Boss.Burrow.ReturnSpeedFactor);
            Enemy.SetReturnsTo(null);
            // A hit under the ground cuts only a burrow short; the trip back to the road runs on to its end.
            BossRiseKind kind = _struck && signature ? BossRiseKind.CutShort : signature ? BossRiseKind.Burrow : BossRiseKind.Return;
            yield return Breakout(Position, _struck ? Enemy.Heading : forward, throws && !_struck ? target : null, false, kind);
        }

        // S5 P2, layer B: the gun that hurt it most inside the stretch it may come up in (HuntBurrow), the next two if no
        // place beside it is free; it comes up beside that gun as the old signature did, throws it at its clip's moment,
        // and stands on its road inside the stretch, clear of every gate (the rule of a burrow cut short). With no gun to
        // hunt it roars and walks on.
        private IEnumerator Hunt()
        {
            float progress = Enemy.PathProgress;
            float clearance = Boss.Burrow.GateClearance * Field.Grid.CellSize;
            HuntBurrow.Stretch(progress, GateBehind(_landings, progress), _gateBurrow.NextStandingGate(progress), clearance, BurrowTarget.ReachAhead(_reach, _gateBurrow.LastBreak), _landings.Road.Length, out float from, out float to);
            Field.Refresh();
            MarkScarred();
            HuntableGuns();
            HuntBurrow.Ranked(_gunRoadPoints, _gunDamage, from, to, _hunted);
            BossClip down = BossClip.Of(View, ModelClipRole.BurrowDown, Boss.MechanicClipRate);
            BossClip up = BossClip.Of(View, ModelClipRole.SurfaceThrow, Boss.MechanicClipRate);
            Tower target = null;
            Vector3 heading = Vector3.zero;
            Vector3 pivot = Vector3.zero;
            foreach (int index in _hunted)
            {
                if (PlanBurrow(Position, _guns[index], null, null, down, up, true, out heading, out pivot, out _, out bool throws) && throws)
                {
                    target = _guns[index];
                    break;
                }
            }

            if (target == null)
            {
                yield return _brain.Roar();
                yield return _brain.BackToRoad();
                yield break;
            }

            Enemy.SetReturnsTo(_landings.StandNear(pivot, from, to, out _));
            yield return DiveAndTravel(down, heading, pivot, target, true, 1f);
            bool struck = _struck;
            BurrowRise rise = RiseWhereStruck(_landings, from, to, up);
            yield return RiseOntoRoad(rise, up, struck ? null : target, rise.Hole, true, new BossRise(struck ? BossRiseKind.CutShort : BossRiseKind.Burrow, up.Role, rise.Hole));
        }

        // The standing guns (never a gate or a base turret) with their points on its road and the damage each did to it.
        private void HuntableGuns()
        {
            _guns.Clear();
            _gunRoadPoints.Clear();
            _gunDamage.Clear();
            StructureRegistry structures = Field.Context.Structures;
            for (int i = 0; i < structures.Count; i++)
            {
                if (structures[i] is Tower tower && tower.CanBeSold && StillStanding(tower))
                {
                    _guns.Add(tower);
                    _gunRoadPoints.Add(_landings.Road.Project(tower.Position, out _));
                    _gunDamage.Add(_brain.Tally.Of(tower));
                }
            }
        }

        private static BossRiseKind KindOf(BurrowPlan plan) => plan.PastGates ? BossRiseKind.PastGates : BossRiseKind.Burrow;

        // Where its return to the road comes up, on a level with known spots.
        private bool TryReturn(out BurrowLanding landing)
        {
            landing = default;
            return _landings != null && _landings.TryReturn(Boss.Burrow.ReturnToRoadShare, out landing);
        }

        private IEnumerator BurrowToSpot(BurrowLanding landing, float telegraphSeconds, BossRiseKind kind)
        {
            if (!PlanToSpot(landing, Position, out Vector3 heading, out BurrowRise rise))
            {
                // Nowhere to go under without crossing a structure: it roars and keeps walking.
                yield return _brain.Roar();
                yield return _brain.BackToRoad();
                yield break;
            }

            yield return BurrowTo(landing, heading, rise, telegraphSeconds, true, kind);
        }

        private bool HasSpots => _spots != null && _spots.Count > 0;

        // Whether a line leads to a plan's spot from where it would climb down off its gate. The line found is kept with
        // the burrow: what is built during the climb down no longer stops it (under the ground a footprint is no wall, and
        // the trip still goes round it).
        private bool HasLineFrom(Vector3 land, BurrowPlan plan)
        {
            Field.Refresh();
            MarkScarred();
            if (PlanToSpot(_landings.All[plan.Spot], land, out _keptHeading, out _keptRise))
            {
                return true;
            }

            _nextLineSearch = Time.time + LineRetrySeconds;
            return false;
        }

        // The burrow it left a standing gate for, along the line found before it left.
        private IEnumerator KeptBurrow(BurrowPlan plan)
        {
            _brain.State = "Burrow";
            _brain.Record.Burrows++;
            Enemy.SetDirected(true);
            Field.Refresh();
            yield return BurrowTo(_landings.All[plan.Spot], _keptHeading, _keptRise, plan.TelegraphSeconds, true, KindOf(plan));
        }

        // Its way up at a known spot, and the dive and the crack that lead there from where it dives; false when no line
        // reaches it.
        private bool PlanToSpot(BurrowLanding landing, Vector3 from, out Vector3 heading, out BurrowRise rise)
        {
            BossClip down = BossClip.Of(View, ModelClipRole.BurrowDown, Boss.MechanicClipRate);
            BossClip up = BossClip.Of(View, ModelClipRole.SurfaceThrow, Boss.MechanicClipRate);
            rise = BurrowRise.At(landing, _landings.Road, up.Anchor, up.Forward);
            return PlanBurrow(from, null, rise.Start, rise, down, up, false, out heading, out _, out _, out _);
        }

        // S5 M7b: to a known spot, along the line just planned. It comes up out of the spot's rock and goes to the spot's
        // landing, its own position with it all the way, so what aims at it, what it throws and what is drawn all have it
        // in one place. The return to the road (not a signature burrow) comes up the same way, but it throws no gun, runs
        // at its own speed and no mine ends it early, as before it came up at a rock.
        private IEnumerator BurrowTo(BurrowLanding landing, Vector3 heading, BurrowRise rise, float telegraphSeconds, bool signature, BossRiseKind kind)
        {
            SurfaceAnnounced?.Invoke(landing.SpotPoint, telegraphSeconds);
            BossClip down = BossClip.Of(View, ModelClipRole.BurrowDown, Boss.MechanicClipRate);
            BossClip up = BossClip.Of(View, ModelClipRole.SurfaceThrow, Boss.MechanicClipRate);
            float dived = Enemy.PathProgress;
            Enemy.SetReturnsTo(landing.Stand);
            // S5 decisions (2026-11-28): it keeps its tower throw on a known spot, for the gun nearest to where it is as
            // it throws.
            Tower target = signature ? NearestGun(rise.CarriedTo(up.TravelAt(up.Moment)), Boss.Burrow.SpotThrowReach * Field.Grid.CellSize) : null;
            yield return DiveAndTravel(down, heading, rise.Start, target, signature, signature ? 1f : Boss.Burrow.ReturnSpeedFactor);
            if (_struck && signature)
            {
                // A mine under it ends the trip where it is, and the same rule says where it stands.
                rise = RiseWhereStruck(_landings, dived, landing.Progress, up);
                yield return RiseOntoRoad(rise, up, null, rise.Hole, true, new BossRise(BossRiseKind.CutShort, up.Role, rise.Hole));
            }
            else
            {
                Vector3? spot = landing.Rock.HasValue ? landing.SpotPoint : (Vector3?)null;
                yield return RiseOntoRoad(rise, up, target, landing.SpotPoint, signature, new BossRise(kind, up.Role, rise.Hole, spot));
            }
        }

        // From where the trip ended to its road, round every structure between.
        private BurrowRise RiseWhereStruck(BurrowLandings landings, float from, float to, BossClip up)
        {
            Vector3 stand = landings.StandNear(Position, from, to, out Vector3 heading);
            Enemy.SetReturnsTo(stand);
            var way = new List<Vector3> { BossGeometry.Flat3(Position), stand };
            Field.Refresh();
            BossRoutes.KeepOffFootprints(Field, way);
            return BurrowRise.Along(way, heading, up.Anchor, up.Forward);
        }

        // Down into the ground and along the planned crack to where it comes up (or to where a mine stops it).
        // Round B9 (ruling 193): a burrow plays live; only the entrance is a held scene. A lane switch names the place it
        // will break out (warnAt), which is marked a short moment before.
        private IEnumerator DiveAndTravel(BossClip down, Vector3 heading, Vector3 pivot, Tower target, bool signature, float speedFactor, Vector3? warnAt = null)
        {
            // An old crack the new line still meets cools away during the dive, before the new one opens there.
            FadeCrossed(_crack);
            Enemy.Place(Position, heading);
            View.PlayScripted(ModelClipRole.BurrowDown, down.Rate, true);
            yield return _brain.Wait(down.Moment);
            Vector3 hole0 = Position + heading * down.Anchor;
            _brain.Impact(hole0, BreakoutBurstRadius, Earth);
            Enemy.SetConcealed(true, 0f);
            if (signature)
            {
                // S5 P2: the hero's line reads this, so it only counts a burrow that really took it under.
                _brain.Record.WentUnder++;
            }

            yield return _brain.Wait(down.Seconds - down.Moment);
            Enemy.Place(Position + heading * down.Forward, heading);
            // The hole opens the line; when the planned start lies behind it the strip would double back, so the hole
            // takes the start's place instead.
            bool replaced = Vector3.Dot(BossGeometry.Flat(_crack[0] - hole0), heading) < MinStartLead;
            if (replaced)
            {
                _crack[0] = hole0;
            }
            else
            {
                _crack.Insert(0, hole0);
            }

            CrackPath.RemoveBacktracks(_crack, MinStartLead);
            FadeCrossed(_crack);
            _route.Clear();
            _route.Add(Position);
            for (int i = 1; i < _crack.Count - 1; i++)
            {
                // The first point at or behind where it now stands under the ground is already passed.
                if (i == 1 && Vector3.Dot(BossGeometry.Flat(_crack[1] - Position), heading) <= MinStartLead)
                {
                    continue;
                }

                _route.Add(_crack[i]);
            }

            // The crack is routed round every footprint up to its hole, but the pivot lies a little short of the hole
            // along the surfacing line: a straight cut from the last crack bend to the pivot can pass under the target
            // tower itself. Then it runs on to the hole first (the surfacing line from there back to the pivot is clear).
            if (!BossRoutes.ClearOfFootprints(Field, _route[_route.Count - 1], pivot))
            {
                _route.Add(_crack[_crack.Count - 1]);
            }

            _route.Add(pivot);
            // The crack is shaped for the eye (corners rounded, back-tracks dropped), so a leg of it can still clip the
            // corner of a footprint; the body travels a route that never does (round 20: "Burrowed: on PulseRifle").
            BossRoutes.KeepOffFootprints(Field, _route);
            yield return TravelUnder(_crack, _route, target, signature, speedFactor, warnAt);
        }

        // S5 M7b: up out of its hole, carried along by its clip, and the rest of the way on foot. It can be aimed at from
        // the moment the ground breaks, and everything in the game has it where its body is.
        // At its entrance (roars) it roars where its clip leaves it, still inside the scene, which ends with the roar.
        private IEnumerator RiseOntoRoad(BurrowRise rise, BossClip up, Tower target, Vector3 surfacedAt, bool signature, BossRise told, bool roars = false)
        {
            _brain.State = "Surfacing";
            _riseAge = 0f;
            _leftScene = false;
            _sceneTail = roars ? _brain.RoarSeconds : 0f;
            View.PlayScripted(ModelClipRole.SurfaceThrow, up.Rate, true, true);
            _brain.TellRising(told);
            yield return Carried(rise, up, up.Cue);
            _brain.Impact(rise.Hole, BreakoutBurstRadius, Earth);
            Surfaced?.Invoke(surfacedAt);
            Enemy.SetConcealed(false);
            Field.Context.BossRumble = 0f;
            yield return Carried(rise, up, up.Moment - up.Cue);
            _brain.Ring.Hide();
            View.LoopUnder(ModelClipRole.Idle);
            Throw(target, rise.Facing);
            yield return Carried(rise, up, up.Seconds - up.Moment);
            Enemy.Place(_brain.OnGround(rise.CarriedTo(up.Forward)), rise.Facing);
            View.ReleaseScript();
            if (roars && Alive)
            {
                yield return _brain.Roar(LeaveSceneBefore);
            }

            _sceneTail = 0f;
            _brain.EndScene();
            // Its entrance is over: from here a raid's seconds count.
            _entered |= roars;
            _laneClock?.Landed();
            bool stunned = _struck;
            _struck = false;
            if (Alive)
            {
                yield return Exposed(stunned, rise, signature);
            }

            yield return _brain.BackToRoad();
        }

        // The next seconds of its clip, its place on each frame where the clip has its body. The place is set before the
        // clock runs on: the pose starts a frame after the clip was asked for.
        private IEnumerator Carried(BurrowRise rise, BossClip up, float seconds)
        {
            float waited = 0f;
            while (waited < seconds && Alive)
            {
                Enemy.Place(_brain.OnGround(rise.CarriedTo(up.TravelAt(_riseAge))), rise.Facing);
                LeaveSceneBefore(up.Seconds - _riseAge + _sceneTail);
                float dt = _brain.Dt;
                waited += dt;
                _riseAge += dt;
                yield return null;
            }
        }

        // S5 P2 (PLAN q4): the scene's camera starts home one glide before it lands, over the tail of its clip.
        private void LeaveSceneBefore(float landsIn)
        {
            if (!_leftScene && landsIn <= FocusDirector.GlideSeconds)
            {
                _leftScene = true;
                _brain.LeaveScene();
            }
        }

        // S5 M6: it stands exposed, in its weak-point take, for as long as the window is open (a mine's stun has
        // lengthened it by then), and only then walks on. The first part of the window it walks from where its clip left
        // it to where it stands, turning onto its road. When that is too far for those seconds (a mine stopped it away from
        // its road) it walks the whole way first, so its window only opens on its road.
        private IEnumerator Exposed(bool stunned, BurrowRise rise, bool signature)
        {
            BurrowPower power = Boss.Burrow;
            float seconds = Mathf.Max(power.OntoRoadSeconds, (rise.Length - rise.Carried) / power.OntoRoadSpeed);
            float before = seconds > power.OntoRoadSeconds ? seconds : 0f;
            float age = 0f;
            View.LoopScripted(ModelClipRole.Move, OntoRoadClipRate);
            while (age < before && Alive)
            {
                yield return null;
                age += Time.deltaTime;
                WalkOntoRoad(rise, age / seconds);
            }

            if (!Alive)
            {
                yield break;
            }

            _windows.Opened(signature);
            _window.Open(Boss.Burrow.ExposedSeconds, Enemy.Health.Max + Enemy.Health.ArmorMax, Boss.Burrow.WindowBreakShare);
            if (stunned)
            {
                _window.Extend(Boss.Burrow.StunSeconds);
            }

            _brain.State = "Exposed";
            while (age < seconds && Alive)
            {
                yield return null;
                age += Time.deltaTime;
                WalkOntoRoad(rise, age / seconds);
            }

            if (View.HasClip(ModelClipRole.ExposedLoop))
            {
                View.LoopScripted(ModelClipRole.ExposedLoop);
            }

            while (_window.IsOpen && Alive)
            {
                yield return null;
            }

            View.ReleaseScript();
        }

        private void WalkOntoRoad(BurrowRise rise, float share)
        {
            if (Alive)
            {
                Vector3 at = rise.WalkedTo(Mathf.SmoothStep(0f, 1f, share), out Vector3 heading);
                Enemy.Place(_brain.OnGround(at), heading);
            }
        }

        // A point on the main road, a share of the way from its start.
        private Vector3 RoadPoint(float share)
        {
            Vector2Int[] road = Field.Level.MainRoad;
            int index = Mathf.Clamp(Mathf.RoundToInt(share * (road.Length - 1)), 0, road.Length - 1);
            return Field.Level.Road.CentreOf(road[index]);
        }

        private bool StillStanding(Tower tower) => tower != null && tower.IsAlive && !tower.IsUpset && Field.Context.Structures.Contains(tower);

        // Which way it dives, where it travels to and where it comes up: beside the target when it can, else down the road
        // (never for a hunt: besideOnly, S5 P2, as the road ahead may lie behind a gate).
        private bool PlanBurrow(Vector3 position, Tower target, Vector3? destination, BurrowRise rise, BossClip down, BossClip up, bool besideOnly, out Vector3 heading, out Vector3 pivot, out Vector3 forward, out bool throws)
        {
            heading = pivot = forward = Vector3.zero;
            throws = false;
            Vector3 aim = target != null ? BossGeometry.Flat(target.Position - position) : destination.HasValue ? BossGeometry.Flat(destination.Value - position) : Enemy.Heading;
            // Of the ways it can dive without its body crossing a structure, it takes the one whose crack line runs the
            // shortest to where it comes up: a short, direct line reads as "it is coming for that tower".
            float best = float.PositiveInfinity;
            var bestCrack = new List<Vector3>();
            foreach (float turn in Turns)
            {
                Vector3 dir = Quaternion.Euler(0f, turn, 0f) * aim;
                Vector3 start = position + dir * down.Forward;
                bool inside = Field.Grid.Contains(Field.Grid.WorldToCell(start)) || destination.HasValue;
                if (!inside || !BossRoutes.ClearOfFootprints(Field, position, start)
                    || !PlanCrack(target, destination, rise, start, up, besideOnly, out Vector3 end, out Vector3 endForward, out bool hit))
                {
                    continue;
                }

                float length = BossGeometry.PathLength(_crack) + down.Forward;
                if (length < best)
                {
                    best = length;
                    heading = dir;
                    pivot = end;
                    forward = endForward;
                    throws = hit;
                    bestCrack.Clear();
                    bestCrack.AddRange(_crack);
                }
            }

            _crack.Clear();
            _crack.AddRange(bestCrack);
            return !float.IsPositiveInfinity(best);
        }

        // The crack from where it travels under the ground to where it comes up: beside the target when there is room for
        // its whole body clear of the other towers, else on the road (ahead of it, or by its destination).
        private bool PlanCrack(Tower target, Vector3? destination, BurrowRise rise, Vector3 start, BossClip up, bool besideOnly, out Vector3 pivot, out Vector3 forward, out bool throws)
        {
            if (rise != null)
            {
                // S5 M7b: to a known spot the way out is fixed, whatever stands on the field; only the line there is planned.
                throws = false;
                pivot = rise.Start;
                forward = rise.Facing;
                return BossRoutes.CrackBeyondField(Field, start, rise.Hole, Boss.Burrow.QuicksandFactor, _crack, _scarred);
            }

            Vector3 position = Position;
            pivot = forward = Vector3.zero;
            throws = false;
            float holeAhead = up.Anchor;
            float halfWidth = _brain.BodyHalfWidth;
            if (target != null && BossRoutes.SurfaceBeside(Field, target, start, holeAhead, up.Forward, halfWidth, out Vector3 hole, out pivot, out forward)
                && BossRoutes.Crack(Field, start, hole, Boss.Burrow.QuicksandFactor, _crack, _scarred))
            {
                throws = true;
                return true;
            }

            if (besideOnly)
            {
                return false;
            }

            Vector3 from = destination ?? start;
            Vector3 along = Field.Level.Road.DirectionAt(Field.Grid.WorldToCell(destination ?? position));
            along = along.sqrMagnitude > 0.01f ? along : Enemy.Heading;
            float ahead = (destination.HasValue ? DestinationSearchCells : RoadSurfaceAhead) * Field.Grid.CellSize;
            if (BossRoutes.SurfaceOnRoad(Field, from, along, ahead, up.Forward, out pivot))
            {
                forward = along;
                Vector3 roadHole = pivot + along * holeAhead;
                return BossRoutes.Crack(Field, start, roadHole, Boss.Burrow.QuicksandFactor, _crack, _scarred);
            }

            // S5 M6c: a destination on a turn of the road has the leg into the turn as its direction, so every cell
            // searched ahead of it lies off the road (Drillhead Prime: the return point is the first corner, the dive
            // from the rig failed and the boss walked from the rig to the road's end, by the base). Then the leg that
            // leaves the turn is searched.
            if (destination.HasValue && RoadLeg.LeavingNearest(RoadCentres(), from, out Vector3 turn, out along, out float leg)
                && BossRoutes.SurfaceOnRoad(Field, turn, along, Mathf.Min(ahead, leg), up.Forward, out pivot))
            {
                forward = along;
                return BossRoutes.Crack(Field, start, pivot + along * holeAhead, Boss.Burrow.QuicksandFactor, _crack, _scarred);
            }

            return false;
        }

        // S5 M6c: the dive from the rig to the road's start must never fail. Walking on from the rig, it met the road at
        // its end, by the base, with all its health (Drillhead Prime Psycho, 106 guns: no clear line to dive along). When
        // no line clear of the guns is found it goes straight under them: under the ground a footprint is no wall.
        private bool PlanStraightReturn(Vector3 destination, BossClip down, BossClip up, out Vector3 heading, out Vector3 pivot, out Vector3 forward)
        {
            heading = pivot = Vector3.zero;
            forward = Field.Level.Road.DirectionAt(Field.Grid.WorldToCell(destination));
            float ahead = DestinationSearchCells * Field.Grid.CellSize;
            if (!BossRoutes.SurfaceOnRoad(Field, destination, forward, ahead, up.Forward, out pivot)
                && !(RoadLeg.LeavingNearest(RoadCentres(), destination, out Vector3 turn, out forward, out float leg)
                    && (BossRoutes.SurfaceOnRoad(Field, turn, forward, Mathf.Min(ahead, leg), up.Forward, out pivot)
                        || BossRoutes.SurfaceOnRoad(Field, turn, forward, leg, up.Forward, out pivot))))
            {
                return false;
            }

            heading = BossGeometry.Flat(pivot - Position);
            _crack.Clear();
            _crack.Add(Position + heading * down.Forward);
            _crack.Add(pivot + forward * up.Anchor);
            return true;
        }

        // The standing gun (never a gate or a base turret) nearest a point, within a reach.
        private Tower NearestGun(Vector3 spot, float reach)
        {
            _guns.Clear();
            _gunPositions.Clear();
            StructureRegistry structures = Field.Context.Structures;
            for (int i = 0; i < structures.Count; i++)
            {
                if (structures[i] is Tower tower && tower.CanBeSold && StillStanding(tower))
                {
                    _guns.Add(tower);
                    _gunPositions.Add(tower.Position);
                }
            }

            int nearest = BurrowTarget.NearestWithin(_gunPositions, spot, reach);
            return nearest >= 0 ? _guns[nearest] : null;
        }

        // The centre line of its road through the road's waypoints.
        private Vector3[] RoadCentres()
        {
            Vector2Int[] cells = Field.Level.MainRoad;
            var centres = new Vector3[cells.Length];
            for (int i = 0; i < cells.Length; i++)
            {
                centres[i] = Field.Level.Road.CentreOf(cells[i]);
            }

            return centres;
        }

        // Under the ground along the route, the crack opening ahead of it; the target is ringed for the last seconds; an
        // enraged boss sends creatures up out of the crack. A mine going off on it ends the trip where it is.
        private IEnumerator TravelUnder(List<Vector3> crack, List<Vector3> route, Tower target, bool signature, float speedFactor = 1f, Vector3? warnAt = null)
        {
            _brain.State = signature ? "Burrowed" : "Arriving";
            Enemy.SetConcealed(true, 0f);
            View.LoopScripted(ModelClipRole.BurrowTravel);
            _struck = false;
            CrackLineView line = CrackLineView.Create(Field.Effects, Field.Draped(crack), CrackStyle.Burrow, IsFootprint);
            line.Clock = SceneDt;
            _lines.Add(line);
            _linePaths.Add(new List<Vector3>(crack));
            BurrowPower power = Boss.Burrow;
            float length = BossGeometry.PathLength(route);
            bool held = _brain.InScene;
            float speed = power.TravelSpeed * speedFactor * (_enraged ? power.EnragedSpeed : 1f) * (held ? SceneTravelSpeedUp : 1f);
            // The warning must have its full time: a short trip goes slower rather than surprising the player.
            float warnSeconds = warnAt.HasValue ? power.Lanes.WarnSeconds : power.TelegraphSeconds;
            float minimum = warnSeconds + MinTravelMargin;
            if ((target != null || warnAt.HasValue) && !held && length / speed < minimum)
            {
                speed = length / minimum;
            }

            float travelled = 0f;
            float total = length / Mathf.Max(0.01f, speed);
            int minions = signature && _enraged ? power.MinionsPerCrack : 0;
            int sent = 0;
            bool ringed = false;
            while (travelled < length && Alive)
            {
                if (_struck && signature)
                {
                    break;
                }

                float dt = _brain.Dt;
                Vector3 at = BossGeometry.PointAlong(route, travelled, out Vector3 dir);
                float factor = Field.Climb.KindAt(at) == SurfaceKind.Quicksand ? power.QuicksandFactor : 1f;
                travelled = Mathf.Min(length, travelled + speed * factor * dt);
                at = BossGeometry.PointAlong(route, travelled, out dir);
                Enemy.Place(_brain.OnGround(at), dir);
                line.OpenTo(Mathf.Min(line.Length, travelled + RevealLead + (line.Length - length)));
                float remaining = (length - travelled) / Mathf.Max(0.01f, speed);
                Field.Context.BossRumble = Mathf.Clamp01(RumbleRise * (1f - remaining / Mathf.Max(0.01f, total)) + 0.25f);
                if (!ringed && remaining <= warnSeconds && (target != null || warnAt.HasValue))
                {
                    ringed = true;
                    // A lane switch marks the ground it breaks; a hunt on its own road still rings the gun.
                    _brain.Ring.Show(warnAt.HasValue ? _brain.OnGround(warnAt.Value) : target.Position, remaining);
                    if (warnAt.HasValue)
                    {
                        SurfaceWarned?.Invoke(warnAt.Value, remaining);
                    }
                }

                if (sent < minions && travelled >= length * (sent + 1f) / (minions + 1f))
                {
                    Field.Spawner?.SpawnFromCrack(power.CrackMinion, BossRoutes.BesideCrack(at, dir, sent % 2 == 0 ? 1 : -1), Field.Spawner.CallLimits(Enemy), Enemy);
                    sent++;
                }

                yield return null;
            }

            line.OpenTo(line.Length);
            line.Fade();
        }

        private bool IsFootprint(Vector3 at) => Field.Climb.IsFootprint(Field.Grid.WorldToCell(at));

        // The ground under every crack still on the field (the faded ones dropped), for the next line to keep off.
        private void MarkScarred()
        {
            for (int i = _lines.Count - 1; i >= 0; i--)
            {
                if (_lines[i] == null)
                {
                    _lines.RemoveAt(i);
                    _linePaths.RemoveAt(i);
                }
            }

            _scarred.Clear();
            foreach (List<Vector3> path in _linePaths)
            {
                CrackPath.Cover(path, CrackStyle.Burrow.MarkWidth * 0.5f + CrackClearanceMargin, Field.Grid.CellSize, Field.Grid.WorldToCell, _scarred);
            }
        }

        // Where the new line still meets an old crack (it could not keep off it), the old one cools away first.
        private void FadeCrossed(List<Vector3> crack)
        {
            float clearance = CrackStyle.Burrow.MarkWidth + CrackClearanceMargin;
            for (int i = 0; i < _lines.Count; i++)
            {
                if (_lines[i] != null && CrackPath.Distance(_linePaths[i], crack) < clearance)
                {
                    _lines[i].Fade(CrossedFadeSeconds);
                }
            }
        }

        // Up out of the ground: the burst of earth, and at the throw moment the tower beside it (or the rig) is flung.
        private IEnumerator Breakout(Vector3 pivot, Vector3 forward, Tower target, bool rig, BossRiseKind kind)
        {
            _brain.State = "Surfacing";
            BossClip up = BossClip.Of(View, ModelClipRole.SurfaceThrow, Boss.MechanicClipRate);
            Enemy.Place(_brain.OnGround(pivot), forward);
            View.PlayScripted(ModelClipRole.SurfaceThrow, up.Rate, true);
            Vector3 hole = pivot + forward * up.Anchor;
            _brain.TellRising(new BossRise(kind, up.Role, hole));
            yield return _brain.Wait(up.Cue);
            _brain.Impact(hole, BreakoutBurstRadius, Earth, !rig);
            if (rig)
            {
                WreckRig(hole);
            }
            else
            {
                Surfaced?.Invoke(hole);
            }

            Enemy.SetConcealed(false);
            Field.Context.BossRumble = 0f;
            yield return _brain.Wait(up.Moment - up.Cue);
            _brain.Ring.Hide();
            View.LoopUnder(ModelClipRole.Idle);
            Throw(target, forward);
            yield return rig ? _brain.Wait(up.Seconds - up.Moment) : Landing(up.Seconds - up.Moment);
            Vector3 left = Position;
            Enemy.Place(_brain.OnGround(pivot + forward * up.Forward), forward);
            View.HandOverTravel(Position - left);
            View.ReleaseScript();
            if (!rig)
            {
                _brain.EndScene();
            }

            if (_struck)
            {
                yield return Stunned();
            }
            else if (rig)
            {
                yield return _brain.Roar();
            }

            _struck = false;
            if (!rig)
            {
                yield return _brain.BackToRoad();
            }
        }

        // The last seconds of a clip that ends with it standing on the ground, the scene told to start home in time.
        private IEnumerator Landing(float seconds)
        {
            _leftScene = false;
            float waited = 0f;
            while (waited < seconds && Alive)
            {
                LeaveSceneBefore(seconds - waited);
                waited += _brain.Dt;
                yield return null;
            }
        }

        // Its clock, for the views it lays on the field (a crack, the rig): the scene's while one shows it.
        private float SceneDt() => _brain.Dt;

        // It flings a gun to its right.
        private void Throw(Tower target, Vector3 forward)
        {
            if (target == null || !StillStanding(target))
            {
                return;
            }

            target.Toss(Vector3.Cross(Vector3.up, forward), Boss.Burrow.ThrowHealthShare, Boss.Burrow.ThrowSilenceSeconds);
            _brain.Record.Thrown.Add(target);
            _brain.Impact(target.Position, ThrowBurstRadius, Earth);
            Field.Context.BossImpact.Raise(Boss.ImpactKick);
        }

        // It bursts up under the derrick: one kick, and in the dust, sparks and debris the derrick becomes its wreck (the
        // view swaps the model under the cloud; it never tips the intact rig over).
        private void WreckRig(Vector3 hole)
        {
            Vector3 rig = Field.RigPosition;
            ProjectilePool projectiles = Field.Context.Projectiles;
            projectiles.PlayBurst(new Vector3(rig.x, 0f, rig.z), RigDustRadius, projectiles.Vfx.Death, RigDust);
            projectiles.PlayBurst(rig + Vector3.up * RigSparkHeight, RigSparkRadius, projectiles.Vfx.Mine, RigSparks);
            projectiles.PlayBurst(Vector3.Lerp(hole, rig, RigDebrisShare), BreakoutBurstRadius, projectiles.Vfx.Default, Earth);
            Field.Context.BossImpact.Raise(Boss.ImpactKick);
            if (Field.Rig == null)
            {
                return;
            }

            Field.Rig.Clock = SceneDt;
            Field.Rig.Smash(hole);
            if (Field.Rig.CollapseMoment > 0f)
            {
                _brain.StartCoroutine(RigCollapse(Field.Rig.CollapseMoment));
            }
        }

        // The derrick's top hits the ground in its collapse clip: sparks off the steel and a second, lower dust cloud (no
        // second kick: the one at the break-out is the impact).
        private IEnumerator RigCollapse(float moment)
        {
            float waited = 0f;
            while (waited < moment)
            {
                waited += _brain.Dt;
                yield return null;
            }

            Vector3 rig = Field.RigPosition;
            ProjectilePool projectiles = Field.Context.Projectiles;
            projectiles.PlayBurst(new Vector3(rig.x, 0f, rig.z), RigDustRadius * RigSecondDustShare, projectiles.Vfx.Death, RigDust);
            projectiles.PlayBurst(rig + Vector3.up * (RigSparkHeight * RigSecondDustShare), RigSparkRadius, projectiles.Vfx.Mine, RigSparks);
        }

        // A mine went off on it while it burrowed: it stands dazed, in full view and in full reach of every tower.
        private IEnumerator Stunned()
        {
            _brain.State = "Stunned";
            View.LoopScripted(ModelClipRole.Idle, StunIdleRate);
            float stunned = 0f;
            while (stunned < Boss.Burrow.StunSeconds && Alive)
            {
                stunned += Time.deltaTime;
                View.Tilt = Quaternion.AngleAxis(Mathf.Sin(stunned * StunWobbleSpeed) * StunWobbleDegrees, Enemy.Heading);
                yield return null;
            }

            View.Tilt = Quaternion.identity;
            View.ReleaseScript();
        }

        // Below its last threshold it rages: faster, and its crack lines send creatures up.
        private void CheckRage()
        {
            if (_enraged || !_burrows.Done || Enemy.Health.BarFraction > _burrows.Last)
            {
                return;
            }

            _enraged = true;
            Enemy.SetPace(Boss.Burrow.EnragedSpeed);
        }
    }
}
