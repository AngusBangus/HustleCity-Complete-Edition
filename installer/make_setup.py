#!/usr/bin/env python3
"""Writes the guide and the release page from pack.json, links.json and changes.json, so that they and the installer say the same: docs/SETUP.md and
installer/RELEASE-NOTES.md for the version without snow, docs/SETUP-SNOW.md and installer/RELEASE-NOTES-SNOW.md for the one with it. The mods of
'snowOnly' in pack.json are the only difference, as in build.ps1. The third version is for players with a controller alone: docs/SETUP-CONTROLLER.md and
installer/RELEASE-NOTES-CONTROLLER.md. It is the no-snow version without the mods of 'keysOnly' (Truekeys), and without what links.json says only because
of them ('onlyWith'). Two blocks of README.md, between their marks, are made here too. --check only compares."""
import json, os, sys
here = os.path.dirname(os.path.abspath(__file__))
rd = lambda n: json.load(open(os.path.join(here, n), encoding='utf-8'))
pack, links, changes = rd('pack.json'), rd('links.json')['links'], rd('changes.json')['changes']
def entry(p, m):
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

# Said on the front page and on both release pages, in the same words. Not in the guide yet: the guide is also SETUP.txt inside the built installer, and it goes in with the next build.
# The scanners: the owner read VirusTotal for every program file of the mods on December 30, 2026.
gone = '**Sprint Indoors and Hotel Fast Travel is no longer in the download:** 20 of 52 virus scanners flag its file. It is linked instead.'
scan = '**What virus scanners say.** On December 30, 2026 we looked up every program file of the mods in the download on VirusTotal. Apart from Sprint Indoors, each was flagged by 0 to 3 scanners. We do not know whether those alarms are false. The installer\'s own `.exe` is new with every build and was not looked up. Leave your protection on; if it names a file, stop and tell us.'
# The controller: Truekeys 0.6.3, crates/controls/src/device.rs and hooks.rs (QUIET_MS 400, HOST_PAD_FAR 0.5), vodka.rs, and its README ("Controller", "VODKA").
# Verify, Install and Uninstall after the file swap: tried with the built installer in made-up folders, Dec 30, 2026.
# The release page names the file, the front page links it: no address of the repo goes into a text that the build looks through.
# Changing keys, the part that is the same with and without Truekeys: the key_ lines of scripts/lib/hc_config.luau (Windows key codes).
ownkeys = ['- **HustleCity\'s own keys:** `scripts\\lib\\hc_config.luau` in the VODKA folder, the lines that begin with `key_`. The number is the Windows code of the key: `key_yes = 0x59` is Y. Start the game again after a change. Installing the pack again may put its own file back, so keep yours.',
    '- **Other mods** have their own settings files; the guide names them mod by mod.',
    '- %(keys)s shows every key that is taken, so you can pick a free one.', '']
