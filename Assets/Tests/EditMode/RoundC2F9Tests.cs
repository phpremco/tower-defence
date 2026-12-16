using System.Collections.Generic;
using Game.Bosses;
using Game.Core;
using Game.Editor;
using Game.Enemies;
using Game.Levels;
using Game.PathObjects;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Round C2-F9: the Cinder Matriarch at the Gravemaw's standard, as logic and data. Her bar rule (written before any
    /// fight): on every difficulty the Gravemaw's current bar, in its form; her raid's leave share, kinder on Easy and
    /// Medium; the hunt that only goes where the player has guns (ruling 179) and only within her reach; the meter that
    /// shows a raid's way to its end; the Lava Ball resisted and the Cryo's slow deeper on her fire body; her brood and her
    /// roar; and her clips without a flipping bone.
    /// </summary>
    public sealed class RoundC2F9Tests
    {
        private const string EnemyFolder = "Assets/_Project/Data/Enemies";
        private const string DifficultyFolder = "Assets/_Project/Data/Difficulty";
        private const string ArtFolder = "Assets/_Project/Data/Art";
        private static readonly string[] Difficulties = { "Easy", "Medium", "Hard", "Psycho" };

        private static EnemyDefinition Enemy(string id) => AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{EnemyFolder}/{id}.asset");

        private static DifficultyProfile Difficulty(string id) => AssetDatabase.LoadAssetAtPath<DifficultyProfile>($"{DifficultyFolder}/{id}.asset");

        // A continent boss's bar in a finale whose wave names its own multiplier (EnemySpawner.Launch on a level of scale 1).
        private static float Bar(EnemyDefinition boss, DifficultyProfile difficulty, float multiplier) =>
            (boss.MaxHealth + boss.Armor) * difficulty.HealthMultiplier * difficulty.BossHealthShare * boss.Boss.HealthOn(difficulty.name) * multiplier;

        // ---------------------------------------------------------------- the bar rule

        [Test]
        public void HerBar_OnEveryDifficulty_IsTheGravemawsBar_TimesHerShare()
        {
            EnemyDefinition matriarch = Enemy("CinderMatriarch");
            EnemyDefinition gravemaw = Enemy("Gravemaw");
            Assert.AreEqual(LevelSpecs.MatriarchBookBar, matriarch.MaxHealth + matriarch.Armor, 0.5f, "her book bar is her data");
            Assert.AreEqual(LevelSpecs.GravemawBookBar, gravemaw.MaxHealth + gravemaw.Armor, 0.5f, "the Gravemaw's book bar is its data");
            float[] hers = LevelSpecs.AshenFinaleBoss;
            Assert.AreEqual(Difficulties.Length, hers.Length);
            for (int d = 0; d < Difficulties.Length; d++)
            {
                DifficultyProfile difficulty = Difficulty(Difficulties[d]);
                // TEST FIX (round rUPG, ruling 287): her bar follows the expected upgrades, a share above his that her spec names.
                float his = Bar(gravemaw, difficulty, LevelSpecs.DrillFinaleBoss[d]) * LevelSpecs.MatriarchBarShare[d];
                Assert.AreEqual(his, Bar(matriarch, difficulty, hers[d]), his * 1e-4f, Difficulties[d] + ": her bar is the Gravemaw's times her share");
            }

            Assert.AreEqual(35046f, Bar(matriarch, Difficulty("Medium"), hers[1]), 1f, "Medium: x1.1 of the Gravemaw's 31860");
            for (int d = 1; d < Difficulties.Length; d++)
            {
                Assert.Greater(Bar(matriarch, Difficulty(Difficulties[d]), hers[d]), Bar(matriarch, Difficulty(Difficulties[d - 1]), hers[d - 1]), "a harder difficulty never has a smaller bar");
            }
        }

        [Test]
        public void HerArmour_IsAThirdOfHerBar_AsEveryBossCarriesIt()
        {
            EnemyDefinition matriarch = Enemy("CinderMatriarch");
            Assert.AreEqual(matriarch.MaxHealth * 0.5f, matriarch.Armor, 1f, "BossArmourShare 0.5 of her body (COMBAT_RULES section 2)");
        }

        // ---------------------------------------------------------------- the raid

        [Test]
        public void HerRaid_EndsAtTwelvePercentOnEasyAndMedium_AndAtTheGravemawsFifteenAbove()
        {
            BossDefinition matriarch = Enemy("CinderMatriarch").Boss;
            BossDefinition gravemaw = Enemy("Gravemaw").Boss;
            Assert.IsNull(matriarch.Raid.Problem());
            Assert.AreEqual(0.12f, matriarch.Raid.BarShareOn("Easy"), 1e-6f);
            Assert.AreEqual(0.12f, matriarch.Raid.BarShareOn("Medium"), 1e-6f);
            Assert.AreEqual(BossRaidPower.DefaultBarShare, matriarch.Raid.BarShareOn("Hard"), 1e-6f);
            Assert.AreEqual(BossRaidPower.DefaultBarShare, matriarch.Raid.BarShareOn("Psycho"), 1e-6f);
            foreach (string difficulty in Difficulties)
            {
                Assert.AreEqual(BossRaidPower.DefaultBarShare, gravemaw.Raid.BarShareOn(difficulty), 1e-6f, "the Gravemaw's raid is as it was: " + difficulty);
            }

            DifficultyProfile medium = Difficulty("Medium");
            float hers = Bar(Enemy("CinderMatriarch"), medium, LevelSpecs.AshenFinaleBoss[1]) * matriarch.Raid.BarShareOn("Medium");
            float his = Bar(Enemy("Gravemaw"), medium, LevelSpecs.DrillFinaleBoss[1]) * gravemaw.Raid.BarShareOn("Medium");
            // TEST FIX (round rUPG, ruling 287): 12 % of her larger bar; his 4779 was set for a player without upgrades.
            Assert.AreEqual(4205f, hers, 2f, "Medium: she leaves after 4205 points");
            Assert.Less(hers, his * 0.9f, "a clear margin under the Gravemaw's 4779");
        }

        [Test]
        public void ARaidClock_ShowsTheWayToItsEnd_AndEndsWhereTheMeterIsFull()
        {
            var clock = new RaidClock(0.12f, 0.9f);
            Assert.AreEqual(0f, clock.Progress(0.9f), 1e-6f, "nothing lost yet");
            Assert.AreEqual(0.5f, clock.Progress(0.9f - 0.054f), 1e-4f, "half of 12% of the 0.9 it came up with");
            Assert.IsFalse(clock.IsOver(0.9f - 0.1f));
            Assert.AreEqual(1f, clock.Progress(0.9f - 0.108f), 1e-4f);
            Assert.IsTrue(clock.IsOver(0.9f - 0.108f), "the meter is full where the raid ends");
            Assert.AreEqual(1f, clock.Progress(0.1f), "never past full");
            Assert.AreEqual(0f, clock.Progress(1f), "healing above where it came up shows no progress below zero");
        }

        [Test]
        public void ARaidPower_WithoutSharesPerDifficulty_KeepsItsOneShareEverywhere()
        {
            var power = new BossRaidPower();
            Assert.IsNull(power.Problem());
            foreach (string difficulty in Difficulties)
            {
                Assert.AreEqual(BossRaidPower.DefaultBarShare, power.BarShareOn(difficulty), 1e-6f, difficulty);
            }

            Assert.AreEqual(BossRaidPower.DefaultBarShare, power.BarShareOn(string.Empty), 1e-6f, "a level without a difficulty profile");
        }

        // ---------------------------------------------------------------- the hunt

        [Test]
        public void TheHunt_TakesTheNearestAnsweredColdTower_WithinHerReach()
        {
            var towers = new List<ColdHunt.Candidate>
            {
                new ColdHunt.Candidate(new Vector3(2f, 0f, 0f), true, true, false),
                new ColdHunt.Candidate(new Vector3(6f, 0f, 0f), true, true, true),
                new ColdHunt.Candidate(new Vector3(4f, 0f, 0f), false, true, true),
                new ColdHunt.Candidate(new Vector3(30f, 0f, 0f), true, true, true),
            };
            Assert.AreEqual(1, ColdHunt.Choose(Vector3.zero, towers, 14f), "the nearest cold tower a gun guards; the lone one nearer is left");
            towers[1] = new ColdHunt.Candidate(new Vector3(6f, 0f, 0f), true, false, true);
            Assert.AreEqual(-1, ColdHunt.Choose(Vector3.zero, towers, 14f), "the guarded one is a wreck and the next is out of reach: she takes the road");
            Assert.AreEqual(3, ColdHunt.Choose(Vector3.zero, towers, 40f));
            Assert.AreEqual(3, ColdHunt.Choose(Vector3.zero, towers), "the old call keeps no reach");
        }

        [Test]
        public void APlace_IsAnswered_ByEnoughGunsWithinReach()
        {
            var guns = new List<Vector3> { new Vector3(3f, 0f, 0f), new Vector3(0f, 5f, 4f), new Vector3(9f, 0f, 0f) };
            Assert.IsTrue(ColdHunt.IsAnswered(Vector3.zero, guns, 4.5f, 1), "a gun 3 away; height does not count");
            Assert.IsTrue(ColdHunt.IsAnswered(Vector3.zero, guns, 4.5f, 2), "and one 4 away on the flat");
            Assert.IsFalse(ColdHunt.IsAnswered(Vector3.zero, guns, 4.5f, 3), "the third is 9 away");
            Assert.IsFalse(ColdHunt.IsAnswered(Vector3.zero, new List<Vector3>(), 4.5f, 1), "no gun: no answer");
        }

        [Test]
        public void HerHunt_NeedsAGunAtItsTarget_AndHasAReach()
        {
            HuntPower hunt = Enemy("CinderMatriarch").Boss.Hunt;
            Assert.GreaterOrEqual(hunt.MinGuns, 1, "a hunted tower is always answered (ruling 179)");
            Assert.GreaterOrEqual(hunt.AnswerReach, 3f, "a gun on the next pads answers");
            Assert.Greater(hunt.HuntReach, hunt.AnswerReach);
            Assert.Greater(hunt.LeaveWalkCells, 0f, "she walks to a bank to dive away");
        }

        // ---------------------------------------------------------------- her body

        [Test]
        public void HerFireBody_ResistsTheLavaBall_AndTheCryoBitesHarder()
        {
            EnemyDefinition matriarch = Enemy("CinderMatriarch");
            Assert.AreEqual(CreatureFamily.Fire, matriarch.Family, "a body that lives in fire");
            Assert.AreEqual(CreatureFamily.Fire, ProjectGenerator.CreatureFamilies["CinderMatriarch"], "the generator's table says so too");
            CombatRules rules = matriarch.Rules;
            var lavaBall = AssetDatabase.LoadAssetAtPath<PathObjectDefinition>("Assets/_Project/Data/PathObjects/LavaBall.asset");
            Assert.AreEqual(0.5f, rules.FamilyFactor(lavaBall.DamageType, matriarch.Family), 1e-6f, "the Lava Ball lands at half: resisted, not immune");
            var cryo = AssetDatabase.LoadAssetAtPath<Game.Towers.TowerDefinition>("Assets/_Project/Data/Towers/Cryo.asset");
            float slow = rules.ProfileOf(cryo.DamageType, cryo.Id).ChillOn(matriarch.Family, cryo.SlowFactor);
            Assert.Less(slow, cryo.SlowFactor, "the Cryo leaves her less of her speed than anything else");
            Assert.Greater(slow, 0f);
        }

        [Test]
        public void HerData_IsTheGravemawsStandard()
        {
            BossDefinition boss = Enemy("CinderMatriarch").Boss;
            Assert.AreEqual(BossArrival.Pool, boss.Arrival, "out of the largest lava pool");
            Assert.AreEqual(PoolKinds.Lava, boss.Dive.Pools);
            Assert.AreEqual(BossSignature.HuntTheCold, boss.Signature);
            // Ruling 247: her rise is one held scene by her data.
            Assert.IsTrue(boss.Scene.HeldRise, "her rise is not a held scene");
            // Ruling 246: the Gravemaw's softer gate is his alone (ruling 215); a gate takes her in full and keeps its bridge.
            Assert.AreEqual(1f, boss.Climb.GateDamageShare, 1e-6f, "a gate takes her blows in full");
            Assert.IsTrue(boss.Climb.WalkersFollowOverGates, "a gate she stands on is a bridge, as for every boss but the Gravemaw");
            Assert.AreEqual(ProjectGenerator.MatriarchClutches, boss.Hunt.Clutches);
            Assert.AreEqual(ProjectGenerator.MatriarchBroodPhase, boss.Hunt.BroodPhase);
            Assert.AreEqual(ProjectGenerator.MatriarchClutchInterval, boss.Hunt.ClutchInterval, 1e-6f);
            Assert.AreEqual("FireLarva", boss.Hunt.Hatchling.name, "her eggs hatch fire larvae");
            Assert.AreEqual("CinderEgg", boss.Hunt.Egg.name);
            Assert.AreEqual(0, boss.Support.Rows.Length, "her brood is her support: no packs");
        }

        [Test]
        public void HerClutch_HatchesEachEggOnce_UnlessShot()
        {
            BossDefinition boss = Enemy("CinderMatriarch").Boss;
            var clutch = new EggClutch<string>(boss.Hunt.HatchSeconds);
            var hatched = new List<string>();
            for (int i = 0; i < boss.Hunt.EggsPerClutch; i++)
            {
                clutch.Lay("egg" + i);
            }

            Assert.IsTrue(clutch.Remove("egg0"), "the first is shot");
            clutch.Step(boss.Hunt.HatchSeconds - 0.01f, hatched);
            Assert.IsEmpty(hatched, "nothing before its time");
            clutch.Step(0.02f, hatched);
            Assert.AreEqual(boss.Hunt.EggsPerClutch - 1, hatched.Count, "every egg not shot hatches, once");
            clutch.Step(boss.Hunt.HatchSeconds, hatched);
            Assert.IsEmpty(hatched);
        }

        [Test]
        public void SheRoars_WithHerOwnTwoRecordings()
        {
            var voice = AssetDatabase.LoadAssetAtPath<CreatureVoice>("Assets/_Project/Data/Audio/Voices/Voice_CinderMatriarch.asset");
            Assert.AreSame(voice, Enemy("CinderMatriarch").Voice);
            var so = new SerializedObject(voice);
            SerializedProperty clips = so.FindProperty("_roars._clips");
            Assert.AreEqual(2, clips.arraySize, "two roars");
            for (int i = 0; i < clips.arraySize; i++)
            {
                Object clip = clips.GetArrayElementAtIndex(i).objectReferenceValue;
                Assert.IsNotNull(clip);
                StringAssert.StartsWith("matriarch_roar_0", clip.name);
            }

            Assert.Greater(so.FindProperty("_roars._gain").floatValue, 0f);
        }

        // As the Gravemaw's (CreatureArtTests): no bone that shows turns more than this between two frames at 30 a second.
        [Test]
        public void HerPathClips_NeverFlipAVisibleBone()
        {
            const float MaxDegreesPerFrame = 60f;
            const float FramesPerSecond = 30f;
            const float VisibleScale = 0.1f;
            string[] clipNames =
            {
                "Walk", "Hunt_Stride", "Smash", "Dive_Into_Liquid", "Surface_Burst", "Lay_Eggs", "Roar", "Death",
                "Climb_Up", "Climb_Down", "Gate_Mount", "Gate_Straddle_Loop", "Gate_Dismount",
            };
            var art = AssetDatabase.LoadAssetAtPath<ModelArtDefinition>($"{ArtFolder}/CinderMatriarch.asset");
            var model = Object.Instantiate(art.Model);
            var jumps = new List<string>();
            try
            {
                var bones = new List<Transform>();
                foreach (Transform node in model.GetComponentsInChildren<Transform>(true))
                {
                    if (node != model.transform)
                    {
                        bones.Add(node);
                    }
                }

                int checkedClips = 0;
                foreach (ModelClip clip in art.Clips)
                {
                    if (clip.Clip == null || System.Array.IndexOf(clipNames, clip.Clip.name) < 0)
                    {
                        continue;
                    }

                    checkedClips++;
                    int frames = Mathf.RoundToInt(clip.Clip.length * FramesPerSecond);
                    var previous = new Quaternion[bones.Count];
                    var shown = new bool[bones.Count];
                    for (int f = 0; f <= frames; f++)
                    {
                        clip.Clip.SampleAnimation(model, Mathf.Min(f / FramesPerSecond, clip.Clip.length));
                        for (int b = 0; b < bones.Count; b++)
                        {
                            bool shows = bones[b].lossyScale.x > VisibleScale;
                            float turn = Quaternion.Angle(previous[b], bones[b].localRotation);
                            if (f > 0 && shows && shown[b] && turn >= MaxDegreesPerFrame)
                            {
                                jumps.Add($"{clip.Clip.name}: {bones[b].name} turns {turn:0} degrees at frame {f}");
                            }

                            previous[b] = bones[b].localRotation;
                            shown[b] = shows;
                        }
                    }
                }

                Assert.AreEqual(clipNames.Length, checkedClips, "not every clip is in her art");
            }
            finally
            {
                Object.DestroyImmediate(model);
            }

            Assert.IsEmpty(jumps, string.Join("\n", jumps));
        }
    }
}
