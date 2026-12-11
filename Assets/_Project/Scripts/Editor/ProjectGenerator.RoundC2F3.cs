using System.Text;
using Game.Economy;
using Game.Enemies;
using Game.Levels;
using UnityEditor;

namespace Game.Editor
{
    /// <summary>
    /// Round C2-F3 in data, for a project the full generator is never run on: the Cryo Turret back in the campaign as
    /// Ashen Reach's planned tower (its research upgrades open with the continent, <see cref="LevelSpecs.AshenPlanned"/>),
    /// the continent's research budget re-set by the round-66 rule with them (<see cref="BalanceSheet.Continents"/>) and its
    /// levels' research payouts with it, the Cryo's debut line on level 7, the Slagstrider's scan worded by the guns owned
    /// at its first sighting (ruling 224), and Voss's scan of the Oozer (ruling 221). Each piece is a method the full
    /// generator's own step calls too, so both write the same. Safe to run again: a second run changes nothing.
    /// </summary>
    public static partial class ProjectGenerator
    {
        public const string OozerId = "Oozer";
        public const string OozerScanId = "Dlg_Scan_Oozer";
        private const string OozerTip = "Oozers leave slime that speeds up other creatures and burns Spencer and the gates. They bunch up: a Tesla's chain takes the queue.";

        // Proposed lines in Voss's voice: what the scan found (Bestiary: the slime trail), then the gun that answers it
        // (the role table's crowd scenario: five Oozers queued at a gate, the Tesla's chain takes them at once).
        private static ScanHint OozerScan(SpeakerDefinition voss) => Scan(OozerId, OozerScanId,
            Say(voss, "Scan's in. A slug on a foot of toxic slime. Whatever walks in its trail moves faster, and the slime burns Spencer and the gates."),
            Say(voss, "It never touches the turrets. Slugs bunch up in their own slime, so the Tesla's chain takes the whole queue. Kill them before the gates."));

        public static string ApplyRoundC2F3()
        {
            var story = AssetDatabase.LoadAssetAtPath<StoryDefinition>(StoryAssetPath);
            if (story == null)
            {
                return "the story asset is missing: nothing written";
            }

            var report = new StringBuilder();
            TagPlannedUpgrades(report);
            WriteAshenResearch(report);

            SpeakerDefinition voss = Speaker("Voss");
            CreateAshenCryoDebut(Speaker("Ora"), voss, Speaker("Mercer"));
            SlagstriderScan(voss);
            WriteLoadingTip(SlagstriderScanId, SlagstriderTip);
            int scans = AddScans(story, OozerScan(voss));
            WriteLoadingTip(OozerScanId, OozerTip);
            report.Append($"dialogues: {LevelSpecs.AshenCryoDebutDialogue}, {SlagstriderScanId}, {OozerScanId}; scans added: {scans}\n");

            AssetDatabase.SaveAssets();
            foreach (string missing in LocalisationTables.KeyKnownTexts(out int keyed))
            {
                report.Append("NO TABLE LINE ").Append(missing).Append('\n');
            }

            AssetDatabase.SaveAssets();
            return report.ToString();
        }

        // Every tower upgrade on the continent its tower belongs to now (TagContinent's rule); only those that move are written.
        private static void TagPlannedUpgrades(StringBuilder report)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(BalanceStages.UpgradesPath);
            foreach (UpgradeDefinition upgrade in catalog.Upgrades)
            {
                if (string.IsNullOrEmpty(upgrade.TowerId))
                {
                    continue;
                }

                int was = upgrade.Continent;
                int now = LevelSpecs.ContinentOfTower(upgrade.TowerId);
                if (was != now)
                {
                    TagContinent(upgrade);
                    report.Append($"{upgrade.name}: continent {was} -> {now}\n");
                }
            }
        }

        // The research each Ashen Reach level pays (WriteLevelPayouts' rule) at the continent's budget; only changed values are written.
        private static void WriteAshenResearch(StringBuilder report)
        {
            var campaign = AssetDatabase.LoadAssetAtPath<CampaignCatalog>(BalanceStages.CampaignPath);
            const int ashen = 1;
            int first = campaign.FirstNode(ashen);
            for (int i = first; i < first + campaign.NodeCount(ashen); i++)
            {
                LevelDefinition level = campaign.Nodes[i].Level;
                if (level == null)
                {
                    continue;
                }

                int research = BalanceSheet.Research(ashen, i - first);
                var so = new SerializedObject(level);
                SerializedProperty points = so.FindProperty("_reward").FindPropertyRelative("ResearchPoints");
                if (points.intValue != research)
                {
                    report.Append($"{level.name}: research {points.intValue} -> {research}\n");
                    points.intValue = research;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(level);
                }
            }

            report.Append($"Ashen Reach research budget {BalanceSheet.Continents[ashen].ResearchBudget}\n");
        }
    }
}
