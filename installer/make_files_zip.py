#!/usr/bin/env python3
r"""The same files as the installer puts in, as one plain zip for people who copy by hand.
  make_files_zip.py <the build's output folder, with manifest.json and the part zips> [<out zip>]
Reads manifest.json, takes every file out of the parts, checks each against its sha256, and writes
  <edition>-<version>-files.zip  with  vodka\ (into the VODKA folder), game\ (into the game folder), licenses\, SETUP.txt, manifest.json, README.txt.
Nothing is downloaded, nothing is run."""
import hashlib, json, os, sys, zipfile

def main():
    out = os.path.abspath(sys.argv[1])
    m = json.load(open(os.path.join(out, 'manifest.json'), encoding='utf-8'))
    name = m['edition'].replace(' ', '-') + '-' + m['version'] + '-files.zip'
    dest = os.path.abspath(sys.argv[2]) if len(sys.argv) > 2 else os.path.join(out, name)
    parts = {p['name']: zipfile.ZipFile(os.path.join(out, p['name'])) for p in m['parts']}
    kept = {'vodka': [], 'game': [], 'extra': []}
    with zipfile.ZipFile(dest, 'w', zipfile.ZIP_DEFLATED) as z:
        for f in m['files']:
            entry = f['root'] + '/' + f['path']
            data = parts[f['part']].read(entry)
            if hashlib.sha256(data).hexdigest() != f['sha256'] or len(data) != f['size']:
                sys.exit('damaged in the parts: ' + entry)
            where = 'licenses/' + f['path'][len('licenses/'):] if f['root'] == 'extra' and f['path'].startswith('licenses/') else entry
            z.writestr(where, data)
            kept[f['root']].append(f['path'])
        for extra in ('SETUP.txt', 'manifest.json'):
            z.write(os.path.join(out, extra), extra)
        renames = [(f['path'], f['keepAs']) for f in m['files'] if f.get('keepAs')]
        need = [l for l in m['links'] if l.get('needed')]
        text = [m['edition'] + ' ' + m['version'] + ': the files, without the installer', '',
                'The installer does steps 3 to 6 by itself, and lets you pick which mods you want. This zip is for people who would rather do it by hand.', '',
                'First, from their own authors, because they are not in here:', '']
        for l in need: text += ['  %s %s by %s: %s' % (l['name'], l['version'], l['author'], l['url']), '    ' + l['where']] + ['    ' + l[k] for k in ('settings', 'note') if l.get(k)]
        text += ['',
                'This zip holds exactly what the installer puts in (manifest.json lists every file with its sha256). To do it by hand:', '',
                '1. Close the game and VODKA.',
                '2. Back up your saves: %LOCALAPPDATA%\\larp\\data.',
                '3. Copy everything inside vodka\\ into your VODKA folder (the one with vodka-continued.exe), folders merged, files replaced.',
                '4. Copy everything inside game\\ into the game folder (the one with ' + m['gameExe'] + ').']
        for path, keep in renames:
            text.append('   First rename the game\'s own ' + path + ' to ' + keep + ', then copy ours in. Truekeys needs the game\'s own file under that name. Never delete it: to remove Truekeys, delete ours and rename it back.')
        text += ['5. If HustleCity was there before: move these old files of it out of vodka, where they are still there. Beside the new ones they can stop the phone apps from opening:']
        text += ['     ' + g.replace('/', '\\') for g in m.get('gone', [])]
        text += ['6. Count the .luau files right in scripts\\. In vise.ini, under [luau], max_scripts has to be at least that number (256 at most; 64 when the line is not there). Above it VISE loads no script at all when the game starts.',
                 '7. Read SETUP.txt: the mods that are not in here come from their authors, with links.',
                 '8. licenses\\ holds the licence of every mod in here. Keep it with the files.', '',
                 'Files for the VODKA folder: %d. Files for the game folder: %d. Licence texts: %d.' % (len(kept['vodka']), len(kept['game']), len(kept['extra'])), '',
                 'How to go back: delete the files that manifest.json names, put back what you replaced (so keep a copy of both folders first), and give the game its own ' + (renames[0][0] if renames else 'files') + ' back.', '',
                 'HustleCity is built on VICEHUSTLING by sylvester. Bank Heist Mod by SIEMIPIER, https://github.com/SIEMIPIER/Bank-Heist-Mod, changed by us. Everybody else is in SETUP.txt and in licenses\\.', '',
                 'The installer does the same, keeps a backup of what it replaced, and can take it all out again. This zip is for people who would rather see every file.']
        z.writestr('README.txt', '\r\n'.join(text) + '\r\n')
    print(dest, os.path.getsize(dest), 'bytes;', sum(len(v) for v in kept.values()), 'files')
    with open(dest, 'rb') as h: print('sha256', hashlib.file_digest(h, 'sha256').hexdigest())

if __name__ == '__main__': main()
