using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Game.Bosses;
using Game.Core;
using Game.Drones;
using Game.Enemies;
using Game.Levels;
using Game.Towers;
using Game.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    /// <summary>
    /// Round PT2 (Remco's playtest of 2026-12-12) on the Matriarch's Caldera, Medium, from the real start
    /// (<see cref="RoundP2Field"/>): below half her bar she marches on the base and hunts no more, no solid decoration stands
    /// in her body on the way, her trail is out soon after her death, three attack drones on her keep apart, and the HUD says
    /// she comes out of the lava. Only in a worker copy.
    /// </summary>
    public sealed class RoundPT2PlayTests
    {
        private const string Data = "Assets/_Project/Data/";
        private const float UnderHalf = 0.45f;
        private const float Lethal = 1e9f;
        // Game seconds she is watched at most on her way to the base: the whole road at her march pace and the gates in it.
        private const float MarchSeconds = 400f;
        // Her body without its outer tenth: she clears the way a few times a second, so a piece may touch her skin for a step.
        private const float BodyShare = 0.9f;
        // World units her place on her road may fall back by (a step round a gate, the turn onto the road): her own length.
        private const float FallBack = 3f;
        // Frames drones that arrived together get to fan out.
        private const float SettleSeconds = 3f;
        private const float StillTogether = 1f;
        private const float StepSlack = 1.3f;
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        private readonly RoundP2Field _f = new RoundP2Field();
        private readonly List<Enemy> _others = new List<Enemy>();
        // She of the first wave: the second wave brings another one, which the field helper then follows.
        private Enemy _her;
        private ContinentBossBrain _brain;

        private static EnemyDefinition Matriarch => AssetDatabase.LoadAssetAtPath<EnemyDefinition>(Data + "Enemies/CinderMatriarch.asset");

        private static LevelDefinition Caldera => AssetDatabase.LoadAssetAtPath<LevelDefinition>(Data + "Levels/Level_C2_20.asset");

        private HuntSignature Hunt => (HuntSignature)_brain.Signature;

        private EnvironmentInstancer Decor => ((BossField)RoundP2Field.Get(_brain, "_field")).Decor;

        private float BodyHalfWidth => Matriarch.Boss.BodyHalfWidth;

        [OneTimeSetUp]
        public void OnlyInAWorkerCopy() => SaveGuard.AssertIsolated();

        [SetUp]
        public void CountProblems() => _f.CountProblems();

        [TearDown]
        public void CleanUp()
        {
            Time.captureDeltaTime = 0f;
            _f.CleanUp();
        }

        private IEnumerator LoadTheField()
        {
            _others.Clear();
            // Twice: after her death the level goes on, so what she leaves behind can be watched.
            yield return _f.Load(seen: true, level: Caldera, boss: Matriarch, bossWaves: 2);
            _f.Context.EnemySpawned.Subscribe(enemy =>
            {
                if (enemy.Definition.Boss == null)
                {
                    _others.Add(enemy);
                }
            });
        }

        // Nothing but her walks, and the base is healed unless a case watches it.
        private void Hold(bool theBase)
        {
            for (int i = _others.Count - 1; i >= 0; i--)
            {
                if (_others[i] != null && _others[i].IsAlive)
                {
                    _others[i].Health.TakeDamage(Lethal);
                }

                _others.RemoveAt(i);
            }

            if (theBase)
            {
                _f.Context.BaseHealth.Heal(_f.Context.BaseHealth.Max);
            }
        }

        private IEnumerator UntilSheWalks()
        {
            yield return _f.SkippingLinesUntil(() =>
            {
                Hold(true);
                return _f.Boss != null && _f.Boss.IsAlive && _f.Brain.State == "Road" && !_f.Context.Held;
            }, "her on the road");
            _her = _f.Boss;
            _brain = _f.Brain;
        }

        private static Tower Build(string tower, Vector2Int cell)
        {
            var definition = AssetDatabase.LoadAssetAtPath<TowerDefinition>(Data + "Towers/" + tower + ".asset");
            var placement = Object.FindAnyObjectByType<PlacementController>();
            return (Tower)typeof(PlacementController).GetMethod("CreateTower", Hidden).Invoke(placement, new object[] { definition, cell, false });
        }

        // The finale. Catches a hunt, a brood walk or a way back below half her bar, a march no faster than her walk, a boss that
        // never reaches the base, a solid piece of decoration in her body, a fire that does not burn or outlives her, and a
        // trail that stays behind.
        [UnityTest]
        [Timeout(1200000)]
        public IEnumerator BelowHalfHerBar_SheMarchesOnTheBase_ThroughTheScenery_AndLeavesNoBurnBehind()
        {
            yield return LoadTheField();
            yield return _f.Deploy();
            yield return UntilSheWalks();
            Vector3[] road = _her.RemainingRoute();
            // Cold with a gun beside it by her road ahead: what she hunted above half her bar.
            Vector2Int cold = FreeCellNear(PointAhead(road, 8f));
            Build("Cryo", cold);
            Build("PulseRifle", FreeCellNear(_f.Context.Level.Grid.CellToWorld(cold)));
            Assert.IsFalse(Hunt.Marching, "she marches with her bar whole");

            LowerHerBar();
            var trail = Hunt.Trail;
            var rage = (RageGlowView)RoundP2Field.Get(Hunt, "_rage");
            float began = Time.time;
            float furthest = _her.PathProgress;
            float walked = 0f;
            float walking = 0f;
            float baseLow = _f.Context.BaseHealth.Max;
            float lastProgress = furthest;
            var states = new HashSet<string>();
            int touched = 0;
            string fault = null;
            yield return UntilGame(() =>
            {
                Hold(false);
                baseLow = Mathf.Min(baseLow, _f.Context.BaseHealth.Current);
                bool hit = baseLow < _f.Context.BaseHealth.Max;
                if (hit || !_her.IsAlive || _f.Context.Outcome != LevelOutcome.Running || Time.deltaTime <= 0f)
                {
                    return hit || !_her.IsAlive || _f.Context.Outcome != LevelOutcome.Running;
                }

                float now = _her.PathProgress;
                string state = _brain.State;
                states.Add(state);
                if (Hunt.Marching && state == "Road")
                {
                    walked += Mathf.Max(0f, now - lastProgress);
                    walking += Time.deltaTime;
                }

                fault = fault ?? (now < furthest - FallBack ? "she went back from " + furthest + " to " + now + " (" + state + ")" : null);
                furthest = Mathf.Max(furthest, now);
                lastProgress = now;
                touched += !_her.IsConcealed && state != "Climbing" && Decor.TouchesCrushable(_her.Position, BodyHalfWidth * BodyShare) ? 1 : 0;
                return false;
            }, MarchSeconds, "her at the base");

            Assert.IsNull(fault);
            Assert.IsTrue(Hunt.Marching, "she never turned");
            Assert.Less(baseLow, _f.Context.BaseHealth.Max, "she did not reach the base in " + (Time.time - began) + " game seconds");
            CollectionAssert.DoesNotContain(states, "Hunting");
            CollectionAssert.DoesNotContain(states, "Smelling");
            CollectionAssert.DoesNotContain(states, "Brooding");
            Assert.AreEqual(0, _brain.Record.Hunts, "a hunt on her march");
            Assert.GreaterOrEqual(_brain.Record.EggsLaid, 1, "she comes without her eggs");
            Assert.Greater(walked / Mathf.Max(0.1f, walking), Matriarch.Speed * 1.1f, "her march is no faster than her walk");
            Assert.AreEqual(0, touched, "frames with solid decoration in her body");
            Assert.IsTrue(rage.Burning, "nothing shows her rage");

            _her.Health.TakeDamage(Lethal);
            float died = Time.time;
            yield return UntilGame(() => Time.time - died > Matriarch.Boss.Hunt.TrailSeconds + 1f, 60f, "the trail's time");
            for (int slot = 0; slot < trail.Count; slot++)
            {
                Assert.IsFalse(trail.IsLive(slot), "a patch of her trail still burns");
            }

            Assert.IsFalse(rage.Burning, "her fire outlived her");
            Assert.AreEqual(0, VisiblePools(), "a glow pool of her trail is still drawn");
            Assert.AreEqual(0, _f.Problems, "a warning, error, exception or assert was logged");
        }

        private static int VisiblePools()
        {
            int count = 0;
            foreach (LavaTrailView view in Object.FindObjectsByType<LavaTrailView>())
            {
                foreach (Renderer renderer in view.GetComponentsInChildren<Renderer>())
                {
                    count += renderer.enabled && renderer.gameObject.name.Contains("Pool") ? 1 : 0;
                }
            }

            return count;
        }

        // Catches attack drones on one spot over her (57.png), and a drone that jumps to its station.
        [UnityTest]
        [Timeout(900000)]
        public IEnumerator ThreeAttackDronesOnHer_KeepApart_AndNeverJump()
        {
            yield return LoadTheField();
            yield return _f.Deploy();
            yield return UntilSheWalks();
            var controller = Object.FindAnyObjectByType<DroneController>();
            DroneDefinition attacker = Array.Find(_f.Context.Level.Drones, d => d.Kind == DroneKind.Attack);
            Assert.IsNotNull(attacker, "the level has no attack drone");
            for (int i = 0; i < 3; i++)
            {
                typeof(DroneController).GetMethod("Launch", Hidden).Invoke(controller, new object[] { attacker });
            }

            float together = 0f;
            float watched = 0f;
            float nearest = float.MaxValue;
            float jump = 0f;
            var last = new Vector3[3];
            for (int i = 0; i < 3; i++)
            {
                last[i] = controller.Drones[i].transform.position;
            }

            yield return UntilGame(() =>
            {
                Hold(true);
                if (Time.deltaTime <= 0f)
                {
                    return false;
                }

                bool fighting = true;
                for (int i = 0; i < 3; i++)
                {
                    Vector3 now = controller.Drones[i].transform.position;
                    jump = Mathf.Max(jump, Vector3.Distance(now, last[i]) / Time.deltaTime);
                    last[i] = now;
                    fighting &= controller.Drones[i].Activity == DroneActivity.Fighting;
                }

                together = fighting ? together + Time.deltaTime : 0f;
                if (together > SettleSeconds)
                {
                    watched += Time.deltaTime;
                    for (int i = 0; i < 3; i++)
                    {
                        nearest = Mathf.Min(nearest, RoundP2Field.Flat(last[i], last[(i + 1) % 3]));
                    }
                }

                return watched > 10f;
            }, 240f, "ten seconds of three drones at work on her");
            Assert.Greater(nearest, StillTogether, "two drones hang on one spot");
            Assert.Less(jump, attacker.Speed * StepSlack, "a drone jumped");
            Assert.AreEqual(0, _f.Problems, "a warning, error, exception or assert was logged");
        }

        // Catches the announcement Remco got (a boss on road 1) for one that rises out of the lava: the line under the preview,
        // the road strip, and the alarm's arrow.
        [UnityTest]
        [Timeout(900000)]
        public IEnumerator TheHud_SaysSheComesOutOfTheLava_AndPointsThere()
        {
            yield return LoadTheField();
            yield return _f.Deploy();
            var preview = Object.FindAnyObjectByType<WavePreviewView>();
            Assert.IsNotNull(preview, "no preview");
            WaveDefinition hers = _f.Context.NextWave;
            Assert.IsNotNull(BossApproach.Of(_f.Context.Level, hers).Boss, "her wave is not the next one");
            yield return null;
            Assert.IsTrue(preview.Arrival.Visible, "the preview does not say how she comes");
            Assert.AreEqual(Loc.Get("hud.boss_from_lava"), preview.Arrival.Words);

            var marker = Object.FindAnyObjectByType<BossMarkerView>();
            Vector3 told = default;
            bool heard = false;
            _f.Context.BossWaveStarted.Subscribe(() =>
            {
                heard = true;
                told = _f.Context.BossApproach.Point;
            });
            yield return _f.SkippingLinesUntil(() => heard, "the boss alarm");
            yield return null;
            Assert.AreEqual(TerrainKind.Lava, _f.Context.Level.Terrain.KindAt(_f.Context.Level.Grid.WorldToCell(told)), "the alarm's place is not in the lava");
            yield return _f.SkippingLinesUntil(() => _f.Boss != null && _f.Boss.IsAlive, "her coming");
            Assert.Less(RoundP2Field.Flat(told, _f.Boss.Position), 6f * _f.Cell, "she came up far from where she was told");
            Assert.IsNotNull(marker);
            Assert.AreEqual(0, _f.Problems, "a warning, error, exception or assert was logged");
        }

        // ---------------------------------------------------------------- helpers

        // Game time, at a fixed step so a slow machine plays the same fight.
        private IEnumerator UntilGame(Func<bool> done, float gameSeconds, string what)
        {
            Time.captureDeltaTime = 0.05f;
            float end = Time.time + gameSeconds;
            float stood = 0f;
            while (!done())
            {
                stood = Time.deltaTime > 0f ? 0f : stood + Time.unscaledDeltaTime;
                Assert.Less(Time.time, end, "never: " + what + ", she is " + _brain.State + " at " + _her.PathProgress);
                Assert.Less(stood, RoundP2Field.Patience, "the game stands still before " + what + ": outcome " + _f.Context.Outcome + ", held " + _f.Context.Held
                    + ", story " + _f.Context.StoryBusy + ", she is " + _brain.State + " at " + _her.PathProgress);
                _f.StepOn();
                yield return null;
            }

            Time.captureDeltaTime = 0f;
        }

        private void LowerHerBar()
        {
            for (int i = 0; i < 8 && _her.Health.BarFraction > UnderHalf; i++)
            {
                _her.Health.TakeDamage((_her.Health.BarFraction - UnderHalf) * (_her.Health.Max + _her.Health.ArmorMax) + 1f);
            }

            Assert.LessOrEqual(_her.Health.BarFraction, UnderHalf);
        }

        private static Vector3 PointAhead(Vector3[] route, float distance)
        {
            for (int i = 1; i < route.Length; i++)
            {
                float leg = Vector3.Distance(route[i - 1], route[i]);
                if (leg >= distance)
                {
                    return Vector3.Lerp(route[i - 1], route[i], distance / leg);
                }

                distance -= leg;
            }

            return route[route.Length - 1];
        }

        private Vector2Int FreeCellNear(Vector3 point)
        {
            var placement = Object.FindAnyObjectByType<PlacementController>();
            MethodInfo canBuild = typeof(PlacementController).GetMethod("CanBuildTower", Hidden);
            GridMap grid = _f.Context.Level.Grid;
            var best = new Vector2Int(-1, -1);
            float nearest = float.MaxValue;
            for (int x = 0; x < grid.Size.x; x++)
            {
                for (int y = 0; y < grid.Size.y; y++)
                {
                    var cell = new Vector2Int(x, y);
                    float distance = RoundP2Field.Flat(grid.CellToWorld(cell), point);
                    if (distance > 0.5f && distance < nearest && (bool)canBuild.Invoke(placement, new object[] { cell }))
                    {
                        nearest = distance;
                        best = cell;
                    }
                }
            }

            Assert.GreaterOrEqual(best.x, 0, "no free cell");
            return best;
        }
    }
}
