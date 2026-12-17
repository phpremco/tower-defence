using System.Collections.Generic;
using System.Linq;
using System.Text;
using Game.Drones;
using Game.Hero;
using Game.Levels;
using Game.PathObjects;
using Game.Towers;
using UnityEditor;

namespace Game.Editor
{
    /// <summary>
    /// S5: campaign levels made from their specs on a project the full generator never runs on. For every key given:
    /// the theme (a copy of a sibling level's, so it wears the continent's environment, liquids and mist, with the
    /// spec's tint), the level from its spec and its map from the layout generator, the baked ground, its site on the
    /// campaign map and its story. Then the continent's dialogues and scans, the waves of the whole campaign (the
    /// solve stage; a level that did not change solves to the waves it had), the start money of a level without sums of
    /// its own, and the table keys of every text the table already knows. Texts the table lacks are reported, to be
    /// added to <c>en.data.txt</c> by hand before a second run; the Localisation step is not run. Safe to run again.
    /// </summary>
    public static partial class ProjectGenerator
    {
        private const string HeroPath = DataRoot + "/Hero/Commander.asset";

        public static string ApplyCampaignLevels(params string[] keys)
        {
            var report = new StringBuilder();
            GeneratorContext context = ContextFromAssets();
            var campaign = AssetDatabase.LoadAssetAtPath<CampaignCatalog>(BalanceStages.CampaignPath);
            var made = new List<LevelDefinition>();
            string refused = RefuseNewLevelsWithoutSpawnOrigins(keys);
            if (refused != null)
            {
                return refused;
            }

            foreach (string key in keys)
            {
                if (!LevelSpecs.TryLocate(key, out int continent, out int index))
                {
                    return $"no level spec {key}";
                }

                CampaignLevelSpec spec = LevelSpecs.Continents[continent][index];
                EnsureTheme(spec);
                LevelDefinition level = BuildCampaignLevel(spec, continent, GadgetsForSale(spec, context), context);
                BakeTerrain(level);
                RememberBake(level);
                PlaceOnMap(campaign, continent, index, level);
                made.Add(level);
                report.Append($"{level.name}: grid {level.GridSize.x}x{level.GridSize.y}, {level.Blockades.Length} gates, {level.Nests.Length} nests, {level.SecondLineCells.Length} second-line cells, {level.ClearedCells.Length} cleared, {level.MineCells.Length} ore nodes, spawn origins {(level.SpawnOrigins != null ? level.SpawnOrigins.name : "none")}\n");
            }

            AssetDatabase.SaveAssets();
            CreateCrystalDialogues07To10(Speaker("Ora"), Speaker("Voss"), Speaker("Mercer"));
            CreateCrystalDialogues11To14(Speaker("Ora"), Speaker("Voss"), Speaker("Mercer"));
            CreateCrystalDialogues15To17(Speaker("Ora"), Speaker("Voss"), Speaker("Mercer"));
            CreateCrystalDialogues18To20(Speaker("Ora"), Speaker("Voss"), Speaker("Mercer"));
            CreateAshenDialogues01To05(Speaker("Ora"), Speaker("Voss"), Speaker("Mercer"));
            CreateAshenCryoDebut(Speaker("Ora"), Speaker("Voss"), Speaker("Mercer"));
            CreateAshenDialogues06To10(Speaker("Ora"), Speaker("Voss"), Speaker("Mercer"));
            CreateAshenDialogues11To15(Speaker("Ora"), Speaker("Voss"), Speaker("Mercer"), Speaker("Nti"));
            CreateAshenDialogues16To19(Speaker("Ora"), Speaker("Voss"), Speaker("Mercer"), Speaker("Nti"));
            CreateAshenDialogue20(Speaker("Ora"), Speaker("Voss"), Speaker("Mercer"));
            CreateNorthDialogues01To05(Speaker("Ora"), Speaker("Voss"), Speaker("Mercer"));
            CreateNorthDialogues06To10(Speaker("Ora"), Speaker("Voss"), Speaker("Mercer"), Speaker("Nti"));
            CreateNorthDialogues11To15(Speaker("Ora"), Speaker("Voss"), Speaker("Mercer"));
            CreateNorthDialogues16To20(Speaker("Ora"), Speaker("Voss"), Speaker("Mercer"));
            GenerateScanHints();
            foreach (LevelDefinition level in made)
            {
                LevelSpecs.TryLocate(Key(level), out int continent, out int index);
                WriteTriggers(level, SpecTriggers(LevelSpecs.Continents[continent][index], context));
                EditorUtility.SetDirty(level);
            }

            AssetDatabase.SaveAssets();
            report.Append(BalanceStages.SolveWaves()).Append('\n');
            foreach (LevelDefinition level in made)
            {
                report.Append(StartMoneyEstimator.WriteMissing(level, campaign.Difficulties)).Append('\n');
            }

            List<string> missing = LocalisationTables.KeyKnownTexts(out int keyed);
            AssetDatabase.SaveAssets();
            report.Append($"{keyed} text field(s) keyed; {missing.Count} text(s) the table lacks{(missing.Count > 0 ? " (add them to en.data.txt, then run again):" : ".")}\n");
            foreach (string line in missing)
            {
                report.Append(line).Append('\n');
            }

            return report.ToString();
        }

