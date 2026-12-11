using System;
using System.Collections;
using System.Collections.Generic;
using Game.Bosses;
using Game.Core;
using Game.Enemies;
using Game.Levels;
using Game.Towers;
using Game.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    /// <summary>
    /// S5 round P2 (rulings 178 and 180, PLAN rP2 section 7, addendum rB5 section 3): the Gravemaw's entrance is one fluid
    /// held scene, from the break-out to the frame it stands on its road, with the boss on the scene's clock and live
    /// play from that frame. Round B9 (ruling 193): only the entrance is a held scene; the burrows of its fight play live
    /// (<see cref="RoundB9FightTests"/>), so the cases about a burrow's held scene went. Level 20 with the arena's waves and the real
    /// briefing, recon, HUD, story, Codex and focus director (<see cref="RoundP2Field"/>). Any button is pressed through
    /// <see cref="FocusDirector.SkipByButton"/>, the view's own entry; a real device is not covered. Only in a worker copy.
    /// </summary>
    public sealed class RoundP2EntranceTests
    {
        private const float Lethal = 1e9f;
        private const float Near = 1e-3f;
        private const float StillLimit = 0.25f;
        private const float LiveWithin = 1f;
        private const float SpeedShare = 0.1f;
        private const float GlidePress = 0.55f;
        private const float GuardPress = 0.45f;
        private const int PauseFrames = 60;

        // The 1x length of the entrance, measured by the 1x case of AtEverySpeed, which runs before its 2x and 3x cases.
        private static float s_lengthAt1x = -1f;

        private readonly RoundP2Field _f = new RoundP2Field();

        private List<RoundP2FrameLog.Entry> Frames => _f.Log.Frames;

        [OneTimeSetUp]
        public void OnlyInAWorkerCopy() => SaveGuard.AssertIsolated();

        // TEST FIX (ruling 196): these cases are about the entrance under the colony rig; see GravemawArrival.
        [SetUp]
        public void EnterUnderTheRig() => GravemawArrival.UseTheRig();

        [TearDown]
        public void EnterAsItsDataSays() => GravemawArrival.Restore();

        [SetUp]
        public void CountProblems() => _f.CountProblems();

        [TearDown]
        public void CleanUp() => _f.CleanUp();

        // ---------------------------------------------------------------- helpers

        // Deployed at a speed (presses of the speed button), then until the entrance is asked for.
        private IEnumerator ToTheEntrance(int speedPresses)
        {
            yield return _f.Deploy();
            _f.Speed(speedPresses);
            yield return _f.UntilAsked(1);
        }

        // The entrance shown whole, and one more frame so the landing frame is in the log.
        private IEnumerator ThroughTheEntrance(int speedPresses)
        {
            yield return ToTheEntrance(speedPresses);
            yield return _f.UntilLanded(1);
            yield return null;
        }

        private static void Kill(Enemy boss)
        {
            boss.Health.TakeDamage(Lethal);
            Assert.IsFalse(boss.IsAlive, "this must kill it, or the test proves nothing");
        }

        // The kill queues the boss's defeat line: the scene's own end is waited for without a press, then lines are skipped.
        private IEnumerator UntilFreeAfterTheKill()
        {
            yield return RoundP2Field.Until(() => !_f.Focus.IsActive && !_f.Context.FocusActive, "the scene lets go");
            yield return _f.SkippingLinesUntil(() => !_f.Focus.IsActive && !_f.Context.FocusActive && !_f.Context.Held, "the game's own clock");
        }

        // Every frame from the scene's first to the last before it is live: held, under the scene, the game's clock still.
        private void HeldThroughout(int first, int live, string what)
        {
            Assert.AreEqual(0f, Frames[first].Scale, $"{what}: not held in the frame it was asked");
            for (int i = first; i < live; i++)
            {
                Assert.AreEqual(0f, Frames[i].Scale, $"{what}: frame {i} was live");
            }

            for (int i = _f.SceneStart(first); i < live; i++)
            {
                Assert.IsTrue(Frames[i].Focus, $"{what}: frame {i} had no scene");
            }

            // The frame it is asked in has run already (the accepted bite of ruling 168); after it the game's clock stands.
            for (int i = first + 1; i <= live; i++)
            {
                Assert.AreEqual(0f, Frames[i].Delta, $"{what}: game time moved in frame {i}");
            }
        }

        // No 0.25 s of the scene's clock in which neither its place nor its clip time moves, from the first shown frame on.
        private void NothingStill(int first, int live, string what)
        {
            int shown = Frames.FindIndex(first, f => f.Stage == FocusTimeline.Stage.Showing);
            Assert.IsTrue(shown >= 0 && shown < live, $"{what}: never shown");
            float still = 0f;
            for (int i = shown + 1; i < live; i++)
            {
                bool moved = (Frames[i].BossAt - Frames[i - 1].BossAt).sqrMagnitude > 1e-8f;
                bool posed = Mathf.Abs(Frames[i].Clip - Frames[i - 1].Clip) > 1e-5f;
                still = moved || posed ? 0f : still + Frames[i].SceneStep;
                Assert.Less(still, StillLimit, $"{what}: it stood still up to frame {i} ({Frames[i].State})");
            }
        }

        // The frame it is live again: the hold, the scene, the HUD, the speed and the camera are back.
        private void BackInThatFrame(int first, int live, string what)
        {
            RoundP2FrameLog.Entry home = Frames[_f.SceneStart(first)];
            RoundP2FrameLog.Entry back = Frames[live];
            Assert.IsFalse(back.Focus, $"{what}: the scene is still on");
            Assert.IsFalse(back.Held, $"{what}: still held");
            Assert.AreEqual(_f.SpeedBefore(first), back.Scale, Near, $"{what}: not the player's speed");
            Assert.IsFalse(back.Sheet, $"{what}: the bars and the sheet stayed");
            Assert.AreEqual(1f, back.MaxHudAlpha, Near, $"{what}: the HUD did not come back");
            Assert.AreEqual(home.CameraAt.x, back.CameraAt.x, Near, $"{what}: the camera is not home");
            Assert.AreEqual(home.CameraAt.z, back.CameraAt.z, Near, $"{what}: the camera is not home");
            Assert.AreEqual(home.CameraZoom, back.CameraZoom, Near, $"{what}: not the zoom it had");
            // TEST FIX (ruling 183: StopOnce keeps the clip's end time during its fade): the rise clip has played to its end.
            Assert.GreaterOrEqual(back.Clip, RoundP2Field.RiseClipLength - RoundP2Field.TwoSceneSteps, $"{what}: the rise clip still played when the game went on");
            Assert.IsFalse(back.InScene, $"{what}: its acts are still on the scene's clock");
            Assert.IsFalse(back.Hidden, $"{what}: hidden in the first live frame");
        }

        private void LandsAt(int live, Vector3 riseEnd, string what) =>
            Assert.LessOrEqual(RoundP2Field.Flat(Frames[live].BossAt, riseEnd), 0.1f * _f.Cell, $"{what}: not at the landing");

        private bool Press(Func<bool> now)
        {
            if (!now())
            {
                return false;
            }

            _f.Focus.SkipByButton();
            Assert.IsTrue(_f.Focus.WasSkipped(_f.Travel.Moment), "the press did not skip it");
            return true;
        }

        // ---------------------------------------------------------------- the entrance

        // Catches the stop Remco saw (ruling 176): a hold, a stand, then the clip live; and a second scene for the return.
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator TheEntrance_IsOneHeldScene_FromTheBreakOutToTheLanding()
        {
            yield return _f.Load();
            yield return ThroughTheEntrance(2);
            int first = _f.FirstOf(1);
            int live = _f.FirstLiveAfter(first);
            Assert.AreEqual("Surfacing", Frames[first].State, "the scene does not begin with the break-out");
            CollectionAssert.AreEqual(new[] { true }, _f.ScenesBegun, "one scene, the entrance");
            HeldThroughout(first, live, "the entrance");
            Assert.AreEqual(1, Frames[live].Asked, "a second scene");
            LandsAt(live, _f.RiseEnd(_f.ReturnLanding), "the entrance");
            Debug.Log($"[P2] entrance: {Frames[live].Real - Frames[first].Real:0.00} real s, {live - first} frames");
            Assert.AreEqual(0, _f.Problems, "a warning, error, exception or assert was logged");
        }

        // Catches an act that waits for the game's clock under the hold: each part must happen while it is held.
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator TheBoss_MovesOnTheScenesClock_RigDiveTripAndRise()
        {
            yield return _f.Load();
            yield return ThroughTheEntrance(2);
            int first = _f.FirstOf(1);
            int live = _f.FirstLiveAfter(first);
            int smashed = Frames.FindIndex(first, f => f.RigSmashed);
            Assert.IsTrue(smashed > first && smashed < live, "the rig was not smashed under the hold");
            Assert.IsFalse(Frames[smashed].Hidden, "not seen at the rig");
            int under = Frames.FindIndex(smashed, f => f.Hidden);
            Assert.IsTrue(under > smashed && under < live, "it never went under in the scene");
            int up = Frames.FindIndex(under, f => !f.Hidden);
            Assert.IsTrue(up > under && up < live, "it never came up again in the scene");
            float across = RoundP2Field.Flat(Frames[under].BossAt, Frames[up - 1].BossAt);
            Assert.Greater(across, 5f * _f.Cell, "it was not carried across the map under the ground");
        }

        // Catches the stand Remco saw, on the scene's clock at 1x.
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator NothingStandsStill_BetweenTheBreakOutAndTheLanding()
        {
            yield return _f.Load();
            yield return ThroughTheEntrance(0);
            int first = _f.FirstOf(1);
            NothingStill(first, _f.FirstLiveAfter(first), "the entrance");
        }

        // Catches a game that goes on before he stands, or after it, or without what the scene took away.
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator LivePlay_StartsInTheFrameHeLands()
        {
            yield return _f.Load();
            yield return ThroughTheEntrance(2);
            int first = _f.FirstOf(1);
            int live = _f.FirstLiveAfter(first);
            Assert.AreEqual(3f, _f.SpeedBefore(first), Near, "the player's speed before it");
            Assert.AreEqual("Surfacing", Frames[live - 1].State, "he had already landed before the game went on");
            Assert.Greater(Frames[live - 1].Clip, 0f, "the rise clip was over before the game went on");
            BackInThatFrame(first, live, "the entrance");
            LandsAt(live, _f.RiseEnd(_f.ReturnLanding), "the entrance");
        }

        // Catches a skip that ends somewhere else, leaves a part undone, or keeps the game: in each of its five parts.
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator AnyButton_SkipsIt_AndItEndsInTheSameState([Values("glide", "breakout", "roar", "trip", "rise")] string phase)
        {
            yield return _f.Load();
            yield return ToTheEntrance(2);
            float age = 0f;
            bool roared = false;
            bool arrived = false;
            float pressed = 0f;
            yield return RoundP2Field.Until(() =>
            {
                // The director adds this frame's step in its LateUpdate: the press is judged on the age before it.
                float before = age;
                age += _f.Focus.IsActive ? _f.Focus.DeltaTime : 0f;
                string state = _f.Brain.State;
                bool showing = _f.At(FocusTimeline.Stage.Showing);
                roared |= state == "Roar";
                arrived |= state == "Arriving";
                bool now = phase switch
                {
                    "glide" => _f.At(FocusTimeline.Stage.GlidingThere) && before >= GlidePress,
                    "breakout" => showing && state == "Surfacing" && !roared,
                    "roar" => showing && state == "Roar",
                    "trip" => showing && state == "Arriving",
                    _ => showing && state == "Surfacing" && arrived,
                };
                Assert.IsFalse(_f.Focus.IsActive && _f.Focus.Stage == FocusTimeline.Stage.GlidingBack, "past the part before the press");
                pressed = Time.realtimeSinceStartup;
                return Press(() => now);
            }, "the " + phase);
            yield return _f.UntilLanded(1);
            yield return null;
            int first = _f.FirstOf(1);
            int live = _f.FirstLiveAfter(first);
            Assert.LessOrEqual(Frames[live].Real - pressed, LiveWithin, "not live within a second of the press");
            BackInThatFrame(first, live, "skipped in the " + phase);
            LandsAt(live, _f.RiseEnd(_f.ReturnLanding), "skipped in the " + phase);
            Assert.IsTrue(Frames[live].RigSmashed, "the rig is not wrecked");
            Assert.AreEqual(0, Frames[live].Raised, "a rock stayed raised");
            Assert.AreEqual(0, RoundP2Field.OpenCracks(), "a crack was left open");
            Assert.AreEqual(1, Frames[live].Asked, "a second scene");
        }

        // Catches the click that was placing a gun skipping the scene (PLAN question 5).
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator APressInTheFirstMoments_DoesNotSkip()
        {
            yield return _f.Load();
            yield return ToTheEntrance(2);
            FocusMoment moment = _f.Travel.Moment;
            _f.Focus.SkipByButton();
            float age = 0f;
            int presses = 0;
            yield return RoundP2Field.Until(() =>
            {
                age += _f.Focus.IsActive ? _f.Focus.DeltaTime : 0f;
                if (age >= GuardPress)
                {
                    return true;
                }

                _f.Focus.SkipByButton();
                presses++;
                return false;
            }, "the end of the guard");
            Assert.Greater(presses, 1, "too few presses in the guard: this proves nothing");
            Assert.IsFalse(_f.Focus.WasSkipped(moment), "a press in the guard skipped it");
            yield return _f.UntilStage(FocusTimeline.Stage.Showing);
            yield return _f.UntilStage(FocusTimeline.Stage.GlidingBack);
            Assert.IsFalse(_f.Focus.WasSkipped(moment), "it was skipped");
            yield return _f.UntilLanded(1);
        }

        // Catches a scene that runs on the game's speed.
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator AtEverySpeed_TheSceneIsEquallyLong([Values(1, 2, 3)] int speed)
        {
            yield return _f.Load();
            yield return ThroughTheEntrance(speed - 1);
            int first = _f.FirstOf(1);
            int live = _f.FirstLiveAfter(first);
            float length = Frames[live].Real - Frames[first].Real;
            Debug.Log($"[P2] entrance at {speed}x: {length:0.00} real s");
            Assert.AreEqual((float)speed, _f.SpeedBefore(first), Near, "not at that speed");
            Assert.AreEqual((float)speed, Frames[live].Scale, Near, "the speed was not given back");
            if (speed == 1)
            {
                s_lengthAt1x = length;
                yield break;
            }

            Assert.Greater(s_lengthAt1x, 0f, "the 1x case did not run first");
            Assert.AreEqual(s_lengthAt1x, length, SpeedShare * s_lengthAt1x, "not as long as at 1x");
        }

        // Catches a pause that lets the act run on, or a scene that does not go on after it.
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator APause_FreezesTheScene_AndItGoesOn()
        {
            yield return _f.Load();
            yield return ToTheEntrance(2);
            yield return RoundP2Field.Until(() => _f.At(FocusTimeline.Stage.Showing) && _f.Brain.State == "Arriving", "the trip");
            _f.Input.Pause();
            Assert.IsTrue(_f.Context.Paused);
            yield return null;
            Vector3 at = _f.Brain.transform.position;
            FocusTimeline.Stage stage = _f.Focus.Stage;
            for (int i = 0; i < PauseFrames; i++)
            {
                yield return null;
                Assert.AreEqual(0f, (_f.Brain.transform.position - at).sqrMagnitude, $"frame {i} of the pause: it moved");
                Assert.AreEqual(stage, _f.Focus.Stage, $"frame {i} of the pause: the scene went on");
                Assert.IsTrue(_f.Focus.IsActive, "the pause ended the scene");
            }

            _f.Input.Pause();
            Assert.IsFalse(_f.Context.Paused);
            yield return _f.UntilLanded(1);
            yield return null;
            int first = _f.FirstOf(1);
            int live = _f.FirstLiveAfter(first);
            BackInThatFrame(first, live, "after the pause");
            LandsAt(live, _f.RiseEnd(_f.ReturnLanding), "after the pause");
        }

        // Catches a wave called in under the scene.
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator AWaveCall_DuringTheScene_DoesNothing()
        {
            yield return _f.Load(bossWaves: 2);
            yield return ToTheEntrance(2);
            yield return _f.UntilStage(FocusTimeline.Stage.Showing);
            int started = 0;
            int early = 0;
            Action onStarted = () => started++;
            Action<int> onEarly = _ => early++;
            _f.Context.WaveStarted.Subscribe(onStarted);
            _f.Context.WaveCalledEarly.Subscribe(onEarly);
            try
            {
                Assert.AreNotEqual(WaveCallBlock.None, _f.Context.WaveCallBlock, "a wave could be called");
                _f.Context.CallWaveRequested.Raise();
                yield return _f.UntilLanded(1);
                yield return null;
                Assert.AreEqual(0, started, "a wave came in");
                Assert.AreEqual(0, early, "a wave was called early");
            }
            finally
            {
                _f.Context.WaveStarted.Unsubscribe(onStarted);
                _f.Context.WaveCalledEarly.Unsubscribe(onEarly);
            }
        }

        // Catches a hold or a lost act where nobody watches: bots and tools play it live, as before.
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator WithoutAFocusDirector_TheEntranceIsLive_AsBefore()
        {
            yield return _f.Load(briefing: false);
            Assert.IsNull(_f.Context.Focus, "a start without a briefing has a focus director");
            _f.Speed(2);
            yield return _f.UntilState("Exposed");
            yield return null;
            int landed = Frames.FindIndex(f => f.State == "Exposed");
            Assert.GreaterOrEqual(landed, 0, "it never stood on its road");
            for (int i = 0; i <= landed; i++)
            {
                if (!Frames[i].HasBoss)
                {
                    continue;
                }

                Assert.Greater(Frames[i].Scale, 0f, $"frame {i} was held");
                Assert.IsFalse(Frames[i].InScene, $"frame {i}: on a scene's clock");
            }

            Assert.AreEqual(0, _f.Director.Scenes.Asked, "a scene was asked for");
            CollectionAssert.AreEqual(new[] { true }, _f.ScenesBegun, "the brain did not ask for its entrance");
            Assert.AreEqual(2, _f.Opened, "the rig and the return did not open the ground at once");
            Assert.IsTrue(Frames[landed].RigSmashed, "the rig is not wrecked");
            Assert.AreEqual(0, Frames[landed].Raised, "a rock stayed raised");
            Assert.AreEqual(0, RoundP2Field.OpenCracks(), "a crack was left open");
            LandsAt(landed, _f.RiseEnd(_f.ReturnLanding), "the live entrance");
        }

        // ---------------------------------------------------------------- the words

        // Catches the intro over the scene, in slow motion, with a camera glide, or with a wave called in over it.
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator TheWords_ComeAfterTheScene_Live_WithoutSlowMotionOrAGlide()
        {
            yield return _f.Load(bossWaves: 2);
            BossIntroDefinition intro = Services.Get<CampaignCatalog>().Story.IntroFor(RoundP2Field.GravemawDefinition);
            yield return ThroughTheEntrance(0);
            yield return _f.SkippingLinesUntil(() => _f.Intro.InBeat, "the intro");
            Assert.AreEqual(intro.HeroLine, _f.Intro.ShownLine, "Spencer's line does not come first");
            int started = 0;
            Action onStarted = () => started++;
            _f.Context.WaveStarted.Subscribe(onStarted);
            try
            {
                _f.Context.CallWaveRequested.Raise();
                Assert.AreEqual(WaveCallBlock.BeatPlaying, _f.Context.WaveCallBlock);
                yield return RoundP2Field.Until(() => _f.Intro.AnswerBox.IsShown || !_f.Intro.InBeat, "the answer box");
                Assert.IsTrue(_f.Intro.InBeat, "the intro ended before the box");
                // What its any-button listener does.
                RoundP2Field.Set(_f.Intro, "_skip", true);
                yield return null;
                yield return null;
                Assert.IsFalse(_f.Intro.InBeat, "the button did not end it");
                Assert.AreEqual(0, started, "a wave came in over the intro");
            }
            finally
            {
                _f.Context.WaveStarted.Unsubscribe(onStarted);
            }

            int live = _f.FirstLiveAfter(_f.FirstOf(1));
            Vector3 camera = Frames[live].CameraAt;
            float zoom = Frames[live].CameraZoom;
            int beat = Frames.FindIndex(f => f.Beat);
            int end = Frames.FindIndex(beat, f => !f.Beat);
            Assert.GreaterOrEqual(beat, live, "the intro began before the landing");
            for (int i = beat; i < end; i++)
            {
                Assert.AreEqual(1f, Frames[i].Scale, Near, $"frame {i}: not the player's speed");
                Assert.IsFalse(Frames[i].Held || Frames[i].Focus, $"frame {i}: held");
                Assert.AreEqual(camera.x, Frames[i].CameraAt.x, Near, $"frame {i}: the camera moved");
                Assert.AreEqual(camera.z, Frames[i].CameraAt.z, Near, $"frame {i}: the camera moved");
                Assert.AreEqual(zoom, Frames[i].CameraZoom, Near, $"frame {i}: the camera zoomed");
            }

            Assert.AreEqual(1, _f.Intro.Beats, "one beat");
        }

        // Catches a full beat for a boss met before (ruling 177).
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator ALaterMeeting_IsOnlyABark()
        {
            yield return _f.Load(seen: true);
            yield return ThroughTheEntrance(2);
            yield return RoundP2Field.Until(() => _f.Intro.Barks > 0 || _f.Intro.InBeat, "the meeting");
            Assert.AreEqual(0, _f.Intro.Beats, "a beat for a boss met before");
            Assert.AreEqual(1, _f.Intro.Barks, "no bark");
            Assert.AreEqual(3f, Time.timeScale, Near, "slowed");
        }

        // ---------------------------------------------------------------- the boss or the level goes

        // Catches a clock left at zero, a callback into a level that is gone, and pieces that outlive it.
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator TheLevelIsLeft_DuringTheEntrance_NothingStays()
        {
            yield return _f.Load();
            yield return ToTheEntrance(2);
            yield return _f.UntilStage(FocusTimeline.Stage.Showing);
            int told = _f.Opened + _f.Cancelled;
            SceneManager.LoadScene(SceneNames.Boot);
            yield return null;
            yield return null;
            SaveGuard.UseMemoryProgress();
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(told, _f.Opened + _f.Cancelled, "a callback after the level was gone");
            Assert.AreEqual(0, Object.FindObjectsByType<CrackLineView>().Length, "a crack outlived the level");
            Assert.AreEqual(0, Object.FindObjectsByType<ContinentBossBrain>().Length, "the boss outlived the level");
            Assert.AreEqual(0, Object.FindObjectsByType<BossRiseScenes>().Length, "the scenes outlived the level");
            Assert.AreEqual(0, Object.FindObjectsByType<ColonyRigView>().Length, "the rig outlived the level");
            Assert.AreEqual(0, _f.Problems, "a warning, error, exception or assert was logged");
        }

        // Catches a pooled boss that is listened to twice, or that enters on the clock of its last life.
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator APooledBoss_EntersTwice_EachInItsOwnScene()
        {
            yield return _f.Load(bossWaves: 2);
            yield return ThroughTheEntrance(2);
            ContinentBossBrain first = _f.Brain;
            Kill(_f.Boss);
            yield return UntilFreeAfterTheKill();
            yield return _f.UntilAsked(2);
            Assert.AreSame(first, _f.Brain, "another object, so not the pooled boss: this proves nothing");
            CollectionAssert.AreEqual(new[] { true, true }, _f.ScenesBegun, "one scene per entrance");
            yield return _f.UntilLanded(2);
            yield return null;
            int start = _f.FirstOf(2);
            int live = _f.FirstLiveAfter(start);
            Assert.AreEqual("Surfacing", Frames[start].State, "the second scene does not begin with the break-out");
            HeldThroughout(start, live, "the second entrance");
            LandsAt(live, _f.RiseEnd(_f.ReturnLanding), "the second entrance");
            Assert.AreEqual(2, Frames[live].Asked);
            Assert.IsTrue(_f.Brain.EnteredThroughScene, "its second entrance was not a scene");
        }

        // Catches another boss that is held or put on a scene's clock: only the Gravemaw asks for travel scenes.
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator AnotherBoss_KeepsTheGamesClock()
        {
            BossArenaDefinition arena = AssetDatabase.LoadAssetAtPath<BossArenaDefinition>("Assets/_Project/Data/Levels/BossArena.asset");
            EnemyDefinition other = null;
            foreach (BossArenaEntry entry in arena.Entries)
            {
                // TEST FIX (ruling 247): the Cinder Matriarch's rise is a held scene by her data (round C2-F9); every other boss keeps the clock.
                if (other == null && entry.Boss != null && entry.Level != null && entry.Boss != RoundP2Field.GravemawDefinition
                    && !entry.Boss.Boss.Scene.HeldRise)
                {
                    other = entry.Boss;
                }
            }

            Assert.IsNotNull(other, "no other boss with an arena of its own");
            yield return _f.Load(level: arena.LevelFor(other), boss: other);
            yield return _f.Deploy();
            _f.Speed(2);
            yield return _f.SkippingLinesUntil(() => _f.Brain != null, "the other boss");
            float until = Time.time + 30f;
            yield return _f.SkippingLinesUntil(() => Time.time >= until || !_f.Boss.IsAlive, "30 s of its fight");
            Assert.IsEmpty(_f.ScenesBegun, "it asked for a travel scene");
            foreach (RoundP2FrameLog.Entry frame in Frames)
            {
                Assert.IsFalse(frame.InScene, $"frame {frame.Frame}: on a scene's clock");
            }

            Debug.Log($"[P2] other boss {other.name}: state {_f.Brain.State}, rise scenes asked {_f.Director.Scenes.Asked}");
        }
    }
}
