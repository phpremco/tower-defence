using System.Collections.Generic;
using System.Text;
using Game.Balance;
using Game.Combat;
using Game.Core;
using Game.Enemies;
using Game.Hero;
using Game.Levels;
using Game.Towers;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Round C3-B1 in data, for a project the full generator is never run on: what Northern Crown's levels 6 to 10 need
    /// before they are imported. The Hoarweaver that mends the creatures beside it, the level bosses Hoar Matron and
    /// Floebreaker, the merged gun Corrosive Blast, Spencer's Arc Blade and the landmarks and ground layers. Each part has
    /// one method the full generator's own step calls too. Safe to run again. No level lists any of it: that is the level
    /// batch's.
    /// </summary>
    public static partial class ProjectGenerator
    {
        public const string HoarweaverId = "Hoarweaver";
        public const string HoarMatronId = "HoarMatron";
        public const string FloebreakerId = "Floebreaker";
        public const string CorrosiveBlastId = "CorrosiveBlast";

        /// <summary>Arc Blade's asset name: the id the reward of Northern Crown's level 10 names (plan C3).</summary>
        public const string ArcBladeId = "Perk_ArcBlade";

        // The weaver (first values): a Siftjaw's body at a walk, so it can be shot out of its pack. Its threads give each
        // body back at most six tenths of itself in its whole life: a pack under weavers is never more than that much
        // tougher, and a gun that takes a body faster than a twentieth a second does not notice the thread at all.
        public const float HoarweaverBody = 140f;
        public const float HoarweaverSpeed = 1.1f;
        public static readonly MendSpec HoarweaverMend = new MendSpec
        {
            Radius = 2f, Threads = 5, SharePerSecond = 0.05f, LifeShare = 0.6f, SelfSharePerThread = 0.01f, SelfLifeShare = 0.25f,
        };

        // The matron (first values): a wider loom over the swarm she calls. She mends herself far slower than a weaver: a
        // boss that outheals its attackers is no fight.
        public const float HoarMatronBody = 1700f;
        public const float HoarMatronSpeed = 0.55f;
        public static readonly MendSpec HoarMatronMend = new MendSpec
        {
            Radius = 3.5f, Threads = 7, SharePerSecond = 0.06f, LifeShare = 0.6f, SelfSharePerThread = 0.003f, SelfLifeShare = 0.2f,
        };

        // The breaker (first values): the Shardback at size, most of it plate, and the hardest blow on a gate of any level boss.
        public const float FloebreakerBody = 1500f;
        public const float FloebreakerArmour = 900f;
        public const float FloebreakerSpeed = 0.5f;
        private const float FloebreakerGateBlow = 95f;

        // The model is built at 1.4 (BlenderArtEntry.SpeciesScale): one cell over all, above the Prowlers it walks between.
        private const float HoarweaverScale = 0.72f;
        private const float HoarweaverVoicePitch = 1.15f;
        private const float HoarMatronVoicePitch = 1.05f;
        private const float FloebreakerVoicePitch = 0.85f;

        // The spring green of everything that mends: the weaver's spindle, its threads, the matron's loom.
        private static readonly Color MendGreen = new Color(0.42f, 1f, 0.5f);
        private static readonly Color HoarHide = new Color(0.42f, 0.5f, 0.58f);
        private static readonly Color FloeHide = new Color(0.4f, 0.55f, 0.7f);

        // The Corrosive Blast (ruling 278): the Cannon's shell with the sprayer's film on every body it wets. The blow is
        // reagent (acid), so the plate that a Cannon strips still turns half of it: plate stays the Cannon's and the
        // Railgun's. A wide blast on many bodies, slow to load, and a low film ceiling: made for packs, not for one big body.
        // Both steps are the shell's, each just past the upgrade rule (UpgradeMargin); the film is the same at every level.
        public const float CorrosiveSplash = 2f;
        private static readonly int[] CorrosiveTargets = { 7, 8, 9 };
        private const float CorrosiveDamage = 67f;
        private const float CorrosiveInterval = 2.4f;
        private const float CorrosiveReach = 4f;
        private const float CorrosiveShellSpeed = 5f;
        private const float CorrosiveHealth = 210f;
        private const float CorrosiveFilmSeconds = 6f;
        private const float CorrosiveFilmShare = 0.1f;
        private const int CorrosiveLoaderPrice = 145;
        private const int CorrosiveBurstPrice = 225;
        private const float CorrosiveLoaderDps = 44.8f;
        private const float CorrosiveBurstDps = 74.1f;

        /// <summary>STORY.md, continent 3's blade upgrade: the slash jumps to two more enemies (first values).</summary>
        public const int ArcBladeTargets = 2;
        public const float ArcBladeRadius = 2.5f;
        public const float ArcBladeShare = 0.5f;
        private const string ArcBladeName = "Arc Blade";
        private const string ArcBladeText = "Spencer's slash throws an arc that jumps to two more enemies.";

        private static void CreateWeaversAndBreaker(Bestiary b)
        {
            b.Hoarweaver = CreateHoarweaver();
            b.HoarMatron = CreateHoarMatron();
            b.Floebreaker = CreateFloebreaker();
            b.Glazeback = CreateGlazeback();
        }

        private static EnemyDefinition CreateHoarweaver() => CreateEnemy(new Creature
        {
            Id = HoarweaverId,
            Description = "Low three-legged weaver with a glowing spindle of bone and ice on its back. Creatures close to it regrow while it lives, and it regrows from them. Slow single hits are undone. Shoot it first, or spread acid over the whole group.",
            Layer = TargetLayers.Ground, Health = HoarweaverBody, Speed = HoarweaverSpeed, BaseDamage = 2, Element = Element.Ice,
            Attack = AttackStyle.Bite, BlockadeDamage = 7f, AttackRange = 1.6f, AttackInterval = 1.2f,
            Color = HoarHide, Eyes = MendGreen, Accent = MendGreen, Blood = RimeBlood,
            Scale = HoarweaverScale, Shape = EnemyShape.Prowler, Death = DeathStyle.Shatter,
            Mend = HoarweaverMend,
        });

        private static EnemyDefinition CreateHoarMatron()
        {
            BossAbilityDefinition needles = CreateAbility("LoomNeedles", BossAbilityKind.Volley, 9f, 5f, 12f, 1f, 1f, 6f, null, 1, MendGreen, targets: 3);
            return CreateEnemy(new Creature
            {
                Id = HoarMatronId, BodyHalfWidth = 1.3f,
                Description = "Elder Hoarweaver with three spindles and a loom of ribs. It mends everything around it and never walks alone. Break its group, then put every gun on it.",
                Layer = TargetLayers.Ground, Health = HoarMatronBody, Speed = HoarMatronSpeed, BaseDamage = 12, Boss = true, Element = Element.Ice,
                Attack = AttackStyle.Shockwave, AttackDamage = 12f, BlockadeDamage = 60f, AttackRange = 2.2f, AttackInterval = 1.4f,
                Color = HoarHide, Eyes = MendGreen, Accent = MendGreen, Blood = RimeBlood,
                Scale = LevelBossScale, Shape = EnemyShape.PackAlpha, Death = DeathStyle.Shatter, Abilities = new[] { needles },
                Mend = HoarMatronMend,
            });
        }

        private static EnemyDefinition CreateFloebreaker()
        {
            BossAbilityDefinition ram = CreateAbility("FloeRam", BossAbilityKind.Pulse, 9f, 5f, 32f, 2.8f, 1f, 1f, null, 1, new Color(0.6f, 0.85f, 1f));
            return CreateEnemy(new Creature
            {
                Id = FloebreakerId, BodyHalfWidth = 1.3f,
                Description = "Elder Shardback that has pushed through lake ice for a lifetime. Its brow is a plough, its back a ridge of ice. Light rounds do nothing: use the Railgun, or let acid eat the armour first. Keep it away from your gates.",
                Layer = TargetLayers.Ground, Health = FloebreakerBody, Armor = FloebreakerArmour, Speed = FloebreakerSpeed, BaseDamage = 14, Boss = true, Element = Element.Ice,
                Attack = AttackStyle.Shockwave, AttackDamage = 14f, BlockadeDamage = FloebreakerGateBlow, AttackRange = 2.2f, AttackInterval = 1.5f,
                Color = FloeHide, Eyes = new Color(0.85f, 1f, 1f), Accent = new Color(0.6f, 0.85f, 1f), Blood = RimeBlood,
                Scale = LevelBossScale, Shape = EnemyShape.Shardback, Death = DeathStyle.Shatter, Abilities = new[] { ram },
            });
        }

        private static void WriteMend(SerializedProperty mend, MendSpec spec)
        {
            mend.FindPropertyRelative("Radius").floatValue = spec.Radius;
            mend.FindPropertyRelative("Threads").intValue = spec.Threads;
            mend.FindPropertyRelative("SharePerSecond").floatValue = spec.SharePerSecond;
            mend.FindPropertyRelative("LifeShare").floatValue = spec.LifeShare;
            mend.FindPropertyRelative("SelfSharePerThread").floatValue = spec.SelfSharePerThread;
            mend.FindPropertyRelative("SelfLifeShare").floatValue = spec.SelfLifeShare;
        }

        // Built by its recipe, so level 1 costs nothing here; its steps cost what the same steps of its parents cost together.
        private static TowerDefinition CreateCorrosiveBlast()
        {
            TowerLevel build = Lvl(0, CorrosiveDamage, CorrosiveReach, CorrosiveInterval);
            build.ConditionShare = CorrosiveFilmShare;
            build.ConditionSeconds = CorrosiveFilmSeconds;
            build.ConditionCap = FilmCap;
            TowerLevel[] levels = Blast(
                Levels(build, Faster("Twin loader", CorrosiveLoaderDps, CorrosiveLoaderPrice), Harder("Bigger burst", CorrosiveBurstDps, CorrosiveBurstPrice)),
                CorrosiveTargets);

            TowerDefinition tower = CreateTower(CorrosiveBlastId, "Corrosive Blast", TargetLayers.Ground, CorrosiveShellSpeed, CorrosiveSplash, ReagentYellow, levels, CorrosiveHealth,
                homing: false, splashTargets: CorrosiveTargets[0],
                roleLine: "Cannon and Acid Sprayer in one: a shell that bursts over a group and leaves a film on every body in it. Films never stack, and nothing under one heals. Half on armour; cannot aim up.",
                roles: new[] { TowerRole.Splash, TowerRole.Corrosion });
            SetShape(tower, "_shape", (int)TowerShape.Cannon);
            SetShape(tower, "_projectileStyle", (int)ProjectileStyle.AcidShell);
            var so = new SerializedObject(tower);
            so.FindProperty("_filmUpgradeShare").floatValue = BalanceSheet.Rules.FilmUpgradeShare;
            so.ApplyModifiedPropertiesWithoutUndo();
            return tower;
        }

        // The shell's splash, its weapon recipe and its row in the library, from the same specs the full Vfx step reads; no
        // other recipe is written.
        private static void WriteAcidShellVfx()
        {
            var sheets = new Dictionary<string, VfxSheet>();
            WriteImpact(LoadOrCreate<ImpactVfxDefinition>(VfxPath(AcidShellVfx)), System.Array.Find(VfxSpecs, s => s.Name == AcidShellVfx), sheets);
            int index = System.Array.FindIndex(WeaponSpecs, s => s.Name == AcidShellVfx);
            WriteWeapon(LoadOrCreate<WeaponVfxDefinition>(WeaponPath(AcidShellVfx)), WeaponSpecs[index], sheets);
            var library = AssetDatabase.LoadAssetAtPath<VfxLibrary>(VfxLibraryPath);
            var so = new SerializedObject(library);
            SerializedProperty styles = so.FindProperty("_styles");
            styles.arraySize = WeaponSpecs.Length;
            WriteStyle(styles.GetArrayElementAtIndex(index), WeaponSpecs[index]);
            if (so.ApplyModifiedPropertiesWithoutUndo())
            {
                EditorUtility.SetDirty(library);
            }
        }

        // The perk asset with its numbers, for the full generator's hero perks step and for this round's step.
        private static void AddArcBlade(IDictionary<string, HeroPerkDefinition> perks)
        {
            var perk = LoadOrCreate<HeroPerkDefinition>($"{PerkFolder}/{ArcBladeId}.asset");
            var so = new SerializedObject(perk);
            so.FindProperty("_displayName").stringValue = LocalisationTables.KeyOrText(perk, "_displayName", ArcBladeName);
            so.FindProperty("_slot").enumValueIndex = (int)HeroPerkSlot.Blade;
            so.FindProperty("_description").stringValue = LocalisationTables.KeyOrText(perk, "_description", ArcBladeText);
            so.FindProperty("_arcTargets").intValue = ArcBladeTargets;
            so.FindProperty("_arcRadius").floatValue = ArcBladeRadius;
            so.FindProperty("_arcShare").floatValue = ArcBladeShare;
            if (so.ApplyModifiedPropertiesWithoutUndo())
            {
                EditorUtility.SetDirty(perk);
            }

            perks[ArcBladeId] = perk;
        }

        [MenuItem("Tools/Generate/C3-B1 Northern Crown art, levels 6 to 10")]
        public static void ApplyRoundC3B1ArtMenu() => Debug.Log(ApplyRoundC3B1Art());

        /// <summary>The imported art: the three creatures and the continent's landmarks, spans, veins and layers. Run it before <see cref="ApplyRoundC3B1Data"/>.</summary>
        public static string ApplyRoundC3B1Art()
        {
            var report = new StringBuilder();
            report.Append($"creatures that wear the rebuilt art {BlenderArtBuilder.RebuildOnly(HoarweaverId, HoarMatronId, FloebreakerId)}\n");
            report.Append($"landmarks in the set {BlenderEnvironmentBuilder.RebuildLandmarks(NorthKey)}\n");
            AssetDatabase.SaveAssets();
            return report.ToString();
        }

        /// <summary>The three creatures with rules, voice, escorts and Codex entry, the gun with recipe and model, the perk, and the keys of their texts; nothing else is touched.</summary>
        public static string ApplyRoundC3B1Data()
        {
            var hero = AssetDatabase.LoadAssetAtPath<HeroDefinition>(HeroPath);
            if (hero == null)
            {
                return $"{HeroPath} is missing: nothing written";
            }

            var report = new StringBuilder();
            CombatRules rules = CreateCombatRules();
            report.Append($"rules: {rules.Families.Length} family rows\n");

            EnemyDefinition[] made = { CreateHoarweaver(), CreateHoarMatron(), CreateFloebreaker() };
            ApplyEscortAbilities(HoarMatronId);
            ApplyEscortAbilities(FloebreakerId);
            var voices = new List<CreatureVoice>();
            foreach (EnemyDefinition enemy in made)
            {
                WearArt(enemy);
                voices.Add(CreateVoice(VoiceOf(enemy.name)));
            }

            report.Append($"voices listed: {ListVoices(voices)}\n");
            AddToCodex(new List<EnemyDefinition>(made));
            ApplyCreatureFamilies();
            foreach (EnemyDefinition enemy in made)
            {
                report.Append(System.FormattableString.Invariant(
                    $"{enemy.name}: body {enemy.MaxHealth:0}, armour {enemy.Armor:0}, speed {enemy.Speed:0.##}, reward {enemy.Reward}, family {enemy.Family}, traits {RoleMatrix.TraitsOf(rules, enemy)}, mends {enemy.Mend.Threads} within {enemy.Mend.Radius:0.#} at {enemy.Mend.SharePerSecond:0.###}/s up to {enemy.Mend.LifeShare:0.##}, art {(enemy.Art != null ? enemy.Art.name : "NONE")}\n"));
            }

            WriteAcidShellVfx();
            TowerDefinition gun = CreateCorrosiveBlast();
            EditorUtility.SetDirty(gun);
            report.Append(System.FormattableString.Invariant(
                $"{gun.name}: L1 {gun.GetLevel(0).Damage:0.#} per {gun.GetLevel(0).FireInterval:0.##} s on {gun.SplashTargetsAt(0)}, film {gun.GetLevel(0).ConditionShare:0.###}/s, problems '{gun.EffectProblem()}{gun.ConditionProblem()}{gun.SplashTargetsProblem()}{gun.StepProblem()}'\n"));
            AssetDatabase.SaveAssets();
            report.Append($"recipes in the Codex {ListNorthRecipes()}, models on {BlenderTowerBuilder.RebuildOnly(CorrosiveBlastId)} guns\n");

            var perks = new Dictionary<string, HeroPerkDefinition>();
            AddArcBlade(perks);
            report.Append($"{ArcBladeId}: {(ListPerkOnHero(hero, perks[ArcBladeId]) ? "listed on the hero now" : "already on the hero")}\n");

            AssetDatabase.SaveAssets();
            foreach (string missing in LocalisationTables.KeyKnownTexts(out int _))
            {
                report.Append("NO TABLE LINE ").Append(missing).Append('\n');
            }

            AssetDatabase.SaveAssets();
            return report.ToString();
        }
    }
}