        // What the steps before "Campaign levels" hand on, read from the assets those steps wrote.
        private static GeneratorContext ContextFromAssets()
        {
            var context = new GeneratorContext
            {
                Blockade = Tower("Blockade"),
                BaseTurret = Tower("BaseTurret"),
                Hero = Required<HeroDefinition>(HeroPath),
                Bestiary = BestiaryFromAssets(),
                SlowField = Gadget("SlowField"),
                Mine = Gadget("Mine"),
                LavaBall = Gadget("LavaBall"),
                Barrel = Gadget("ExplosiveBarrel"),
                GroundDrone = Gadget("GroundDrone"),
                Decoy = Gadget(LevelSpecs.AshenDecoyId),
                RepairDrone = Drone("RepairDrone"),
                HarvestDrone = Drone("HarvestDrone"),
                AttackDrone = Drone("AttackDrone"),
                Roster = new Roster
                {
                    Pulse = Tower("PulseRifle"), Cannon = Tower("Cannon"), Laser = Tower("Laser"), Cryo = Tower("Cryo"), Rocket = Tower("Rocket"),
                    Tesla = Tower("Tesla"), Railgun = Tower("Railgun"), Support = Tower("Support"), AcidSprayer = Tower("AcidSprayer"),
                    Artillery = Tower("Artillery"), StormRifle = Tower("StormRifle"), CryoBeam = Tower("CryoBeam"),
                    Shatter = Tower(ShatterId), ArcLaser = Tower(ArcLaserId), CorrosiveBlast = Tower(CorrosiveBlastId), StormFlak = Tower(StormFlakId),
                },
            };
            context.Pulse = context.Roster.Pulse;
            context.Cannon = context.Roster.Cannon;
            context.Rocket = context.Roster.Rocket;
            context.Difficulties = DifficultyAssets();
            foreach (string guid in AssetDatabase.FindAssets("t:HeroPerkDefinition", new[] { PerkFolder }))
            {
                var perk = AssetDatabase.LoadAssetAtPath<HeroPerkDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                context.HeroPerks[perk.name] = perk;
            }

            return context;
        }

        // Easy to Psycho, as the balance sheet orders them: what a step without a generator context reads them from.
        private static DifficultyProfile[] DifficultyAssets() =>
            BalanceSheet.Difficulties.Select(d => Required<DifficultyProfile>($"{DataRoot}/Difficulty/{d.Id}.asset")).ToArray();

        private static TowerDefinition Tower(string id) => Required<TowerDefinition>($"{DataRoot}/Towers/{id}.asset");

        private static PathObjectDefinition Gadget(string id) => Required<PathObjectDefinition>($"{DataRoot}/PathObjects/{id}.asset");

        private static DroneDefinition Drone(string id) => Required<DroneDefinition>($"{DataRoot}/Drones/{id}.asset");

        private static SpeakerDefinition Speaker(string key) => Required<SpeakerDefinition>($"{SpeakerFolder}/Speaker_{key}.asset");

