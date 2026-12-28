#!/usr/bin/env python3
"""A draft of our key changes: name_changes.py <the author's truekeys.ini> <ours> > ours/truekeys-changes.json
Only lines that differ, without notes. Then go through it by hand: write a reason into every "why", and take out what is one
person's taste. The build stops while a reason is missing."""
import difflib, json, re, sys

def lines(text):
    out, now = {}, ''
    for l in text.lstrip('\ufeff').replace('\r\n', '\n').split('\n'):
        l = re.sub(r'\s+', ' ', re.sub(r'(^|\s)#.*$', '', l)).strip()
        if l.startswith('[') and l.endswith(']'): now = l[1:-1]
        elif l: out.setdefault(now, []).append(l)
    return out

def draft(theirs, ours):
    a, b, out = lines(theirs), lines(ours), []
    for s in list(a) + [x for x in b if x not in a]:
        x, y = a.get(s, []), b.get(s, [])
        for op, i1, i2, j1, j2 in difflib.SequenceMatcher(None, x, y, False).get_opcodes():
            if op == 'equal': continue
            old, new = x[i1:i2], y[j1:j2]
            for k in range(max(len(old), len(new))):
                out.append({'section': s, 'was': old[k] if k < len(old) else '', 'becomes': new[k] if k < len(new) else '', 'why': ''})
    return out

if __name__ == '__main__':
    rd = lambda f: open(f, encoding='utf-8-sig').read()
    print(json.dumps({'about': "Our key setup on top of the author's truekeys.ini, line by line.", 'changes': draft(rd(sys.argv[1]), rd(sys.argv[2]))}, indent=2))
