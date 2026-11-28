using System.Collections.Generic;
using Game.Balance;
using Game.Core;
using Game.Editor;
using Game.Towers;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests
{
    /// <summary>
    /// The Railgun's paper gate on the real assets (S5 decision D3, spec 3.1), to be green before level 13 is built:
    /// the slug bypasses plate, the Railgun wins plate that walks loose per coin by the rules' margin and the Cannon
    /// wins plate that bunches, at every moment the roles are held at. If a duel fails, the slug's damage moves in
    /// <c>BalanceSheet</c>, never a level. The pure rule itself is in <see cref="ArmourBypassTests"/>.
    /// </summary>
    public sealed class RailgunDuelAssetTests
    {
        private static CombatRules Rules()
        {
            CombatRules rules = RoleMatrix.Rules();
            Assert.IsNotNull(rules, "no combat rules asset");
            return rules;
        }

        [Test]
        public void ThePiercingRow_Bypasses_AndOnlyThatRow()
        {
            CombatRules rules = Rules();
            foreach (DamageType type in System.Enum.GetValues(typeof(DamageType)))
            {
                Assert.AreEqual(type == DamageType.Piercing, rules.RuleOf(type).BypassesArmour, type + ": only the slug goes through plate");
            }

            var railgun = AssetDatabase.LoadAssetAtPath<TowerDefinition>("Assets/_Project/Data/Towers/Railgun.asset");
            Assert.IsNotNull(railgun);
            Assert.IsTrue(railgun.Profile.BypassesArmour, "the Railgun reads the rule through its damage type, nothing typed on the tower");
        }

        [Test]
        public void TheRules_NameTheLooseAndTheBunchedDuel()
        {
            RoleDuel[] duels = Rules().Duels;
            Assert.IsTrue(System.Array.Exists(duels, d => d.Winner == "Railgun" && d.Loser == "Cannon" && d.Margin >= 1.3f), "the Railgun must win loose plate by 1.3 (spec 3.1)");
            Assert.IsTrue(System.Array.Exists(duels, d => d.Winner == "Cannon" && d.Loser == "Railgun"), "the Cannon must win bunched plate");
            foreach (RoleDuel duel in duels)
            {
                Assert.IsNull(duel.Problem(), duel.Winner + " over " + duel.Loser);
            }
        }

        // S5 M4b (2026-11-28): the outlier of round M4 (five late Oozers, the sprayer at 0.73 of the Tesla per coin)
        // is gone with the curator's ruling: the film takes a quarter of the permanent damage upgrade's bonus
        // (BalanceRules.FilmUpgradeShare), so every duel cell holds at every moment.
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void TheDuels_Hold_PerCoin(int moment)
        {
            List<string> failures = RoleChecks.DuelFailures(Rules(), RoleChecks.Moments[moment]);
            Assert.IsEmpty(failures, "A duel is lost by the tower that must win it (move the slug's damage, not a level):\n" + string.Join("\n", failures));
        }

        [Test]
        public void TheStreamDuel_CreditsASlugThePlateThatFallsWithTheBody_AsTheLedgerDoes()
        {
            // Review M4: the stream duel counts the bar a tower takes off. The slug hurts the body alone, so on the
            // same walk a Railgun kills Bulwarks exactly as it kills soft creatures with a Bulwark's body; what it is
            // credited must differ by the ledger's share for a bypass, (body + plate) / body, and by nothing else.
            const float body = 155f;
            const float plate = 405f;
            var railgun = AssetDatabase.LoadAssetAtPath<TowerDefinition>("Assets/_Project/Data/Towers/Railgun.asset");
            Assert.IsNotNull(railgun);
            var plated = new StreamDuel.Stream { Body = body, Armour = plate, Speed = 0.7f, Spacing = 2f, Count = 40, Layer = TargetLayers.Ground, Family = CreatureFamily.None };
            StreamDuel.Stream soft = plated;
            soft.Armour = 0f;

            float onPlate = StreamDuel.Dps(railgun, 0, plated, StreamDuel.GameStep);
            float onSoft = StreamDuel.Dps(railgun, 0, soft, StreamDuel.GameStep);
            Assert.Greater(onSoft, 0f);
            Assert.AreEqual(ArmourMix.ShareOf(body, plate, ArmourMix.Bypass), onPlate / onSoft, 1e-3f);
        }
    }
}
