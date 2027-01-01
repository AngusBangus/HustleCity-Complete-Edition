#!/usr/bin/env python3
"""Writes the guide and the release page from pack.json, links.json and changes.json, so that they and the installer say the same: docs/SETUP.md and
installer/RELEASE-NOTES.md for the version without snow, docs/SETUP-SNOW.md and installer/RELEASE-NOTES-SNOW.md for the one with it. The mods of
'snowOnly' in pack.json are the only difference, as in build.ps1. Two blocks of README.md, between their marks, are made here too. --check only compares."""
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
scripts = '**Many scripts?** VISE only takes as many `.luau` scripts as `max_scripts` under `[luau]` in `vise.ini` allows, and a `vise.ini` from an older version may still say 32. With more than that in the folder `scripts` it loads none of them when the game starts, not ours and not anybody else\'s: the phone apps do nothing. The installer counts them and raises the number by itself, up to the 256 that VISE can take; the old `vise.ini` is kept. If you copy the files by hand, raise it yourself.'

# Said on the front page, on both release pages and in the guide, in the same words.
# The scanners: the owner read VirusTotal for every program file of the mods on December 30, 2026.
# What is new: HustleCity's own RELEASE-NOTES-0.2.5.md. The script limit: tried with the 0.2.4 installer in a made-up folder on December 31, 2026 (38 scripts where vise.ini takes 32, and not a word), and VISE 1.2.0's source.
# Real Car Logos: seen by the owner in his game on December 30, 2026, with and without it.
new = ['## New in 0.2.5', '',
    '**An installer that lets you pick**', '',
    '- **Tick what you want, press Install.** All of it, HustleCity alone, or anything between. The list says what is in your folder, what is older, and what Install does with each mod.',
    '- **Updating and moving over from the standalone HustleCity is the same one click.** Do not uninstall anything first. Old files are moved to the backup folder, your progress and settings stay.',
    '- **Apps on the phone that stopped opening after an update:** VISE loads no script at all when there are more than its `vise.ini` allows, and the older installers did not look. This one counts them and raises the number, and keeps the old file.',
    '- **Take a tick off and press Install, and that mod comes out.** Truekeys too, which is what a controller needs: the game gets its own file back.',
    '- **A newer version that you got from a mod\'s author stays as it is.**',
    '- **The exe alone is enough.** It offers to download the part files it needs. HustleCity alone is about 32 MB; the bags are a part of their own.', '',
    '**In HustleCity, since 0.2.4**', '',
    '- **Gangs have houses.** Take a gang\'s last block and its house opens, with a marker on your map. Keep it and give it a job, or rob it and walk. The motor pool, one of the three jobs, does nothing yet.',
    '- **You pick who runs a beaten gang:** one of theirs, which can end the feud, or your own man.',
    '- **Burner,** an app of its own for your people\'s texts, and **Fork It Over,** a food app with a courier.',
    '- **Lose a fist fight and you are only knocked out:** you wake up nearby with some of your cash gone. Fist fights last longer, bullets are deadlier.',
    '- **Percocets** hold a bleeding wound for about four minutes.',
    '- **A switch for nearly every part:** TRAP, Settings. The first row turns the whole mod off and on again; your money, stock, turf and people are kept.',
    '- Nobody calls the police on a deal that nobody saw.',
    '- Fixed: no pay for sales after a death with an empty wallet, money that came while you were down, cash lost on a load, a click while you aim at somebody close, the grab after dropping a bottle, a police car that gave up too early.', '',
    '**Other mods:** Extended Trunk Outfits 1.1.2 (the version before could empty the trunk after a restart) and Wear Hat, Mask and Glasses Together 1.3.1.', '',
    'The controller support of HustleCity is that of 0.2.2. Nobody has tried it with a controller in the game yet.', '']
