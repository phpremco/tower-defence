using System;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// A reference fight between two towers that share a role (S5 decision D3). The per-trait fights
    /// (<see cref="RoleScenario"/>) hold a role against everything without it; they cannot say which of two anti-armour
    /// guns is the answer to which kind of plate. A duel names both: the winner must clear the group faster per coin
    /// than the loser by the margin, at every moment the roles are held at. The role checks play it on the same matrix.
    /// </summary>
    [Serializable]
    public struct RoleDuel
    {
        [Tooltip("Asset name of the tower that must win this fight per coin.")]
        public string Winner;

        [Tooltip("Asset name of the tower it must beat.")]
        public string Loser;

        [Tooltip("Asset name of the creature the fight is against.")]
        public string Enemy;

        [Min(1)] public int Count;

        [Tooltip("Cells between two creatures of the group.")]
        [Min(0.1f)] public float Spacing;

        [Tooltip("True when the group is on the move (an unguided shell lands where its target was), false for a queue at a gate.")]
        public bool Moving;

        [Tooltip("The winner clears the group at least this many times faster per coin than the loser.")]
        [Min(1f)] public float Margin;

        public string Reason;

        /// <summary>The fight as the role matrix plays it; a duel is about its two towers, so it stands for no trait.</summary>
        public RoleScenario Scenario => new RoleScenario
        {
            Trait = EnemyTraits.None, Enemy = Enemy, Count = Count, Spacing = Spacing, Moving = Moving, Margin = Margin, Reason = Reason,
        };

        /// <summary>Null when the row can be played, otherwise what is missing (for the rules asset's validation).</summary>
        public string Problem()
        {
            if (string.IsNullOrWhiteSpace(Winner) || string.IsNullOrWhiteSpace(Loser) || string.IsNullOrWhiteSpace(Enemy))
            {
                return "needs a winner, a loser and a creature.";
            }

            if (string.Equals(Winner, Loser, StringComparison.Ordinal))
            {
                return $"sets '{Winner}' against itself.";
            }

            if (Count < 1 || Spacing <= 0f || Margin < 1f || string.IsNullOrWhiteSpace(Reason))
            {
                return $"('{Winner}' over '{Loser}') needs a count, a spacing, a margin of one or more and a reason.";
            }

            return null;
        }
    }
}
