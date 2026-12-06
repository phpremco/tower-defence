using System.Collections.Generic;
using Game.Enemies;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// S5 round M8l: no creature that another creature sends, hatches, drops or leaves behind is a boss. The last wave's
    /// boss bounty counts by the wave under way, while a creature's bounty share follows its parent's wave, so a child boss
    /// could be paid by the wrong wave. If this goes red, the boss bounty must first follow the parent's wave too.
    /// Not covered: a creature a script picks from outside a creature's own data, and whether the spawner keeps using
    /// EscortRule for the plated walker. What a wave, a nest or the boss arena sends is nobody's child.
    /// </summary>
    public sealed class RoundM8lChildBossTests
    {
        private const string SplitRoute = "minion of a Split power";
        private const string OtherRoute = "minion of another power";

        private static readonly string[] Routes =
        {
            "minion of a Spawn power", SplitRoute, "crack minion", "egg", "hatchling", "pod", "shard",
        };

        [Test]
        public void NoCreatureAnotherCreatureSends_IsABoss()
        {
            var problems = new List<string>();
            var found = new HashSet<string>();
            foreach (EnemyDefinition parent in Creatures())
            {
                foreach (KeyValuePair<string, EnemyDefinition> child in ChildrenOf(parent))
                {
                    found.Add(child.Key);
                    if (child.Value.IsBoss)
                    {
                        problems.Add($"{parent.name}: {child.Key} {child.Value.name} is a boss");
                    }
                }
            }

            CollectionAssert.IsEmpty(problems);
            // A route nothing uses any more would pass without checking anything.
            CollectionAssert.IsSubsetOf(Routes, found, "every route is used by at least one creature");
        }

        // Catches a field added later, which the named routes above don't know.
        [Test]
        public void NoCreatureInTheDataOfAnotherCreature_IsABoss()
        {
            var problems = new List<string>();
            foreach (EnemyDefinition parent in Creatures())
            {
                var inData = new Dictionary<EnemyDefinition, string>();
                CollectCreatures(parent, inData, new HashSet<Object> { parent });
                foreach (KeyValuePair<string, EnemyDefinition> child in ChildrenOf(parent))
                {
                    Assert.IsTrue(inData.ContainsKey(child.Value), $"{parent.name}: the walk misses its {child.Key} {child.Value.name}");
                }

                foreach (KeyValuePair<EnemyDefinition, string> child in inData)
                {
                    if (child.Key.IsBoss)
                    {
                        problems.Add($"{parent.name}: {child.Value} {child.Key.name} is a boss");
                    }
                }
            }

            CollectionAssert.IsEmpty(problems);
        }

        // The spawner keeps the toughest plated walker it has sent, whatever was sent before, so no boss may ever win that place.
        [Test]
        public void ThePlatedWalkerOfABrood_IsNeverABoss()
        {
            var problems = new List<string>();
            EnemyDefinition best = null;
            int platedWalkingBosses = 0;
            foreach (EnemyDefinition creature in Creatures())
            {
                if (creature.IsBoss && EscortRule.Tougher(null, creature) != null)
                {
                    problems.Add($"{creature.name} can be a brood's plated walker and is a boss");
                }

                platedWalkingBosses += creature.IsBoss && !creature.Flies && creature.Armor > 0f ? 1 : 0;
                best = EscortRule.Tougher(best, creature);
            }

            CollectionAssert.IsEmpty(problems);
            Assert.Greater(platedWalkingBosses, 0, "only a boss with armour that walks puts the rule to the test");
            Assert.IsNotNull(best, "some creature can be the plated walker");
            Assert.IsFalse(best.IsBoss, best.name);
        }

        private static List<EnemyDefinition> Creatures()
        {
            var creatures = new List<EnemyDefinition>();
            foreach (string guid in AssetDatabase.FindAssets("t:EnemyDefinition", new[] { "Assets" }))
            {
                creatures.Add(AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid)));
            }

            Assert.IsNotEmpty(creatures);
            CollectionAssert.AllItemsAreNotNull(creatures);
            return creatures;
        }

        // Every boss's powers count, whatever its signature: data a creature doesn't use today may be used tomorrow.
        private static List<KeyValuePair<string, EnemyDefinition>> ChildrenOf(EnemyDefinition parent)
        {
            var children = new List<KeyValuePair<string, EnemyDefinition>>();
            foreach (BossAbilityDefinition ability in parent.Abilities)
            {
                string route = ability.Kind == BossAbilityKind.Spawn ? Routes[0] : ability.Kind == BossAbilityKind.Split ? SplitRoute : OtherRoute;
                Add(children, route, ability.Minion);
            }

            BossDefinition boss = parent.Boss;
            if (boss == null)
            {
                return children;
            }

            Add(children, "crack minion", boss.Burrow.CrackMinion);
            Add(children, "egg", boss.Hunt.Egg);
            Add(children, "hatchling", boss.Hunt.Hatchling);
            Add(children, "pod", boss.Overgrowth.Pod);
            foreach (ShardSpec shard in boss.Split.Shards)
            {
                Add(children, "shard", shard.Enemy);
            }

            return children;
        }

        private static void Add(List<KeyValuePair<string, EnemyDefinition>> children, string route, EnemyDefinition child)
        {
            if (child != null)
            {
                children.Add(new KeyValuePair<string, EnemyDefinition>(route, child));
            }
        }

        // Walks the project's own data from a creature on. It stops at every other creature, which is a parent of its own.
        private static void CollectCreatures(Object from, Dictionary<EnemyDefinition, string> into, HashSet<Object> seen)
        {
            using var data = new SerializedObject(from);
            SerializedProperty property = data.GetIterator();
            while (property.Next(true))
            {
                if (property.propertyType != SerializedPropertyType.ObjectReference)
                {
                    continue;
                }

                if (property.objectReferenceValue is EnemyDefinition creature)
                {
                    into[creature] = $"{from.name}.{property.propertyPath}";
                }
                else if (property.objectReferenceValue is ScriptableObject next && seen.Add(next))
                {
                    CollectCreatures(next, into, seen);
                }
            }
        }
    }
}
