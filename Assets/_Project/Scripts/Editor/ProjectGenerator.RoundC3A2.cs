using System.Collections.Generic;
using System.Text;
using Game.Combat;
using Game.Core;
using Game.Enemies;
using Game.Hero;
using Game.Levels;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Round C3-A2 in data, for a project the full generator is never run on: what Northern Crown's levels 1 to 5 need
    /// before they are imported. The ice family with the Shardback and the new Shiverling (which huddles), the winter coat
    /// the Siftjaw wears on this continent, Spencer's Armor Piercing perk, and the continent's landmarks, ground layers and
    /// decoration. Each part has one method the full generator's own step calls too. Safe to run again. No level lists any
    /// of it: that is the level batch's.
    /// </summary>
    public static partial class ProjectGenerator
    {
        public const string ShiverlingId = "Shiverling";
        public const string ShardbackId = "Shardback";

        // The Shiverling (first values): twice a Skitter's body in packs of fourteen, at the pace its walk was made for.
        public const float ShiverlingBody = 24f;
        public const float ShiverlingSpeed = 1.6f;
        public static readonly HuddleSpec ShiverlingHuddle = new HuddleSpec { Radius = 1f, Mates = 3, BlastShare = 0.6f };

        // The model is built at 1.4 (BlenderArtEntry.SpeciesScale): 0.63 of a cell over all, as rC3ART rendered it.
        private const float ShiverlingScale = 0.45f;
        private const float ShiverlingVoicePitch = 1.3f;

        /// <summary>Armor Piercing's asset name: the id the reward of Northern Crown's level 5 names (plan C3).</summary>
        public const string ArmorPiercingId = "Perk_ArmorPiercing";

        /// <summary>STORY.md, continent 3's pistol upgrade: "extra damage against armour". The pistol works on plate at this share instead of the light fire's 0.2 (first value).</summary>
        public const float ArmorPiercingShare = 0.6f;

        private const string ArmorPiercingName = "Armor Piercing";
        private const string ArmorPiercingText = "Spencer's pistol rounds bite into armour three times as hard.";

        private const string WinterSiftjawArt = "Siftjaw_Winter";

        private static readonly Color RimeHide = new Color(0.66f, 0.76f, 0.86f);
        private static readonly Color RimeBlood = new Color(0.6f, 0.9f, 1f);

        // Every kind whose mesh changed; the rime boulder, the frozen crystal and the frost fern keep theirs.
        private static readonly PropKind[] NorthNewDecor =
        {
            PropKind.Boulder, PropKind.GlowTree, PropKind.Column, PropKind.Spike, PropKind.Spire, PropKind.IceShard, PropKind.DeadTree,
            PropKind.Tendril, PropKind.Mushroom, PropKind.Reed, PropKind.Scree, PropKind.Snowdrift,
        };

        private static EnemyDefinition CreateShiverling() => CreateEnemy(new Creature
        {
            Id = ShiverlingId,
            Description = "Three-legged swarm animal of the ice, with a split fin where a head should be. It comes in packs that huddle: a blast only reaches the outside. Chains and beams go through them. Bites gates and Spencer.",
            Layer = TargetLayers.Ground, Health = ShiverlingBody, Speed = ShiverlingSpeed, BaseDamage = 1, Element = Element.Ice,
            Attack = AttackStyle.Bite, BlockadeDamage = 4f, AttackRange = 1.2f, AttackInterval = 1f,
            Color = RimeHide, Eyes = new Color(0.8f, 0.6f, 1f), Accent = new Color(0.7f, 0.9f, 1f), Blood = RimeBlood,
            Scale = ShiverlingScale, Shape = EnemyShape.Skitter, Death = DeathStyle.Shatter,
            Huddle = ShiverlingHuddle,
        });

        // The perk asset with its number, for the full generator's hero perks step and for this round's step.
        private static void AddArmorPiercing(IDictionary<string, HeroPerkDefinition> perks)
        {
            var perk = LoadOrCreate<HeroPerkDefinition>($"{PerkFolder}/{ArmorPiercingId}.asset");
            var so = new SerializedObject(perk);
            so.FindProperty("_displayName").stringValue = LocalisationTables.KeyOrText(perk, "_displayName", ArmorPiercingName);
            so.FindProperty("_slot").enumValueIndex = (int)HeroPerkSlot.Pistol;
            so.FindProperty("_description").stringValue = LocalisationTables.KeyOrText(perk, "_description", ArmorPiercingText);
            so.FindProperty("_rangedArmourShare").floatValue = ArmorPiercingShare;
            if (so.ApplyModifiedPropertiesWithoutUndo())
            {
                EditorUtility.SetDirty(perk);
            }

            perks[ArmorPiercingId] = perk;
        }

        [MenuItem("Tools/Generate/C3-A2 Northern Crown art")]
        public static void ApplyRoundC3A2ArtMenu() => Debug.Log(ApplyRoundC3A2Art());

        /// <summary>The imported art: the Shiverling, the winter Siftjaw, the continent's landmarks, layers and decoration. Run it before <see cref="ApplyRoundC3A2Data"/>.</summary>
        public static string ApplyRoundC3A2Art()
        {
            var report = new StringBuilder();
            report.Append($"creatures that wear the rebuilt art {BlenderArtBuilder.RebuildOnly(ShiverlingId, WinterSiftjawArt)}\n");
            report.Append($"decor kinds rebuilt {BlenderEnvironmentBuilder.RebuildDecor(NorthKey, NorthNewDecor)}\n");
            report.Append($"landmarks in the set {BlenderEnvironmentBuilder.RebuildLandmarks(NorthKey)}\n");
            report.Append($"creature coats on the set and its variants: {WriteCreatureCoats(NorthKey, (SiftjawId, WinterSiftjawArt))}\n");
            AssetDatabase.SaveAssets();
            return report.ToString();
        }

        /// <summary>The rules, the two creatures with voice and Codex entry, the perk and the keys of their texts; nothing else is touched.</summary>
        public static string ApplyRoundC3A2Data()
        {
            var hero = AssetDatabase.LoadAssetAtPath<HeroDefinition>(HeroPath);
            if (hero == null)
            {
                return $"{HeroPath} is missing: nothing written";
            }

            var report = new StringBuilder();
            CombatRules rules = CreateCombatRules();
            report.Append($"rules: {rules.Families.Length} family rows\n");

            EnemyDefinition shiverling = CreateShiverling();
            WearArt(shiverling);
            report.Append($"voices listed: {ListVoices(new List<CreatureVoice> { CreateVoice(VoiceOf(ShiverlingId)) })}\n");
            AddToCodex(new List<EnemyDefinition> { shiverling });
            ApplyCreatureFamilies();
            var shardback = AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{DataRoot}/Enemies/{ShardbackId}.asset");
            foreach (EnemyDefinition enemy in new[] { shiverling, shardback })
            {
                report.Append(System.FormattableString.Invariant(
                    $"{enemy.name}: body {enemy.MaxHealth:0}, armour {enemy.Armor:0}, speed {enemy.Speed:0.##}, reward {enemy.Reward}, family {enemy.Family}, traits {RoleMatrix.TraitsOf(rules, enemy)}, huddle {enemy.Huddle.Mates} within {enemy.Huddle.Radius:0.##} at {enemy.Huddle.BlastShare:0.##}, art {(enemy.Art != null ? enemy.Art.name : "NONE")}\n"));
            }

            var perks = new Dictionary<string, HeroPerkDefinition>();
            AddArmorPiercing(perks);
            bool listed = ListPerkOnHero(hero, perks[ArmorPiercingId]);
            report.Append(System.FormattableString.Invariant($"{ArmorPiercingId}: {ArmorPiercingShare:0.##} on armour; {(listed ? "listed on the hero now" : "already on the hero")}\n"));

            AssetDatabase.SaveAssets();
            foreach (string missing in LocalisationTables.KeyKnownTexts(out int _))
            {
                report.Append("NO TABLE LINE ").Append(missing).Append('\n');
            }

            AssetDatabase.SaveAssets();
            return report.ToString();
        }

        // The coats creatures wear on the continent, on its set and on every level variant copied from it.
        private static int WriteCreatureCoats(string continentKey, params (string Enemy, string Art)[] coats)
        {
            BlenderEnvironmentCatalog.ContinentRow row = System.Array.Find(BlenderEnvironmentCatalog.Continents, r => r.Key == continentKey);
            int written = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:EnvironmentSet"))
            {
                var set = AssetDatabase.LoadAssetAtPath<EnvironmentSet>(AssetDatabase.GUIDToAssetPath(guid));
                if (set.name != row.SetName && !set.name.StartsWith($"Environment_{continentKey}_", System.StringComparison.Ordinal))
                {
                    continue;
                }

                var so = new SerializedObject(set);
                SerializedProperty list = so.FindProperty("_creatureCoats");
                list.arraySize = coats.Length;
                for (int i = 0; i < coats.Length; i++)
                {
                    SerializedProperty element = list.GetArrayElementAtIndex(i);
                    element.FindPropertyRelative("_enemy").objectReferenceValue = AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{DataRoot}/Enemies/{coats[i].Enemy}.asset");
                    element.FindPropertyRelative("_art").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ModelArtDefinition>($"{BlenderArtBuilder.ArtDataFolder}/{coats[i].Art}.asset");
                }

                if (so.ApplyModifiedPropertiesWithoutUndo())
                {
                    EditorUtility.SetDirty(set);
                }

                written++;
            }

            return written;
        }
    }
}
