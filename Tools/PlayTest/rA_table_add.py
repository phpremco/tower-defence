"""Adds 'key = text' lines to en.data.txt in ordinal key order (the order LocalisationTables writes), or replaces the
text of a key that is there. Usage: table_add.py <en.data.txt> <file with lines>"""
import sys
path, add = sys.argv[1], sys.argv[2]
raw = open(path, encoding='utf-8').read().split('\n')
header = [l for l in raw if l.startswith('#')]
table = {}
for l in raw:
    if l and not l.startswith('#'):
        k, v = l.split(' = ', 1)
        table[k] = v
n = 0
for l in open(add, encoding='utf-8').read().split('\n'):
    if ' = ' in l and not l.startswith('#'):
        k, v = l.split(' = ', 1)
        if table.get(k) != v:
            table[k] = v
            n += 1
keys = sorted(table, key=lambda k: k.encode('utf-16-be'))
open(path, 'w', encoding='utf-8', newline='\n').write('\n'.join(header + [k + ' = ' + table[k] for k in keys]) + '\n')
print(n, 'lines added or changed;', len(keys), 'keys')
