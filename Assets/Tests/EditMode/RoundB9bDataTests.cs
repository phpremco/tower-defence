using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Editor;
using Game.Enemies;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Round B9b (rulings 196, 197, 198) in data: the Gravemaw breaks out at the start of its road and flanks forward
    /// only, level 20 has its raid on wave 30 and no cameo, no other level has a raid, the Gravemaw's voice has its two
    /// recorded roars and no other voice has any; the generator's own sources hold the same.
    /// </summary>
    public sealed class RoundB9bDataTests
    {
        private const string DataRoot = "Assets/_Project/Data";
        private const string VoicesFolder = DataRoot + "/Audio/Voices";
        private const float Eps = 1e-4f;

        private static EnemyDefinition Gravemaw => AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{DataRoot}/Enemies/Gravemaw.asset");

        private static EnemyDefinition Matriarch => AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{DataRoot}/Enemies/CinderMatriarch.asset");

        private static LevelDefinition Drillhead => AssetDatabase.LoadAssetAtPath<LevelDefinition>($"{DataRoot}/Levels/Level_C1_20.asset");

        // Catches a Gravemaw that still comes up under the rig, breaks out deep into its road, or may flank backwards.
        [Test]
        public void TheGravemaw_BreaksOutAtTheStartOfItsRoad_AndFlanksForwardOnly()
        {
            BossDefinition boss = Gravemaw.Boss;
            Assert.AreEqual(BossArrival.Rift, boss.Arrival);
            Assert.IsTrue(boss.EntersFromTheGround);
            Assert.AreEqual(3f, boss.Burrow.EntranceRoadCells, Eps);
            Assert.AreEqual(0f, boss.Burrow.Lanes.MaxLossCells, Eps);
            Assert.AreEqual(ProjectGenerator.GravemawEntranceRoadCells, boss.Burrow.EntranceRoadCells, Eps, "the generator's own number");
            Assert.AreEqual(ProjectGenerator.GravemawLaneMaxLossCells, boss.Burrow.Lanes.MaxLossCells, Eps, "the generator's own number");
        }

        // Catches a raid with other numbers than agreed: 15% of the bar, and nothing else that ends it.
        // TEST FIX (ruling 205): the stay and the cells kept from the base are gone.
        // TEST FIX (ruling 211): the share is 0.15 (was 0.2).
        [Test]
        public void ItsRaidNumbers_AreTheAgreedOnes()
        {
            BossRaidPower raid = Gravemaw.Boss.Raid;
            Assert.AreEqual(0.15f, raid.BarShare, Eps);
            Assert.IsNull(typeof(BossRaidPower).GetProperty("StaySeconds"), "a raid has a stay again");
            Assert.IsNull(typeof(BossRaidPower).GetProperty("KeepFromBaseCells"), "a raid keeps off the base again");
            Assert.AreEqual(4f, raid.AlarmSeconds, Eps);
            Assert.IsNull(raid.Problem());
        }

        // Catches a raid on another wave or road, a cameo left on level 20, and a raid on a level that should have none.
        [Test]
        public void Level20_HasItsRaidOnWave30_OnTheNorthRoad_AndNoCameo_AndNoOtherLevelRaids()
        {
            LevelDefinition level = Drillhead;
            Assert.AreEqual(30, level.BossRaid.Wave);
            Assert.AreEqual(LevelSpecs.DrillRaidWave, level.BossRaid.Wave, "the generator's own number");
            Assert.AreEqual(0, level.BossRaid.PathIndex);
            Assert.IsFalse(level.Paths[0].Flying, "its raid road is a ground road");
            Assert.IsNull(level.RaidProblem());
            Assert.IsFalse(level.Events.Any(e => e.Kind == LevelEventKind.BossCameo), "the cameo before the raid is still there");
            CampaignLevelSpec spec = LevelSpecs.All.First(s => s.Key == "C1_20");
            Assert.AreEqual(level.BossRaid.Wave, spec.BossRaid.Wave);
            Assert.AreEqual(level.BossRaid.PathIndex, spec.BossRaid.PathIndex);
            Assert.IsFalse(spec.Events.Any(e => e.Kind == LevelEventKind.BossCameo), "the spec still has the cameo");

            // TEST FIX (ruling 251, batch C2-L5): Matriarch's Caldera is the second finale with a raid (the Cinder Matriarch's,
            // wave AshenFinaleRaidWave on its north road); it holds its spec, and every other level still has none.
            LevelDefinition caldera = AssetDatabase.LoadAssetAtPath<LevelDefinition>(DataRoot + "/Levels/Level_C2_20.asset");
            Assert.IsNotNull(caldera, "Matriarch's Caldera exists");
            Assert.AreEqual(LevelSpecs.AshenFinaleRaidWave, caldera.BossRaid.Wave);
            Assert.AreEqual(0, caldera.BossRaid.PathIndex);
            Assert.IsNull(caldera.RaidProblem());
            CampaignLevelSpec calderaSpec = LevelSpecs.All.First(s => s.Key == "C2_20");
            Assert.AreEqual(caldera.BossRaid.Wave, calderaSpec.BossRaid.Wave);
            Assert.AreEqual(caldera.BossRaid.PathIndex, calderaSpec.BossRaid.PathIndex);

            // (round rRED, after round F9): Warden's Lake is the third finale with a raid (the Frost Warden's, wave
            // WardenRaidWave, on the ground road his spec names); it holds its spec, and every other level still has none.
            LevelDefinition lake = AssetDatabase.LoadAssetAtPath<LevelDefinition>(DataRoot + "/Levels/Level_C3_20.asset");
            Assert.IsNotNull(lake, "Warden's Lake exists");
            Assert.AreEqual(LevelSpecs.WardenRaidWave, lake.BossRaid.Wave);
            Assert.IsFalse(lake.Paths[lake.BossRaid.PathIndex].Flying, "the Warden's raid road is a ground road");
            Assert.IsNull(lake.RaidProblem());
            CampaignLevelSpec lakeSpec = LevelSpecs.All.First(s => s.Key == "C3_20");
            Assert.AreEqual(lake.BossRaid.Wave, lakeSpec.BossRaid.Wave);
            Assert.AreEqual(lake.BossRaid.PathIndex, lakeSpec.BossRaid.PathIndex);

            int others = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:LevelDefinition", new[] { DataRoot + "/Levels" }))
            {
                var other = AssetDatabase.LoadAssetAtPath<LevelDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (other != level && other != caldera && other != lake)
                {
                    others++;
                    Assert.IsFalse(other.BossRaid.Exists, other.name + " has a raid");
                }
            }

            Assert.Greater(others, 0, "no other level was looked at");
            foreach (CampaignLevelSpec otherSpec in LevelSpecs.All.Where(s => s.Key != "C1_20" && s.Key != "C2_20" && s.Key != "C3_20"))
            {
                Assert.IsFalse(otherSpec.BossRaid.Exists, otherSpec.Key + " has a raid in its spec");
            }
        }

        // Catches a Gravemaw without its recorded roars, a roar set that holds other clips, and any other voice that roars.
        // TEST FIX (ruling 246, round C2-F9): the Cinder Matriarch roars too, with her own two recordings; the two roaring
        // voices are exactly these, every other voice stays silent.
        [Test]
        public void OnlyTheGravemawsVoice_HasRoars_TheTwoRecordedOnes()
        {
            var roaring = new Dictionary<CreatureVoice, string[]>
            {
                { Gravemaw.Voice, new[] { "gravemaw_roar_01", "gravemaw_roar_02" } },
                { Matriarch.Voice, new[] { "matriarch_roar_01", "matriarch_roar_02" } },
            };
            foreach (KeyValuePair<CreatureVoice, string[]> pair in roaring)
            {
                CreatureVoice voice = pair.Key;
                Assert.IsNotNull(voice);
                Assert.AreEqual(2, voice.Roars.Count, voice.name);
                CollectionAssert.AreEquivalent(pair.Value, new[] { voice.Roars[0].name, voice.Roars[1].name }, voice.name);
                Assert.That(voice.Roars.Gain, Is.InRange(SoundSet.MinGain, SoundSet.MaxGain), voice.name);
            }

            Assert.AreEqual("roar", Loc.Get("sound_set.voice.roar"));

            // TEST FIX (red in em5): the sound library does not list the continent bosses' voices (a boss's voice hangs on its
            // enemy data), so "every other voice" is every voice asset in the voices folder.
            int others = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:CreatureVoice", new[] { VoicesFolder }))
            {
                var other = AssetDatabase.LoadAssetAtPath<CreatureVoice>(AssetDatabase.GUIDToAssetPath(guid));
                if (!roaring.ContainsKey(other))
                {
                    others++;
                    Assert.IsTrue(other.Roars.IsEmpty, other.name + " has roars");
                }
            }

            Assert.Greater(others, 0, "no other voice was read: this proves nothing");
        }

        // Catches a roar that picks another set than the boss's own roars (a growl, a screech), or a sound for a boss
        // whose voice has none: such a boss roars in silence.
        [Test]
        public void ARoar_IsOneOfTheBossesOwnRoars_AndNothingForAVoiceWithoutThem()
        {
            // TEST FIX (ruling 246, round C2-F9): the Cinder Matriarch roars with her own set as well.
            EnemyDefinition gravemaw = Gravemaw;
            EnemyDefinition matriarch = Matriarch;
            foreach (EnemyDefinition roarer in new[] { gravemaw, matriarch })
            {
                Assert.AreSame(roarer.Voice.Roars, new BossRoar(roarer, Vector3.zero).Roars, roarer.name);
                Assert.AreNotSame(roarer.Voice.Growls, new BossRoar(roarer, Vector3.zero).Roars, roarer.name);
            }

            Assert.IsNull(new BossRoar(null, Vector3.zero).Roars);
            int silent = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:EnemyDefinition", new[] { DataRoot + "/Enemies" }))
            {
                var enemy = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (enemy != gravemaw && enemy != matriarch)
                {
                    silent++;
                    Assert.IsNull(new BossRoar(enemy, Vector3.zero).Roars, enemy.name + " has a roar sound");
                }
            }

            Assert.Greater(silent, 0, "no other creature was looked at");
        }
    }
}
