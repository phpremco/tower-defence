using System.Linq;
using Game.Core;
using Game.Editor;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// S5 round M4e (2026-11-28, looks only): a landmark glows on the ground as a pool or a ring instead of through a
    /// point light, a level may wear a road layer of its own (Basalt Gate's flagstones) and keep a decor kind plain.
    /// </summary>
    public sealed class RoundM4eTests
    {
        private const string BasaltGate = "C1_11";
        private const string HollowStrata = "C1_14";
        private static readonly string[] Imported = { "C1_11", "C1_12", "C1_13", "C1_14" };

        private static CampaignLevelSpec Spec(string key) => LevelSpecs.All.First(spec => spec.Key == key);
        private static LevelDefinition Level(string key) => AssetDatabase.LoadAssetAtPath<LevelDefinition>($"Assets/_Project/Data/Levels/Level_{key}.asset");

        [Test]
        public void EveryLandmark_GlowsOnTheGround_AsItsSpecSays()
        {
            foreach (string key in Imported)
            {
                LandmarkSpec spec = Spec(key).Look.Landmark;
                LevelLandmark landmark = Level(key).Landmarks[0];
                Assert.Greater(landmark.GlowStrength, 0f, key + ": a landmark without a glow is lost on a dark field");
                Assert.AreEqual(spec.GlowStrength, landmark.GlowStrength, 0.0001f, key);
                Assert.AreEqual(spec.GlowRadius, landmark.GlowRadius, 0.0001f, key);
                Assert.AreEqual(spec.GlowRing, landmark.GlowRing, 0.0001f, key);
                Assert.AreEqual(spec.EmissionGain, landmark.EmissionGain, 0.0001f, key);
                Assert.Less(landmark.GlowRing, landmark.GlowRadius, key + ": the ring's dark middle lies inside its reach");
            }
        }

        [Test]
        public void HollowStratasSinkhole_WearsARing_RoundTheFootOfItsMound()
        {
            LevelDefinition level = Level(HollowStrata);
            LevelLandmark sinkhole = level.Landmarks[0];
            EnvironmentMesh mesh = level.Theme.Environment.Landmark(sinkhole.Mesh);
            Bounds placed = mesh.Mesh.bounds;
            float foot = Mathf.Max(placed.extents.x, placed.extents.y) * sinkhole.Scale / level.CellSize;
            Assert.Greater(sinkhole.GlowRing, 0f, "a ring, not a pool: the mound would hide a pool's bright middle");
            Assert.Greater(sinkhole.GlowRadius, foot, "the ring reaches past the mound's foot");
        }

        [Test]
        public void ARing_IsAFlatAnnulus_OfItsOuterRadius()
        {
            var parent = new GameObject("RoundM4eTests ring");
            try
            {
                GameObject ring = GlowDecal.PlaceRing(parent.transform, Color.white, 2f, 4f);
                Bounds bounds = ring.GetComponent<MeshFilter>().sharedMesh.bounds;
                Assert.AreEqual(1f, bounds.extents.x, 0.001f, "the mesh is a unit ring; the transform carries the radius");
                Assert.AreEqual(0f, bounds.extents.y, 0.001f);
                Assert.AreEqual(4f, ring.transform.localScale.x, 0.001f);
                float nearest = ring.GetComponent<MeshFilter>().sharedMesh.vertices.Min(vertex => vertex.magnitude);
                Assert.AreEqual(0.5f, nearest, 0.001f, "the hole is the inner radius' share of the outer");
            }
            finally
            {
                Object.DestroyImmediate(parent);
            }
        }

        [Test]
        public void BasaltGate_WearsItsOwnRoad_AndKeepsItsBouldersPlain()
        {
            LevelDefinition level = Level(BasaltGate);
            var continent = AssetDatabase.LoadAssetAtPath<LevelDefinition>("Assets/_Project/Data/Levels/Level_C1_01.asset");
            Assert.AreNotSame(continent.Theme.Environment.Road.Albedo(false), level.Theme.Environment.Road.Albedo(false), "the road is not the continent's cobble");
            Assert.AreSame(level.Theme.Environment.Ground.Albedo(false), level.Theme.Environment.Road.Albedo(false), "basalt on basalt");
            Assert.Greater(level.Theme.RoadTint.maxColorComponent, 1f, "so the road is lifted to read against its ground");
            Assert.IsTrue(level.Theme.IsPlain(PropKind.Boulder));
            Assert.IsFalse(continent.Theme.IsPlain(PropKind.Boulder), "no older level keeps a kind plain");
            Assert.AreEqual(Color.white, continent.Theme.RoadTint, "nor lifts its road");
        }
    }
}