logos = '**Real Car Logos is no longer in the list:** with it installed, two newer car packs of Valoria (the RS 7 and the 1965 Mustang) showed wheels and no body in our game, and without it both were whole. The installer never put it in and does not take it out. If you have it and want those cars, take it out the way its own page says.'
updates = '**What it asks the internet.** When the installer starts, it asks GitHub once for the public list of this project\'s releases, to see whether a newer version of the same kind (no snow or snow) is out. Nothing about you, your PC or your game is sent. If a newer one is out, it asks you. Only after your yes does it download the new installer from GitHub into a new folder beside itself, compare it with the `SHA256SUMS.txt` of that release, and start it. If a part file it needs is not beside it, it tells you how large the download is, and after your yes gets it from the same release and compares it with the list built into the program. Without a connection it says nothing and works the same with the files that are there. It contacts nothing else.'
older = '**If HustleCity is there already,** put in by hand or by an older Complete Edition: start the installer and press **Install**. It sees what is there, ticks it, and brings it up to date. A mod that you got from somewhere else in another version, maybe a newer one, has no tick and stays as it is. Files of older HustleCity versions that this one no longer has are moved into `_backups\\Complete-Edition`, because left beside the new ones they can stop the phone apps from opening. Nothing is deleted, **Uninstall** puts them back, and your progress and your settings stay. Files of other mods are not touched. One old file of ours, `scripts\\quick_draw.luau`, has a name that could be another mod\'s, so the installer leaves it: delete it yourself if it is from HustleCity.'
gone = '**Sprint Indoors and Hotel Fast Travel is no longer in the download:** 20 of 52 virus scanners flag version 1.0.0 and 21 of 63 flag 1.1.0, Microsoft among them. We do not know whether they are right. It is linked instead.' + '\n\n' + logos
scan = '**What virus scanners say.** On December 30, 2026 we looked up every program file of the mods in the download of 0.2.1.1 on VirusTotal. Apart from Sprint Indoors, each was flagged by 0 to 3 scanners. We do not know whether those alarms are false. Four files are new since then and have not been looked up: HustleCity\'s own `drug-inv.asi` and `hc_inbox.asi`, `trunk_outfits.asi` of Extended Trunk Outfits 1.1.2 and `hat_mask_combo.asi` of Wear Hat, Mask and Glasses Together 1.3.1. The others are the same files, byte for byte, in 0.2.5 too. The installer\'s own `.exe` is new with every build and was not looked up. Leave your protection on; if it names a file, stop and tell us.'
# The controller: Truekeys 0.6.3, crates/controls/src/device.rs and hooks.rs (QUIET_MS 400, HOST_PAD_FAR 0.5), vodka.rs, and its README ("Controller", "VODKA").
# Verify, Install and Uninstall after the file swap: tried with the built installer in made-up folders, Dec 30, 2026.
# The release page names the file, the front page links it: no address of the repo goes into a text that the build looks through.
pad = lambda keys, map: [l.replace('%(keys)s', keys).replace('%(map)s', map) for l in ['## Playing with a controller', '',
    'Truekeys sets the keys of this edition. It lets a controller through only while keyboard and mouse are left alone and the game is the window in front. Any key, mouse button or move of the mouse gives the game back to the keyboard, and the controller does nothing until you take it up again. That is how Truekeys 0.6.3 works, not a fault of your controller.', '',
    '**To keep Truekeys and use the controller:** keep the game in front, take your hands off keyboard and mouse, press a button or push a stick all the way, and wait half a second.', '',
    '**To play without Truekeys,** take its tick off in the installer and press **Install**: the game\'s own file gets its name back. By hand, with the game and the launcher closed:', '',
    '1. Open the game folder, the one with `%s`.' % pack['gameExe'],
    '2. Delete `amd_fidelityfx_loader_xbox.dll`. That file is Truekeys.',
    '3. Rename `amd_fidelityfx_loader_xbox_original.dll` to `amd_fidelityfx_loader_xbox.dll`. That is the game\'s own file, which the installer kept. Never delete it.',
    '4. Start the game. Truekeys no longer starts with it.', '',
    '`truekeys.ini` has no line that does the same. `host_pad = keep` is no way round: its author says that the buttons then lose actions.', '',
    '**What you lose:** the keyboard keys of this edition are set through Truekeys. Without it the game\'s own controls apply, and keys in %(keys)s that come from `truekeys.ini` no longer fit.', '',
    '**Keyboard and mouse without Truekeys:** our guide had you turn VODKA\'s own keyboard bindings off, and Truekeys does the same by itself: it writes `Enabled = 0  # truekeys; before: ...` into VODKA\'s `bindings.ini`. Taken out this way, it does not put that back. With a controller alone you do not need it. For keyboard and mouse, turn VODKA\'s own keyboard bindings on again in the launcher\'s settings, or set that line back to what stands after `before:`.', '',
    '**The installer afterwards:** **Verify** names that one file as changed. **Install** puts Truekeys back. **Uninstall all** works as before.', '',
    'HustleCity itself works with a controller only in part: %(map)s shows what. Since 0.2.2 the wheel opens with RB held and D-pad down, and the D-pad, A and B work in the pack and your files. We are working on the rest. Nobody here has tried this with a controller in the game yet: it is read from our own code, and from Truekeys\' source and its README.', '',
    # Changing keys: the head of the pack's truekeys.ini ("Saved changes apply in the running game within a second"), and the key_ lines of scripts/lib/hc_config.luau (Windows key codes).
    '## Changing keys', '',
    'Every key is set in a text file that you can open with Notepad. Keep a copy of a file before you change it.', '',
    '- **The game\'s keys** (walk, shoot, drive, phone, weapons): `truekeys.ini` in the game folder. One line a key, for example `X = tap:key:Tab`. The top of the file explains the words. A saved change works in the running game within a second. It sets keyboard and mouse only, not a controller\'s buttons.',
    '- **HustleCity\'s own keys:** `scripts\\lib\\hc_config.luau` in the VODKA folder, the lines that begin with `key_`. The number is the Windows code of the key: `key_yes = 0x59` is Y. Start the game again after a change. Installing the pack again may put its own file back, so keep yours.',
    '- **Other mods** have their own settings files; the guide names them mod by mod.',
    '- %(keys)s shows every key that is taken, so you can pick a free one.', '']]

