"""S5 round A: the spawn groups of one wave from a level's wave asset. python -I rA_dump_wave.py C1_07 <difficulty 0-3> <wave>"""
import re, glob, os, sys
key, diff, number = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
names = {}
for f in glob.glob('Assets/_Project/Data/Enemies/*.asset.meta'):
    names[re.search(r'guid: (\w+)', open(f).read()).group(1)] = os.path.basename(f)[:-11]
s = open('Assets/_Project/Data/Waves/Waves_%s.asset' % key).read()
d = s.split('  - Difficulty:')[1:][diff]
w = d.split('    - _startDelay:')[1:][number - 1]
print(key, 'difficulty', diff, 'wave', number, 'start delay', w.split('\n')[0].strip(), 'health', re.search(r'_healthMultiplier: ([\d.]+)', w).group(1))
for g in w.split('      - Enemy:')[1:]:
    f = dict(re.findall(r'(\w+): ([-\d.]+)', g))
    print('  %-12s x%-3s every %-5s delay %-6s stagger %-5s path %s source %s nest %s' % (names.get(re.search(r'guid: (\w+)', g).group(1)), f.get('Count'), f.get('Interval'), f.get('Delay'), f.get('Stagger'), f.get('PathIndex'), f.get('Source'), f.get('Nest')))
