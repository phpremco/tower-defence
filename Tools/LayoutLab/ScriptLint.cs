using System;
using System.Collections.Generic;
using System.Linq;
using Game.Balance;
using Game.Editor;
using Game.Levels;

namespace LayoutLab
{
    /// <summary>
    /// S5 draft: the rules of the rounds A to C4 that can be read off a level spec without the game, on the wave scripts
    /// of levels 11 to 20 (dotnet run --project Tools/LayoutLab -- lint). It composes no wave: counts, lengths, bosses,
    /// raids, kinds per wave, surprises against the map's nests, events and routes. A line that starts with "!" is a
    /// broken rule; the others are the level's summary.
    /// </summary>
    public static class ScriptLint
    {
        // WavePreview.Places in the game (the lab compiles no Game.Levels): eight since the S5 preview strip.
        private const int HudPlaces = 8;
        private const int FirstDraftLevel = 10;
        private const int RaidBeforeBoss = 3;
        private const float HardWalkersLeast = 1f;
        private const float HardWalkersMost = 1.3f;
        private const int Difficulties = 4;

        public static int Run()
        {
            int broken = 0;
            // The campaign's levels and, while they wait outside it, the drafted ones (levels 11 to 20).
            var all = new List<CampaignLevelSpec>(LevelSpecs.Crystal);
            all.AddRange(LevelSpecs.CrystalDrafted.Where(drafted => !all.Exists(l => l.Key == drafted.Key)));
            CampaignLevelSpec[] levels = all.ToArray();
            for (int i = FirstDraftLevel; i < levels.Length; i++)
            {
                var problems = new List<string>();
                CampaignLevelSpec spec = levels[i];
                WaveScriptSpec script = spec.Waves;
                Check(spec, script, problems);
                if (levels[i - 1].Waves.Waves == script.Waves)
                {
                    problems.Add($"as many waves as its neighbour {levels[i - 1].Key}");
                }

                Console.WriteLine($"{spec.Key} {spec.Name}: {script.Waves} waves, budget {script.Budget:0}-{script.FinalBudget:0}, bosses {string.Join(", ", script.Bosses.Select(b => $"{b.Enemy}@{b.Wave}{(b.MinDifficulty > 0 ? " from difficulty " + b.MinDifficulty : string.Empty)}"))}");
                Console.WriteLine($"  rhythm {script.Rhythm}");
                Console.WriteLine($"  kinds {string.Join(", ", Kinds(script))}; raids {string.Join(" ", script.AirWaves)} ({string.Join("/", script.AirWavesPerDifficulty)}); walkers {string.Join("/", script.WalkerShare)}; early boss {string.Join("/", script.EarlyBossShare)}");
                Console.WriteLine($"  events {string.Join(", ", spec.Events.Select(e => $"{e.Kind} {e.FromWave}-{e.ToWave}"))}; routes {string.Join(", ", spec.Routes.Select(r => $"road {r.Road} opens {string.Join("/", r.OpensAtWave)} closes {string.Join("/", r.ClosesAtWave)}"))}; start energy {string.Join("/", spec.StartEnergy)}; money {spec.Money}");
                foreach (string problem in problems)
                {
                    Console.WriteLine("  ! " + problem);
                }

                broken += problems.Count;
            }

            Console.WriteLine(broken == 0 ? "lint: every script keeps the rules" : $"lint: {broken} broken rule(s)");
            return broken;
        }

        private static List<string> Kinds(WaveScriptSpec script)
        {
            var kinds = script.Troops.Select(t => t.Enemy).Distinct().ToList();
            if (!string.IsNullOrEmpty(script.Flyer) && !kinds.Contains(script.Flyer))
            {
                kinds.Add(script.Flyer);
            }

            return kinds;
        }

