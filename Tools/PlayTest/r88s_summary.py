#!/usr/bin/env python3
"""Round 88s: a pressure records file as one line per cell: the sensible rung and the best searched strategy
(most seeds won at x1, then most over the ladder, then most base kept), seeds won per multiple, and the base left
of each x1 run as a share of the base's maximum (a lost run shows the wave it fell in).

    python -I Tools/PlayTest/r88s_summary.py <records> [<records> ...]
"""
import collections
import sys

NAMES = ["Easy", "Medium", "Hard", "Psycho"]
runs = collections.defaultdict(list)
for path in sys.argv[1:]:
    for line in open(path, encoding="utf-8"):
        f = line.rstrip("\n").split("|")
        if f[0] == "prun":
            runs[(f[1], int(f[2]), f[3])].append((float(f[5]), int(f[4]), f[6] == "won", int(f[7]), float(f[9]), float(f[10])))


def row(cell):
    rs = runs[cell]
    multiples = sorted({r[0] for r in rs})
    wins = [sum(1 for r in rs if r[0] == m and r[2]) for m in multiples]
    at = sorted((r for r in rs if r[0] == 1.0), key=lambda r: r[1])
    detail = " ".join(("%d%%" % round(100 * r[4] / r[5])) if r[2] else ("w%d" % r[3]) for r in at)
    won1 = sum(1 for r in at if r[2])
    kept = sum(r[4] / r[5] for r in at if r[2])
    return wins, detail, (won1, sum(wins), kept), len(at), multiples


for level in sorted({k[0] for k in runs}):
    print("== " + level)
    for d in range(4):
        rungs = sorted(k[2] for k in runs if k[0] == level and k[1] == d)
        if not rungs:
            continue
        strategies = [r for r in rungs if r != "sensible"]
        parts = []
        if "sensible" in rungs:
            wins, detail, _, n, multiples = row((level, d, "sensible"))
            parts.append("sensible %s of %d (%s)" % ("/".join(map(str, wins)), n, detail))
        if strategies:
            best = max(strategies, key=lambda s: row((level, d, s))[2])
            wins, detail, _, n, multiples = row((level, d, best))
            winners = sum(1 for s in strategies if row((level, d, s))[2][0] * 2 >= row((level, d, s))[3])
            parts.append("best %s %s of %d (%s); %d of %d strategies win half their seeds" % (best, "/".join(map(str, wins)), n, detail, winners, len(strategies)))
        print("%-7s %s" % (NAMES[d], "  |  ".join(parts)))
    print("multiples: " + " ".join("x%g" % m for m in multiples))
