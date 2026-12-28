#!/usr/bin/env python3
"""Checks the lists, the guide and the patch maker without Windows. The pattern rules are the same as Builder.Pattern in src/Build.cs. Change both."""
import json, os, re, subprocess, sys
here = os.path.dirname(os.path.abspath(__file__)); up = os.path.join(here, '..')
sys.path.insert(0, up)
import make_patch
rd = lambda n: open(os.path.join(up, n), encoding='utf-8').read()
pack, links, changes, local = (json.loads(rd(n)) for n in ('pack.json', 'links.json', 'changes.json', 'local-backup/backup.json'))
bad = []

def check(good, what):
    print(('ok    ' if good else 'FAIL  ') + what)
    if not good: bad.append(what)

def pattern(p):
    head = '^'
    if p.startswith('/'): p = p[1:]
    elif '/' not in p: head = '^(?:.*/)?'
    out, i = head, 0
    while i < len(p):
        if p[i] != '*': out += re.escape(p[i])
        elif p[i:i+3] == '**/': out += '(?:.*/)?'; i += 2
        elif p[i:i+2] == '**': out += '.*'; i += 1
        else: out += '[^/]*'
        i += 1
    return re.compile(out + '$', re.I)
fits = lambda ps, path: any(pattern(p).match(path) for p in ps)

# 1. what may be packed is what docs/MODS.md gives a clear yes
rows = {}
for l in rd('../docs/MODS.md').split('\n'):
    c = [x.strip() for x in l.split('|')[1:-1]]
    if len(c) == 7 and c[0].startswith('**'): rows[c[0].strip('* -').lower()] = c[6].replace('*', '')
def row(name):
    n = name.lower()
    for k in rows:
        if k == n or k in n or n.split(' (')[0] in k: return rows[k]
for m in pack['mods']:
    r = row({'outfit-bag': 'the outfit bag', 'hustlecity': 'hustlecity'}.get(m['id'], m['name']))
    check(bool(r) and r.startswith('Yes'), 'may be shared: %s (%s)' % (m['name'], r))
    check(bool(m['licence'] and m['proof'] and m['version'] and (m['url'].startswith('https://') or m['id'] == 'hustlecity')), 'licence, proof, version, page: ' + m['name'])
names = {m['name'] for m in pack['mods']}
check(not names & {l['name'] for l in links['links']}, 'nothing is packed and linked at once')
seen = names | {l['name'] for l in links['links']}
lost = [k for k in rows if not any(k in s.lower() or s.lower().split(' (')[0] in k for s in seen) and k not in ('- the rivals who remember you', 'the rivals who remember you', 'the police stops', 'the police dog', 'the outfit bag', 'hustlecity speedo', 'vodka-carpacks')]
check(not lost, 'every mod of MODS.md is packed or linked %s' % lost)

# 2. nothing personal can be named
private = ['scripts/.data/drug_empire.json', 'scripts/lib/.data/x.json', 'vise.storage.json', 'plugins/spotify_radio/auth.json', 'plugins/spotify_radio/session.json',
    'plugins/spotify_radio/credentials/blob', 'plugins/spotify_radio/dump1.bin', 'plugins/spotify_radio/soloist/data/credentials/api_key', 'plugins/spotify_radio/soloist/client_id.txt',
    'plugins/modmee_character.txt', 'plugins/modmee_character_1.txt', 'plugins/modmee_saved/outfit_1.txt', 'plugins/modmee_original_jason.txt', 'plugins/modmee_world_1.txt', 'plugins/modmee_favorites.txt',
    'mods/Homestead/homestead-ledger.tsv', 'mods/FightClub/record.ini', 'mods/WorldOutfits.state', 'plugins/Kerosene/state.ini', 'plugins/Kerosene/settings.ini', 'mods/rpf/data.rpf',
    'vise.log', 'vise_old.dll', 'mods/carswap/x.carpatch', 'mods/WardrobeStudio.asi', 'hc_eye/eye-01.jpg', '_backups/x.dll', 'plugins/hc_eye.asi', 'scripts/eatme.luau', 'mods/fight_club.dll']
for p in private:
    can = [m['id'] for m in pack['mods'] if fits(m.get('files', []) + m.get('changed', []) + m.get('ifTheirs', []), p)]
    check(not can or fits(pack['never'], p), 'cannot be packed: %s %s' % (p, can))
for m in pack['mods']:
    check(not any(p.lower().endswith(('.ini', '.toml', '.json', '.txt', '**', '*')) for p in m.get('changed', [])), 'no settings file is taken from this PC: ' + m['name'])
    if 'GPL' in m['licence'] and not m.get('isItsOwnSource'): check(m.get('source', '').endswith('.zip'), 'the source has a name: ' + m['name'])
    for s in m.get('settings', []): check(not fits(m.get('changed', []), s['path']), 'settings come from the author, not from this PC: ' + s['path'])

