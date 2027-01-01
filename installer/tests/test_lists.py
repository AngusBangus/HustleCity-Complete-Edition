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

# 1b. what must not be handed out by us, and what is missing without it
link = {l['name']: l for l in links['links']}
stay = [p for n in pack['notOurs'] for p in n['files']]
for p in ['vise_core.dll', 'plugins/vise-vfs.asi', 'plugins/vise-luau.asi', 'plugins/vise-mnk.asi', 'xinput1_4.dll', 'vise-bundle.json', 'VISE-Runner-Bundle-1.2.0-windows-x64.zip', 'x/bin/vise-vfs.asi', 'app/Homestead.exe']:
    check(fits(stay, p), 'never handed out: ' + p)
    can = [m['id'] for m in pack['mods'] if fits(m.get('files', []) + m.get('changed', []) + m.get('ifTheirs', []) + m.get('gameFiles', []), p)]
    check(not can, 'no mod in the pack asks for it: %s %s' % (p, can))
check(not any('vise' in m['id'] or m['name'] == 'VISE' for m in pack['mods']), 'VISE is not in the pack')
check([l['name'] for l in links['links'] if l['needed']] == ['VODKA Continued', 'VISE'], 'VODKA Continued and VISE are needed, in that order')
k = link.get('VODKA Continued', {'look': [], 'url': '', 'note': ''})
check(k['look'] == ['vodka/vodka-continued.exe', 'vodka/vodka.exe'], 'VODKA is found under both names, Continued and the original')
check(k['url'] == 'https://git.gtahub.st/ClemEsBot1/vodka-continued/releases' and 'vodkacontinued[.]com' in k['note'], "VODKA Continued: its own page, and the warning about the fake one")
for n, l in (('pack.json', pack), ('backup.json', local)):
    for c in ('vodka', 'vodka-launcher', 'vodka-continued', 'vodka-continued-launcher', 'vodka-native', 'larp', 'game_scarlett_master'): check(c in l['closed'], n + ': waits until this is closed: ' + c)
v = link['VISE']
check(v['version'] in v['url'] and v['url'].startswith('https://github.com/letilav0/VISE/') and v['versionIn'] and 'vodka/plugins/vise-vfs.asi' in v['parts'], "VISE: its author's page, the version, and whether it is whole")
for l in links['links']: check(all(p.startswith(('vodka/', 'game/')) for p in l['look'] + l.get('parts', []) + [c['file'] for c in l.get('clash', [])]), 'looks only into the two folders: ' + l['name'])
out = {n: rd(n) for n in ('../README.md', '../docs/SETUP.md', '../docs/MODS.md', '../docs/START-HERE.md', '../docs/CREDITS.md', 'RELEASE-NOTES.md', '../docs/SETUP-SNOW.md', 'RELEASE-NOTES-SNOW.md', 'pack.json', 'links.json', 'changes.json', 'make_files_zip.py', 'src/Window.cs', 'src/Core.cs')}
off = re.compile(r'(turn|switch|shut|disable|deactivate|pause)\w*\b[^.\n]{0,40}\b(defender|antivirus|anti-virus|protection|smartscreen|scanner)|(defender|antivirus|protection|smartscreen)\b[^.\n]{0,20}\b(off|disabled)\b|\bexclu(sion|de)|\bwhitelist|allow on device', re.I)
for n, t in out.items(): check(not off.search(t), 'nobody is told to switch protection off or to make an exception: %s %s' % (n, off.search(t)))
for t in ('Turn Windows Defender off', 'add an exclusion', 'switch your antivirus off first'): check(bool(off.search(t)), 'that test would see: ' + t)

