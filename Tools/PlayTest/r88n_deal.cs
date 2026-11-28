// Round 88n: how a wave of a split map is dealt, from the script (before the difficulty's head count): per group the
// creature, its count, its path and its threat, then the threat per road against the lean's share.
// Tools/PlayTest/r88n_deal_arg.txt: "<LevelKey> <difficulty 0-3> <wave>[,<wave>...]", e.g. "C1_03 2 7,9,13".
string[] arg = System.IO.File.ReadAllText("Tools/PlayTest/r88n_deal_arg.txt").Trim().Split(' ');
var loaded = Game.Editor.BalanceStages.Load(true);
var model = loaded.Model;
int index = model.IndexOf(arg[0]);
var script = Game.Editor.WaveScripts.ByKey(arg[0]);
model.BuildWaves(index, script, out _);
int d = int.Parse(arg[1]);
int second = model.Facts[index].SecondRoad;
var sb = new System.Text.StringBuilder();
foreach (string w in arg[2].Split(','))
{
    int number = int.Parse(w);
    var wave = Game.Balance.WaveComposer.Compose(script, model.Enemies, d, number, 1f, second, model.Rules);
    var lean = Game.Balance.WaveGrammar.LeanOn(script, d, number, second, model.Rules);
    var raid = Game.Balance.WaveGrammar.RaidGroundLean(script, d, number, second, model.Rules);
    if (raid.Leans) lean = raid;
    float first = 0f, other = 0f;
    sb.Append("wave ").Append(number).Append(" pattern ").Append(wave.Pattern).Append(" lean lane ").Append(lean.Lane).Append(" share ").Append(lean.Share.ToString("0.00")).Append('\n');
    foreach (var g in wave.Groups)
    {
        float threat = g.Count * Game.Balance.Threat.Of(g.Enemy, model.Rules);
        sb.Append("  ").Append(g.Enemy.Id).Append(" x").Append(g.Count).Append(" path ").Append(g.Path).Append(" src ").Append(g.Source).Append(" threat ").Append(threat.ToString("0.0")).Append(" t+").Append((g.Delay + g.Stagger).ToString("0.0")).Append('\n');
        if (g.Enemy.Flies || g.Enemy.IsBoss || g.Source != 0) continue;
        if (g.Path == second) other += threat; else first += threat;
    }
    sb.Append("  threat first road ").Append(first.ToString("0.0")).Append(", second road ").Append(other.ToString("0.0")).Append(": first road's share ").Append((first / System.Math.Max(0.01f, first + other)).ToString("0.00")).Append('\n');
}
return sb.ToString();
