using Game.Editor;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests
{
    /// <summary>
    /// Round C2-F8a: Ashen Reach's look kit 1. The themes of levels 1 to 5 exist before their levels (the import keeps a
    /// theme that exists), wear the continent's set with the layers their looks name (each with its Low maps), and every
    /// landmark and new decoration piece a look counts on is in the set, so a level never stands on a missing mesh.
    /// </summary>
    public sealed class AshenLookTests
    {
        private const string LevelFolder = "Assets/_Project/Data/Levels";
        private const string SetPath = "Assets/_Project/Data/Art/Environment/AshenReach.asset";

        private static VisualTheme Theme(string key) => AssetDatabase.LoadAssetAtPath<VisualTheme>($"{LevelFolder}/Theme_{key}.asset");

        private static EnvironmentSet Set() => AssetDatabase.LoadAssetAtPath<EnvironmentSet>(SetPath);

        [Test]
        public void EveryAshenLook_HasATintAndALandmarkTheSetHolds()
        {
            EnvironmentSet set = Set();
            Assert.That(set, Is.Not.Null, SetPath);
            foreach (string key in LevelSpecs.AshenLookKeys)
            {
                LookSpec look = LevelSpecs.AshenLook(key, default);
                Assert.That(LevelSpecs.AshenTint(key), Is.Not.Empty, key);
                Assert.That(look?.Landmark, Is.Not.Null, key);
                EnvironmentMesh landmark = set.Landmark(look.Landmark.Mesh);
                Assert.That(landmark, Is.Not.Null, $"{key}: {look.Landmark.Mesh} is not in the set");
                Assert.That(landmark.MaterialFor(true), Is.Not.Null, $"{key}: {look.Landmark.Mesh} has no Low material");
            }
        }

        [Test]
        public void AshenThemes_WearTheContinentsSetWithTheirLayers()
        {
            EnvironmentSet set = Set();
            foreach (string key in LevelSpecs.AshenLookKeys)
            {
                VisualTheme theme = Theme(key);
                Assert.That(theme, Is.Not.Null, $"Theme_{key} is missing");
                Assert.That(theme.Environment, Is.Not.Null, key);
                Assert.That(theme.Environment.Prefix, Is.EqualTo(set.Prefix), $"{key} wears another continent's set");
                LookSpec look = LevelSpecs.AshenLook(key, default);
                AssertLayer(key, theme.Environment.Ground, look.GroundLayer);
                AssertLayer(key, theme.Environment.GroundAlt, look.AltLayer);
                AssertLayer(key, theme.Environment.Road, look.RoadLayer);
            }
        }

        [Test]
        public void AshenThemes_WearTheContinentsMistOrTheirOwn()
        {
            Assert.That(Theme("C2_01").Mist, Is.EqualTo(AssetDatabase.LoadAssetAtPath<MistDefinition>(ProjectGenerator.AshenMistPath)));
            foreach (string key in LevelSpecs.AshenLookKeys)
            {
                LookSpec look = LevelSpecs.AshenLook(key, default);
                if (!string.IsNullOrEmpty(look.Mist))
                {
                    Assert.That(AssetDatabase.GetAssetPath(Theme(key).Mist), Is.EqualTo($"{LevelFolder}/Mist_{key}.asset"), key);
                }
            }
        }

        [Test]
        public void AshenDecor_NewKindsAreTheContinentsOwnPieces()
        {
            EnvironmentSet set = Set();
            AssertDecor(set, PropKind.Column, "Decor_AshPillar");
            AssertDecor(set, PropKind.Spike, "Decor_GlassShard");
            AssertDecor(set, PropKind.IceShard, "Decor_GlassShard");
            AssertDecor(set, PropKind.Scree, "Decor_Vent");
        }

        // A layer the look names is that tiling set, with Low maps of its own; a look that names none keeps the set's.
        private static void AssertLayer(string key, EnvironmentLayer layer, string named)
        {
            Assert.That(layer != null && layer.IsValid, Is.True, $"{key}: a layer is empty");
            if (string.IsNullOrEmpty(named))
            {
                return;
            }

            Assert.That(layer.Albedo(false).name, Does.Contain($"_{named}_"), key);
            Assert.That(layer.Albedo(true), Is.Not.SameAs(layer.Albedo(false)), $"{key}: {named} has no Low albedo");
        }

        private static void AssertDecor(EnvironmentSet set, PropKind kind, string piece)
        {
            EnvironmentDecor decor = set.Decor(kind);
            Assert.That(decor, Is.Not.Null, kind.ToString());
            foreach (EnvironmentMesh variant in decor.Variants)
            {
                Assert.That(variant.Name, Does.Contain(piece), kind.ToString());
            }
        }
    }
}
