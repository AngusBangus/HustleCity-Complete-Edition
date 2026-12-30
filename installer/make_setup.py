#!/usr/bin/env python3
"""Writes docs/SETUP.md and installer/RELEASE-NOTES.md from pack.json, links.json and changes.json, so that the guide, the release page and the installer say the same. --check only compares."""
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
vodka, vise, net = by.pop('VODKA Continued'), by.pop('VISE'), by.pop('.NET 10 Desktop Runtime, x64')
last = by.pop('Leonida Outfitters (Wardrobe Studio)')
# What the launcher's button takes: its own changelog and texts (1.1.4), and Realistic Rain, which went with it. The script limit: luau_config.hpp and modding-guide.md of VISE 1.2.0.
shaders = '**Keep your foreign shaders.** The launcher has a button **Remove foreign shaders** in **PC Setup**. It also takes out shader files that a mod put into `shader-replace`: that is how we lost Realistic Rain on Glass. If you use such a mod, do not press it. A whole shader pack from another VODKA fork is different: the launcher warns that it can turn the world black, and then the button is right.'
scripts = '**Many scripts?** VISE only takes as many `.luau` scripts as `max_scripts` under `[luau]` in `vise.ini` allows. With more than that in the folder `scripts` it loads no new ones, and `vise.log` says so. In the source of VISE 1.2.0 the limit is 64 when the file names none, and it can go up to 256; we have not read that of 1.2.1. A `vise.ini` from an older version may still say 32. Close the game before you change it.'
p('# Setting it up', '', 'From nothing to the whole edition. Take your time: the first four steps are enough to play.', '',
  '## 1. What you need', '',
  '- GTA VI for PC, build **%s**, your own copy. Nothing of the game is in here' % pack['gameBuild'],
  '- Windows 10 or 11, 64 bit', '- NVIDIA RTX or AMD RX 6000 and newer, 8 GB of video memory: what VODKA asks for',
  '- Keyboard and mouse with a number pad', '- Single player only', '',
  '**Back up your saves first.** They are in `%LOCALAPPDATA%\\larp\\data`.', '',
  '## 2. VODKA Continued', '')
entry(vodka)
p('Start the game once with VODKA alone. If that does not work, mods will not mend it.', '', shaders, '',
  '## 3. VISE', '')
entry(vise)
p('If VISE asks later, at an update, whether it should move the `.asi` files out of `mods`, say **No**: they belong there.', '', scripts, '',
  '## 4. The pack', '',
  '1. Put `HustleCity-Complete-Edition.exe` and all `.partN.zip` files from the release into one folder.',
  '2. Close the game and the launcher. Start the `.exe`, check the two folders, **Install**. If VODKA or VISE is missing or not whole, it says so.',
  '3. Start the game. `Home` opens VISE, `F4` Kerosene, `Mouse 5` HustleCity\'s wheel. All keys: [KEYS](KEYS.md).', '',
  'If VICEHUSTLING is installed, uninstall it first: HustleCity is built on it, and the two cannot run together.', '',
  'Settings files you already have stay yours. That goes for `truekeys.ini` in the game folder too: to get the keys of this edition, move your own away and press **Install** again.', '',
  '**Windows will warn you**: the program is not signed. Compare it with `SHA256SUMS.txt` from the release (`Get-FileHash` in PowerShell) and decide for yourself. Leave your protection on. If your antivirus names a file, stop and tell us.', '',
  '**What it changes:** files in your VODKA folder and in the game folder, nothing else in Windows. Whatever it replaces, it keeps first, in `_backups\\Complete-Edition` in the VODKA folder. One file of the game itself is swapped, the one Truekeys needs: the game\'s own is kept beside it as `amd_fidelityfx_loader_xbox_original.dll`. It downloads nothing and sends nothing.', '',
  '**How to go back:** **Uninstall** in the same window takes our files out and puts everything back that was there before. VODKA, VISE and the mods you got from their authors stay: those have their own way out. In the game, take the extra bags out of your trunks first (Realistic Trunks). If the power goes out in the middle, the next Install or Uninstall repairs it.', '',
  '### What is in the pack', '', '| Mod | Version | Author | Licence | Changed by us |', '|---|---|---|---|---|')
for m in pack['mods']:
    n = '[%s](%s)' % (m['name'], m['url']) if m['url'] else m['name']
    p('| %s | %s | %s | %s | %s |' % (n, m['version'], m['author'], m['licence'], m.get('changes', 'Settings only' if any(s.get('set') or s.get('add') for s in m.get('settings', [])) else '')))
