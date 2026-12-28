#!/usr/bin/env python3
"""Writes docs/SETUP.md from pack.json, links.json and changes.json, so that the guide and the installer say the same. --check only compares."""
import json, os, sys
here = os.path.dirname(os.path.abspath(__file__))
rd = lambda n: json.load(open(os.path.join(here, n), encoding='utf-8'))
pack, links, changes = rd('pack.json'), rd('links.json')['links'], rd('changes.json')['changes']
o = []
def p(*l): o.extend(l)
def entry(m):
    p('### ' + m['name'], '', m['what'] + '.', '', '- Author: ' + m['author'])
    p('- Page: ' + (m['url'] or 'none known. If you know it, tell us'), '- Version we use: ' + m['version'], '- Where it goes: ' + m['where'])
    if m['settings']: p('- Settings: ' + m['settings'])
    if m['note']: p('- ' + m['note'])
    p('')
by = {m['name']: m for m in links}
vodka, net = by.pop('VODKA'), by.pop('.NET 10 Desktop Runtime, x64')
last = by.pop('Leonida Outfitters (Wardrobe Studio)')
p('# Setting it up', '', 'From nothing to the whole edition. Take your time: the first four steps are enough to play.', '',
  '## 1. What you need', '',
  '- GTA VI for PC, build **%s**, your own copy. Nothing of the game is in here' % pack['gameBuild'],
  '- Windows 10 or 11, 64 bit', '- NVIDIA RTX or AMD RX 6000 and newer, 8 GB of video memory: what VODKA asks for',
  '- Keyboard and mouse with a number pad', '- Single player only', '',
  '**Back up your saves first.** They are in `%LOCALAPPDATA%\\larp\\data`.', '',
  '## 2. VODKA', '')
entry(vodka)
p('Start the game once with VODKA alone. If that does not work, mods will not mend it.', '',
  '## 3. The pack', '',
  '1. Put `HustleCity-Complete-Edition.exe` and all `.partN.zip` files from the release into one folder.',
  '2. Close the game and the launcher. Start the `.exe`, check the two folders, **Install**.',
  '3. Start the game. `Home` opens VISE, `F4` Kerosene, `Mouse 5` HustleCity\'s wheel. All keys: [KEYS](KEYS.md).', '',
  'If VICEHUSTLING is installed, uninstall it first: HustleCity is built on it, and the two cannot run together.', '',
  'Settings files you already have stay yours. That goes for `truekeys.ini` in the game folder too: to get the keys of this edition, move your own away and press **Install** again.', '',
  '**Windows will warn you**: the program is not signed. Compare it with `SHA256SUMS.txt` from the release (`Get-FileHash` in PowerShell) and decide for yourself. Leave your protection on. If your antivirus names a file, stop and tell us.', '',
  '**Uninstall** in the same window puts everything back. In the game, take the extra bags out of your trunks first (Realistic Trunks). If the power goes out in the middle, the next Install or Uninstall repairs it.', '',
  '### What is in the pack', '', '| Mod | Version | Author | Licence | Changed by us |', '|---|---|---|---|---|')
for m in pack['mods']:
    n = '[%s](%s)' % (m['name'], m['url']) if m['url'] else m['name']
    p('| %s | %s | %s | %s | %s |' % (n, m['version'], m['author'], m['licence'], m.get('changes', 'Settings only' if any(s.get('set') or s.get('add') for s in m.get('settings', [])) or m.get('ours') else '')))
p('', 'The licence texts are in `Complete Edition\\licenses` in your VODKA folder. The source code that the GPL and AGPL ask for is in `HustleCity-Complete-Edition.sources.zip` beside the parts.', '')
notes = [m for m in pack['mods'] if m.get('note')]
if notes: p('Good to know:', '', *['- **%s:** %s' % (m['name'], m['note']) for m in notes], '')
p('## 4. .NET 10', '')
entry(net)
p('## 5. The mods from their authors', '',
  'These may not be passed on, or we could not find out. Please get them from the pages below, the way each page wants it: that way their authors see that you use them. All of them are optional. One at a time, and a look into the game after each.', '',
  'In the installer, **From their authors...** shows this list, opens the page and looks whether the mod is there. It downloads nothing.', '',
  'We use the version named here. A newer one may be better or may not fit; our changes only go onto the version named.', '')
for m in links:
    if m['name'] in by and m['url']: entry(m)
none = [m for m in links if m['name'] in by and not m['url']]
if none:
    p('### Without a page', '', 'We use these too, but know no page of the author. We neither pack nor link them.', '', *['- **%s** %s (%s): %s' % (m['name'], m['version'], m['author'], m['what'].lower()) for m in none], '')
p('## 6. Our small changes', '', 'Press **Add our small changes** once the mods are in. It changes only the files of a version it knows, and **Uninstall** takes the changes out again.', '')
for c in changes: p('- **%s:** %s%s' % (c['mod'], c['what'], ' (settings)' if 'set' in c else ' (only if the installer you have carries it)'))
p('', '## 7. Leonida Outfitters, last', '')
entry(last)
p('## If something is wrong', '', '1. Installer, **Check my files**.', '2. Take the last mod out that you put in.', '3. `vise.log` in the VODKA folder and `mods\\ViceHook.log` say what failed.', '',
  'Fan-made. Not made or endorsed by Rockstar Games or Take-Two Interactive.', '')
text, path = '\n'.join(o), os.path.join(here, '..', 'docs', 'SETUP.md')
if '--check' in sys.argv: sys.exit(0 if open(path, encoding='utf-8').read() == text else 'docs/SETUP.md is old: python3 installer/make_setup.py')
open(path, 'w', encoding='utf-8', newline='\n').write(text)
