import json, zipfile
from pathlib import Path
root = Path(__file__).parent
games = json.loads((root/'Website/data.js').read_text('utf8').strip()[12:-1])
sql = (root/'Database/setup.sql').read_text('utf8')
for g in games:
    game = g['id']
    assert g == json.loads((root/f'Demo/Resources/{game}.json').read_text('utf8'))
    nodes = g['nodes']
    seen = {0}
    for i,n in enumerate(nodes):
        assert i in seen
        for j,c in enumerate(n['choices']):
            assert i < c['next'] < len(nodes)
            if game == 'romance':
                assert c['next'] == (1 if i == 0 else 3)+j
            seen.add(c['next'])
            assert f"('{game}','1.0','{n['id']}','{c['id']}')" in sql
    assert sum(not n['choices'] for n in nodes)==2
for name in ('Demo','Plugin'):
    with zipfile.ZipFile(root/f'Website/{name}.zip') as z:
        for p in (root/name).rglob('*'):
            if p.is_file() and p.suffix!='.meta':
                assert z.read(p.relative_to(root).as_posix()).decode().splitlines()==p.read_text('utf8').splitlines()
print('Profiles, seeds, routes and ZIPs OK')

