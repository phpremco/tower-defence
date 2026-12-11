using System;
using System.Collections;
using Game.Core;
using Game.Economy;
using Game.Enemies;
using Game.Hero;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    /// <summary>
    /// Round C2-F5c in Play Mode, in a real level (a copy in memory of Ashen Reach's first level, without its story and
    /// with quiet waves of its own) with the Dash's perk owned: the move order's key sends Spencer to the next gate as a
    /// dash, he arrives in the dash's time at that post, the HUD shows the Dash ready and then cooling, and the pad's
    /// button sends him on as an ordinary flight with its take-off while it cools.
    /// </summary>
    public sealed class RoundC2F5cSceneTests
    {
        private const string LevelPath = "Assets/_Project/Data/Levels/Level_C2_01.asset";
        private const string WalkerPath = "Assets/_Project/Data/Enemies/Skitter.asset";
        private const string DashPerkId = "Perk_Dash";
        private const int Waves = 3;
        // The waves keep away while he flies: nothing of theirs is under test here.
        private const float StartDelay = 60f;
        private const float GameSecondsLimit = 30f;
        private const int FrameLimit = 20000;
        private const float AtThePost = 0.05f;
        // The flight is ticked in the frame its order arrives, and it ends inside a frame: one frame either way.
        private const float FrameSlack = 0.02f;
        private const int Seed = 7;
        // The key is let go a couple of frames after its press, as a quick tap.
        private const int ReleaseFrame = 2;

        private LevelContext _context;
        private float _timeScale;

        [SetUp]
        public void SetUp()
        {
            _timeScale = Time.timeScale;
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = _timeScale;
        }

        [UnityTest]
        public IEnumerator TheMoveKey_DashesSpencerToTheNextGate_AndThePadFliesHimOrdinarilyWhileItCools()
        {
            // The worker's Game view has no focus; the keys must reach the game anyway, as the pad's do (as in C2-F6).
            InputSettings settings = InputSystem.settings;
            InputSettings.EditorInputBehaviorInPlayMode editorInput = settings.editorInputBehaviorInPlayMode;
            InputSettings.BackgroundBehavior background = settings.backgroundBehavior;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard = InputSystem.AddDevice<Keyboard>("C2F5cKeyboard");
            var pad = InputSystem.AddDevice<Gamepad>("C2F5cPad");
            try
            {
                yield return Load();
                Time.timeScale = 1f;
                Commander hero = _context.Hero;
                Assert.IsNotNull(hero, "the level has Spencer");
                Assert.IsNotNull(hero.Dash, "the Dash's perk is owned");
                yield return Until(() => !_context.InputBlocked && hero.Dash.Ready && !hero.IsWalking, "Spencer standing ready");

                int first = (hero.PostIndex + 1) % hero.PostCount;
                float distance = Flat(hero.transform.position, hero.StandAt(first));
                Assert.Greater(distance, hero.Definition.WalkWithin, "the next post is another gate, flown to");
                yield return Until(() => HudLine("Dash: ") != null, "the move order showing the Dash ready");

                float dashedAt = -1f;
                bool dashing = false;
                bool airborne = false;
                hero.Dashed += (dash, from, to) =>
                {
                    dashedAt = Time.time;
                    dashing = hero.IsDashing;
                    airborne = hero.IsAirborne;
                };
                float landedAt = -1f;
                float slowest = 0f;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.H));
                for (int frame = 0; landedAt < 0f; frame++)
                {
                    Assert.Less(frame, FrameLimit, "no touchdown after the key");
                    yield return null;
                    slowest = Mathf.Max(slowest, Time.deltaTime);
                    if (frame == ReleaseFrame)
                    {
                        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    }

                    if (dashedAt >= 0f && !hero.IsFlying)
                    {
                        landedAt = Time.time;
                    }

                    Assert.Less(Time.time - (dashedAt >= 0f ? dashedAt : Time.time), GameSecondsLimit, "the dash never ended");
                }

                Assert.IsTrue(dashing, "the key's order is a dash");
                Assert.IsTrue(airborne, "no take-off on the spot");
                Assert.AreEqual(first, hero.PostIndex);
                float flown = landedAt - dashedAt;
                float expected = hero.Definition.DashSeconds(distance);
                TestContext.Out.WriteLine(FormattableString.Invariant($"dash over {distance:0.00} m: {flown:0.000} s, expected {expected:0.000} s, ordinary {hero.Definition.SwitchSeconds(distance):0.000} s, slowest frame {slowest:0.000} s"));
                Assert.AreEqual(expected, flown, slowest + FrameSlack, $"the dash over {distance:0.0} m took {flown:0.00} s");
                Assert.Less(flown, hero.Definition.SwitchSeconds(distance) / 2f, "well under half an ordinary flight");
                Assert.Less(Flat(hero.transform.position, hero.StandAt(first)), AtThePost, "he stands at the post");
                Assert.IsTrue(hero.IsAt(hero.GuardedPosition));
                Assert.IsFalse(hero.Dash.Ready, "it cools down");
                yield return Until(() => HudLine("Dash in ") != null, "the move order showing the cooldown");
                Assert.IsFalse(hero.Dash.Ready);

                int second = (first + 1) % hero.PostCount;
                Assume.That(Flat(hero.transform.position, hero.StandAt(second)) > hero.Definition.WalkWithin, "the post after it is flown to as well");
                InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.West));
                yield return Until(() => hero.PostIndex == second, "the order of the pad's button");
                Assert.IsTrue(hero.IsFlying);
                Assert.IsFalse(hero.IsDashing, "while the Dash cools the flight is ordinary");
                Assert.IsFalse(hero.IsAirborne, "with its take-off on the spot");
                InputSystem.QueueStateEvent(pad, new GamepadState());
                yield return null;
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(pad);
                settings.editorInputBehaviorInPlayMode = editorInput;
                settings.backgroundBehavior = background;
            }
        }

        private static float Flat(Vector3 a, Vector3 b)
        {
            Vector3 delta = b - a;
            delta.y = 0f;
            return delta.magnitude;
        }

        // ---------------------------------------------------------------- the level

        private IEnumerator Load()
        {
            SaveGuard.AssertIsolated();
            SceneManager.LoadScene(SceneNames.Boot);
            yield return null;
            yield return null;
            SaveGuard.UseMemoryProgress();
            var walker = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(WalkerPath);
            Assert.IsNotNull(walker);
            var progress = Services.Get<ProgressService>();
            progress.MarkEnemySeen(walker.name);
            progress.UnlockHeroPerk(DashPerkId);
            var catalog = Services.Get<CampaignCatalog>();
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(LevelPath);
            LevelDefinition copy = Object.Instantiate(level);
            copy.hideFlags = HideFlags.DontSave;
            var so = new SerializedObject(copy);
            so.FindProperty("_story").arraySize = 0;
            so.ApplyModifiedPropertiesWithoutUndo();
            Services.Register(new LevelSession(copy, catalog.Difficulties[1], false, null, QuietWaves(walker), -1, Seed));
            SceneManager.LoadScene(SceneNames.Level);
            yield return Until(() => Services.TryGet(out _context) && _context.Level != null && _context.Hero != null, "the level");
        }

        private static WaveDefinition[] QuietWaves(EnemyDefinition walker)
        {
            var waves = new WaveDefinition[Waves];
            for (int w = 0; w < Waves; w++)
            {
                waves[w] = new WaveDefinition(new[] { new SpawnGroup { Enemy = walker, Count = 1, Interval = 1f, Delay = 0f, Source = SpawnSource.Gate } }, 0f, StartDelay);
            }

            return waves;
        }

        // ---------------------------------------------------------------- waiting

        private static string HudLine(string words)
        {
            foreach (Text text in Object.FindObjectsByType<Text>())
            {
                if (text.isActiveAndEnabled && text.text.Contains(words))
                {
                    return text.text;
                }
            }

            return null;
        }

        // Waits in game time, letting any conversation pass; the level must not end or stall on the way.
        private IEnumerator Until(Func<bool> done, string what)
        {
            float waited = 0f;
            for (int frame = 0; !done(); frame++)
            {
                Assert.Less(frame, FrameLimit, $"no {what} after {FrameLimit} frames");
                if (_context != null && _context.Dialogue != null && _context.Dialogue.IsPlaying)
                {
                    _context.Dialogue.SkipConversation();
                }

                Assert.IsTrue(_context == null || _context.Outcome == LevelOutcome.Running, $"the level ended before {what}");
                waited += Time.deltaTime;
                Assert.Less(waited, GameSecondsLimit, $"waited too long for {what}");
                yield return null;
            }
        }
    }
}
