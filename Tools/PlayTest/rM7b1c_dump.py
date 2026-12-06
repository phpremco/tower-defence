# S5 M7b-1c: compares two files of rM7b1c_dump.cs: per level the Easy raid floor, the money and the pressures that moved.
#   python Tools/PlayTest/rM7b1c_dump.py <before> <after>
import re, sys
from collections import defaultdict
def load(path):
    rows, floors = {}, {}
    for line in open(path):
        if line.startswith('FLOOR'): _, k, v = line.split(); floors[k] = int(v); continue
        m = re.match(r'(\S+) d(\d) l(\d) w(\d+) money (\d+) g(\S+) a(\S+) \[(.*)\]', line)
        rows[(m[1], int(m[2]), int(m[3]), int(m[4]))] = (int(m[5]), float(m[6]), float(m[7]), m[8])
    return rows, floors
a, fa = load(sys.argv[1]); b, fb = load(sys.argv[2])
assert a.keys() == b.keys()
print('Easy raid floors that moved:', {k: (fa[k], fb[k]) for k in fa if fa[k] != fb[k]} or 'none')
levels = sorted({k[0] for k in a})
print('level  | waves whose reading moved | last-wave money E/M/H/P before -> after (lens 0) | money moved min..max | ground pressure ratio min..max | air')
for level in levels:
    keys = [k for k in a if k[0] == level]
    moved = [k for k in keys if abs(a[k][1] - b[k][1]) > 1e-4 or abs(a[k][2] - b[k][2]) > 1e-4]
    n = max(k[3] for k in keys)
    money = [b[k][0] - a[k][0] for k in keys]
    ends = ' '.join(f"{a[(level, d, 0, n)][0]}->{b[(level, d, 0, n)][0]}" for d in range(4))
    ratio = [(b[k][1] / a[k][1], k) for k in keys if a[k][1] > 0.05 and b[k][1] > 0]
    air = [(b[k][2] / a[k][2], k) for k in keys if a[k][2] > 0.05 and b[k][2] > 0]
    show = lambda r: f"{min(r)[0]:.2f} (d{min(r)[1][1]} w{min(r)[1][3]}) .. {max(r)[0]:.2f} (d{max(r)[1][1]} w{max(r)[1][3]})" if r else '-'
    print(f"{level} | {len(moved)} of {len(keys)} | {ends} | {min(money)}..{max(money)} | {show(ratio)} | {show(air)}")