pad = lambda keys, map: [l.replace('%(keys)s', keys).replace('%(map)s', map) for l in ['## Playing with a controller', '',
    'Truekeys sets the keys of this edition. It lets a controller through only while keyboard and mouse are left alone and the game is the window in front. Any key, mouse button or move of the mouse gives the game back to the keyboard, and the controller does nothing until you take it up again. That is how Truekeys 0.6.3 works, not a fault of your controller.', '',
    '**To keep Truekeys and use the controller:** keep the game in front, take your hands off keyboard and mouse, press a button or push a stick all the way, and wait half a second.', '',
    '**To play without Truekeys,** with the game and the launcher closed:', '',
    '1. Open the game folder, the one with `%s`.' % pack['gameExe'],
    '2. Delete `amd_fidelityfx_loader_xbox.dll`. That file is Truekeys.',
    '3. Rename `amd_fidelityfx_loader_xbox_original.dll` to `amd_fidelityfx_loader_xbox.dll`. That is the game\'s own file, which the installer kept. Never delete it.',
    '4. Start the game. Truekeys no longer starts with it.', '',
    '`truekeys.ini` has no line that does the same. `host_pad = keep` is no way round: its author says that the buttons then lose actions.', '',
    '**What you lose:** the keyboard keys of this edition are set through Truekeys. Without it the game\'s own controls apply, and keys in %(keys)s that come from `truekeys.ini` no longer fit.', '',
    '**Keyboard and mouse without Truekeys:** our guide had you turn VODKA\'s own keyboard bindings off, and Truekeys does the same by itself: it writes `Enabled = 0  # truekeys; before: ...` into VODKA\'s `bindings.ini`. Taken out this way, it does not put that back. With a controller alone you do not need it. For keyboard and mouse, turn VODKA\'s own keyboard bindings on again in the launcher\'s settings, or set that line back to what stands after `before:`.', '',
    '**The installer afterwards:** **Verify** names that one file as changed. **Install** puts Truekeys back. **Uninstall** works as before.', '',
    'HustleCity itself works with a controller only in part: %(map)s shows what. We are working on it. Nobody here has tried this with a controller in the game yet: it is read from Truekeys\' source and its README.', '',
    # Changing keys: the head of the pack's truekeys.ini ("Saved changes apply in the running game within a second"), and the key_ lines of scripts/lib/hc_config.luau (Windows key codes).
    '## Changing keys', '',
    'Every key is set in a text file that you can open with Notepad. Keep a copy of a file before you change it.', '',
    '- **The game\'s keys** (walk, shoot, drive, phone, weapons): `truekeys.ini` in the game folder. One line a key, for example `X = tap:key:Tab`. The top of the file explains the words. A saved change works in the running game within a second. It sets keyboard and mouse only, not a controller\'s buttons.',
    *ownkeys]]

# The version for a controller alone. Every sentence of it is read from files, none was seen in the game: the brake and the panels from the scripts of
# HustleCity 0.2.1.1 (hc_point.luau, hc_m_dropoff.luau, hc_m_menu.luau) and drug_inv.c, the menus from our vise-menu-settings.json, VISE's issues 415 and 547
# and Kerosene's own text, VODKA's keyboard mode from its bindings file and Truekeys' vodka.rs.
def alone(keys, map, tk):
    return [l.replace('%(keys)s', keys).replace('%(map)s', map) for l in ['## Playing with a controller', '',
    '**Nobody has tried this version with a controller in the game yet.** What stands here is read from the files of HustleCity %s and from the source of Truekeys. If something does not work, tell us what you pressed and which controller you have.' % next(m for m in pack['mods'] if m['id'] == 'hustlecity')['version'], '',
    '%s is not in this version. In the other versions it lets a controller through only while keyboard and mouse are left alone, and that is why this version exists. Here the game\'s own controls apply: the last table of %%(map)s shows them.' % tk['name'], '',
    '**The keyboard keys of this edition do not apply.** They are set in `truekeys.ini`, which is not in this version. So the keys in %(keys)s that the game itself answers to do not fit here, and Num Lock does not matter for them. HustleCity reads its own keys itself, and so do the mod menus as far as we know; nobody has tried them without Truekeys.', '',
    '**HustleCity works with a controller only in part:** %(map)s shows what works, and names what has keys or the mouse only. So keep a keyboard within reach. Two faults we know of in HustleCity 0.2.1.1:', '',
    '- **The pack and your files hear only keys.** You can open them from TRAP with the controller, but no button moves in them or closes them. While one is open, the game\'s controls are held: on foot you can walk and nothing else. Right click, `Ctrl` or `Backspace` closes it.',
    '- **The brake at a drop-off.** With a customer in your car, holding `LT` holds all controls, steering too. Let go of `LT`, then of every button: it ends when all buttons are up, 1.5 seconds later at most.', '',
    '**Menus on the controller.** `RB` + `D-pad left` opens Kerosene; it keeps both buttons from the game for a moment. The VISE menu opens on buttons of the controller too. Which ones, we do not know: its settings name `RB` + `A`, `RB` + `D-pad left`, `LB` + `D-pad left` and `LB` + `D-pad right`, and until December 22, 2026 it was always `LB` + `D-pad right`, which is also HustleCity\'s TRAP. While the VISE menu is open, the game gets nothing from the controller; `B` closes it. If it gets in your way: VISE menu, Settings, "Xbox Gamepad Navigation" off. On the keyboard, `Home` opens VISE and `F4` Kerosene.', '',
    '**Sit Anywhere,** if you add it: **Add our small changes** sets it to the keyboard only, so sitting is on `F6`.', '',
    '**If %s was in this game folder before:** it turned VODKA\'s own keyboard bindings off and wrote `Enabled = 0  # truekeys; before: ...` into VODKA\'s `bindings.ini`. Taking it out does not put that back. With a controller alone you do not need it. For the keyboard, turn VODKA\'s own keyboard bindings on again in the launcher\'s settings, or set that line back to what stands after `before:`. The keys are then VODKA\'s, not ours.' % tk['name'], '',
    '**For keyboard and mouse** take one of the other two versions, with `no-snow` or `snow` in their file names: those have %s and the keys of this edition.' % tk['name'], '',
    '## Changing keys', '',
    'Keep a copy of a file before you change it. The files open with Notepad.', '',
    '- **The game\'s keys and buttons:** in the other versions `truekeys.ini` sets them, for keyboard and mouse only. It is not in this version, and it never set a controller\'s buttons. We know no file in this pack that sets a controller\'s buttons.',
    *ownkeys]]

