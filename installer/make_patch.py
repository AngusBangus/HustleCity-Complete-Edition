#!/usr/bin/env python3
"""Our changes to a mod we may not pass on, as a file that holds only what WE wrote and places in the original.
  make_patch.py <the author's file> <ours> <out.json> [names, one a line]
With a list of names, a note of ours that has one in it is taken out of the result; a name anywhere else stops it.
Whoever has the original puts it on with the installer; it refuses any other version. Every stretch of 16 letters or more that is
also in the original is said as a place, never repeated, wherever it stands. Two hashes prove the start and the result."""
import hashlib, json, re, sys
K = 16

def norm(t): return t.lstrip('\ufeff').replace('\r\n', '\n')
def sha(t): return hashlib.sha256(t.encode('utf-8')).hexdigest()

def make(a, b):
    a, b = norm(a), norm(b)
    if any(ord(c) > 0xFFFF for c in a + b): raise ValueError('letters outside the plain table: the places would not fit in Windows')
    where = {}
    for i in range(len(a) - K + 1): where.setdefault(a[i:i + K], []).append(i)
    put, text, j, follow = [], [], 0, 0
    while j < len(b):
        best, at = 0, 0
        spots = where.get(b[j:j + K], ())
        if spots:
            for i in ([follow] if a[follow:follow + K] == b[j:j + K] else []) + spots[:64]:
                n = K
                while i + n < len(a) and j + n < len(b) and a[i + n] == b[j + n]: n += 1
                if n > best: best, at = n, i
        if best:
            if text: put.append(''.join(text)); text = []
            put.append([at, best]); j += best; follow = at + best
        else: text.append(b[j]); j += 1
    if text: put.append(''.join(text))
    return {'from': sha(a), 'to': sha(b), 'put': put}

def apply(a, p):
    a = norm(a)
    if sha(a) != p['from']: return None
    r = ''.join(x if isinstance(x, str) else a[x[0]:x[0] + x[1]] for x in p['put'])
    assert sha(r) == p['to']
    return r

def without_names(a, b, names):
    if not names: return b
    pat = re.compile(r'(?<![a-z0-9])(' + '|'.join(map(re.escape, names)) + r')(?![a-z0-9])', re.I)
    theirs, out = set(norm(a).split('\n')), []
    for l in norm(b).split('\n'):
        if l not in theirs and pat.search(l):
            i = l.find('--')
            if i < 0 or pat.search(l[:i]): raise ValueError('a name that is not in a note: line %d' % (len(out) + 1))
            l = l[:i].rstrip()
            if not l: continue
        out.append(l)
    return '\n'.join(out)

if __name__ == '__main__':
    rd = lambda f: open(f, encoding='utf-8', newline='').read()
    a, b = rd(sys.argv[1]), rd(sys.argv[2])
    if len(sys.argv) > 4: b = without_names(a, b, [n.strip() for n in rd(sys.argv[4]).split('\n') if n.strip()])
    p = make(a, b)
    if apply(a, p) != norm(b): sys.exit('it does not come out right')
    left = max((len(x) for x in p['put'] if isinstance(x, str) and x in norm(a)), default=0)
    json.dump(p, open(sys.argv[3], 'w'), ensure_ascii=True)
    print('%d letters of ours, longest piece of the original in them: %d' % (sum(len(x) for x in p['put'] if isinstance(x, str)), left))