# 1b2. Sprint Indoors: 20 of 52 scanners flagged 1.0.0 and 21 of 63 flagged 1.1.0, Microsoft among them (VirusTotal, Dec 30, 2026; wording: the owner, yes), so we do not hand it out. It is linked, and the link says why.
s = link.get('Sprint Indoors and Hotel Fast Travel', {'note': '', 'look': [], 'url': '', 'needed': True})
sprint = [m['id'] for m in pack['mods'] if m['id'] == 'sprintindoors' or 'sprint indoors' in m['name'].lower() or fits(m.get('files', []) + m.get('changed', []) + m.get('ifTheirs', []) + [x['path'] for x in m.get('settings', [])], 'plugins/SprintIndoorsHotelFastTravel.asi')]
check(not sprint and 'sprintindoors' not in pack.get('snowOnly', []), 'Sprint Indoors is not in the pack, and no mod of the pack asks for its file %s' % sprint)
check(s['look'] == ['vodka/plugins/SprintIndoorsHotelFastTravel.asi'] and s['url'] == 'https://gitlab.com/Derksniff/gta6-sprint-indoors-hotel-fast-travel' and not s['needed'], 'Sprint Indoors is linked to its own page, and optional')
check(all(w in s['note'] for w in ('20 of 52', '21 of 63', 'Microsoft among them', 'VirusTotal', 'December 30, 2026', 'publishes the source', 'We do not know whether they are right', 'decide for yourself', 'Leave your protection on')), 'Sprint Indoors: the link says what the scanners found, and that we do not know')
check(not off.search(s['note']) and not off.search(s.get('where', '') + s.get('settings', '')), 'Sprint Indoors: the link tells nobody to switch protection off')
for n in ('../README.md', 'RELEASE-NOTES.md', 'RELEASE-NOTES-SNOW.md'): check('Sprint Indoors and Hotel Fast Travel is no longer in the download:** 20 of 52 virus scanners flag version 1.0.0 and 21 of 63 flag 1.1.0, Microsoft among them. We do not know whether they are right. It is linked instead.' in out[n], 'said where people read it before they download: ' + n)

# 1b3. A controller: said before the download, with the way to play without Truekeys, the file the installer kept, and what is lost. Only what is proven about the scanners.
keep = next(m for m in pack['mods'] if m['id'] == 'truekeys')['keep']
check(keep == {'/amd_fidelityfx_loader_xbox.dll': 'amd_fidelityfx_loader_xbox_original.dll'}, "the game's own loader is kept under the name the controller text gives")
for n in ('../README.md', 'RELEASE-NOTES.md', 'RELEASE-NOTES-SNOW.md'):
    t = out[n]
    check('# Playing with a controller\n' in t and all(w in t for w in ('2. Delete `amd_fidelityfx_loader_xbox.dll`', '3. Rename `amd_fidelityfx_loader_xbox_original.dll` to `amd_fidelityfx_loader_xbox.dll`', 'Never delete it', '**What you lose:**', 'Enabled = 0  # truekeys; before:', '**Verify** names that one file as changed', '**Install** puts Truekeys back', 'only in part', 'with the game and the launcher closed')), 'a controller: how to play without Truekeys, and what is lost: ' + n)
    check('Apart from Sprint Indoors, each was flagged by 0 to 3 scanners. We do not know whether those alarms are false.' in t and 'Leave your protection on' in t and 'false positive' not in t.lower() and 'safe' not in t.split('**What virus scanners say.**')[1].split('\n')[0].lower(), 'the scanners: what was seen, and nothing called safe: ' + n)
