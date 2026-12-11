using System.Collections.Generic;
using System.Reflection;
using Game.Balance;
using Game.Combat;
using Game.Core;
using Game.Editor;
using Game.Hero;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Round C2-F1, Crysium Rounds (STORY.md, Ashen Reach's pistol upgrade): one pistol shot passes through the creature it
    /// was aimed at into the one behind it on the line of fire. Without the perk the shot stops in its target, as on
    /// Crystal Plains; the ledger counts the second body only once the perk is owned, and the input hash only once a
    /// level grants it.
    /// </summary>
    public sealed class CrysiumRoundsTests
    {
        private const string PerkFolder = "Assets/_Project/Data/Hero/Perks";
        private const string HeroPath = "Assets/_Project/Data/Hero/Commander.asset";
        private const float Damage = 10f;
        private const float GunReach = 6f;
        private const float BladeReach = 0.5f;
        private static readonly BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

        private sealed class Body : ITargetable
        {
            public Vector3 Position { get; set; }
            public bool IsAlive => true;
            public TargetLayers Layer => TargetLayers.Ground;
            public float DistanceToGoal { get; set; }
            public float Taken { get; private set; }

            public void TakeDamage(float amount) => Taken += amount;

            public void ApplySlow(float speedFactor, float seconds)
            {
            }
        }

        private sealed class Guarded : IGuardable
        {
            public Vector3 Position { get; set; }
            public IDamageGuard Guard { get; set; }
            public bool CanRestore => false;

            public void Restore(float fraction)
            {
            }
        }

        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object made in _made)
            {
                Object.DestroyImmediate(made);
            }

            _made.Clear();
        }

        private static HeroPerkDefinition Perk(string id) => AssetDatabase.LoadAssetAtPath<HeroPerkDefinition>($"{PerkFolder}/{id}.asset");

        // ---- the perk in data ----------------------------------------------------------------------------------------

        [Test]
        public void CrysiumRounds_IsAPistolPerk_ThroughTwoCreatures_OnTheHero()
        {
            HeroPerkDefinition perk = Perk(ProjectGenerator.CrysiumRoundsId);
            Assert.IsNotNull(perk, "run ProjectGenerator.ApplyRoundC2F1Data");
            Assert.AreEqual(HeroPerkSlot.Pistol, perk.Slot);
            Assert.AreEqual(ProjectGenerator.CrysiumRoundsTargets, perk.RangedTargets);
            Assert.AreEqual(2, perk.RangedTargets, "STORY.md: the bullets pass through 2 creatures");
            Assert.AreEqual(ProjectGenerator.CrysiumRoundsExtraShare, perk.RangedExtraShare, 0.0001f);
            Assert.AreEqual(ProjectGenerator.CrysiumRoundsHalfWidth, perk.PierceHalfWidth, 0.0001f);
            Assert.IsFalse(string.IsNullOrWhiteSpace(perk.DisplayName));
            Assert.IsFalse(string.IsNullOrWhiteSpace(perk.Description));
            Assert.AreEqual(1, perk.MeleeTargets, "it leaves the blade alone");
            Assert.AreEqual(1f, perk.RangedIntervalMultiplier, "and the pistol's pace");
            Assert.AreEqual(1f, perk.ReloadMultiplier);
            var hero = AssetDatabase.LoadAssetAtPath<HeroDefinition>(HeroPath);
            CollectionAssert.Contains(hero.Perks, perk, "the hero can earn it, so a level's reward can grant it");
        }

        [Test]
        public void TheModifiers_PassThroughOnlyWithThePerk_AndCrystalPlainsPerksKeepOneBody()
        {
            HeroPerkModifiers none = HeroPerkModifiers.From(null);
            Assert.AreEqual(1, none.RangedTargets);
            Assert.AreEqual(1, HeroPerkModifiers.None.RangedTargets);

            HeroPerkModifiers crystal = HeroPerkModifiers.From(new[] { Perk("Perk_QuickReload"), Perk("Perk_WideSlash"), Perk("Perk_FieldRepair") });
            Assert.AreEqual(1, crystal.RangedTargets, "no Crystal Plains perk lets a shot pass through");
            Assert.AreEqual(3, crystal.MeleeTargets, "Wide Slash as before");

            HeroPerkModifiers all = HeroPerkModifiers.From(new[] { Perk("Perk_QuickReload"), Perk("Perk_WideSlash"), Perk(ProjectGenerator.CrysiumRoundsId) });
            Assert.AreEqual(2, all.RangedTargets);
            Assert.AreEqual(ProjectGenerator.CrysiumRoundsExtraShare, all.RangedExtraShare, 0.0001f);
            Assert.AreEqual(ProjectGenerator.CrysiumRoundsHalfWidth, all.PierceHalfWidth, 0.0001f);
            Assert.AreEqual(3, all.MeleeTargets, "the blade keeps its own perk");
            Assert.AreEqual(crystal.ReloadMultiplier, all.ReloadMultiplier, 0.0001f, "Quick Reload unchanged beside it");
        }

        // ---- the line of fire ------------------------------------------------------------------------------------------

        [Test]
        public void TheLineOfFire_GoesOnPastTheTarget_AndNotBesideOrBeforeIt()
        {
            Vector3 origin = Vector3.zero;
            var aim = new Vector3(2f, 0f, 0f);
            Assert.IsTrue(PiercingShot.Behind(origin, aim, new Vector3(3f, 0f, 0f), 0.5f, out float beyond));
            Assert.AreEqual(1f, beyond, 0.0001f, "one unit past the target");
            Assert.IsTrue(PiercingShot.Behind(origin, aim, new Vector3(3f, 5f, 0.4f), 0.5f, out _), "height is ignored, inside the half width");
            Assert.IsFalse(PiercingShot.Behind(origin, aim, new Vector3(3f, 0f, 0.6f), 0.5f, out _), "beside the line");
            Assert.IsFalse(PiercingShot.Behind(origin, aim, new Vector3(1f, 0f, 0f), 0.5f, out _), "between the hero and the target");
            Assert.IsFalse(PiercingShot.Behind(origin, aim, new Vector3(-3f, 0f, 0f), 0.5f, out _), "behind the hero");
            Assert.IsFalse(PiercingShot.Behind(origin, origin, new Vector3(1f, 0f, 0f), 0.5f, out _), "a target on the hero gives no line");
            var diagonal = new Vector3(1f, 0f, 1f);
            Assert.IsTrue(PiercingShot.Behind(origin, diagonal, new Vector3(2f, 0f, 2f), 0.1f, out float far));
            Assert.AreEqual(Mathf.Sqrt(2f), far, 0.0001f, "any direction on the ground");
        }

        [Test]
        public void AShot_PassesThroughToTheNearestBehind_OnlyWithThePerk()
        {
            HeroPerkDefinition perk = Perk(ProjectGenerator.CrysiumRoundsId);
            foreach (bool owned in new[] { false, true })
            {
                var targets = new TargetRegistry();
                // The aimed one is nearest its goal; one on the line before it, two behind it, one beside the line nearer
                // its goal than those behind, and one hidden behind it.
                var aimed = new Body { Position = new Vector3(2f, 0f, 0f), DistanceToGoal = 1f };
                var before = new Body { Position = new Vector3(1f, 0f, 0f), DistanceToGoal = 9f };
                var behind = new Body { Position = new Vector3(3f, 0f, 0.2f), DistanceToGoal = 5f };
                var further = new Body { Position = new Vector3(4f, 0f, 0f), DistanceToGoal = 4f };
                var beside = new Body { Position = new Vector3(3f, 0f, 1.5f), DistanceToGoal = 2f };
                var hidden = new Body { Position = new Vector3(2.5f, 0f, 0f), DistanceToGoal = 3f };
                foreach (Body body in new[] { aimed, before, behind, further, beside, hidden })
                {
                    targets.Add(body);
                }

                targets.SetConcealed(hidden, true);
                Commander hero = Hero(targets, owned ? new[] { perk } : new HeroPerkDefinition[0]);
                Assert.IsTrue((bool)typeof(Commander).GetMethod("StrikeOnce", Private).Invoke(hero, null), "the pistol fires");
                Assert.AreEqual(Damage, aimed.Taken, 0.0001f, "the one nearest its goal takes the shot in full");
                Assert.AreEqual(0f, before.Taken + further.Taken + beside.Taken + hidden.Taken, "never before, beside, past the second or hidden");
                Assert.AreEqual(owned ? Damage * ProjectGenerator.CrysiumRoundsExtraShare : 0f, behind.Taken, 0.0001f,
                    owned ? "the shot goes on into the nearest behind it" : "without the perk the shot stops in its target");
            }
        }

        [Test]
        public void AShotWithNoOneBehind_HitsItsTargetAlone()
        {
            var targets = new TargetRegistry();
            var aimed = new Body { Position = new Vector3(2f, 0f, 0f), DistanceToGoal = 1f };
            var beyondReach = new Body { Position = new Vector3(GunReach + 1f, 0f, 0f), DistanceToGoal = 2f };
            targets.Add(aimed);
            targets.Add(beyondReach);
            Commander hero = Hero(targets, new[] { Perk(ProjectGenerator.CrysiumRoundsId) });
            Assert.IsTrue((bool)typeof(Commander).GetMethod("StrikeOnce", Private).Invoke(hero, null));
            Assert.AreEqual(Damage, aimed.Taken, 0.0001f);
            Assert.AreEqual(0f, beyondReach.Taken, "the shot ends at the pistol's reach");
        }

        // ---- the balance model -----------------------------------------------------------------------------------------

        [Test]
        public void TheLedger_CountsTheSecondBodyOnlyInACrowd_AndOnlyOnceOwned()
        {
            var hero = new HeroStats();
            hero.Perks.Add(new HeroPerkStats { Id = "Wide", MeleeTargets = 3, ExtraTargetShare = 0.6f });
            hero.Perks.Add(new HeroPerkStats { Id = "Crysium", RangedTargets = 2, RangedExtraShare = 1f });
            var owned = new HashSet<string> { "Crysium" };
            Assert.AreEqual(1f, hero.GunBodies(new HashSet<string> { "Wide" }, 10f), "a blade perk leaves the pistol at one");
            Assert.AreEqual(1f, hero.GunBodies(new HashSet<string>(), 10f), "not owned");
            Assert.AreEqual(1f, hero.GunBodies(owned, 1f), "a creature alone");
            Assert.AreEqual(1.5f, hero.GunBodies(owned, 1.5f), 0.0001f);
            Assert.AreEqual(2f, hero.GunBodies(owned, 10f), 0.0001f, "two a shot at most");
            Assert.AreEqual(1f, hero.GunBodies(owned, 0f), "no crowd given: one");
            Assert.AreEqual(1f, hero.BladeBodies(owned, 10f), "and it leaves the blade at one");
        }

        [Test]
        public void TheInputHash_MovesForAShotThatPassesThrough_OnlyOnceALevelGrantsIt()
        {
            CampaignModel Model(bool listed, string reward)
            {
                var model = new CampaignModel();
                model.Levels.Add(new CampaignLevel { Key = "A", RewardHeroPerkId = reward });
                if (listed)
                {
                    model.Hero.Perks.Add(new HeroPerkStats { Id = "Crysium", RangedTargets = 2, RangedExtraShare = 1f });
                }

                return model;
            }

            string plain = InputHash.Of(Model(false, string.Empty));
            Assert.AreEqual(plain, InputHash.Of(Model(true, string.Empty)), "listed on the hero but granted by no level: no stored hash moves");
            Assert.AreNotEqual(plain, InputHash.Of(Model(true, "Crysium")), "granted: a calibration made without it reads as stale");
        }

        private Commander Hero(TargetRegistry targets, HeroPerkDefinition[] perks)
        {
            var definition = ScriptableObject.CreateInstance<HeroDefinition>();
            var blade = ScriptableObject.CreateInstance<HeroWeaponDefinition>();
            var gun = ScriptableObject.CreateInstance<HeroWeaponDefinition>();
            _made.Add(definition);
            _made.Add(blade);
            _made.Add(gun);
            var bladeProps = new SerializedObject(blade);
            bladeProps.FindProperty("_reach").floatValue = BladeReach;
            bladeProps.ApplyModifiedPropertiesWithoutUndo();
            var gunProps = new SerializedObject(gun);
            gunProps.FindProperty("_damage").floatValue = Damage;
            gunProps.FindProperty("_reach").floatValue = GunReach;
            gunProps.ApplyModifiedPropertiesWithoutUndo();
            var props = new SerializedObject(definition);
            props.FindProperty("_weapon").objectReferenceValue = blade;
            props.FindProperty("_rangedWeapon").objectReferenceValue = gun;
            props.ApplyModifiedPropertiesWithoutUndo();
            var go = new GameObject("CrysiumHero");
            _made.Add(go);
            var hero = go.AddComponent<Commander>();
            // The post puts him at the origin, facing the file.
            hero.Initialize(definition, targets, new List<HeroPost> { new HeroPost(new Guarded(), Vector3.zero, Vector3.right) }, 0, PlayerModifiers.None, perks);
            return hero;
        }
    }
}
