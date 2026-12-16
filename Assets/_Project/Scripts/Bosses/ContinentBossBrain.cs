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
    /// The body every continent boss shares (Docs/BOSSES.md): its entrance out of a pool, walking back to the road round
    /// towers, climbing rocks, gates and the base (a gate sags, takes its weight and lets the walkers follow over it),
    /// breaking fragile decoration, and diving into pools within the rules. Its one signature mechanic is a separate
    /// <see cref="IBossSignature"/> chosen from its data; the brain asks it each step on the road whether it wants to act.
    /// While it acts the creature is directed and its own walk waits; between acts it walks the road as any creature.
    /// Logic only: it moves the creature and tells the views what to show.
    /// </summary>
    [RequireComponent(typeof(Enemy))]
    public sealed class ContinentBossBrain : MonoBehaviour
    {
        private const float BreakEverySeconds = 0.2f;
        // The wake sheet across: about 1.2 times the body (README round 29), the body twice its half width.
        private float WakeSize => _boss.BodyHalfWidth * 2.4f;
        // Decor is smashed where this share of the body's half width reaches it (the legs and belly, not the claws' tips).
        // Its body is longer than wide: three circles of its half width, this share of it apart along its heading.
        private const float BodyStep = 0.8f;
        // The share of the road a swim may set it back.
        private const float DiveSetBack = 0.02f;
        private const float MinShatterRadius = 0.4f;
        private const float ShatterPerReach = 1.2f;
        private const float DiveCheckSeconds = 0.4f;
        private const float RoarRate = 1.2f;
        // The body eases onto a new ground height over about this many seconds (a rise, a boulder): never a snap.
        private const float HeightSmoothing = 0.18f;
        private const float MaxSlopeTilt = 0.6f;
        private const float BreakoutBurstRadius = 1.8f;
        private const int MaxReplans = 4;
        // A gate or the base lies ahead when it is within this cosine of the way it walks.
        private const float AheadDot = 0.5f;
        // Its state on the short walk off the road round a gate it stands beside (PastOrOver): not on its road yet.
        private const string RoundGate = "Walking";
        // A leap (LeapTo): at least this long, this many times its stride, an arc this share of its length and no higher.
        private const float MinLeapSeconds = 0.45f;
        private const float LeapSpeedUp = 4f;
        private const float LeapHeightShare = 0.35f;
        private const float MaxLeapHeight = 1.4f;
        private const float LeapDustShare = 0.6f;
        // Cells between two samples of its road when it looks for the way on past a gate.
        private const float PastGateStep = 0.25f;

        // Gate crossings (README round 33): a gate it lies on keeps at least this burden so the walkers keep their bridge; a
        // blow on a gate raises dust this wide and kicks the camera at this share of its impact kick.
        private const float StandingBurden = 0.05f;
        private const float GateDustRadius = 1.1f;
        // Round FB1: a blow also throws sparks and chips off the gate's top (VfxLibrary.GateBlow), this high over its foot.
        private const float GateTopHeight = 1.2f;
        private const float GateSparkRadius = 0.6f;
        private const float GateBlowKick = 0.45f;
        private const float MinClipSeconds = 0.1f;
        private const float MaxFootprintReach = 4f;
        private const string Battering = "Battering";
        private const string Climbing = "Climbing";
        private static readonly Color GateDust = new Color(0.62f, 0.6f, 0.56f);
        private static readonly Color GateSparks = new Color(1f, 0.74f, 0.32f);

        // Where it comes out of a pool: the bank nearest the road weighs this much more than the far side of the pool.
        private const float RoadPull = 4f;
        private const float RefreshSeconds = 0.5f;

        // A trip from one pool to another swims at most this many times its own speed, so it never flashes across the map.
        private const float ShortcutSpeedUp = 2f;

        // Before it rises out of its pool the surface churns this long: the warning.
        private const float StirSeconds = 1.6f;

        // A bank where its body would come up over a tower loses this much against one where it would not.
        private const float BodyOverlapCost = 40f;
        private const int EdgeCells = 2;
        private static readonly Vector2Int NoCell = new Vector2Int(-1, -1);

        private static readonly Color CrystalShards = new Color(1f, 0.55f, 0.9f);
        private static readonly Color FloraShreds = new Color(0.55f, 0.85f, 0.3f);
        private static readonly Color StoneDust = new Color(0.6f, 0.58f, 0.62f);
        private static readonly Color SandSplash = new Color(0.85f, 0.72f, 0.45f);
        private static readonly Color WaterSplash = new Color(0.55f, 0.85f, 1f);
        private static readonly Color LavaSplash = new Color(1f, 0.45f, 0.12f);
        private static readonly Color IceSplash = new Color(0.85f, 0.95f, 1f);
        private static readonly Color Bubbles = new Color(0.85f, 0.9f, 1f, 0.7f);

        private readonly List<Vector3> _route = new List<Vector3>(64);
        // The road it last joined, from where it joined it (round C2-F9b: the way on past a gate it rejoined beside).
        private Vector3[] _joined = System.Array.Empty<Vector3>();
        private readonly DamageTally<Tower> _tally = new DamageTally<Tower>();
        private readonly BossRecord _record = new BossRecord();
        private BossField _field;
        private Enemy _enemy;
        private EnemyView _view;
        private BossDefinition _boss;
        private IBossSignature _signature;
        private BossSignature _signatureKind = (BossSignature)(-1);
        private PoolDiveRules _dives;
        private TargetRingView _ring;
        private WakeView _wake;
        private float _sinceBreak;
        private float _sinceDiveCheck;
        private bool _rocksClosed;
        private Coroutine _life;
        // Round FIX1: false from its rise out of a pool until it has joined a road (JoinRoad), so the brain can tell an
        // act after the rise that left it off the road.
        private bool _onRoad = true;

        /// <summary>What it is doing right now, for probes and tests.</summary>
        public string State { get; internal set; } = "Idle";

        /// <summary>What it did in this fight.</summary>
        public BossRecord Record => _record;

        /// <summary>
        /// True when the player had never met this boss before it came out this time (the Codex's seen flag, read before
        /// the spawn set it): its intro plays the full beat, later meetings only a bark.
        /// </summary>
        public bool FirstMeeting { get; internal set; }

        /// <summary>
        /// True for a boss on its raid (ruling 196): it came up before its fight, takes no lane switch and no support, and
        /// leaves the field alive. Set by whoever sends it, before <see cref="Begin"/>.
        /// </summary>
        public bool IsRaid { get; internal set; }

        /// <summary>Raised when a raiding boss has dived away: whoever runs the raid takes it off the field.</summary>
        public event System.Action<ContinentBossBrain> RaidLeft;

        internal void LeaveRaid() => RaidLeft?.Invoke(this);

        /// <summary>
        /// Round C2-F9: how far the player is towards driving it off its raid (0 to 1, the boss bar's raid meter), or a
        /// negative number when it is not on a raid.
        /// </summary>
        public float RaidProgress => IsRaid && _signature is IRaidingSignature raiding ? raiding.RaidProgress : -1f;

        /// <summary>The share of the bar it came up with that ends its raid on the level's difficulty (its data).</summary>
        internal float RaidShare => _boss.Raid.BarShareOn(_field.Context.Difficulty != null ? _field.Context.Difficulty.name : string.Empty);

        /// <summary>Raised in the frame it starts the clip that brings it up out of the ground, for views only.</summary>
        public event System.Action<ContinentBossBrain, BossRise> Rising;

        internal void TellRising(BossRise rise) => Rising?.Invoke(this, rise);

        // S5 P2: the clock of the scene that holds the game while it acts, or null for the game's own.
        private System.Func<float> _sceneClock;

        /// <summary>
        /// S5 P2: raised when an act begins that a held scene should show whole (its entrance at the rig, a burrow), with
        /// true for the entrance. Whoever shows it gives the brain its clock (<see cref="SetSceneClock"/>).
        /// </summary>
        public event System.Action<ContinentBossBrain, bool> SceneBegun;

        /// <summary>Raised when the scene's camera may start home: it lands in about a glide.</summary>
        public event System.Action<ContinentBossBrain> SceneLeaving;

        /// <summary>Raised in the frame it stands on its road after the act, or when it is gone in the middle of it.</summary>
        public event System.Action<ContinentBossBrain> SceneEnded;

        /// <summary>True while a scene shows what it does and its acts run on the scene's clock.</summary>
        public bool InScene => _sceneClock != null;

        /// <summary>True when its entrance was shown as a held scene (its words then come live, without slow motion).</summary>
        public bool EnteredThroughScene { get; internal set; }

        /// <summary>
        /// The seconds its acts run on this frame: the scene's clock while a scene shows it, else the game's. Every other
        /// boss never asks for a scene and keeps the game's clock.
        /// </summary>
        internal float Dt => _sceneClock != null ? _sceneClock() : Time.deltaTime;

        /// <summary>Gives its acts a scene's clock until the scene ends; null gives back the game's.</summary>
        public void SetSceneClock(System.Func<float> clock) => _sceneClock = clock;

        internal void BeginScene(bool entrance) => SceneBegun?.Invoke(this, entrance);

        internal void LeaveScene()
        {
            if (_sceneClock != null)
            {
                SceneLeaving?.Invoke(this);
            }
        }

        internal void EndScene()
        {
            System.Func<float> was = _sceneClock;
            _sceneClock = null;
            if (was != null)
            {
                SceneEnded?.Invoke(this);
            }
        }

        /// <summary>How many times it has gone under at a threshold.</summary>
        public int Burrows => _record.Burrows;

        /// <summary>How many times it hid in a pool.</summary>
        public int Dives => _record.Dives;

        /// <summary>How many rocks, gates or base roofs it climbed.</summary>
        public int Climbs => _record.Climbs;

        /// <summary>Every tower it has thrown, in order.</summary>
        public IReadOnlyList<Tower> Thrown => _record.Thrown;

        /// <summary>True while it stands on a gate or the base roof (its footprint overlaps the structure by design).</summary>
        public bool OnStructure { get; internal set; }

        /// <summary>True while it is under the ground or a liquid.</summary>
        public bool Hidden => _enemy != null && _enemy.IsConcealed;

        public BossDefinition Boss => _boss;

        /// <summary>Its signature mechanic, for the tests.</summary>
        public IBossSignature Signature => _signature;

        internal BossField Field => _field;
        internal Enemy Enemy => _enemy;
        internal EnemyView View => _view;
        internal DamageTally<Tower> Tally => _tally;
        internal TargetRingView Ring => _ring;
        internal bool Alive => _enemy != null && _enemy.IsAlive;
        internal float Scale => _view != null ? _view.ModelScale : 1f;

        /// <summary>Half the width of its body, legs included, in world units (its data).</summary>
        internal float BodyHalfWidth => _boss.BodyHalfWidth;

        public void Initialize(BossField field)
        {
            _field = field;
            _enemy = GetComponent<Enemy>();
            _view = GetComponent<EnemyView>();
            _ring = TargetRingView.Create(field.Effects);
            _wake = WakeView.Create(field.Effects, new DivePower().WakeGlow, Bubbles);
            _enemy.DamagedBy += OnDamaged;
            _enemy.Deactivated += OnDeactivated;
        }

        /// <summary>Starts the fight afresh for a boss just sent out (pooled bosses come back).</summary>
        public void Begin()
        {
            _boss = _enemy.Definition.Boss;
            if (_signature == null || _signatureKind != _boss.Signature)
            {
                _signature = BossSignatures.For(_boss.Signature, this);
                _signatureKind = _boss.Signature;
            }

            _dives = new PoolDiveRules(_boss.Dive.MaxSeconds);
            _wake.SetGlow(_boss.Dive.WakeGlow);
            _tally.Clear();
            _record.Clear();
            OnStructure = false;
            _onRoad = true;
            GateFactor = 1f;
            BaseFactor = 1f;
            EndScene();
            EnteredThroughScene = false;
            _signature.Begin();
            if (_life != null)
            {
                StopCoroutine(_life);
            }

            _life = StartCoroutine(Life());
        }

        private void OnDestroy()
        {
            if (_enemy != null)
            {
                _enemy.DamagedBy -= OnDamaged;
                _enemy.Deactivated -= OnDeactivated;
            }
        }

        private void OnDamaged(Enemy enemy, object source, float amount)
        {
            if (source is Tower tower)
            {
                _tally.Add(tower, amount);
            }
        }

        private void OnDeactivated(Enemy enemy)
        {
            if (_life != null)
            {
                StopCoroutine(_life);
                _life = null;
            }

            _ring.Hide();
            _wake.Show(false, transform.position);
            _field.Context.BossRumble = 0f;
            _signature?.End();
            EndScene();
            State = "Gone";
        }

        private void Update()
        {
            if (_life != null && Alive)
            {
                _signature.Always(Time.deltaTime);
                ClearTheWay(Dt);
            }
        }

        private IEnumerator Life()
        {
            if (_boss.Arrival == BossArrival.ColonyRig && _field.HasRig)
            {
                IEnumerator entrance = _signature.Entrance();
                if (entrance != null)
                {
                    yield return entrance;
                }
            }
            else if (_boss.Arrival == BossArrival.Pool)
            {
                bool rose = false;
                yield return RiseFromPool(value => rose = value);
                if (rose)
                {
                    // Out of its pool it may set off on its mechanic at once (a hunt); else it makes for the road.
                    yield return _signature.NextAct() ?? BackToRoad();
                }
            }
            else if (_boss.Arrival == BossArrival.Ruins || _boss.Arrival == BossArrival.Rift)
            {
                // Its own way in: the sealed ruin gate, or the ground near the road's start opening and the map coming to it.
                IEnumerator entrance = _signature.Entrance();
                if (entrance != null)
                {
                    yield return entrance;
                }
            }

            while (Alive)
            {
                State = "Road";
                IEnumerator act = _signature.NextAct();
                if (act != null)
                {
                    yield return act;
                    continue;
                }

                // Round FIX1 (C2_20, 2026-12-15): an act that ends off the road without taking it back there (a hunt that
                // found no room to strike, right after the rise out of her pool) left the boss directed with nothing to
                // do, so the road walk never ran again: she stood on the bank for eight minutes. Between acts a boss is on
                // its road, on a structure or under the ground; anything else goes back to the road. So does one that has
                // not joined a road since its rise (an act that let go of it at the bank would send it along the old
                // route of its spawn, straight over the field). Its signature is asked first, so a raid that is over
                // still leaves from where it stands.
                if (!_onRoad || Stranded(_enemy.IsDirected, OnStructure, Hidden))
                {
                    yield return ToRoadFromWhereItStands();
                    continue;
                }

                if (HeldBeside(out Tower beside))
                {
                    yield return PastOrOver(beside);
                    continue;
                }

                IStructure ledge = StructureAhead();
                if (ledge != null)
                {
                    yield return _signature.AtStructure(ledge) ?? ClimbStructure(ledge);
                    continue;
                }

                IStructure rammed = RamTarget();
                if (rammed != null)
                {
                    yield return Ram(rammed);
                    continue;
                }

                if (TryPlanDive(out DivePlan dive))
                {
                    yield return Dive(dive);
                    continue;
                }

                _signature.OnRoad(Time.deltaTime);
                yield return null;
            }
        }

        private IEnumerator ToRoadFromWhereItStands()
        {
            Debug.Log($"[Boss] {_boss.name}: stood off its road with no act ({State}); it goes back to the road.");
            _record.RoadReturns++;
            // Its own walk waits while the brain walks it there (an act may have let go of it already).
            _enemy.SetDirected(true);
            yield return BackToRoad();
        }

        /// <summary>
        /// True for a boss between acts that nothing moves: its own road walk is held (directed) while it neither stands on a
        /// gate or the base nor is hidden under the ground or a liquid. Such a boss would stand still for good.
        /// </summary>
        public static bool Stranded(bool directed, bool onStructure, bool hidden) => directed && !onStructure && !hidden;

        // ---------------------------------------------------------------- shared moments

        /// <summary>How long its roar lasts; zero for a body without the clip.</summary>
        internal float RoarSeconds => BossClip.Of(_view, ModelClipRole.Roar, RoarRate).Seconds;

        /// <param name="left">Told each frame how many seconds of the roar are left (a scene that ends with it).</param>
        internal IEnumerator Roar(System.Action<float> left = null)
        {
            BossClip roar = BossClip.Of(_view, ModelClipRole.Roar, RoarRate);
            if (!roar.Exists)
            {
                yield break;
            }

            State = "Roar";
            _view.PlayScripted(ModelClipRole.Roar, roar.Rate);
            TellRoar();
            float waited = 0f;
            while (waited < roar.Seconds && Alive)
            {
                left?.Invoke(roar.Seconds - waited);
                waited += Dt;
                yield return null;
            }

            _view.ReleaseScript();
        }

        /// <summary>Its Roar clip has just started: told once per roar, for whoever makes it heard (ruling 197).</summary>
        internal void TellRoar() => _field.Context.BossRoared.Raise(new BossRoar(_enemy.Definition, transform.position));

        /// <summary>Plays one of its clips to the end at its mechanic rate.</summary>
        internal IEnumerator PlayClip(ModelClipRole role, float rate)
        {
            BossClip clip = BossClip.Of(_view, role, rate);
            if (!clip.Exists)
            {
                yield break;
            }

            _view.PlayScripted(role, clip.Rate, true);
            yield return WaitInGame(clip.Seconds);
            _view.ReleaseScript();
        }

        internal void Impact(Vector3 at, float radius, Color colour, bool kick = true)
        {
            ProjectilePool projectiles = _field.Context.Projectiles;
            projectiles.PlayBurst(new Vector3(at.x, 0f, at.z), radius, kick ? projectiles.Vfx.Mine : projectiles.Vfx.Death, colour);
        }

        internal IEnumerator Wait(float seconds)
        {
            float waited = 0f;
            while (waited < seconds && Alive)
            {
                waited += Dt;
                yield return null;
            }
        }

        /// <summary>Waits on the game's own clock, also while a scene shows it.</summary>
        internal IEnumerator WaitInGame(float seconds)
        {
            float waited = 0f;
            while (waited < seconds && Alive)
            {
                waited += Time.deltaTime;
                yield return null;
            }
        }

        internal Vector3 OnGround(Vector3 at) => new Vector3(at.x, _field.GroundAt(at), at.z);

        // ---------------------------------------------------------------- walking off the road and climbing

        internal IEnumerator BackToRoad()
        {
            _rocksClosed = false;
            for (int attempt = 0; attempt < MaxReplans && Alive; attempt++)
            {
                _field.Refresh();
                if (!BossRoutes.WalkToRoad(_field, transform.position, _boss.Climb.ClimbsRocks && !_rocksClosed, _route))
                {
                    break;
                }

                _enemy.SetReturnsTo(_route[_route.Count - 1]);
                bool replan = false;
                yield return WalkRoute(_route, value => replan = value);
                if (!replan)
                {
                    break;
                }
            }

            _view.Tilt = Quaternion.identity;
            JoinRoad();
        }

        /// <summary>
        /// Walks off the road to a cell (a spot beside a tower, a bank), round towers, over rocks, replanning when the way
        /// changes; reports whether it got there. <paramref name="clearance"/> keeps its whole body a cell off every tower.
        /// </summary>
        internal IEnumerator WalkTo(Vector2Int goal, bool clearance, System.Func<bool> abort, System.Action<bool> arrived, string state)
        {
            _rocksClosed = false;
            arrived(false);
            for (int attempt = 0; attempt < MaxReplans && Alive; attempt++)
            {
                if (abort != null && abort())
                {
                    yield break;
                }

                _field.Refresh();
                bool rocks = _boss.Climb.ClimbsRocks && !_rocksClosed;
                if (!PlanWalk(goal, rocks, clearance ? ClearanceCells : 0))
                {
                    yield break;
                }

                bool replan = false;
                yield return WalkRoute(_route, value => replan = value, abort, state);
                if (!replan)
                {
                    _view.Tilt = Quaternion.identity;
                    arrived(_field.Grid.WorldToCell(transform.position) == goal);
                    yield break;
                }
            }

            _view.Tilt = Quaternion.identity;
        }

        // Its body clear of the towers if it can, a cell less if that finds no way, at last any way round the footprints.
        private bool PlanWalk(Vector2Int goal, bool rocks, int clearance)
        {
            for (int cells = clearance; cells >= 0; cells--)
            {
                if (BossRoutes.WalkTo(_field, transform.position, goal, rocks, cells, _route))
                {
                    return true;
                }
            }

            return false;
        }

        // Cells kept between its pivot and a tower so its legs pass clear: half its body plus half a tower, in whole cells.
        private int ClearanceCells => Mathf.Max(1, Mathf.CeilToInt(BodyHalfWidth + 0.5f) - 1);

        internal void JoinRoad()
        {
            // Round C2-F9b: the nearest road open on this wave, as the walk back chose (BossRoutes.WalkToRoad).
            Vector3[] road = OffRoadRoute.Build(_field.Level, transform.position, out float progress, _field.Context.Routes);
            road[0] = transform.position;
            _joined = road;
            _enemy.Reroute(road, progress);
            _onRoad = true;
            State = "Road";
        }

        // Walks a planned route at its own pace, following the ground's height with a tilt and breaking fragile decor. A
        // rock straight ahead, as far off as the climb clip's ledge, is climbed; then (or when a tower went up on the way,
        // or a rock it cannot climb is next) the caller plans again from where it stands. It never walks through a rock.
        internal IEnumerator WalkRoute(List<Vector3> route, System.Action<bool> replan, System.Func<bool> abort = null, string state = "Walking")
        {
            State = state;
            replan(false);
            BossClip up = BossClip.Of(_view, ModelClipRole.ClimbUp, _boss.Climb.ClipRate);
            float sinceRefresh = 0f;
            for (int i = 1; i < route.Count && Alive; i++)
            {
                Vector3 target = route[i];
                while (Alive)
                {
                    if (abort != null && abort())
                    {
                        yield break;
                    }

                    Vector3 position = transform.position;
                    Vector3 flat = new Vector3(target.x - position.x, 0f, target.z - position.z);
                    float distance = flat.magnitude;
                    if (distance < 0.02f)
                    {
                        break;
                    }

                    Vector3 dir = flat / distance;
                    if (!_rocksClosed && RockAhead(position, dir, up.Anchor))
                    {
                        bool climbed = false;
                        yield return ClimbOver(dir, value => climbed = value);
                        // Climbed: plan on from the landing. No room to land: plan round the rocks instead.
                        _rocksClosed |= !climbed;
                        replan(true);
                        yield break;
                    }

                    Vector2Int targetCell = _field.Grid.WorldToCell(target);
                    if (_field.Climb.KindAt(targetCell) == SurfaceKind.Rock && distance < _field.Grid.CellSize)
                    {
                        _rocksClosed = true;
                        replan(true);
                        yield break;
                    }

                    // Round C2-F9: a slow holds it off the road too (the Cryo against the Cinder Matriarch's hunt).
                    float step = Mathf.Min(distance, _enemy.DirectedSpeed(Time.deltaTime) * Time.deltaTime);
                    Vector3 next = position + dir * step;
                    BodyGround body = BodyGround.Under(_field, next, dir, BodyHalfWidth);
                    float follow = 1f - Mathf.Exp(-Time.deltaTime / HeightSmoothing);
                    next.y = Mathf.Lerp(position.y, body.Height, follow);
                    _enemy.Place(next, dir);
                    float slope = Mathf.Clamp(body.Slope, -MaxSlopeTilt, MaxSlopeTilt);
                    Quaternion tilt = Quaternion.AngleAxis(-slope * _boss.Climb.MaxTilt, Vector3.Cross(Vector3.up, dir));
                    _view.Tilt = Quaternion.Slerp(_view.Tilt, tilt, follow);
                    yield return null;
                    sinceRefresh += Time.deltaTime;
                    if (sinceRefresh < RefreshSeconds)
                    {
                        continue;
                    }

                    sinceRefresh = 0f;
                    _field.Refresh();
                    if (_field.Climb.IsFootprint(targetCell))
                    {
                        // A tower went up on the way meanwhile.
                        replan(true);
                        yield break;
                    }
                }
            }

            _view.Tilt = Quaternion.identity;
        }

        // A solid rock high enough to climb, its face as far ahead as the climb clip expects, with open ground before it.
        private bool RockAhead(Vector3 position, Vector3 dir, float ledgeAhead)
        {
            if (!_boss.Climb.ClimbsRocks || ledgeAhead <= 0f)
            {
                return false;
            }

            Vector3 at = position + dir * (ledgeAhead + _field.Grid.CellSize * 0.5f);
            Vector2Int cell = _field.Grid.WorldToCell(at);
            return _field.Climb.KindAt(cell) == SurfaceKind.Rock && _field.Climb.HeightAt(cell) >= _boss.Climb.MinLedge
                && BossRoutes.ClearOverGround(_field, position, at);
        }

        // Clambers up the rock in front and down the far side (fixed-pivot clips played faster), if it can land clear.
        private IEnumerator ClimbOver(Vector3 dir, System.Action<bool> done)
        {
            BossClip up = BossClip.Of(_view, ModelClipRole.ClimbUp, _boss.Climb.ClipRate);
            BossClip down = BossClip.Of(_view, ModelClipRole.ClimbDown, _boss.Climb.ClipRate);
            Vector3 start = transform.position;
            Vector3 top = start + dir * up.Forward;
            Vector3 land = top + dir * down.Forward;
            land.y = 0f;
            done(false);
            if (!up.Exists || !down.Exists || !BossRoutes.Clear(_field, land, land) || !BossRoutes.ClearOverGround(_field, start, land)
                || !RockTopHolds(start + dir * up.Anchor, top + dir * down.Anchor))
            {
                yield break;
            }

            string was = State;
            State = Climbing;
            _record.Climbs++;
            _view.Tilt = Quaternion.identity;
            float height = Mathf.Max(_field.Climb.HeightAt(_field.Grid.WorldToCell(top)), up.Up);
            _enemy.Place(start, dir);
            _view.PlayScripted(ModelClipRole.ClimbUp, up.Rate, true);
            yield return WaitInGame(up.Seconds);
            _enemy.Place(new Vector3(top.x, height, top.z), dir);
            _view.PlayScripted(ModelClipRole.ClimbDown, down.Rate, true);
            yield return WaitInGame(down.Seconds);
            _enemy.Place(land, dir);
            _view.ReleaseScript();
            State = was;
            done(true);
        }

        // The clips haul the whole body up onto the top and down off it again: the top must run as rock from the up face
        // (where Climb_Up meets the ledge) to the down face (where Climb_Down leaves it), or the body would end in the air
        // past a narrow rock. Too short a top: it plans round the rock instead.
        private bool RockTopHolds(Vector3 upFace, Vector3 downFace)
        {
            float length = Vector3.Distance(upFace, downFace);
            int samples = Mathf.Max(1, Mathf.CeilToInt(length / (_field.Grid.CellSize * 0.5f)));
            for (int i = 0; i <= samples; i++)
            {
                Vector2Int cell = _field.Grid.WorldToCell(Vector3.Lerp(upFace, downFace, i / (float)samples));
                if (_field.Climb.KindAt(cell) != SurfaceKind.Rock || _field.Climb.HeightAt(cell) < _boss.Climb.MinLedge)
                {
                    return false;
                }
            }

            return true;
        }

        // How far from `centre` along `dir` the footprint it stands in reaches (a gate's rung or the base).
        private float FootprintReach(Vector3 centre, Vector3 dir)
        {
            float step = _field.Grid.CellSize * 0.25f;
            float reach = 0f;
            while (reach < MaxFootprintReach && _field.Climb.IsFootprint(_field.Grid.WorldToCell(centre + dir * (reach + step))))
            {
                reach += step;
            }

            return reach;
        }

        // Plays a fixed-pivot clip whose body travels further than the structure is deep: the transform slides back by
        // the surplus over the clip, so the body ends where the structure needs it instead of past it (the feet slip a
        // little rather than the body popping at the end).
        private IEnumerator PlaySliding(Vector3 from, Vector3 dir, float back, float seconds)
        {
            float elapsed = 0f;
            while (elapsed < seconds && Alive)
            {
                elapsed += Time.deltaTime;
                _enemy.Place(from - dir * (back * Mathf.Clamp01(elapsed / Mathf.Max(seconds, MinClipSeconds))), dir);
                yield return null;
            }
        }

        /// <summary>
        /// A gate (or the base) in front: it climbs onto it, weighs it down and strikes it from above until it falls (or
        /// its mechanic calls it away; off a gate that holds only when the mechanic may pass it, S5 M7b-3), then climbs down
        /// the far side. Walkers follow it over the gate while it stands there, if its data lets them (ClimbPower).
        /// A boss with its own gate crossing (Gate_Mount, Gate_Straddle_Loop, Gate_Dismount) plays that on a gate; the base
        /// and a boss without them use the rock climb.
        /// </summary>
        internal IEnumerator ClimbStructure(IStructure structure)
        {
            State = "ClimbingGate";
            _record.Climbs++;
            _enemy.SetDirected(true);
            if (structure is Tower gate && !structure.IsBase && HasGateCrossing)
            {
                yield return CrossGate(gate);
                yield break;
            }

            BossClip up = BossClip.Of(_view, ModelClipRole.ClimbUp, _boss.Climb.ClipRate);
            Vector3 dir = BossGeometry.Flat(structure.Position - transform.position);
            Vector3 start = transform.position;
            _enemy.Place(start, dir);
            _view.PlayScripted(ModelClipRole.ClimbUp, up.Rate, true);
            // Round 18: Gravemaw's Climb_Up hauls its whole body up (6 m and more), further than the base is deep; its
            // pivot ends on the structure's centre, never past it.
            float onto = Mathf.Min(up.Forward, Vector3.Distance(BossGeometry.Flat(start), BossGeometry.Flat(structure.Position)));
            yield return PlaySliding(start, dir, up.Forward - onto, up.Seconds);
            float height = structure.IsBase ? ClimbLayer.BaseHeight : ClimbLayer.GateHeight;
            Vector3 top = start + dir * onto;
            _enemy.Place(new Vector3(top.x, height, top.z), dir);
            Straddle();
            OnStructure = true;
            var tower = structure as Tower;
            tower?.SetBurden(1f, _boss.Climb.WalkersFollowOverGates);
            EnemyDefinition kind = _enemy.Definition;
            float blowEvery = kind.AttackInterval;
            float sinceBlow = 0f;
            float multiplier = _field.Context.Difficulty.StructureDamageMultiplier * GateShare(structure);
            Vector3 behind = top + dir * (FootprintReach(BossGeometry.Flat3(top), dir) + _field.Grid.CellSize);
            while (Alive && structure.IsAlive && !(_signature.WantsOffStructure && (structure.IsBase || _signature.TryLeaveGate(OnGround(behind)))))
            {
                float dt = Time.deltaTime;
                structure.TakeDamage(_boss.Climb.GateWeightDamage * multiplier * dt);
                sinceBlow += dt;
                if (sinceBlow >= blowEvery)
                {
                    sinceBlow -= blowEvery;
                    structure.TakeDamage(kind.BlockadeDamage * multiplier);
                    _field.Context.StructureHit.Raise(structure.Position);
                }

                yield return null;
            }

            tower?.SetBurden(0f);
            if (!Alive)
            {
                OnStructure = false;
                yield break;
            }

            // Down the far side: it lands one cell past the footprint, not a whole clip's travel away; where that cell is
            // taken (the base's back often is), it turns on top to the first side with clear ground.
            Vector3 centre = new Vector3(top.x, 0f, top.z);
            Vector3 right = Vector3.Cross(Vector3.up, dir);
            foreach (Vector3 side in new[] { dir, right, -right, -dir })
            {
                float travel = FootprintReach(centre, side) + _field.Grid.CellSize;
                Vector3 land = centre + side * travel;
                if (BossRoutes.Clear(_field, land, land))
                {
                    _enemy.Place(new Vector3(top.x, height, top.z), side);
                    yield return ClimbDown(top, side, travel);
                    yield break;
                }
            }

            yield return ClimbDown(top, dir, FootprintReach(centre, dir) + _field.Grid.CellSize);
        }

        /// <summary>
        /// Climbs down off a structure on its far side (the rock-climb clip) and walks on along the road. With
        /// <paramref name="maxTravel"/> the landing comes no further than that from the top (the transform slides back
        /// by the clip's surplus while it plays).
        /// </summary>
        internal IEnumerator ClimbDown(Vector3 top, Vector3 dir, float maxTravel = float.PositiveInfinity)
        {
            BossClip down = BossClip.Of(_view, ModelClipRole.ClimbDown, _boss.Climb.ClipRate);
            _view.PlayScripted(ModelClipRole.ClimbDown, down.Rate, true);
            float travel = Mathf.Min(down.Forward, maxTravel);
            yield return PlaySliding(new Vector3(top.x, transform.position.y, top.z), dir, down.Forward - travel, down.Seconds);
            OnStructure = false;
            Vector3 land = top + dir * travel;
            _enemy.Place(new Vector3(land.x, 0f, land.z), dir);
            _view.ReleaseScript();
            JoinRoad();
        }

        /// <summary>True when the model carries its own gate crossing (ArtSource README round 33): all three clips.</summary>
        internal bool HasGateCrossing =>
            _view.HasClip(ModelClipRole.GateMount) && _view.HasClip(ModelClipRole.GateStraddle) && _view.HasClip(ModelClipRole.GateDismount);

        // Its own crossing (README round 33). The clips are authored round the real gate with the pivot fixed: Mount starts
        // with the gate's centre gate_forward_m ahead and ends with the body over it, so the pivot then moves onto the gate
        // centre ON THE GROUND (end_offset_up_m is 0; the clip itself lifts the body onto the beam). The gate sags by the
        // clip's own per-frame burden instead of a flat 1, and each weight frame is a blow with dust and a kick.
        private IEnumerator CrossGate(Tower gate)
        {
            float rate = _boss.Climb.GateCrossRate;
            BossClip mount = BossClip.Of(_view, ModelClipRole.GateMount, rate);
            Vector3 centre = new Vector3(gate.Position.x, 0f, gate.Position.z);
            Vector3 dir = BossGeometry.Flat(centre - transform.position);
            // It set off at the clip's own reach (StructureAhead), less at most a frame's step: start exactly there.
            _enemy.Place(OnGround(centre - dir * mount.Anchor), dir);
            _view.PlayScripted(ModelClipRole.GateMount, mount.Rate, true);
            BossClip dismount = BossClip.Of(_view, ModelClipRole.GateDismount, rate);
            Vector3 land = OnGround(centre + dir * dismount.Forward);
            float blow = _enemy.Definition.BlockadeDamage * _field.Context.Difficulty.StructureDamageMultiplier * GateShare(gate);
            yield return PressGate(gate, mount, blow);
            if (Alive)
            {
                _enemy.Place(OnGround(centre), dir);
                OnStructure = true;
                State = "OnGate";
                yield return Straddling(gate, land);
            }

            if (!Alive)
            {
                gate.SetBurden(0f);
                OnStructure = false;
                yield break;
            }

            State = "ClimbingDown";
            _view.PlayScripted(ModelClipRole.GateDismount, dismount.Rate, true);
            yield return PressGate(gate, dismount, blow);
            gate.SetBurden(0f);
            OnStructure = false;
            _enemy.Place(land, dir);
            _view.ReleaseScript();
            JoinRoad();
        }

        // Plays out a fixed-pivot crossing clip already started: the gate's sag follows the clip frame by frame, and each
        // weight frame is a blow of the given damage.
        private IEnumerator PressGate(Tower gate, BossClip clip, float blow)
        {
            ModelClip source = _view.ClipOf(clip.Role);
            float[] moments = source != null ? source.MomentSeconds : System.Array.Empty<float>();
            int next = 0;
            float elapsed = 0f;
            while (elapsed < clip.Seconds && Alive)
            {
                elapsed += Time.deltaTime;
                float at = elapsed * clip.Rate;
                gate.SetBurden(gate.IsAlive && source != null ? source.BurdenAt(at) : 0f, _boss.Climb.WalkersFollowOverGates);
                for (; next < moments.Length && at >= moments[next]; next++)
                {
                    GateBlow(gate, blow);
                }

                yield return null;
            }
        }

        // Draped over the gate in its straddle loop at rate 1, so the blows fall on the authored weight frames: the beam sags
        // with the loop's burden (never quite 0 while it lies there, so the walkers keep their bridge if it gives one), its weight wears the
        // gate down and each weight frame strikes it. A blow carries the creature's damage per attack interval, so the gate
        // falls as fast as it did under the old timed blows. It leaves when the gate falls, or at the end of a loop once its
        // mechanic calls it away and may take it past a gate that holds (the dismount starts in the loop's first pose).
        private IEnumerator Straddling(Tower gate, Vector3 land)
        {
            _view.LoopScripted(ModelClipRole.GateStraddle, 1f);
            ModelClip loop = _view.ClipOf(ModelClipRole.GateStraddle);
            float length = Mathf.Max(MinClipSeconds, loop.Length);
            float[] moments = loop.MomentSeconds;
            EnemyDefinition kind = _enemy.Definition;
            float multiplier = _field.Context.Difficulty.StructureDamageMultiplier * GateShare(gate);
            float interval = Mathf.Max(MinClipSeconds, kind.AttackInterval);
            float blow = moments.Length > 0 ? kind.BlockadeDamage * multiplier * (length / moments.Length) / interval : kind.BlockadeDamage * multiplier;
            float sinceBlow = 0f;
            float at = 0f;
            bool leaving = false;
            while (Alive && gate.IsAlive)
            {
                float dt = Time.deltaTime;
                float was = at;
                at += dt;
                bool wrapped = at >= length;
                if (wrapped)
                {
                    at -= length;
                }

                gate.SetBurden(Mathf.Max(StandingBurden, loop.BurdenAt(at)), _boss.Climb.WalkersFollowOverGates);
                gate.TakeDamage(_boss.Climb.GateWeightDamage * multiplier * dt);
                for (int i = 0; i < moments.Length; i++)
                {
                    bool crossed = wrapped ? moments[i] > was || moments[i] <= at : moments[i] > was && moments[i] <= at;
                    if (crossed)
                    {
                        GateBlow(gate, blow);
                    }
                }

                if (moments.Length == 0)
                {
                    // A loop without weight frames keeps the old timed blows.
                    sinceBlow += dt;
                    if (sinceBlow >= interval)
                    {
                        sinceBlow -= interval;
                        GateBlow(gate, blow);
                    }
                }

                leaving |= _signature.WantsOffStructure;
                if (leaving && wrapped && _signature.TryLeaveGate(land))
                {
                    yield break;
                }

                yield return null;
            }
        }

        /// <summary>Its mechanic's factor on what its weight and blows do to a gate (an enraged march); one for most, and for every new fight.</summary>
        internal float GateFactor { get; set; } = 1f;

        /// <summary>The signature's own factor on what the boss does to the base.</summary>
        internal float BaseFactor { get; set; } = 1f;

        // What a gate takes of its weight and blows (its data); the base takes them in full.
        private float GateShare(IStructure structure) => structure.IsBase ? BaseFactor : _boss.Climb.GateDamageShare * GateFactor;

        // One heavy blow on a gate: the hit, sparks and chips off its top, dust at its foot and a short kick.
        private void GateBlow(IStructure gate, float damage)
        {
            if (!gate.IsAlive)
            {
                return;
            }

            gate.TakeDamage(damage);
            _field.Context.StructureHit.Raise(gate.Position);
            Impact(gate.Position, GateDustRadius, GateDust, false);
            ProjectilePool projectiles = _field.Context.Projectiles;
            projectiles.PlayBurst(gate.Position + Vector3.up * GateTopHeight, GateSparkRadius, projectiles.Vfx.GateBlow, GateSparks);
            _field.Context.BossImpact.Raise(_boss.ImpactKick * GateBlowKick);
        }

        // On a gate without its own crossing it clings in place (Remco: the crawl cycle looked like walking on flat ground):
        // the climb loop held still on one pose.
        internal void Straddle() => _view.LoopScripted(ModelClipRole.ClimbLoop, 0f);

        // A living gate or the base straight ahead, as far ahead as its climb clip reaches (its own mount for a gate).
        private IStructure StructureAhead()
        {
            if (!_boss.Climb.ClimbsGates || _enemy.IsDirected)
            {
                return null;
            }

            BossClip up = HasGateCrossing
                ? BossClip.Of(_view, ModelClipRole.GateMount, _boss.Climb.GateCrossRate)
                : BossClip.Of(_view, ModelClipRole.ClimbUp, _boss.Climb.ClipRate);
            return up.Exists ? Ahead(up.Anchor) : null;
        }

        private bool LiesAhead(Vector3 at) => Vector3.Dot(BossGeometry.Flat(at - transform.position), _enemy.Heading) > AheadDot;

        // Round C2-F9b: back on the road right at a gate's line (a rejoin beside its middle, out of a pool or a hunt) the walk
        // holds it there, though the gate does not lie ahead of it, and it would stand there for good.
        private bool HeldBeside(out Tower gate)
        {
            gate = null;
            if (!_boss.Climb.ClimbsGates || _enemy.IsDirected)
            {
                return false;
            }

            gate = _field.Context.Structures.FindBlocker(transform.position, Enemy.BlockadeStopDistance) as Tower;
            return gate != null && gate.IsAlive && gate.Definition.BlocksGroundEnemies && !LiesAhead(gate.Position);
        }

        // A gate still on its way (further along its road than where it stands) is squared up to and crossed along the
        // road; one it is already past is left behind: it walks on along its road, round the gate, and joins it again.
        private IEnumerator PastOrOver(Tower gate)
        {
            _enemy.SetDirected(true);
            RoadCorridor road = _field.Level.Road;
            Vector2Int gateCell = _field.Grid.WorldToCell(gate.Position);
            Vector3 centre = new Vector3(gate.Position.x, 0f, gate.Position.z);
            Vector3 along = road.DirectionAt(gateCell);
            bool onWay = OffRoadRoute.TryProgress(road, gateCell, out int gatePath, out float gateAt)
                && OffRoadRoute.TryProgress(road, _field.Grid.WorldToCell(transform.position), out int ownPath, out float ownAt)
                && gatePath == ownPath && gateAt >= ownAt;
            if (onWay)
            {
                BossClip up = HasGateCrossing
                    ? BossClip.Of(_view, ModelClipRole.GateMount, _boss.Climb.GateCrossRate)
                    : BossClip.Of(_view, ModelClipRole.ClimbUp, _boss.Climb.ClipRate);
                Vector3 start = centre - along * up.Anchor;
                yield return WalkTo(_field.Grid.WorldToCell(start), false, null, _ => { }, RoundGate);
                if (!Alive)
                {
                    yield break;
                }

                _enemy.Place(OnGround(start), along);
                if (gate.IsAlive)
                {
                    yield return _signature.AtStructure(gate) ?? ClimbStructure(gate);
                    yield break;
                }
            }
            else
            {
                yield return WalkTo(_field.Grid.WorldToCell(PastGate(centre)), false, null, _ => { }, RoundGate);
            }

            if (Alive)
            {
                JoinRoad();
            }
        }

        // The first point of its road, after it came nearest the gate, out of the gate's hold.
        private Vector3 PastGate(Vector3 centre)
        {
            float clear = Enemy.BlockadeStopDistance + _field.Grid.CellSize;
            float nearest = float.PositiveInfinity;
            bool passed = false;
            for (int i = 1; i < _joined.Length; i++)
            {
                Vector3 a = _joined[i - 1];
                Vector3 b = _joined[i];
                int samples = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / (_field.Grid.CellSize * PastGateStep)));
                for (int s = 1; s <= samples; s++)
                {
                    Vector3 at = Vector3.Lerp(a, b, s / (float)samples);
                    float distance = BossGeometry.FlatDistance(at, centre);
                    passed |= distance > nearest;
                    nearest = Mathf.Min(nearest, distance);
                    if (passed && distance >= clear)
                    {
                        return at;
                    }
                }
            }

            return _joined.Length > 0 ? _joined[_joined.Length - 1] : transform.position;
        }

        // The nearest living gate or the base straight ahead within the given reach, or null. Only real structures count: the
        // hero holding the road at a gate post also blocks walkers, but a boss never climbs onto (or rams) the hero.
        private IStructure Ahead(float reach)
        {
            StructureRegistry structures = _field.Context.Structures;
            IStructure best = null;
            float bestSqr = reach * reach;
            for (int i = 0; i < structures.Count; i++)
            {
                IStructure candidate = structures[i];
                if (!candidate.BlocksGround || !(candidate is Tower || candidate.IsBase))
                {
                    continue;
                }

                Vector3 to = candidate.Position - transform.position;
                to.y = 0f;
                float sqr = to.sqrMagnitude;
                if (sqr <= bestSqr && LiesAhead(candidate.Position))
                {
                    best = candidate;
                    bestSqr = sqr;
                }
            }

            return best;
        }

        // Batter (a body that cannot climb, Rotbloom): a living gate ahead within its body plus the ram clearance.
        private IStructure RamTarget()
        {
            ClimbPower climb = _boss.Climb;
            if (!climb.BattersGates || _enemy.IsDirected || !_view.HasClip(climb.RamClip))
            {
                return null;
            }

            IStructure structure = Ahead(_boss.BodyHalfWidth + climb.RamClearance);
            return structure != null && !structure.IsBase ? structure : null;
        }

        // One ram at the gate in front with its own clip; the blow lands on the clip's moment. Between two
        // rams it is free for one step, so the brain can still run its mechanic (a spore volley); it stops again at once, its
        // reach being longer than the distance a creature is held at. It walks on once the gate is down. A ram
        // carries the creature's damage per attack interval over the clip's length, so a gate lasts as long as under bites.
        private IEnumerator Ram(IStructure gate)
        {
            ClimbPower climb = _boss.Climb;
            BossClip ram = BossClip.Of(_view, climb.RamClip, climb.RamRate);
            State = Battering;
            _enemy.SetDirected(true);
            Vector3 dir = BossGeometry.Flat(gate.Position - transform.position);
            _enemy.Place(transform.position, dir);
            _view.PlayScripted(climb.RamClip, ram.Rate, true);
            yield return Wait(ram.Moment);
            EnemyDefinition kind = _enemy.Definition;
            if (Alive && gate.IsAlive)
            {
                float blows = Mathf.Max(1f, ram.Seconds / Mathf.Max(MinClipSeconds, kind.AttackInterval));
                GateBlow(gate, kind.BlockadeDamage * _field.Context.Difficulty.StructureDamageMultiplier * GateShare(gate) * blows);
                _record.Rams++;
            }

            yield return Wait(ram.Seconds - ram.Moment);
            _view.ReleaseScript();
            _enemy.SetDirected(false);
            if (Alive && !gate.IsAlive)
            {
                JoinRoad();
            }
        }

        // Nothing it walks, climbs out or lands on stands through its body (round PT2): the brittle decoration under it
        // shatters and the solid pieces are pressed into the ground, on and off the road, whatever act it is in. A rock it
        // is climbing over holds.
        private void ClearTheWay(float dt)
        {
            _sinceBreak += dt;
            if (_sinceBreak < BreakEverySeconds || _enemy.IsConcealed)
            {
                return;
            }

            _sinceBreak = 0f;
            for (int step = -1; step <= 1; step++)
            {
                Vector3 centre = transform.position + _enemy.Heading * (step * BodyStep * BodyHalfWidth);
                Shatter(_field.ClearDecor(centre, BodyHalfWidth, State != Climbing));
            }
        }

        private void Shatter(IReadOnlyList<BrokenDecor> broken)
        {
            for (int i = 0; i < broken.Count; i++)
            {
                BrokenDecor piece = broken[i];
                float radius = Mathf.Max(MinShatterRadius, piece.Radius * ShatterPerReach);
                _field.Context.Projectiles.PlayBurst(piece.Position, radius, _field.Context.Projectiles.Vfx.Death, ShatterColour(piece.Kind));
                _field.Context.DecorSmashed.Raise(piece.Position);
            }
        }

        private static Color ShatterColour(DecorRemains kind)
        {
            switch (kind)
            {
                case DecorRemains.Flora: return FloraShreds;
                case DecorRemains.Stone: return StoneDust;
                default: return CrystalShards;
            }
        }

        // ---------------------------------------------------------------- pools

        internal readonly struct DivePlan
        {
            public DivePlan(int pool, TerrainKind kind, Vector3 heading, Vector3 under, Vector3 exit, Vector3 exitHeading, float speedUp = 1f)
            {
                Pool = pool;
                Kind = kind;
                Heading = heading;
                Under = under;
                Exit = exit;
                ExitHeading = exitHeading;
                SpeedUp = speedUp;
            }

            public int Pool { get; }
            public TerrainKind Kind { get; }
            public Vector3 Heading { get; }
            public Vector3 Under { get; }
            public Vector3 Exit { get; }
            public Vector3 ExitHeading { get; }

            /// <summary>How much faster than its own swim it may go (a trip from one pool to another).</summary>
            public float SpeedUp { get; }
        }

        private bool TryPlanDive(out DivePlan plan)
        {
            plan = default;
            DivePower dive = _boss.Dive;
            _sinceDiveCheck += Time.deltaTime;
            if (!dive.Dives || _enemy.IsDirected || _sinceDiveCheck < DiveCheckSeconds)
            {
                return false;
            }

            _sinceDiveCheck = 0f;
            BossClip into = BossClip.Of(_view, ModelClipRole.DiveIn, _boss.MechanicClipRate);
            BossClip burst = BossClip.Of(_view, ModelClipRole.SurfaceBurst, _boss.MechanicClipRate);
            if (!into.Exists || !burst.Exists)
            {
                return false;
            }

            int phase = _boss.PhaseAt(_enemy.Health.BarFraction);
            Vector3 position = transform.position;
            float setBack = IsRaid ? float.PositiveInfinity : DiveSetBack;
            foreach (TerrainKind kind in PoolEntrance.KindsOf(dive.Pools))
            {
                int count = _field.Pools.Count(kind);
                for (int p = 0; p < count; p++)
                {
                    int id = PoolId(kind, p);
                    if (!_dives.CanUse(id, phase))
                    {
                        continue;
                    }

                    IReadOnlyList<Vector2Int> cells = _field.Pools.Pool(kind, p);
                    Vector3 nearest = BossGeometry.Nearest(_field.Grid, cells, position, out float distance);
                    if (distance > dive.Reach + into.Forward * 0.5f || Vector3.Dot(BossGeometry.Flat(nearest - position), _enemy.Heading) < -0.2f)
                    {
                        continue;
                    }

                    _field.Refresh();
                    // Round PT2: a swim that comes up further back along its road is no way on (the Matriarch swam from the
                    // last gates back to the start of the road in her own finale). A raider is under no such hurry. Round MNT1:
                    // nor is one that comes up far down the road (the Gravemaw swam from a third of the way to the base's door).
                    if (!TryExit(cells, nearest, burst, out Vector3 exit, out Vector3 exitHeading)
                        || !PoolDiveRules.StaysOnItsWay(PoolEntrance.RoadShareAt(_field.Level, position), PoolEntrance.RoadShareAt(_field.Level, exit + exitHeading * burst.Forward), dive.MaxRoadGain, setBack))
                    {
                        continue;
                    }

                    Vector3 heading = BossGeometry.Flat(nearest - position);
                    Vector3 under = BossGeometry.Nearest(_field.Grid, cells, position + heading * into.Forward, out _);
                    _dives.MarkUsed(id, phase);
                    plan = new DivePlan(id, kind, heading, under, exit, exitHeading);
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// A dive as a shortcut (Docs/BOSSES.md: the Cinder Matriarch "comes up in another lava pool, closer to her
        /// target"): into a pool within reach and out of another pool's bank at least <paramref name="gain"/> nearer the
        /// goal, within the rules (each pool once per phase, at most its limit under).
        /// </summary>
        internal bool TryPlanDiveTowards(Vector3 goal, float gain, out DivePlan plan)
        {
            plan = default;
            DivePower dive = _boss.Dive;
            BossClip into = BossClip.Of(_view, ModelClipRole.DiveIn, _boss.MechanicClipRate);
            BossClip burst = BossClip.Of(_view, ModelClipRole.SurfaceBurst, _boss.MechanicClipRate);
            if (!dive.Dives || !into.Exists || !burst.Exists)
            {
                return false;
            }

            _field.Refresh();
            int phase = _boss.PhaseAt(_enemy.Health.BarFraction);
            Vector3 position = transform.position;
            float now = BossGeometry.FlatDistance(position, goal);
            float reachUnder = dive.SwimSpeed * ShortcutSpeedUp * _dives.MaxSeconds;
            float best = now - gain;
            bool found = false;
            foreach (TerrainKind kind in PoolEntrance.KindsOf(dive.Pools))
            {
                for (int p = 0; p < _field.Pools.Count(kind); p++)
                {
                    int entry = PoolId(kind, p);
                    IReadOnlyList<Vector2Int> cells = _field.Pools.Pool(kind, p);
                    Vector3 bank = BossGeometry.Nearest(_field.Grid, cells, position, out float distance);
                    if (!_dives.CanUse(entry, phase) || distance > dive.Reach + into.Forward * 0.5f)
                    {
                        continue;
                    }

                    Vector3 heading = BossGeometry.Flat(bank - position);
                    Vector3 under = BossGeometry.Nearest(_field.Grid, cells, position + heading * into.Forward, out _);
                    for (int q = 0; q < _field.Pools.Count(kind); q++)
                    {
                        int exitPool = PoolId(kind, q);
                        if (q == p || !_dives.CanUse(exitPool, phase)
                            || !TryExitTowards(_field.Pools.Pool(kind, q), under, goal, reachUnder, burst, out Vector3 exit, out Vector3 exitHeading, out float left)
                            || left >= best)
                        {
                            continue;
                        }

                        best = left;
                        found = true;
                        plan = new DivePlan(entry, kind, heading, under, exit, exitHeading, ShortcutSpeedUp);
                    }
                }
            }

            if (found)
            {
                _dives.MarkUsed(plan.Pool, phase);
            }

            return found;
        }

        // Where it comes out of a pool: the pool cell, as far as can be from where it went in, whose bank landing lies clear
        // and nearest the road (BOSSES.md: "at the bank nearest the road").
        private bool TryExit(IReadOnlyList<Vector2Int> cells, Vector3 entry, BossClip burst, out Vector3 exit, out Vector3 heading)
        {
            exit = heading = Vector3.zero;
            float best = float.NegativeInfinity;
            GridMap grid = _field.Grid;
            foreach (Vector2Int cell in cells)
            {
                Vector3 at = grid.CellToWorld(cell);
                for (int t = 0; t < 8; t++)
                {
                    Vector3 dir = Quaternion.Euler(0f, t * 45f, 0f) * Vector3.forward;
                    Vector3 land = at + dir * burst.Forward;
                    if (!WellInside(at) || !WellInside(land) || !BossRoutes.Clear(_field, land, land) || !BossRoutes.ClearOfFootprints(_field, at, land))
                    {
                        continue;
                    }

                    Vector3 road = OffRoadRoute.NearestRoadCellWorld(_field.Level, land);
                    // Its whole body comes up clear of the towers on the bank where it can.
                    int overlaps = BossRoutes.BodyOverlaps(_field, at, land, BodyHalfWidth, NoCell);
                    float score = (at - entry).magnitude - (road - land).magnitude * RoadPull - overlaps * BodyOverlapCost;
                    if (score > best)
                    {
                        best = score;
                        exit = at;
                        heading = dir;
                    }
                }
            }

            return !float.IsNegativeInfinity(best);
        }

        // The cell of another pool, within reach under, whose clear bank landing lies nearest the goal.
        private bool TryExitTowards(IReadOnlyList<Vector2Int> cells, Vector3 from, Vector3 goal, float reach, BossClip burst, out Vector3 exit, out Vector3 heading, out float left)
        {
            exit = heading = Vector3.zero;
            left = float.PositiveInfinity;
            GridMap grid = _field.Grid;
            foreach (Vector2Int cell in cells)
            {
                Vector3 at = grid.CellToWorld(cell);
                if (BossGeometry.FlatDistance(at, from) > reach)
                {
                    continue;
                }

                for (int t = 0; t < 8; t++)
                {
                    Vector3 dir = Quaternion.Euler(0f, t * 45f, 0f) * Vector3.forward;
                    Vector3 land = at + dir * burst.Forward;
                    float distance = BossGeometry.FlatDistance(land, goal);
                    if (distance >= left || !WellInside(at) || !WellInside(land) || !BossRoutes.Clear(_field, land, land) || !BossRoutes.ClearOfFootprints(_field, at, land)
                        || BossRoutes.BodyOverlaps(_field, at, land, BodyHalfWidth, NoCell) > 0)
                    {
                        continue;
                    }

                    left = distance;
                    exit = at;
                    heading = dir;
                }
            }

            return !float.IsPositiveInfinity(left);
        }

        // Into the pool from the bank, hidden under the surface (only blasts reach it, and it heals a little) for no more
        // than its limit, and out at the far bank with a burst that splashes the structures there.
        internal IEnumerator Dive(DivePlan plan, bool backToRoad = true)
        {
            State = "Diving";
            _record.Dives++;
            DivePower dive = _boss.Dive;
            _enemy.SetDirected(true);
            BossClip into = BossClip.Of(_view, ModelClipRole.DiveIn, _boss.MechanicClipRate);
            float surface = TerrainLiquidBuilder.SurfaceLevel(plan.Kind);
            _enemy.Place(transform.position, plan.Heading);
            _view.PlayScripted(ModelClipRole.DiveIn, into.Rate, true);
            yield return Wait(into.Moment);
            Impact(transform.position + plan.Heading * into.Forward * 0.5f, BreakoutBurstRadius, SplashOf(plan.Kind), false);
            _enemy.SetConcealed(true, dive.SplashShare);
            yield return Wait(into.Seconds - into.Moment);
            _view.SetHidden(true);
            State = "Submerged";
            Vector3 from = new Vector3(plan.Under.x, surface, plan.Under.z);
            Vector3 to = new Vector3(plan.Exit.x, surface, plan.Exit.z);
            float distance = Vector3.Distance(from, to);
            float seconds = _dives.SecondsFor(distance, dive.SwimSpeed * plan.SpeedUp);
            _wake.SetKind(plan.Kind, WakeSize);
            _enemy.SetReturnsTo(BurstLanding(to, plan.ExitHeading));
            yield return Swim(from, to, seconds);
            if (!Alive)
            {
                yield break;
            }

            yield return BurstOut(to, plan.ExitHeading, plan.Kind);
            if (backToRoad)
            {
                yield return BackToRoad();
            }
        }

        /// <summary>
        /// Round C2-F9: it goes down head first along <paramref name="heading"/> (into the pool before it, or the ground melting
        /// into that liquid where there is none) and stays hidden: a raider's way off the field. Nothing is told; the caller
        /// leaves the raid when it is under.
        /// </summary>
        /// <summary>How far its dive clip carries its body forward before it is under (zero without the clip).</summary>
        internal float DiveTravel => BossClip.Of(_view, ModelClipRole.DiveIn, _boss.MechanicClipRate).Forward;

        /// <summary>
        /// Round C2-F9b: a short leap over whatever stands between it and a point (a gate, a tower, a ridge beside a pool):
        /// a low arc at a few times its stride, landing facing the given way. Used where no walk finds room for its body.
        /// </summary>
        internal IEnumerator LeapTo(Vector3 to, Vector3 facing)
        {
            State = "Leaping";
            _enemy.SetDirected(true);
            Vector3 from = transform.position;
            Vector3 target = OnGround(to);
            float distance = BossGeometry.FlatDistance(from, target);
            float seconds = Mathf.Max(MinLeapSeconds, distance / Mathf.Max(0.01f, _enemy.GroundSpeed * LeapSpeedUp));
            float height = Mathf.Min(MaxLeapHeight, distance * LeapHeightShare);
            Vector3 dir = BossGeometry.Flat(target - from);
            float elapsed = 0f;
            while (elapsed < seconds && Alive)
            {
                elapsed = Mathf.Min(seconds, elapsed + Time.deltaTime);
                float t = elapsed / seconds;
                Vector3 at = Vector3.Lerp(from, target, t);
                at.y += height * 4f * t * (1f - t);
                _enemy.Place(at, Vector3.Slerp(dir, facing, t));
                yield return null;
            }

            if (Alive)
            {
                _enemy.Place(target, facing);
                Impact(target, BreakoutBurstRadius * LeapDustShare, StoneDust, false);
            }
        }

        internal IEnumerator SinkAway(Vector3 heading, TerrainKind kind)
        {
            State = "Diving";
            _enemy.SetDirected(true);
            BossClip into = BossClip.Of(_view, ModelClipRole.DiveIn, _boss.MechanicClipRate);
            _enemy.Place(transform.position, heading);
            if (into.Exists)
            {
                _view.PlayScripted(ModelClipRole.DiveIn, into.Rate, true);
                yield return Wait(into.Moment);
            }

            Impact(transform.position + heading * (into.Forward * 0.5f), BreakoutBurstRadius, SplashOf(kind), false);
            _enemy.SetConcealed(true, 0f);
            _record.WentUnder++;
            yield return Wait(into.Seconds - into.Moment);
            _view.SetHidden(true);
        }

        // Hidden under the surface from one point to another, the wake following it wherever there is liquid above it.
        private IEnumerator Swim(Vector3 from, Vector3 to, float seconds)
        {
            DivePower dive = _boss.Dive;
            _wake.Show(true, from);
            float elapsed = 0f;
            while (elapsed < seconds && Alive)
            {
                // The scene's clock inside a held entrance, the game's otherwise.
                float dt = Dt;
                elapsed = Mathf.Min(seconds, elapsed + dt);
                Vector3 at = Vector3.Lerp(from, to, seconds > 0f ? elapsed / seconds : 1f);
                _enemy.Place(at, BossGeometry.Flat(to - from));
                _wake.Face(to - from);
                _wake.Show(_field.Climb.KindAt(at) == SurfaceKind.Liquid || _field.Climb.KindAt(at) == SurfaceKind.Quicksand, at);
                _enemy.Health.Heal(_enemy.Health.Max * dive.RegenPerSecond * dt);
                yield return null;
            }

            _wake.Show(false, to);
        }

        private Vector3 BurstLanding(Vector3 exit, Vector3 heading) =>
            exit + heading * BossClip.Of(_view, ModelClipRole.SurfaceBurst, _boss.MechanicClipRate).Forward;

        // Up out of the pool onto the bank: the burst splashes the structures there, one kick when it lands.
        private IEnumerator BurstOut(Vector3 to, Vector3 heading, TerrainKind kind)
        {
            DivePower dive = _boss.Dive;
            BossClip burst = BossClip.Of(_view, ModelClipRole.SurfaceBurst, _boss.MechanicClipRate);
            State = "Bursting";
            _enemy.Place(to, heading);
            _view.SetHidden(false);
            _view.PlayScripted(ModelClipRole.SurfaceBurst, burst.Rate, true);
            yield return Wait(burst.Moment);
            Vector3 land = to + heading * burst.Forward;
            _enemy.SetConcealed(false);
            Impact(to + heading * (burst.Forward * 0.5f), BreakoutBurstRadius, SplashOf(kind));
            _field.Context.Structures.DamageInRadius(land, dive.BurstRadius, dive.BurstDamage * _field.Context.Difficulty.StructureDamageMultiplier);
            yield return Wait(burst.Seconds - burst.Moment);
            _enemy.Place(new Vector3(land.x, 0f, land.z), heading);
            // From here it goes where its act takes it (back to the road, or on with a hunt).
            _enemy.SetReturnsTo(null);
            _view.ReleaseScript();
        }

        // The pool entrance (Docs/BOSSES.md: the Cinder Matriarch out of the largest lava pool, the Frost Warden out of a
        // frozen lake that cracks open): hidden in its middle, the surface churns and the ground rumbles, then it swims to
        // the bank nearest the road and bursts out with a kick and a roar. False when the level has no such pool.
        private IEnumerator RiseFromPool(System.Action<bool> rose)
        {
            rose(false);
            BossClip burst = BossClip.Of(_view, ModelClipRole.SurfaceBurst, _boss.MechanicClipRate);
            if (!burst.Exists || !PoolEntrance.TryFind(_field.Level, _field.Pools, _boss.Dive.Pools, out TerrainKind kind, out int index))
            {
                // One line per boss: the finale probe reads where a pool boss came up (round 30: the Frost Warden's arena).
                Debug.Log($"[Boss] {_boss.name}: no pool entrance (burst clip {burst.Exists}); it walks the road from the start.");
                yield break;
            }

            State = "Entrance";
            _onRoad = false;
            _enemy.SetDirected(true);
            _enemy.SetConcealed(true, 0f);
            _view.SetHidden(true);
            IReadOnlyList<Vector2Int> cells = _field.Pools.Pool(kind, index);
            // It has just come out of this pool: it does not dive straight back into it.
            _dives.MarkUsed(PoolId(kind, index), 0);
            _field.Refresh();
            Vector3 middle = PoolEntrance.Middle(_field.Grid, cells);
            float surface = TerrainLiquidBuilder.SurfaceLevel(kind);
            Vector3 from = new Vector3(middle.x, surface, middle.z);
            if (!TryExit(cells, middle, burst, out Vector3 exit, out Vector3 heading))
            {
                exit = middle;
                heading = BossGeometry.Flat(OffRoadRoute.NearestRoadCellWorld(_field.Level, middle) - middle);
            }

            Debug.Log($"[Boss] {_boss.name}: rises from the {kind} pool of {cells.Count} cells at {_field.Level.Grid.WorldToCell(middle)} ({PoolEntrance.RoadShareAt(_field.Level, middle):P0} of the road), exit {_field.Level.Grid.WorldToCell(exit)}.");
            _wake.SetKind(kind, WakeSize);
            _enemy.Place(from, heading);
            _wake.Show(true, from);
            // Round C2-F9 (ruling 196): for a boss whose data asks it, one held scene per appearance, from the churning surface
            // to its roar on the bank, where a focus director shows it; on the scene's clock, so nothing of it is skipped while
            // the camera glides there.
            bool held = _boss.Scene.HeldRise;
            if (held)
            {
                // One frame on, so whoever heard of her spawning listens before the scene is raised.
                yield return null;
                BeginScene(true);
            }

            float stirred = 0f;
            while (stirred < StirSeconds && Alive)
            {
                stirred += Dt;
                _field.Context.BossRumble = Mathf.Clamp01(stirred / StirSeconds);
                yield return null;
            }

            Impact(from, BreakoutBurstRadius, SplashOf(kind), false);
            Vector3 to = new Vector3(exit.x, surface, exit.z);
            _enemy.SetReturnsTo(BurstLanding(to, heading));
            yield return Swim(from, to, _dives.SecondsFor(Vector3.Distance(from, to), _boss.Dive.SwimSpeed));
            _field.Context.BossRumble = 0f;
            yield return BurstOut(to, heading, kind);
            _field.Context.BossImpact.Raise(_boss.ImpactKick);
            if (!held)
            {
                yield return Roar();
                rose(Alive);
                yield break;
            }

            bool leaving = false;
            yield return Roar(left =>
            {
                // The camera starts home one glide before the roar ends, as at the Gravemaw's entrance (S5 P2, PLAN q4).
                if (!leaving && left <= FocusDirector.GlideSeconds)
                {
                    leaving = true;
                    LeaveScene();
                }
            });
            EndScene();
            rose(Alive);
        }

        // A landing in the field's outer cells would come up behind the border cliffs, out of sight.
        private bool WellInside(Vector3 point)
        {
            Vector2Int cell = _field.Grid.WorldToCell(point);
            Vector2Int size = _field.Grid.Size;
            return cell.x >= EdgeCells && cell.y >= EdgeCells && cell.x < size.x - EdgeCells && cell.y < size.y - EdgeCells;
        }

        internal static Color SplashOf(TerrainKind kind)
        {
            switch (kind)
            {
                case TerrainKind.Quicksand: return SandSplash;
                case TerrainKind.Lava: return LavaSplash;
                case TerrainKind.Ice: return IceSplash;
                default: return WaterSplash;
            }
        }

        private static int PoolId(TerrainKind kind, int index) => (int)kind * 1000 + index;
    }
}
