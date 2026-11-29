using Game.Core;
using Game.Enemies;
using Game.Hero;
using Game.Levels;
using Game.PathObjects;
using Game.Towers;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests
{
    /// <summary>
    /// S5 round M2: the content levels 11 to 20 reward and field exists as data with its art (the Acid Sprayer, the
    /// Lichenhide, Field Repair, the R.A.T.), no level of 1 to 10 lists any of it, and the looks of levels 8 and 10
    /// wear their own ground.
    /// </summary>
    public sealed class RoundM2Tests
    {
        private const string FirstLevelOfTheNewContent = "Level_C1_15";
        private const string Data = "Assets/_Project/Data/";

        private static T Load<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(Data + path + ".asset");
            Assert.IsNotNull(asset, path);
            return asset;
        }

        [Test]
        public void TheAcidSprayer_LaysAFilm_OnTheGroundOnly_AndEveryStepImprovesIt()
        {
            var sprayer = Load<TowerDefinition>("Towers/AcidSprayer");
            Assert.IsTrue(sprayer.LaysCondition);
            Assert.IsNull(sprayer.ConditionProblem());
            Assert.IsNull(sprayer.StepProblem());
            Assert.AreEqual(DamageType.Acid, sprayer.DamageType);
            Assert.AreEqual(TargetLayers.Ground, sprayer.Targets);
            CollectionAssert.AreEqual(new[] { TowerRole.Corrosion }, sprayer.Roles);
            Assert.AreEqual(0.055f, sprayer.GetLevel(0).ConditionShare, 1e-4f);
            Assert.AreEqual(6f, sprayer.GetLevel(0).ConditionSeconds, 1e-4f);
            Assert.AreEqual(30f, sprayer.GetLevel(0).ConditionCap, 1e-4f);
            Assert.Greater(sprayer.GetLevel(1).ConditionShare, sprayer.GetLevel(0).ConditionShare, "Stronger reagent");
            Assert.Greater(sprayer.GetLevel(2).ConditionSeconds, sprayer.GetLevel(1).ConditionSeconds, "Clinging film");
            Assert.IsNotNull(sprayer.Art, "the recoloured Tower_Acid");
            // A film does not stack, so a step must cost less than a second sprayer.
            Assert.Less(sprayer.GetLevel(1).Cost, sprayer.GetLevel(0).Cost);
            Assert.Less(sprayer.GetLevel(2).Cost, sprayer.GetLevel(0).Cost);
        }

        [Test]
        public void TheLichenhide_RegrowsItsBody_HasNoPlate_AndWearsItsRosettes()
        {
            var lichenhide = Load<EnemyDefinition>("Enemies/Lichenhide");
            Assert.AreEqual(300f, lichenhide.MaxHealth, 1e-3f);
            Assert.AreEqual(0f, lichenhide.Armor, 1e-3f);
            Assert.AreEqual(0.7f, lichenhide.Speed, 1e-3f);
            Assert.AreEqual(0.05f, lichenhide.RegrowPerSecond, 1e-4f);
            Assert.AreEqual(1.2f, lichenhide.RegrowDelay, 1e-4f);
            Assert.IsNotNull(lichenhide.Art);
            Assert.AreEqual(6, lichenhide.Art.ShedBones.Length, "six rosettes, shed with the body and grown back with it");
            Assert.GreaterOrEqual(lichenhide.Art.IndexOf(ModelClipRole.Attack), 0);
        }

        [Test]
        public void FieldRepair_TakesGateRepairsSlot_OnceThePerkIsOwned()
        {
            var gate = Load<HeroAbilityDefinition>("Hero/Abilities/Ability_GateRepair");
            var field = Load<HeroAbilityDefinition>("Hero/Abilities/Ability_FieldRepair");
            var perk = Load<HeroPerkDefinition>("Hero/Perks/Perk_FieldRepair");
            Assert.AreSame(perk, gate.UpgradedBy);
            Assert.AreSame(field, gate.UpgradedTo);
            Assert.AreEqual(HeroAbilityKind.FieldRepair, field.Kind);
            Assert.AreEqual(0.4f, field.Fraction, 1e-4f);
            Assert.AreEqual(0.3f, field.StructureFraction, 1e-4f);
            Assert.AreEqual(3.5f, field.Radius, 1e-4f);
            Assert.IsNull(field.UpgradedBy, "the upgrade is the end of its line");
        }

        [Test]
        public void TheRat_HasTheAcceptedNumbers_AndItsParkTake()
        {
            var rat = Load<PathObjectDefinition>("PathObjects/GroundDrone");
            Assert.AreEqual(PathObjectLook.GroundDrone, rat.Look);
            Assert.AreEqual(2f, rat.Speed, 1e-4f);
            Assert.AreEqual(10f, rat.Damage, 1e-4f, "ram");
            Assert.AreEqual(8f, rat.ShotDamage, 1e-4f);
            Assert.AreEqual(0.3f, rat.ShotInterval, 1e-4f);
            Assert.AreEqual(20f, rat.EscortSeconds, 1e-4f);
            Assert.AreEqual(20f, rat.ParkSeconds, 1e-4f);
            Assert.AreEqual(110, rat.Cost);
            Assert.IsNotNull(rat.Art);
            Assert.AreEqual("Gadget_RAT", rat.Art.name);
            Assert.GreaterOrEqual(rat.Art.IndexOf(ModelClipRole.Work), 0, "Park");
            Assert.GreaterOrEqual(rat.Art.IndexOf(ModelClipRole.Fire), 0);
        }

        [Test]
        public void NoLevelBeforeLichenTerraces_ListsTheNewContent()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>(Data + "Levels/CampaignCatalog.asset");
            var sprayer = Load<TowerDefinition>("Towers/AcidSprayer");
            var lichenhide = Load<EnemyDefinition>("Enemies/Lichenhide");
            var rat = Load<PathObjectDefinition>("PathObjects/GroundDrone");
            bool ratGranted = false;
            foreach (MapNode node in catalog.Nodes)
            {
                LevelDefinition level = node.Level;
                if (level == null)
                {
                    continue;
                }

                // S5 M6b (2026-11-29, FLAGGED for the curator): Molten Stair rewards the R.A.T. (specs v2), so the levels
                // after it list it (Kestrel Drop's ORA line on its first use); it was "no level at all" while no level
                // granted it.
                if (!ratGranted)
                {
                    CollectionAssert.DoesNotContain(level.PathObjects, rat, level.name);
                }

                ratGranted |= level.Reward.NewPathObjects != null && System.Array.IndexOf(level.Reward.NewPathObjects, rat) >= 0;
                // S5 M5 (2026-11-28): Lichen Terraces grants the sprayer and shows the first Lichenhides; the list holds
                // for the levels before it (RoundM5Tests holds the levels from it on).
                if (string.CompareOrdinal(level.name, FirstLevelOfTheNewContent) >= 0)
                {
                    continue;
                }

                CollectionAssert.DoesNotContain(level.AvailableTowers, sprayer, level.name);
                Assert.AreNotSame(sprayer, level.Reward.NewTower, level.name);
                foreach (DifficultyProfile difficulty in catalog.Difficulties)
                {
                    foreach (WaveDefinition wave in level.GetWaves(difficulty))
                    {
                        foreach (SpawnGroup group in wave.Groups)
                        {
                            Assert.AreNotSame(lichenhide, group.Enemy, $"{level.name} {difficulty.name}");
                        }
                    }
                }
            }
        }

        [Test]
        public void PrismCauseway_WearsGlass_AndThousandSteps_SlateOnItsTerraces()
        {
            EnvironmentSet continent = Load<EnvironmentSet>("Art/Environment/CrystalPlains");
            EnvironmentSet causeway = Load<VisualTheme>("Levels/Theme_C1_08").Environment;
            EnvironmentSet steps = Load<VisualTheme>("Levels/Theme_C1_10").Environment;
            Assert.AreEqual("Glass_Albedo", causeway.Ground.Albedo(false).name);
            Assert.AreSame(continent.GroundAlt.Albedo(false), causeway.GroundAlt.Albedo(false));
            Assert.AreEqual("Slate_Albedo", steps.GroundAlt.Albedo(false).name);
            Assert.AreSame(continent.Ground.Albedo(false), steps.Ground.Albedo(false));
            Assert.Greater(steps.PlateauTop, 0f, "the second layer lies on raised ground");
            // The pieces a level places by name.
            foreach (string piece in new[] { CausewayBuilder.SpanName, CausewayBuilder.HeadName, "SupplyPod_Closed", "SupplyPod_Open", "Landmark_Colonnade", "SurfaceRock_Burst" })
            {
                Assert.IsNotNull(continent.Landmark(piece), piece);
                Assert.IsNotNull(causeway.Landmark(piece), piece + " on the level's variant");
            }
        }

        [Test]
        public void SpencerAndTheGravemaw_CarryTheirNewTakes()
        {
            var hero = Load<HeroDefinition>("Hero/Commander");
            Assert.GreaterOrEqual(hero.Art.Body.IndexOf(ModelClipRole.SlashWide), 0, "Slash_Wide");
            Assert.Greater(hero.Art.Body.Clips[hero.Art.Body.IndexOf(ModelClipRole.SlashWide)].EventSeconds, 0f, "its hit moment");
            var gravemaw = Load<ModelArtDefinition>("Art/Gravemaw");
            Assert.GreaterOrEqual(gravemaw.IndexOf(ModelClipRole.Exposed), 0);
            Assert.GreaterOrEqual(gravemaw.IndexOf(ModelClipRole.ExposedLoop), 0);
            Assert.IsTrue(System.Array.Exists(gravemaw.Parts, part => part.Object == "Gravemaw_WeakPoint"), "the vent gland is a part of its own");
        }
    }
}
