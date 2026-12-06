using System;
using System.Reflection;
using System.Text.RegularExpressions;
using Game.Bosses;
using Game.Core;
using Game.Enemies;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    /// <summary>
    /// Round B2 (rulings 168 and 169): F3's cameo rock (drawn behind the body, no depth, settling at its end) merged with
    /// the boss scenes' rise. The rise's rock breaks in <c>BreakCameoRock</c>, so the merge puts it behind there, after
    /// <c>Burst</c>. Private methods are called by reflection, as in <see cref="BurrowCameoRockTests"/>; nothing here
    /// renders, runs a frame or a real fight.
    /// </summary>
    public sealed class RoundB2MergeTests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private const string LevelPath = "Assets/_Project/Data/Levels/Level_C1_20.asset";
        private const string BossPath = "Assets/_Project/Data/Enemies/Gravemaw.asset";
        private const int Dormant = 0;
        private const int Telegraph = 1;
        private const int Burst = 2;

        private static readonly Vector3 At = new Vector3(3f, 0.02f, 4f);
        private static readonly Regex EditModeDestroy = new Regex("Destroy may not be called from edit mode");

        private GameObject _camera;
        private BurrowSpotView _view;
        private EnvironmentMesh[] _pieces;
        private Material[] _materials;
        private LevelDefinition _level;
        private object _rock;

        [SetUp]
        public void SetUp()
        {
            _camera = new GameObject("Camera") { tag = "MainCamera" };
            _camera.AddComponent<Camera>();
            _camera.transform.rotation = Quaternion.Euler(44f, 16f, 0f);
            _view = new GameObject("BurrowSpots").AddComponent<BurrowSpotView>();
            _level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(LevelPath);

            EnvironmentSet set = _level.Theme.Environment;
            _pieces = (EnvironmentMesh[])Get(_view, "_pieces");
            _materials = (Material[])Get(_view, "_materials");
            string[] names = { BurrowSpotView.DormantName, BurrowSpotView.TelegraphName, BurrowSpotView.BurstName };
            for (int i = 0; i < names.Length; i++)
            {
                _pieces[i] = set.Landmark(names[i]);
                _materials[i] = new Material(_pieces[i].MaterialFor(false));
            }

            // Only what BreakCameoRock and Open read: the impact event and FocusActive. No projectiles, so no game dust.
            Set(_view, "_context", new LevelContext(_level, null, null, null, null, null, null, null, null, null, 1, true));
            _rock = Call("BuildRock", At, 1);
            // As Build does: the spot is the rock's own point, and Open and ShowCameo find it in the list.
            Set(_rock, "Spot", At);
            ((System.Collections.IList)Get(_view, "_rocks")).Add(_rock);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (string field in new[] { "_behindMesh", "_behindMaterial", "_cameoBody" })
            {
                var owned = (Object)Get(_view, field);
                if (owned is Transform body)
                {
                    owned = body.gameObject;
                }

                if (owned != null)
                {
                    Object.DestroyImmediate(owned);
                }
            }

            foreach (Material material in _materials)
            {
                Object.DestroyImmediate(material);
            }

            Object.DestroyImmediate(_view.gameObject);
            Object.DestroyImmediate(_camera);
        }

        // The merge's two lines: without them the rise's rock is the plain burst rock, with depth, over the rising body.
        [Test]
        public void TheRisesRock_IsDrawnBehind_AfterItBreaks()
        {
            Call("Wear", _rock, StateOf(Telegraph));
            Set(_view, "_cameoRock", _rock);
            Call("BreakCameoRock");

            Assert.AreEqual(StateOf(Burst), Get(_rock, "State"));
            Assert.IsTrue((bool)Get(_rock, "Cameo"), "Burst's Wear clears it, so it must be set after");
            Assert.AreSame(_rock, Get(_view, "_behind"));
            Assert.IsTrue((bool)Get(_view, "_cameoRising"));
            Mesh behindMesh = (Mesh)Get(_view, "_behindMesh");
            Assert.IsNotNull(behindMesh);
            Assert.AreSame(behindMesh, Filter().sharedMesh, "the sorted copy, not the plain burst mesh");
            Material behind = Drawn().sharedMaterial;
            Assert.AreSame(Get(_view, "_behindMaterial"), behind);
            Assert.AreEqual(SurfaceMaterials.UnitShaderName, behind.shader.name);
            Assert.AreEqual(0f, behind.GetFloat("_ZWrite"), "no depth: it cannot hide the body");
            Assert.IsFalse(behind.GetShaderPassEnabled("DepthOnly"));
            Assert.IsFalse(behind.GetShaderPassEnabled("DepthNormals"));
        }

        // As F3's cameo rock: dormant at its end, its look settling, then the plain dormant rock in place.
        [Test]
        public void TheRisesRock_SettlesAtItsEnd_AndIsPlainAfter()
        {
            Set(_view, "_cameoRock", _rock);
            Call("BreakCameoRock");
            // Its time is up: the view's own Update takes the cameo branch. Settle wears Dormant, which frees the sorted copy.
            Set(_rock, "Age", (float)Get(_rock, "Seconds"));
            LogAssert.Expect(LogType.Error, EditModeDestroy);
            Call("Update");

            Assert.AreSame(_rock, Get(_view, "_settling"));
            Transform rubble = (Transform)Get(_view, "_rubble");
            Assert.IsTrue(rubble.gameObject.activeSelf);
            Assert.AreEqual(StateOf(Dormant), Get(_rock, "State"));
            Assert.IsFalse((bool)Get(_rock, "Cameo"));
            Assert.IsNull(Get(_view, "_behind"));

            Call("TickSettle", 10f);
            Assert.IsNull(Get(_view, "_settling"));
            Assert.IsFalse(rubble.gameObject.activeSelf);
            Assert.AreEqual(At, Holder().position);
            AssertPlain(Dormant);
        }

        // Skipped while the rock still heaved: DropCameo lays it down, and it was never put behind.
        [Test]
        public void ARiseSkippedBeforeTheBreak_LeavesNoBehindRock_NorRubble()
        {
            Call("Wear", _rock, StateOf(Telegraph));
            Set(_view, "_cameoRock", _rock);
            Call("DropCameo");

            Assert.AreEqual(StateOf(Dormant), Get(_rock, "State"));
            Assert.IsNull(Get(_view, "_behind"));
            Assert.IsNull(Get(_view, "_behindMesh"));
            Assert.IsNull(Get(_view, "_settling"));
            var rubble = (Transform)Get(_view, "_rubble");
            Assert.IsTrue(rubble == null || !rubble.gameObject.activeSelf);
            AssertPlain(Dormant);
            Assert.AreEqual(0, _view.Raised);
        }

        // F3 never showed a fight rise opening the same rock while it is behind or settling: Wear must end both.
        [Test]
        public void AFightRiseOpeningTheSettlingRock_EndsTheSettle_AndIsPlain()
        {
            var rise = new BossRise(BossRiseKind.Burrow, ModelClipRole.SurfaceThrow, At, At);
            Set(_view, "_cameoRock", _rock);

            // While it is behind.
            Call("BreakCameoRock");
            Assert.AreSame(_rock, Get(_view, "_behind"));
            LogAssert.Expect(LogType.Error, EditModeDestroy);
            _view.Open(rise);
            Assert.IsNull(Get(_view, "_behind"));
            Assert.IsFalse((bool)Get(_rock, "Cameo"));
            AssertPlain(Burst);

            // While it settles.
            Call("BreakCameoRock");
            Set(_rock, "Age", (float)Get(_rock, "Seconds"));
            LogAssert.Expect(LogType.Error, EditModeDestroy);
            Call("Update");
            Assert.AreSame(_rock, Get(_view, "_settling"));
            _view.Open(rise);
            Assert.IsNull(Get(_view, "_settling"));
            Assert.IsFalse(((Transform)Get(_view, "_rubble")).gameObject.activeSelf);
            Assert.AreEqual(At, Holder().position, "the settle's sinking left behind");
            Assert.IsFalse((bool)Get(_rock, "Cameo"));
            AssertPlain(Burst);
        }

        // A scene without a stop (no way out) shows the plain cameo: F3's v3 still puts that rock behind.
        [Test]
        public void ThePlainCameo_StillPutsItsRockBehind()
        {
            var boss = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(BossPath);
            var scene = new GameObject("Scene").AddComponent<FocusDirector>();
            try
            {
                _view.ShowCameo(At, boss, scene, 5f, null);
                Assert.IsNull(Get(_view, "_cameoWay"), "the plain path, not the rise");
                Assert.IsNotNull(_view.CameoBody);
                Assert.AreEqual(StateOf(Burst), Get(_rock, "State"));
                Assert.IsTrue((bool)Get(_rock, "Cameo"));
                Assert.AreSame(_rock, Get(_view, "_behind"));
                Assert.AreSame(Get(_view, "_behindMaterial"), Drawn().sharedMaterial);
                Assert.AreEqual(0f, Drawn().sharedMaterial.GetFloat("_ZWrite"));
            }
            finally
            {
                Object.DestroyImmediate(scene.gameObject);
            }
        }

        private void AssertPlain(int state)
        {
            Assert.AreSame(_pieces[state].Mesh, Filter().sharedMesh);
            Assert.AreSame(_materials[state], Drawn().sharedMaterial);
        }

        private object StateOf(int state) => Enum.ToObject(Get(_rock, "State").GetType(), state);

        private MeshFilter Filter() => (MeshFilter)Get(_rock, "Filter");

        private MeshRenderer Drawn() => (MeshRenderer)Get(_rock, "Renderer");

        private Transform Holder() => (Transform)Get(_rock, "Holder");

        private object Call(string method, params object[] arguments) => typeof(BurrowSpotView).GetMethod(method, Hidden).Invoke(_view, arguments);

        private static FieldInfo Field(object owner, string field) => owner.GetType().GetField(field, Hidden | BindingFlags.Public);

        private static object Get(object owner, string field) => Field(owner, field).GetValue(owner);

        private static void Set(object owner, string field, object value) => Field(owner, field).SetValue(owner, value);
    }
}