p('', 'The licence texts are in `Complete Edition\\licenses` in your VODKA folder. The source code that the GPL and AGPL ask for is in `HustleCity-Complete-Edition.sources.zip` beside the parts.', '')
thanks = [m for m in pack['mods'] if m.get('credit')]
if thanks: p('With thanks, as their authors ask:', '', *['- ' + m['credit'] for m in thanks], '')
notes = [m for m in pack['mods'] if m.get('note')]
if notes: p('Good to know:', '', *['- **%s:** %s' % (m['name'], m['note']) for m in notes], '')
p('## 5. .NET 10', '', 'Only for the subwoofer mod. Without that mod, skip this.', '')
entry(net)
p('## 6. The mods from their authors', '',
  'These may not be passed on, or we could not find out. Please get them from the pages below, the way each page wants it: that way their authors see that you use them. All of them are optional. One at a time, and a look into the game after each.', '',
  'In the installer, **Get the other mods** shows this list, opens the page and looks whether the mod is there. It downloads nothing.', '',
  'We use the version named here. A newer one may be better or may not fit; our changes only go onto the version named.', '')
for m in links:
    if m['name'] in by and m['url']: entry(m)
none = [m for m in links if m['name'] in by and not m['url']]
if none:
    p('### Without a page', '', 'We use these too, but know no page of the author. We neither pack nor link them.', '', *['- **%s** %s (%s): %s' % (m['name'], m['version'], m['author'], m['what'].lower()) for m in none], '')
p('## 7. Our small changes', '', 'Press **Add our small changes** once the mods are in. It changes only the files of a version it knows, and **Uninstall** takes the changes out again.', '')
for c in changes: p('- **%s:** %s%s' % (c['mod'], c['what'], ' (settings)' if 'set' in c else ' (only if the installer you have carries it)'))
p('', '## 8. Leonida Outfitters, last', '')
entry(last)
p('## If something is wrong', '', '1. Installer, **Verify**.', '2. Take the last mod out that you put in.', '3. `vise.log` in the VODKA folder and `mods\\ViceHook.log` say what failed.', '',
  'Fan-made. Not made or endorsed by Rockstar Games or Take-Two Interactive.', '')
setup = '\n'.join(o)

# The release page. Everybody whose mod is in the download is named here, before anybody downloads it.
mine = next(m for m in pack['mods'] if m['id'] == 'hustlecity')
o = []
p('# %s %s' % (pack['edition'], mine['version']), '',
  'For GTA VI on PC, build %s, with your own copy of the game. Single player only, free. Nothing of the game is in here, and nobody\'s saves.' % pack['gameBuild'], '',
  'A fresh start in one go: HustleCity and the mods whose authors allow passing them on, with keys and settings that fit together.', '',
  '## Get these first', '',
  '1. **Back up your saves:** `%LOCALAPPDATA%\\larp\\data`.',
  '2. **VODKA Continued %s** by %s: %s. Start the game with it once.' % (vodka['version'], vodka['author'], vodka['url']),
  '3. **VISE %s** by %s: %s. %s' % (vise['version'], vise['author'], vise['url'], vise['where']),
  '   ' + vise['settings'], '   ' + vise['note'],
  '4. Close the game and the launcher.', '', shaders, '', scripts, '',
  '## Two ways to put it in', '',
  '- **With the installer:** `HustleCity-Complete-Edition.exe`, `manifest.json` and every `.partN.zip` into one folder, then start the exe.',
  '- **Without an exe:** the `-files.zip` holds the same files, sorted by the folder they go into. Its README says where to copy them.', '',
  '`SETUP.txt` goes through the rest step by step.', '',
  '## What it changes, and how to go back', '',
  '- It puts files into your VODKA folder and into the game folder. It changes nothing else in Windows, downloads nothing and sends nothing.',
  '- It keeps every file it replaces. One file of the game itself is swapped, the one Truekeys needs; the game\'s own stays beside it under another name.',
  '- **Uninstall** in the same window puts everything back.',
  '- The exe is not signed, so Windows may warn about it. Compare your download with `SHA256SUMS.txt`. Leave your protection on; if it names a file, stop and tell us.', '',
  '## What is in it, and who made it', '', '| Mod | Version | Author | Licence |', '|---|---|---|---|')
for m in pack['mods']: p('| %s | %s | %s | %s |' % ('[%s](%s)' % (m['name'], m['url']) if m['url'] else m['name'], m['version'], m['author'], m['licence']))
p('', *['**%s.**' % m['credit'] for m in thanks if m['id'] == 'bankheist'])
p('', 'HustleCity is built on **VICEHUSTLING by sylvester** (CC BY-NC 4.0) and has been changed a great deal: never sell it. Everybody else whose work is in it: `licenses\\HustleCity\\CREDITS.txt`. Each mod\'s licence is in the folder `licenses`, the source of the GPL mods in the sources zip, and the files we changed are named in `SETUP.txt`.', '',
  'About %d more mods come from their authors\' own pages, because they may not be passed on or we could not find out. The installer lists them under **Get the other mods**. All of those are optional.' % (len(links) - 3), '',
  'Fan-made. Not made or endorsed by Rockstar Games or Take-Two Interactive.', '')
for name, text in (('../docs/SETUP.md', setup), ('RELEASE-NOTES.md', '\n'.join(o))):
    path = os.path.join(here, *name.split('/'))
    if '--check' not in sys.argv: open(path, 'w', encoding='utf-8', newline='\n').write(text)
    elif not os.path.exists(path) or open(path, encoding='utf-8').read() != text: sys.exit(name + ' is old: python3 installer/make_setup.py')
