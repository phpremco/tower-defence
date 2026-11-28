using System.Text;
using Game.Levels;
using UnityEditor;

/// <summary>
/// S5 M4b: the groups of stored waves, per road, for a diagnosis of the preview's rows. The argument file
/// Tools/PlayTest/rM4b_wave_dump_arg.txt holds "LevelKey difficultyIndex wave wave ...".
/// Run: bash Tools/PlayTest/stage.sh run rM4b_wave_dump.cs rM4bWaveDump.Run
/// </summary>
public static class rM4bWaveDump
{
    private const string ArgPath = "Tools/PlayTest/rM4b_wave_dump_arg.txt";

    public static string Run()
    {
        string[] args = System.IO.File.ReadAllText(ArgPath).Split(new[] { ' ', '\n', '\r' }, System.StringSplitOptions.RemoveEmptyEntries);
        var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>($"Assets/_Project/Data/Levels/Level_{args[0]}.asset");
        var catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>("Assets/_Project/Data/Levels/CampaignCatalog.asset");
        WaveDefinition[] waves = level.GetWaves(catalog.Difficulties[int.Parse(args[1])]);
        var report = new StringBuilder();
        if (args.Length == 2)
        {
            // No wave named: the health multiplier of every wave, in one line.
            foreach (WaveDefinition each in waves)
            {
                report.Append(each.HealthMultiplier.ToString("0.##")).Append(' ');
            }

            return report.ToString();
        }

        for (int a = 2; a < args.Length; a++)
        {
            WaveDefinition wave = waves[int.Parse(args[a]) - 1];
            report.Append("wave ").Append(args[a]).Append(" lean ").Append(wave.LeanPath).Append(" x").Append(wave.HealthMultiplier.ToString("0.###")).Append('\n');
            foreach (SpawnGroup group in wave.Groups)
            {
                report.Append("  ").Append(group.Enemy != null ? group.Enemy.name : "?").Append(" x").Append(group.Count).Append(" path ").Append(group.PathIndex)
                    .Append(" source ").Append(group.Source).Append(" delay ").Append(group.Delay.ToString("0.#")).Append('\n');
            }
        }

        return report.ToString();
    }
}