def texts(snow):
    """The guide and the release page of one version."""
    name = 'HustleCity-Complete-Edition-' + ('snow' if snow else 'no-snow')
    mods = [m for m in pack['mods'] if snow or m['id'] not in pack['snowOnly']]
    # what the no-snow version leaves out is linked, as Builder.PlanPublic does it: 'settings' in pack.json is a list of files, not a sentence
    left = [dict(m, settings='', note='The snow version of this edition has it in the pack. ' + m['note']) for m in pack['mods'] if m not in mods]
    others = [m for m in links if m['name'] in by] + left
    only = ', '.join('[%s](%s) by %s' % (m['name'], m['url'], m['author']) for m in pack['mods'] if m['id'] in pack['snowOnly'])
    change = 'To change from one version to the other, press **Uninstall all** with the one you have, then install the other.'
    if snow: which = '**This is the version WITH snow.** It has one mod more than the version without: %s (snow and seasons). `Insert` opens its menu, where the amount of snow is set. The same edition without snow has `no-snow` in its file names. Everything else is the same. %s' % (only, change)
    else: which = '**This is the version WITHOUT snow.** The same edition with snow has `snow` in its file names instead of `no-snow`. The snow is one mod, %s. If you want it later, get it from its author\'s page, or take the snow version. Everything else is the same. %s' % (only, change)
    o = []
    def p(*l): o.extend(l)
    p('# Setting it up', '', 'From nothing to the whole edition. Take your time: the first four steps are enough to play.', '', which, '',
      '## 1. What you need', '',
      '- GTA VI for PC, build **%s**, your own copy. Nothing of the game is in here' % pack['gameBuild'],
      '- Windows 10 or 11, 64 bit', '- NVIDIA RTX or AMD RX 6000 and newer, 8 GB of video memory: what VODKA asks for',
      '- Keyboard and mouse with a number pad', '- Single player only', '',
      '**Back up your saves first.** They are in `%LOCALAPPDATA%\\larp\\data`.', '',
      '## 2. VODKA Continued', '')
    entry(p, vodka)
    p('Start the game once with VODKA alone. If that does not work, mods will not mend it.', '', shaders, '',
      '## 3. VISE', '')
    entry(p, vise)
    p('If VISE asks later, at an update, whether it should move the `.asi` files out of `mods`, say **No**: they belong there.', '', scripts, '',
      '## 4. The pack', '',
      '1. Put `' + name + '.exe` and all `.partN.zip` files from the release into one folder. The `.exe` alone is enough too: it offers to download what it needs.',
      '2. Close the game and the launcher. Start the `.exe`, check the two folders, tick what you want (**Tick everything**, or **Only HustleCity**) and press **Install**. If VODKA or VISE is missing or not whole, it says so.',
      '3. Start the game. `Home` opens VISE, `F4` Kerosene, `Mouse 5` HustleCity\'s wheel. All keys: [KEYS](KEYS.md).', '',
      'If VICEHUSTLING is installed, uninstall it first: HustleCity is built on it, and the two cannot run together.', '',
      'Settings files you already have stay yours. That goes for `truekeys.ini` in the game folder too: to get the keys of this edition, move your own away and press **Install** again.', '',
      '**Windows will warn you**: the program is not signed. Compare it with `SHA256SUMS.txt` from the release (`Get-FileHash` in PowerShell) and decide for yourself. Leave your protection on. If your antivirus names a file, stop and tell us.', '', gone, '', scan, '',
      '**What it changes:** files in your VODKA folder and in the game folder, nothing else in Windows. Whatever it replaces, it keeps first, in `_backups\\Complete-Edition` in the VODKA folder. One file of the game itself is swapped, the one Truekeys needs: the game\'s own is kept beside it as `amd_fidelityfx_loader_xbox_original.dll`.', '', updates, '', older, '',
      '**How to go back:** take a tick off and press **Install**, and that one mod comes out. **Uninstall all** in the same window takes our files out and puts everything back that was there before. VODKA, VISE and the mods you got from their authors stay: those have their own way out. In the game, take the extra bags out of your trunks first (Realistic Trunks). If the power goes out in the middle, the next Install or Uninstall repairs it.', '',
      '### What is in the pack', '', '| Mod | Version | Author | Licence | Changed by us |', '|---|---|---|---|---|')
    for m in mods:
        n = '[%s](%s)' % (m['name'], m['url']) if m['url'] else m['name']
        p('| %s | %s | %s | %s | %s |' % (n, m['version'], m['author'], m['licence'], m.get('changes', 'Settings only' if any(s.get('set') or s.get('add') for s in m.get('settings', [])) else '')))
    p('', 'The licence texts are in `Complete Edition\\licenses` in your VODKA folder. The source code that the GPL and AGPL ask for is in `' + name + '.sources.zip` beside the parts.', '')
    thanks = [m for m in mods if m.get('credit')]
    if thanks: p('With thanks, as their authors ask:', '', *['- ' + m['credit'] for m in thanks], '')
    notes = [m for m in mods if m.get('note')]
    if notes: p('Good to know:', '', *['- **%s:** %s' % (m['name'], m['note']) for m in notes], '')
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
    p('## 7. Our small changes', '', '**Install** makes them too, for every mod that is there by then. After you put in more mods from their authors, press **Install** once more. It changes only the files of a version it knows, says which before it does, and **Uninstall all** takes the changes out again.', '')
    for c in changes: p('- **%s:** %s%s' % (c['mod'], c['what'], ' (settings)' if 'set' in c else ' (only if the installer you have carries it)'))
    p('', '## 8. Leonida Outfitters, last', '')
    entry(p, last)
    p(*pad('[KEYS](KEYS.md)', '[the controller map](KEYS.md#controller)'))
    p('## If something is wrong', '', '1. Installer, **Verify**, then **Install** if it names a file.', '2. Take the last mod out that you put in.', '3. `vise.log` in the VODKA folder and `mods\\ViceHook.log` say what failed.', '',
      'Fan-made. Not made or endorsed by Rockstar Games or Take-Two Interactive.', '')
    setup = '\n'.join(o)

    # The release page. Everybody whose mod is in the download is named here, before anybody downloads it.
    mine = next(m for m in mods if m['id'] == 'hustlecity')
    o = []
    def p(*l): o.extend(l)
    p('# %s %s: %s' % (pack['edition'], mine['version'], 'SNOW' if snow else 'NO SNOW'), '', which, '', *new, gone, '', scan, '',
      'For GTA VI on PC, build %s, with your own copy of the game. Single player only, free. Nothing of the game is in here, and nobody\'s saves.' % pack['gameBuild'], '',
      'A fresh start in one go: HustleCity and the mods whose authors allow passing them on, with keys and settings that fit together.', '',
      '## Get these first', '',
      '1. **Back up your saves:** `%LOCALAPPDATA%\\larp\\data`.',
      '2. **VODKA Continued %s** by %s: %s. Start the game with it once.' % (vodka['version'], vodka['author'], vodka['url']),
      '3. **VISE %s** by %s: %s. %s' % (vise['version'], vise['author'], vise['url'], vise['where']),
      '   ' + vise['settings'], '   ' + vise['note'],
      '4. Close the game and the launcher.', '', shaders, '', scripts, '',
      '## Two ways to put it in', '',
      '- **With the installer:** `' + name + '.exe`, and the `.partN.zip` files into one folder, start the exe, tick what you want, **Install**. The exe alone is enough too: it offers to download what it needs. Updating is the same.',
      '- **Without an exe:** the `-files.zip` holds the same files, sorted by the folder they go into. Its README says where to copy them, and what to clean up first if an older HustleCity is there.', '',
      '`SETUP.txt` goes through the rest step by step.', '',
      '## What it changes, and how to go back', '',
      '- It puts the mods you ticked into your VODKA folder and into the game folder, takes out the ones of ours you untick, and changes nothing else in Windows.',
      '- When it starts, it asks GitHub whether a newer version is out. Nothing about you or your PC is sent, and a newer version is downloaded only after your yes. `SETUP.txt` says exactly what it asks.',
      '- A HustleCity that is there already is updated: its old files go into the backup folder, your progress and settings stay.',
      '- It keeps every file it replaces. One file of the game itself is swapped, the one Truekeys needs; the game\'s own stays beside it under another name.',
      '- **Uninstall all** in the same window puts everything back.',
      '- The exe is not signed, so Windows may warn about it. Compare your download with `SHA256SUMS.txt`. Leave your protection on; if it names a file, stop and tell us.', '',
      *pad('`docs/KEYS.md` in this repo', 'the controller map in `docs/KEYS.md`'), '## What is in it, and who made it', '', '| Mod | Version | Author | Licence |', '|---|---|---|---|')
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

for snow in (False, True):
    for name, text in zip(('../docs/SETUP-SNOW.md', 'RELEASE-NOTES-SNOW.md') if snow else ('../docs/SETUP.md', 'RELEASE-NOTES.md'), texts(snow)):
        path = os.path.join(here, *name.split('/'))
        if '--check' not in sys.argv: open(path, 'w', encoding='utf-8', newline='\n').write(text)
        elif not os.path.exists(path) or open(path, encoding='utf-8').read() != text: sys.exit(name + ' is old: python3 installer/make_setup.py')