KINDS = {'no-snow': ('../docs/SETUP.md', 'RELEASE-NOTES.md'), 'snow': ('../docs/SETUP-SNOW.md', 'RELEASE-NOTES-SNOW.md'), 'controller': ('../docs/SETUP-CONTROLLER.md', 'RELEASE-NOTES-CONTROLLER.md')}
def texts(kind):
    """The guide and the release page of one version: no-snow, snow or controller."""
    snow, lone = kind == 'snow', kind == 'controller'
    name = 'HustleCity-Complete-Edition-' + kind
    out = pack['keysOnly'] if lone else []      # in no way in this version: not packed, not linked
    mods = [m for m in pack['mods'] if (snow or m['id'] not in pack['snowOnly']) and m['id'] not in out]
    # what a link says only because of a mod that is not in this version goes out, as Builder.Without does it
    def said(l):
        s = l['settings']
        for i, t in l.get('onlyWith', {}).items():
            if s.count(t) != 1: sys.exit('links.json, onlyWith: not exactly once in the settings of %s: %s' % (l['name'], t))
            if i in out: s = s.replace(t, '').strip()
        return dict(l, settings=s)
    vodka_ = said(vodka)
    # what the no-snow version leaves out is linked, as Builder.PlanPublic does it: 'settings' in pack.json is a list of files, not a sentence
    left = [dict(m, settings='', note='The snow version of this edition has it in the pack. ' + m['note']) for m in pack['mods'] if not snow and m['id'] in pack['snowOnly']]
    others = [m for m in links if m['name'] in by] + left
    only = ', '.join('[%s](%s) by %s' % (m['name'], m['url'], m['author']) for m in pack['mods'] if m['id'] in pack['snowOnly'])
    change = 'To change from one version to the other, press **Uninstall** with the one you have, then install the other.'
    if snow: which = '**This is the version WITH snow.** It has one mod more than the version without: %s (snow and seasons). `Insert` opens its menu, where the amount of snow is set. The same edition without snow has `no-snow` in its file names. Everything else is the same. %s' % (only, change)
    elif lone:
        tk = next(m for m in pack['mods'] if m['id'] in out)
        (own, kept), = ((k.lstrip('/'), v) for k, v in tk['keep'].items())
        which = '**This is the CONTROLLER version.** It is for playing with a controller only. It is the version without snow with one mod less: [%s](%s) by %s is not in it, because it lets a controller through only while keyboard and mouse are left alone. So the keyboard keys of this edition, which `truekeys.ini` sets, do not apply here, and the game\'s own controls do. **Nobody has tried this version with a controller in the game yet.** For keyboard and mouse, take the version with `no-snow` or `snow` in its file names. The snow is one mod, %s; the snow version has it and %s. %s' % (tk['name'], tk['url'], tk['author'], only, tk['name'], change)
    else: which = '**This is the version WITHOUT snow.** The same edition with snow has `snow` in its file names instead of `no-snow`. The snow is one mod, %s. If you want it later, get it from its author\'s page, or take the snow version. Everything else is the same. %s' % (only, change)
    o = []
    def p(*l): o.extend(l)
    p('# Setting it up', '', 'From nothing to the whole edition. Take your time: the first four steps are enough to play.', '', which, '',
      '## 1. What you need', '',
      '- GTA VI for PC, build **%s**, your own copy. Nothing of the game is in here' % pack['gameBuild'],
      '- Windows 10 or 11, 64 bit', '- NVIDIA RTX or AMD RX 6000 and newer, 8 GB of video memory: what VODKA asks for',
      *(['- A controller. HustleCity itself reads Xbox controllers and the DualSense', '- A keyboard within reach: parts of HustleCity and most mod menus have keys only'] if lone else ['- Keyboard and mouse with a number pad']), '- Single player only', '',
      '**Back up your saves first.** They are in `%LOCALAPPDATA%\\larp\\data`.', '',
      '## 2. VODKA Continued', '')
    entry(p, vodka_)
    if lone: p('Leave VODKA\'s own keyboard bindings as they are. The other versions have you turn them off because %s does the keys there; this version has no %s.' % (tk['name'], tk['name']), '')
    p('Start the game once with VODKA alone. If that does not work, mods will not mend it.', '', shaders, '',
      '## 3. VISE', '')
    entry(p, vise)
    p('If VISE asks later, at an update, whether it should move the `.asi` files out of `mods`, say **No**: they belong there.', '', scripts, '',
      '## 4. The pack', '',
      '1. Put `' + name + '.exe` and all `.partN.zip` files from the release into one folder.',
      '2. Close the game and the launcher. Start the `.exe`, check the two folders, **Install**. If VODKA or VISE is missing or not whole, it says so.',
      '3. Start the game. On the controller, `RB` + `D-pad left` opens Kerosene. On the keyboard, `Home` opens VISE and `F4` Kerosene. What works with a controller: [Playing with a controller](#playing-with-a-controller), further down.' if lone else
      '3. Start the game. `Home` opens VISE, `F4` Kerosene, `Mouse 5` HustleCity\'s wheel. All keys: [KEYS](KEYS.md).', '',
      'If VICEHUSTLING is installed, uninstall it first: HustleCity is built on it, and the two cannot run together.', '',
      'Settings files you already have stay yours.' + ('' if lone else ' That goes for `truekeys.ini` in the game folder too: to get the keys of this edition, move your own away and press **Install** again.'), '',
      '**Windows will warn you**: the program is not signed. Compare it with `SHA256SUMS.txt` from the release (`Get-FileHash` in PowerShell) and decide for yourself. Leave your protection on. If your antivirus names a file, stop and tell us.', '',
      *(['**What it changes:** files in your VODKA folder, nothing else in Windows. Whatever it replaces, it keeps first, in `_backups\\Complete-Edition` in the VODKA folder. In this version nothing goes into the game folder, and no file of the game itself is swapped. It downloads nothing and sends nothing.', '',
         '**If %s is in your game folder already,** from another version of this edition or put in by yourself: the installer sees `%s` there, says so and changes nothing. Press **Uninstall** with the version you have first, then **Install** with this one. If you put %s in yourself, take it out the way its author says. `%s` is the game\'s own `%s`: never delete it.' % (tk['name'], kept, tk['name'], kept, own)] if lone else
        ['**What it changes:** files in your VODKA folder and in the game folder, nothing else in Windows. Whatever it replaces, it keeps first, in `_backups\\Complete-Edition` in the VODKA folder. One file of the game itself is swapped, the one Truekeys needs: the game\'s own is kept beside it as `amd_fidelityfx_loader_xbox_original.dll`. It downloads nothing and sends nothing.']), '',
      '**How to go back:** **Uninstall** in the same window takes our files out and puts everything back that was there before. VODKA, VISE and the mods you got from their authors stay: those have their own way out. In the game, take the extra bags out of your trunks first (Realistic Trunks). If the power goes out in the middle, the next Install or Uninstall repairs it.', '',
      '### What is in the pack', '', '| Mod | Version | Author | Licence | Changed by us |', '|---|---|---|---|---|')
    for m in mods:
        n = '[%s](%s)' % (m['name'], m['url']) if m['url'] else m['name']
        p('| %s | %s | %s | %s | %s |' % (n, m['version'], m['author'], m['licence'], m.get('changes', 'Settings only' if any(s.get('set') or s.get('add') for s in m.get('settings', [])) else '')))
    if lone: p('', 'Not in this version: [%s](%s) by %s. The other two versions have it.' % (tk['name'], tk['url'], tk['author']))
    p('', 'The licence texts are in `Complete Edition\\licenses` in your VODKA folder. The source code that the GPL and AGPL ask for is in `' + name + '.sources.zip` beside the parts.', '')
    thanks = [m for m in mods if m.get('credit')]
    if thanks: p('With thanks, as their authors ask:', '', *['- ' + m['credit'] for m in thanks], '')
    notes = [m for m in mods if m.get('note')]
    if notes: p('Good to know:', '', *['- **%s:** %s' % (m['name'], m['note']) for m in notes], '')
    if lone: p(*alone('[KEYS](KEYS.md)', '[the controller map](KEYS.md#controller)', tk))
    p('## 5. .NET 10', '', 'Only for the subwoofer mod. Without that mod, skip this.', '')
    entry(p, net)
    p('## 6. The mods from their authors', '',
      'These may not be passed on, or we could not find out. Please get them from the pages below, the way each page wants it: that way their authors see that you use them. All of them are optional. One at a time, and a look into the game after each.', '',
      'In the installer, **Get the other mods** shows this list, opens the page and looks whether the mod is there. It downloads nothing.', '',
      'We use the version named here. A newer one may be better or may not fit; our changes only go onto the version named.', '')
    for m in others:
        if m['url']: entry(p, m)
    none = [m for m in others if not m['url']]
    if none:
        p('### Without a page', '', 'We use these too, but know no page of the author. We neither pack nor link them.', '', *['- **%s** %s (%s): %s' % (m['name'], m['version'], m['author'], m['what'].lower()) for m in none], '')
    p('## 7. Our small changes', '', 'Press **Add our small changes** once the mods are in. It changes only the files of a version it knows, and **Uninstall** takes the changes out again.', '')
    for c in changes: p('- **%s:** %s%s' % (c['mod'], c['what'], ' (settings)' if 'set' in c else ' (only if the installer you have carries it)'))
    p('', '## 8. Leonida Outfitters, last', '')
    entry(p, last)
    p('## If something is wrong', '', '1. Installer, **Verify**.', '2. Take the last mod out that you put in.', '3. `vise.log` in the VODKA folder and `mods\\ViceHook.log` say what failed.', '',
      'Fan-made. Not made or endorsed by Rockstar Games or Take-Two Interactive.', '')
    setup = '\n'.join(o)

    # The release page. Everybody whose mod is in the download is named here, before anybody downloads it.
    mine = next(m for m in mods if m['id'] == 'hustlecity')
    o = []
    def p(*l): o.extend(l)
    p('# %s %s: %s' % (pack['edition'], mine['version'], {'snow': 'SNOW', 'no-snow': 'NO SNOW', 'controller': 'CONTROLLER'}[kind]), '', which, '', gone, '', scan, '',
      'For GTA VI on PC, build %s, with your own copy of the game. Single player only, free. Nothing of the game is in here, and nobody\'s saves.' % pack['gameBuild'], '',
      'A fresh start in one go: HustleCity and the mods whose authors allow passing them on, with keys and settings that fit together.', '',
      '## Get these first', '',
      '1. **Back up your saves:** `%LOCALAPPDATA%\\larp\\data`.',
      '2. **VODKA Continued %s** by %s: %s. Start the game with it once.' % (vodka['version'], vodka['author'], vodka['url']) + (' Leave its own keyboard bindings as they are.' if lone else ''),
      '3. **VISE %s** by %s: %s. %s' % (vise['version'], vise['author'], vise['url'], vise['where']),
      '   ' + vise['settings'], '   ' + vise['note'],
      '4. Close the game and the launcher.', '', shaders, '', scripts, '',
      '## Two ways to put it in', '',
      '- **With the installer:** `' + name + '.exe`, `manifest.json` and every `.partN.zip` into one folder, then start the exe.',
      '- **Without an exe:** the `-files.zip` holds the same files, sorted by the folder they go into. Its README says where to copy them.', '',
      '`SETUP.txt` goes through the rest step by step.', '',
      '## What it changes, and how to go back', '',
      *(['- It puts files into your VODKA folder. It changes nothing else in Windows, downloads nothing and sends nothing.',
         '- It keeps every file it replaces. In this version nothing goes into the game folder, and no file of the game itself is swapped.',
         '- If %s is in your game folder already, the installer sees `%s` there, says so and changes nothing. Press **Uninstall** with the version you have first. That file is the game\'s own: never delete it.' % (tk['name'], kept)] if lone else
        ['- It puts files into your VODKA folder and into the game folder. It changes nothing else in Windows, downloads nothing and sends nothing.',
         '- It keeps every file it replaces. One file of the game itself is swapped, the one Truekeys needs; the game\'s own stays beside it under another name.']),
      '- **Uninstall** in the same window puts everything back.',
      '- The exe is not signed, so Windows may warn about it. Compare your download with `SHA256SUMS.txt`. Leave your protection on; if it names a file, stop and tell us.', '',
      *(alone('`docs/KEYS.md` in this repo', 'the controller map in `docs/KEYS.md`', tk) if lone else pad('`docs/KEYS.md` in this repo', 'the controller map in `docs/KEYS.md`')), '## What is in it, and who made it', '', '| Mod | Version | Author | Licence |', '|---|---|---|---|')
    for m in mods: p('| %s | %s | %s | %s |' % ('[%s](%s)' % (m['name'], m['url']) if m['url'] else m['name'], m['version'], m['author'], m['licence']))
    p('', *['**%s.**' % m['credit'] for m in thanks if m['id'] == 'bankheist'])
    p('', 'HustleCity is built on **VICEHUSTLING by sylvester** (CC BY-NC 4.0) and has been changed a great deal: never sell it. Everybody else whose work is in it: `licenses\\HustleCity\\CREDITS.txt`. Each mod\'s licence is in the folder `licenses`, the source of the GPL mods in the sources zip, and the files we changed are named in `SETUP.txt`.', '',
      'About %d more mods come from their authors\' own pages, because they may not be passed on or we could not find out. The installer lists them under **Get the other mods**. All of those are optional.' % (len(others) + 1), '',
      'Fan-made. Not made or endorsed by Rockstar Games or Take-Two Interactive.', '')
    return setup, '\n'.join(o)

