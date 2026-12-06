using Game.Enemies;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Round B9 (ruling 193), the support packs and the lane numbers in data: a row per difficulty, found by the
    /// profile's name; a boss without rows gets none; numbers that make no sense are named by the validation.
    /// </summary>
    public sealed class RoundB9SupportTests
    {
        private const string DataRoot = "Assets/_Project/Data";
        private const float Eps = 1e-4f;

        private BossDefinition _boss;

        private static EnemyDefinition Enemy(string id) => AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{DataRoot}/Enemies/{id}.asset");

        [SetUp]
        public void SetUp() => _boss = ScriptableObject.CreateInstance<BossDefinition>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_boss);

        // Rows of (difficulty, packs of (creature, count)) written the way the generator writes them.
        private BossSupportPower Support(params (string Difficulty, (EnemyDefinition Enemy, int Count)[] Packs)[] rows)
        {
            var so = new SerializedObject(_boss);
            SerializedProperty list = so.FindProperty("_support._rows");
            list.arraySize = rows.Length;
            for (int r = 0; r < rows.Length; r++)
            {
                SerializedProperty row = list.GetArrayElementAtIndex(r);
                row.FindPropertyRelative("_difficulty").stringValue = rows[r].Difficulty;
                SerializedProperty packs = row.FindPropertyRelative("_packs");
                packs.arraySize = rows[r].Packs.Length;
                for (int p = 0; p < rows[r].Packs.Length; p++)
                {
                    SerializedProperty members = packs.GetArrayElementAtIndex(p).FindPropertyRelative("_members");
                    members.arraySize = 1;
                    members.GetArrayElementAtIndex(0).FindPropertyRelative("Enemy").objectReferenceValue = rows[r].Packs[p].Enemy;
                    members.GetArrayElementAtIndex(0).FindPropertyRelative("Count").intValue = rows[r].Packs[p].Count;
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            return _boss.Support;
        }

        private LaneSwitchPower Lanes(float stay, float minStay, int minGuns)
        {
            var so = new SerializedObject(_boss);
            so.FindProperty("_burrow._lanes._staySeconds").floatValue = stay;
            so.FindProperty("_burrow._lanes._minStaySeconds").floatValue = minStay;
            so.FindProperty("_burrow._lanes._minGuns").intValue = minGuns;
            so.ApplyModifiedPropertiesWithoutUndo();
            return _boss.Burrow.Lanes;
        }

        [Test]
        public void ABossWithoutRows_GetsNoSupport_AndThatIsNoProblem()
        {
            BossSupportPower none = _boss.Support;
            Assert.AreEqual(0, none.Rows.Length);
            Assert.IsNull(none.RowFor("Medium"));
            Assert.IsNull(none.Problem());
        }

        [Test]
        public void ARow_IsFoundByItsDifficultysName()
        {
            EnemyDefinition skitter = Enemy("Skitter");
            BossSupportPower support = Support(("Easy", new[] { (skitter, 4) }), ("Medium", new[] { (skitter, 5), (skitter, 3) }));
            Assert.IsNull(support.Problem());
            Assert.AreEqual(2, support.RowFor("Medium").Packs.Length);
            Assert.AreEqual(5, support.RowFor("Medium").Packs[0].Size);
            Assert.AreEqual(4, support.RowFor("Easy").Packs[0].Size);
            Assert.IsNull(support.RowFor("Hard"), "a difficulty without a row gets none");
            Assert.AreEqual(0.25f, support.Spacing, Eps);
        }

        [Test]
        public void RowsThatMakeNoSense_AreNamed()
        {
            EnemyDefinition skitter = Enemy("Skitter");
            StringAssert.Contains("names no difficulty", Support((string.Empty, new[] { (skitter, 4) })).Problem());
            StringAssert.Contains("has no pack", Support(("Medium", new (EnemyDefinition, int)[0])).Problem());
            StringAssert.Contains("empty pack", Support(("Medium", new[] { ((EnemyDefinition)null, 4) })).Problem());
            StringAssert.Contains("same difficulty", Support(("Medium", new[] { (skitter, 4) }), ("Medium", new[] { (skitter, 2) })).Problem());
        }

        [Test]
        public void APacksSize_CountsOnlyCreaturesThatExist()
        {
            EnemyDefinition skitter = Enemy("Skitter");
            BossSupportPower support = Support(("Medium", new[] { (skitter, 3), ((EnemyDefinition)null, 9) }));
            Assert.AreEqual(3, support.RowFor("Medium").Packs[0].Size);
            Assert.AreEqual(0, support.RowFor("Medium").Packs[1].Size);
        }

        [Test]
        public void LaneNumbers_ThatMakeNoSense_AreNamed()
        {
            Assert.IsNull(_boss.Burrow.Lanes.Problem(), "the class defaults make sense");
            StringAssert.Contains("least stay", Lanes(10f, 30f, 1).Problem());
            StringAssert.Contains("answerable", Lanes(40f, 15f, 0).Problem());
            Assert.IsNull(Lanes(40f, 15f, 1).Problem());
        }
    }
}
