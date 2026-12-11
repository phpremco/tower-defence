using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Game.Bosses;
using Game.Combat;
using Game.Core;
using Game.Economy;
using Game.Enemies;
using Game.Levels;
using Game.Platform;
using Game.Towers;
using Game.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    /// <summary>
    /// S5 round P2 (rulings 178 and 180): the real start of level 20 with the arena's waves, as <see cref="RoundM8pSceneTests"/>
    /// starts it (briefing, recon, HUD, story, Codex, focus director and boss), shared by <see cref="RoundP2EntranceTests"/>
    /// and <see cref="RoundP2FightTests"/>, with the per-frame log and the few things a test sets up on the field (a gun
    /// planted as a player builds one, a gate wrecked, the boss's bar lowered). Only in a worker copy (<see cref="SaveGuard"/>).
    /// </summary>
    internal sealed class RoundP2Field
    {
        public const string LevelPath = "Assets/_Project/Data/Levels/Level_C1_20.asset";
        public const string BossPath = "Assets/_Project/Data/Enemies/Gravemaw.asset";
        public const float Patience = 180f;

        // Just under the Gravemaw's first threshold (0.75): the first burrow comes due on its next step on the road.
        public const float UnderFirstThreshold = 0.745f;

        private const string SkyGunPath = "Assets/_Project/Data/Towers/Rocket.asset";
        private const int Seed = 1;
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        public sealed class PressInput : IInputProvider
        {
            public Vector2 CursorMove => Vector2.zero;
            public Vector2 CameraPan => Vector2.zero;
            public float CameraZoom => 0f;
            public Vector2 PointerPosition => Vector2.zero;
            public bool OverviewHeld => false;
            public bool FromPointer => false;
            public InputDeviceKind ActiveDevice => InputDeviceKind.Gamepad;

            public event Action Confirmed;
            public event Action Cancelled;
            public event Action PauseToggled;
            public event Action SpeedToggled;
            public event Action NextTower { add { } remove { } }
            public event Action PreviousTower { add { } remove { } }
            public event Action CallWave { add { } remove { } }
            public event Action UpgradePressed { add { } remove { } }
            public event Action RepairPressed { add { } remove { } }
            public event Action SellPressed { add { } remove { } }
            public event Action HeroPostPressed { add { } remove { } }
            public event Action<int> HeroAbilityPressed { add { } remove { } }
            public event Action CodexPressed { add { } remove { } }
            public event Action ActiveDeviceChanged { add { } remove { } }
            public event Action DeviceLost { add { } remove { } }
            public event Action DeviceRegained { add { } remove { } }

            public string PromptFor(GameAction action) => string.Empty;

            public string PromptFor(GameAction action, InputDeviceKind device) => string.Empty;

            public void Confirm() => Confirmed?.Invoke();

            public void Back() => Cancelled?.Invoke();

            public void Pause() => PauseToggled?.Invoke();

            public void Speed() => SpeedToggled?.Invoke();

            public void Dispose()
            {
            }
        }

        private IInputProvider _original;
        private BurrowLandings _landings;

        public LevelContext Context { get; private set; }
        public BossDirector Director { get; private set; }
        public FocusDirector Focus { get; private set; }
        public CameraPanZoom Pan { get; private set; }
        public BossIntroDirector Intro { get; private set; }
        public RoundP2FrameLog Log { get; private set; }
        public PressInput Input { get; private set; }
        public ContinentBossBrain Brain { get; private set; }
        public Enemy Boss { get; private set; }
        public BurrowSignature Signature { get; private set; }
        public int Opened { get; set; }
        public int Cancelled { get; set; }
        public int Problems { get; private set; }

        /// <summary>The spot points the boss announced a trip to, in order.</summary>
        public List<Vector3> Announced { get; } = new List<Vector3>();

        /// <summary>Its travel scenes begun, as the brain raised them (true for the entrance).</summary>
        public List<bool> ScenesBegun { get; } = new List<bool>();

        public void CountProblems()
        {
            Problems = 0;
            Application.logMessageReceived += OnLog;
        }

        public void CleanUp()
        {
            Application.logMessageReceived -= OnLog;
            Time.timeScale = 1f;
            if (_original != null)
            {
                Services.Register(_original);
                _original = null;
            }
        }

        // Plain Log lines are the game's own diagnostics: only a warning or worse counts (ruling 172).
        private void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Warning || type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                Problems++;
            }
        }

        // ---------------------------------------------------------------- the real start

        /// <param name="briefing">False: the bots' and tools' start, without a focus director (and without intros).</param>
        /// <param name="seen">The boss (the Gravemaw unless another is named) was met before: its meeting is a bark (a repeat), not the beat.</param>
        /// <param name="level">Another level (another boss's arena) instead of level 20, with that boss's arena waves.</param>
        /// <param name="intros">The boss intros and barks without the briefing (a live start that still has Spencer's words).</param>
        /// <param name="before">Waves that come before the boss's own (round B9b: the wave a raid comes on).</param>
        public IEnumerator Load(Action<SerializedObject> change = null, int bossWaves = 1, bool briefing = true, bool seen = false, LevelDefinition level = null, EnemyDefinition boss = null, bool intros = false, WaveDefinition[] before = null)
        {
            SaveGuard.AssertIsolated();
            Opened = 0;
            Cancelled = 0;
            Announced.Clear();
            ScenesBegun.Clear();
            Brain = null;
            Boss = null;
            Signature = null;
            _landings = null;
            SceneManager.LoadScene(SceneNames.Boot);
            yield return null;
            yield return null;
            SaveGuard.UseMemoryProgress();
            // TEST FIX (ruling 184): the in-memory player has the planted gun's tower unlocked, as a real player who builds it
            // would; the level reads its tower bar from the progress when it is built, so this comes before the load.
            Services.Get<ProgressService>().UnlockTower(AssetDatabase.LoadAssetAtPath<TowerDefinition>(SkyGunPath).Id);
            if (seen)
            {
                // Round C2-F9: the boss of the fight, so another boss's meeting is a bark as well.
                Services.Get<ProgressService>().MarkEnemySeen((boss != null ? boss : GravemawDefinition).name);
            }

            // A second start in one case keeps the provider of the first (the real one) to give back.
            IInputProvider current = Services.Get<IInputProvider>();
            if (!(current is PressInput))
            {
                _original = current;
            }

            Input = new PressInput();
            Services.Register<IInputProvider>(Input);
            var catalog = Services.Get<CampaignCatalog>();
            boss = boss != null ? boss : GravemawDefinition;
            var waves = new List<WaveDefinition>();
            if (before != null)
            {
                waves.AddRange(before);
            }

            for (int i = 0; i < bossWaves; i++)
            {
                waves.AddRange(catalog.BossArena.WavesFor(boss));
            }

            level = level != null ? level : AssetDatabase.LoadAssetAtPath<LevelDefinition>(LevelPath);
            Services.Register(new LevelSession(change == null ? level : Changed(level, change), catalog.Difficulties[1], briefing, null, waves.ToArray(), catalog.BossArena.StartingMoney, Seed) { BossIntros = intros });
            SceneManager.LoadScene(SceneNames.Level);
            yield return Until(() => Services.TryGet(out LevelContext context) && context.Level != null && Object.FindAnyObjectByType<BossDirector>() != null
                && (!briefing || (context.Focus != null && Object.FindAnyObjectByType<CodexView>() != null)), "the level");
            Context = Services.Get<LevelContext>();
            Director = Object.FindAnyObjectByType<BossDirector>();
            Focus = Context.Focus;
            Pan = Object.FindAnyObjectByType<CameraPanZoom>();
            Intro = Object.FindAnyObjectByType<BossIntroDirector>();
            Director.Scenes.Opened += _ => Opened++;
            Director.Scenes.Cancelled += () => Cancelled++;
            Log = new GameObject("RoundP2FrameLog").AddComponent<RoundP2FrameLog>();
            Log.Context = Context;
            Log.Director = Director;
            Log.Intro = Intro;
            Log.Pan = Pan;
            Log.Rig = Object.FindAnyObjectByType<ColonyRigView>();
            var view = Object.FindAnyObjectByType<FocusMomentView>();
            if (view != null)
            {
                Log.Sheet = (GameObject)Get(view, "_root");
                Log.Hud = (List<CanvasGroup>)Get(view, "_hud");
            }

            Context.EnemySpawned.Subscribe(OnSpawned);
        }

        public static EnemyDefinition GravemawDefinition => AssetDatabase.LoadAssetAtPath<EnemyDefinition>(BossPath);

        private void OnSpawned(Enemy enemy)
        {
            var brain = enemy.GetComponent<ContinentBossBrain>();
            if (brain == null)
            {
                return;
            }

            // A pooled boss is the same object: it is listened to once.
            if (brain != Brain)
            {
                brain.SceneBegun += (_, entrance) => ScenesBegun.Add(entrance);
                if (brain.Signature is BurrowSignature burrow)
                {
                    burrow.SurfaceAnnounced += (at, _) => Announced.Add(at);
                }
            }

            Brain = brain;
            Boss = enemy;
            Signature = brain.Signature as BurrowSignature;
            Log.Watch(brain);
        }

        // A copy in memory: no asset on disk is touched. It is kept until Play Mode ends, because the level still uses it.
        private static T Changed<T>(T asset, Action<SerializedObject> change) where T : Object
        {
            T copy = Object.Instantiate(asset);
            copy.hideFlags = HideFlags.DontSave;
            var so = new SerializedObject(copy);
            change(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            return copy;
        }

        /// <summary>Level 20 without its spots and rocks (the return then comes up on the road).</summary>
        public static void NoSpots(SerializedObject level)
        {
            level.FindProperty("_burrowSpots").arraySize = 0;
            level.FindProperty("_burrowRocks").arraySize = 0;
        }

        /// <summary>Level 20 with only its first spot (14), so no spot lies ahead of the first burrow: it hunts.</summary>
        public static void OnlyTheFirstSpot(SerializedObject level)
        {
            level.FindProperty("_burrowSpots").arraySize = 1;
            level.FindProperty("_burrowRocks").arraySize = 1;
        }

        // ---------------------------------------------------------------- waiting

        public static IEnumerator Until(Func<bool> done, string what)
        {
            float end = Time.realtimeSinceStartup + Patience;
            while (!done())
            {
                Assert.Less(Time.realtimeSinceStartup, end, "never: " + what);
                yield return null;
            }
        }

        // One step towards the field, as a player takes it: a line skipped, Deploy pressed, the recon skipped.
        public void StepOn()
        {
            if (Context.Dialogue != null && Context.Dialogue.IsPlaying)
            {
                Context.Dialogue.SkipConversation();
            }
            else if (Context.BriefingPending)
            {
                GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
                if (selected != null && selected.TryGetComponent(out Button deploy))
                {
                    deploy.onClick.Invoke();
                }
            }
            else if (Context.ReconPending)
            {
                Input.Confirm();
            }
        }

        public bool IsLive => !Context.Held && !Context.StoryBusy && !Context.BriefingPending && !Context.ReconPending && Time.timeScale > 0f;

        public IEnumerator SkippingLinesUntil(Func<bool> done, string what) => Until(() =>
        {
            if (done())
            {
                return true;
            }

            StepOn();
            return false;
        }, what);

        // Live, and still live across one whole frame: that frame's LateUpdate may start the level's opening line (ruling 172).
        public IEnumerator Deploy()
        {
            do
            {
                yield return SkippingLinesUntil(() => IsLive, "a live field");
                yield return null;
            }
            while (!IsLive);
        }

        /// <summary>The player's speed: 1, or the third step (two presses) for the cases that only wait.</summary>
        public void Speed(int presses)
        {
            for (int i = 0; i < presses; i++)
            {
                Input.Speed();
            }
        }

        /// <summary>To a speed (1, 2 or 3) with the speed button, pressed only while the field is live (it ignores it otherwise).</summary>
        public IEnumerator ToSpeed(float speed) => SkippingLinesUntil(() =>
        {
            if (Mathf.Approximately(Time.timeScale, speed))
            {
                return true;
            }

            if (IsLive && !Context.InputBlocked)
            {
                Input.Speed();
            }

            return false;
        }, "speed " + speed);

        public IEnumerator UntilAsked(int scenes) => SkippingLinesUntil(() => Director.Scenes.Asked >= scenes, "scene " + scenes);

        /// <summary>
        /// Until the travel scene asked as number <paramref name="scene"/> has been on the screen (in the log) and has given
        /// the game back. Read from the log, so it never passes in the frame the scene is asked, before the director took it.
        /// </summary>
        public IEnumerator UntilLanded(int scene) => Until(() =>
        {
            int asked = Log.Frames.FindIndex(f => f.Asked >= scene);
            return asked >= 0 && Log.Frames.FindIndex(asked, f => f.Focus) >= 0 && !Focus.IsActive && !Context.FocusActive;
        }, "the landing of scene " + scene);

        public IEnumerator UntilState(string state) => SkippingLinesUntil(() => Brain != null && Brain.State == state, "state " + state);

        public bool At(FocusTimeline.Stage stage) => Focus.IsActive && Focus.Stage == stage;

        public IEnumerator UntilStage(FocusTimeline.Stage stage) => Until(() => At(stage), stage.ToString());

        // ---------------------------------------------------------------- the boss

        /// <summary>Straight to its health, so no window, tally or scaling sees it: the bar just under a share.</summary>
        public void LowerBarTo(float share)
        {
            Health health = Boss.Health;
            for (int i = 0; i < 8 && health.BarFraction > share; i++)
            {
                health.TakeDamage((health.BarFraction - share) * (health.Max + health.ArmorMax) + 1f);
            }

            Assert.LessOrEqual(health.BarFraction, share, "the bar did not come down");
            Assert.IsTrue(Boss.IsAlive, "this must not kill it");
        }

        /// <summary>
        /// On its road after its entrance: the first threshold is crossed and the burrow comes due. Its window is closed
        /// by then, so nothing breaks it.
        /// </summary>
        public IEnumerator ToTheFirstBurrow()
        {
            yield return UntilState("Road");
            Assert.IsFalse(Signature.Window.IsOpen, "the window is still open: the bar would break it");
            LowerBarTo(UnderFirstThreshold);
        }

        /// <summary>Its place on its road, as the burrow lays the level's (road covered).</summary>
        public float Progress => Landings.Road.Project(Boss.transform.position, out _);

        /// <summary>
        /// The level's landings laid along the boss's road, made the way its burrow makes them (BurrowSignature.ReadSpots),
        /// so the gates can be read before it comes.
        /// </summary>
        public BurrowLandings Landings
        {
            get
            {
                BurrowPower power = GravemawDefinition.Boss.Burrow;
                _landings ??= new BurrowLandings(Context.Level, power.SpotBesideRoad, power.GateClearance);
                return _landings;
            }
        }

        public static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

        public float Cell => Context.Level.Grid.CellSize;

        /// <summary>Where the carried rise out of a known landing puts it down: the end of the rise clip.</summary>
        public Vector3 RiseEnd(BurrowLanding landing)
        {
            BossClip up = BossClip.Of(Brain.GetComponent<EnemyView>(), ModelClipRole.SurfaceThrow, Brain.Boss.MechanicClipRate);
            return BurrowRise.At(landing, Landings.Road, up.Anchor, up.Forward).CarriedTo(up.Forward);
        }

        /// <summary>The length of the Gravemaw's rise clip (SurfaceThrow), in its own clip seconds.</summary>
        public static float RiseClipLength
        {
            get
            {
                EnemyDefinition boss = GravemawDefinition;
                return boss.Art.Clips[boss.Art.IndexOf(ModelClipRole.SurfaceThrow)].Length;
            }
        }

        /// <summary>Two frames of the scene's clock (its longest step is 0.1 s) in clip seconds: the view's clip starts a frame after the act's.</summary>
        public static float TwoSceneSteps => 2f * 0.1f * GravemawDefinition.Boss.MechanicClipRate;

        /// <summary>The level's return landing (the entrance comes up there).</summary>
        public BurrowLanding ReturnLanding
        {
            get
            {
                Assert.IsTrue(Landings.TryReturn(Brain.Boss.Burrow.ReturnToRoadShare, out BurrowLanding landing), "no return landing");
                return landing;
            }
        }

        /// <summary>The landing of the spot nearest a point (an announced spot).</summary>
        public BurrowLanding LandingAt(Vector3 spot)
        {
            BurrowLanding best = default;
            float nearest = float.PositiveInfinity;
            foreach (BurrowLanding landing in Landings.All)
            {
                float d = Flat(landing.SpotPoint, spot);
                if (d < nearest)
                {
                    nearest = d;
                    best = landing;
                }
            }

            return best;
        }

        // ---------------------------------------------------------------- the field

        /// <summary>The gates of the boss's road, standing or fallen, ordered along it.</summary>
        // TEST FIX (ruling 185): the same rule as the game's burrow cap (BurrowSignature.NextStandingGate, BurrowLandings):
        // a blockade is a gate of his road when its cell lies within SpotBesideRoad cells of it, at its cell's projection.
        // Projecting every blockade's position put a side-road gate first (level 20: (18,6) at 6.5, 11.7 cells off).
        public List<Tower> Gates()
        {
            float beside = GravemawDefinition.Boss.Burrow.SpotBesideRoad * Cell;
            var gates = new List<Tower>();
            for (int i = 0; i < Context.Structures.Count; i++)
            {
                if (Context.Structures[i] is Tower gate && gate.Definition.BlocksGroundEnemies && !gate.IsBase && GateOffset(gate) <= beside)
                {
                    gates.Add(gate);
                }
            }

            gates.Sort((a, b) => GateProgress(a).CompareTo(GateProgress(b)));
            return gates;
        }

        // TEST FIX (ruling 185): at its cell, as the game takes it.
        public float GateProgress(Tower gate) => Landings.Road.Project(GateCell(gate), out _);

        private float GateOffset(Tower gate)
        {
            Landings.Road.Project(GateCell(gate), out float off);
            return off;
        }

        private Vector3 GateCell(Tower gate) => Context.Level.Grid.CellToWorld(Context.Level.Grid.WorldToCell(gate.Position));

        public static void Wreck(Tower gate)
        {
            for (int i = 0; i < 1000 && gate.IsAlive; i++)
            {
                gate.TakeDamage(gate.Health.Max);
            }

            Assert.IsFalse(gate.IsAlive, "the gate did not fall");
        }

        /// <summary>
        /// A sky gun (it never shoots the boss, so the bar stays where the test puts it) built as a player builds one, on
        /// the free cell beside its road nearest a place on the road, between one and a half and three cells off it.
        /// </summary>
        public Tower PlantGun(float roadAt)
        {
            var placement = Object.FindAnyObjectByType<PlacementController>();
            Type type = typeof(PlacementController);
            MethodInfo canBuild = type.GetMethod("CanBuildTower", Hidden);
            GridMap grid = Context.Level.Grid;
            Vector2Int best = new Vector2Int(-1, -1);
            float bestScore = float.PositiveInfinity;
            for (int x = 0; x < grid.Size.x; x++)
            {
                for (int y = 0; y < grid.Size.y; y++)
                {
                    var cell = new Vector2Int(x, y);
                    float at = Landings.Road.Project(grid.CellToWorld(cell), out float off);
                    if (off < 1.5f * Cell || off > 3f * Cell || !(bool)canBuild.Invoke(placement, new object[] { cell }))
                    {
                        continue;
                    }

                    float score = Mathf.Abs(at - roadAt);
                    if (score < bestScore)
                    {
                        bestScore = score;
                        best = cell;
                    }
                }
            }

            Assert.Less(bestScore, 1.5f, "no free cell beside the road there");
            var gun = AssetDatabase.LoadAssetAtPath<TowerDefinition>(SkyGunPath);
            Assert.AreEqual(TargetLayers.Air, gun.Targets, "the planted gun must never shoot the boss");
            Context.Wallet.Add(gun.BuildCost);
            Context.SelectedPlacedTower = null;
            type.GetField("_cursor", Hidden).SetValue(placement, best);
            Context.SelectTower(gun);
            type.GetMethod("TryPlace", Hidden).Invoke(placement, null);
            var placed = (Dictionary<Vector2Int, Tower>)type.GetField("_towers", Hidden).GetValue(placement);
            Assert.IsTrue(placed.TryGetValue(best, out Tower tower), "the gun was not built");
            Context.SelectTower(null);
            Context.Mode = PlacementMode.Browsing;
            return tower;
        }

        /// <summary>The gun hurt the boss most (its tally, as the game's own hits add to it).</summary>
        public void Hurt(Tower gun, float damage)
        {
            object tally = Brain.GetType().GetProperty("Tally", Hidden).GetValue(Brain);
            tally.GetType().GetMethod("Add").Invoke(tally, new object[] { gun, damage });
        }

        /// <summary>The travel scene under way (the boss's own), or null.</summary>
        public BossTravelScene Travel => (BossTravelScene)Get(Director.Scenes, "_travel");

        public static object Get(object owner, string field)
        {
            for (Type t = owner.GetType(); t != null; t = t.BaseType)
            {
                FieldInfo info = t.GetField(field, Hidden | BindingFlags.DeclaredOnly);
                if (info != null)
                {
                    return info.GetValue(owner);
                }
            }

            Assert.Fail("no field " + field);
            return null;
        }

        public static void Set(object owner, string field, object value)
        {
            for (Type t = owner.GetType(); t != null; t = t.BaseType)
            {
                FieldInfo info = t.GetField(field, Hidden | BindingFlags.DeclaredOnly);
                if (info != null)
                {
                    info.SetValue(owner, value);
                    return;
                }
            }

            Assert.Fail("no field " + field);
        }

        /// <summary>No crack line of the boss is left open: each one has started to cool away, or is gone.</summary>
        public static int OpenCracks()
        {
            int open = 0;
            foreach (CrackLineView line in Object.FindObjectsByType<CrackLineView>())
            {
                open += (float)Get(line, "_fade") < 0f ? 1 : 0;
            }

            return open;
        }

        // ---------------------------------------------------------------- reading the log

        /// <summary>The first logged frame of scene <paramref name="scene"/> (the frame it was asked in).</summary>
        public int FirstOf(int scene)
        {
            int first = Log.Frames.FindIndex(f => f.Asked >= scene);
            Assert.GreaterOrEqual(first, 0, "scene " + scene + " is not in the log");
            return first;
        }

        /// <summary>The first frame of the scene's own hold from a frame on (another hold, a line, may have held the game first).</summary>
        public int SceneStart(int from)
        {
            int start = Log.Frames.FindIndex(from, f => f.Focus);
            Assert.GreaterOrEqual(start, 0, "no scene after frame " + from);
            return start;
        }

        /// <summary>The player's speed before a frame: the last live frame's time scale.</summary>
        public float SpeedBefore(int frame)
        {
            int live = Log.Frames.FindLastIndex(frame, f => f.Scale > 0f);
            Assert.GreaterOrEqual(live, 0, "never live before frame " + frame);
            return Log.Frames[live].Scale;
        }

        /// <summary>The first live frame after a frame: the one the game is given back in.</summary>
        public int FirstLiveAfter(int from)
        {
            int live = Log.Frames.FindIndex(from + 1, f => f.Scale > 0f);
            Assert.GreaterOrEqual(live, 0, "never live again after frame " + from);
            return live;
        }
    }
}
