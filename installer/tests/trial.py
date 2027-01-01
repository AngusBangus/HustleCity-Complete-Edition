"""Clean-folder trial of the built installer, without a window: python trial.py <the exe> <a new folder> [vodka.exe]
Everything happens in made-up folders in that new folder. The last word is the program VODKA is known by there; left out, VODKA Continued's."""
import hashlib, json, os, subprocess, sys
exe, top = os.path.abspath(sys.argv[1]), os.path.abspath(sys.argv[2])
VODKA = sys.argv[3] if len(sys.argv) > 3 else 'vodka-continued.exe'
if os.path.exists(top): sys.exit('there already: ' + top)
V, G = top + '/VODKA', top + '/game'
def put(p, t):
    os.makedirs(os.path.dirname(p), exist_ok=True); open(p, 'wb').write(t.encode())
def pic(skip=('_backups',)):
    r = {}
    for root in (V, G):
        for d, ds, fs in os.walk(root):
            ds[:] = [x for x in ds if x not in skip]
            for f in fs:
                p = os.path.join(d, f); r[os.path.relpath(p, top).replace('\\', '/')] = hashlib.sha256(open(p, 'rb').read()).hexdigest()
    return r
bad = []
def check(ok, what):
    print(('ok    ' if ok else 'FAIL  ') + what)
    if not ok: bad.append(what)
n = [0]
def run(what, show=6, *more):
    n[0] += 1; log = '%s/%d-%s.log' % (top, n[0], what)
    c = subprocess.run([exe, '/' + what, '/vodka', V, '/game', G, '/log', log, *more], timeout=600).returncode
    t = open(log, encoding='utf-8-sig', errors='replace').read() if os.path.exists(log) else '(no log)'
    print('--- /%s: exit %d, %d lines' % (what, c, t.count('\n'))); print('\n'.join('    ' + l[:230] for l in t.strip().split('\n')[:show]))
    return c, t
