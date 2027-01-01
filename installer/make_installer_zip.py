#!/usr/bin/env python3
"""The installer with everything it needs in one zip, for pages that offer one download: unzip, start the exe, done.
  make_installer_zip.py <the build's output folder> <out folder>
Takes the exe, the part zips and SETUP.txt as they are, compares each with SHA256SUMS.txt, and adds READ-ME-FIRST.txt. Nothing is downloaded, nothing is run."""
import hashlib, json, os, sys, zipfile

def main():
    made, out = (os.path.abspath(a) for a in sys.argv[1:3])
    m = json.load(open(os.path.join(made, 'manifest.json'), encoding='utf-8'))
    sums = dict(reversed(l.split(None, 1)) for l in open(os.path.join(made, 'SHA256SUMS.txt'), encoding='utf-8').read().splitlines() if l)
    exe = next(n for n in sums if n.endswith('.exe'))
    name = m['edition'].replace(' ', '-') + '-' + m['version']
    need = [l for l in m['links'] if l.get('needed')]
    text = [m['edition'] + ' ' + m['version'], '',
            'NEW HERE', '',
            '1. Get these two first, from their own authors (they are not in this zip):'] + ['   - %s %s by %s: %s' % (l['name'], l['version'], l['author'], l['url']) for l in need] + [
            '2. Close the game and its launcher. Unzip this whole file into a folder.',
            '3. Start ' + exe + '.',
            '4. Tick what you want ("Tick everything", or "Only HustleCity") and click Install. Then play.', '',
            'YOU HAVE HUSTLECITY OR AN OLDER COMPLETE EDITION ALREADY', '',
            'The same, from step 2. Do not uninstall anything first. The installer sees what is there, updates it and moves old files out of the way.',
            'Your progress and your settings stay. Nothing is deleted: what it replaces is kept in _backups\\Complete-Edition in your VODKA folder.', '',
            'GOOD TO KNOW', '',
            '- Windows may warn, because the program is not signed. Leave your protection on; if it names a file, stop and tell us.',
            '- Take a tick off and click Install, and that mod comes out again. Uninstall all puts everything back as it was.',
            '- SETUP.txt is the long guide. Fan-made, free, single player only.']
    dest = os.path.join(out, name + '-installer.zip')
    with zipfile.ZipFile(dest, 'x', zipfile.ZIP_STORED) as z:      # the parts are packed already
        for n in [exe] + [p['name'] for p in m['parts']] + ['SETUP.txt']:
            with open(os.path.join(made, n), 'rb') as h: data = h.read()
            if hashlib.sha256(data).hexdigest() != sums[n]: sys.exit('not the file of SHA256SUMS.txt: ' + n)
            z.writestr(name + '/' + n, data)
        z.writestr(name + '/READ-ME-FIRST.txt', '\r\n'.join(text) + '\r\n')
    with open(dest, 'rb') as h: print(dest, os.path.getsize(dest), 'bytes, sha256', hashlib.file_digest(h, 'sha256').hexdigest())

if __name__ == '__main__': main()
