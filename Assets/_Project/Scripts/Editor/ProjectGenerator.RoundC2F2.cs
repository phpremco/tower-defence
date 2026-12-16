using System.Collections.Generic;
using System.Text;
using Game.Balance;
using Game.Core;
using Game.Enemies;
using Game.Levels;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Round C2-F2 in data, for a project the full generator is never run on: the two creatures Ashen Reach adds and
    /// the level bosses that wear their models. The Slagstrider is the fire walker (a fire body: the Lava Ball lands at
    /// half, the cold guns slow it harder; it wades lava and leaves a short burning trail), the Siftjaw the digger with
    /// the hidden window. With them the rule rows (family and chill), their voices, escorts, scans, Codex entries and
    /// texts. Each has one method the full generator's own step calls too, so both write the same. Safe to run again.
    /// No level lists any of them yet: the teasers and troops are batch L2's.
    /// </summary>
    public static partial class ProjectGenerator
    {
        public const string SlagstriderId = "Slagstrider";
        public const string SiftjawId = "Siftjaw";
        public const string KilnstriderId = "Kilnstrider";
        public const string SandreaverId = "Sandreaver";
        public const string SlagstriderScanId = "Dlg_Scan_Slagstrider";
        public const string SiftjawScanId = "Dlg_Scan_Siftjaw";

        // The Slagstrider (first values): a soft body that runs. Fast by the rules (1.3 and over), so an unguided shell
        // lands where it was; no plate, so light fire held on it is the answer, and cold is what stops the run.
        public const float SlagstriderBody = 170f;
        public const float SlagstriderSpeed = 1.35f;
        public const float SlagstriderTrailSeconds = 1.6f;
        public const float SlagstriderTrailWidth = 0.35f;

        // The Siftjaw (first values): an ordinary body that is out of every aim for three seconds in nine. Blasts reach
        // it under the sand at half; it comes up at every gate. A pack dives spread over 0.6 of its first open stretch.
        public const float SiftjawBody = 140f;
        public const float SiftjawSpeed = 1f;
        public static readonly HiddenWindowSpec SiftjawWindow = new HiddenWindowSpec { OpenSeconds = 5f, WarnSeconds = 0.9f, HiddenSeconds = 3f, BlastShare = 0.5f, Stagger = 0.6f };

        // The level bosses: the same two creatures at size. The Kilnstrider's trail is as wide as most of the
        // Matriarch's; the Sandreaver stays up longer between two dives, a boss that is seldom seen is no fight.
        public const float KilnstriderBody = 1300f;
        public const float KilnstriderTrailSeconds = 2.5f;
        public const float KilnstriderTrailWidth = 0.8f;
        public const float SandreaverBody = 1500f;
        /// <summary>C2-L2: what one heave of the Sandreaver does to a gun in its reach (first value, under the Kilnstrider's 14).</summary>
        public const float SandreaverHeave = 12f;
        public static readonly HiddenWindowSpec SandreaverWindow = new HiddenWindowSpec { OpenSeconds = 8f, WarnSeconds = 1.4f, HiddenSeconds = 3f, BlastShare = 0.5f, Stagger = 0f };

        // The models are built at 1.4 (BlenderArtCatalog); the exports' README proposes these for a troop.
        private const float SlagstriderScale = 0.8f;
        private const float SiftjawScale = 0.75f;
        private const float LevelBossScale = 1.5f;

        private const float SlagstriderVoicePitch = 0.9f;
        private const float SiftjawVoicePitch = 0.8f;

        private const string SlagstriderTip = "Slagstriders walk through lava and shrug off the Lava Ball. They run fast on a soft body: a Laser Turret keeps up with them.";
        private const string SiftjawTip = "A Siftjaw under the ground cannot be aimed at. Blasts still reach it at half strength, and it has to come up at a gate.";

        private static readonly Color SlagDark = new Color(0.28f, 0.2f, 0.18f);
        private static readonly Color SlagGlow = new Color(1f, 0.45f, 0.1f);
        private static readonly Color MoltenBlood = new Color(1f, 0.5f, 0.15f);
        private static readonly Color DuneHide = new Color(0.78f, 0.64f, 0.42f);

        private static void CreateFireAndSandCreatures(Bestiary b)
        {
            b.Slagstrider = CreateSlagstrider();
            b.Siftjaw = CreateSiftjaw();
            b.Kilnstrider = CreateKilnstrider();
            b.Sandreaver = CreateSandreaver();
        }

        private static EnemyDefinition CreateSlagstrider() => CreateEnemy(new Creature
        {
            Id = SlagstriderId,
            Description = "Fire walker on long slag legs. It wades through lava and comes out running, a burning trail behind it. The Lava Ball barely warms it; cold bites it hard.",
            Layer = TargetLayers.Ground, Health = SlagstriderBody, Speed = SlagstriderSpeed, BaseDamage = 2, Element = Element.Fire,
            Attack = AttackStyle.Slam, BlockadeDamage = 9f, AttackRange = 2.2f, AttackInterval = 1.2f,
            Color = SlagDark, Eyes = new Color(1f, 0.75f, 0.3f), Accent = SlagGlow, Blood = MoltenBlood,
            Scale = SlagstriderScale, Shape = EnemyShape.Prowler, Death = DeathStyle.Shatter,
            BurnTrailSeconds = SlagstriderTrailSeconds, BurnTrailWidth = SlagstriderTrailWidth, WadesLava = true,
        });

        private static EnemyDefinition CreateSiftjaw() => CreateEnemy(new Creature
        {
            Id = SiftjawId,
            Description = "Digger with a shovel jaw. It dives under the ground and no gun can aim at it there: watch the wake. Blasts still reach it at half, and it must come up at a gate.",
            Layer = TargetLayers.Ground, Health = SiftjawBody, Speed = SiftjawSpeed, BaseDamage = 2,
            Attack = AttackStyle.Bite, BlockadeDamage = 9f, AttackRange = 2.2f, AttackInterval = 1.1f,
            Color = DuneHide, Eyes = new Color(1f, 0.8f, 0.35f), Accent = new Color(1f, 0.7f, 0.3f), Blood = RollerOchre,
            Scale = SiftjawScale, Shape = EnemyShape.Roller, Death = DeathStyle.Shatter,
            Hidden = SiftjawWindow,
        });

        private static EnemyDefinition CreateKilnstrider()
        {
            BossAbilityDefinition burst = CreateAbility("KilnBurst", BossAbilityKind.Pulse, 8f, 5f, 28f, 2.6f, 1f, 1f, null, 1, SlagGlow);
            return CreateEnemy(new Creature
            {
                Id = KilnstriderId, BodyHalfWidth = 1.3f,
                Description = "The great fire walker: every stride leaves the road burning, and a burst of kiln heat cracks the guns around it. The Lava Ball barely warms it; cold bites it hard.",
                Layer = TargetLayers.Ground, Health = KilnstriderBody, Speed = 0.95f, BaseDamage = 10, Boss = true, Element = Element.Fire,
                // C2-L2: a level's boss hurts a gun at the boss reach (Round88bThreatTests), as the Roller King since round B:
                // its blow is a shock through the ground (AttackStyle.Shockwave), not a slam at arm's length.
                Attack = AttackStyle.Shockwave, AttackDamage = 14f, BlockadeDamage = 55f, AttackRange = 2.2f, AttackInterval = 1.3f,
                Color = SlagDark, Eyes = new Color(1f, 0.75f, 0.3f), Accent = SlagGlow, Blood = MoltenBlood,
                Scale = LevelBossScale, Shape = EnemyShape.PackAlpha, Death = DeathStyle.Shatter, Abilities = new[] { burst },
                BurnTrailSeconds = KilnstriderTrailSeconds, BurnTrailWidth = KilnstriderTrailWidth, WadesLava = true,
            });
        }

        private static EnemyDefinition CreateSandreaver()
        {
            BossAbilityDefinition quake = CreateAbility("DuneQuake", BossAbilityKind.Pulse, 9f, 5f, 26f, 2.8f, 1f, 1f, null, 1, Sand);
            return CreateEnemy(new Creature
            {
                Id = SandreaverId, BodyHalfWidth = 1.3f,
                Description = "The great digger: it goes under mid-road and the guns fall silent, and where it surfaces the ground heaves. Blasts reach it under the ground at half.",
                Layer = TargetLayers.Ground, Health = SandreaverBody, Speed = 0.7f, BaseDamage = 12, Boss = true,
                // C2-L2: as the Kilnstrider: the ground it heaves reaches the guns beside the road.
                Attack = AttackStyle.Shockwave, AttackDamage = SandreaverHeave, BlockadeDamage = 70f, AttackRange = 2.2f, AttackInterval = 1.2f,
                Color = DuneHide, Eyes = new Color(1f, 0.8f, 0.35f), Accent = new Color(1f, 0.7f, 0.3f), Blood = RollerOchre,
                Scale = LevelBossScale, Shape = EnemyShape.RollerKing, Death = DeathStyle.Shatter, Abilities = new[] { quake },
                Hidden = SandreaverWindow,
            });
        }

        // C2-F3 (ruling 224): its first sighting is level 6's teaser, before the Cryo is owned, so the scan names the guns
        // owned there; the Cryo is named on its debut (LevelSpecs.AshenCryoDebutDialogue).
        private static ScanHint SlagstriderScan(SpeakerDefinition voss) => Scan(SlagstriderId, SlagstriderScanId,
            Say(voss, "Scan's in. Heat-proof tissue right through: it walks the lava like a road, and it runs."),
            Say(voss, "Fire won't hurt it much, so save the Lava Ball. It is fast but soft: the Laser Turret's beam keeps up with it, and the Gun Turret's rate wears it down."));

        private static ScanHint SiftjawScan(SpeakerDefinition voss) => Scan(SiftjawId, SiftjawScanId,
            Say(voss, "It dug in and my scan lost it. Under the ground no gun can lock on. Watch the wake: that is where it is."),
            Say(voss, "A blast still reaches it down there, at half strength: Cannon shells on the wake. And it has to surface at a gate, so hold it there."));

        /// <summary>
        /// Writes this round's data and nothing else: four creatures with art, voice and escort, the rule rows, the two
        /// scans with their tips, the Codex entries, and the keys of their texts. Safe to run again.
        /// </summary>
        public static string ApplyRoundC2F2()
        {
            var voss = AssetDatabase.LoadAssetAtPath<SpeakerDefinition>($"{SpeakerFolder}/Speaker_Voss.asset");
            var story = AssetDatabase.LoadAssetAtPath<StoryDefinition>(StoryAssetPath);
            if (voss == null || story == null)
            {
                return "Speaker_Voss or the story asset is missing: nothing written";
            }

            var report = new StringBuilder();
            CombatRules rules = CreateCombatRules();
            report.Append($"rules: {rules.Families.Length} family rows, {rules.Chill.Length} chill rows\n");

            EnemyDefinition[] made = { CreateSlagstrider(), CreateSiftjaw(), CreateKilnstrider(), CreateSandreaver() };
            ApplyEscortAbilities(KilnstriderId);
            ApplyEscortAbilities(SandreaverId);
            var voices = new List<CreatureVoice>();
            foreach (EnemyDefinition enemy in made)
            {
                WearArt(enemy);
                voices.Add(CreateVoice(VoiceOf(enemy.name)));
                report.Append(System.FormattableString.Invariant(
                    $"{enemy.name}: body {enemy.MaxHealth:0}, armour {enemy.Armor:0}, speed {enemy.Speed:0.##}, reward {enemy.Reward}, family {enemy.Family}, hidden {enemy.Hidden.HiddenShare:0.###}, trail {enemy.BurnTrailSeconds:0.#} s, traits {RoleMatrix.TraitsOf(rules, enemy)}, art {(enemy.Art != null ? enemy.Art.name : "NONE")}, powers {enemy.Abilities.Length}\n"));
            }

            report.Append($"voices listed: {ListVoices(voices)}\n");
            AddToCodex(new List<EnemyDefinition>(made));
            int scans = AddScans(story, SlagstriderScan(voss), SiftjawScan(voss));
            WriteLoadingTip(SlagstriderScanId, SlagstriderTip);
            WriteLoadingTip(SiftjawScanId, SiftjawTip);
            report.Append($"scans added: {scans}\n");

            AssetDatabase.SaveAssets();
            foreach (string missing in LocalisationTables.KeyKnownTexts(out int keyed))
            {
                report.Append("NO TABLE LINE ").Append(missing).Append('\n');
            }

            AssetDatabase.SaveAssets();
            return report.ToString();
        }

        private static void WearArt(EnemyDefinition enemy)
        {
            string id = BlenderArtCatalog.EnemyArt[enemy.name];
            var art = AssetDatabase.LoadAssetAtPath<ModelArtDefinition>($"{BlenderArtBuilder.ArtDataFolder}/{id}.asset");
            var so = new SerializedObject(enemy);
            so.FindProperty("_art").objectReferenceValue = art;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(enemy);
        }

        private static VoiceSpec VoiceOf(string enemy)
        {
            foreach (VoiceSpec spec in Voices)
            {
                if (spec.Enemy == enemy)
                {
                    return spec;
                }
            }

            throw new System.InvalidOperationException($"No voice is listed for {enemy}.");
        }

        // The library lists every creature's voice (the sound test plays them); the new ones join the end of it.
        private static int ListVoices(List<CreatureVoice> voices)
        {
            var library = AssetDatabase.LoadAssetAtPath<SfxLibrary>(SfxLibraryPath);
            var so = new SerializedObject(library);
            SerializedProperty list = so.FindProperty("_voices");
            int added = 0;
            foreach (CreatureVoice voice in voices)
            {
                if (IndexOf(list, voice) >= 0)
                {
                    continue;
                }

                list.InsertArrayElementAtIndex(list.arraySize);
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = voice;
                added++;
            }

            if (so.ApplyModifiedPropertiesWithoutUndo())
            {
                EditorUtility.SetDirty(library);
            }

            return added;
        }

        private static int AddScans(StoryDefinition story, params ScanHint[] hints)
        {
            var so = new SerializedObject(story);
            SerializedProperty array = so.FindProperty("_scanHints");
            int added = 0;
            foreach (ScanHint hint in hints)
            {
                bool listed = false;
                for (int i = 0; i < array.arraySize; i++)
                {
                    listed |= array.GetArrayElementAtIndex(i).FindPropertyRelative("Enemy").objectReferenceValue == hint.Enemy;
                }

                if (listed)
                {
                    continue;
                }

                array.InsertArrayElementAtIndex(array.arraySize);
                SerializedProperty element = array.GetArrayElementAtIndex(array.arraySize - 1);
                element.FindPropertyRelative("Enemy").objectReferenceValue = hint.Enemy;
                element.FindPropertyRelative("Dialogue").objectReferenceValue = hint.Dialogue;
                added++;
            }

            if (so.ApplyModifiedPropertiesWithoutUndo())
            {
                EditorUtility.SetDirty(story);
            }

            return added;
        }

        private static void WriteLoadingTip(string dialogueId, string tip)
        {
            var dialogue = AssetDatabase.LoadAssetAtPath<DialogueDefinition>($"{DialogueFolder}/{dialogueId}.asset");
            var so = new SerializedObject(dialogue);
            so.FindProperty("_loadingTip").stringValue = LocalisationTables.KeyOrText(dialogue, "_loadingTip", tip);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(dialogue);
        }

        private static int IndexOf(SerializedProperty list, Object item)
        {
            for (int i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == item)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
