// Round 88j: the kill-zone ground of each gate group and the second line of a forward-defence spec. r88i_probe_arg.txt: the level asset name.
string key = System.IO.File.ReadAllText("Tools/PlayTest/r88i_probe_arg.txt").Trim().Replace("Level_", "");
Game.Balance.LayoutSpec spec = Game.Editor.LevelSpecs.ByKey(key).Layout;
var sb = new System.Text.StringBuilder();
for (int attempt = 0; attempt < 4; attempt++)
{
    Game.Balance.RoadLayout layout = Game.Balance.RoadGenerator.Build(spec, attempt);
    var walk = Game.Balance.LayoutGeometry.Walk(layout.Road);
    var main = new System.Collections.Generic.List<Game.Balance.Cell>();
    var second = new System.Collections.Generic.List<Game.Balance.Cell>();
    foreach (Game.Balance.Cell gate in layout.Gates) { (Game.Balance.LayoutGeometry.IndexOf(walk, gate) >= 0 ? main : second).Add(gate); }
    sb.Append("attempt ").Append(attempt).Append(": main zone ").Append(Game.Balance.LayoutChecks.KillZoneGround(layout, main)).Append(", second zone ").Append(Game.Balance.LayoutChecks.KillZoneGround(layout, second))
      .Append(", second line ").Append(layout.SecondLine.Count + layout.EmergencySpots.Count).Append(", errors ").Append(string.Join("; ", Game.Balance.LayoutChecks.Check(layout, spec, Game.Editor.BalanceSheet.Rules))).Append(" | ");
}
return sb.ToString();