for n in ('RELEASE-NOTES.md', 'RELEASE-NOTES-SNOW.md'): check('/HustleCity-Complete-Edition' not in out[n], 'the release page gives no address of the repo, which the build would stop at: ' + n)
for n in ('../README.md', 'RELEASE-NOTES.md', 'RELEASE-NOTES-SNOW.md'): check(all(w in out[n] for w in ('# Changing keys\n', '`truekeys.ini` in the game folder', 'hc_config.luau', '`key_yes = 0x59` is Y')), 'how to change keys is said: ' + n)
for n in ('../docs/SETUP.md', '../docs/SETUP-SNOW.md'): check(all(w in out[n] for w in ('## Playing with a controller\n', '## Changing keys\n', 'Sprint Indoors and Hotel Fast Travel is no longer in the download', 'What virus scanners say')), 'the guide, which is SETUP.txt inside the installer, says it too: ' + n)
mine_v = next(m for m in pack['mods'] if m['id'] == 'hustlecity')['version']
for n in ('RELEASE-NOTES.md', 'RELEASE-NOTES-SNOW.md'): check('## New in %s\n' % mine_v in out[n] and 'Nobody has tried it with a controller in the game yet' in out[n], 'the release page says what is new in this version, and what nobody tried: ' + n)
# 1b4. Real Car Logos is out (Dec 30, 2026): with it, two newer Valoria car packs showed wheels and no body in the owner's game, without it both were whole.
check(not [l for l in links['links'] if 'logos' in l['name'].lower() and 'district' not in l['name'].lower()] and not any('carswap' in s for l in links['links'] for s in l['look']), 'Real Car Logos is not linked any more')
check(not [m['id'] for m in pack['mods'] if fits(m.get('files', []) + m.get('changed', []) + m.get('ifTheirs', []), 'mods/carswap.dll')] and 'carswap' not in rd('src/Core.cs') + rd('src/Window.cs') + rd('gone.json'), 'and the installer neither puts its file in nor takes it out')
gone_rows = [l for l in rd('../docs/MODS.md').split('## Not in the game any more')[1].split('\n') if l.startswith('| Real Car Logos')]
check(len(gone_rows) == 1 and 'wheels and no body' in gone_rows[0] and 'Real Car Logos' not in rd('../docs/MODS.md').split('## Not in the game any more')[0], 'MODS.md tells it where the mods that went are told, with the reason')
check('Real Car Logos' in link['Valoria Real Vehicles']['note'], 'the Valoria cars say that they do not go together with it')
for n in ('../README.md', 'RELEASE-NOTES.md', 'RELEASE-NOTES-SNOW.md', '../docs/SETUP.md', '../docs/SETUP-SNOW.md'):
    check('**Real Car Logos is no longer in the list:**' in out[n] and 'does not take it out' in out[n], 'Real Car Logos: said where people read it: ' + n)
    check('downloads nothing' not in out[n].replace('**Get the other mods** shows this list, opens the page and looks whether the mod is there. It downloads nothing.', '') and 'sends nothing' not in out[n], 'nobody is told any more that the installer never goes online: ' + n)
# 1b5. The updater and the cleanup: what the installer asks the internet, and what it does with a HustleCity that is there, said before anybody runs it.
for n in ('../docs/SETUP.md', '../docs/SETUP-SNOW.md'):
    check(all(w in out[n] for w in ('**What it asks the internet.**', 'public list of this project\'s releases', 'Nothing about you, your PC or your game is sent', 'Only after your yes', '`SHA256SUMS.txt` of that release', 'It contacts nothing else')), 'the guide says what the installer asks GitHub, and when: ' + n)
    check(all(w in out[n] for w in ('**If HustleCity is there already,**', 'Nothing is deleted', 'your progress and your settings stay', 'Files of other mods are not touched', 'quick_draw.luau')), 'the guide says what happens to an older HustleCity: ' + n)
for n in ('RELEASE-NOTES.md', 'RELEASE-NOTES-SNOW.md'): check('asks GitHub whether a newer version is out' in out[n] and 'only after your yes' in out[n], 'the release page says that the installer asks GitHub: ' + n)
check('asks GitHub whether a newer version is out' in out['../README.md'], 'and the front page')
check('Download %s:' % mine_v in out['../README.md'] and out['../README.md'].count('releases/tag/v%s-' % mine_v) == 2, 'the front page links the two downloads of the version in the list')

