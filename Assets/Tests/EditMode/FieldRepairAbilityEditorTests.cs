using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.Hero;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Field Repair as the hero's ability (S5 3.7): Gate Repair's slot is taken by its upgrade once the perk is owned
    /// (same index, so the HUD and the input never move), the upgrade mends the gate and the guns around him, and it
    /// cannot be used (so it is never paid for) while nothing in reach is hurt. The rule itself is in
    /// <see cref="FieldRepairTests"/>; this holds the wiring through <see cref="Commander"/> and the definition.
    /// Needs the editor (it builds definitions in memory).
    /// </summary>
    public sealed class FieldRepairAbilityEditorTests
    {
        private sealed class Gun : IStructure, IGuardable, IMendable
        {
            public Vector3 Position { get; set; }
            public float Max = 200f;
            public float Current = 200f;
            public bool IsAlive => Current > 0f;
            public bool BlocksGround { get; set; }
            public bool IsBase => false;
            public float HealthFraction => Current / Max;
            public IDamageGuard Guard { get; set; }
            public bool CanRestore => IsAlive && Current < Max;
            public bool CanMend => CanRestore;

            public void TakeDamage(float amount) => Current = Mathf.Max(0f, Current - amount);

            public void Repair(float amount) => Current = Mathf.Min(Max, Current + amount);

            public void Restore(float fraction) => Current = Mathf.Min(Max, Current + Max * fraction);

            public void Mend(float fraction) => Restore(fraction);
        }

        private readonly List<Object> _created = new List<Object>();
        private Gun _gate;
        private StructureRegistry _structures;

        [TearDown]
        public void TearDown()
        {
            foreach (Object created in _created)
            {
                Object.DestroyImmediate(created);
            }

            _created.Clear();
        }

        private T Make<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _created.Add(asset);
            return asset;
        }

        private HeroAbilityDefinition FieldRepairAbility()
        {
            HeroAbilityDefinition ability = HeroAbilityTests.CreateAbility(HeroAbilityKind.FieldRepair, 25f, 40, 0f, 3.5f, 0.4f);
            _created.Add(ability);
            var so = new SerializedObject(ability);
            so.FindProperty("_structureFraction").floatValue = 0.3f;
            so.ApplyModifiedPropertiesWithoutUndo();
            return ability;
        }

        private HeroAbilityDefinition GateRepairAbility(HeroPerkDefinition perk, HeroAbilityDefinition upgrade)
        {
            HeroAbilityDefinition ability = HeroAbilityTests.CreateAbility(HeroAbilityKind.GateRepair, 30f, 30, 0f, 0f, 0.25f);
            _created.Add(ability);
            var so = new SerializedObject(ability);
            so.FindProperty("_upgradedBy").objectReferenceValue = perk;
            so.FindProperty("_upgradedTo").objectReferenceValue = upgrade;
            so.ApplyModifiedPropertiesWithoutUndo();
            return ability;
        }

        private Commander Hero(HeroAbilityDefinition[] abilities, params HeroPerkDefinition[] perks)
        {
            var definition = Make<HeroDefinition>();
            var so = new SerializedObject(definition);
            so.FindProperty("_weapon").objectReferenceValue = Make<HeroWeaponDefinition>();
            SerializedProperty slots = so.FindProperty("_abilities");
            slots.arraySize = abilities.Length;
            for (int i = 0; i < abilities.Length; i++)
            {
                slots.GetArrayElementAtIndex(i).objectReferenceValue = abilities[i];
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            var go = new GameObject("Hero");
            _created.Add(go);
            var hero = go.AddComponent<Commander>();
            _gate = new Gun { Position = Vector3.zero, BlocksGround = true, Max = 400f, Current = 400f };
            _structures = new StructureRegistry();
            _structures.Add(_gate);
            var posts = new List<HeroPost> { new HeroPost(_gate, Vector3.zero, Vector3.forward) };
            hero.Initialize(definition, new TargetRegistry(), posts, 0, PlayerModifiers.None, perks);
            hero.SetStructures(_structures);
            return hero;
        }

        [Test]
        public void WithoutThePerk_TheSlotHoldsGateRepair()
        {
            var perk = Make<HeroPerkDefinition>();
            HeroAbilityDefinition gateRepair = GateRepairAbility(perk, FieldRepairAbility());
            Commander hero = Hero(new[] { gateRepair });
            Assert.AreSame(gateRepair, hero.AbilityAt(0).Definition);
        }

        [Test]
        public void WithThePerk_FieldRepairTakesTheSameSlot()
        {
            var perk = Make<HeroPerkDefinition>();
            HeroAbilityDefinition fieldRepair = FieldRepairAbility();
            HeroAbilityDefinition shockwave = HeroAbilityTests.CreateAbility(HeroAbilityKind.Shockwave, 20f, 0, 30f, 3f);
            _created.Add(shockwave);
            Commander hero = Hero(new[] { shockwave, GateRepairAbility(perk, fieldRepair) }, perk);
            Assert.AreSame(shockwave, hero.AbilityAt(0).Definition, "the other slots stay where they are");
            Assert.AreSame(fieldRepair, hero.AbilityAt(1).Definition, "the upgrade sits at Gate Repair's index");
            Assert.AreEqual(2, hero.Abilities.Count);
        }

        [Test]
        public void ItMendsTheGateAndTheGunsInReach_AndTellsTheViewPerGun()
        {
            var perk = Make<HeroPerkDefinition>();
            Commander hero = Hero(new[] { GateRepairAbility(perk, FieldRepairAbility()) }, perk);
            var near = new Gun { Position = new Vector3(2f, 0f, 1f) };
            var far = new Gun { Position = new Vector3(6f, 0f, 0f) };
            var wreck = new Gun { Position = new Vector3(1f, 0f, 0f) };
            _structures.Add(near);
            _structures.Add(far);
            _structures.Add(wreck);
            _gate.TakeDamage(300f);
            near.TakeDamage(150f);
            far.TakeDamage(150f);
            wreck.TakeDamage(999f);
            var beams = new List<Vector3>();
            hero.StructureMended += (from, to) => beams.Add(to);

            Assert.IsTrue(hero.TryUse(0));

            Assert.AreEqual(100f + 160f, _gate.Current, 1e-3f);
            Assert.AreEqual(50f + 60f, near.Current, 1e-3f);
            Assert.AreEqual(50f, far.Current, 0f, "only where Spencer stands");
            Assert.AreEqual(0f, wreck.Current, 0f, "a wreck is not raised");
            Assert.AreEqual(1, beams.Count);
            Assert.AreEqual(near.Position, beams[0]);
            Assert.IsFalse(hero.AbilityAt(0).Ready, "it cools down");
        }

        [Test]
        public void WithNothingHurtInReach_ItCannotBeUsed_SoItIsNeverPaidFor()
        {
            var perk = Make<HeroPerkDefinition>();
            Commander hero = Hero(new[] { GateRepairAbility(perk, FieldRepairAbility()) }, perk);
            var gun = new Gun { Position = new Vector3(1f, 0f, 0f) };
            _structures.Add(gun);
            Assert.IsFalse(hero.CanUse(0));
            Assert.IsFalse(hero.TryUse(0));
            Assert.IsTrue(hero.AbilityAt(0).Ready, "no cooldown for nothing");

            gun.TakeDamage(10f);
            Assert.IsTrue(hero.CanUse(0), "one hurt gun in reach is enough, the gate may be whole");
        }

        [Test]
        public void TheDefinition_SaysWhatIsMissing()
        {
            HeroAbilityDefinition bare = HeroAbilityTests.CreateAbility(HeroAbilityKind.FieldRepair, 25f, 40, 0f, 3.5f, 0.4f);
            _created.Add(bare);
            Assert.IsNotNull(bare.Problem(), "a field repair without a share for the guns");
            Assert.IsNull(FieldRepairAbility().Problem());

            HeroAbilityDefinition halfUpgrade = GateRepairAbility(Make<HeroPerkDefinition>(), null);
            Assert.IsNotNull(halfUpgrade.Problem(), "a perk that upgrades it to nothing");
        }
    }
}
