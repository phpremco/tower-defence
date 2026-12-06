# S5 round M7b-1c: reads Logs/rM7b1c/called_*.txt: for every creature that came after the boss, where it came out, where it
# first stood on the road, whether it stood at each gate of that road before it was past it, and how near the base it came.
#   python Tools/PlayTest/rM7b1c_called.py <file> [detail]
import sys, math
roads, gates, frames, life, order = {}, [], [], {}, []
for line in open(sys.argv[1]):
    p = line.split()
    if p[0] == 'LEVEL': print(p[1])
    elif p[0] == 'ROAD': v = list(map(float, p[2:])); roads[int(p[1])] = list(zip(v[::2], v[1::2]))
    elif p[0] == 'GATE': gates.append((float(p[1]), float(p[2])))
    elif p[0] == 'F': frames.append(p)
    elif p[0] == 'C':
        f, key = int(p[1]), p[2]
        row = dict(f=f, name=p[3], x=float(p[4]), z=float(p[5]), road=p[7] == '1', prog=float(p[9]), left=float(p[11]), next=(float(p[13]), float(p[14])), fly=p[16] == '1')
        lives = life.setdefault(key, [])
        if not lives or f - lives[-1][-1]['f'] > 5 or row['left'] > lives[-1][-1]['left'] + 3:
            lives.append([]); order.append(lives[-1])
        lives[-1].append(row)
def project(road, x, z):
    best, at, walked = 1e9, 0, 0
    for a, b in zip(road, road[1:]):
        l = math.dist(a, b); t = max(0, min(1, ((x - a[0]) * (b[0] - a[0]) + (z - a[1]) * (b[1] - a[1])) / l / l))
        d = math.dist((x, z), (a[0] + t * (b[0] - a[0]), a[1] + t * (b[1] - a[1])))
        if d < best - 1e-3: best, at = d, walked + t * l
        walked += l
    return best, at, walked
on = {r: sorted(project(road, *g)[1] for g in gates if project(road, *g)[0] < 1.2) for r, road in roads.items()}
print('gates (road: progress)', {r: [round(x, 1) for x in g] for r, g in on.items()}, ' main road length', round(project(roads[0], 0, 0)[2], 1))
last = frames[-1]
boss = {int(f[1]): f for f in frames}
past, walkers = 0, 0
sites = {}
for rows in order:
    first = rows[0]
    if first['f'] <= 5 or first['fly']: continue
    walkers += 1
    joined = next((r for r in rows if r['road']), None)
    # Where it goes for good: off the road until its first road cell that its own route is on (the route's remaining length fits the road).
    road, line = min(((r, roads[r]) for r in roads), key=lambda i: abs(project(i[1], rows[-1]['x'], rows[-1]['z'])[0]) if rows[-1]['road'] else project(i[1], *rows[-1]['next'])[0])
    length = project(line, 0, 0)[2]
    at_first = project(line, first['x'], first['z'])
    fits = next((r for r in rows if project(line, r['x'], r['z'])[0] < 1.1 and abs(length - project(line, r['x'], r['z'])[1] - r['left']) < 2.0), None)
    start = project(line, fits['x'], fits['z'])[1] if fits else None
    end = length - min(r['left'] for r in rows)
    # Gates behind the boss when it called are no concern: where it stood on that road, or 0 while it had yet to join one.
    b0 = boss[first['f']]
    mine = float(b0[13]) if b0[15] == 'False' else (project(line, float(b0[10]), float(b0[11]))[1] if project(line, float(b0[10]), float(b0[11]))[0] < 1.2 else 0)
    skipped = []
    for g in on[road]:
        spot = min(gates, key=lambda q: abs(project(line, *q)[1] - g) + project(line, *q)[0])
        stood = any(math.dist((r['x'], r['z']), spot) < 2.0 for r in rows)
        if end > g + 1 and not stood and g > mine: skipped.append(round(g, 1))
    off = sum(1 for r in rows if not r['road'])
    if skipped: past += 1
    near = min(math.dist((r['x'], r['z']), line[-1]) for r in rows)
    b = boss[first['f']]
    key = (first['f'], first['name'])
    sites.setdefault(key, []).append((first, start, end, skipped, off, near, rows, b, road))
for (f, name), all_ in sorted(sites.items()):
    first, start, end, skipped, off, near, rows, b, road = all_[0]
    print(f"frame {f} {len(all_)} x {name}; boss {b[8+1]} at ({b[10]},{b[11]}) prog {b[13]} directed {b[15]}; gates {b[7]}")
    for first, start, end, skipped, off, near, rows, b, road in all_:
        print(f"   out at ({first['x']},{first['z']}) next ({first['next'][0]},{first['next'][1]}) prog {first['prog']} left {first['left']}; on road {road} from {None if start is None else round(start, 1)}; off-road {off * 0.1:.1f} s; furthest {round(end, 1)}; gates never stood at but passed {skipped}; nearest to the base {near:.1f}; seen until frame {rows[-1]['f']}" if len(sys.argv) > 2 else
              f"   out ({first['x']:.1f},{first['z']:.1f}) -> on road {road} at {None if start is None else round(start, 1)}, off-road {off * 0.1:.1f} s, got to {end:.1f}, gates skipped {skipped}, nearest base {near:.1f}, until frame {rows[-1]['f']}")
print(f"walkers that came after the boss: {walkers}; past a gate without standing at it: {past}; base {frames[0][5]} -> {last[5]}; gate health {frames[0][7]} -> {last[7]}; last frame {last[1]}")
