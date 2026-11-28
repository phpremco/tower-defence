using System.Collections.Generic;
using Game.Combat;
using Game.Hero;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Field Repair's rule (S5 3.7) on stand-in structures: the guarded gate at its share, every standing gun and base
    /// turret in reach at theirs, at once; no wreck raised, nothing that bars the road but the guarded one, nothing out
    /// of reach, and no work (so no price, no cooldown) when nothing in reach is hurt. No assets, no scene.
    /// </summary>
    public sealed class FieldRepairTests
    {
        private const float Radius = 3.5f;
        private const float GateShare = 0.4f;
        private const float GunShare = 0.3f;

        private StructureRegistry _structures;
        private Fake _gate;
        private readonly List<IStructure> _mended = new List<IStructure>();

        [SetUp]
        public void SetUp()
        {
            _structures = new StructureRegistry();
            _gate = Add(new Fake(0f, 0f, 400f) { BlocksGround = true });
            _mended.Clear();
        }

        private Fake Add(Fake fake)
        {
            _structures.Add(fake);
            return fake;
        }

        private int Burst() => FieldRepair.Apply(_structures, Vector3.zero, Radius, GateShare, GunShare, _gate, _mended);

        [Test]
        public void TheBurst_MendsTheGuardedGate_AndEveryStandingGunInReach_AtOnce()
        {
            _gate.Hurt(300f);
            Fake near = Add(new Fake(2f, 2f, 180f));
            Fake edge = Add(new Fake(3.5f, 0f, 220f));
            near.Hurt(100f);
            edge.Hurt(200f);

            Assert.AreEqual(3, Burst());
            Assert.AreEqual(100f + 0.4f * 400f, _gate.Current, 1e-3f, "the gate: 40 % of its full health");
            Assert.AreEqual(80f + 0.3f * 180f, near.Current, 1e-3f, "a gun: 30 % of its own full health");
            Assert.AreEqual(20f + 0.3f * 220f, edge.Current, 1e-3f, "the radius is inclusive");
            Assert.AreEqual(2, _mended.Count, "one weld beam per gun; the gate shows its own repair");
            Assert.IsFalse(_mended.Contains(_gate));
        }

        [Test]
        public void ARepair_NeverGoesAboveFullHealth()
        {
            Fake gun = Add(new Fake(1f, 0f, 180f));
            gun.Hurt(10f);
            Burst();
            Assert.AreEqual(180f, gun.Current, 0f);
        }

        [Test]
        public void AWreck_IsNotRaised()
        {
            Fake wreck = Add(new Fake(1f, 0f, 180f));
            wreck.Hurt(500f);
            _gate.Hurt(100f);
            Assert.IsFalse(wreck.IsAlive);

            Assert.AreEqual(1, Burst(), "only the gate");
            Assert.AreEqual(0f, wreck.Current, 0f, "raising a wreck stays the crew's work");
            Assert.AreEqual(0, _mended.Count);
        }

        [Test]
        public void AWreckedGuardedGate_IsNotRaisedEither()
        {
            _gate.Hurt(1000f);
            Fake gun = Add(new Fake(1f, 0f, 180f));
            Assert.IsFalse(FieldRepair.HasWork(_structures, Vector3.zero, Radius, _gate), "a fallen gate and whole guns: nothing to mend");
            gun.Hurt(50f);
            Assert.AreEqual(1, Burst());
            Assert.AreEqual(0f, _gate.Current, 0f);
        }

        [Test]
        public void OutOfReach_AnotherGate_TheBase_AndWhatCannotBeMended_AreLeftAlone()
        {
            Fake far = Add(new Fake(3.6f, 0f, 180f));
            Fake otherGate = Add(new Fake(2f, 0f, 400f) { BlocksGround = true });
            Fake colony = Add(new Fake(1f, 1f, 600f) { IsBase = true });
            var drone = new Plain(1f, 0f);
            _structures.Add(drone);
            far.Hurt(100f);
            otherGate.Hurt(100f);
            colony.Hurt(100f);

            Assert.IsFalse(FieldRepair.HasWork(_structures, Vector3.zero, Radius, _gate));
            Assert.AreEqual(0, Burst());
            Assert.AreEqual(80f, far.Current, 0f, "only where Spencer stands");
            Assert.AreEqual(300f, otherGate.Current, 0f, "another gate is another post's");
            Assert.AreEqual(500f, colony.Current, 0f, "the base is mended only when it is what he guards");
            Assert.AreEqual(0, drone.Repaired, "a drone is no gun");
        }

        [Test]
        public void TheBase_IsMendedAtTheGateShare_WhenHeGuardsIt()
        {
            var colony = new Fake(0f, 0f, 600f) { IsBase = true };
            _structures.Add(colony);
            colony.Hurt(300f);
            Assert.AreEqual(1, FieldRepair.Apply(_structures, Vector3.zero, Radius, GateShare, GunShare, colony, _mended));
            Assert.AreEqual(300f + 240f, colony.Current, 1e-3f);
        }

        [Test]
        public void TheGuardedStructure_IsNeverMendedTwice()
        {
            // A guarded gun (a fixture that does not bar the road): it gets the guarded share, not the guns' share on top.
            var guardedGun = new Fake(0f, 0f, 200f);
            _structures.Add(guardedGun);
            guardedGun.Hurt(150f);
            FieldRepair.Apply(_structures, Vector3.zero, Radius, GateShare, GunShare, guardedGun, _mended);
            Assert.AreEqual(50f + 80f, guardedGun.Current, 1e-3f);
            Assert.AreEqual(0, _mended.Count);
        }

        [Test]
        public void ItIsPaidOnlyWhenSomethingIsMended()
        {
            Fake gun = Add(new Fake(1f, 0f, 180f));
            Assert.IsFalse(FieldRepair.HasWork(_structures, Vector3.zero, Radius, _gate), "everything whole: no price, no cooldown");
            gun.Hurt(1f);
            Assert.IsTrue(FieldRepair.HasWork(_structures, Vector3.zero, Radius, _gate), "one hurt gun in reach is work");
            gun.Hurt(1000f);
            Assert.IsFalse(FieldRepair.HasWork(_structures, Vector3.zero, Radius, _gate), "a wreck is not");
            _gate.Hurt(1f);
            Assert.IsTrue(FieldRepair.HasWork(_structures, Vector3.zero, Radius, _gate), "a hurt gate is");
        }

        [Test]
        public void WithoutTheLevelsStructures_ItMendsWhatHeGuards()
        {
            _gate.Hurt(300f);
            Assert.IsTrue(FieldRepair.HasWork(null, Vector3.zero, Radius, _gate));
            Assert.AreEqual(1, FieldRepair.Apply(null, Vector3.zero, Radius, GateShare, GunShare, _gate, null));
            Assert.AreEqual(260f, _gate.Current, 1e-3f);
            Assert.IsFalse(FieldRepair.HasWork(null, Vector3.zero, Radius, null));
        }

        [Test]
        public void OnTheGuns_ItHealsOnly_AFrozenOrOvergrownGunStaysAsItIs()
        {
            // Review M2: the gate repair's thaw must not become a burst over every gun in reach (a free answer to the
            // Frost Warden's freeze and Rotbloom's overgrowth).
            Fake frozenWhole = Add(new Fake(1f, 0f, 180f) { Hampered = true });
            Assert.IsFalse(FieldRepair.HasWork(_structures, Vector3.zero, Radius, _gate), "a whole gun in ice is no work: the ability cannot be bought for the thaw");
            Assert.AreEqual(0, Burst());
            Assert.IsTrue(frozenWhole.Hampered);

            Fake frozenHurt = Add(new Fake(2f, 0f, 180f) { Hampered = true });
            frozenHurt.Hurt(100f);
            Assert.AreEqual(1, Burst());
            Assert.AreEqual(80f + 0.3f * 180f, frozenHurt.Current, 1e-3f, "its health comes back");
            Assert.IsTrue(frozenHurt.Hampered, "the ice and the vines stay");
            Assert.IsTrue(frozenWhole.Hampered);
        }

        [Test]
        public void TheGuardedGate_IsRepairedAsTheGateRepairDoesIt()
        {
            // The slot's old ability thawed the one gate he guards (Docs/BOSSES.md, Frost Warden); its upgrade keeps that.
            _gate.Hampered = true;
            Assert.IsTrue(FieldRepair.HasWork(_structures, Vector3.zero, Radius, _gate));
            Assert.AreEqual(1, Burst());
            Assert.IsFalse(_gate.Hampered);
        }

        [Test]
        public void TheReusedList_HoldsOnlyThisBurst()
        {
            Fake gun = Add(new Fake(1f, 0f, 180f));
            gun.Hurt(100f);
            Burst();
            Assert.AreEqual(1, _mended.Count);
            gun.Hurt(1000f);
            Burst();
            Assert.AreEqual(0, _mended.Count);
        }

        /// <summary>A gun, gate or base as the rule sees a tower: a structure that can give a share of its health back.</summary>
        private sealed class Fake : IStructure, IGuardable, IMendable
        {
            private readonly float _max;

            public Fake(float x, float z, float max)
            {
                Position = new Vector3(x, 0f, z);
                _max = max;
                Current = max;
            }

            public Vector3 Position { get; }
            public float Current { get; private set; }
            public bool IsAlive => Current > 0f;
            public bool BlocksGround { get; set; }
            public bool IsBase { get; set; }
            public float HealthFraction => Current / _max;
            public IDamageGuard Guard { get; set; }

            /// <summary>Frozen or overgrown, as a tower can be: the gate repair ends it, a mend does not.</summary>
            public bool Hampered { get; set; }

            public bool CanRestore => IsAlive && (Current < _max || Hampered);
            public bool CanMend => IsAlive && Current < _max;

            public void Hurt(float amount) => Current = Mathf.Max(0f, Current - amount);

            public void TakeDamage(float amount) => Hurt(amount);

            public void Repair(float amount) => Current = Mathf.Min(_max, Current + amount);

            public void Restore(float fraction)
            {
                if (IsAlive)
                {
                    Hampered = false;
                    Mend(fraction);
                }
            }

            public void Mend(float fraction)
            {
                if (IsAlive)
                {
                    Current = Mathf.Min(_max, Current + _max * fraction);
                }
            }
        }

        /// <summary>A structure that is no gun (a drone): hurt and in reach, but nothing the hero mends.</summary>
        private sealed class Plain : IStructure
        {
            public Plain(float x, float z)
            {
                Position = new Vector3(x, 0f, z);
            }

            public Vector3 Position { get; }
            public bool IsAlive => true;
            public bool BlocksGround => false;
            public bool IsBase => false;
            public float HealthFraction => 0.5f;
            public int Repaired { get; private set; }

            public void TakeDamage(float amount)
            {
            }

            public void Repair(float amount) => Repaired++;
        }
    }
}