        private static T Required<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            return asset != null ? asset : throw new System.InvalidOperationException($"{path} is missing: this step reads what the full generator made.");
        }

        // A gadget is sold from the level after the one that grants it (the script's N-1 rule), in campaign order.
        private static PathObjectDefinition[] GadgetsForSale(CampaignLevelSpec upTo, GeneratorContext context)
        {
            var forSale = new List<PathObjectDefinition>();
            foreach (CampaignLevelSpec spec in LevelSpecs.All)
            {
                if (spec.Key == upTo.Key)
                {
                    break;
                }

                foreach (string id in spec.RewardGadgets)
                {
                    PathObjectDefinition gadget = PathObjectById(context, id);
                    if (!forSale.Contains(gadget))
                    {
                        forSale.Add(gadget);
                    }
                }
            }

            return forSale.ToArray();
        }

        // A new level's theme starts as a copy of the nearest earlier level's: the environment set, the liquids, the mist
        // and the sky are the continent's, and only the full generator's art steps hand those out. The spec's tint is
        // written over it. A continent's first level (C2-F0) starts from the last theme of the continent before; its own
        // look comes with the continent's look round.
        private static void EnsureTheme(CampaignLevelSpec spec)
        {
            string path = $"{DataRoot}/Levels/Theme_{spec.Key}.asset";
            if (AssetDatabase.LoadAssetAtPath<VisualTheme>(path) != null)
            {
                return;
            }

            // C3-F0: Northern Crown starts from its own snow and ice, not from the ash of the level before it.
            if (spec.Key.StartsWith(NorthKey + "_", System.StringComparison.Ordinal) && SeedNorthTheme(path))
            {
                return;
            }

            var earlier = new List<CampaignLevelSpec>();
            foreach (CampaignLevelSpec candidate in LevelSpecs.All)
            {
                if (candidate.Key == spec.Key)
                {
                    break;
                }

                earlier.Add(candidate);
            }

            for (int i = earlier.Count - 1; i >= 0; i--)
            {
                string sibling = $"{DataRoot}/Levels/Theme_{earlier[i].Key}.asset";
                if (AssetDatabase.LoadAssetAtPath<VisualTheme>(sibling) != null && AssetDatabase.CopyAsset(sibling, path))
                {
                    return;
                }
            }

            throw new System.InvalidOperationException($"{spec.Key}: no earlier level has a theme to start from.");
        }

        // C2-F0, the nest fault (playbook): without spawn origins the game ignores every nest a level's waves name. A level
        // this import makes gets the shared origins (BuildCampaignLevel), so the import stops before anything is written
        // when they are missing. Levels that exist keep what they have (Crystal Plains 7-20 have none: a known fault whose
        // fix changes fights and waits for its own ruling, rM8/prep/nest_fault.md).
        private static string RefuseNewLevelsWithoutSpawnOrigins(string[] keys)
        {
            if (SharedSpawnOrigins() != null)
            {
                return null;
            }

            foreach (string key in keys)
            {
                CampaignLevelSpec spec = LevelSpecs.ByKey(key);
                if (spec != null && AssetDatabase.LoadAssetAtPath<LevelDefinition>(LevelAssetPath(spec)) == null)
                {
                    return $"{key} would be made without spawn origins ({BlenderOriginBuilder.DefinitionPath} is missing): its nests would be ignored";
                }
            }

            return null;
        }

        // The level takes its site among its continent's twenty; the site's name is the level's. A continent's first
        // imported level lays out its twenty sites first (C2-F0).
        private static void PlaceOnMap(CampaignCatalog campaign, int continent, int index, LevelDefinition level)
        {
            AddContinentSites(campaign, continent);
            int node = campaign.FirstNode(continent) + index;
            var so = new SerializedObject(campaign);
            SerializedProperty element = so.FindProperty("_nodes").GetArrayElementAtIndex(node);
            if (element.FindPropertyRelative("Region").intValue != continent)
            {
                throw new System.InvalidOperationException($"{level.name}: site {node} of the campaign map is not on continent {continent}.");
            }

            element.FindPropertyRelative("Level").objectReferenceValue = level;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(campaign);
        }
    }
}
