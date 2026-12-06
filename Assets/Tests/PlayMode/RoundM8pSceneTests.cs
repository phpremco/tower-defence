using System;
using System.Collections;
using System.Collections.Generic;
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
    /// Round M8p: the boss scenes with the real briefing, recon, HUD, story, Codex, focus director and boss, on level 20
    /// with the arena's waves (a practice game). Only in a worker copy (<see cref="SaveGuard"/>). Every test that waits for
    /// a boss scene is red until BossSceneData.Apply() has run: without a stop there is no scene. None of them compiles on
    /// M8m's or M8o's draft as it is (they use Raised or Scenes); what is said of those drafts is read from their code.
    /// </summary>
    public sealed class RoundM8pSceneTests
    {
        private const string LevelPath = "Assets/_Project/Data/Levels/Level_C1_20.asset";
        private const string BossPath = "Assets/_Project/Data/Enemies/Gravemaw.asset";
        private const float Patience = 180f;
        private const int Seed = 1;
        private const float Lethal = 1e9f;

        private sealed class PressInput : IInputProvider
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
            public event Action DeviceLost;
            public event Action DeviceRegained { add { } remove { } }

            public string PromptFor(GameAction action) => string.Empty;

            public string PromptFor(GameAction action, InputDeviceKind device) => string.Empty;

            public void Confirm() => Confirmed?.Invoke();

            public void Back() => Cancelled?.Invoke();

            public void Pause() => PauseToggled?.Invoke();

            public void Speed() => SpeedToggled?.Invoke();

            public void LoseDevice() => DeviceLost?.Invoke();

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
        private SceneFrameLog _log;
        // S5 P2: where the first burrow announced its trip (its rock is raised before its scene begins).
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

        // ---------------------------------------------------------------- the real start

        private IEnumerator Load(Action<SerializedObject> change = null, EnemyDefinition boss = null, int bossWaves = 1)
        {
            // Again here: whatever a runner does after a failed OneTimeSetUp, nothing loads Boot before this.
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
            boss = boss != null ? boss : AssetDatabase.LoadAssetAtPath<EnemyDefinition>(BossPath);
            var waves = new List<WaveDefinition>();
            for (int i = 0; i < bossWaves; i++)
            {
                waves.AddRange(catalog.BossArena.WavesFor(boss));
            }

            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(LevelPath);
            Services.Register(new LevelSession(change == null ? level : Changed(level, change), catalog.Difficulties[1], true, null, waves.ToArray(), catalog.BossArena.StartingMoney, Seed));
            SceneManager.LoadScene(SceneNames.Level);
            yield return Until(() => Services.TryGet(out _context) && _context.Focus != null && Object.FindAnyObjectByType<CodexView>() != null, "the level");
            _director = Object.FindAnyObjectByType<BossDirector>();
            _focus = _context.Focus;
            _focus.ActiveChanged += on => _told.Add(on ? "on" : "off");
            _log = new GameObject("SceneFrameLog").AddComponent<SceneFrameLog>();
            _log.Context = _context;
            _log.Intro = Object.FindAnyObjectByType<BossIntroDirector>();
            _log.Director = _director;
            SceneFrameLog log = _log;
            _context.EnemySpawned.Subscribe(enemy =>
            {
                var brain = enemy.GetComponent<ContinentBossBrain>();
                if (brain != null)
                {
                    log.Watch(brain);
                }
            });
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

        private static void NoSpots(SerializedObject level)
        {
            level.FindProperty("_burrowSpots").arraySize = 0;
            level.FindProperty("_burrowRocks").arraySize = 0;
        }

        private static void NoRocks(SerializedObject level)
        {
            CameoAtOnce(level);
            level.FindProperty("_burrowRocks").arraySize = 0;
        }

        // Level 20's own cameo event, in the first wave and right away, so it is over before the boss comes up.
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

        private static EnemyDefinition BossWithoutStop()
        {
            var boss = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(BossPath);
            BossDefinition plain = Changed(boss.Boss, so => so.FindProperty("_scene._stops").arraySize = 0);
            return Changed(boss, so => so.FindProperty("_boss").objectReferenceValue = plain);
        }

        // One step towards the field, as a player takes it: a line skipped, Deploy pressed, the recon skipped.
        private void StepOn()
        {
            if (_context.Dialogue.IsPlaying)
            {
                _context.Dialogue.SkipConversation();
            }
            else if (_context.BriefingPending)
            {
                // The briefing selects its Deploy button.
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

        private IEnumerator UntilAsked(int scenes) => SkippingLinesUntil(() => _director.Scenes.Asked >= scenes, "scene " + scenes);

        private IEnumerator UntilFree() => Until(() => !_focus.IsActive && !_context.FocusActive && !_context.Held, "the game's own clock");

        // The kill queues the boss's defeat line, which takes the hold in the frame the scene lets go (ruling 172). The
        // scene's own end is waited for without a press, so no skip can end it; the line after it is skipped as a player would.
        private IEnumerator UntilFreeAfterTheKill()
        {
            yield return Until(() => !_focus.IsActive && !_context.FocusActive, "the scene lets go");
            yield return SkippingLinesUntil(() => !_focus.IsActive && !_context.FocusActive && !_context.Held, "the game's own clock");
        }

        private bool At(FocusTimeline.Stage stage) => _focus.IsActive && _focus.Stage == stage;

        private IEnumerator UntilStage(FocusTimeline.Stage stage) => Until(() => At(stage), stage.ToString());

        private IEnumerator FirstScene(FocusTimeline.Stage stage)
        {
            yield return Deploy();
            _input.Speed();
            _input.Speed();
            yield return UntilAsked(1);
            yield return UntilStage(stage);
        }

        private static Enemy Boss => Object.FindAnyObjectByType<ContinentBossBrain>().GetComponent<Enemy>();

        private static void Kill(Enemy boss)
        {
            // Straight to its health: under the ground no hit of the game does any damage, so no player can do this.
            boss.Health.TakeDamage(Lethal);
            Assert.IsFalse(boss.IsAlive, "this must kill it, or the test proves nothing");
        }

        private FocusMoment Moment(string name) => new FocusMoment(Vector3.zero, 0.6f, () => _told.Add(name + " started"), () => _told.Add(name + " finished"));

        private static DialogueDefinition FindLine(Predicate<DialogueDefinition> fits)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:DialogueDefinition"))
            {
                var dialogue = AssetDatabase.LoadAssetAtPath<DialogueDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (dialogue.Lines.Count > 0 && fits(dialogue))
                {
                    return dialogue;
                }
            }

            Assert.Fail("no such dialogue");
            return null;
        }

        // From this entry of the log on, the game may not run before the first frame that fits.
        private void NoLiveFrame(int from, Func<SceneFrameLog.Entry, bool> until, string what)
        {
            for (int i = from; i < _log.Frames.Count; i++)
            {
                if (until(_log.Frames[i]))
                {
                    return;
                }

                Assert.AreEqual(0f, _log.Frames[i].Scale, $"{what}: frame {i} was live");
            }

            Assert.Fail(what + ": never came");
        }

        // ---------------------------------------------------------------- the boss or the level goes

        // Catches a pooled boss that is listened to twice, and the pose of its last life. M8o passes by reading.
        // RETARGET (design change ruling 178/180), no code change: scenes 1 and 2 are now each life's entrance travel
        // scene, asked in the frame its rig rise is told (one scene for one entrance).
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator APooledBoss_HasOneScenePerRise_AndStartsAfresh()
        {
            yield return Load(bossWaves: 2);
            yield return FirstScene(FocusTimeline.Stage.Showing);
            ContinentBossBrain first = Object.FindAnyObjectByType<ContinentBossBrain>();
            Kill(Boss);
            yield return UntilFreeAfterTheKill();
            int risen = 0;
            first.Rising += (_, __) => risen++;
            yield return UntilAsked(2);
            Assert.AreEqual(1, risen, "another object, so not the pooled boss: this proves nothing");
            Assert.AreEqual(2, _director.Scenes.Asked, "one scene for one rise");
            yield return UntilStage(FocusTimeline.Stage.Showing);
            Assert.Less(first.GetComponent<EnemyView>().ScriptedTime, 0.1f, "the pose of its last life");
            yield return UntilFree();
        }

        // ---------------------------------------------------------------- the cameo

        // Catches an invisible, jumping or left-over body when the stop or the rock is missing. M8o passes by reading.
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator WithoutAStopOrARock_ThePlainCameoIsShown_WithoutAJump([Values(true, false)] bool withoutStop)
        {
            yield return withoutStop ? Load(CameoAtOnce, BossWithoutStop()) : Load(NoRocks);
            yield return SkippingLinesUntil(() => _director.Spots.CameoBody != null, "the cameo");
            yield return Until(() => _director.Spots.CameoBody == null && !_context.FocusActive, "its end");
            float highest = float.NegativeInfinity;
            float before = float.NaN;
            foreach (SceneFrameLog.Entry frame in _log.Frames)
            {
                // About 1.28 deep in 0.7 s, and a step is at most 0.1 s: 0.19 a frame.
                if (frame.HasBody && !float.IsNaN(before))
                {
                    Assert.Less(Mathf.Abs(frame.BodyY - before), 0.2f, "a jump");
                }

                before = frame.HasBody ? frame.BodyY : float.NaN;
                highest = frame.HasBody ? Mathf.Max(highest, frame.BodyY) : highest;
            }

            Assert.Greater(highest, -0.05f, "it never came all the way up");
        }

        // Catches dust for a body that never came up, and a rock that stays up. The glide is RED on M8o's draft (with
        // Raised added to it): ShowCameo never ran, so nothing lowered the rock. The heave is red on M8m's only.
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator TheCameoIsSkippedBeforeTheBurst_NoBody_NoDust_NoRaisedRock(
            [Values(FocusTimeline.Stage.GlidingThere, FocusTimeline.Stage.Showing)] FocusTimeline.Stage stage)
        {
            yield return Load(CameoAtOnce);
            yield return SkippingLinesUntil(() => At(stage), "the cameo");
            Assert.AreEqual(1, _director.Spots.Raised, "already past the heave: this proves nothing");
            _input.Back();
            yield return Until(() => !_focus.IsActive, "the end of the cameo");
            yield return null;
            yield return null;
            Assert.IsNull(_director.Spots.CameoBody);
            Assert.AreEqual(0, _director.Spots.Raised);
            foreach (ParticleSystem dust in _director.Spots.GetComponentsInChildren<ParticleSystem>(true))
            {
                Assert.AreEqual(0, dust.particleCount, dust.name);
            }
        }

        // ---------------------------------------------------------------- the pose

        // Catches a pose that steps back, and a clip that is off the game's clock after the scene.
        // RETARGET (design change ruling 178/180, addendum 3): scene 1 is the entrance's travel scene. There is no stop pose
        // and no catch-up any more: the last rise of the scene plays whole under the hold and the game goes on in the frame
        // its clip ends. The assert on the step is unchanged; the stop and catch-up asserts become "held to its end, then
        // live in the next frame". Round B9 (ruling 193): a burrow has no scene any more, so the case for scene 2 went.
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator ThePoseIsHandedOver_WithoutAStepBack_AndOnTheGamesClock([Values(1)] int scene)
        {
            var boss = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(BossPath);
            float length = boss.Art.Clips[boss.Art.IndexOf(ModelClipRole.SurfaceThrow)].Length;
            // Two frames of the scene's clock (its longest step is 0.1 s): the view's clip starts a frame after the act's.
            float twoSteps = 2f * 0.1f * boss.Boss.MechanicClipRate;
            yield return Load();
            yield return UntilAsked(1);

            // From the log, so it never passes in the frame the scene is asked, before the director took it.
            yield return Until(() => _log.Frames.Exists(f => f.Asked >= scene && f.Focus) && !_focus.IsActive && !_context.FocusActive, "the landing");
            yield return null;
            int start = _log.Frames.FindIndex(f => f.Asked >= scene);
            int live = _log.Frames.FindIndex(start + 1, f => f.Scale > 0f);
            Assert.Greater(live, start, "never live after the scene");
            Assert.AreEqual("Surfacing", _log.Frames[live - 1].State, "it had landed before the game went on");
            // TEST FIX (ruling 183: StopOnce keeps the clip's end time during its fade): the rise clip has played to its end.
            Assert.GreaterOrEqual(_log.Frames[live].Clip, length - twoSteps, "the game went on before it landed");
            // The last rise of the scene: the run of Surfacing frames that ends at the landing.
            int rise = live - 1;
            while (rise > start && _log.Frames[rise - 1].State == "Surfacing")
            {
                rise--;
            }

            Assert.Less(_log.Frames[rise].Clip, twoSteps, "not the whole rise");
            float before = 0f;
            for (int i = rise; i < live; i++)
            {
                SceneFrameLog.Entry frame = _log.Frames[i];
                Assert.GreaterOrEqual(frame.Clip, before - 1e-4f, $"frame {i}: a step back");
                Assert.IsTrue(frame.Held, $"frame {i}: live before it landed");
                before = frame.Clip;
            }

            Assert.GreaterOrEqual(_log.Frames[live - 1].Clip, length - twoSteps, "the rise was not played to its end under the hold");
        }

        // ---------------------------------------------------------------- who else holds the game

        // Catches a scene over the recon or the briefing, and one that never starts after them. M8o passes by reading.
        [UnityTest]
        public IEnumerator TheBriefingAndTheRecon_AreFinishedFirst()
        {
            yield return Load();
            Assert.IsTrue(_context.ReconPending);
            _focus.ShowNow(Moment("a"));
            yield return SkippingLinesUntil(() =>
            {
                Assert.IsFalse(_focus.IsActive && (_context.BriefingPending || _context.ReconPending), "over the briefing or the recon");
                return _told.Contains("a finished");
            }, "the scene after the recon");
            yield return Deploy();
        }

        // Catches a scene that starts over the open Codex, takes its hold away or never follows it. M8o passes by reading.
        [UnityTest]
        public IEnumerator TheOpenCodex_IsWaitedFor_AndKeepsItsOwnHold_OverAScene()
        {
            yield return Load();
            yield return Deploy();
            var codex = Object.FindAnyObjectByType<CodexView>();
            codex.Open();
            Assert.IsTrue(codex.IsOpen);
            int from = _log.Frames.Count;
            _focus.ShowNow(Moment("a"));
            yield return null;
            yield return null;
            Assert.IsFalse(_focus.IsActive);
            codex.Close();
            yield return UntilStage(FocusTimeline.Stage.Showing);
            NoLiveFrame(from, f => f.Focus, "from the Codex to the scene");
            codex.Open();
            yield return Until(() => !_focus.IsActive, "the end under the Codex");
            Assert.IsTrue(codex.IsOpen);
            Assert.AreEqual(0f, Time.timeScale, "the Codex lost its hold");
            codex.Close();
            yield return Deploy();
        }

        // Catches a pending book, a line and a scene that wait for each other. A real scan asks for the book.
        // M8o passes by reading.
        [UnityTest]
        public IEnumerator APendingCodex_OpensFirst_AndTheSceneFollows()
        {
            yield return Load();
            yield return Deploy();
            DialogueDefinition scan = FindLine(d => d.CodexEntry != null);
            _context.Dialogue.Enqueue(scan);
            _context.Dialogue.Enqueue(FindLine(d => d.CodexEntry == null));
            yield return Until(() => _context.Dialogue.Current == scan, "the scan");
            yield return null;
            Assert.IsTrue(_context.Held);
            int from = _log.Frames.Count;
            _focus.ShowNow(Moment("a"));
            _context.Dialogue.RequestCodex();
            var codex = Object.FindAnyObjectByType<CodexView>();
            Assert.IsFalse(codex.IsOpen, "the next line plays first, so the book must be pending here");
            yield return SkippingLinesUntil(() =>
            {
                Assert.IsFalse(_focus.IsActive, "the scene started before the book");
                return codex.IsOpen;
            }, "the pending book");
            codex.Close();
            yield return Until(() => _told.Contains("a finished"), "the scene after the book");
            NoLiveFrame(from, f => f.Focus, "from the scan to the scene");
            yield return Deploy();
        }

        // Catches a queued line and a scene that wait for each other, and a live frame between them. M8o passes by reading.
        [UnityTest]
        public IEnumerator AQueuedLine_StartsAsTheSceneLetsGo_WithoutALiveFrame()
        {
            yield return Load();
            yield return Deploy();
            int from = _log.Frames.Count;
            _focus.ShowNow(Moment("a"));
            _context.Dialogue.Enqueue(FindLine(d => d.CodexEntry == null));
            Assert.IsTrue(_context.StoryBusy);
            yield return Until(() =>
            {
                Assert.IsFalse(_focus.IsActive && _context.Dialogue.IsPlaying, "a line under the scene");
                return _context.Dialogue.IsPlaying;
            }, "the line");
            CollectionAssert.Contains(_told, "a finished");
            NoLiveFrame(from, f => f.Line, "from the rise to the line");
            yield return Deploy();
        }

        // Catches a rise that waits behind an older moment, and an older moment that gets lost. M8o passes by reading.
        [UnityTest]
        public IEnumerator AnOlderFocusMoment_WaitsForTheRise_AndStillPlays()
        {
            yield return Load();
            yield return Deploy();
            _focus.Show(Moment("older"));
            _focus.ShowNow(Moment("rise"));
            yield return Until(() => _told.Contains("older finished"), "both");
            CollectionAssert.AreEqual(new[] { "rise started", "rise finished", "older started", "older finished" }, _told.FindAll(t => t != "on" && t != "off"));
            yield return UntilFree();
        }

        // Catches a pause in the rise's own frame that lets the rise run on unseen. The editor never pauses for a lost
        // window itself (TimeController), so that one is called directly; a player build is checked by hand.
        [UnityTest]
        public IEnumerator APauseInTheFrameOfTheRise_KeepsTheSceneForAfterIt([Values("menu", "device", "interruption")] string how)
        {
            yield return Load();
            yield return Deploy();
            int from = _log.Frames.Count;
            _focus.ShowNow(Moment("a"));
            switch (how)
            {
                case "menu":
                    _input.Pause();
                    break;
                case "device":
                    _input.LoseDevice();
                    break;
                default:
                    Object.FindAnyObjectByType<TimeController>().PauseForInterruption();
                    break;
            }

            Assert.IsTrue(_context.Paused);
            yield return null;
            yield return null;
            Assert.IsFalse(_focus.IsActive);
            _input.Pause();
            yield return UntilStage(FocusTimeline.Stage.Showing);
            NoLiveFrame(from, f => f.Focus, "from the pause to the scene");
            yield return UntilFree();
        }

        // ---------------------------------------------------------------- the first meeting

        // Catches an intro under the scene, in slow motion, or cut off by a hold (ruling 120: a stop). REPLACED (ruling 178:
        // no return scene and no slow motion any more): the beat starts after the first live frame, the time scale is the
        // player's speed on every frame of it, and no hold or scene ends it. Lines are skipped only outside the intro.
        // Without spots the return comes up on the road.
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator TheFirstMeeting_ComesAfterTheLanding([Values(1, 2, 3)] int speed, [Values(true, false)] bool atARock)
        {
            yield return atARock ? Load() : Load(NoSpots);
            yield return Deploy();
            for (int i = 1; i < speed; i++)
            {
                _input.Speed();
            }

            Assert.AreEqual((float)speed, Time.timeScale);
            yield return UntilAsked(1);
            BossIntroDirector director = _log.Intro;
            yield return Until(() =>
            {
                if (!director.InBeat && director.Beats > 0)
                {
                    StepOn();
                }

                return director.Beats > 0 && !director.InBeat;
            }, "the end of the intro");
            // The log writes the frame in its LateUpdate (ruling 172).
            yield return null;
            List<SceneFrameLog.Entry> frames = _log.Frames;
            int asked = frames.FindIndex(f => f.Asked >= 1);
            int live = frames.FindIndex(asked + 1, f => f.Scale > 0f);
            int first = frames.FindIndex(f => f.Beat);
            Assert.GreaterOrEqual(first, 0, "no intro, so not a first meeting: this proves nothing");
            int end = frames.FindIndex(first, f => !f.Beat);
            Assert.Greater(live, asked, "never live after the entrance");
            Assert.GreaterOrEqual(first, live, "the intro began before the landing");
            Assert.Greater(end, first, "the intro never ended");
            Assert.IsFalse(frames[end].Held || frames[end].Focus, "a hold or a scene ended the intro");
            for (int i = first; i < end; i++)
            {
                Assert.AreEqual((float)speed, frames[i].Scale, 0.01f, $"frame {i}: not the player's speed");
                Assert.IsFalse(frames[i].Held || frames[i].Focus, $"frame {i}: held during the intro");
            }

            Debug.Log($"[M8p] first meeting {speed}x, at a rock {atARock}: {frames[end].Real - frames[first].Real:0.00} real s from {first - live} frames after the landing");
            yield return UntilFree();
        }
    }
}
