"""One version of the built installer over the other, both ways, without a window: python trial_over.py <exe with Truekeys> <exe of the controller version> <a new folder>
Each exe has its manifest.json and parts beside it. Everything happens in made-up folders in that new folder. The game's own loader must never be lost."""
import hashlib, json, os, subprocess, sys
full, lean, top = os.path.abspath(sys.argv[1]), os.path.abspath(sys.argv[2]), os.path.abspath(sys.argv[3])
if os.path.exists(top): sys.exit('there already: ' + top)
V, G = top + '/VODKA', top + '/game'
OWN, KEPT = G + '/amd_fidelityfx_loader_xbox.dll', G + '/amd_fidelityfx_loader_xbox_original.dll'
GAMES = b"the game's own loader, a placeholder"
def put(p, t):
    os.makedirs(os.path.dirname(p), exist_ok=True); open(p, 'wb').write(t if isinstance(t, bytes) else t.encode())
def pic():
    r = {}
    for base in (V, G):
        for d, ds, fs in os.walk(base):
            ds[:] = [x for x in ds if x != '_backups']
            for f in fs:
                p = os.path.join(d, f); r[os.path.relpath(p, top).replace('\\', '/')] = hashlib.sha256(open(p, 'rb').read()).hexdigest()
    return r
read = lambda p: open(p, 'rb').read() if os.path.exists(p) else None
bad = []
def check(ok, what):
    print(('ok    ' if ok else 'FAIL  ') + what)
    if not ok: bad.append(what)
n = [0]
def run(exe, what, show=4):
    n[0] += 1; log = '%s/%d-%s.log' % (top, n[0], what)
    c = subprocess.run([exe, '/' + what, '/vodka', V, '/game', G, '/log', log], timeout=600).returncode
    t = open(log, encoding='utf-8-sig', errors='replace').read() if os.path.exists(log) else '(no log)'
    print('--- %s /%s: exit %d' % (os.path.basename(exe), what, c)); print('\n'.join('    ' + l[:300] for l in t.strip().split('\n')[:show]))
    return c, t
mf, ml = (json.load(open(os.path.join(os.path.dirname(e), 'manifest.json'), encoding='utf-8')) for e in (full, lean))
check(any(f.get('keepAs') == os.path.basename(KEPT) for f in mf['files']) and not mf.get('notIn'), 'the first exe is a version with Truekeys')
check(not any(f['root'] == 'game' for f in ml['files']) and [x['file'] for x in ml.get('notIn', [])] == [os.path.basename(KEPT)], 'the second exe is the version without it, and knows the file that shows Truekeys is in')
put(V + '/vodka-continued.exe', 'placeholder'); put(G + '/game_scarlett_master.exe', 'placeholder'); put(OWN, GAMES)
put(V + '/vise_core.dll', 'placeholder'); put(V + '/xinput1_4.dll', 'placeholder'); put(V + '/vise-bundle.json', '{\r\n  "name": "VISE",\r\n  "version": "1.2.1"\r\n}\r\n')
for x in ('luau', 'menu', 'textures', 'vfs'): put(V + '/plugins/vise-%s.asi' % x, 'placeholder')
before = pic()

c, t = run(full, 'install'); check(c == 0 and read(KEPT) == GAMES and read(OWN) != GAMES, 'the version with Truekeys goes in: the loader is swapped, the game\'s own kept')
there = pic()
c, t = run(lean, 'install', 8); check(c != 0 and 'Truekeys is still in the game folder' in t and 'Uninstall first' in t, 'the controller version over it: does not go in, and says what to do')
check(pic() == there and read(KEPT) == GAMES, '... nothing was changed, and the game\'s own loader is still kept')
c, t = run(lean, 'uninstall'); check(c == 0 and pic() == before and read(OWN) == GAMES and read(KEPT) is None, '... its Uninstall takes the other version out: both folders as before, the game\'s own loader under its own name')
c, t = run(lean, 'install'); now = pic()
check(c == 0 and read(OWN) == GAMES and read(KEPT) is None and {k: s for k, s in now.items() if k.startswith('game/')} == {k: s for k, s in before.items() if k.startswith('game/')}, '... then it goes in, and the game folder is untouched')
c, t = run(lean, 'check'); check(c == 0, '... check: good')

c, t = run(full, 'install'); check(c == 0 and read(KEPT) == GAMES and read(OWN) != GAMES, 'the version with Truekeys over the controller version: the loader is swapped, the game\'s own kept')
c, t = run(full, 'check'); check(c == 0, '... check: good')
c, t = run(lean, 'check', 8); check('Truekeys is still in the game folder' in t, '... and the controller version\'s check says that Truekeys is in')
c, t = run(full, 'uninstall'); check(c == 0 and pic() == before and read(OWN) == GAMES and read(KEPT) is None, '... Uninstall takes both out: both folders as before, the game\'s own loader under its own name')

c, t = run(full, 'install'); os.remove(OWN); os.rename(KEPT, OWN)     # Truekeys taken out by hand, as the front page says
c, t = run(lean, 'install'); check(c == 0 and read(OWN) == GAMES and read(KEPT) is None, 'Truekeys taken out by hand: the controller version goes over it and leaves the game\'s own loader alone')
c, t = run(lean, 'uninstall'); check(c == 0 and pic() == before and read(OWN) == GAMES, '... and Uninstall leaves both folders as before')
print('OVER GOOD' if not bad else '%d FAILED: %s' % (len(bad), bad)); sys.exit(1 if bad else 0)
