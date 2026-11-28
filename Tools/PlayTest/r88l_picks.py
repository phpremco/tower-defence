#!/usr/bin/env python3
"""Round 88l: the picks lines of the levels rebuilt this round, from one-multiple batches (x1, seeds 1 and 2).

    python -I Tools/PlayTest/r88l_picks.py Level_C1_04=recA,recB Level_C1_05=recC ... [--write]

Per level and difficulty the LAST records file that holds the cell wins (a later batch is a later data state); the
pick is the searched strategy with the most seeds won, then the most base kept. Stars are the base kept in thirds
(a whole base 3), not the game's own star rule: these lines are a one-multiple reading, see the file's comment.
With --write the level's lines in Tools/PlayTest/skilled_picks.txt are replaced.
"""
import collections
import sys

args = [a for a in sys.argv[1:] if a != "--write"]
out = []
for arg in args:
    level, files = arg.split("=")
    cells = {}
    for path in files.split(","):
        seen = collections.defaultdict(list)
        for line in open(path, encoding="utf-8"):
            f = line.rstrip("\n").split("|")
            if f[0] == "prun" and f[1] == level and float(f[5]) == 1.0:
                seen[(int(f[2]), f[3])].append((f[6] == "won", float(f[9]) / max(1.0, float(f[10]))))
        for d in {k[0] for k in seen}:
            cells[d] = {k[1]: v for k, v in seen.items() if k[0] == d}
    for d in sorted(cells):
        strategies = {k: v for k, v in cells[d].items() if k.startswith("strategy")}
        if not strategies:
            continue
        def score(item):
            runs = item[1]
            return (sum(1 for r in runs if r[0]), sum(r[1] for r in runs if r[0]))
        name, runs = max(sorted(strategies.items()), key=score)
        won, kept = score((name, runs))
        stars = sum(max(1, min(3, int(r[1] * 3 + 0.5))) for r in runs if r[0])
        out.append("pick|%s|%d|%s_%d_%s|%d/%d|%.4f|%d|%d|%s|%d" % (level, d, level, d, name, won, len(runs), kept, stars, len(strategies), "1.00" if won else "<1.00", won))
print("\n".join(out))
if "--write" in sys.argv:
    path = "Tools/PlayTest/skilled_picks.txt"
    lines = open(path, encoding="utf-8").read().split("\n")
    levels = {o.split("|")[1] for o in out}
    kept = [l for l in lines if not (l.startswith("pick|") and l.split("|")[1] in levels)]
    while kept and kept[-1] == "":
        kept.pop()
    open(path, "w", encoding="utf-8", newline="\n").write("\n".join(kept + out) + "\n")
