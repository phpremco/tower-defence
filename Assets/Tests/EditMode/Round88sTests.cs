using System.Collections.Generic;
using Game.Balance;
using Game.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Round 88s. Balance: Hard's walkers on a map of fronts a tick tougher (<see cref="BalanceRules.SplitFrontWalkers"/>
    /// 0.73; Remco on Shard Ridge Hard: "still JUST a tiny bit too easy"). View: Remco: "Ik vind die krabben niet zo mooi": no rake of claws stands over a gun any
    /// more. A claw blow leaves short gouges flat on the ground at the target's foot and throws torn metal, and an
    /// ordinary creature's bite on a gate or the base shows the same, smaller (<see cref="GateBiteView"/>).
    /// </summary>
    public sealed class Round88sTests
    {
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

        [Test]
        public void HardsWalkers_OnAMapOfFronts_AreTheStepAboveMedium()
        {
            var rules = new BalanceRules();
            Assert.AreEqual(0.73f, rules.SplitFrontWalkersFor(2), 1e-4f, "Hard");
            Assert.AreEqual(0.6f, rules.SplitFrontWalkersFor(0), 1e-4f, "Easy");
            Assert.AreEqual(0.6f, rules.SplitFrontWalkersFor(1), 1e-4f, "Medium");
            Assert.AreEqual(0.6f, rules.SplitFrontWalkersFor(3), 1e-4f, "Psycho: its walkers were never what broke it (round 88l)");
        }

        [Test]
        public void AClawBlow_ScoresTheGround_AndThrowsTornMetal()
        {
            StrikeLook claw = StrikeLook.For(StrikeTheme.Claw);
            Assert.AreEqual(StrikeDecal.Claw, claw.Decal);
            Assert.That(claw.DecalSeconds, Is.InRange(1.2f, 1.8f), "the gouges fade in about a second and a half");
            Assert.LessOrEqual(claw.DecalSize, 1.1f, "short gouges, never wider than the gun's own cell");
            Assert.IsTrue(claw.ChipCovering, "torn metal is a chip that covers, not a glowing ember");
            Color chip = claw.Chip(new Color(1f, 0.22f, 0.12f));
            Assert.Less(chip.r - chip.b, 0.3f, "torn metal is grey, not the strike's red");

            var parent = new GameObject("Parent");
            _made.Add(parent);
            StrikeImpactView impact = StrikeImpactView.Create(parent.transform, StrikeTheme.Claw, new Color(1f, 0.22f, 0.12f));
            impact.Burst(new Vector3(3f, 0.6f, 2f), 0f, 1.8f);
            Transform mark = MarkOf(impact.transform, "StrikeClaws");
            Assert.IsNotNull(mark, "the claw mark is shown");
            Assert.Less(mark.position.y, 0.2f, "the gouges lie on the ground, not over the gun");
            Assert.Greater(Mathf.Abs(Vector3.Dot(mark.forward, Vector3.up)), 0.99f, "the gouges lie flat");
        }

        [Test]
        public void ABiteOnAGate_ShowsAtItsFoot_InEveryTheme()
        {
            var parent = new GameObject("Parent");
            _made.Add(parent);
            for (int theme = 0; theme < StrikeLook.Count; theme++)
            {
                GateBiteView bite = GateBiteView.Create(parent.transform, (StrikeTheme)theme, new Color(1f, 0.55f, 0.12f));
                Assert.IsFalse(bite.gameObject.activeSelf, "nothing shows before the first bite");
                bite.Play(new Vector3(1f, 0.4f, 1f), 0.03f, 0.45f);
                Transform mark = bite.transform.Find("Mark");
                Assert.IsTrue(mark.gameObject.activeSelf, $"{(StrikeTheme)theme}: the mark shows");
                Assert.Less(mark.position.y, 0.2f, $"{(StrikeTheme)theme}: the mark lies on the ground");
                Assert.Greater(Mathf.Abs(Vector3.Dot(mark.forward, Vector3.up)), 0.99f, $"{(StrikeTheme)theme}: the mark lies flat");
                Assert.Less(mark.localScale.x, 1.2f, $"{(StrikeTheme)theme}: a bite stays small");
            }
        }

        private static Transform MarkOf(Transform root, string texture)
        {
            foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(false))
            {
                Material material = renderer.sharedMaterial;
                if (material != null && material.mainTexture != null && material.mainTexture.name.Contains(texture))
                {
                    return renderer.transform;
                }
            }

            return null;
        }
    }
}
