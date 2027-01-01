# HustleCity Complete Edition 0.2.5: SNOW

**This is the version WITH snow.** It has one mod more than the version without: [Valoria Weather, Noel](https://github.com/Biscuitfr/Valoria-Weather) by BSC (Valoria), from Dynamic Weather and Seasons by lagman (kGierek) (snow and seasons). `Insert` opens its menu, where the amount of snow is set. The same edition without snow has `no-snow` in its file names. Everything else is the same. To change from one version to the other, press **Uninstall all** with the one you have, then install the other.

## New in 0.2.5

**An installer that lets you pick**

- **Tick what you want, press Install.** All of it, HustleCity alone, or anything between. The list says what is in your folder, what is older, and what Install does with each mod.
- **Updating and moving over from the standalone HustleCity is the same one click.** Do not uninstall anything first. Old files are moved to the backup folder, your progress and settings stay.
- **Apps on the phone that stopped opening after an update:** VISE loads no script at all when there are more than its `vise.ini` allows, and the older installers did not look. This one counts them and raises the number, and keeps the old file.
- **Take a tick off and press Install, and that mod comes out.** Truekeys too, which is what a controller needs: the game gets its own file back.
- **A newer version that you got from a mod's author stays as it is.**
- **The exe alone is enough.** It offers to download the part files it needs. HustleCity alone is about 32 MB; the bags are a part of their own.

**In HustleCity, since 0.2.4**

- **Gangs have houses.** Take a gang's last block and its house opens, with a marker on your map. Keep it and give it a job, or rob it and walk. The motor pool, one of the three jobs, does nothing yet.
- **You pick who runs a beaten gang:** one of theirs, which can end the feud, or your own man.
- **Burner,** an app of its own for your people's texts, and **Fork It Over,** a food app with a courier.
- **Lose a fist fight and you are only knocked out:** you wake up nearby with some of your cash gone. Fist fights last longer, bullets are deadlier.
- **Percocets** hold a bleeding wound for about four minutes.
- **A switch for nearly every part:** TRAP, Settings. The first row turns the whole mod off and on again; your money, stock, turf and people are kept.
- Nobody calls the police on a deal that nobody saw.
- Fixed: no pay for sales after a death with an empty wallet, money that came while you were down, cash lost on a load, a click while you aim at somebody close, the grab after dropping a bottle, a police car that gave up too early.

**Other mods:** Extended Trunk Outfits 1.1.2 (the version before could empty the trunk after a restart) and Wear Hat, Mask and Glasses Together 1.3.1.

The controller support of HustleCity is that of 0.2.2. Nobody has tried it with a controller in the game yet.

**Sprint Indoors and Hotel Fast Travel is no longer in the download:** 20 of 52 virus scanners flag version 1.0.0 and 21 of 63 flag 1.1.0, Microsoft among them. We do not know whether they are right. It is linked instead.

**Real Car Logos is no longer in the list:** with it installed, two newer car packs of Valoria (the RS 7 and the 1965 Mustang) showed wheels and no body in our game, and without it both were whole. The installer never put it in and does not take it out. If you have it and want those cars, take it out the way its own page says.

**What virus scanners say.** On December 30, 2026 we looked up every program file of the mods in the download of 0.2.1.1 on VirusTotal. Apart from Sprint Indoors, each was flagged by 0 to 3 scanners. We do not know whether those alarms are false. Four files are new since then and have not been looked up: HustleCity's own `drug-inv.asi` and `hc_inbox.asi`, `trunk_outfits.asi` of Extended Trunk Outfits 1.1.2 and `hat_mask_combo.asi` of Wear Hat, Mask and Glasses Together 1.3.1. The others are the same files, byte for byte, in 0.2.5 too. The installer's own `.exe` is new with every build and was not looked up. Leave your protection on; if it names a file, stop and tell us.

For GTA VI on PC, build 1.0.2.1, with your own copy of the game. Single player only, free. Nothing of the game is in here, and nobody's saves.

A fresh start in one go: HustleCity and the mods whose authors allow passing them on, with keys and settings that fit together.

## Get these first

1. **Back up your saves:** `%LOCALAPPDATA%\larp\data`.
2. **VODKA Continued 1.1.4** by ClemEsBot1 and many others, going on from VODKA by skuza: https://git.gtahub.st/ClemEsBot1/vodka-continued/releases. Start the game with it once.
3. **VISE 1.2.1** by letilav0: https://github.com/letilav0/VISE/releases/tag/v1.2.1. Unpack VISE-Runner-Bundle-1.2.1-windows-x64.zip from that page into a folder of its own and start its Install-VISE.cmd for the VODKA folder. Do this before the pack goes in.
   When it asks which menu you want, take 1, VISE Menu: Kerosene is in our pack. Our two settings for it, the menu on Home and no script data inside the story save, go in with Install.
   Not in the pack: on December 29, 2026 Windows Defender took two files of VISE 1.2.0 away as trojans, plugins\vise-vfs.asi and vise_core.dll. Its author calls such alarms false and says that 1.2.1 was changed to cause fewer of them. We do not know whether they are false. Read that page and decide for yourself. If your protection takes a file away, VISE does not work, and its author is the one to ask.
4. Close the game and the launcher.

**Keep your foreign shaders.** The launcher has a button **Remove foreign shaders** in **PC Setup**. It also takes out shader files that a mod put into `shader-replace`: that is how we lost Realistic Rain on Glass. If you use such a mod, do not press it. A whole shader pack from another VODKA fork is different: the launcher warns that it can turn the world black, and then the button is right.

**Many scripts?** VISE only takes as many `.luau` scripts as `max_scripts` under `[luau]` in `vise.ini` allows, and a `vise.ini` from an older version may still say 32. With more than that in the folder `scripts` it loads none of them when the game starts, not ours and not anybody else's: the phone apps do nothing. The installer counts them and raises the number by itself, up to the 256 that VISE can take; the old `vise.ini` is kept. If you copy the files by hand, raise it yourself.

## Two ways to put it in

- **With the installer:** `HustleCity-Complete-Edition-snow.exe`, and the `.partN.zip` files into one folder, start the exe, tick what you want, **Install**. The exe alone is enough too: it offers to download what it needs. Updating is the same.
- **Without an exe:** the `-files.zip` holds the same files, sorted by the folder they go into. Its README says where to copy them, and what to clean up first if an older HustleCity is there.

`SETUP.txt` goes through the rest step by step.

## What it changes, and how to go back

- It puts the mods you ticked into your VODKA folder and into the game folder, takes out the ones of ours you untick, and changes nothing else in Windows.
- When it starts, it asks GitHub whether a newer version is out. Nothing about you or your PC is sent, and a newer version is downloaded only after your yes. `SETUP.txt` says exactly what it asks.
- A HustleCity that is there already is updated: its old files go into the backup folder, your progress and settings stay.
- It keeps every file it replaces. One file of the game itself is swapped, the one Truekeys needs; the game's own stays beside it under another name.
- **Uninstall all** in the same window puts everything back.
- The exe is not signed, so Windows may warn about it. Compare your download with `SHA256SUMS.txt`. Leave your protection on; if it names a file, stop and tell us.

## Playing with a controller

Truekeys sets the keys of this edition. It lets a controller through only while keyboard and mouse are left alone and the game is the window in front. Any key, mouse button or move of the mouse gives the game back to the keyboard, and the controller does nothing until you take it up again. That is how Truekeys 0.6.3 works, not a fault of your controller.

**To keep Truekeys and use the controller:** keep the game in front, take your hands off keyboard and mouse, press a button or push a stick all the way, and wait half a second.

**To play without Truekeys,** take its tick off in the installer and press **Install**: the game's own file gets its name back. By hand, with the game and the launcher closed:

1. Open the game folder, the one with `game_scarlett_master.exe`.
2. Delete `amd_fidelityfx_loader_xbox.dll`. That file is Truekeys.
3. Rename `amd_fidelityfx_loader_xbox_original.dll` to `amd_fidelityfx_loader_xbox.dll`. That is the game's own file, which the installer kept. Never delete it.
4. Start the game. Truekeys no longer starts with it.

`truekeys.ini` has no line that does the same. `host_pad = keep` is no way round: its author says that the buttons then lose actions.

**What you lose:** the keyboard keys of this edition are set through Truekeys. Without it the game's own controls apply, and keys in `docs/KEYS.md` in this repo that come from `truekeys.ini` no longer fit.

**Keyboard and mouse without Truekeys:** our guide had you turn VODKA's own keyboard bindings off, and Truekeys does the same by itself: it writes `Enabled = 0  # truekeys; before: ...` into VODKA's `bindings.ini`. Taken out this way, it does not put that back. With a controller alone you do not need it. For keyboard and mouse, turn VODKA's own keyboard bindings on again in the launcher's settings, or set that line back to what stands after `before:`.

**The installer afterwards:** **Verify** names that one file as changed. **Install** puts Truekeys back. **Uninstall all** works as before.

HustleCity itself works with a controller only in part: the controller map in `docs/KEYS.md` shows what. Since 0.2.2 the wheel opens with RB held and D-pad down, and the D-pad, A and B work in the pack and your files. We are working on the rest. Nobody here has tried this with a controller in the game yet: it is read from our own code, and from Truekeys' source and its README.

## Changing keys

Every key is set in a text file that you can open with Notepad. Keep a copy of a file before you change it.

- **The game's keys** (walk, shoot, drive, phone, weapons): `truekeys.ini` in the game folder. One line a key, for example `X = tap:key:Tab`. The top of the file explains the words. A saved change works in the running game within a second. It sets keyboard and mouse only, not a controller's buttons.
- **HustleCity's own keys:** `scripts\lib\hc_config.luau` in the VODKA folder, the lines that begin with `key_`. The number is the Windows code of the key: `key_yes = 0x59` is Y. Start the game again after a change. Installing the pack again may put its own file back, so keep yours.
- **Other mods** have their own settings files; the guide names them mod by mod.
- `docs/KEYS.md` in this repo shows every key that is taken, so you can pick a free one.

## What is in it, and who made it

| Mod | Version | Author | Licence |
|---|---|---|---|
| [ViceHook](https://github.com/0x000NULL/vicehook) | 0.37.0 | Ethan Aldrich (0x000NULL) | MIT |
| [Truekeys](https://github.com/FiveNine/truekeys) | 0.6.3+hc1 | FiveNine | GPL-3.0 |
| [Kerosene](https://github.com/ACDevkit/Kerosene) | 0.15.0-alpha | ACDevkit and contributors | MIT |
| HustleCity | 0.2.5 | built on VICEHUSTLING by sylvester; CREDITS.txt names everybody | CC-BY-NC-4.0; the traffic stops in it GPL-3.0 |
| [Outfit-Bag, the bags and charms](https://github.com/1FalseMemory/Outfit-Bag) | 2.0.0 | 1FalseMemory | MIT |
| [Fire Rate Fix](https://github.com/kGierek/fire-rate-fix) | 1.0.0 | kGierek (lagman) | GPL-3.0 |
| [Slide](https://github.com/undefined20m/slide-mod-vi) | 0.36.0 | undefined20m | MIT |
| [Extended Trunk Outfits](https://github.com/Vausito/extended-trunk-outfits) | 1.1.2 | Vausito | MIT |
| [Back Seat Bags](https://github.com/ZBGC/Back-Seat-Bags) | 1.0.0 | ZBGC | MIT |
| [Modmee Character Editor](https://github.com/Modmee/modmee-character-editor) | 0.42.4 | Modmee contributors | GPL-3.0 |
| [Wear Hat, Mask and Glasses Together](https://github.com/Yuskay0/Wear-Hat-Mask-Glasses-Together-GTA-VI) | 1.3.1 | Yuskay0 | MIT |
| [Realistic Trunks](https://github.com/Tokochev23/realistic-trunks) | 1.0.0 | Tokochev23 | MIT |
| [Bank Heist Mod](https://github.com/SIEMIPIER/Bank-Heist-Mod) | 1.1.0 | SIEMIPIER | Bank Heist Mod License: free to share, with a public credit |
| [Valoria Weather, Noel](https://github.com/Biscuitfr/Valoria-Weather) | 0.4.4 | BSC (Valoria), from Dynamic Weather and Seasons by lagman (kGierek) | GPL-3.0 |
| [Street Names](https://github.com/DarthPotato/street-names) | 0.7.3 | DarthPotato | MIT |
| [District Logos](https://github.com/clemthohere/district-logos-always) | 1.0.0 | clemtho (clemthohere) | GPL-3.0 |

**Bank Heist Mod by SIEMIPIER, https://github.com/SIEMIPIER/Bank-Heist-Mod, changed by us.**

HustleCity is built on **VICEHUSTLING by sylvester** (CC BY-NC 4.0) and has been changed a great deal: never sell it. Everybody else whose work is in it: `licenses\HustleCity\CREDITS.txt`. Each mod's licence is in the folder `licenses`, the source of the GPL mods in the sources zip, and the files we changed are named in `SETUP.txt`.

About 34 more mods come from their authors' own pages, because they may not be passed on or we could not find out. The installer lists them under **Get the other mods**. All of those are optional.

Fan-made. Not made or endorsed by Rockstar Games or Take-Two Interactive.
