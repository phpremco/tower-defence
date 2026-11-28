#!/usr/bin/env python3
"""Round 88k: a pressure records file as a small table, one line per difficulty and rung:
per health multiple "wins/seeds (wave of each loss; base left of each win)".

    python -I Tools/PlayTest/r88k_table.py <records> [<records> ...]
"""
import collections
import sys

NAMES = ["Easy", "Medium", "Hard", "Psycho"]
cells = collections.defaultdict(list)
for path in sys.argv[1:]:
    for line in open(path, encoding="utf-8"):
        f = line.rstrip("\n").split("|")
        if f[0] != "prun":
            continue
        cells[(int(f[2]), f[3], float(f[5]))].append((int(f[4]), f[6], int(f[7]), float(f[9])))
multiples = sorted({k[2] for k in cells})
for d, rung in sorted({(k[0], k[1]) for k in cells}):
    parts = []
    for m in multiples:
        runs = sorted(cells.get((d, rung, m), []))
        if not runs:
            continue
        won = sum(1 for r in runs if r[1] == "won")
        detail = " ".join(("%d" % r[3]) if r[1] == "won" else ("w%d" % r[2]) for r in runs)
        parts.append("x%g %d/%d (%s)" % (m, won, len(runs), detail))
    print("%-7s %-10s %s" % (NAMES[d], rung, "  ".join(parts)))
