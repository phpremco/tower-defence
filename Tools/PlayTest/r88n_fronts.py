#!/usr/bin/env python3
"""Round 88n: one stored wave set of a split map, every wave: per difficulty the walkers and their health (body +
armour, as spawned; bosses left out) on the first road and on the second, the first road's share of that health, the
road the wave leans on, the flyers on the north / south flight route (paths 1 / 2) and the coins of the wave.

    python -I Tools/PlayTest/r88n_fronts.py <Waves_*.asset> [second road's path index, default 3] [difficulty name]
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
            n, hp, coins, air = {}, {}, 0.0, {}
            for g, c, p, s in re.findall(r"- Enemy: \{fileID: \d+, guid: (\w+), type: 2\}\n\s+Count: (\d+)\n\s+PathIndex: (\d+)\n\s+Source: (\d+)", w):
                health, armour, reward, boss, flies = stat(guid[g])
                count = int(c) if boss else max(1, math.ceil(int(c) * count_mult))
                coins += count * reward * income
                if boss or int(s) != 0:
                    continue
                if flies:
                    air[int(p)] = air.get(int(p), 0) + count
                    continue
                n[int(p)] = n.get(int(p), 0) + count
                hp[int(p)] = hp.get(int(p), 0) + count * (health + armour) * hm * health_mult
            rows.append((n, hp, coins, int(lean.group(1)) - 1 if lean else -1, air, bool(re.search(r'_airRaid: 1', w))))
        waves[name] = rows
    return waves


waves = read(sys.argv[1])
second = int(sys.argv[2]) if len(sys.argv) > 2 else 3
only = sys.argv[3] if len(sys.argv) > 3 else None
for name in DIFFICULTIES:
    if only and name != only:
        continue
    print("== %s: wave | first road n hp, second road n hp (first road's share of the health) | flyers north/south | coins" % name)
    for i, r in enumerate(waves.get(name, [])):
        total = max(1.0, r[1].get(0, 0) + r[1].get(second, 0))
        lean = "" if r[3] < 0 else " leans %s" % ("N" if r[3] == 0 else "S")
        air = "" if not r[4] else " air %d/%d" % (r[4].get(1, 0), r[4].get(2, 0))
        print("w%-2d N %3d %5.0f  S %3d %5.0f (N %2.0f%%) total %5.0f | coins %3.0f%s%s%s" % (i + 1, r[0].get(0, 0), r[1].get(0, 0), r[0].get(second, 0), r[1].get(second, 0), 100 * r[1].get(0, 0) / total, total, r[2], " raid" if r[5] else "", air, lean))
