using System.Collections.Generic;
using System.IO;
using Game.Core;
using Game.Enemies;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Turns the synced Blender exports into game data: one <c>Game/UnitLit</c> material per model and quality profile
    /// (High: 1024 maps and both detail normals; Low: the 512 maps and one), and one <see cref="ModelArtDefinition"/> per
    /// catalog row with its clips by role, moments, scale and pivot. Re-running updates the same assets in place.
    /// </summary>
    public static class BlenderArtBuilder
    {
        public const string ArtDataFolder = "Assets/_Project/Data/Art";
        public const string MaterialFolder = "Assets/_Project/Art/Materials/Blender";
        private const float CreatureExportYaw = 180f;
        private const string EnemyDataFolder = "Assets/_Project/Data/Enemies";
        public const string VentDataFolder = "Assets/_Project/Data/Vfx";
        private const float FramesPerSecond = 30f;
        private const string PreviewPrefix = "__preview__";

        // Dead things do not glow: without frames of its own the glow fades over this share of the Death clip.
        private const float DefaultFadeFrom = 0.25f;
        private const float DefaultFadeTo = 0.85f;

        // The baked albedo already carries the occlusion; the mask's share only shapes the ambient light (README).
        private const float OcclusionStrength = 0.5f;

        // Below this share of the screen height a creature shows its far LOD.
        private const float CreatureLodScreenHeight = 0.05f;
        private const float BossLodScreenHeight = 0.09f;

        // One clip as the builder collects it, before it is written into the art definition.
        private readonly struct ClipRow
        {
            public ClipRow(ModelClipRole role, AnimationClip clip, AnimationClip farClip, float distance, float eventSeconds, string trigger, string socket, float weight, Vector2 sustain, BlenderTravelClips.Facts travel = default, Vector3 socketOffset = default)
            {
                SocketOffset = socketOffset;
                Sustain = sustain;
                Travel = travel;
                Role = role;
                Clip = clip;
                FarClip = farClip;
                DistancePerLoop = distance;
                EventSeconds = eventSeconds;
                Trigger = trigger;
                Socket = socket;
                Weight = weight;
            }

            public ModelClipRole Role { get; }
            public AnimationClip Clip { get; }
            public AnimationClip FarClip { get; }
            public float DistancePerLoop { get; }
            public float EventSeconds { get; }
            public string Trigger { get; }
            public string Socket { get; }
            public Vector3 SocketOffset { get; }
            public float Weight { get; }
            public Vector2 Sustain { get; }
            public BlenderTravelClips.Facts Travel { get; }
            public float Length => Clip.length;
        }

        private static readonly Dictionary<string, ModelClipRole> RolesByName = new Dictionary<string, ModelClipRole>
        {
            { "Walk", ModelClipRole.Move }, { "Run", ModelClipRole.Move }, { "Crawl", ModelClipRole.Move },
            { "Fly", ModelClipRole.Move }, { "Float", ModelClipRole.Move }, { "Idle", ModelClipRole.Idle },
            { "Hit", ModelClipRole.Hit }, { "Death", ModelClipRole.Death }, { "Curl", ModelClipRole.Curl },
            { "Roll", ModelClipRole.Roll }, { "Uncurl", ModelClipRole.Uncurl }, { "Land", ModelClipRole.Land },
            { "Grounded", ModelClipRole.Grounded }, { "Swim", ModelClipRole.Swim }, { "WalkEnraged", ModelClipRole.EnragedMove },
        };

        // A hit only flinches: most of the stride or wing beat keeps going underneath it.
        private const float HitWeight = 0.6f;

        [MenuItem("Tools/Generate/Blender Creatures (sync, materials, enemies)")]
        public static void BuildMenu()
        {
            Dictionary<string, ModelArtDefinition> art = SyncAndBuildCreatures();
            int assigned = ApplyToEnemies(art);
            AssetDatabase.SaveAssets();
            Debug.Log($"Blender creatures: {art.Count} art definitions, {assigned} enemies wear a model.");
        }

        /// <summary>Syncs the creature exports, then builds every creature row that has its model; returns them by id.</summary>
        public static Dictionary<string, ModelArtDefinition> SyncAndBuildCreatures()
        {
            BlenderSync.Sync(BlenderArtCatalog.SyncedAssets());
            var built = new Dictionary<string, ModelArtDefinition>();
            foreach (BlenderArtEntry entry in BlenderArtCatalog.Creatures)
            {
                ModelArtDefinition art = Build(entry);
                if (art != null)
                {
                    built[entry.Id] = art;
                }
            }

            return built;
        }

        /// <summary>
        /// Syncs and rebuilds only the named creature rows (a boss whose clips changed in Blender) and points the enemies
        /// that wear them at the result; every other creature's art stays exactly as it is. Returns how many enemies wear it.
        /// </summary>
        public static int RebuildOnly(params string[] ids)
        {
            var wanted = new HashSet<string>(ids);
            var entries = new List<BlenderArtEntry>();
            var assets = new HashSet<string>();
            foreach (BlenderArtEntry entry in BlenderArtCatalog.Creatures)
            {
                if (wanted.Contains(entry.Id))
                {
                    entries.Add(entry);
                    assets.UnionWith(BlenderArtCatalog.AssetsOf(entry));
                }
            }

            BlenderSync.Sync(assets);
            var built = new Dictionary<string, ModelArtDefinition>();
            foreach (BlenderArtEntry entry in entries)
            {
                ModelArtDefinition art = Build(entry);
                if (art != null)
                {
                    built[entry.Id] = art;
                }
            }

            int assigned = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:EnemyDefinition", new[] { EnemyDataFolder }))
            {
                var enemy = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (BlenderArtCatalog.EnemyArt.TryGetValue(enemy.name, out string id) && built.TryGetValue(id, out ModelArtDefinition wear))
                {
                    var so = new SerializedObject(enemy);
                    so.FindProperty("_art").objectReferenceValue = wear;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    assigned++;
                }
            }

            AssetDatabase.SaveAssets();
            return assigned;
        }

        /// <summary>
        /// Round FB1: only the facts the model's report gives its travel clips (end offset, anchor, cue, moments and the
        /// per-frame gate burden) again, for the clips of the named roles of one row, after those clips were keyed again in
        /// Blender. No sync and no rebuild: the clip list, its order and every other field stay as they are stored.
        /// Returns how many clips were written.
        /// </summary>
        public static int RefreshClipFacts(string id, params ModelClipRole[] roles)
        {
            BlenderArtEntry entry = null;
            foreach (BlenderArtEntry candidate in BlenderArtCatalog.Creatures)
            {
                entry = candidate.Id == id ? candidate : entry;
            }

            var art = AssetDatabase.LoadAssetAtPath<ModelArtDefinition>($"{ArtDataFolder}/{id}.asset");
            if (entry == null || art == null)
            {
                return 0;
            }

            Dictionary<string, BlenderTravelClips.Facts> travel = BlenderTravelClips.Read($"{AssetFolder(entry.Asset)}/{entry.Asset}_report.json");
            var so = new SerializedObject(art);
            SerializedProperty clips = so.FindProperty("_clips");
            int written = 0;
            for (int i = 0; i < clips.arraySize; i++)
            {
                SerializedProperty element = clips.GetArrayElementAtIndex(i);
                var clip = element.FindPropertyRelative("_clip").objectReferenceValue as AnimationClip;
                var role = (ModelClipRole)element.FindPropertyRelative("_role").intValue;
                if (clip == null || System.Array.IndexOf(roles, role) < 0 || !travel.TryGetValue(clip.name, out BlenderTravelClips.Facts facts))
                {
                    continue;
                }

                element.FindPropertyRelative("_endOffset").vector2Value = facts.EndOffset;
                element.FindPropertyRelative("_anchorForward").floatValue = facts.Anchor;
                element.FindPropertyRelative("_cueSeconds").floatValue = facts.CueFrame / FramesPerSecond;
                WriteFloats(element.FindPropertyRelative("_momentSeconds"), facts.MomentFrames, 1f / FramesPerSecond);
                WriteFloats(element.FindPropertyRelative("_burden"), facts.Burden, 1f);
                written++;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(art);
            AssetDatabase.SaveAssets();
            return written;
        }

        /// <summary>Round 58: only the bar heights again (the cycles' bar and each clip's lift) for the named rows, no rebuild.</summary>
        public static int RemeasureBars(params string[] ids)
        {
            var wanted = new HashSet<string>(ids);
            int measured = 0;
            foreach (BlenderArtEntry entry in BlenderArtCatalog.Creatures)
            {
                var art = wanted.Contains(entry.Id) ? AssetDatabase.LoadAssetAtPath<ModelArtDefinition>($"{ArtDataFolder}/{entry.Id}.asset") : null;
                if (art != null && art.Model != null)
                {
                    WriteBars(art, art.Model, entry);
                    measured++;
                }
            }

            AssetDatabase.SaveAssets();
            return measured;
        }

        // The bar height samples the written clips: wing beats and curled tails lift some bodies above the rest pose. A row with
        // crest bones also gets, per clip it plays in place in a fight, the heights (per camera heading) that clears that clip where it rises above the
        // bar (round 58: the Sealed One's halo flares round the bar in Summon, Roar and Release); the view lifts the bar to it
        // while the clip plays. Rows without crest bones keep a still bar (their clips were never seen to cross it).
        private static void WriteBars(ModelArtDefinition art, GameObject model, BlenderArtEntry entry)
        {
            var bar = new SerializedObject(art);
            float height = CreatureBarHeight.Measure(model, art, entry.BarCrestBones);
            bar.FindProperty("_height").floatValue = height;
            SerializedProperty clips = bar.FindProperty("_clips");
            for (int i = 0; i < art.Clips.Length; i++)
            {
                ModelClip clip = art.Clips[i];
                bool measured = entry.BarCrestBones.Length > 0 && clip.Clip != null && CreatureBarHeight.FightsInPlace(clip.Role);
                float[] tops = measured ? CreatureBarHeight.ClipBars(model, clip.Clip, entry.BarCrestBones) : new float[0];
                bool lifts = tops.Length > 0 && Mathf.Max(tops) > height;
                SerializedProperty written = clips.GetArrayElementAtIndex(i).FindPropertyRelative("_barTops");
                written.arraySize = lifts ? tops.Length : 0;
                for (int h = 0; h < written.arraySize; h++)
                {
                    written.GetArrayElementAtIndex(h).floatValue = tops[h];
                }
            }

            bar.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(art);
        }

        /// <summary>Points every enemy definition at its art (or at none); returns how many wear a model.</summary>
        public static int ApplyToEnemies(IReadOnlyDictionary<string, ModelArtDefinition> art)
        {
            int assigned = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:EnemyDefinition", new[] { EnemyDataFolder }))
            {
                var enemy = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                ModelArtDefinition wear = null;
                if (BlenderArtCatalog.EnemyArt.TryGetValue(enemy.name, out string id))
                {
                    art.TryGetValue(id, out wear);
                }

                var so = new SerializedObject(enemy);
                so.FindProperty("_art").objectReferenceValue = wear;
                so.ApplyModifiedPropertiesWithoutUndo();
                assigned += wear != null ? 1 : 0;
            }

            return assigned;
        }

        internal static string AssetFolder(string asset) => $"{BlenderSync.TargetRoot}/{asset}";

        /// <summary>Where the vent definition of that name lives.</summary>
        public static string VentPath(string vents) => $"{VentDataFolder}/Vents_{vents}.asset";

        private static ModelArtDefinition Build(BlenderArtEntry entry)
        {
            string folder = AssetFolder(entry.Asset);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{folder}/{entry.Asset}.fbx");
            if (model == null)
            {
                Debug.LogWarning($"Blender art '{entry.Id}': no model at {folder}/{entry.Asset}.fbx.");
                return null;
            }

            var lod1 = AssetDatabase.LoadAssetAtPath<GameObject>($"{folder}/{entry.Asset}_LOD1.fbx");
            BlenderReport report = BlenderReport.Load($"{folder}/{entry.Asset}_report.json");
            string maps = entry.Skin == null ? folder : $"{folder}/{BlenderSync.SkinFolder}/{entry.Skin}";
            List<BlenderReport.Detail> details = report.Details();
            List<BlenderReport.Detail> bodyDetails = entry.SecondMaterial == null ? details : DetailsOfPart(details, 0);
            Material high = BuildMaterial(entry, entry.MapPrefix, bodyDetails, maps, entry.Id, false);
            Material low = BuildMaterial(entry, entry.MapPrefix, bodyDetails, $"{maps}/{BlenderSync.LowFolder}", entry.Id + "_Low", true);
            Material second = null;
            Material lowSecond = null;
            if (entry.SecondMaterial != null)
            {
                // The second slot (a boss's crystals or ice) has maps of its own and the report's second detail block.
                string prefix = $"{entry.MapPrefix}_{entry.SecondMaterial}";
                List<BlenderReport.Detail> secondDetails = DetailsOfPart(details, 1);
                second = BuildMaterial(entry, prefix, secondDetails, maps, $"{entry.Id}_{entry.SecondMaterial}", false);
                lowSecond = BuildMaterial(entry, prefix, secondDetails, $"{maps}/{BlenderSync.LowFolder}", $"{entry.Id}_{entry.SecondMaterial}_Low", true);
                entry.Ice?.Apply(second);
                entry.Ice?.Apply(lowSecond);
            }

            // Extra parts (an ice armour, eyes, teeth, claws) wear their own maps: the detail families the round-45 pass
            // lists for the part, else the second slot's. A baked skin that brings maps for the part wears those (round
            // C3-A2); without them the part keeps the export's own and takes the row's tint instead.
            var parts = new List<ModelPart>(entry.ExtraParts.Length);
            foreach (string part in entry.ExtraParts)
            {
                string prefix = $"{entry.Asset}_{part}";
                string partMaps = folder;
                if (entry.Skin != null && File.Exists($"{maps}/{entry.MapPrefix}_{part}_Albedo.png"))
                {
                    prefix = $"{entry.MapPrefix}_{part}";
                    partMaps = maps;
                }

                List<BlenderReport.Detail> partDetails = report.PartDetails(part);
                if (partDetails.Count == 0)
                {
                    partDetails = DetailsOfPart(details, 1);
                }

                Material partHigh = BuildMaterial(entry, prefix, partDetails, partMaps, $"{entry.Id}_{part}", false);
                Material partLow = BuildMaterial(entry, prefix, partDetails, $"{partMaps}/{BlenderSync.LowFolder}", $"{entry.Id}_{part}_Low", true);
                foreach (Material material in new[] { partHigh, partLow })
                {
                    if (System.Array.IndexOf(entry.IceParts, part) >= 0)
                    {
                        entry.Ice?.Apply(material);
                    }

                    TintPart(material, entry);
                }

                parts.Add(new ModelPart($"{entry.Asset}_{part}", partHigh, partLow));
            }

            List<ClipRow> clips = CollectClips(entry, report, $"{folder}/{entry.Asset}.fbx", lod1 != null ? $"{folder}/{entry.Asset}_LOD1.fbx" : null);
            // LoadAllAssetsAtPath hands them over in an order that differs per editor session: a repeat must write the same file.
            clips.Sort((a, b) => a.Role != b.Role ? a.Role.CompareTo(b.Role) : string.CompareOrdinal(a.Clip.name, b.Clip.name));

            var art = LoadOrCreate<ModelArtDefinition>($"{ArtDataFolder}/{entry.Id}.asset");
            var so = new SerializedObject(art);
            so.FindProperty("_model").objectReferenceValue = model;
            so.FindProperty("_lod1").objectReferenceValue = lod1;
            so.FindProperty("_material").objectReferenceValue = high;
            so.FindProperty("_lowMaterial").objectReferenceValue = low;
            so.FindProperty("_secondMaterial").objectReferenceValue = second;
            so.FindProperty("_lowSecondMaterial").objectReferenceValue = lowSecond;
            so.FindProperty("_scale").floatValue = entry.Scale;
            so.FindProperty("_bodyCentrePivot").boolValue = entry.BodyCentrePivot;
            // Every creature export faces -Z once imported (heads at -Z, 2026-11-04): turned half round to walk head first.
            so.FindProperty("_yaw").floatValue = CreatureExportYaw;
            so.FindProperty("_lodScreenHeight").floatValue = entry.Scale < BlenderArtEntry.SpeciesScale ? BossLodScreenHeight : CreatureLodScreenHeight;
            so.FindProperty("_deathFade").vector2Value = DeathFade(entry, clips);
            so.FindProperty("_embers").boolValue = entry.Embers;
            so.FindProperty("_vents").objectReferenceValue = entry.Vents != null ? LoadOrCreate<ModelVentDefinition>(VentPath(entry.Vents)) : null;
            so.FindProperty("_bleeds").boolValue = entry.Bleeds;
            WriteStrings(so.FindProperty("_beamSockets"), new List<string>(entry.BeamSockets));
            so.FindProperty("_displayExposure").floatValue = entry.DisplayExposure;
            WriteStrings(so.FindProperty("_shedBones"), entry.ShedBonesKey != null ? report.Strings(entry.ShedBonesKey) : new List<string>());
            WriteClips(so.FindProperty("_clips"), clips);
            WriteParts(so.FindProperty("_parts"), parts);
            WriteEmissionSets(so.FindProperty("_emissionSets"), EmissionSetsOf(entry, folder));
            so.FindProperty("_deathEmissionSet").stringValue = entry.DeathEmissionSet ?? string.Empty;
            so.ApplyModifiedPropertiesWithoutUndo();
            WriteBars(art, model, entry);
            BossTravelBaker.Bake(art);
            return art;
        }

        // Every take of the model, by role: the name says the role of the common ones, the row adds moments and powers.
        // The row's clip companions follow (round F9); a take name already taken keeps the first, so the model's own wins.
        private static List<ClipRow> CollectClips(BlenderArtEntry entry, BlenderReport report, string modelPath, string farPath)
        {
            var clips = new List<ClipRow>();
            var names = new HashSet<string>();
            CollectClipsFrom(entry, report, modelPath, farPath, clips, names);
            foreach (string clipAsset in entry.ClipAssets)
            {
                string folder = AssetFolder(clipAsset);
                string companion = $"{folder}/{clipAsset}.fbx";
                string companionFar = $"{folder}/{clipAsset}_LOD1.fbx";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(companion) == null)
                {
                    Debug.LogWarning($"Blender art '{entry.Id}': no clip companion at {companion}.");
                    continue;
                }

                bool hasFar = AssetDatabase.LoadAssetAtPath<GameObject>(companionFar) != null;
                CollectClipsFrom(entry, report, companion, hasFar ? companionFar : null, clips, names);
            }

            return clips;
        }

        // The takes of one FBX (the model or a clip companion of the same rig); travel facts come from that FBX's own report.
        private static void CollectClipsFrom(BlenderArtEntry entry, BlenderReport report, string modelPath, string farPath, List<ClipRow> clips, HashSet<string> names)
        {
            Dictionary<string, AnimationClip> far = ClipsByName(farPath);
            Dictionary<string, BlenderTravelClips.Facts> travel = BlenderTravelClips.Read(Path.ChangeExtension(modelPath, null) + "_report.json");
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(modelPath))
            {
                if (!(asset is AnimationClip clip) || clip.name.StartsWith(PreviewPrefix))
                {
                    continue;
                }

                BlenderClipSpec? spec = SpecFor(entry, clip.name);
                if ((spec == null && !RolesByName.ContainsKey(clip.name)) || !names.Add(clip.name))
                {
                    continue;
                }

                ModelClipRole role = spec?.Role ?? RolesByName[clip.name];
                travel.TryGetValue(clip.name, out BlenderTravelClips.Facts facts);
                // The round-28 block names each in-place cycle's own distance and each mechanic's moment; the row's frame wins.
                float distance = facts.Distance > 0f ? facts.Distance : DistancePerLoop(role, entry, report);
                float weight = spec?.Weight ?? (role == ModelClipRole.Hit ? HitWeight : 1f);
                far.TryGetValue(clip.name, out AnimationClip farClip);
                int eventFrame = spec?.EventFrame ?? 0;
                float eventSeconds = (eventFrame > 0 ? eventFrame : facts.EventFrame) / FramesPerSecond;
                Vector3 offset = spec != null ? SocketOffset(modelPath, spec.Value, report) : Vector3.zero;
                clips.Add(new ClipRow(role, clip, farClip, distance, eventSeconds, spec?.Trigger ?? string.Empty, spec?.Socket ?? string.Empty, weight, Sustain(spec), facts, offset));
            }
        }

        /// <summary>
        /// Where the report's rest-pose point (Blender metres, Z up, heads at -Y) lies in the socket bone's own frame, so the
        /// moment leaves from it however the bone turns in the clip; zero without a point or a bone.
        /// </summary>
        internal static Vector3 SocketOffset(string modelPath, BlenderClipSpec spec, BlenderReport report)
        {
            List<float> point = string.IsNullOrEmpty(spec.SocketPoint) ? null : report.Numbers(spec.SocketPoint);
            var model = point != null && point.Count >= 3 ? AssetDatabase.LoadAssetAtPath<GameObject>(modelPath) : null;
            if (model == null)
            {
                return Vector3.zero;
            }

            GameObject probe = Object.Instantiate(model);
            try
            {
                Transform bone = FindBone(probe.transform, spec.Socket);
                return bone != null ? bone.InverseTransformPoint(probe.transform.TransformPoint(FromBlender(point))) : Vector3.zero;
            }
            finally
            {
                Object.DestroyImmediate(probe);
            }
        }

        // Blender's Z-up, right-handed metres to the imported model's Y-up, left-handed frame (Blender -Y forward is -Z here).
        public static Vector3 FromBlender(List<float> point) => new Vector3(-point[0], point[2], point[1]);

        private static Transform FindBone(Transform root, string name)
        {
            foreach (Transform node in root.GetComponentsInChildren<Transform>(true))
            {
                if (node.name == name)
                {
                    return node;
                }
            }

            return null;
        }

        // The frames a lasting power loops, in clip seconds; zero when the row names none.
        private static Vector2 Sustain(BlenderClipSpec? spec)
        {
            return spec != null && spec.Value.SustainTo > spec.Value.SustainFrom
                ? new Vector2(spec.Value.SustainFrom / FramesPerSecond, spec.Value.SustainTo / FramesPerSecond)
                : Vector2.zero;
        }

        private static Dictionary<string, AnimationClip> ClipsByName(string path)
        {
            var clips = new Dictionary<string, AnimationClip>();
            if (path == null)
            {
                return clips;
            }

            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (asset is AnimationClip clip && !clip.name.StartsWith(PreviewPrefix))
                {
                    clips[clip.name] = clip;
                }
            }

            return clips;
        }

        private static BlenderClipSpec? SpecFor(BlenderArtEntry entry, string clip)
        {
            foreach (BlenderClipSpec spec in entry.Clips)
            {
                if (spec.Clip == clip)
                {
                    return spec;
                }
            }

            return null;
        }

        // Model units one loop of a travel cycle covers, from the report (or the row for the older exports).
        private static float DistancePerLoop(ModelClipRole role, BlenderArtEntry entry, BlenderReport report)
        {
            switch (role)
            {
                case ModelClipRole.Move: return MoveDistance(entry, report);
                case ModelClipRole.Roll: return report.Number("roll_distance_per_loop");
                case ModelClipRole.Swim: return report.Number("swim_distance_per_loop");
                case ModelClipRole.EnragedMove: return report.Number("walk_enraged_distance_per_loop");
                case ModelClipRole.ClimbLoop: return report.Number("distance_per_loop_m");
                default: return 0f;
            }
        }

        private static float MoveDistance(BlenderArtEntry entry, BlenderReport report)
        {
            float reported = report.Number("walk_distance_per_loop", "run_distance_per_loop", "crawl_distance_per_loop");
            return reported > 0f ? reported : entry.MoveDistance;
        }

        // The named glow looks baked beside the model (README round 28 phase_looks), each strength against the first look's,
        // since the material already burns at the first look's strength.
        private static List<ModelEmissionSet> EmissionSetsOf(BlenderArtEntry entry, string folder)
        {
            var sets = new List<ModelEmissionSet>(entry.EmissionSets.Length);
            if (entry.EmissionSets.Length == 0)
            {
                return sets;
            }

            var maps = new List<string>();
            foreach (string set in entry.EmissionSets)
            {
                maps.Add($"{set}_Emission");
                if (entry.SecondMaterial != null)
                {
                    maps.Add($"{entry.SecondMaterial}_{set}_Emission");
                }
            }

            BlenderSync.SyncTextures(entry.Asset, maps);
            Dictionary<string, object> root = BlenderJson.Object(BlenderJson.Parse(File.ReadAllText($"{folder}/{entry.Asset}_report.json")));
            Dictionary<string, object> strengths = BlenderJson.Object(BlenderJson.Field(BlenderJson.Object(BlenderJson.Field(BlenderJson.Object(BlenderJson.Field(root, "round28")), "phase_looks")), "emission_strength"));
            float first = BlenderJson.Number(BlenderJson.Field(strengths, entry.EmissionSets[0]), 1f);
            foreach (string set in entry.EmissionSets)
            {
                string second = entry.SecondMaterial != null ? $"{entry.Asset}_{entry.SecondMaterial}_{set}_Emission.png" : null;
                sets.Add(new ModelEmissionSet(
                    set,
                    AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/{entry.Asset}_{set}_Emission.png"),
                    second != null ? AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/{second}") : null,
                    AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/{BlenderSync.LowFolder}/{entry.Asset}_{set}_Emission.png"),
                    second != null ? AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/{BlenderSync.LowFolder}/{second}") : null,
                    BlenderJson.Number(BlenderJson.Field(strengths, set), first) / Mathf.Max(0.01f, first)));
            }

            return sets;
        }

        private static void WriteEmissionSets(SerializedProperty array, List<ModelEmissionSet> sets)
        {
            array.arraySize = sets.Count;
            for (int i = 0; i < sets.Count; i++)
            {
                SerializedProperty element = array.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("_name").stringValue = sets[i].Name;
                element.FindPropertyRelative("_body").objectReferenceValue = sets[i].BodyFor(false);
                element.FindPropertyRelative("_second").objectReferenceValue = sets[i].SecondFor(false);
                element.FindPropertyRelative("_lowBody").objectReferenceValue = sets[i].BodyFor(true);
                element.FindPropertyRelative("_lowSecond").objectReferenceValue = sets[i].SecondFor(true);
                element.FindPropertyRelative("_strength").floatValue = sets[i].Strength;
            }
        }

        private static void WriteParts(SerializedProperty array, List<ModelPart> parts)
        {
            array.arraySize = parts.Count;
            for (int i = 0; i < parts.Count; i++)
            {
                SerializedProperty element = array.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("_object").stringValue = parts[i].Object;
                element.FindPropertyRelative("_material").objectReferenceValue = parts[i].Material;
                element.FindPropertyRelative("_lowMaterial").objectReferenceValue = parts[i].MaterialFor(true);
                // A new array element starts zeroed, so without this a part added later would cast no shadow in ArtModel.
                element.FindPropertyRelative("_castShadows").boolValue = parts[i].CastShadows;
            }
        }

        private static void WriteClips(SerializedProperty array, List<ClipRow> clips)
        {
            array.arraySize = clips.Count;
            for (int i = 0; i < clips.Count; i++)
            {
                SerializedProperty element = array.GetArrayElementAtIndex(i);
                ClipRow clip = clips[i];
                element.FindPropertyRelative("_role").enumValueIndex = (int)clip.Role;
                element.FindPropertyRelative("_clip").objectReferenceValue = clip.Clip;
                element.FindPropertyRelative("_farClip").objectReferenceValue = clip.FarClip;
                element.FindPropertyRelative("_distancePerLoop").floatValue = clip.DistancePerLoop;
                element.FindPropertyRelative("_eventSeconds").floatValue = clip.EventSeconds;
                element.FindPropertyRelative("_trigger").stringValue = clip.Trigger;
                element.FindPropertyRelative("_socket").stringValue = clip.Socket;
                element.FindPropertyRelative("_socketOffset").vector3Value = clip.SocketOffset;
                element.FindPropertyRelative("_weight").floatValue = clip.Weight;
                element.FindPropertyRelative("_sustain").vector2Value = clip.Sustain;
                element.FindPropertyRelative("_endOffset").vector2Value = clip.Travel.EndOffset;
                element.FindPropertyRelative("_anchorForward").floatValue = clip.Travel.Anchor;
                element.FindPropertyRelative("_cueSeconds").floatValue = clip.Travel.CueFrame / FramesPerSecond;
                WriteFloats(element.FindPropertyRelative("_momentSeconds"), clip.Travel.MomentFrames, 1f / FramesPerSecond);
                WriteFloats(element.FindPropertyRelative("_burden"), clip.Travel.Burden, 1f);
            }
        }

        private static void WriteFloats(SerializedProperty array, float[] values, float scale)
        {
            values = values ?? System.Array.Empty<float>();
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                array.GetArrayElementAtIndex(i).floatValue = values[i] * scale;
            }
        }

        private static Vector2 DeathFade(BlenderArtEntry entry, List<ClipRow> clips)
        {
            if (entry.DeathFadeTo > entry.DeathFadeFrom)
            {
                return new Vector2(entry.DeathFadeFrom / FramesPerSecond, entry.DeathFadeTo / FramesPerSecond);
            }

            foreach (ClipRow clip in clips)
            {
                if (clip.Role == ModelClipRole.Death)
                {
                    return new Vector2(clip.Length * DefaultFadeFrom, clip.Length * DefaultFadeTo);
                }
            }

            return Vector2.zero;
        }

        // The top of the model in its own units at rest, for the health bar.
        internal static float ModelTop(GameObject model)
        {
            GameObject probe = Object.Instantiate(model);
            try
            {
                float top = 0f;
                foreach (Renderer renderer in probe.GetComponentsInChildren<Renderer>())
                {
                    top = Mathf.Max(top, renderer.bounds.max.y);
                }

                return Mathf.Max(0.05f, top);
            }
            finally
            {
                Object.DestroyImmediate(probe);
            }
        }

        internal static Material BuildMaterial(BlenderArtEntry entry, BlenderReport report, string maps, string name, bool low)
        {
            return BuildMaterial(entry, entry.MapPrefix, report.Details(), maps, name, low);
        }

        private static Material BuildMaterial(BlenderArtEntry entry, string prefix, List<BlenderReport.Detail> details, string maps, string name, bool low)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                EnsureFolder(MaterialFolder);
                material = new Material(Shader.Find(SurfaceMaterials.UnitShaderName));
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = Shader.Find(SurfaceMaterials.UnitShaderName);
            material.shaderKeywords = new string[0];
            material.SetColor("_BaseColor", Color.white * entry.Brightness);
            material.SetTexture("_BaseMap", Texture($"{maps}/{prefix}_Albedo.png"));
            SetMap(material, "_BumpMap", Texture($"{maps}/{prefix}_Normal.png"), "_NORMALMAP");
            SetMap(material, "_MaskMap", Texture($"{maps}/{prefix}_Mask.png"), "_MASKMAP");
            SetMap(material, "_EmissionMap", Texture($"{maps}/{prefix}_Emission.png"), "_EMISSION");
            material.SetColor("_EmissionColor", Color.white * entry.Emission);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            material.SetFloat("_Smoothness", entry.Smoothness);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_OcclusionStrength", OcclusionStrength);
            SurfaceMaterials.SetRim(material, entry.Colony ? SurfaceMaterials.ColonyRim : SurfaceMaterials.AlienRim, entry.Rim);
            SetDetails(material, details, entry, low);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void TintPart(Material material, BlenderArtEntry entry)
        {
            if (entry.PartTint == Color.white && entry.PartGlowTint == Color.white)
            {
                return;
            }

            material.SetColor("_BaseColor", material.GetColor("_BaseColor") * entry.PartTint);
            material.SetColor("_EmissionColor", material.GetColor("_EmissionColor") * entry.PartGlowTint);
        }

        // The mask's B channel says where the first family's detail normal goes, A the second; Low keeps only the first.
        private static void SetDetails(Material material, List<BlenderReport.Detail> details, BlenderArtEntry entry, bool low)
        {
            foreach (BlenderReport.Detail detail in details)
            {
                bool second = detail.Channel == 'A';
                if (second && low)
                {
                    continue;
                }

                var map = Texture($"{BlenderSync.TargetRoot}/{BlenderSync.DetailFolder}/{detail.Map}");
                if (map == null)
                {
                    continue;
                }

                string slot = second ? "_DetailNormalMap2" : "_DetailNormalMap";
                SetMap(material, slot, map, second ? "_DETAIL2" : "_DETAIL");
                material.SetTextureScale(slot, Vector2.one * detail.Tiling);
                material.SetFloat(second ? "_DetailNormalScale2" : "_DetailNormalScale", second ? entry.Detail2 : entry.Detail);
            }
        }

        // A two-material report lists the body's detail families first, then the second slot's; each block starts with
        // its mask-B family, so a block runs from one B to the next.
        private static List<BlenderReport.Detail> DetailsOfPart(List<BlenderReport.Detail> details, int part)
        {
            var found = new List<BlenderReport.Detail>(2);
            int block = -1;
            foreach (BlenderReport.Detail detail in details)
            {
                if (detail.Channel == 'B')
                {
                    block++;
                }

                if (block == part)
                {
                    found.Add(detail);
                }
            }

            return found;
        }

        private static void WriteStrings(SerializedProperty array, List<string> values)
        {
            array.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++)
            {
                array.GetArrayElementAtIndex(i).stringValue = values[i];
            }
        }

        private static void SetMap(Material material, string slot, Texture texture, string keyword)
        {
            material.SetTexture(slot, texture);
            if (texture != null)
            {
                material.EnableKeyword(keyword);
            }
        }

        private static Texture2D Texture(string path) => AssetDatabase.LoadAssetAtPath<Texture2D>(path);

        internal static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
            {
                return asset;
            }

            EnsureFolder(Path.GetDirectoryName(path)?.Replace('\\', '/'));
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        internal static void EnsureFolder(string folder)
        {
            if (string.IsNullOrEmpty(folder) || AssetDatabase.IsValidFolder(folder))
            {
                return;
            }

            string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
