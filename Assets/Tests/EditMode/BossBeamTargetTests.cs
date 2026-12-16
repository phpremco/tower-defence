using System.Reflection;
using Game.Combat;
using Game.Enemies;
using Game.Towers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Batch C3-L2: a boss's beam and the gun under it. A gun the player sells or combines is destroyed, not wrecked; the beam
    /// used to read it through its interface and threw every frame from then on (seen on Blue Crevasse, Psycho).
    /// </summary>
    public sealed class BossBeamTargetTests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        [Test]
        public void ABeamStops_WhenTheGunUnderIt_IsSoldOrCombined()
        {
            var body = new GameObject("Boss");
            var gun = new GameObject("Gun");
            var definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            var laser = ScriptableObject.CreateInstance<BossAbilityDefinition>();
            try
            {
                var kind = new SerializedObject(laser);
                kind.FindProperty("_kind").enumValueIndex = (int)BossAbilityKind.Laser;
                kind.FindProperty("_interval").floatValue = 100f;
                kind.FindProperty("_firstDelay").floatValue = 50f;
                kind.ApplyModifiedPropertiesWithoutUndo();
                var powers = new SerializedObject(definition);
                SerializedProperty list = powers.FindProperty("_abilities");
                list.arraySize = 1;
                list.GetArrayElementAtIndex(0).objectReferenceValue = laser;
                powers.ApplyModifiedPropertiesWithoutUndo();

                var enemy = body.AddComponent<Enemy>();
                var abilities = body.AddComponent<BossAbilities>();
                var structures = new StructureRegistry();
                abilities.Initialize(structures, (d, boss) => { }, (origin, range) => null);
                enemy.Initialize(definition, new[] { Vector3.zero, Vector3.forward * 100f }, 1f, 1f, 0f, new TargetRegistry(), structures, 1f, EnemyOrigin.Gate, 0f, 1f);

                // The beam is on this gun, and the gun goes.
                typeof(BossAbilities).GetField("_laserTarget", Hidden).SetValue(abilities, gun.AddComponent<Tower>());
                typeof(BossAbilities).GetField("_laserIndex", Hidden).SetValue(abilities, 0);
                Assert.IsTrue(abilities.LaserActive);
                Object.DestroyImmediate(gun);

                Assert.DoesNotThrow(() => abilities.TryLaserAim(0f, out _));
                Assert.DoesNotThrow(() => abilities.Step(0.1f));
                Assert.IsFalse(abilities.LaserActive, "no gun, no beam");
            }
            finally
            {
                Object.DestroyImmediate(body);
                Object.DestroyImmediate(gun);
                Object.DestroyImmediate(definition);
                Object.DestroyImmediate(laser);
            }
        }
    }
}