# 3. the backup: everything but the Spotify login
roots = {r['root']: r for r in local['roots']}
never = lambda p: any(fits(n['files'], p) for n in roots['vodka']['never']) or any(p.startswith(s) for s in roots['vodka']['skipFolders'])
for p in private[:14]:
    if 'spotify' in p: check(never(p), 'backup leaves out: ' + p)
for p in ['scripts/.data/drug_empire.json', 'mods/FightClub/record.ini', 'mods/WorldOutfits.state', 'plugins/modmee_character_1.txt', 'plugins/modmee_saved/outfit_1.txt', 'plugins/Kerosene/state.ini', 'mods/Homestead/homestead-ledger.tsv']:
    check(not never(p) and fits(roots['vodka']['progress'], p), 'backup has as progress: ' + p)
for p in ['mods/rpf/data.rpf', 'mods/WardrobeStudio.asi', 'vise.ini', 'plugins/spotify_radio.asi', 'plugins/spotify_radio/soloist/bin/soloist.exe', 'truekeys.ini']:
    check(not never(p) and not fits(roots['vodka']['progress'], p), 'backup has as setup: ' + p)

# 4. patches hold nothing of the original
a = ''.join('local line_%d = theirs(%d) -- their own words number %d\r\n' % (i, i * 7, i) for i in range(300))
b = a.replace('theirs(700)', 'ours(1)').replace('local line_5 =', 'local five =') + 'our own ending\r\n'
p = make_patch.make(a, b)
text = [x for x in p['put'] if isinstance(x, str)]
check(make_patch.apply(a, p) == make_patch.norm(b), 'patch: comes out right')
check(make_patch.apply(a + 'x', p) is None, 'patch: refuses another version')
check(not any(t[i:i+make_patch.K] in make_patch.norm(a) for t in text for i in range(max(0, len(t) - make_patch.K + 1))), 'patch: no stretch of the original in it')
moved = make_patch.make(a, a.split('\r\n')[9] + '\r\n' + a)
check(sum(len(x) for x in moved['put'] if isinstance(x, str)) < 5, 'patch: a line that only moved is a place, not text')
check('sam' not in make_patch.without_names(a, a + 'x = 1 -- Sam: "no"\n', ['Sam']).lower(), 'patch: names go out of our notes')

import name_changes
theirs = '[foot]\nC = LOOK  # looks\nX = A\n[car]\nG = HORN\n'
mine = '[foot]\n# a note\nC = SHOULDER\nX = A\nBackslash = CAM\n[car]\n'
want = [('foot', 'C = LOOK', 'C = SHOULDER'), ('foot', '', 'Backslash = CAM'), ('car', 'G = HORN', '')]
check(sorted((c['section'], c['was'], c['becomes']) for c in name_changes.draft(theirs, mine)) == sorted(want), 'keys: the draft names what differs')
check(all(c['why'] == '' for c in name_changes.draft(theirs, mine)), 'keys: every reason still has to be written')

# 5. guide, and code nobody can compile here
check(subprocess.run([sys.executable, '-I', os.path.join(up, 'make_setup.py'), '--check']).returncode == 0, 'docs/SETUP.md fits the lists')
for name in sorted(os.listdir(os.path.join(up, 'src'))):
    raw = open(os.path.join(up, 'src', name), 'rb').read()
    check(all(c < 128 for c in raw), name + ': plain ASCII')
    t = re.sub(r'@"(?:[^"]|"")*"|"(?:\\.|[^"\\\n])*"|\'(?:\\.|[^\'\\\n])+\'|//[^\n]*|/\*.*?\*/', lambda m: '""' if m.group()[0] in '@"\'' else '', raw.decode('ascii'), flags=re.S)
    new = [r for r in (r'\$"', r'\?\.', r'\bnameof\b', r'\bout\s+(var|string|int|long|bool)\s+\w+\s*[,)](?!\s*\{)', r'\)\s*=>', r'get;[^}]*}\s*=', r'\busing\s+static\b') if re.search(r, t)]
    check(not new, name + ': only C# 5 %s' % new)
    stack, good = [], True
    for c in t:
        if c in '([{': stack.append(c)
        elif c in ')]}' and (not stack or stack.pop() != {')': '(', ']': '[', '}': '{'}[c]): good = False; break
    check(good and not stack, name + ': brackets close')
for n in ('build.ps1', 'common.ps1', 'local-backup/backup.ps1'): check(rd(n).isascii(), n + ': plain ASCII')
print('LISTS GOOD' if not bad else '%d FAILED' % len(bad))
sys.exit(1 if bad else 0)
