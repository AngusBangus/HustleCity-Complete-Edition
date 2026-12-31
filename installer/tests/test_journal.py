#!/usr/bin/env python3
"""The install and undo steps of src/Core.cs once more in Python, broken off at every step. It tests the idea, not the C#:
src/SelfTest.cs does that on Windows, and build.ps1 runs it before every build."""
import os, shutil, sys, tempfile

class Cut(Exception): pass

def rd(p): return open(p, 'rb').read()
def wr(p, b):
    os.makedirs(os.path.dirname(p), exist_ok=True); open(p, 'wb').write(b)

def picture(top):
    out = {}
    for d, ds, fs in os.walk(top):
        ds[:] = [x for x in ds if x != '_b']
        rel = os.path.relpath(d, top)
        out[rel] = None
        for f in fs: out[os.path.join(rel, f)] = rd(os.path.join(d, f))
    return out

class Setup:
    locked = ()
    def __init__(s, top, files, step=lambda w: None, gone=()): s.top, s.files, s.step, s.gone = top, files, step, gone      # gone: files of an older version that the new one no longer has
    def runs(s):
        b = os.path.join(s.top, '_b')
        return sorted((os.path.join(b, r) for r in (os.listdir(b) if os.path.isdir(b) else ()) if os.path.exists(os.path.join(b, r, 'journal'))), reverse=True)
    def install(s):
        for r in s.runs():
            if not rd(r + '/journal').endswith(b'DONE\n'): s.undo(r)
        todo = [(p, c) for p, c in s.files if not (os.path.exists(os.path.join(s.top, p)) and rd(os.path.join(s.top, p)) == c)]
        gone = [p for p in s.gone if os.path.exists(os.path.join(s.top, p))]
        if not todo and not gone: return 0
        base = os.path.join(s.top, '_b'); os.makedirs(base, exist_ok=True)
        run = os.path.join(base, '%06d' % len(os.listdir(base)))
        for p, c in todo: wr(os.path.join(run, 'new', p), c)
        lines, planned, had = [], set(), []
        for p, c in todo:
            make, d = [], os.path.dirname(p)
            while d and not os.path.isdir(os.path.join(s.top, d)) and d not in planned: make.append(d); d = os.path.dirname(d)
            for d in reversed(make): planned.add(d); lines.append('DIR\t%s\t' % d)
            had.append(os.path.exists(os.path.join(s.top, p)))
            lines.append('%s\t%s\t%s' % ('OLD' if had[-1] else 'NEW', p, c.hex()))
        for p in gone: lines.append('GONE\t%s\t%s' % (p, rd(os.path.join(s.top, p)).hex()))
        wr(run + '/journal', ('\n'.join(lines) + '\n').encode())
        try:
            for (p, c), h in zip(todo, had):
                t = os.path.join(s.top, p); os.makedirs(os.path.dirname(t), exist_ok=True); s.step('before')
                if h:
                    b = os.path.join(run, 'before', p); os.makedirs(os.path.dirname(b), exist_ok=True); os.rename(t, b); s.step('between')
                os.rename(os.path.join(run, 'new', p), t); s.step('after')
            for p in gone:
                b = os.path.join(run, 'before', p); os.makedirs(os.path.dirname(b), exist_ok=True); s.step('gone'); os.rename(os.path.join(s.top, p), b)
            open(run + '/journal', 'ab').write(b'DONE\n')
        except Cut:
            s.undo(run); raise
        return len(todo) + len(gone)
    def undo(s, run):
        stuck = False
        for line in reversed(rd(run + '/journal').decode().split('\n')):
            c = line.split('\t')
            if len(c) < 3: continue
            t = os.path.join(s.top, c[1])
            if c[0] == 'DIR':
                if os.path.isdir(t) and not os.listdir(t): os.rmdir(t)
                continue
            if c[1] in s.locked: stuck = True; continue
            s.step('undo')
            b = os.path.join(run, 'before', c[1])
            if c[0] == 'GONE':      # moved out of the way: back to where it was, unless something stands there now
                if os.path.exists(b) and not os.path.exists(t): os.rename(b, t)
                continue
            if c[0] == 'OLD' and not os.path.exists(b): continue
            if os.path.exists(t):
                if rd(t).hex() == c[2]: os.remove(t)
                else: a = os.path.join(run, 'changed', c[1]); os.makedirs(os.path.dirname(a), exist_ok=True); os.rename(t, a)
            if c[0] == 'OLD': os.makedirs(os.path.dirname(t), exist_ok=True); os.rename(b, t)
        if stuck: raise Cut('run again')
        os.rename(run + '/journal', run + '/undone')
    def uninstall(s):
        for r in s.runs(): s.undo(r)