        private static void Check(CampaignLevelSpec spec, WaveScriptSpec script, List<string> problems)
        {
            if (script.Rhythm.Length != script.Waves)
            {
                problems.Add($"the rhythm has {script.Rhythm.Length} letters for {script.Waves} waves");
            }

            if (script.Rhythm.Contains("RR"))
            {
                problems.Add("two rush waves in a row");
            }

            if (script.Rhythm.Any(c => c != 'P' && c != 'R' && c != 'H'))
            {
                problems.Add("a rhythm letter that is no P, R or H");
            }

            if (script.Key != spec.Key || spec.Layout.Key != spec.Key)
            {
                problems.Add("the keys of the level, its layout and its script differ");
            }

            int nests = spec.Layout.Nests.Sum(n => n.Count);
            float hard = script.WalkerShareFor(2);
            if (hard < HardWalkersLeast || hard > HardWalkersMost)
            {
                problems.Add($"Hard's walkers start at {hard}, the brief asks {HardWalkersLeast}-{HardWalkersMost}");
            }

            for (int d = 0; d < Difficulties; d++)
            {
                List<BossSpec> bosses = script.Bosses.Where(b => b.MinDifficulty <= d).ToList();
                if (bosses.Count > 2)
                {
                    problems.Add($"difficulty {d}: {bosses.Count} bosses, at most two (D8)");
                }

                if (!bosses.Any(b => b.Wave == script.Waves))
                {
                    problems.Add($"difficulty {d}: no boss on the last wave");
                }

                if (bosses.Count(b => b.Wave == script.Waves) > 1 || bosses.Select(b => b.Wave).Distinct().Count() != bosses.Count)
                {
                    problems.Add($"difficulty {d}: two bosses on one wave");
                }

                int raids = d < script.AirWavesPerDifficulty.Length ? script.AirWavesPerDifficulty[d] : 0;
                if (raids > script.AirWaves.Length)
                {
                    problems.Add($"difficulty {d} takes {raids} raids, the script lists {script.AirWaves.Length}");
                }

                var raidWaves = script.AirWaves.Take(raids).ToList();
                foreach (int wave in raidWaves)
                {
                    if (wave < 2 || wave >= script.Waves)
                    {
                        problems.Add($"difficulty {d}: a raid on wave {wave}");
                    }

                    foreach (BossSpec boss in bosses)
                    {
                        if (wave == boss.Wave)
                        {
                            problems.Add($"difficulty {d}: the raid of wave {wave} rides on a boss wave");
                        }
                        else if (boss.Wave < script.Waves && wave < boss.Wave && boss.Wave - wave <= RaidBeforeBoss - 1)
                        {
                            problems.Add($"difficulty {d}: the raid of wave {wave} comes less than {RaidBeforeBoss} waves before the boss of wave {boss.Wave}");
                        }
                    }

                    if (wave <= script.Rhythm.Length && script.Rhythm[wave - 1] == 'H')
                    {
                        problems.Add($"difficulty {d}: the raid of wave {wave} replaces a heavy wave (the wear rule: one wear source a wave)");
                    }

                    if (spec.Events.Any(e => e.Kind == LevelEventKind.Surge && e.FromWave <= wave && wave <= e.ToWave))
                    {
                        problems.Add($"difficulty {d}: the raid of wave {wave} falls in a surge");
                    }
                }

                if (raidWaves.Distinct().Count() != raidWaves.Count)
                {
                    problems.Add($"difficulty {d}: a wave is listed as a raid twice");
                }

                foreach (BossSpec boss in bosses)
                {
                    if (boss.Wave <= script.Rhythm.Length && script.Rhythm[boss.Wave - 1] == 'R')
                    {
                        problems.Add($"difficulty {d}: the boss of wave {boss.Wave} walks in on a rush wave");
                    }
                }

                // The kinds a wave lists: the troops that have joined, the Skyray on a raid or as a sprinkle after the
                // first raid, the boss, the teasers and the level's own surprise.
                for (int w = 1; w <= script.Waves; w++)
                {
                    var kinds = new HashSet<string>(script.Troops.Where(t => t.FirstWave <= w && (t.LastWave <= 0 || w <= t.LastWave) && t.MinDifficulty <= d && d <= t.MaxDifficulty).Select(t => t.Enemy));
                    bool raid = raidWaves.Contains(w);
                    bool sprinkle = d >= script.AirSprinkleFrom && raidWaves.Count > 0 && w > raidWaves.Min();
                    if (raid || sprinkle)
                    {
                        kinds.Add(script.Flyer);
                    }

                    foreach (BossSpec boss in bosses.Where(b => b.Wave == w))
                    {
                        kinds.Add(boss.Enemy);
                    }

                    foreach (TeaserSpec teaser in script.Teasers.Where(t => t.Wave == w))
                    {
                        kinds.Add(teaser.Enemy);
                    }

                    SurpriseSpec surprise = script.SurpriseFor(w, d);
                    if (surprise != null)
                    {
                        foreach (SurpriseEntrySpec entry in surprise.Entries)
                        {
                            kinds.Add(entry.Enemy);
                            if (entry.Kind == SpawnPointKind.Nest && (entry.Point < 1 || entry.Point > nests))
                            {
                                problems.Add($"wave {w}: a surprise out of nest {entry.Point}, the map has {nests}");
                            }

                            if (entry.Kind == SpawnPointKind.Path && entry.Point != 0 && !spec.Layout.HasSecondRoad)
                            {
                                problems.Add($"wave {w}: a surprise down path {entry.Point} on a map of one road");
                            }
                        }

                        if (surprise.Entries.Length > 0 && (raid || bosses.Any(b => b.Wave == w) || w == script.Waves))
                        {
                            problems.Add($"difficulty {d} wave {w}: a surprise on a raid, a boss wave or the last wave");
                        }
                    }

                    if (kinds.Count > HudPlaces)
                    {
                        problems.Add($"difficulty {d} wave {w} lists {kinds.Count} kinds ({string.Join(", ", kinds)}), the wave preview has {HudPlaces} places");
                    }

                    // A wave may only use a road that is open (RouteScheduleSpec), whatever the script's plan says.
                    foreach (RouteScheduleSpec route in spec.Routes)
                    {
                        RoadSpec roads = script.RoadsFor(w, d);
                        MainRoads used = roads != null ? roads.Roads : script.SplitFronts ? MainRoads.Both : MainRoads.First;
                        MainRoads flag = route.Road == 0 ? MainRoads.First : MainRoads.Second;
                        if (!route.OpenOn(w, d) && (used & flag) != 0)
                        {
                            problems.Add($"difficulty {d} wave {w} walks road {route.Road}, which is closed then");
                        }

                        if (!route.OpenOn(w, d) && surprise != null && surprise.Entries.Any(e => e.Kind == SpawnPointKind.Path && e.Point != 0) && route.Road == 1)
                        {
                            problems.Add($"difficulty {d} wave {w}: a surprise down the second road, which is closed then");
                        }
                    }
                }
            }

            foreach (TroopSpec troop in script.Troops)
            {
                if (troop.Source == WaveScripts.Nest && nests == 0)
                {
                    problems.Add($"{troop.Enemy} comes out of a nest and the map has none");
                }

                if (troop.Nest > nests)
                {
                    problems.Add($"{troop.Enemy} comes out of nest {troop.Nest}, the map has {nests}");
                }
            }

            foreach (LevelEvent e in spec.Events)
            {
                if (e.FromWave < 1 || e.FromWave > script.Waves || e.ToWave > script.Waves || (e.ToWave > 0 && e.ToWave < e.FromWave))
                {
                    problems.Add($"{e.Kind} spans waves {e.FromWave} to {e.ToWave} on a level of {script.Waves}");
                }

                foreach (UnityEngine.Vector2Int cell in e.Cells)
                {
                    if (cell.x < 0 || cell.y < 0 || cell.x >= spec.Layout.Width || cell.y >= spec.Layout.Height)
                    {
                        problems.Add($"{e.Kind}: cell ({cell.x},{cell.y}) lies off the map");
                    }
                }
            }

            foreach (StorySpec story in spec.Story)
            {
                if (story.Kind == "WaveStart" && (story.Wave < 1 || story.Wave > script.Waves))
                {
                    problems.Add($"{story.Dialogue} starts on wave {story.Wave}");
                }
            }

            if (script.SplitFronts != spec.Layout.HasSecondRoad)
            {
                problems.Add("SplitFronts and the map's second road disagree");
            }

            if (spec.StartEnergy.Length != Difficulties)
            {
                problems.Add("no start energy per difficulty");
            }

            if (spec.Look == null || spec.Look.Props.Length != 6 || spec.Look.Landmark == null)
            {
                problems.Add("the look lacks its six props or its landmark");
            }
        }
    }
}
