#!/usr/bin/env python3
"""Checks setup.json against a list of his folder (listing.tsv: names and sizes, no contents), without Windows.
The pattern rules are the same as Builder.Pattern in src/Build.cs. Change both."""
import json, os, re, sys
here = os.path.dirname(os.path.abspath(__file__))
setup = json.load(open(os.path.join(here, '..', 'setup.json'), encoding='utf-8'))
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

def compiled(rule): return {r: [pattern(p) for p in rule[r]] for r in ('vodka', 'game') if r in rule}
never = [(r['why'], compiled(r)) for r in setup['never']]
mods = [(r['name'], compiled(r)) for r in setup['mods']]
keep = compiled(setup['keep'])
def fits(rule, root, path): return any(x.match(path) for x in rule.get(root, ()))
hand = {(h['from'], h['path'].lower()) for h in setup['hand']}

def place(path, root='vodka'):
    if (root, path.lower()) in hand: return 'hand', []
    for why, r in never:
        if fits(r, root, path): return 'never', [why]
    return 'take', [n for n, r in mods if fits(r, root, path)]

took, left, unknown, twice, used = {}, {}, [], [], set()
for line in open(os.path.join(here, 'listing.tsv'), encoding='utf-8'):
    if line.startswith('#') or not line.strip(): continue
    path, size = line.rstrip('\n').split('\t')
    kind, who = place(path)
    if kind == 'never': left[path] = who[0]
    elif kind == 'take':
        if not who: unknown.append(path)
        if len(who) > 1: twice.append((path, who))
        if who: took[path] = who[0]; used.add(who[0])
check(not unknown, 'every file has a mod or a reason %s' % unknown[:20])
check(not twice, 'no file belongs to two mods %s' % twice[:10])
idle = [n for n, _ in mods if n not in used and n != 'Truekeys']
check(not idle, 'every mod has files %s' % idle)

out = ['scripts/.data/drug_empire.json', 'scripts/.data/bhm.json', 'plugins/spotify_radio/soloist/data/credentials/api_key',
       'plugins/spotify_radio/soloist/data/cache/client_token', 'plugins/spotify_radio/soloist/data/settings/Users/x-user/prefs',
       'plugins/spotify_radio/soloist/cache/cache/ee/a.file', 'plugins/spotify_radio/soloist/client_id.txt', 'plugins/spotify_radio/soloist/data/.device_id',
       'mods/rpf/data.rpf', 'mods/WardrobeStudio.asi', 'mods/WardrobeStudio-setup-state.json', 'mods/WardrobeStudio-setup-backup/x/data.rpf',
       'mods/Homestead/homestead-ledger.tsv', 'mods/FightClub/record.ini', 'vise.log', 'mods/ViceHook-crash.txt', 'vise_core.dll.pre-vise.bak',
       'plugins/spotify_radio.ini.before-f9', 'scripts/vi_emotes.luau.hc-orig', 'hc_eye/eye-01.jpg', '_backups/HustleCity/x.luau', '.vise-install-manifest.json',
       'dlss/nvngx_dlss.dll', 'Total Pain R61/runtime/pcport_slowmo/__pycache__/a.pyc', 'data/7952987A/saves/a', 'plugins/modmee_world_072b3ff4.txt']
for p in out: check(place(p)[0] == 'never', 'left out: ' + p)
check(place('mods/WardrobeStudio.ini')[0] == 'hand', 'his Outfitters settings go to the by-hand folder')
for p in ['vodka.exe', 'vise.ini', 'vise_core.dll', 'mods/ViceHook.dll', 'plugins/drug-inv.asi', 'scripts/lib/drug_x.luau', 'plugins/modmee_people.txt',
          'plugins/spotify_radio/soloist/bin/soloist.exe', 'mods/carswap/marques_suv.carpatch', 'mods/Homestead/furnishings.tsv', 'cars/valoria-cars.json',
          'Total Pain R61/runtime/python/python312.zip', 'Total Pain R61/runtime/pcport_slowmo/total_pain_settings.json', 'mods/QuickArsenal.asi']:
    k, w = place(p); check(k == 'take' and len(w) == 1, 'taken: ' + p)
for p, want in (('truekeys.ini', 'take'), ('truekeys-run164.log', 'never'), ('data.rpf', 'never'), ('pack/wardrobe000/content.xml', 'never')):
    check(place(p, 'game')[0] == want, 'game folder: %s %s' % (p, want))
check(place('game_scarlett_master.exe', 'game') == ('take', []), 'the game itself is in no list')
check(fits(keep, 'vodka', 'plugins/modmee_saved/outfit_1.txt'), 'his saved looks never go over newer ones')

# The C# cannot be built here, so at least: nothing the old compiler does not know, and brackets that close.
src = os.path.join(here, '..', 'src')
for name in sorted(os.listdir(src)):
    raw = open(os.path.join(src, name), 'rb').read()
    check(all(c < 128 for c in raw), name + ': plain ASCII')
    t = raw.decode('ascii')
    t = re.sub(r'@"(?:[^"]|"")*"|"(?:\\.|[^"\\\n])*"|\'(?:\\.|[^\'\\\n])+\'|//[^\n]*|/\*.*?\*/', lambda m: '""' if m.group()[0] in '@"\'' else '', t, flags=re.S)
    new = [w for w, r in (('$""', r'\$"'), ('?.', r'\?\.'), ('nameof', r'\bnameof\b'), ('out var', r'\bout\s+(var|string|int|long|bool)\b'),
           ('=> member', r'\)\s*=>\s*[^;{]*;\s*\n\s*(public|static|private)'), ('property value', r'get;[^}]*}\s*='), ('local tuple', r'\(\s*(int|string)\s+\w+,\s*(int|string)\s+\w+\)\s*\w+\s*=')) if re.search(r, t)]
    check(not new, name + ': only C# 5 %s' % new)
    stack = []; good = True
    for c in t:
        if c in '([{': stack.append(c)
        elif c in ')]}':
            if not stack or stack.pop() != {')': '(', ']': '[', '}': '{'}[c]: good = False; break
    check(good and not stack, name + ': brackets close')
ps = open(os.path.join(here, '..', 'build.ps1'), 'rb').read()
check(all(c < 128 for c in ps), 'build.ps1: plain ASCII')
print('SETUP GOOD' if not bad else '%d FAILED' % len(bad))
sys.exit(1 if bad else 0)
