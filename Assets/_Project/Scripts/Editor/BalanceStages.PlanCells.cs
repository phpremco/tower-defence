using System.IO;
using Game.Balance;
using Game.Levels;
using static System.FormattableString;

namespace Game.Editor
{
    /// <summary>
    /// Ruling 256: writes every wanted level and difficulty as one file the plan search outside the editor reads
    /// (<see cref="PlanCellGraph"/>, <see cref="PlanCell"/>). The filter file narrows it, as it does a search in the editor.
    /// </summary>
    public static partial class BalanceStages
    {
        public const string PlanCellsFolder = "Tools/PlayTest/PlanCells";

        /// <summary>Writes the cells, one file LEVEL_DIFFICULTY.cell each; returns how many.</summary>
        public static int ExportPlanCells()
        {
            Loaded loaded = Load(true);
            Directory.CreateDirectory(PlanCellsFolder);
            int cells = 0;
            for (int node = 0; node < loaded.Catalog.Nodes.Count; node++)
            {
                for (int d = 0; d < loaded.Catalog.Difficulties.Count; d++)
                {
                    if (loaded.Catalog.Nodes[node].Level == null || !WantedCell(node, d))
                    {
                        continue;
                    }

                    using (FileStream file = File.Create(Path.Combine(PlanCellsFolder, Invariant($"{loaded.Catalog.Nodes[node].Level.name}_{d}.cell"))))
                    {
                        PlanCellGraph.Write(file, CellOf(loaded, node, d));
                    }

                    cells++;
                }
            }

            return cells;
        }

        /// <summary>The export as a batch run calls it (-executeMethod).</summary>
        public static void ExportPlanCellsBatch() => UnityEngine.Debug.Log(Invariant($"[PlanCells] {ExportPlanCells()} cells written"));

        /// <summary>One level on one difficulty as the search reads it: the expected player, the level's waves and its raid.</summary>
        public static PlanCell CellOf(Loaded loaded, int node, int difficulty)
        {
            LevelDefinition level = loaded.Catalog.Nodes[node].Level;
            int index = 0;
            for (int i = 0; i < node; i++)
            {
                index += loaded.Catalog.Nodes[i].Level != null ? 1 : 0;
            }

            LevelInput input = loaded.Model.InputFor(index, difficulty);
            DifficultyProfile profile = loaded.Catalog.Difficulties[difficulty];
            return new PlanCell
            {
                LevelKey = level.name,
                Node = node,
                Difficulty = difficulty,
                Level = input,
                Waves = Waves(loaded.Model, level, profile),
                Stats = loaded.Model.Difficulties[difficulty],
                Rules = loaded.Model.Rules,
                RoleGuns = PlanRoles.RoleGuns(level, profile, input.Towers, RoleMatrix.Rules()),
                Raid = BossRaidLedger.Of(level, profile),
                March = BossRaidLedger.MarchOf(level, profile),
            };
        }
    }
}
