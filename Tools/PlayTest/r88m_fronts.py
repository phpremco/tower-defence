#!/usr/bin/env python3
"""Round 88m: two stored wave sets of a split map side by side, per difficulty and wave the walkers and their health
(body + armour, as spawned; bosses left out) on the first road and on the second, and the coins of the wave.
Only the waves that differ are printed.

    python -I Tools/PlayTest/r88m_fronts.py <before Waves_*.asset> <after Waves_*.asset> [second road's path index, default 3]
"""
import glob, math, re, sys

ROOT = "Assets/_Project/Data"
DIFFICULTIES = {"Easy": (0.9, 0.68, 0.8), "Medium": (1.0, 1.0, 0.95), "Hard": (1.3, 1.15, 1.1), "Psycho": (1.65, 1.65, 1.1)}
guid = {}
for f in glob.glob(ROOT + "/**/*.asset.meta", recursive=True):
    guid[re.search(r"guid: (\w+)", open(f).read()).group(1)] = f[:-5]


def stat(path):
    t = open(path).read()
    g = lambda k: float(re.search(r"_" + k + r": (\S+)", t).group(1))
    return g("maxHealth"), g("armor"), g("reward"), int(g("isBoss")), int(g("flies")) if "_flies" in t else 0


def read(path):
    waves = {}
    for block in re.split(r"\n  - Difficulty: ", open(path).read())[1:]:
        name = next(n for n in DIFFICULTIES if n in guid[re.search(r"guid: (\w+)", block).group(1)])
        count_mult, health_mult, income = DIFFICULTIES[name]
        rows = []
        for w in re.split(r"\n    - _startDelay: ", block)[1:]:
            hm = float(re.search(r"_healthMultiplier: (\S+)", w).group(1))
            lean = re.search(r"_leanRoad: (\d+)", w)
            n, hp, coins = {}, {}, 0.0
            for g, c, p, s in re.findall(r"- Enemy: \{fileID: \d+, guid: (\w+), type: 2\}\n\s+Count: (\d+)\n\s+PathIndex: (\d+)\n\s+Source: (\d+)", w):
                health, armour, reward, boss, _ = stat(guid[g])
                count = int(c) if boss else max(1, math.ceil(int(c) * count_mult))
                coins += count * reward * income
                if boss or int(s) != 0:
                    continue
                n[int(p)] = n.get(int(p), 0) + count
                hp[int(p)] = hp.get(int(p), 0) + count * (health + armour) * hm * health_mult
            rows.append((n, hp, coins, int(lean.group(1)) - 1 if lean else -1))
        waves[name] = rows
    return waves


before, after = read(sys.argv[1]), read(sys.argv[2])
second = int(sys.argv[3]) if len(sys.argv) > 3 else 3
for name in DIFFICULTIES:
    print("== %s: wave | before: first road n hp, second road n hp (first road's share of the health) -> after | coins" % name)
    for i, (a, b) in enumerate(zip(before.get(name, []), after.get(name, []))):
        if a[0] == b[0] and abs(sum(a[1].values()) - sum(b[1].values())) < 1:
            continue
        def side(r):
            total = max(1.0, r[1].get(0, 0) + r[1].get(second, 0))
            return "N %3d %5.0f  S %3d %5.0f (N %2.0f%%)" % (r[0].get(0, 0), r[1].get(0, 0), r[0].get(second, 0), r[1].get(second, 0), 100 * r[1].get(0, 0) / total)
        lean = "" if b[3] < 0 else " leans on the %s road" % ("first" if b[3] == 0 else "second")
        print("w%-2d %s -> %s | coins %3.0f -> %3.0f%s" % (i + 1, side(a), side(b), a[2], b[2], lean))