gone = ('old/trap', 'old/never-there')
files = [('mods/a.dll', b'new'), ('mods/deep/er/b', b'b'), ('mods/deep/c', b'c'), ('x.ini', b'1'), ('p/same', b'same')]
bad = 0
def check(g, w):
    global bad; print(('ok    ' if g else 'FAIL  ') + w); bad += not g

def fresh():
    top = tempfile.mkdtemp(); wr(top + '/mods/a.dll', b'old'); wr(top + '/mods/his', b'his'); wr(top + '/x.ini', b'0'); wr(top + '/p/same', b'same'); wr(top + '/old/trap', b'an older version'); wr(top + '/old/theirs', b'another mod'); return top

for name, dead_after in (('an error', False), ('a power cut', True)):
    good, at = True, 0
    while True:
        at += 1; top = fresh(); was = picture(top); st = {'n': 0, 'hit': False}
        def step(w):
            if st['hit']:
                if dead_after: raise Cut()
                return
            if w == 'undo': return
            st['n'] += 1
            if st['n'] == at: st['hit'] = True; raise Cut()
        try: Setup(top, files, step, gone).install()
        except Cut: pass
        if not dead_after and st['hit'] and picture(top) != was: good = False
        s = Setup(top, files, gone=gone)
        if st['hit'] and s.install() != 5: good = False
        if os.path.exists(top + '/old/trap') or rd(top + '/old/theirs') != b'another mod': good = False
        if any(rd(os.path.join(top, p)) != c for p, c in files): good = False
        s.uninstall()
        if picture(top) != was: good = False
        shutil.rmtree(top)
        if not st['hit']: break
    check(good and at > 9, '%s at any of %d steps: as before, then a clean install, then clean out' % (name, at - 1))
top = fresh(); was = picture(top); s = Setup(top, files); s.install(); wr(top + '/x.ini', b'his change')
Setup(top, [('mods/a.dll', b'newer'), ('x.ini', b'2')]).install(); s.uninstall()
check(picture(top) == was, 'two versions over each other and a changed setting: out again as before')
check(any(b'his change' in rd(os.path.join(d, f)) for d, _, fs in os.walk(top + '/_b') for f in fs), 'his changed setting is kept aside')
shutil.rmtree(top)
top = fresh(); was = picture(top); s = Setup(top, files); s.install(); s.locked = ('mods/a.dll',)
try: s.uninstall(); told = False
except Cut: told = True
check(told and rd(top + '/x.ini') == b'0' and rd(top + '/mods/a.dll') == b'new', 'a locked file: said, the others are back')
s.locked = (); s.uninstall()
check(picture(top) == was, 'run again: as before')
shutil.rmtree(top)
top = fresh(); was = picture(top); s = Setup(top, files, gone=gone); n = s.install()
check(n == 5 and not os.path.exists(top + '/old/trap') and rd(top + '/old/theirs') == b'another mod', 'an older version in the folder: its old file is out of the way, another mod\'s stays')
check(any(rd(os.path.join(d, f)) == b'an older version' for d, _, fs in os.walk(top + '/_b') for f in fs), 'and is kept, not deleted')
check(s.install() == 0, 'a second time there is nothing to clean')
wr(top + '/old/trap', b'an older version'); check(s.install() == 1 and not os.path.exists(top + '/old/trap'), 'only an old file left: cleaned without any new file')
wr(top + '/old/trap', b'an older version'); s.uninstall()
check(picture(top) == was, 'out again: the older version is back as it was')
shutil.rmtree(top)
sys.exit(1 if bad else 0)