# 1c. everybody in the pack is named where people see it before they download
# Two versions from one list: the mods of snowOnly are packed in the snow version only, so they are named as packed in its texts only.
snow_only = pack.get('snowOnly', [])
check(snow_only == ['valoriaweather'] and all(any(m['id'] == i and m.get('where') for m in pack['mods']) for i in snow_only), 'snowOnly names the snow mod, and the list says where its file goes when it is not packed')
texts = {False: (out['RELEASE-NOTES.md'], out['../docs/SETUP.md']), True: (out['RELEASE-NOTES-SNOW.md'], out['../docs/SETUP-SNOW.md'])}
for snow, (notes, guide) in texts.items():
    kind = 'snow' if snow else 'no-snow'
    check(notes.split('\n')[0].endswith(': SNOW' if snow else ': NO SNOW'), 'the release page says in its title which version it is: ' + kind)
    for what, t in (('release page', notes), ('guide', guide)):
        check(('**This is the version %s snow.**' % ('WITH' if snow else 'WITHOUT')) in t.split('\n## ')[0], 'the %s says at the top, in bold, which version it is: %s' % (what, kind))
        check('press **Uninstall all** with the one you have, then install the other' in t, 'the %s says how to change to the other version: %s' % (what, kind))
        check('HustleCity-Complete-Edition-%s.exe' % kind in t and 'HustleCity-Complete-Edition.exe' not in t, 'the %s names the files of its own version: %s' % (what, kind))
    for m in pack['mods']:
        named = m['name'] in notes and m['author'] in notes and m['version'] in notes and m['url'] in notes
        packed = ['| %s | %s |' % ('[%s](%s)' % (m['name'], m['url']) if m['url'] else m['name'], m['version']) in t for t in (notes, guide)]
        if snow or m['id'] not in snow_only: check(named and all(packed), 'on the release page with author and link, and in the guide: %s (%s)' % (m['name'], kind))
        else:
            check(not any(packed), 'not among the packed mods of the no-snow version: ' + m['name'])
            check(all(m['name'] in t and m['author'] in t and m['url'] in t for t in (notes, guide)) and ('### ' + m['name']) in guide, 'the no-snow version says where the snow mod comes from: ' + m['name'])
            check(('**%s:**' % m['name']) not in guide, 'the no-snow guide has no "good to know" for a mod it does not pack: ' + m['name'])
b = rd('build.ps1').split('#>')[1]
check(bool(re.search(r'if \(\$Snow\) \{[^\n]*\$LeaveOut -contains \$id\) \{ throw', b)) and bool(re.search(r'else \{ \$LeaveOut = [^\n]*\$snowOnly', b)) and b.find('$snowOnly | Sort-Object') < b.find('$b.PlanPublic('),
      'the build leaves the mods of snowOnly out unless it is called with -Snow')
check('$Version = "$Version-$kind"' in b and '$b.Pack($made, $name, $Version' in b and "'HustleCity-Complete-Edition'" not in b and 'HustleCity-Complete-Edition.' not in b, 'the build writes the version into the number and into every file name itself')
check("'..\\docs\\SETUP-SNOW.md' } else { '..\\docs\\SETUP.md' }" in b and "'RELEASE-NOTES-SNOW.md' } else { 'RELEASE-NOTES.md' }" in b and '$folder $notes' in b, 'each version gets its own guide, and its own release page is looked through')
check('(for Valoria Weather)' not in link['VODKA Continued']['settings'] and 'Only with the snow version' in link['VODKA Continued']['settings'], 'VODKA: the Rain fix is only turned off for the snow version')
notes = out['RELEASE-NOTES-SNOW.md']
for m in pack['mods']:
    if m['id'] != 'hustlecity': check(row({'outfit-bag': 'the outfit bag'}.get(m['id'], m['name'])) is not None, 'in MODS.md: ' + m['name'])
