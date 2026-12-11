using System.Collections.Generic;
using System.IO;
using Game.Combat;
using Game.Core;
using Game.Editor;
using Game.Hero;
using Game.Levels;
using Game.Platform;
using Game.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Tests
{
    /// <summary>
    /// Round C2-F5c, Spencer's Dash: a dash flight is shorter than an ordinary one by its factor and has no take-off; the
    /// hero dashes when the Dash is ready, flies ordinarily while it cools, turns a dash in the air for free and never spends
    /// it on a walk; the order that moves him carries it on the key, the pad and the HUD; and the round's data.
    /// </summary>
    public sealed class RoundC2F5cTests
    {
        private const string InputPath = "Assets/_Project/Settings/Input/GameInput.inputactions";
        private const string HeroPostAction = "HeroPost";
        private const string AbilityPath = "Assets/_Project/Data/Hero/Abilities/Ability_Dash.asset";
        private const string PerkPath = "Assets/_Project/Data/Hero/Perks/Perk_Dash.asset";
        private const string HeroPath = "Assets/_Project/Data/Hero/Commander.asset";
        private const string DialogueFolder = "Assets/_Project/Data/Story/Dialogues";
        private const float Factor = 3f;
        private const float Cooldown = 12f;
        private const float Far = 30f;
        private const float Tolerance = 1e-4f;

        private readonly List<Object> _created = new List<Object>();

        private sealed class Guarded : IGuardable
        {
            public Vector3 Position { get; set; }

            public IDamageGuard Guard { get; set; }

            public bool CanRestore => false;

            public void Restore(float fraction)
            {
            }
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object created in _created)
            {
                Object.DestroyImmediate(created);
            }

            _created.Clear();
        }

        private T Made<T>(T thing) where T : Object
        {
            _created.Add(thing);
            return thing;
        }

        private HeroAbilityDefinition DashAbility(HeroPerkDefinition perk, float factor = Factor)
        {
            HeroAbilityDefinition dash = Made(HeroAbilityTests.CreateAbility(HeroAbilityKind.Dash, Cooldown, 0));
            var so = new SerializedObject(dash);
            so.FindProperty("_speedMultiplier").floatValue = factor;
            so.FindProperty("_requiresPerk").objectReferenceValue = perk;
            so.ApplyModifiedPropertiesWithoutUndo();
            return dash;
        }

        private HeroDefinition Definition(HeroAbilityDefinition dash)
        {
            HeroDefinition definition = Made(ScriptableObject.CreateInstance<HeroDefinition>());
            var so = new SerializedObject(definition);
            so.FindProperty("_weapon").objectReferenceValue = Made(ScriptableObject.CreateInstance<HeroWeaponDefinition>());
            so.FindProperty("_dash").objectReferenceValue = dash;
            so.ApplyModifiedPropertiesWithoutUndo();
            return definition;
        }

        // Posts along x: the start, a lane of the same gate within walking distance, a far gate and one beyond it.
        private Commander Hero(HeroDefinition definition, params HeroPerkDefinition[] owned)
        {
            Commander hero = Made(new GameObject("Hero")).AddComponent<Commander>();
            var posts = new List<HeroPost>
            {
                new HeroPost(new Guarded(), Vector3.zero, Vector3.right),
                new HeroPost(new Guarded { Position = new Vector3(2f, 0f, 0f) }, new Vector3(2f, 0f, 0f), Vector3.right),
                new HeroPost(new Guarded { Position = new Vector3(Far, 0f, 0f) }, new Vector3(Far, 0f, 0f), Vector3.right),
                new HeroPost(new Guarded { Position = new Vector3(Far * 2f, 0f, 0f) }, new Vector3(Far * 2f, 0f, 0f), Vector3.right),
            };
            hero.Initialize(definition, new TargetRegistry(), posts, 0, PlayerModifiers.None, owned);
            return hero;
        }

        // ---- the flight ----------------------------------------------------------------------------------------------

        [Test]
        public void ADashFlight_IsShorterByItsFactor_AndLeavesWithoutATakeoff()
        {
            HeroDefinition definition = Definition(DashAbility(null));
            float speed = definition.FlightSpeed;
            var ordinary = new HeroFlight(Vector3.zero, new Vector3(Far, 0f, 0f), speed, definition.TakeoffSeconds, definition.FlightHeight, airborne: false);
            var dash = new HeroFlight(Vector3.zero, new Vector3(Far, 0f, 0f), speed * Factor, 0f, definition.FlightHeight, airborne: false);

            Assert.AreEqual(definition.TakeoffSeconds + Far / speed, ordinary.SecondsToTouchdown, Tolerance);
            Assert.AreEqual(Far / (speed * Factor), dash.SecondsToTouchdown, Tolerance);
            Assert.IsTrue(dash.IsAirborne, "no take-off on the spot");
            Assert.IsFalse(ordinary.IsAirborne);
            dash.Tick(0.1f);
            Assert.Greater(dash.Position.x, 0f, "he is on his way at once");

            Assert.AreEqual(Far / (speed * Factor), definition.DashSeconds(Far), Tolerance);
            Assert.AreEqual(definition.SwitchSeconds(Far) - definition.TakeoffSeconds, definition.DashSeconds(Far) * Factor, Tolerance, "the flight itself is the factor shorter");
            Assert.AreEqual(definition.SwitchSeconds(2f), definition.DashSeconds(2f), Tolerance, "a walk stays a walk");

            HeroDefinition without = Definition(null);
            Assert.AreEqual(without.SwitchSeconds(Far), without.DashSeconds(Far), Tolerance, "no dash, no change");
        }

        [Test]
        public void TheDash_IsNoButton_AndNamesASpeedAboveOne()
        {
            HeroAbilityDefinition dash = DashAbility(null);
            Assert.IsNull(dash.Problem());
            Assert.IsFalse(HeroAbilityEffects.CanApply(dash, new Guarded(), true), "it rides on the order to fly, never on a tap");

            HeroAbilityDefinition slow = DashAbility(null, 1f);
            StringAssert.Contains("no faster", slow.Problem());
        }

        // ---- the hero ------------------------------------------------------------------------------------------------

        [Test]
        public void WithTheDashReady_TheFlightToAFarPostIsADash_AndStartsItsCooldown()
        {
            HeroPerkDefinition perk = Made(ScriptableObject.CreateInstance<HeroPerkDefinition>());
            HeroDefinition definition = Definition(DashAbility(perk));
            Commander hero = Hero(definition, perk);
            var dashes = new List<(Vector3 From, Vector3 To)>();
            hero.Dashed += (ability, from, to) => dashes.Add((from, to));

            Assert.IsNotNull(hero.Dash);
            Assert.IsTrue(hero.Dash.Ready);
            hero.MoveTo(2);

            Assert.IsTrue(hero.IsFlying);
            Assert.IsTrue(hero.IsDashing);
            Assert.IsTrue(hero.IsAirborne, "no take-off");
            Assert.AreEqual(definition.DashSeconds(Far), hero.FlightSecondsToTouchdown, Tolerance);
            Assert.AreEqual(1, dashes.Count);
            Assert.AreEqual(Vector3.zero, dashes[0].From);
            Assert.AreEqual(new Vector3(Far, 0f, 0f), dashes[0].To);
            Assert.IsFalse(hero.Dash.Ready);
            Assert.AreEqual(Cooldown, hero.Dash.Remaining, Tolerance, "the cooldown starts as he leaves");
            Assert.AreEqual(100f, hero.Absorb(100f), Tolerance, "out of every creature's reach, as in any flight");

            hero.MoveTo(3);
            Assert.IsTrue(hero.IsDashing, "a new order turns the dash in the air");
            Assert.AreEqual(1, dashes.Count, "and costs nothing more");
            Assert.AreEqual(Cooldown, hero.Dash.Remaining, Tolerance);
        }

        [Test]
        public void WhileTheDashCools_TheFlightIsOrdinary_AndTheNextOrderOnceReadyDashes()
        {
            HeroPerkDefinition perk = Made(ScriptableObject.CreateInstance<HeroPerkDefinition>());
            HeroDefinition definition = Definition(DashAbility(perk));
            Commander hero = Hero(definition, perk);
            int dashes = 0;
            hero.Dashed += (ability, from, to) => dashes++;
            hero.Dash.Begin();

            hero.MoveTo(2);
            Assert.IsTrue(hero.IsFlying);
            Assert.IsFalse(hero.IsDashing);
            Assert.IsFalse(hero.IsAirborne, "the take-off on the spot first");
            Assert.AreEqual(definition.SwitchSeconds(Far), hero.FlightSecondsToTouchdown, Tolerance);
            Assert.AreEqual(0, dashes);

            Assert.IsTrue(hero.Dash.Tick(Cooldown), "the shown seconds change as it comes ready");
            Assert.IsTrue(hero.Dash.Ready);
            hero.MoveTo(3);
            Assert.IsTrue(hero.IsDashing, "the next order, still on the ground, is a dash");
            Assert.IsTrue(hero.IsAirborne);
            Assert.AreEqual(definition.DashSeconds(Far * 2f), hero.FlightSecondsToTouchdown, Tolerance);
            Assert.AreEqual(1, dashes);
        }

        [Test]
        public void AWalkToALaneOfTheSameGate_KeepsTheDashReady()
        {
            HeroPerkDefinition perk = Made(ScriptableObject.CreateInstance<HeroPerkDefinition>());
            Commander hero = Hero(Definition(DashAbility(perk)), perk);

            hero.MoveTo(1);
            Assert.IsTrue(hero.IsWalking);
            Assert.IsFalse(hero.IsFlying);
            Assert.IsFalse(hero.IsDashing);
            Assert.IsTrue(hero.Dash.Ready);
        }

        [Test]
        public void WithoutThePerk_HeHasNoDash_AndEveryFlightIsOrdinary()
        {
            HeroPerkDefinition perk = Made(ScriptableObject.CreateInstance<HeroPerkDefinition>());
            HeroDefinition definition = Definition(DashAbility(perk));
            Commander hero = Hero(definition);

            Assert.IsNull(hero.Dash);
            hero.MoveTo(2);
            Assert.IsFalse(hero.IsDashing);
            Assert.AreEqual(definition.SwitchSeconds(Far), hero.FlightSecondsToTouchdown, Tolerance);
        }

        // ---- the order and its HUD -----------------------------------------------------------------------------------

        [Test]
        public void TheDash_RidesOnTheMoveOrder_OnTheKeyAndThePad()
        {
            InputActionAsset asset = InputActionAsset.FromJson(File.ReadAllText(InputPath));
            try
            {
                InputAction action = asset.FindActionMap("Gameplay", true).FindAction(HeroPostAction, true);
                Assert.AreEqual(InputActionType.Button, action.type);
                Assert.IsTrue(string.IsNullOrEmpty(action.interactions), "a press orders at once: no hold on the order");
                var paths = new List<string>();
                foreach (InputBinding binding in action.bindings)
                {
                    Assert.IsTrue(string.IsNullOrEmpty(binding.interactions), binding.path);
                    paths.Add(binding.path);
                }

                CollectionAssert.Contains(paths, "<Keyboard>/h", "keyboard and mouse play");
                CollectionAssert.Contains(paths, "<Gamepad>/buttonWest", "the pad");

                var provider = new InputSystemProvider(asset, null, null);
                Assert.AreEqual("<Keyboard>/h", provider.ControlPath(GameAction.HeroPost, InputDeviceKind.KeyboardMouse));
                Assert.AreEqual("<Gamepad>/buttonWest", provider.ControlPath(GameAction.HeroPost, InputDeviceKind.Gamepad));
                provider.Dispose();
            }
            finally
            {
                Object.DestroyImmediate(asset);
            }
        }

        [Test]
        public void TheMoveOrder_ShowsTheDash_ReadyOrCoolingDown()
        {
            HeroPerkDefinition perk = Made(ScriptableObject.CreateInstance<HeroPerkDefinition>());
            HeroDefinition definition = Definition(DashAbility(perk));
            Commander hero = Hero(definition, perk);
            string order = Loc.Get("hero.next_post");

            Assert.AreEqual(Loc.Format("hero.dash_ready", order), HeroAbilityHud.PostOrder(hero, order));
            StringAssert.Contains("Dash", HeroAbilityHud.PostOrder(hero, order));
            hero.MoveTo(2);
            Assert.AreEqual(Loc.Format("hero.dash_cooldown", 12), HeroAbilityHud.PostOrder(hero, order));
            StringAssert.Contains("12", HeroAbilityHud.PostOrder(hero, order));
            Assert.LessOrEqual(HeroAbilityHud.PostOrder(hero, order).Length, order.Length + "Dash: ".Length, "no longer than the ready words, which fit the bar");
            hero.Dash.Tick(Cooldown);
            Assert.AreEqual(Loc.Format("hero.dash_ready", order), HeroAbilityHud.PostOrder(hero, order), "ready again");
            hero.Health.TakeDamage(hero.Health.Max);
            Assert.AreEqual(order, HeroAbilityHud.PostOrder(hero, order), "a downed hero's order shows no dash");

            Commander plain = Hero(definition);
            Assert.AreEqual(order, HeroAbilityHud.PostOrder(plain, order), "no Dash, the order reads as before");
        }

        // ---- the round's data ----------------------------------------------------------------------------------------

        [Test]
        public void TheData_NamesTheDashOnTheHero_BehindItsAbilityPerk()
        {
            var dash = AssetDatabase.LoadAssetAtPath<HeroAbilityDefinition>(AbilityPath);
            var perk = AssetDatabase.LoadAssetAtPath<HeroPerkDefinition>(PerkPath);
            var hero = AssetDatabase.LoadAssetAtPath<HeroDefinition>(HeroPath);
            Assert.IsNotNull(dash);
            Assert.IsNotNull(perk);

            Assert.AreEqual(4, (int)HeroAbilityKind.Dash, "appended, the stored kinds keep their numbers");
            Assert.AreEqual(HeroAbilityKind.Dash, dash.Kind);
            Assert.AreEqual(ProjectGenerator.DashAbilityId, dash.name);
            Assert.AreEqual(ProjectGenerator.DashSpeedMultiplier, dash.SpeedMultiplier);
            Assert.AreEqual(ProjectGenerator.DashCooldown, dash.Cooldown);
            Assert.AreEqual(0, dash.MoneyCost);
            Assert.AreEqual(0f, dash.Damage);
            Assert.AreSame(perk, dash.RequiresPerk);
            Assert.IsNull(dash.Problem(), "no problem");

            Assert.AreEqual(LevelSpecs.AshenDashPerkId, perk.name);
            Assert.AreEqual(HeroPerkSlot.Ability, perk.Slot, "continent 2's ability perk");
            Assert.AreSame(dash, hero.Dash);
            CollectionAssert.Contains(hero.Perks, perk, "a level's reward can grant it");
            CollectionAssert.DoesNotContain(hero.Abilities, dash, "it takes no button slot");
            Assert.Less(hero.DashSeconds(Far), hero.SwitchSeconds(Far) / 2f, "a dash across 30 m is well under half the flight");
            StringAssert.StartsWith("data.", new SerializedObject(dash).FindProperty("_displayName").stringValue, "keyed for the table");
            StringAssert.StartsWith("data.", new SerializedObject(perk).FindProperty("_description").stringValue);
            Assert.AreEqual("Dash", perk.DisplayName);
        }

        [Test]
        public void TheDash_IsTheRewardOfLevel14_AndDebutsOnLevel15WithItsOpening()
        {
            Assert.AreEqual("C2_14", LevelSpecs.AshenDashRewardLevel);
            Assert.AreEqual("C2_15", LevelSpecs.AshenDashDebutLevel);
            foreach (CampaignLevelSpec spec in LevelSpecs.Ashen)
            {
                Assert.AreEqual(spec.Key == LevelSpecs.AshenDashRewardLevel, spec.RewardHeroPerk == LevelSpecs.AshenDashPerkId, spec.Key + ": only level 14 grants it (batch C2-L3)");
            }

            CollectionAssert.Contains(LevelSpecs.AshenStoryKeys, LevelSpecs.AshenDashDebutLevel);
            StorySpec[] rows = LevelSpecs.AshenStory(LevelSpecs.AshenDashDebutLevel);
            Assert.GreaterOrEqual(rows.Length, 1, "batch C2-L3 adds the glass line after the opening");
            Assert.AreEqual("LevelStart", rows[0].Kind);
            Assert.AreEqual(LevelSpecs.AshenDashDebutDialogue, rows[0].Dialogue);

            var opening = AssetDatabase.LoadAssetAtPath<DialogueDefinition>($"{DialogueFolder}/{LevelSpecs.AshenDashDebutDialogue}.asset");
            Assert.IsNotNull(opening, "written ahead of its level");
            var so = new SerializedObject(opening);
            Assert.AreEqual(3, so.FindProperty("_lines").arraySize);
            StringAssert.StartsWith("data.", so.FindProperty("_loadingTip").stringValue, "its tip teaches the Dash, keyed");
        }
    }
}
