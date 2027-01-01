<p align="center"><img src="art/banner.png" alt="HustleCity" width="100%"></p>

<h1 align="center">HustleCity: Complete Edition</h1>

<p align="center"><b>A mod collection for GTA VI on PC: HustleCity and the mods we play it with</b><br>Single player only. Free.</p>

<p align="center"><b>Download 0.2.5: <a href="https://github.com/AngusBangus/HustleCity-Complete-Edition/releases/tag/v0.2.5-no-snow">NO SNOW</a> (the usual one) &nbsp;·&nbsp; <a href="https://github.com/AngusBangus/HustleCity-Complete-Edition/releases/tag/v0.2.5-snow">SNOW</a> (the same, with the winter weather mod)</b></p>

<p align="center"><a href="https://github.com/AngusBangus/HustleCity-Complete-Edition/releases"><b>Releases</b></a> &nbsp;·&nbsp; <a href="docs/SETUP.md">Set it up</a> &nbsp;·&nbsp; <a href="docs/KEYS.md">Keys</a> &nbsp;·&nbsp; <a href="docs/CREDITS.md">Credits</a> &nbsp;·&nbsp; <a href="docs/MODS.md">All mods</a> &nbsp;·&nbsp; <a href="docs/WHATS-NEXT.md">What comes next</a></p>

HustleCity turns GTA VI into a drug empire you build from a phone and a few grams. This collection puts it together with 14 other mods (15 in the snow version), with keys and settings that fit together. It goes in with one installer: tick the mods you want, all of them or HustleCity alone, and press Install. It sees what is there already, updates it, and takes out what you untick.

<!-- scanners: made by installer/make_setup.py -->
**Sprint Indoors and Hotel Fast Travel is no longer in the download:** 20 of 52 virus scanners flag version 1.0.0 and 21 of 63 flag 1.1.0, Microsoft among them. We do not know whether they are right. It is linked instead.

**Real Car Logos is no longer in the list:** with it installed, two newer car packs of Valoria (the RS 7 and the 1965 Mustang) showed wheels and no body in our game, and without it both were whole. The installer never put it in and does not take it out. If you have it and want those cars, take it out the way its own page says.

**What virus scanners say.** On December 30, 2026 we looked up every program file of the mods in the download of 0.2.1.1 on VirusTotal. Apart from Sprint Indoors, each was flagged by 0 to 3 scanners. We do not know whether those alarms are false. Four files are new since then and have not been looked up: HustleCity's own `drug-inv.asi` and `hc_inbox.asi`, `trunk_outfits.asi` of Extended Trunk Outfits 1.1.2 and `hat_mask_combo.asi` of Wear Hat, Mask and Glasses Together 1.3.1. The others are the same files, byte for byte, in 0.2.5 too. The installer's own `.exe` is new with every build and was not looked up. Leave your protection on; if it names a file, stop and tell us.
<!-- /scanners -->

## Two versions

- **No snow**: the normal one. Its files have `no-snow` in their names.
- **Snow**: the same, plus one mod, Valoria Weather, Noel: snow and seasons. Its files have `snow` in their names.

Everything else is the same in both. To change from one to the other, press **Uninstall all** with the one you have, then install the other.

## Before you download