heist = 'Bank Heist Mod by SIEMIPIER'
for n in ('../README.md', '../docs/SETUP.md', '../docs/SETUP-SNOW.md', '../docs/CREDITS.md', 'RELEASE-NOTES.md', 'RELEASE-NOTES-SNOW.md', 'make_files_zip.py'):
    check(heist in out[n] and 'https://github.com/SIEMIPIER/Bank-Heist-Mod' in out[n], 'the public credit its licence asks for: ' + n)
front = rd('../README.md')
for m in pack['mods']: check('| %s | %s | %s |' % (m['version'], m['author'], m['licence']) in front and m['name'] in front and m['url'] in front, 'on the front page with author, version and licence: ' + m['name'])
for i in snow_only:
    m = next(x for x in pack['mods'] if x['id'] == i)
    check(('%s](%s) (snow version only)' % (m['name'], m['url'])) in front and '## Two versions' in front and '**No snow**' in front and '**Snow**' in front, 'the front page says that there are two versions, and which mod only the snow version has: ' + m['name'])
    check(any(l.startswith('| **%s**' % m['name']) and 'snow version' in l for l in out['../docs/MODS.md'].split('\n')), 'MODS.md says that it is only in the snow version: ' + m['name'])
check('ClemEsBot1' in front and 'ClemEsBot1' in out['../docs/CREDITS.md'], 'who makes VODKA Continued is named')
for n in ('RELEASE-NOTES.md', 'RELEASE-NOTES-SNOW.md'): check('sylvester' in out[n] and 'CC BY-NC 4.0' in out[n], 'VICEHUSTLING is named on the release page: ' + n)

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

# 4b. the patches kept in the repo: named in the list, whole, and only of mods whose authors do not forbid it
kept = sorted(os.listdir(os.path.join(up, 'patches')))
named = {c['patchFile']: c for c in changes['changes'] if 'patchFile' in c}
check(kept == ['subwoofer.json', 'vi-emotes.json', 'vise-list.json'], 'the patches that are kept: %s' % kept)
check('tuned-exhaust.json' not in kept and row('Tuned Exhaust').startswith('No'), 'Tuned Exhaust: its author allows no changes, so no patch')
for n in kept:
    q = json.loads(rd('patches/' + n))
    check(n in named and sorted(q) == ['from', 'put', 'to'] and all(re.match('^[0-9a-f]{64}$', q[k]) for k in ('from', 'to')) and q['from'] != q['to'], 'patch: in the list, with both hashes: ' + n)
    check(all((isinstance(x, str) and x) or (isinstance(x, list) and len(x) == 2 and x[0] >= 0 and x[1] >= make_patch.K) for x in q['put']), 'patch: only our text and places: ' + n)
    link_ = [l for l in links['links'] if named[n]['path'] in [s.split('/', 1)[1] for s in l['look']] or named[n]['mod'].startswith(l['name'] + ' ' + l['version'] + ' ')]      # by the file that shows the mod, or by its name and version (VISE: its list file is not what shows it)
    check(len(link_) == 1 and link_[0]['version'] in named[n]['mod'], 'patch: for the version that is linked: ' + n)
check('"$PSScriptRoot\\patches"' in rd('build.ps1'), 'the build takes the kept patches')

import name_changes
theirs = '[foot]\nC = LOOK  # looks\nX = A\n[car]\nG = HORN\n'
mine = '[foot]\n# a note\nC = SHOULDER\nX = A\nBackslash = CAM\n[car]\n'
want = [('foot', 'C = LOOK', 'C = SHOULDER'), ('foot', '', 'Backslash = CAM'), ('car', 'G = HORN', '')]
check(sorted((c['section'], c['was'], c['becomes']) for c in name_changes.draft(theirs, mine)) == sorted(want), 'keys: the draft names what differs')
check(all(c['why'] == '' for c in name_changes.draft(theirs, mine)), 'keys: every reason still has to be written')

