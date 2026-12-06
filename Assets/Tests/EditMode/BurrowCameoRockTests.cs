using System;
using System.Reflection;
using System.Text.RegularExpressions;
using Game.Bosses;
using Game.Core;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace Game.Tests
{
    /// <summary>
    /// The cameo's burst rock (level 20, wave 29) never covers the boss: it is drawn behind the body and leaves no
    /// depth until it wears another state. A rock a fight rise bursts is the plain one.
    /// </summary>
    public sealed class BurrowCameoRockTests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private const string LevelPath = "Assets/_Project/Data/Levels/Level_C1_20.asset";
        private const int Dormant = 0;
        private const int Burst = 2;

        private static readonly Vector3 At = new Vector3(3f, 0.02f, 4f);

        private GameObject _camera;
        private BurrowSpotView _view;
        private EnvironmentMesh[] _pieces;
        private Material[] _materials;
        private object _rock;

        [SetUp]
        public void SetUp()
        {
            _camera = new GameObject("Camera") { tag = "MainCamera" };
            _camera.AddComponent<Camera>();
            _camera.transform.rotation = Quaternion.Euler(44f, 16f, 0f);
            _view = new GameObject("BurrowSpots").AddComponent<BurrowSpotView>();

            EnvironmentSet set = AssetDatabase.LoadAssetAtPath<LevelDefinition>(LevelPath).Theme.Environment;
            _pieces = (EnvironmentMesh[])Get(_view, "_pieces");
            _materials = (Material[])Get(_view, "_materials");
            string[] names = { BurrowSpotView.DormantName, BurrowSpotView.TelegraphName, BurrowSpotView.BurstName };
            for (int i = 0; i < names.Length; i++)
            {
                _pieces[i] = set.Landmark(names[i]);
                _materials[i] = new Material(_pieces[i].MaterialFor(false));
            }

            _rock = Call("BuildRock", At, 1);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (string field in new[] { "_behindMesh", "_behindMaterial" })
            {
                UnityEngine.Object.DestroyImmediate((UnityEngine.Object)Get(_view, field));
            }

            foreach (Material material in _materials)
            {
                UnityEngine.Object.DestroyImmediate(material);
            }

            UnityEngine.Object.DestroyImmediate(_view.gameObject);
            UnityEngine.Object.DestroyImmediate(_camera);
        }

        [Test]
        public void FarToNear_KeepsEveryTriangle_FurthestFirst()
        {
            var points = new[]
            {
                new Vector3(0f, 0f, 1f), new Vector3(1f, 0f, 1f), new Vector3(0f, 1f, 1f),
                new Vector3(0f, 0f, 5f), new Vector3(1f, 0f, 5f), new Vector3(0f, 1f, 5f),
                new Vector3(0f, 0f, 3f), new Vector3(1f, 0f, 3f), new Vector3(0f, 1f, 3f),
            };
            int[] sorted = BurrowSpotView.FarToNear(points, new[] { 0, 1, 2, 4, 5, 3, 8, 6, 7 }, Vector3.forward);
            CollectionAssert.AreEqual(new[] { 4, 5, 3, 8, 6, 7, 0, 1, 2 }, sorted, "the corners of a triangle stay in order: it faces the same way");
        }

        [Test]
        public void ARockAFightBursts_IsThePlainOne()
        {
            Call("Burst", _rock);
            AssertPlain(Burst);
            Assert.IsFalse((bool)Get(_rock, "Cameo"), "it changes back as it always did");
            Assert.IsNull(Get(_view, "_behind"));
        }

        [Test]
        public void TheCameosRock_LeavesNoDepth_AndIsPlainAgainInItsNextState()
        {
            Call("Burst", _rock);
            Call("PutBehind", _rock);
            Material behind = Drawn().sharedMaterial;
            Assert.AreEqual(SurfaceMaterials.UnitShaderName, behind.shader.name);
            Assert.AreEqual(0f, behind.GetFloat("_ZWrite"));
            Assert.AreEqual(0f, behind.GetFloat("_RimStrength"));
            Assert.Greater(behind.renderQueue, (int)RenderQueue.Geometry, "after the ground");
            Assert.Less(behind.renderQueue, (int)RenderQueue.GeometryLast, "and before everything see-through");
            Assert.IsFalse(behind.GetShaderPassEnabled("DepthOnly"));
            Assert.IsFalse(behind.GetShaderPassEnabled("DepthNormals"));
            CollectionAssert.AreEquivalent(_pieces[Burst].MaterialFor(false).shaderKeywords, behind.shaderKeywords, "lit as the scenery");

            // The copy of the mesh is freed with Destroy, which edit mode refuses.
            LogAssert.Expect(LogType.Error, new Regex("Destroy may not be called from edit mode"));
            Call("Wear", _rock, Enum.ToObject(Get(_rock, "State").GetType(), Dormant));
            AssertPlain(Dormant);
            Assert.IsNull(Get(_view, "_behind"));
        }

        [Test]
        public void TheCameosRock_StartsItsReturnAsItLay_AndEndsDormantInPlace()
        {
            Call("Burst", _rock);
            Call("Settle", _rock);
            Transform rubble = (Transform)Get(_view, "_rubble");
            Assert.IsTrue(rubble.gameObject.activeSelf);
            Assert.AreEqual(new Vector3(0.9f, 1.2f, 0.9f), rubble.localScale, "the rubble as it lay");
            Assert.Less(Holder().position.y + Drawn().bounds.size.y, At.y + Drawn().bounds.size.y, "the mound still under the ground");

            Call("TickSettle", 10f);
            Assert.IsFalse(rubble.gameObject.activeSelf);
            Assert.IsNull(Get(_view, "_settling"));
            Assert.AreEqual(At, Holder().position);
            AssertPlain(Dormant);
        }

        private void AssertPlain(int state)
        {
            Assert.AreSame(_pieces[state].Mesh, ((MeshFilter)Get(_rock, "Filter")).sharedMesh);
            Assert.AreSame(_materials[state], Drawn().sharedMaterial);
        }

        private MeshRenderer Drawn() => (MeshRenderer)Get(_rock, "Renderer");

        private Transform Holder() => (Transform)Get(_rock, "Holder");

        private object Call(string method, params object[] arguments) => typeof(BurrowSpotView).GetMethod(method, Hidden).Invoke(_view, arguments);

        private static object Get(object owner, string field) => owner.GetType().GetField(field, Hidden | BindingFlags.Public).GetValue(owner);
    }
}
