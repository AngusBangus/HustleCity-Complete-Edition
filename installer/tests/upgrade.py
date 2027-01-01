"""An update as a player has it, with two built installers and made-up folders: python upgrade.py <the older exe> <the new exe> <a new folder>
The older one goes in, then the new one over it, without the large part file: what did not change is not needed again. Then Uninstall: all as before the first."""
import hashlib, json, os, shutil, subprocess, sys
old, new, top = (os.path.abspath(a) for a in sys.argv[1:4])
if os.path.exists(top): sys.exit('there already: ' + top)
V, G, bad, n = top + '/VODKA', top + '/game', [], [0]
def put(p, t):
    os.makedirs(os.path.dirname(p), exist_ok=True); open(p, 'wb').write(t.encode())
def pic():
    r = {}
    for root in (V, G):
        for d, ds, fs in os.walk(root):
            ds[:] = [x for x in ds if x != '_backups']
            for f in fs: r[os.path.relpath(os.path.join(d, f), top).replace('\\', '/')] = hashlib.sha256(open(os.path.join(d, f), 'rb').read()).hexdigest()
    return r
def check(ok, what):
    print(('ok    ' if ok else 'FAIL  ') + what)
    if not ok: bad.append(what)
def run(exe, what, *more):
    n[0] += 1; log = '%s/%d-%s.log' % (top, n[0], what)
    c = subprocess.run([exe, '/' + what, '/vodka', V, '/game', G, '/log', log, *more], timeout=300).returncode
    t = open(log, encoding='utf-8-sig').read(); print('--- /%s %s: exit %d\n    %s' % (what, ' '.join(more), c, '\n    '.join(l[:200] for l in t.strip().split('\n')[:7]))); return c, t
put(V + '/vodka-continued.exe', 'x'); put(G + '/game_scarlett_master.exe', 'x'); put(G + '/amd_fidelityfx_loader_xbox.dll', "the game's own")
for f in ('vise_core.dll', 'xinput1_4.dll'): put(V + '/' + f, 'x')
put(V + '/vise-bundle.json', '{"version": "1.2.1"}'); put(V + '/vise.ini', '[luau]\r\nmax_scripts = 32\r\n')
for x in ('luau', 'menu', 'textures', 'vfs'): put(V + '/plugins/vise-%s.asi' % x, 'x')
for i in range(20): put(V + '/scripts/other%d.luau' % i, '-- another mod')
put(V + '/scripts/.data/drug_empire.json', '{"progress": 1}')
was = pic()
c, t = run(old, 'install'); check(c == 0, 'the older one goes in')
alone = top + '/new'; os.makedirs(alone); m = json.load(open(os.path.join(os.path.dirname(new), 'manifest.json'), encoding='utf-8'))
shutil.copy(new, alone); exe = os.path.join(alone, os.path.basename(new))
c, t = run(exe, 'install', '/pick', 'there'); check(c == 2 and 'Not beside the installer' in t and m['parts'][0]['name'] in t and m['parts'][1]['name'] not in t, 'the exe alone: names the one part it needs, not the large one')
shutil.copy(os.path.join(os.path.dirname(new), m['parts'][0]['name']), alone)
c, t = run(exe, 'install', '/pick', 'there'); now = pic()
check(c == 0 and all(now.get(('VODKA/' if f['root'] == 'vodka' else 'game/') + f['path']) == f['sha256'] for f in m['files'] if f['root'] != 'extra' and not f.get('keep')), 'the new one over it: every file is the new one')
k = len([x for x in os.listdir(V + '/scripts') if x.endswith('.luau')]); most = int(open(V + '/vise.ini').read().split('max_scripts = ')[1].split()[0]); check(most >= k > 32, '%d scripts, and vise.ini takes %d' % (k, most))
c, t = run(exe, 'check'); check(c == 0, 'check: good')
check(now['VODKA/scripts/.data/drug_empire.json'] == was['VODKA/scripts/.data/drug_empire.json'], 'the progress is untouched')
c, t = run(exe, 'uninstall'); after = pic(); check(c == 0 and after == was, 'uninstall: as before the older one: %s' % [x for x in set(after) ^ set(was)][:5])
print('UPGRADE GOOD' if not bad else '%d FAILED' % len(bad)); sys.exit(1 if bad else 0)