put(V + '/' + VODKA, 'placeholder'); put(G + '/game_scarlett_master.exe', 'placeholder'); put(G + '/amd_fidelityfx_loader_xbox.dll', "the game's own loader, a placeholder")
put(G + '/other.dll', 'not ours'); put(V + '/scripts/mine.luau', '-- a script of the player')
first = pic()
c, t = run('install', 12); check(c != 0 and 'VISE' in t, 'without VISE: does not go in, and says so'); check(pic() == first, 'without VISE: nothing was changed')
put(V + '/vise_core.dll', 'placeholder'); put(V + '/xinput1_4.dll', 'placeholder'); put(V + '/vise-bundle.json', '{\r\n  "name": "VISE",\r\n  "version": "1.2.1"\r\n}\r\n')
for x in ('luau', 'menu', 'textures'): put(V + '/plugins/vise-%s.asi' % x, 'placeholder')
put(V + '/vise.ini', '; VISE\r\n[scripts]\r\nmax_scripts = 64\r\n')
c, t = run('check', 12)
c, t = run('install', 14); print('  (one VISE part missing: exit %d)' % c); check('vise-vfs.asi' in t, 'a VISE that is not whole is named')
if c == 0 or len(pic()) > 40: run('uninstall')
put(V + '/plugins/vise-vfs.asi', 'a text file of ours, only its name matters here')
before = pic()
c, t = run('install', 14); check(c == 0, 'with VODKA and VISE: goes in')
m = json.load(open(os.path.join(os.path.dirname(exe), 'manifest.json'), encoding='utf-8')); now = pic()
want = {(('VODKA' if f['root'] == 'vodka' else 'game') + '/' + f['path']): f for f in m['files'] if f['root'] != 'extra'}
check(all(now.get(k) == f['sha256'] for k, f in want.items()), 'every file of the list is there with its sum (%d)' % len(want))
check(now.get('game/amd_fidelityfx_loader_xbox_original.dll') == before['game/amd_fidelityfx_loader_xbox.dll'], "the game's own loader is kept under its other name")
extra = [k for k in now if k not in want and k not in before and k != 'game/amd_fidelityfx_loader_xbox_original.dll']
check(all(k.startswith('VODKA/Complete Edition/') for k in extra), 'nothing else is there: %s' % [k for k in extra if not k.startswith('VODKA/Complete Edition/')][:5])
c, t = run('check'); check(c == 0, 'check: good')
c, t = run('changes', 20); ini = open(V + '/vise.ini', encoding='utf-8').read(); check('enable_save_blob' in ini and 'max_scripts = 64' in ini, 'our VISE setting goes in beside what was there')
c, t = run('check'); check(c == 0, 'check after our small changes: good')
k = V + '/scripts/hc_wheel.luau'; print('  hc_wheel.luau there:', os.path.exists(k)); a = V + '/plugins/drug-inv.asi'
open(k, 'ab').write(b'-- somebody typed here\n'); os.rename(a, top + '/drug-inv.moved')
c, t = run('check'); check(c == 1 and 'drug-inv.asi' in t and 'hc_wheel.luau' in t, 'a changed and a missing file are both named')
c, t = run('install'); c, t = run('check'); check(c == 0, 'install again puts it right')
c, t = run('uninstall', 14); check(c == 0, 'uninstall: good'); after = pic()
check(after == before, 'uninstall: both folders are what they were before: %s' % [k for k in set(after) ^ set(before)][:6] + str([k for k in before if after.get(k) not in (None, before[k])][:6]))
# Pick what you want, in a VISE that is set to take fewer scripts than there are: above its number it loads none at all, the player's own included.
put(V + '/vise.ini', '; VISE\r\n[luau]\r\nmax_scripts = 5\r\nother = 1\r\n'); few = pic()
def scripts(): return len([k for k in pic() if k.startswith('VODKA/scripts/') and k.count('/') == 2 and k.endswith('.luau')])
def most(): return int([l for l in open(V + '/vise.ini', encoding='utf-8').read().split('\n') if l.startswith('max_scripts')][0].split('=')[1])
mine = {k for k, f in want.items() if f['mod'] == 'HustleCity'}
c, t = run('install', 14, '/pick', 'hustlecity'); now = pic()
check(c == 0 and all(k in now for k in mine) and not [k for k in want if k not in mine and k in now and k not in few], 'only HustleCity is picked: its %d files go in, no other mod' % len(mine))
check(scripts() > 5 and most() >= scripts() and 'other = 1' in open(V + '/vise.ini', encoding='utf-8').read(), 'vise.ini took 5 scripts, there are %d now: it takes %d' % (scripts(), most()))
c, t = run('check'); check(c == 0, 'check looks at what was picked')
c, t = run('install', 14, '/pick', 'hustlecity,streetnames'); now = pic(); check(c == 0 and 'VODKA/mods/StreetNames.asi' in now and 'VODKA/mods/ViceHook.dll' in now and 'VODKA/plugins/Kerosene.asi' not in now, 'one more is picked: it brings along what it needs, and nothing else')
c, t = run('install', 14, '/pick', 'hustlecity'); now = pic(); check(c == 0 and 'VODKA/mods/StreetNames.asi' not in now and 'VODKA/mods/ViceHook.dll' not in now and all(k in now for k in mine), 'no longer picked: they come out, HustleCity stays')
c, t = run('uninstall', 14); after = pic(); check(c == 0 and after == few, 'uninstall: as before, vise.ini too: %s' % [k for k in set(after) ^ set(few)][:6])
os.remove(V + '/vise.ini'); put(V + '/vise.ini', '; VISE\r\n[scripts]\r\nmax_scripts = 64\r\n')
# An older HustleCity put in by hand (a release since 0.2.3 carries the list of its old files): cleaned up, nothing else touched, and back with uninstall.
if m.get('gone'):
    old = [g for g in m['gone'] if g in ('scripts/drug_trap.luau', 'scripts/drug_phone.luau', 'scripts/lib/hc_m_knife.luau', 'scripts/hc_ui/trap_bg.png')]
    for g in old: put(V + '/' + g, 'an old file of HustleCity: ' + g)
    put(V + '/scripts/hc_config.luau', 'local M = { values = C, build = "0.2.0.1" }'); old.append('scripts/hc_config.luau')
    others = {'scripts/drug_trap_plus.luau': 'another author, a name like ours', 'scripts/quick_draw.luau': 'whose?', 'scripts/.data/drug_empire.json': '{"progress": 1}', 'mods/carswap.dll': 'a mod we no longer list'}
    for k, v in others.items(): put(V + '/' + k, v)
    mixed = pic()
    c, t = run('install', 16); now = pic()
    check(c == 0 and 'Found: HustleCity 0.2.0.1' in t and 'did not put it there' in t and '%d files of an older HustleCity moved out of the way' % len(old) in t, 'an older HustleCity: found, named, and its %d old files moved away' % len(old))
    check(len(old) == 5 and not [g for g in old if 'VODKA/' + g in now], 'the old files are out of the VODKA folder')
    check(all(now.get('VODKA/' + k) == mixed['VODKA/' + k] for k in others), "another mod's files, the progress and Real Car Logos are untouched")
    kept = pic(skip=()); check(all(any(k.startswith('VODKA/_backups/') and k.endswith('/' + g) and kept[k] == mixed['VODKA/' + g] for k in kept) for g in old), 'the old files are kept in the backup folder')
    c, t = run('check'); check(c == 0, 'check after the cleanup: good')
    c, t = run('install'); check(c == 0 and 'Everything is in place already' in t, 'a second install has nothing to do')
    c, t = run('uninstall', 14); after = pic()
    check(c == 0 and after == mixed, 'uninstall: the older HustleCity is back as it was: %s' % [k for k in set(after) ^ set(mixed)][:6])
    c, t = run('check-update')
    if c == 2 and ('answered 403' in t or 'answered 429' in t): print('  (GitHub did not answer this machine now: %s)' % t.strip()[:120])
    else: check(c in (0, 1) and 'This is %s.' % m['version'] in t and 'GitHub' in t, 'asks GitHub for a newer version and says what it has (exit %d)' % c)
print('left:', sorted(os.listdir(V))); print('TRIAL GOOD' if not bad else '%d FAILED: %s' % (len(bad), bad)); sys.exit(1 if bad else 0)
