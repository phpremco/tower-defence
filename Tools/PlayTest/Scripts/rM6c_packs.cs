using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Game.Balance;
using Game.Editor;

/// <summary>
/// S5 M6c: which pack size of a troop lets every leaning wave of a level be dealt by its share (Round88mTests'
/// two readings, on the composed waves): the dealt threat within the slack of the lean's share on a wave of twenty
/// bodies or more and over half on every wave, and the heavy road's bar (health plus armour after the difficulty's
/// head count) at 0.9 of the other road's or more. Tools/PlayTest/rM6c_packs_arg.txt: "C1_20 Skitter 4 5 6 7 8".
/// Run: bash Tools/PlayTest/stage.sh run rM6c_packs.cs rM6cPacks.Run
/// </summary>
public static class rM6cPacks
{
    private const float ShareSlack = 0.08f;
    private const float WeightSlack = 0.9f;

    public static string Run()
    {
        string[] args = System.IO.File.ReadAllText("Tools/PlayTest/rM6c_packs_arg.txt").Trim().Split(' ');
        BalanceStages.Loaded loaded = BalanceStages.Load(true);
        CampaignModel model = loaded.Model;
        string key = args[0];
        WaveScriptSpec script = WaveScripts.ByKey(key);
        int index = model.IndexOf(key);
        model.BuildWaves(index, script, out _);
        int secondRoad = model.Facts[index].SecondRoad;
        // "Enemy=pack" (or "Enemy#n=pack" for the n-th troop of that enemy) holds another troop's pack for the whole scan.
        var held = new List<(TroopSpec Troop, int Pack)>();
        var free = new List<string>();
        for (int a = 1; a < args.Length; a++)
        {
            int eq = args[a].IndexOf('=');
            if (eq < 0)
            {
                free.Add(args[a]);
                continue;
            }

            string name = args[a].Substring(0, eq);
            int nth = 0;
            int hash = name.IndexOf('#');
            if (hash >= 0)
            {
                nth = int.Parse(name.Substring(hash + 1));
                name = name.Substring(0, hash);
            }

            TroopSpec[] same = Array.FindAll(script.Troops, t => t.Enemy == name);
            held.Add((same[nth], same[nth].Pack));
            // A held value with a point is the troop's weight (not put back: a scan is one run of the script).
            string value = args[a].Substring(eq + 1);
            if (value.IndexOf('.') >= 0)
            {
                same[nth].Weight = float.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
            }
            else
            {
                same[nth].Pack = int.Parse(value);
            }
        }

        args = new[] { key }.Concat(free).ToArray();
        string first = args[1];
        int which = 0;
        if (first.IndexOf('#') >= 0)
        {
            which = int.Parse(first.Substring(first.IndexOf('#') + 1));
            first = first.Substring(0, first.IndexOf('#'));
            args[1] = first;
        }

        TroopSpec troop = Array.FindAll(script.Troops, t => t.Enemy == first)[which];
        int stored = troop.Pack;
        float storedWeight = troop.Weight;
        var report = new StringBuilder();
        try
        {
            for (int a = 2; a < args.Length; a++)
            {
                // A value with a point is the troop's weight, a whole number its pack.
                bool weight = args[a].IndexOf('.') >= 0;
                if (weight)
                {
                    troop.Weight = float.Parse(args[a], System.Globalization.CultureInfo.InvariantCulture);
                }
                else
                {
                    troop.Pack = int.Parse(args[a]);
                }

                var failures = new List<string>();
                for (int d = 0; d < 4; d++)
                {
                    for (int number = 1; number <= script.Waves; number++)
                    {
                        WaveLean raid = WaveGrammar.RaidGroundLean(script, d, number, secondRoad, model.Rules);
                        WaveLean lean = raid.Leans ? raid : WaveGrammar.LeanOn(script, d, number, secondRoad, model.Rules);
                        if (!lean.Leans)
                        {
                            continue;
                        }

                        WaveSpec wave = WaveComposer.Compose(script, model.Enemies, d, number, 1f, secondRoad, model.Rules);
                        int heavyPath = lean.Lane == 0 ? WaveComposer.Road : secondRoad;
                        float heavy = 0f;
                        float all = 0f;
                        float heavyBar = 0f;
                        float otherBar = 0f;
                        int bodies = 0;
                        foreach (GroupSpec group in wave.Groups)
                        {
                            if (group.Enemy == null || group.Enemy.Flies || group.Source != 0)
                            {
                                continue;
                            }

                            int walkers = group.Enemy.IsBoss ? group.Count : Math.Max(1, (int)Math.Ceiling(group.Count * model.Difficulties[d].Count));
                            float bar = walkers * (group.Enemy.Health + group.Enemy.Armor);
                            heavyBar += group.Path == heavyPath ? bar : 0f;
                            otherBar += group.Path == heavyPath ? 0f : bar;
                            if (group.Enemy.IsBoss)
                            {
                                continue;
                            }

                            float threat = group.Count * Threat.Of(group.Enemy, model.Rules);
                            all += threat;
                            heavy += group.Path == heavyPath ? threat : 0f;
                            bodies += group.Count;
                        }

                        bool ground = !raid.Leans;
                        if (ground && heavy * 2f <= all)
                        {
                            failures.Add($"d{d} w{number} half {heavy:0.0}/{all:0.0}");
                        }
                        else if (ground && bodies >= 20 && Math.Abs(heavy / all - lean.Share) > ShareSlack)
                        {
                            failures.Add($"d{d} w{number} share {heavy / all:0.00} for {lean.Share:0.00}");
                        }

                        if (heavyBar < otherBar * WeightSlack)
                        {
                            failures.Add($"d{d} w{number} bar {heavyBar:0}/{otherBar:0}");
                        }
                    }
                }

                report.Append($"{key} {args[1]} pack {troop.Pack} weight {troop.Weight:0.##}: {failures.Count} failure(s): {string.Join("; ", failures)}\n");
            }
        }
        finally
        {
            troop.Pack = stored;
            troop.Weight = storedWeight;
            foreach ((TroopSpec Troop, int Pack) hold in held)
            {
                hold.Troop.Pack = hold.Pack;
            }
        }

        return report.ToString();
    }
}
