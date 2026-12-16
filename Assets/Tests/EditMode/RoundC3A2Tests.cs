using System.Collections.Generic;
using System.Reflection;
using Game.Balance;
using Game.Combat;
using Game.Core;
using Game.Editor;
using Game.Enemies;
using Game.Hero;
using Game.Levels;
using Game.Towers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Round C3-A2: the ice family's rule row (and that it is the only new one), the pack that huddles against a blast (the
    /// live creature, the two reference fights and the ledger), Spencer's Armor Piercing, the coat a creature wears on a
    /// continent, the data of the Shiverling and the Shardback, Northern Crown's art set, and what the merged guns are worth
    /// against the same coins spent on their parents (ruling 278).
    /// </summary>
    public sealed class RoundC3A2Tests
    {
        private const string EnemyFolder = "Assets/_Project/Data/Enemies";
        private const string PerkPath = "Assets/_Project/Data/Hero/Perks/Perk_ArmorPiercing.asset";
        private const string HeroPath = "Assets/_Project/Data/Hero/Commander.asset";
        private const string NorthSetPath = BlenderEnvironmentBuilder.SetFolder + "/NorthernCrown.asset";
        private const float Damage = 10f;
        private const float Near = 1e-4f;
        private static readonly BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
        private static readonly HuddleSpec Huddle = new HuddleSpec { Radius = 1f, Mates = 3, BlastShare = 0.6f };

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

        private static EnemyDefinition Creature(string id) => AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{EnemyFolder}/{id}.asset");

        private static TowerDefinition Gun(string id) => AssetDatabase.LoadAssetAtPath<TowerDefinition>($"Assets/_Project/Data/Towers/{id}.asset");

        // ---- the rule table -------------------------------------------------------------------------------------------

        [Test]
        public void IceTakesAQuarterOfABlast_AndNoOtherPairOfTheTableMoved()
        {
            CombatRules rules = RoleMatrix.Rules();
            foreach (DamageType type in System.Enum.GetValues(typeof(DamageType)))
            {
                Assert.AreEqual(type == DamageType.Explosive ? ProjectGenerator.IceBlastFactor : 1f, rules.FamilyFactor(type, CreatureFamily.Ice), Near, type + " on ice");
                Assert.AreEqual(1f, rules.FamilyFactor(type, CreatureFamily.None), type + " on everything else");
            }

            Assert.AreEqual(1.5f, rules.FamilyFactor(DamageType.Beam, CreatureFamily.Energy), Near);
            Assert.AreEqual(0.5f, rules.FamilyFactor(DamageType.Arc, CreatureFamily.Energy), Near);
            Assert.AreEqual(ProjectGenerator.FireBurnFactor, rules.FamilyFactor(DamageType.Burn, CreatureFamily.Fire), Near);
            Assert.AreEqual(4, rules.Families.Length, "a new pair is a ruling of its own");
        }

        [Test]
        public void EveryWeaponsShares_OnArmourAndInTheAir_AreWhatTheyWere()
        {
            CombatRules rules = RoleMatrix.Rules();
            (DamageType Type, float Armour, float Air)[] rows =
            {
                (DamageType.Explosive, 1f, 1f), (DamageType.Bullet, 0.2f, 0.2f), (DamageType.Beam, 0.1f, 0.2f), (DamageType.Blade, 0.5f, 0f), (DamageType.Arc, 0.2f, 0.4f),
            };
            foreach ((DamageType type, float armour, float air) in rows)
            {
                DamageProfile profile = rules.ProfileOf(type, string.Empty);
                Assert.AreEqual(armour, profile.Armour, Near, type + " on armour");
                Assert.AreEqual(air, profile.Air, Near, type + " in the air");
                Assert.AreEqual(type == DamageType.Explosive, profile.IsBlast, type + ": only a blast is kept out by a huddle");
            }
        }

        [Test]
        public void OnlyTheWalkingIceCreatures_AreOfTheIceFamily()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:EnemyDefinition", new[] { EnemyFolder }))
            {
                var enemy = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                bool ice = enemy.name == ProjectGenerator.ShardbackId || enemy.name == ProjectGenerator.ShiverlingId
                    || enemy.name == ProjectGenerator.HoarweaverId || enemy.name == ProjectGenerator.HoarMatronId || enemy.name == ProjectGenerator.FloebreakerId
                    || enemy.name == ProjectGenerator.GlazebackId;
                Assert.AreEqual(ice, enemy.Family == CreatureFamily.Ice, enemy.name);
                Assert.AreEqual(enemy.name == ProjectGenerator.ShiverlingId, enemy.Huddle.Huddles, enemy.name + ": who huddles");
            }
        }

        // ---- the huddle ----------------------------------------------------------------------------------------------

        [Test]
        public void TheSpec_SheltersFromItsNumberOfMatesOn()
        {
            Assert.IsTrue(Huddle.Huddles);
            Assert.AreEqual(1f, Huddle.ShareWith(2));
            Assert.AreEqual(0.6f, Huddle.ShareWith(3), Near);
            Assert.AreEqual(0.6f, Huddle.ShareWith(13), Near);
            Assert.IsFalse(default(HuddleSpec).Huddles);
            Assert.AreEqual(1f, default(HuddleSpec).ShareWith(13), "all zero: it never huddles");
        }

        [Test]
        public void ALivePack_TakesPartOfABlast_AndAllOfEverythingElse()
        {
            EnemyDefinition shiverling = Creature(ProjectGenerator.ShiverlingId);
            CombatRules rules = RoleMatrix.Rules();
            DamageProfile blast = rules.ProfileOf(DamageType.Explosive, "Cannon");
            var registry = new TargetRegistry();
            var pack = new List<Enemy>();
            for (int i = 0; i <= shiverling.Huddle.Mates; i++)
            {
                pack.Add(Live(shiverling, registry, i * 0.3f));
            }

            Enemy first = pack[0];
            float share = shiverling.Huddle.BlastShare;
            Assert.AreEqual(Damage * ProjectGenerator.IceBlastFactor * share, Loss(first, () => Hits.Deal(first, Damage, blast)), Near, "a shell: a quarter on ice, and the huddle's share of that");
            Assert.AreEqual(Damage * ProjectGenerator.IceBlastFactor, Loss(first, () => Hits.Deal(first, Damage, blast, null, false)), Near, "an aimed hit of the same type is no blast");
            Assert.AreEqual(Damage, Loss(first, () => Hits.Deal(first, Damage, rules.ProfileOf(DamageType.Arc, "Tesla"))), Near, "an arc goes through the pack");
            Assert.AreEqual(Damage, Loss(first, () => Hits.Deal(first, Damage, rules.ProfileOf(DamageType.Beam, "Laser"))), Near);

            pack[pack.Count - 1].Deactivate();
            Assert.AreEqual(Damage * ProjectGenerator.IceBlastFactor, Loss(first, () => Hits.Deal(first, Damage, blast)), Near, "one mate short, and the huddle is open");
        }

        [Test]
        public void AnotherKindBesideIt_IsNoMate_NorIsOneThatWalksOutOfReach()
        {
            EnemyDefinition shiverling = Creature(ProjectGenerator.ShiverlingId);
            var registry = new TargetRegistry();
            Enemy alone = Live(shiverling, registry, 0f);
            for (int i = 1; i <= 4; i++)
            {
                Live(Creature("Skitter"), registry, i * 0.2f);
                Live(shiverling, registry, shiverling.Huddle.Radius + i);
            }

            Assert.AreEqual(1f, ((IHuddled)alone).BlastShare);
        }

        [Test]
        public void TheReferenceFight_PlaysTheHuddle_ForABlastOnly()
        {
            CombatRules rules = RoleMatrix.Rules();
            var shell = new RoleFight.Shooter { Damage = 20f, Interval = 1f, Profile = rules.ProfileOf(DamageType.Explosive, "Cannon"), SplashRadius = 1f };
            var pulse = new RoleFight.Shooter { Damage = 20f, Interval = 1f, Profile = rules.ProfileOf(DamageType.Beam, "Laser") };
            var loose = new RoleFight.Body { Health = 100f, Layer = TargetLayers.Ground };
            RoleFight.Body pack = loose;
            pack.Huddle = Huddle;
            Assert.Greater(RoleFight.ClearSeconds(shell, pack, 8, 0.4f), RoleFight.ClearSeconds(shell, loose, 8, 0.4f));
            Assert.AreEqual(RoleFight.ClearSeconds(shell, loose, 3, 0.4f), RoleFight.ClearSeconds(shell, pack, 3, 0.4f), Near, "three have two mates each: no huddle");
            Assert.AreEqual(RoleFight.ClearSeconds(pulse, loose, 8, 0.4f), RoleFight.ClearSeconds(pulse, pack, 8, 0.4f), Near);
        }

        [Test]
        public void OnItsPack_TheChainGunsBeatTheCannon_PerCoin()
        {
            EnemyDefinition shiverling = Creature(ProjectGenerator.ShiverlingId);
            var fight = new RoleScenario { Enemy = shiverling.name, Count = 14, Spacing = 0.5f, Moving = true };
            for (int level = 0; level < 3; level++)
            {
                List<RoleMatrix.Source> guns = RoleMatrix.Towers(RoleMatrix.Rules(), level);
                float Rate(string id) => RoleMatrix.ClearRate(guns.Find(g => g.Id == id), fight, shiverling, 1f, RoleMatrix.Boost.None);
                Assert.Greater(Rate("Tesla"), Rate("Cannon") * 1.5f, $"level {level + 1}");
                Assert.Greater(Rate(ProjectGenerator.ArcLaserId), Rate("Cannon") * 1.5f, $"level {level + 1}");
            }
        }

        // ---- the ledger ----------------------------------------------------------------------------------------------

        [Test]
        public void ThePaperPack_IsShelteredAsFarAsItWalksTogether()
        {
            EnemyStats pack = Walker(3);
            Assert.AreEqual(1f, HuddleRule.BlastFactor(Walker(0), 14, 0.5f), "a kind that never huddles");
            Assert.AreEqual(1f, HuddleRule.BlastFactor(pack, 3, 0.5f), "three have two mates each");
            Assert.AreEqual(0.6f, HuddleRule.BlastFactor(pack, 14, 0.5f), Near, "close together: the whole share");
            Assert.Greater(HuddleRule.BlastFactor(pack, 14, 1.5f), 0.6f, "strung out: part of it");
            Assert.Less(HuddleRule.BlastFactor(pack, 14, 1.5f), 1f);
            Assert.AreEqual(pack.HuddleBlastShare, HuddleRule.BlastFactor(pack, 14, 0f), Near);
        }

        [Test]
        public void AHuddle_TakesTheStingOutOfABlastGun_AndOfNoOther()
        {
            var blast = new TowerStats { Id = "Shells", IsBlast = true };
            var beam = new TowerStats { Id = "Beam" };
            WaveLoad plain = Load(Walker(0));
            WaveLoad huddled = Load(Walker(3));
            Assert.AreEqual(1f, plain.StreamFamilyLift(blast), Near);
            Assert.AreEqual(1f, huddled.StreamFamilyLift(beam), Near);
            Assert.AreEqual(huddled.Groups[0].BlastFactor, huddled.StreamFamilyLift(blast), Near);
            Assert.Less(huddled.StreamFamilyLift(blast), 1f);
            Assert.AreEqual(plain.StreamHealth, huddled.StreamHealth, Near, "the wave itself weighs the same");
        }

        [Test]
        public void TheInputHash_MovesForAHuddle_AnIceBody_AndAGrantedArmorPiercing_AndForNothingElse()
        {
            string plain = InputHash.Of(Model(0, 0, false, string.Empty));
            Assert.AreEqual(plain, InputHash.Of(Model(0, 0, false, string.Empty)));
            Assert.AreNotEqual(plain, InputHash.Of(Model(3, 0, false, string.Empty)), "a creature that huddles is a new input");
            Assert.AreNotEqual(plain, InputHash.Of(Model(0, (int)CreatureFamily.Ice, false, string.Empty)), "and so is an ice body");
            Assert.AreEqual(plain, InputHash.Of(Model(0, 0, true, string.Empty)), "a perk no level grants moves no stored hash");
            Assert.AreNotEqual(plain, InputHash.Of(Model(0, 0, true, "Tips")), "granted, it does");
        }

        [Test]
        public void TheLedger_ReadsTheCreaturesAndTheGuns_FromTheirData()
        {
            EnemyStats shiverling = BalanceLedger.Stats(Creature(ProjectGenerator.ShiverlingId));
            Assert.AreEqual(ProjectGenerator.ShiverlingHuddle.Mates, shiverling.HuddleMates);
            Assert.AreEqual(ProjectGenerator.ShiverlingHuddle.Radius, shiverling.HuddleRadius, Near);
            Assert.AreEqual(ProjectGenerator.ShiverlingHuddle.BlastShare, shiverling.HuddleBlastShare, Near);
            Assert.AreEqual((int)CreatureFamily.Ice, shiverling.Family);
            Assert.IsFalse(BalanceLedger.Stats(Creature("Skitter")).Huddles);
            Assert.IsTrue(BalanceLedger.Stats(Gun("Cannon")).IsBlast);
            Assert.AreEqual(ProjectGenerator.IceBlastFactor, BalanceLedger.Stats(Gun("Cannon")).FamilyFactor((int)CreatureFamily.Ice), Near);
            foreach (string gun in new[] { "Tesla", "Laser", "Railgun", "AcidSprayer", ProjectGenerator.ShatterId, ProjectGenerator.ArcLaserId })
            {
                Assert.IsFalse(BalanceLedger.Stats(Gun(gun)).IsBlast, gun);
                Assert.AreEqual(1f, BalanceLedger.Stats(Gun(gun)).FamilyFactor((int)CreatureFamily.Ice), Near, gun);
            }
        }

        // ---- Armor Piercing --------------------------------------------------------------------------------------------

        [Test]
        public void ArmorPiercing_IsAPistolPerk_OnTheHero_ThatTouchesNothingElse()
        {
            var perk = AssetDatabase.LoadAssetAtPath<HeroPerkDefinition>(PerkPath);
            Assert.IsNotNull(perk, "run ProjectGenerator.ApplyRoundC3A2Data");
            Assert.AreEqual(HeroPerkSlot.Pistol, perk.Slot);
            Assert.AreEqual(ProjectGenerator.ArmorPiercingShare, perk.RangedArmourShare, Near);
            Assert.AreEqual(1, perk.RangedTargets);
            Assert.AreEqual(1f, perk.RangedIntervalMultiplier);
            Assert.AreEqual(1f, perk.ReloadMultiplier);
            Assert.AreEqual(1, perk.MeleeTargets);
            Assert.IsFalse(perk.DisplayName.StartsWith("data."), "its name is in the text table");
            Assert.IsFalse(perk.Description.StartsWith("data."));
            CollectionAssert.Contains(AssetDatabase.LoadAssetAtPath<HeroDefinition>(HeroPath).Perks, perk);

            Assert.AreEqual(0f, HeroPerkModifiers.None.RangedArmourShare);
            Assert.AreEqual(ProjectGenerator.ArmorPiercingShare, HeroPerkModifiers.From(new[] { perk }).RangedArmourShare, Near);
            float pistol = RoleMatrix.Rules().ProfileOf(DamageType.Bullet, string.Empty).Armour;
            Assert.AreEqual(3f, perk.RangedArmourShare / pistol, Near, "\"three times as hard\", as its text says");
        }

        [Test]
        public void AProfile_GainsArmourShare_ButNeverLosesIt()
        {
            CombatRules rules = RoleMatrix.Rules();
            DamageProfile bullet = rules.ProfileOf(DamageType.Bullet, string.Empty);
            DamageProfile tipped = bullet.WithArmourAtLeast(0.6f);
            Assert.AreEqual(0.6f, tipped.Armour, Near);
            Assert.AreEqual(bullet.Air, tipped.Air, Near);
            foreach (CreatureFamily family in System.Enum.GetValues(typeof(CreatureFamily)))
            {
                Assert.AreEqual(bullet.Against(family), tipped.Against(family), Near, family.ToString());
            }

            Assert.AreEqual(1f, rules.ProfileOf(DamageType.Explosive, "Cannon").WithArmourAtLeast(0.6f).Armour, Near, "a shell keeps its own");
            Assert.AreEqual(bullet.Armour, bullet.WithArmourAtLeast(0f).Armour, Near, "no perk, no change");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ThePistol_WorksOnPlateAtThePerksShare_OnlyOnceItIsOwned(bool owned)
        {
            var perk = AssetDatabase.LoadAssetAtPath<HeroPerkDefinition>(PerkPath);
            var targets = new TargetRegistry();
            var plated = new Plated();
            targets.Add(plated);
            Commander hero = Hero(targets, owned ? new[] { perk } : new HeroPerkDefinition[0]);
            Assert.IsTrue((bool)typeof(Commander).GetMethod("StrikeOnce", Private).Invoke(hero, null), "the pistol fires");
            Assert.AreEqual(Damage, plated.Taken, Near, "the hit itself is as big as it was");
            Assert.AreEqual(owned ? ProjectGenerator.ArmorPiercingShare : RoleMatrix.Rules().ProfileOf(DamageType.Bullet, string.Empty).Armour, plated.ArmourFactor, Near);
        }

        [Test]
        public void TheLedger_PricesItOnlyOnceOwned()
        {
            var hero = new HeroStats { GunArmourFactor = 0.2f };
            hero.Perks.Add(new HeroPerkStats { Id = "Tips", RangedArmourShare = 0.6f });
            Assert.AreEqual(0.2f, hero.GunArmourWith(new HashSet<string>()), Near);
            Assert.AreEqual(0.2f, hero.GunArmourWith(null), Near);
            Assert.AreEqual(0.6f, hero.GunArmourWith(new HashSet<string> { "Tips" }), Near);
        }

        // ---- the data and the art ---------------------------------------------------------------------------------------

        [Test]
        public void TheShiverling_IsASwarmAnimal_WithModelVoiceBlowAndTexts()
        {
            EnemyDefinition enemy = Creature(ProjectGenerator.ShiverlingId);
            CombatRules rules = RoleMatrix.Rules();
            EnemyTraits traits = RoleMatrix.TraitsOf(rules, enemy);
            Assert.AreNotEqual(0, (int)(traits & EnemyTraits.Swarm));
            Assert.AreNotEqual(0, (int)(traits & EnemyTraits.Fast));
            Assert.AreEqual(0, (int)(traits & EnemyTraits.Armoured));
            Assert.IsNotNull(enemy.Art);
            Assert.AreEqual(BlenderArtCatalog.EnemyArt[enemy.name], enemy.Art.name);
            foreach (ModelClipRole role in new[] { ModelClipRole.Move, ModelClipRole.Attack, ModelClipRole.Death, ModelClipRole.Hit })
            {
                Assert.GreaterOrEqual(enemy.Art.IndexOf(role), 0, "the model has its own " + role);
            }

            Assert.IsNotNull(enemy.Voice);
            Assert.IsTrue(ProjectGenerator.HasStrikeLook(enemy.name));
            Assert.AreSame(rules, enemy.Rules);
            Assert.AreEqual(Threat.Reward(BalanceLedger.Stats(enemy), BalanceRules.Default), enemy.Reward, "its kill money follows its threat");
            string text = Loc.Get(new SerializedObject(enemy).FindProperty("_description").stringValue);
            StringAssert.Contains("huddle", text);
            Assert.IsFalse(enemy.DisplayName.StartsWith("data."));
        }

        [Test]
        public void OnSnow_TheSiftjawWearsItsWinterCoat_AndNowhereElse()
        {
            EnemyDefinition siftjaw = Creature(ProjectGenerator.SiftjawId);
            var north = AssetDatabase.LoadAssetAtPath<EnvironmentSet>(NorthSetPath);
            ModelArtDefinition coat = north.CoatOf(siftjaw);
            Assert.IsNotNull(coat);
            Assert.AreNotSame(siftjaw.Art, coat);
            Assert.AreSame(siftjaw.Art.Model, coat.Model, "the same animal");
            Assert.AreNotSame(siftjaw.Art.Material.GetTexture("_BaseMap"), coat.Material.GetTexture("_BaseMap"), "in another coat");
            Assert.AreEqual(siftjaw.Art.Clips.Length, coat.Clips.Length);
            Assert.AreEqual(siftjaw.Art.Parts.Length, coat.Parts.Length);
            for (int i = 0; i < coat.Parts.Length; i++)
            {
                Texture own = siftjaw.Art.Parts[i].Material.GetTexture("_BaseMap");
                Texture worn = coat.Parts[i].Material.GetTexture("_BaseMap");
                Assert.IsNotNull(worn);
                Assert.AreNotSame(own, worn, $"part {i} wears the winter maps too");
            }

            Assert.IsNull(north.CoatOf(Creature("Skitter")), "a creature without a coat wears its own");
            foreach (string guid in AssetDatabase.FindAssets("t:EnvironmentSet"))
            {
                var set = AssetDatabase.LoadAssetAtPath<EnvironmentSet>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.AreEqual(set.Prefix == north.Prefix, set.CoatOf(siftjaw) != null, set.name);
            }
        }

        [Test]
        public void NorthernCrownsSet_HoldsTheLandmarksAndLayers_OfLevels1To5()
        {
            var north = AssetDatabase.LoadAssetAtPath<EnvironmentSet>(NorthSetPath);
            foreach (string key in new[] { "C3_01", "C3_02", "C3_03", "C3_04", "C3_05" })
            {
                LookSpec look = LevelSpecs.NorthLook(key, default);
                Assert.IsNotNull(north.Landmark(look.Landmark.Mesh), key + ": " + look.Landmark.Mesh);
                foreach (string layer in new[] { look.GroundLayer, look.AltLayer, look.RoadLayer })
                {
                    string path = $"Assets/_Project/Art/Models/Blender/Env/NorthernCrown/Tiling/North_{layer}/North_{layer}_Albedo.png";
                    Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Texture2D>(path), path);
                }

                foreach (string prop in look.Props)
                {
                    Assert.IsNotNull(north.Decor((PropKind)System.Enum.Parse(typeof(PropKind), prop)), key + " " + prop);
                }
            }
        }

        // ---- ruling 278: what a merged gun is worth --------------------------------------------------------------------

        // Per coin, against the best its two parents do with ordinary upgrades. Its own role pays about a quarter to a third
        // over the three levels; the steps rule (RoundC3F3Tests: a step beats a second gun) makes it less at level 1 and more at 3.
        // The fights are the role table's own sizes (CombatRules' reference fights), the pack of fourteen C3's.
        [Test]
        public void InItsOwnRole_AMergedGun_IsWorthMoreThanTheSameCoinsInItsParents()
        {
            float bosses = Mean(ProjectGenerator.ShatterId, "Railgun", "Cryo", ("Kilnstrider", 1, 1f), ("PackAlpha", 1, 1f));
            float groups = Mean(ProjectGenerator.ArcLaserId, "Laser", "Tesla", ("Skitter", 12, 1.5f), (ProjectGenerator.ShiverlingId, 14, 0.5f), ("Oozer", 5, 0.5f), ("Prowler", 6, 0.5f));
            Assert.That(bosses, Is.InRange(1.2f, 1.35f), "the Shatter on a boss");
            Assert.That(groups, Is.InRange(1.2f, 1.35f), "the Arc Laser on groups");
        }

        private static float Mean(string merged, string first, string second, params (string Creature, int Count, float Spacing)[] fights)
        {
            float sum = 0f;
            foreach ((string creature, int count, float spacing) in fights)
            {
                for (int level = 0; level < 3; level++)
                {
                    sum += Worth(merged, first, second, creature, count, spacing, level);
                }
            }

            return sum / (fights.Length * 3);
        }

        [TestCase(ProjectGenerator.ShatterId, "Railgun", "Cryo", "Skitter", 12)]
        [TestCase(ProjectGenerator.ShatterId, "Railgun", "Cryo", "Prowler", 6)]
        [TestCase(ProjectGenerator.ArcLaserId, "Laser", "Tesla", "Bulwark", 3)]
        [TestCase(ProjectGenerator.ArcLaserId, "Laser", "Tesla", "ShardCrawler", 1)]
        [TestCase(ProjectGenerator.ArcLaserId, "Laser", "Tesla", "PackAlpha", 1)]
        public void OutsideItsRole_ItStaysUnderItsParents(string merged, string first, string second, string creature, int count)
        {
            for (int level = 0; level < 3; level++)
            {
                Assert.Less(Worth(merged, first, second, creature, count, 2.5f, level), 1f, $"{merged} level {level + 1} on {creature}");
            }
        }

        private static float Worth(string merged, string first, string second, string creature, int count, float spacing, int level)
        {
            CombatRules rules = RoleMatrix.Rules();
            EnemyDefinition enemy = Creature(creature);
            var fight = new RoleScenario { Enemy = creature, Count = count, Spacing = spacing, Moving = true };
            RoleMatrix.Source At(string id, int at) => RoleMatrix.Towers(rules, at).Find(s => s.Id == id);
            float Rate(RoleMatrix.Source gun)
            {
                float sum = 0f;
                foreach (float health in new[] { 0.75f, 1f, 1.5f, 2.25f })
                {
                    sum += health / RoleMatrix.ClearSeconds(gun, fight, enemy, health, RoleMatrix.Boost.None);
                }

                return sum;
            }

            float best = 0f;
            for (int a = 0; a < 3; a++)
            {
                for (int b = 0; b < 3; b++)
                {
                    RoleMatrix.Source one = At(first, a);
                    RoleMatrix.Source two = At(second, b);
                    best = Mathf.Max(best, (Rate(one) + Rate(two)) / (one.Coins + two.Coins));
                }
            }

            RoleMatrix.Source own = At(merged, level);
            return Rate(own) / own.Coins / best;
        }

        // ---- helpers ---------------------------------------------------------------------------------------------------

        private Enemy Live(EnemyDefinition definition, TargetRegistry registry, float along)
        {
            var go = new GameObject(definition.name);
            _made.Add(go);
            var enemy = go.AddComponent<Enemy>();
            enemy.enabled = false;
            enemy.Initialize(definition, new[] { Vector3.forward * along, Vector3.forward * 200f }, 50f, 1f, 0f, registry, new StructureRegistry());
            return enemy;
        }

        private static float Loss(Enemy enemy, System.Action hit)
        {
            float before = enemy.Health.Current;
            hit();
            return before - enemy.Health.Current;
        }

        private static EnemyStats Walker(int mates, int family = 0) => new EnemyStats
        {
            Id = "Walker", Health = 100f, Speed = 1f, BlockadeDamage = 5f, AttackInterval = 1f, Family = family,
            HuddleMates = mates, HuddleRadius = mates > 0 ? 1f : 0f, HuddleBlastShare = mates > 0 ? 0.6f : 0f,
        };

        private static WaveLoad Load(EnemyStats enemy)
        {
            var level = new LevelInput();
            level.Shape.Lanes.Add(new LevelShape.Lane { PathIndex = 0, Length = 60f, TrunkShare = 1f });
            var wave = new WaveSpec();
            wave.Groups.Add(new GroupSpec { Enemy = enemy, Count = 14, Interval = 0.5f });
            return WaveLoad.Of(level, wave, new DifficultyStats(), BalanceRules.Default);
        }

        private static CampaignModel Model(int mates, int family, bool perkListed, string reward)
        {
            var model = new CampaignModel();
            model.Towers["Gun"] = new TowerStats { Id = "Gun", Levels = new[] { new TowerLevelStats(120, 4f, 3.4f, 0.5f) } };
            model.Enemies["Walker"] = Walker(mates, family);
            model.Levels.Add(new CampaignLevel { Key = "A", RewardHeroPerkId = reward });
            if (perkListed)
            {
                model.Hero.Perks.Add(new HeroPerkStats { Id = "Tips", RangedArmourShare = 0.6f });
            }

            return model;
        }

        private sealed class Plated : ITargetable, ISourcedTarget
        {
            public Vector3 Position => new Vector3(2f, 0f, 0f);
            public bool IsAlive => true;
            public TargetLayers Layer => TargetLayers.Ground;
            public float DistanceToGoal => 1f;
            public float Taken { get; private set; }
            public float ArmourFactor { get; private set; }

            public void TakeDamage(float amount) => Taken += amount;

            public void TakeDamageFrom(float amount, object source, bool splash, float armourFactor = 1f)
            {
                Taken += amount;
                ArmourFactor = armourFactor;
            }

            public void ApplySlow(float speedFactor, float seconds)
            {
            }
        }

        private sealed class Guarded : IGuardable
        {
            public Vector3 Position { get; set; }
            public IDamageGuard Guard { get; set; }
            public bool CanRestore => false;

            public void Restore(float fraction)
            {
            }
        }

        private Commander Hero(TargetRegistry targets, HeroPerkDefinition[] perks)
        {
            var definition = ScriptableObject.CreateInstance<HeroDefinition>();
            var blade = ScriptableObject.CreateInstance<HeroWeaponDefinition>();
            var gun = ScriptableObject.CreateInstance<HeroWeaponDefinition>();
            _made.AddRange(new Object[] { definition, blade, gun });
            var bladeProps = new SerializedObject(blade);
            bladeProps.FindProperty("_reach").floatValue = 0.5f;
            bladeProps.ApplyModifiedPropertiesWithoutUndo();
            var gunProps = new SerializedObject(gun);
            gunProps.FindProperty("_damage").floatValue = Damage;
            gunProps.FindProperty("_reach").floatValue = 6f;
            gunProps.FindProperty("_damageType").enumValueIndex = (int)DamageType.Bullet;
            gunProps.FindProperty("_rules").objectReferenceValue = RoleMatrix.Rules();
            gunProps.ApplyModifiedPropertiesWithoutUndo();
            var props = new SerializedObject(definition);
            props.FindProperty("_weapon").objectReferenceValue = blade;
            props.FindProperty("_rangedWeapon").objectReferenceValue = gun;
            props.ApplyModifiedPropertiesWithoutUndo();
            var go = new GameObject("ArmorPiercingHero");
            _made.Add(go);
            var hero = go.AddComponent<Commander>();
            hero.Initialize(definition, targets, new List<HeroPost> { new HeroPost(new Guarded(), Vector3.zero, Vector3.right) }, 0, PlayerModifiers.None, perks);
            return hero;
        }
    }
}