1. **Your own GTA VI for PC**, build 1.0.2.1. Nothing of the game is in here.
2. **[VODKA Continued 1.1.4](https://git.gtahub.st/ClemEsBot1/vodka-continued/releases)** by ClemEsBot1 and many others, going on from VODKA by skuza. It runs the game. Start the game with it once before you add mods.
3. **[VISE 1.2.1](https://github.com/letilav0/VISE/releases/tag/v1.2.1)** by letilav0. It loads HustleCity and about half of the mods. Windows Defender took two files of the version before it away as trojans. Its author calls that a false alarm; we do not know. [SETUP](docs/SETUP.md) says more.
4. **A copy of your saves.** They are in `%LOCALAPPDATA%\larp\data`.

Then get the files from the [release page](https://github.com/AngusBangus/HustleCity-Complete-Edition/releases) and follow [the guide](docs/SETUP.md) (for the snow version: [this one](docs/SETUP-SNOW.md)). There is an installer, and a plain zip for people who would rather copy the files themselves.

**Keep your foreign shaders.** VODKA Continued's launcher has a button **Remove foreign shaders** in **PC Setup**. It also takes out shader files that a mod put there: that is how we lost Realistic Rain on Glass. If you use such a mod, do not press it. A whole shader pack from another VODKA fork is different: the launcher warns that it can turn the world black, and then the button is right.

**Many scripts?** VISE loads none at all once there are more than `max_scripts` in `vise.ini` allows. The installer raises the number by itself. [SETUP](docs/SETUP.md) says more.

## What to expect

It is a beta, put together by players, for keyboard and mouse. **The installer passed its tests on a clean Windows PC, with stand-in files for the game. Nobody has played this exact collection in the real game yet.** We play with HustleCity and most of these mods ourselves, in a setup of our own.

Some things are broken: [the known bugs](docs/sheets/bugs.md). We promise nothing. If something goes wrong, open an issue and add the lines around the error from your `vise.log`. Take your Windows user name out first if it is in there.

The installer is not signed, so Windows warns about it. [SETUP](docs/SETUP.md) says how to check what you downloaded. It keeps every file it replaces. A HustleCity that is there already is updated: its old files go into the backup folder, your progress stays. When it starts, it asks GitHub whether a newer version is out; nothing about you is sent, and it downloads one only after your yes.

## What is in it, and who made it

This collection is only possible because other people made their mods and share them. These are the ones whose licence lets us pass them on:

| Mod | Version | Author | Licence |
|---|---|---|---|
| [ViceHook](https://github.com/0x000NULL/vicehook) | 0.37.0 | Ethan Aldrich (0x000NULL) | MIT |
| [Truekeys](https://github.com/FiveNine/truekeys) | 0.6.3+hc1 | FiveNine | GPL-3.0 |
| [Kerosene](https://github.com/ACDevkit/Kerosene) | 0.15.0-alpha | ACDevkit and contributors | MIT |
| **HustleCity** | 0.2.5 | built on VICEHUSTLING by sylvester; CREDITS.txt names everybody | CC-BY-NC-4.0; the traffic stops in it GPL-3.0 |
| [Outfit-Bag, the bags and charms](https://github.com/1FalseMemory/Outfit-Bag) | 2.0.0 | 1FalseMemory | MIT |
| [Fire Rate Fix](https://github.com/kGierek/fire-rate-fix) | 1.0.0 | kGierek (lagman) | GPL-3.0 |
| [Slide](https://github.com/undefined20m/slide-mod-vi) | 0.36.0 | undefined20m | MIT |
| [Extended Trunk Outfits](https://github.com/Vausito/extended-trunk-outfits) | 1.1.2 | Vausito | MIT |
| [Back Seat Bags](https://github.com/ZBGC/Back-Seat-Bags) | 1.0.0 | ZBGC | MIT |
| [Modmee Character Editor](https://github.com/Modmee/modmee-character-editor) | 0.42.4 | Modmee contributors | GPL-3.0 |
| [Wear Hat, Mask and Glasses Together](https://github.com/Yuskay0/Wear-Hat-Mask-Glasses-Together-GTA-VI) | 1.3.1 | Yuskay0 | MIT |
| [Realistic Trunks](https://github.com/Tokochev23/realistic-trunks) | 1.0.0 | Tokochev23 | MIT |
| [Bank Heist Mod](https://github.com/SIEMIPIER/Bank-Heist-Mod) | 1.1.0 | SIEMIPIER | Bank Heist Mod License: free to share, with a public credit |
| [Valoria Weather, Noel](https://github.com/Biscuitfr/Valoria-Weather) (snow version only) | 0.4.4 | BSC (Valoria), from Dynamic Weather and Seasons by lagman (kGierek) | GPL-3.0 |
| [Street Names](https://github.com/DarthPotato/street-names) | 0.7.3 | DarthPotato | MIT |
| [District Logos](https://github.com/clemthohere/district-logos-always) | 1.0.0 | clemtho (clemthohere) | GPL-3.0 |

**HustleCity is built on VICEHUSTLING by sylvester** and has been changed a great deal.

**Bank Heist Mod by SIEMIPIER**, https://github.com/SIEMIPIER/Bank-Heist-Mod, is in the pack, changed by us.

**35 more mods are only linked,** because they may not be passed on or we could not find out. You get them from their authors' own pages, and all of them are optional. [SETUP](docs/SETUP.md) has the list, and the installer opens the pages for you.

Everybody else whose work is in here: [credits](docs/CREDITS.md). If you like a mod, visit its page and tell its author.

**Your mod is here and you want it out, or your name is wrong?** Open an issue and we put it right.

## HustleCity

Start with a phone and a few grams, end up running the city. Customers text you, you build corners, a crew, trap houses and labs, wash the money, fight for blocks, and deal with rivals and police who remember you. [Everything it does](docs/HUSTLECITY.md).

<p align="center"><img src="art/app.png" alt="Four pages of the TRAP app" width="100%"></p>

## The keys

<p align="center"><a href="docs/KEYS.md"><img src="art/hustlecity-keys.png" alt="The keys of HustleCity" width="100%"></a></p>

Every key, with those of the other mods: [KEYS](docs/KEYS.md).

**With a controller** HustleCity works only in part. Since 0.2.2 the wheel opens with RB held and D-pad down, and the D-pad, A and B work in the pack and your files. Nobody has tried it with a controller in the game yet. The picture is still that of 0.2.1.1; [the tables](docs/KEYS.md#controller) are right.

<p align="center"><a href="docs/KEYS.md#controller"><img src="art/controller.png" alt="Controller map: what works in 0.2.1.1" width="100%"></a></p>

<!-- controller: made by installer/make_setup.py -->
### Playing with a controller

Truekeys sets the keys of this edition. It lets a controller through only while keyboard and mouse are left alone and the game is the window in front. Any key, mouse button or move of the mouse gives the game back to the keyboard, and the controller does nothing until you take it up again. That is how Truekeys 0.6.3 works, not a fault of your controller.

**To keep Truekeys and use the controller:** keep the game in front, take your hands off keyboard and mouse, press a button or push a stick all the way, and wait half a second.

**To play without Truekeys,** take its tick off in the installer and press **Install**: the game's own file gets its name back. By hand, with the game and the launcher closed:

1. Open the game folder, the one with `game_scarlett_master.exe`.
2. Delete `amd_fidelityfx_loader_xbox.dll`. That file is Truekeys.
3. Rename `amd_fidelityfx_loader_xbox_original.dll` to `amd_fidelityfx_loader_xbox.dll`. That is the game's own file, which the installer kept. Never delete it.
4. Start the game. Truekeys no longer starts with it.

`truekeys.ini` has no line that does the same. `host_pad = keep` is no way round: its author says that the buttons then lose actions.

**What you lose:** the keyboard keys of this edition are set through Truekeys. Without it the game's own controls apply, and keys in [KEYS](docs/KEYS.md) that come from `truekeys.ini` no longer fit.

**Keyboard and mouse without Truekeys:** our guide had you turn VODKA's own keyboard bindings off, and Truekeys does the same by itself: it writes `Enabled = 0  # truekeys; before: ...` into VODKA's `bindings.ini`. Taken out this way, it does not put that back. With a controller alone you do not need it. For keyboard and mouse, turn VODKA's own keyboard bindings on again in the launcher's settings, or set that line back to what stands after `before:`.

**The installer afterwards:** **Verify** names that one file as changed. **Install** puts Truekeys back. **Uninstall all** works as before.

HustleCity itself works with a controller only in part: [the controller map](docs/KEYS.md#controller) shows what. Since 0.2.2 the wheel opens with RB held and D-pad down, and the D-pad, A and B work in the pack and your files. We are working on the rest. Nobody here has tried this with a controller in the game yet: it is read from our own code, and from Truekeys' source and its README.

## Changing keys

Every key is set in a text file that you can open with Notepad. Keep a copy of a file before you change it.

- **The game's keys** (walk, shoot, drive, phone, weapons): `truekeys.ini` in the game folder. One line a key, for example `X = tap:key:Tab`. The top of the file explains the words. A saved change works in the running game within a second. It sets keyboard and mouse only, not a controller's buttons.
- **HustleCity's own keys:** `scripts\lib\hc_config.luau` in the VODKA folder, the lines that begin with `key_`. The number is the Windows code of the key: `key_yes = 0x59` is Y. Start the game again after a change. Installing the pack again may put its own file back, so keep yours.
- **Other mods** have their own settings files; the guide names them mod by mod.
- [KEYS](docs/KEYS.md) shows every key that is taken, so you can pick a free one.
<!-- /controller -->

<sub>Fan-made. Not made or endorsed by Rockstar Games or Take-Two Interactive. Each mod keeps its own licence; HustleCity is CC BY-NC 4.0, so never sell any of this.</sub>