# 4c. the old HustleCity files that the installer moves out of the way: only names of our own, never a file of the pack or of another mod
gone = json.loads(rd('gone.json'))['gone']
ours_rx = re.search(r'OursByName\(string path\)\s*\{\s*return System\.Text\.RegularExpressions\.Regex\.IsMatch\(path, "([^"]+)"\)', rd('src/Core.cs')).group(1).replace('\\\\', '\\')
ours = re.compile(ours_rx)
check(len(gone) > 30 and gone == sorted(set(gone)), 'old files: %d, each once, in order' % len(gone))
check(all(ours.match(p) for p in gone), 'old files: every one has a name of HustleCity\'s own %s' % [p for p in gone if not ours.match(p)])
for p in ['scripts/bhm.luau', 'scripts/lib/bhm_heist.luau', 'scripts/quick_draw.luau', 'scripts/vi_emotes.luau', 'scripts/hcx.luau', 'scripts/HC_trap.luau', 'mods/hc_x.dll', 'plugins/hc_dive.asi', 'scripts/.data/hc_save.json',
          'scripts/.data/drug_empire.json', 'scripts/hc_config.json', 'scripts/hc_ui/../x.png', 'scripts/lib/sub/hc_x.luau', 'scripts/subwoofer.luau', 'mods/carswap.dll', 'vise.ini', 'scripts/drug_x.luau/y']:
    check(not ours.match(p), 'old files: cannot name ' + p)
others = [(m['name'], q) for m in pack['mods'] if m['id'] != 'hustlecity' for q in m.get('files', []) + m.get('changed', []) + m.get('ifTheirs', [])] + [(n['what'], q) for n in pack['notOurs'] for q in n['files']]
hit = [(p, n) for p in gone for n, q in others if pattern(q).match(p)]
check(not hit, 'old files: none is a file of another mod in the pack %s' % hit)
looks = {s.split('/', 1)[1].lower(): l['name'] for l in links['links'] for s in l['look'] if s.startswith('vodka/')}
check(not [p for p in gone if p.lower() in looks], 'old files: none is the file a linked mod is known by')
check(not [p for p in gone if fits(pack['never'], p) or any(p.startswith(f) for f in pack['skipFolders'])], 'old files: none is progress or a folder that is never touched')
check('$b.AddGone(' in rd('build.ps1') and rd('build.ps1').find('$b.AddGone(') > rd('build.ps1').find('$b.PlanPublic('), 'the build reads the list after the plan, so a file the pack carries stops it')
check(re.match(r'^[0-9]{1,12}$', pack.get('updates', '')) is not None, 'updates: GitHub\'s number of the repo, no name')

# 5. guide, and code nobody can compile here
check(subprocess.run([sys.executable, '-I', os.path.join(up, 'make_setup.py'), '--check']).returncode == 0, 'the two guides and the two release pages fit the lists')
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
keys = os.path.join(up, '..', 'art', 'make_keys.py')
check(subprocess.run([sys.executable, '-I', keys, '--check']).returncode == 0, 'docs/KEYS.md and the key pictures come from one list')
# 6. nothing leaves the build unseen, and a false alarm is one named file with a reason
b = rd('build.ps1').split('#>')[1]
check(b.find('make_files_zip.py') < b.find('pii_check.py') and "throw" in b[b.find('pii_check.py'):][:300], 'the build looks through everything it made, the files zip too, and stops at a hit')
why = False
for l in rd('pii_allow.txt').split('\n'):
    if l.startswith('allow:'):
        t = l[6:].strip(); re.compile(t)
        check(why and '!/' in t and re.search(r'(absolute|user|network) path|127|email|mac address|zip comment|run file', t) and not re.search(r': \(?([^)]*\|)?(name|host)\b|\.\*', t), 'false alarm with a reason, for one file: ' + t[:70])
    why = l.startswith('#') or (why and l.startswith('allow:'))
for n in ('build.ps1', 'common.ps1', 'local-backup/backup.ps1'): check(rd(n).isascii(), n + ': plain ASCII')
print('LISTS GOOD' if not bad else '%d FAILED' % len(bad))
sys.exit(1 if bad else 0)
