using Game.Combat;
using Game.Core;
using Game.Editor;
using Game.Enemies;
using Game.Towers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Round B12 (ruling 211): the Gravemaw's raid ends at 15% of its bar, a gate takes half of its weight and blows, and
    /// a gate it lies on keeps holding the walkers; every other boss is as it was. A gate's sag (its burden) and its
    /// bridge are two things: the sag always shows, the bridge only when the boss on it gives one.
    /// </summary>
    public sealed class RoundB12Tests
    {
        private const string DataRoot = "Assets/_Project/Data";
        private const string BossFolder = DataRoot + "/Enemies/Bosses";
        private const string GravemawBoss = "GravemawBoss";
        private const float Eps = 1e-4f;

        private static EnemyDefinition Gravemaw => AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{DataRoot}/Enemies/Gravemaw.asset");

        private static Tower Gate(out GameObject go)
        {
            var definition = AssetDatabase.LoadAssetAtPath<TowerDefinition>($"{DataRoot}/Towers/Blockade.asset");
            Assert.IsNotNull(definition);
            go = new GameObject("Gate");
            var gate = go.AddComponent<Tower>();
            gate.enabled = false;
            var targets = new TargetRegistry();
            gate.Initialize(definition, targets, new ProjectilePool(targets, go.transform), PlayerModifiers.None);
            return gate;
        }

        // Catches a raid that still ends at a fifth of the bar, and data that drifted from the class's own number.
        [Test]
        public void TheGravemawsRaid_EndsAtFifteenPercentOfItsBar()
        {
            Assert.AreEqual(0.15f, BossRaidPower.DefaultBarShare, Eps);
            Assert.AreEqual(BossRaidPower.DefaultBarShare, Gravemaw.Boss.Raid.BarShare, Eps, "the data is not the agreed share");
            Assert.AreEqual(BossRaidPower.DefaultBarShare, new BossRaidPower().BarShare, Eps, "a fresh boss gets another share");
            Assert.IsNull(Gravemaw.Boss.Raid.Problem());
        }

        // Catches a Gravemaw that still breaks a gate at full strength or still opens it for the walkers, a generator
        // that would write other numbers, and a change to what it does to the base (its own numbers are untouched).
        [Test]
        public void TheGravemaw_HitsAGateAtHalfStrength_AndGivesTheWalkersNoBridge()
        {
            EnemyDefinition gravemaw = Gravemaw;
            ClimbPower climb = gravemaw.Boss.Climb;
            Assert.AreEqual(0.5f, climb.GateDamageShare, Eps, "a full gate must hold twice as long against it");
            Assert.AreEqual(ProjectGenerator.GravemawGateDamageShare, climb.GateDamageShare, Eps, "the generator's own number");
            Assert.IsFalse(climb.WalkersFollowOverGates, "walkers still climb over a gate it lies on");
            Assert.AreEqual(ProjectGenerator.GravemawWalkersFollowOverGates, climb.WalkersFollowOverGates, "the generator's own number");
            Assert.IsTrue(climb.ClimbsGates, "it no longer climbs gates");
            Assert.AreEqual(110f, gravemaw.BlockadeDamage, Eps, "its blows on the base are as before");
            Assert.AreEqual(18f, climb.GateWeightDamage, Eps, "its weight on the base is as before");
        }

        // Catches a change that leaked into another boss: each keeps the full blow on a gate and its bridge.
        [Test]
        public void EveryOtherBoss_HitsGatesInFull_AndKeepsItsBridge()
        {
            int others = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:BossDefinition", new[] { BossFolder }))
            {
                var boss = AssetDatabase.LoadAssetAtPath<BossDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (boss == null || boss.name == GravemawBoss)
                {
                    continue;
                }

                others++;
                Assert.AreEqual(1f, boss.Climb.GateDamageShare, Eps, boss.name);
                Assert.IsTrue(boss.Climb.WalkersFollowOverGates, boss.name);
            }

            Assert.Greater(others, 0, "no other boss was read: this proves nothing");
            var fresh = new ClimbPower();
            Assert.AreEqual(1f, fresh.GateDamageShare, Eps, "a fresh boss hits gates softer");
            Assert.IsTrue(fresh.WalkersFollowOverGates, "a fresh boss gives no bridge");
        }

        // Catches a gate that stops holding walkers because a boss that gives no bridge weighs on it, a sag that no
        // longer shows for such a boss, and a bridge lost for the bosses that do give one.
        [Test]
        public void AGateUnderABossWithoutABridge_SagsButStillHoldsTheWalkers()
        {
            Tower gate = Gate(out GameObject go);
            try
            {
                var structures = new StructureRegistry();
                structures.Add(gate);
                Vector3 inFront = gate.Position + Vector3.back;
                int sagChanges = 0;
                gate.BurdenChanged += _ => sagChanges++;

                gate.SetBurden(0.6f, bridges: false);
                Assert.AreEqual(0.6f, gate.Burden, Eps, "the sag does not show");
                Assert.AreEqual(1, sagChanges, "the view was not told of the sag");
                Assert.IsFalse(gate.IsBridged, "it is a bridge");
                Assert.IsTrue(gate.BlocksGround, "it no longer blocks the road");
                Assert.AreSame(gate, structures.FindBlocker(inFront, Enemy.BlockadeStopDistance), "a walker in front of it is not held");
                Assert.AreEqual(0f, structures.BridgeLiftAt(gate.Position, Enemy.BlockadeStopDistance), Eps, "a walker is lifted over it");

                gate.SetBurden(0.6f);
                Assert.IsTrue(gate.IsBridged, "a boss that gives a bridge no longer does");
                Assert.IsFalse(gate.BlocksGround);
                Assert.IsNull(structures.FindBlocker(inFront, Enemy.BlockadeStopDistance), "a bridged gate holds a walker");
                Assert.Greater(structures.BridgeLiftAt(gate.Position, Enemy.BlockadeStopDistance), 0f, "no climb over a bridged gate");

                gate.SetBurden(0f, bridges: false);
                Assert.AreEqual(0f, gate.Burden, Eps);
                Assert.IsFalse(gate.IsBridged);
                Assert.IsTrue(gate.BlocksGround, "with the boss gone it does not block");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
