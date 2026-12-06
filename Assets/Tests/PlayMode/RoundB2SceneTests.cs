using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Game.Bosses;
using Game.Core;
using Game.Enemies;
using Game.Levels;
using Game.Platform;
using Game.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    /// <summary>
    /// Round B2 (rulings 124 q3, 168 and 169): the cases M8p left unwritten, with the real briefing, recon, HUD, story,
    /// focus director and boss, as <see cref="RoundM8pSceneTests"/> starts them (its start is copied, not shared, so
    /// that class stays as it was frozen). Only in a worker copy (<see cref="SaveGuard"/>). The boss cases need
    /// BossSceneData.Apply() first. The span case plays level 19, the only level with a span that falls as a moment.
    /// </summary>
    public sealed class RoundB2SceneTests
    {
        private const string LevelPath = "Assets/_Project/Data/Levels/Level_C1_20.asset";
        private const string SpanLevelPath = "Assets/_Project/Data/Levels/Level_C1_19.asset";
        private const string BossPath = "Assets/_Project/Data/Enemies/Gravemaw.asset";
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private const float Patience = 180f;
        private const int Seed = 1;
        private const float Near = 1e-3f;

        private sealed class PressInput : IInputProvider
        {
            public Vector2 CursorMove => Vector2.zero;
            public Vector2 CameraPan => Vector2.zero;
            public float CameraZoom => 0f;
            public Vector2 PointerPosition => Vector2.zero;
            public bool OverviewHeld { get; set; }
            public bool FromPointer => false;
            public InputDeviceKind ActiveDevice => InputDeviceKind.Gamepad;

            public event Action Confirmed;
            public event Action Cancelled { add { } remove { } }
            public event Action PauseToggled { add { } remove { } }
            public event Action SpeedToggled { add { } remove { } }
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

            public void Dispose()
            {
            }
        }

        private readonly List<string> _told = new List<string>();
        private IInputProvider _original;
        private PressInput _input;
        private LevelContext _context;
        private BossDirector _director;
        private FocusDirector _focus;
        private int _problems;

        [OneTimeSetUp]
        public void OnlyInAWorkerCopy() => SaveGuard.AssertIsolated();

        // TEST FIX (ruling 196): these cases are about the entrance under the colony rig; see GravemawArrival.
        [SetUp]
        public void EnterUnderTheRig() => GravemawArrival.UseTheRig();

        [TearDown]
        public void EnterAsItsDataSays() => GravemawArrival.Restore();

        [SetUp]
        public void CountProblems()
        {
            _problems = 0;
            Application.logMessageReceived += OnLog;
        }

        [TearDown]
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

        // Plain Log lines are the game's own diagnostics (the placement hunt's "confirm ignored" among them): only a
        // warning or worse counts (ruling 172).
        private void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Warning || type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                _problems++;
            }
        }

        // ---------------------------------------------------------------- the real start (as RoundM8pSceneTests)

        private IEnumerator Load(string levelPath = LevelPath, Action<SerializedObject> change = null, bool arenaWaves = true)
        {
            SaveGuard.AssertIsolated();
            _told.Clear();
            SceneManager.LoadScene(SceneNames.Boot);
            yield return null;
            yield return null;
            SaveGuard.UseMemoryProgress();
            _original = Services.Get<IInputProvider>();
            _input = new PressInput();
            Services.Register<IInputProvider>(_input);
            var catalog = Services.Get<CampaignCatalog>();
            WaveDefinition[] waves = null;
            if (arenaWaves)
            {
                waves = new List<WaveDefinition>(catalog.BossArena.WavesFor(AssetDatabase.LoadAssetAtPath<EnemyDefinition>(BossPath))).ToArray();
            }

            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(levelPath);
            Services.Register(new LevelSession(change == null ? level : Changed(level, change), catalog.Difficulties[1], true, null, waves,
                arenaWaves ? catalog.BossArena.StartingMoney : -1, Seed));
            SceneManager.LoadScene(SceneNames.Level);
            yield return Until(() => Services.TryGet(out _context) && _context.Focus != null && Object.FindAnyObjectByType<CodexView>() != null, "the level");
            _director = Object.FindAnyObjectByType<BossDirector>();
            _focus = _context.Focus;
            _focus.ActiveChanged += on => _told.Add(on ? "on" : "off");
        }

        private static T Changed<T>(T asset, Action<SerializedObject> change) where T : Object
        {
            T copy = Object.Instantiate(asset);
            copy.hideFlags = HideFlags.DontSave;
            var so = new SerializedObject(copy);
            change(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            return copy;
        }

        // Level 20's own cameo event, in the first wave and right away (as RoundM8pSceneTests.CameoAtOnce).
        private static void CameoAtOnce(SerializedObject level)
        {
            // TEST FIX (ruling 198 c): the level's data lost its cameo; the case puts it back in its own copy of the level.
            Level20Cameo.Ensure(level);
            SerializedProperty events = level.FindProperty("_events");
            for (int i = 0; i < events.arraySize; i++)
            {
                SerializedProperty each = events.GetArrayElementAtIndex(i);
                if (each.FindPropertyRelative("_kind").intValue == (int)LevelEventKind.BossCameo)
                {
                    each.FindPropertyRelative("_fromWave").intValue = 1;
                    each.FindPropertyRelative("_toWave").intValue = 1;
                    each.FindPropertyRelative("_delay").floatValue = 0f;
                    each.FindPropertyRelative("_seconds").floatValue = 1f;
                }
            }
        }

        private void StepOn()
        {
            if (_context.Dialogue.IsPlaying)
            {
                _context.Dialogue.SkipConversation();
            }
            else if (_context.BriefingPending)
            {
                GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
                if (selected != null && selected.TryGetComponent(out Button deploy))
                {
                    deploy.onClick.Invoke();
                }
            }
            else if (_context.ReconPending)
            {
                _input.Confirm();
            }
        }

        private bool IsLive => !_context.Held && !_context.StoryBusy && !_context.BriefingPending && !_context.ReconPending && Time.timeScale > 0f;

        private static IEnumerator Until(Func<bool> done, string what)
        {
            float end = Time.realtimeSinceStartup + Patience;
            while (!done())
            {
                Assert.Less(Time.realtimeSinceStartup, end, "never: " + what);
                yield return null;
            }
        }

        private IEnumerator SkippingLinesUntil(Func<bool> done, string what) => Until(() =>
        {
            if (done())
            {
                return true;
            }

            StepOn();
            return false;
        }, what);

        // Live, and still live across one whole frame: that frame's LateUpdate may start the level's opening line, which
        // takes the hold (ruling 172). Such a line is skipped as a player would, and the field is waited for again.
        private IEnumerator Deploy()
        {
            do
            {
                yield return SkippingLinesUntil(() => IsLive, "a live field");
                yield return null;
            }
            while (!IsLive);
        }

        private IEnumerator UntilFree() => Until(() => !_focus.IsActive && !_context.FocusActive && !_context.Held, "the game's own clock");

        private FocusMoment Moment(string name) => new FocusMoment(Vector3.zero, 0.6f, () => _told.Add(name + " started"), () => _told.Add(name + " finished"));

        private static object Get(object owner, string field) => owner.GetType().GetField(field, Hidden | BindingFlags.Public).GetValue(owner);

        // ---------------------------------------------------------------- the cases

        // Catches a HUD that flashes between two scenes: the bars sliding out and in, the sheet off, or a HUD panel
        // visible in any frame from the first scene's start to the second's end (M8p: "not written").
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator TwoScenesInARow_TheHudBarsNeverShow()
        {
            yield return Load();
            yield return Deploy();
            var view = Object.FindAnyObjectByType<FocusMomentView>();
            var log = new GameObject("HudFrameLog").AddComponent<HudFrameLog>();
            log.Context = _context;
            log.Sheet = (GameObject)Get(view, "_root");
            log.Top = (RectTransform)Get(view, "_top");
            log.Bottom = (RectTransform)Get(view, "_bottom");
            log.Hud = (List<CanvasGroup>)Get(view, "_hud");
            Assert.Greater(log.Hud.Count, 0, "no HUD panel to hide: this proves nothing");
            int aFinished = -1;
            int bStarted = -1;
            _focus.ShowNow(new FocusMoment(Vector3.zero, 0.6f, () => _told.Add("a started"), () => aFinished = log.Frames.Count));
            _focus.ShowNow(new FocusMoment(Vector3.zero, 0.6f, () => bStarted = log.Frames.Count, () => _told.Add("b finished")));
            yield return Until(() => _told.Contains("b finished"), "both scenes");
            yield return UntilFree();
            yield return null;

            Assert.GreaterOrEqual(aFinished, 0);
            Assert.Greater(bStarted, aFinished);
            int first = log.Frames.FindIndex(f => f.Focus);
            int last = log.Frames.FindLastIndex(f => f.Focus);
            Assert.GreaterOrEqual(first, 0, "no scene was seen");
            for (int i = first; i <= last; i++)
            {
                HudFrameLog.Entry frame = log.Frames[i];
                Assert.IsTrue(frame.Focus, $"frame {i}: the scene let go between the two");
                Assert.IsTrue(frame.Sheet, $"frame {i}: the bars and the sheet were gone");
                Assert.AreEqual(0f, frame.MaxHudAlpha, $"frame {i}: a HUD panel showed");
            }

            for (int i = aFinished; i <= bStarted && i < log.Frames.Count; i++)
            {
                Assert.AreEqual(0f, log.Frames[i].TopBar, Near, $"frame {i}: the top bar moved between the two");
                Assert.AreEqual(0f, log.Frames[i].BottomBar, Near, $"frame {i}: the bottom bar moved between the two");
            }

            HudFrameLog.Entry after = log.Frames[log.Frames.Count - 1];
            Assert.IsFalse(after.Sheet, "the bars stayed");
            Assert.AreEqual(1f, after.MaxHudAlpha, "the HUD did not come back");
            CollectionAssert.AreEqual(new[] { "on", "a started", "b finished", "off" }, _told);
        }

        // Catches an overview that a scene loses or leaves on: held when a scene comes, it eases back first, never shows
        // in the scene, comes back while still held, and on letting go the camera is where it was (ruling 124 q3).
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator AnOverviewHeldDuringAScene_IsKeptAndGivenBack()
        {
            yield return Load();
            yield return Deploy();
            var pan = Object.FindAnyObjectByType<CameraPanZoom>();
            _input.OverviewHeld = true;
            yield return Until(() => _context.OverviewActive, "the overview");
            // The play view the overview returns to: its start stops any glide, and the play view stays put under it.
            Vector3 focus = pan.Focus;
            float zoom = pan.Zoom;
            yield return null;
            _focus.ShowNow(Moment("a"));
            yield return Until(() =>
            {
                Assert.IsFalse(_focus.IsActive && _focus.Stage == FocusTimeline.Stage.Showing && pan.InOverview, "the overview over the scene");
                return _told.Contains("a finished");
            }, "the scene");
            yield return UntilFree();
            yield return Until(() => _context.OverviewActive, "the overview again, still held");
            _input.OverviewHeld = false;
            yield return Until(() => !pan.InOverview && !_context.OverviewActive, "back from the overview");
            Assert.AreEqual(focus.x, pan.Focus.x, Near, "not where it was");
            Assert.AreEqual(focus.z, pan.Focus.z, Near, "not where it was");
            Assert.AreEqual(zoom, pan.Zoom, Near, "not the zoom it had");
            CollectionAssert.AreEqual(new[] { "on", "a started", "a finished", "off" }, _told);
        }

        // Catches a span's fall that is lost, or plays over a boss's moment: asked for while an urgent moment plays, it
        // waits for it and for a live field, then plays and lets go. Only its trigger is called directly (the road
        // closing at wave 35); the span, its moment and its fall are the game's own (ruling 124 q3).
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator AFocusMomentFromAFallingSpan_WaitsAndPlays()
        {
            yield return Load(SpanLevelPath, arenaWaves: false);
            yield return Deploy();
            var spans = Object.FindAnyObjectByType<RouteSpanView>();
            object falling = null;
            foreach (object span in (IList)Get(spans, "_spans"))
            {
                if (((RoadSpan)Get(span, "Data")).Focus)
                {
                    falling = span;
                }
            }

            Assert.IsNotNull(falling, "no span that falls as a moment: this proves nothing");
            int countBefore = _focus.Count;
            int countAtRiseEnd = -1;
            _focus.ShowNow(new FocusMoment(Vector3.zero, 0.6f, () => _told.Add("rise started"), () =>
            {
                _told.Add("rise finished");
                countAtRiseEnd = _focus.Count;
            }));
            typeof(RouteSpanView).GetMethod("OnRouteChanged", Hidden).Invoke(spans, new[] { Get(falling, "Window"), (object)false });
            Assert.IsNotNull(Get(spans, "_fall"), "the span asked for no moment");
            yield return SkippingLinesUntil(() => _focus.Count >= countBefore + 2, "the span's moment");
            Assert.AreEqual(countBefore + 1, countAtRiseEnd, "the span's moment began before the rise had ended");
            yield return SkippingLinesUntil(() => Get(spans, "_fall") == null, "the end of the span's moment");
            yield return UntilFree();
            Assert.IsTrue((bool)Get(falling, "Down"), "the span did not fall");
            Assert.AreEqual(countBefore + 2, _focus.Count);
            CollectionAssert.AreEqual(new[] { "on", "rise started", "rise finished" }, _told.GetRange(0, 3));
            Assert.AreEqual("off", _told[_told.Count - 1]);
        }

        // Catches a wave called in over the first meeting's intro (ruling 116: the intro unchanged; round 73's block).
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator AnEarlyWaveCall_DuringTheIntro_IsBlocked()
        {
            yield return Load();
            yield return Deploy();
            var intro = Object.FindAnyObjectByType<BossIntroDirector>();
            yield return SkippingLinesUntil(() => _director.Scenes.Asked >= 1, "the entrance");
            yield return Until(() => intro.InBeat, "the intro");
            int started = 0;
            int early = 0;
            Action onStarted = () => started++;
            Action<int> onEarly = _ => early++;
            _context.WaveStarted.Subscribe(onStarted);
            _context.WaveCalledEarly.Subscribe(onEarly);
            try
            {
                _context.CallWaveRequested.Raise();
                Assert.AreEqual(WaveCallBlock.BeatPlaying, _context.WaveCallBlock);
                yield return null;
                Assert.AreEqual(0, started, "a wave came in over the intro");
                Assert.AreEqual(0, early);
                Assert.IsTrue(intro.InBeat, "the call ended the intro");
                Assert.IsTrue(_context.WaveCallHeld);
            }
            finally
            {
                _context.WaveStarted.Unsubscribe(onStarted);
                _context.WaveCalledEarly.Unsubscribe(onEarly);
            }

            yield return Until(() => !intro.InBeat, "the end of the intro");
        }

        // Catches F3's new pieces outliving the level: the rise's rock is left while it settles (its rubble showing),
        // and nothing of it, nor an error, stays behind.
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator TheLevelIsLeft_WhileTheRisesRockSettles_NothingStays()
        {
            yield return Load(change: CameoAtOnce);
            BurrowSpotView spots = _director.Spots;
            yield return SkippingLinesUntil(() => Get(spots, "_behind") != null && Get(spots, "_cameoWay") != null, "the rise's rock behind the body");
            yield return SkippingLinesUntil(() => Get(spots, "_settling") != null, "the rise's rock settling");
            var rubble = (Transform)Get(spots, "_rubble");
            Assert.IsTrue(rubble.gameObject.activeInHierarchy);
            SceneManager.LoadScene(SceneNames.Boot);
            yield return null;
            yield return null;
            SaveGuard.UseMemoryProgress();
            Assert.IsTrue(spots == null, "the burrow view outlived the level");
            Assert.IsTrue(rubble == null, "the rubble outlived the level");
            Assert.IsNull(GameObject.Find("CameoRubble"));
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(0, _problems, "a warning, error, exception or assert was logged");
        }
    }
}
