using Game.Editor;
using Game.Levels;
using UnityEditor;

/// <summary>
/// Round 88h: start money as the compensation of a level's map (Docs/WAVE_GRAMMAR.md, "The level ladder").
/// Features: writes Tools/PlayTest/start_money_features.txt, per campaign level and difficulty the three map and script
///           features of the estimate, the shared rule's sum, the estimate and the sum the level starts on. The solver
///           and the fit (Tools/PlayTest/start_money.py) read it.
/// Run: bash Tools/PlayTest/stage.sh run Round88hStartMoney.cs Round88hStartMoney.Features
/// The sums themselves are written by Round88eStartMoney.Set from Tools/PlayTest/r88e_start_money_arg.txt.
/// </summary>
public static class Round88hStartMoney
{
    private const string CatalogPath = "Assets/_Project/Data/Levels/CampaignCatalog.asset";

    public static string Features() => StartMoneyEstimator.Report(AssetDatabase.LoadAssetAtPath<CampaignCatalog>(CatalogPath));
}
