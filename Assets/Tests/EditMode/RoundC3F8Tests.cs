using System.Collections.Generic;
using System.IO;
using Game.Combat;
using Game.Core;
using Game.Editor;
using Game.Hero;
using Game.Levels;
using Game.Platform;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Tests
{
    /// <summary>
    /// C3-F8: Spencer's Overclock. Which guns it reaches and what it asks of them (pure), the third button on both devices
    /// (V, and a held X that leaves a tap of X the next post), and the ability through the hero and in the generated data
    /// (need the editor). The tower's own rate rule is the lightning's overcharge, tested with the lightning strike.
    /// </summary>
    public sealed class RoundC3F8Tests
    {
        private const string AssetPath = "Assets/_Project/Settings/Input/GameInput.inputactions";
        private const string Data = "Assets/_Project/Data/Hero/";
        private const float Near = 1e-4f;

        private sealed class Gun : IStructure, IChargeable
        {
            public Vector3 Position { get; set; }
            public bool IsAlive { get; set; } = true;
            public bool BlocksGround { get; set; }
            public bool IsBase { get; set; }
            public float HealthFraction => 1f;
            public DamageType DamageType => DamageType.Bullet;
            public float Rate { get; private set; }
            public float Seconds { get; private set; }
            public int Calls { get; private set; }

            public void TakeDamage(float amount)
            {
            }

            public void Repair(float amount)
            {
            }

            public void Jam(float seconds)
            {
            }

            public void Overcharge(float rate, float seconds)
            {
                Rate = rate;
                Seconds = seconds;
                Calls++;
            }
        }

        private sealed class Post : IGuardable
        {
            public Vector3 Position => Vector3.zero;
            public IDamageGuard Guard { get; set; }
            public bool CanRestore => false;

            public void Restore(float fraction)
            {
            }
        }

        private sealed class Plain : IStructure
        {
            public Vector3 Position { get; set; }
            public bool IsAlive => true;
            public bool BlocksGround => false;
            public bool IsBase => false;
            public float HealthFraction => 1f;

            public void TakeDamage(float amount)
            {
            }

            public void Repair(float amount)
            {
            }
        }

        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object created in _created)
            {
                Object.DestroyImmediate(created);
            }

            _created.Clear();
        }

        [Test]
        public void ItSpeedsUpTheStandingGunsInReach_AndNothingElse()
        {
            var near = new Gun { Position = new Vector3(2f, 0f, 2f) };
            var far = new Gun { Position = new Vector3(4f, 0f, 0f) };
            var gate = new Gun { Position = Vector3.right, BlocksGround = true };
            var core = new Gun { Position = Vector3.left, IsBase = true };
            var wreck = new Gun { Position = Vector3.forward, IsAlive = false };
            var structures = new StructureRegistry();
            foreach (IStructure s in new IStructure[] { near, far, gate, core, wreck, new Plain() })
            {
                structures.Add(s);
            }

            Assert.AreEqual(1, Overclock.Apply(structures, Vector3.zero, 3.5f, 0.5f, 8f));
            Assert.AreEqual(1.5f, near.Rate, Near);
            Assert.AreEqual(8f, near.Seconds, Near);
            Assert.AreEqual(0, far.Calls + gate.Calls + core.Calls + wreck.Calls, "out of reach, a gate, the base, a wreck");
        }

        [Test]
        public void WithoutAGunInReach_ThereIsNoWork()
        {
            var structures = new StructureRegistry();
            structures.Add(new Gun { Position = Vector3.zero, BlocksGround = true });
            structures.Add(new Gun { Position = new Vector3(5f, 0f, 0f) });
            Assert.IsFalse(Overclock.HasWork(structures, Vector3.zero, 3.5f));
            Assert.IsFalse(Overclock.HasWork(null, Vector3.zero, 3.5f));
            structures.Add(new Gun { Position = new Vector3(0f, 0f, 3.5f) });
            Assert.IsTrue(Overclock.HasWork(structures, Vector3.zero, 3.5f), "the edge of the reach counts");
        }

        [Test]
        public void UsedAgain_ItAsksTheSameAndNeverMore()
        {
            var gun = new Gun();
            var structures = new StructureRegistry();
            structures.Add(gun);
            Overclock.Apply(structures, Vector3.zero, 3.5f, 0.5f, 8f);
            Overclock.Apply(structures, Vector3.zero, 3.5f, 0.5f, 8f);
            Assert.AreEqual(1.5f, gun.Rate, Near, "the gun keeps the strongest and the longest, so a second call restarts the clock");
            Assert.AreEqual(8f, gun.Seconds, Near);
        }

        [TestCase(2, InputDeviceKind.Gamepad, false, true)]
        [TestCase(2, InputDeviceKind.Gamepad, true, false)]
        [TestCase(2, InputDeviceKind.KeyboardMouse, false, false)]
        [TestCase(1, InputDeviceKind.Gamepad, false, false)]
        public void ASlowPressOfX_StaysTheNextPost_UntilTheAbilityIsHis(int slot, InputDeviceKind device, bool hasAbility, bool nextPost)
        {
            Assert.AreEqual(nextPost, HeroController.IsLongPostPress(slot, device, hasAbility));
        }

        [Test]
        public void TheThirdButton_IsVAndAHeldX_AndATapOfXIsTheNextPost()
        {
            InputActionAsset asset = InputActionAsset.FromJson(File.ReadAllText(AssetPath));
            var provider = new InputSystemProvider(asset, null, null);
            try
            {
                Assert.AreEqual("<Keyboard>/v", provider.ControlPath(GameAction.HeroAbility3, InputDeviceKind.KeyboardMouse));
                Assert.AreEqual("<Gamepad>/buttonWest", provider.ControlPath(GameAction.HeroAbility3, InputDeviceKind.Gamepad));
                Assert.AreEqual("<Gamepad>/buttonWest", provider.ControlPath(GameAction.HeroPost, InputDeviceKind.Gamepad));
                Assert.AreEqual("<Keyboard>/h", provider.ControlPath(GameAction.HeroPost, InputDeviceKind.KeyboardMouse), "the keyboard keeps its own key");
                Assert.IsTrue(provider.CanRebind(GameAction.HeroAbility3, InputDeviceKind.KeyboardMouse));
                Assert.IsTrue(provider.CanRebind(GameAction.HeroAbility3, InputDeviceKind.Gamepad));
                StringAssert.StartsWith("hold", Interactions(asset, "HeroAbility3", "<Gamepad>/buttonWest"));
                StringAssert.StartsWith("tap", Interactions(asset, "HeroPost", "<Gamepad>/buttonWest"));
            }
            finally
            {
                provider.Dispose();
                Object.DestroyImmediate(asset);
            }
        }

        [Test]
        public void TheSlotIsEmptyWithoutThePerk_AndWithItTheGunsBesideHimFireFaster()
        {
            var perk = Make<HeroPerkDefinition>();
            HeroAbilityDefinition overclock = Ability(perk);
            Assert.IsNull(overclock.Problem());
            var structures = new StructureRegistry();
            var gun = new Gun { Position = new Vector3(1f, 0f, 1f) };

            Commander without = Hero(overclock, structures);
            Assert.IsNull(without.AbilityAt(2), "hidden until Northern Crown's 15 grants it");

            Commander hero = Hero(overclock, structures, perk);
            Assert.IsFalse(hero.CanUse(2), "no gun in reach: no use, no cooldown");
            structures.Add(gun);
            Assert.IsTrue(hero.TryUse(2));
            Assert.AreEqual(1.5f, gun.Rate, Near);
            Assert.IsFalse(hero.AbilityAt(2).Ready, "it cools down");
        }

        [Test]
        public void GeneratedData_IsTheThirdSlot_FreeAndLockedBehindItsPerk()
        {
            var hero = AssetDatabase.LoadAssetAtPath<HeroDefinition>(Data + "Commander.asset");
            var ability = AssetDatabase.LoadAssetAtPath<HeroAbilityDefinition>(Data + "Abilities/" + ProjectGenerator.OverclockAbilityId + ".asset");
            var perk = AssetDatabase.LoadAssetAtPath<HeroPerkDefinition>(Data + "Perks/" + ProjectGenerator.OverclockId + ".asset");
            Assert.IsNotNull(ability, "run ProjectGenerator.ApplyRoundC3F8");
            Assert.AreSame(ability, hero.Abilities[ProjectGenerator.OverclockSlot]);
            Assert.AreSame(perk, ability.RequiresPerk);
            Assert.AreEqual(HeroPerkSlot.Ability, perk.Slot);
            Assert.Contains(perk, hero.Perks);
            Assert.AreEqual(0, ability.MoneyCost);
            Assert.AreEqual(ProjectGenerator.OverclockRateBonus, ability.RateBonus, Near);
            Assert.AreEqual(ProjectGenerator.OverclockSeconds, ability.Seconds, Near);
            Assert.IsNull(ability.Problem());
        }

        private static string Interactions(InputActionAsset asset, string action, string path)
        {
            foreach (InputBinding binding in asset.FindAction("Gameplay/" + action, true).bindings)
            {
                if (binding.path == path)
                {
                    return binding.interactions ?? string.Empty;
                }
            }

            return "(no binding)";
        }

        private T Make<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _created.Add(asset);
            return asset;
        }

        private HeroAbilityDefinition Ability(HeroPerkDefinition perk)
        {
            HeroAbilityDefinition ability = HeroAbilityTests.CreateAbility(HeroAbilityKind.Overclock, 45f, 0, 0f, 3.5f);
            _created.Add(ability);
            var so = new SerializedObject(ability);
            so.FindProperty("_rateBonus").floatValue = 0.5f;
            so.FindProperty("_seconds").floatValue = 8f;
            so.FindProperty("_requiresPerk").objectReferenceValue = perk;
            so.ApplyModifiedPropertiesWithoutUndo();
            return ability;
        }

        // Shockwave and repair in the first two slots, so the Overclock sits where the data puts it.
        private Commander Hero(HeroAbilityDefinition overclock, StructureRegistry structures, params HeroPerkDefinition[] perks)
        {
            HeroAbilityDefinition shockwave = HeroAbilityTests.CreateAbility(HeroAbilityKind.Shockwave, 20f, 0, 30f, 3f);
            HeroAbilityDefinition repair = HeroAbilityTests.CreateAbility(HeroAbilityKind.GateRepair, 25f, 30, 0f, 0f, 0.4f);
            _created.Add(shockwave);
            _created.Add(repair);
            var definition = Make<HeroDefinition>();
            var so = new SerializedObject(definition);
            so.FindProperty("_weapon").objectReferenceValue = Make<HeroWeaponDefinition>();
            SerializedProperty slots = so.FindProperty("_abilities");
            slots.arraySize = 3;
            slots.GetArrayElementAtIndex(0).objectReferenceValue = shockwave;
            slots.GetArrayElementAtIndex(1).objectReferenceValue = repair;
            slots.GetArrayElementAtIndex(2).objectReferenceValue = overclock;
            so.ApplyModifiedPropertiesWithoutUndo();
            var go = new GameObject("Hero");
            _created.Add(go);
            var hero = go.AddComponent<Commander>();
            var gate = new Gun { Position = Vector3.zero, BlocksGround = true };
            structures.Add(gate);
            hero.Initialize(definition, new TargetRegistry(), new List<HeroPost> { new HeroPost(new Post(), Vector3.zero, Vector3.forward) }, 0, PlayerModifiers.None, perks);
            hero.SetStructures(structures);
            return hero;
        }
    }
}