# The front page: only the two blocks between their marks are made here; the rest of it is written by hand.
def front(old):
    for mark, lines in (('scanners', [gone, '', scan]), ('controller', pad('[KEYS](docs/KEYS.md)', '[the controller map](docs/KEYS.md#controller)')[:-1])):
        a, b = '<!-- %s: made by installer/make_setup.py -->\n' % mark, '\n<!-- /%s -->' % mark
        if old.count(a) != 1 or old.count(b) != 1: sys.exit('README.md has lost the marks of: ' + mark)
        old = old[:old.index(a) + len(a)] + '\n'.join(lines).replace('## Playing', '### Playing') + old[old.index(b):]
    return old
path = os.path.join(here, '..', 'README.md'); old = open(path, encoding='utf-8').read()
if '--check' not in sys.argv: open(path, 'w', encoding='utf-8', newline='\n').write(front(old))
elif front(old) != old: sys.exit('README.md is old: python3 installer/make_setup.py')

for kind in KINDS:
    for name, text in zip(KINDS[kind], texts(kind)):
        path = os.path.join(here, *name.split('/'))
        if '--check' not in sys.argv: open(path, 'w', encoding='utf-8', newline='\n').write(text)
        elif not os.path.exists(path) or open(path, encoding='utf-8').read() != text: sys.exit(name + ' is old: python3 installer/make_setup.py')
