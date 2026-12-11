using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Game.Core;
using Game.Economy;
using Game.Enemies;
using Game.Levels;
using Game.Platform;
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
    /// Round C2-F6 and C2-F5b in Play Mode. A sinkhole in a real level (a copy in memory of Ashen Reach's first level, with
    /// waves of its own): shut and unseen at first, marked with the HUD's words for the three waves before it opens, and
    /// the first creature of its wave comes up out of it. The Shockwave's button is held on the keyboard's key and on the
    /// pad's trigger alike, as the hero's charge reads it.
    /// </summary>
    public sealed class RoundC2F6SceneTests
    {
        private const string LevelPath = "Assets/_Project/Data/Levels/Level_C2_01.asset";
        private const string InputPath = "Assets/_Project/Settings/Input/GameInput.inputactions";
        private const string WalkerPath = "Assets/_Project/Data/Enemies/Skitter.asset";
        private const int OpensAt = 5;
        private const int Waves = 6;
        private const float StartDelay = 1f;
        private const float Speed = 4f;
        private const float GameSecondsLimit = 240f;
        // A creature comes up on the sinkhole's cell; the emerge may set it a little aside.
        private const float AtTheSinkhole = 1.5f;
        private const int Seed = 7;
        private const int FrameLimit = 30000;

        private LevelContext _context;
        private float _timeScale;
        private readonly List<(int Wave, Vector3 At)> _spawned = new List<(int Wave, Vector3 At)>();

        [SetUp]
        public void SetUp()
        {
            _timeScale = Time.timeScale;
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = _timeScale;
            _context?.EnemySpawned.Unsubscribe(OnSpawned);
        }

        [UnityTest]
        public IEnumerator ASinkhole_IsHiddenThenWarnsThreeWavesAhead_AndItsFirstCreatureComesUpThere()
        {
            Vector2Int cell = default;
            yield return Load(level => cell = AddSinkhole(level));
            OriginDirector origins = _context.Origins;
            Assert.IsNotNull(origins, "the level has spawn origins");
            int sinkhole = origins.Count - 1;
            Assert.IsTrue(origins.IsSinkhole(sinkhole));
            Assert.AreEqual(OriginState.Closed, origins.StateOf(sinkhole), "nothing shows before its warning");
            var bursts = new List<int>();
            origins.Signalled += (origin, signal) =>
            {
                if (signal == OriginSignal.Burst)
                {
                    bursts.Add(origin);
                }
            };

            Time.timeScale = Speed;
            yield return UntilWave(1);
            Assert.AreEqual(OriginState.Closed, origins.StateOf(sinkhole), "wave 1: still unseen");
            Assert.AreEqual(0, origins.Countdown);
            Assert.IsNull(HudLine("Sinkhole"), "no words yet");

            yield return UntilWave(2);
            Assert.AreEqual(OriginState.Marked, origins.StateOf(sinkhole), "wave 2: the cracks show");
            Assert.AreEqual(3, origins.WarningOf(sinkhole));
            yield return UntilHud("Sinkhole opens in 3 waves");

            yield return UntilWave(4);
            Assert.AreEqual(1, origins.WarningOf(sinkhole));
            yield return UntilHud("Sinkhole opens next wave");

            yield return UntilWave(OpensAt);
            Assert.AreEqual(0, origins.Countdown, "no warning on its own wave");
            yield return Until(() => _spawned.Exists(s => s.Wave == OpensAt), "the first creature of its wave");
            Assert.IsNull(HudLine("Sinkhole"), "the words are gone once it is open");

            Vector3 hole = _context.Level.Grid.CellToWorld(cell);
            (int Wave, Vector3 At) first = _spawned.Find(s => s.Wave == OpensAt);
            Vector3 offset = first.At - hole;
            offset.y = 0f;
            Assert.Less(offset.magnitude, AtTheSinkhole, $"the first creature came up at {first.At}, the sinkhole is at {hole}");
            CollectionAssert.Contains(bursts, sinkhole, "the ground burst open");
            Assert.AreNotEqual(OriginState.Closed, origins.StateOf(sinkhole));
            Assert.AreNotEqual(OriginState.Marked, origins.StateOf(sinkhole));
        }

        [UnityTest]
        public IEnumerator TheShockwavesButton_IsHeld_OnTheKeyAndOnTheTrigger()
        {
            // The worker's Game view has no focus; the keys must reach the game anyway, as the pad's do. The settings
            // object stays (swapping it destroys the one in use); its two fields are put back afterwards.
            InputSettings settings = InputSystem.settings;
            InputSettings.EditorInputBehaviorInPlayMode editorInput = settings.editorInputBehaviorInPlayMode;
            InputSettings.BackgroundBehavior background = settings.backgroundBehavior;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputActionAsset asset = InputActionAsset.FromJson(File.ReadAllText(InputPath));
            var keyboard = InputSystem.AddDevice<Keyboard>("C2F6Keyboard");
            var pad = InputSystem.AddDevice<Gamepad>("C2F6Pad");
            var provider = new InputSystemProvider(asset, null, null);
            try
            {
                yield return null;
                Assert.IsFalse(provider.HeroAbilityHeld(0));

                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
                yield return null;
                yield return null;
                Assert.IsTrue(provider.HeroAbilityHeld(0), "F held");
                Assert.IsFalse(provider.HeroAbilityHeld(1), "the other slot's button is up");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                yield return null;
                Assert.IsFalse(provider.HeroAbilityHeld(0), "F let go");

                InputSystem.QueueStateEvent(pad, new GamepadState { leftTrigger = 1f });
                yield return null;
                yield return null;
                Assert.IsTrue(provider.HeroAbilityHeld(0), "the left trigger held");
                InputSystem.QueueStateEvent(pad, new GamepadState());
                yield return null;
                yield return null;
                Assert.IsFalse(provider.HeroAbilityHeld(0), "the trigger let go");
            }
            finally
            {
                provider.Dispose();
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(pad);
                Object.DestroyImmediate(asset);
                settings.editorInputBehaviorInPlayMode = editorInput;
                settings.backgroundBehavior = background;
            }
        }

        // ---------------------------------------------------------------- the level

        private IEnumerator Load(Action<SerializedObject> change)
        {
            SaveGuard.AssertIsolated();
            SceneManager.LoadScene(SceneNames.Boot);
            yield return null;
            yield return null;
            SaveGuard.UseMemoryProgress();
            var walker = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(WalkerPath);
            Assert.IsNotNull(walker);
            Services.Get<ProgressService>().MarkEnemySeen(walker.name);
            var catalog = Services.Get<CampaignCatalog>();
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(LevelPath);
            LevelDefinition copy = Changed(level, change);
            Services.Register(new LevelSession(copy, catalog.Difficulties[1], false, null, OwnWaves(walker, copy.Nests.Length), -1, Seed));
            SceneManager.LoadScene(SceneNames.Level);
            yield return Until(() => Services.TryGet(out _context) && _context.Level != null && _context.Origins != null, "the level");
            _spawned.Clear();
            _context.EnemySpawned.Subscribe(OnSpawned);
        }

        private void OnSpawned(Enemy enemy) => _spawned.Add((enemy.SentByWave, enemy.transform.position));

        // One walker at the gate a wave, and on the sinkhole's wave a pair written for the sinkhole (its number counts from 1).
        private static WaveDefinition[] OwnWaves(EnemyDefinition walker, int sinkholeNumber)
        {
            var waves = new WaveDefinition[Waves];
            for (int w = 0; w < Waves; w++)
            {
                SpawnGroup group = w + 1 == OpensAt
                    ? new SpawnGroup { Enemy = walker, Count = 2, Interval = 1f, Delay = 0.5f, Source = SpawnSource.Nest, Nest = sinkholeNumber }
                    : new SpawnGroup { Enemy = walker, Count = 1, Interval = 1f, Delay = 0f, Source = SpawnSource.Gate };
                waves[w] = new WaveDefinition(new[] { group }, 0f, StartDelay);
            }

            return waves;
        }

        // A sand sinkhole on plain ground beside the main road, halfway along it, opening on wave 5; no story to interrupt.
        private static Vector2Int AddSinkhole(SerializedObject level)
        {
            var definition = (LevelDefinition)level.targetObject;
            Vector2Int cell = GroundBeside(definition);
            level.FindProperty("_story").arraySize = 0;
            SerializedProperty nests = level.FindProperty("_nests");
            nests.arraySize++;
            SerializedProperty nest = nests.GetArrayElementAtIndex(nests.arraySize - 1);
            nest.FindPropertyRelative("Cell").vector2IntValue = cell;
            nest.FindPropertyRelative("Element").enumValueIndex = (int)Element.Sand;
            nest.FindPropertyRelative("OpensAtWave").intValue = OpensAt;
            return cell;
        }

        private static Vector2Int GroundBeside(LevelDefinition level)
        {
            Vector2Int[] road = level.MainRoad;
            for (int i = road.Length / 2; i < road.Length; i++)
            {
                foreach (Vector2Int offset in new[] { new Vector2Int(0, 3), new Vector2Int(0, -3), new Vector2Int(3, 0), new Vector2Int(-3, 0) })
                {
                    Vector2Int cell = road[i] + offset;
                    if (level.Grid.Contains(cell) && !level.Road.IsRoad(cell) && level.Terrain.KindAt(cell) == TerrainKind.Ground)
                    {
                        return cell;
                    }
                }
            }

            Assert.Fail("no plain ground beside the road");
            return default;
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

        // ---------------------------------------------------------------- waiting

        private IEnumerator UntilWave(int wave) => Until(() => _context.WaveNumber >= wave, $"wave {wave}");

        private IEnumerator UntilHud(string words) => Until(() => HudLine(words) != null, $"the HUD's words '{words}'");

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
