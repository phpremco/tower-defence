using System;
using System.Collections;
using System.Collections.Generic;
using Game.Bosses;
using Game.Core;
using Game.Levels;
using Game.Platform;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    /// <summary>
    /// Round M8o: how scenes of the moment begin, wait, stack and end, in the practice arena (which marks nothing as
    /// seen). PlayMode, because the hold, the camera and the order of the LateUpdates are real there. The arena has no
    /// focus director of its own, so each test adds one with an input it presses itself: Esc, B and the right mouse
    /// button all arrive as that one Cancelled event. The real devices, the Skip button, the Codex, a queued line and
    /// the HUD need a normal level start (PLAN.md, section 6).
    /// </summary>
    public sealed class RoundM8oLifecycleTests
    {
        private const float Shown = 0.6f;
        private const float Patience = 60f;

        private sealed class CancelInput : IInputProvider
        {
            public Vector2 CursorMove => Vector2.zero;
            public Vector2 CameraPan => Vector2.zero;
            public float CameraZoom => 0f;
            public Vector2 PointerPosition => Vector2.zero;
            public bool OverviewHeld => false;
            public bool FromPointer => false;

            public event Action Confirmed { add { } remove { } }
            public event Action Cancelled;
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
            public InputDeviceKind ActiveDevice => InputDeviceKind.KeyboardMouse;

            public string PromptFor(GameAction action) => string.Empty;

            public string PromptFor(GameAction action, InputDeviceKind device) => string.Empty;

            public void Cancel() => Cancelled?.Invoke();

            public void Dispose()
            {
            }
        }

        private readonly BossArenaHarness _arena = new BossArenaHarness();
        private readonly List<string> _told = new List<string>();
        private CancelInput _input;
        private FocusDirector _focus;
        private TimeController _time;
        private LevelContext Context => _arena.Context;

        private IEnumerator Load()
        {
            // Ruling 121: the arena loads the Boot scene, which opens the save of this copy.
            SaveGuard.AssertIsolated();
            _told.Clear();
            yield return _arena.Load("Gravemaw");
            Assert.IsNull(Context.Focus, "a start without a briefing has no focus director, so no scenes");
            _time = Object.FindAnyObjectByType<TimeController>();
            _input = new CancelInput();
            _focus = new GameObject("TestFocus").AddComponent<FocusDirector>();
            _focus.Initialize(Context, Object.FindAnyObjectByType<CameraPanZoom>(), _time, _input);
            _focus.ActiveChanged += on => _told.Add(on ? "on" : "off");
        }

        [TearDown]
        public void RestoreClock() => Time.timeScale = 1f;

        // TEST FIX (ruling 196): these cases are about the entrance under the colony rig; see GravemawArrival.
        [SetUp]
        public void EnterUnderTheRig() => GravemawArrival.UseTheRig();

        [TearDown]
        public void EnterAsItsDataSays() => GravemawArrival.Restore();

        private FocusMoment Moment(string name, Func<bool> stillValid = null) => new FocusMoment(
            Vector3.zero, Shown, () => _told.Add(name + " started"), () => _told.Add(name + " finished"), stillValid, () => _told.Add(name + " dropped"));

        private IEnumerator Until(Func<bool> done, string what)
        {
            float end = Time.realtimeSinceStartup + Patience;
            while (!done())
            {
                Assert.Less(Time.realtimeSinceStartup, end, "never: " + what);
                yield return null;
            }
        }

        private IEnumerator UntilOver() => Until(() => !_focus.IsActive && !Context.FocusActive && !Context.Held, "the end of the scene");

        private IEnumerator UntilStage(FocusTimeline.Stage stage) => Until(() => _focus.Stage == stage, stage.ToString());

        // Skip as Esc, B and the right mouse button do it. Not red on M8m's draft: a regression check.
        [UnityTest]
        public IEnumerator ASkipInAnyStage_GivesBackTheHoldAndThePlayersSpeed(
            [Values(FocusTimeline.Stage.GlidingThere, FocusTimeline.Stage.Showing, FocusTimeline.Stage.GlidingBack)] FocusTimeline.Stage stage,
            [Values(0, 1, 2)] int speedSteps)
        {
            yield return Load();
            for (int i = 0; i < speedSteps; i++)
            {
                _time.CycleSpeed();
            }

            float speed = Time.timeScale;
            Assert.Greater(speed, 0f);
            _focus.ShowNow(Moment("a"));
            yield return UntilStage(stage);
            Assert.AreEqual(0f, Time.timeScale);
            _time.CycleSpeed();
            _input.Cancel();
            yield return UntilOver();
            Assert.AreEqual(speed, Time.timeScale, "the speed button does nothing under a hold");
            Assert.AreEqual(stage != FocusTimeline.Stage.GlidingThere, _told.Contains("a started"));
            Assert.AreEqual(1, _told.FindAll(t => t == "a finished").Count);
        }

        // Red on M8m's draft: "off" and "on" came between the two.
        [UnityTest]
        public IEnumerator TwoScenes_AreShownInOrder_UnderOneHold_WithoutAFlashOfTheHud()
        {
            yield return Load();
            _focus.ShowNow(Moment("a"));
            _focus.ShowNow(Moment("b"));
            yield return null;
            while (!_told.Contains("b finished"))
            {
                Assert.AreEqual(0f, Time.timeScale, "a live frame between the two");
                yield return null;
            }

            yield return UntilOver();
            CollectionAssert.AreEqual(new[] { "on", "a started", "a finished", "b started", "b finished", "off" }, _told);
        }

        // Red on M8m's draft: nothing told it was dropped, so its rock stayed raised.
        [UnityTest]
        public IEnumerator ASceneThatIsGoneBeforeItsTurn_IsDropped_AndNothingStaysHeld()
        {
            yield return Load();
            bool there = true;
            _focus.ShowNow(Moment("a"));
            _focus.ShowNow(Moment("b", () => there));
            yield return UntilStage(FocusTimeline.Stage.Showing);
            there = false;
            yield return UntilOver();
            CollectionAssert.AreEqual(new[] { "on", "a started", "a finished", "b dropped", "off" }, _told);
        }

        // Red on M8m's draft for the glide there: a moment under way was never asked again.
        [UnityTest]
        public IEnumerator ASceneThatIsGoneWhileItPlays_IsCutShort(
            [Values(FocusTimeline.Stage.GlidingThere, FocusTimeline.Stage.Showing, FocusTimeline.Stage.GlidingBack)] FocusTimeline.Stage stage)
        {
            yield return Load();
            bool there = true;
            _focus.ShowNow(Moment("a", () => there));
            yield return UntilStage(stage);
            there = false;
            yield return UntilOver();
            Assert.AreEqual(stage != FocusTimeline.Stage.GlidingThere, _told.Contains("a started"));
            Assert.AreEqual(1, _told.FindAll(t => t == "a finished").Count);
        }

        // One owner stands for each panel that can hold the game; the real panels are in PLAN.md. Not red on M8m's draft.
        [UnityTest]
        public IEnumerator UnderAnotherHold_ItHoldsAtOnce_WaitsForThatOne_AndLeavesItAlone()
        {
            yield return Load();
            object panel = new object();
            _time.Hold(panel);
            _focus.ShowNow(Moment("a"));
            yield return null;
            yield return null;
            Assert.IsFalse(_focus.IsActive, "started under another hold");
            _time.Release(panel);
            Assert.AreEqual(0f, Time.timeScale, "a live frame before the scene");
            yield return UntilStage(FocusTimeline.Stage.Showing);
            _time.Hold(panel);
            yield return Until(() => !_focus.IsActive, "the end of the scene");
            Assert.AreEqual(0f, Time.timeScale, "the panel's hold went with the scene's");
            _time.Release(panel);
            Assert.Greater(Time.timeScale, 0f);
        }

        // Not red on M8m's draft: a regression check.
        [UnityTest]
        public IEnumerator SlowMotion_NeverKeepsItWaiting()
        {
            yield return Load();
            _time.SlowDown(this, 0.25f);
            _focus.ShowNow(Moment("a"));
            yield return UntilStage(FocusTimeline.Stage.Showing);
            _time.EndSlowDown(this);
            yield return UntilOver();
        }

        // Not red on M8m's draft: a regression check.
        [UnityTest]
        public IEnumerator APause_FreezesIt_IgnoresTheSkip_AndLetsItGoOn()
        {
            yield return Load();
            _focus.ShowNow(Moment("a"));
            yield return UntilStage(FocusTimeline.Stage.Showing);
            _time.TogglePause();
            yield return null;
            _input.Cancel();
            yield return new WaitForSecondsRealtime(Shown * 2f);
            Assert.AreEqual(FocusTimeline.Stage.Showing, _focus.Stage);
            _time.TogglePause();
            _input.Cancel();
            yield return null;
            Assert.AreEqual(FocusTimeline.Stage.Showing, _focus.Stage, "the press that closes the menu skipped the scene");
            yield return UntilOver();
        }

        // Waiting and playing. Red on M8m's draft: the scene that plays was not cut short, and nothing was told it was dropped.
        [UnityTest]
        public IEnumerator WonOrLost_EndsWhatPlaysAndWhatWaits([Values(LevelOutcome.Won, LevelOutcome.Lost)] LevelOutcome outcome)
        {
            yield return Load();
            _focus.ShowNow(Moment("a", () => Context.Outcome == LevelOutcome.Running));
            _focus.ShowNow(Moment("b"));
            yield return UntilStage(FocusTimeline.Stage.Showing);
            Context.Outcome = outcome;
            float clock = Time.timeScale;
            yield return UntilOver();
            Assert.AreEqual(clock, Time.timeScale, "the result screen owns the clock");
            CollectionAssert.Contains(_told, "b dropped");
            _focus.ShowNow(Moment("c"));
            CollectionAssert.Contains(_told, "c dropped");
            Assert.IsFalse(Context.Held);
        }

        // Red on M8m's draft: its handlers stayed on the boss, and its scene had no owner left to end it.
        [UnityTest]
        public IEnumerator TheScenesComponentIsDestroyed_TheGameGoesOn()
        {
            yield return Load();
            BossRiseScenes scenes = Object.FindAnyObjectByType<BossDirector>().Scenes;
            yield return UntilFirstScene(scenes);
            yield return UntilStage(FocusTimeline.Stage.Showing);
            Object.Destroy(scenes);
            yield return UntilOver();
            LogAssert.NoUnexpectedReceived();
        }

        // Not red on M8m's draft: a regression check.
        [UnityTest]
        public IEnumerator WithoutAFocusDirector_TheGroundOpensAtOnce_AndNothingIsHeld()
        {
            yield return Load();
            Object.Destroy(_focus.gameObject);
            Context.Focus = null;
            BossRiseScenes scenes = Object.FindAnyObjectByType<BossDirector>().Scenes;
            int opened = 0;
            scenes.Opened += _ => opened++;
            yield return Until(() => opened > 0, "the first rise");
            Assert.AreEqual(0, scenes.Asked);
            Assert.IsFalse(Context.Held);
            Assert.Greater(Time.timeScale, 0f);
        }

        // The arena's first wave brings the boss by itself; at the highest speed it does not take long.
        private IEnumerator UntilFirstScene(BossRiseScenes scenes)
        {
            _time.CycleSpeed();
            _time.CycleSpeed();
            yield return Until(() => scenes.Asked > 0, "the first rise");
        }
    }
}
