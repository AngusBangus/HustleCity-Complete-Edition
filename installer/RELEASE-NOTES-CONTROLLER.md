# HustleCity Complete Edition 0.2.1.1: CONTROLLER

**This is the CONTROLLER version.** It is for playing with a controller only. It is the version without snow with one mod less: [Truekeys](https://github.com/FiveNine/truekeys) by FiveNine is not in it, because it lets a controller through only while keyboard and mouse are left alone. So the keyboard keys of this edition, which `truekeys.ini` sets, do not apply here, and the game's own controls do. **Nobody has tried this version with a controller in the game yet.** For keyboard and mouse, take the version with `no-snow` or `snow` in its file names. The snow is one mod, [Valoria Weather, Noel](https://github.com/Biscuitfr/Valoria-Weather) by BSC (Valoria), from Dynamic Weather and Seasons by lagman (kGierek); the snow version has it and Truekeys. To change from one version to the other, press **Uninstall** with the one you have, then install the other.

**Sprint Indoors and Hotel Fast Travel is no longer in the download:** 20 of 52 virus scanners flag its file. It is linked instead.

**What virus scanners say.** On December 30, 2026 we looked up every program file of the mods in the download on VirusTotal. Apart from Sprint Indoors, each was flagged by 0 to 3 scanners. We do not know whether those alarms are false. The installer's own `.exe` is new with every build and was not looked up. Leave your protection on; if it names a file, stop and tell us.

For GTA VI on PC, build 1.0.2.1, with your own copy of the game. Single player only, free. Nothing of the game is in here, and nobody's saves.

A fresh start in one go: HustleCity and the mods whose authors allow passing them on, with keys and settings that fit together.

## Get these first

1. **Back up your saves:** `%LOCALAPPDATA%\larp\data`.
2. **VODKA Continued 1.1.4** by ClemEsBot1 and many others, going on from VODKA by skuza: https://git.gtahub.st/ClemEsBot1/vodka-continued/releases. Start the game with it once. Leave its own keyboard bindings as they are.
3. **VISE 1.2.1** by letilav0: https://github.com/letilav0/VISE/releases/tag/v1.2.1. Unpack VISE-Runner-Bundle-1.2.1-windows-x64.zip from that page into a folder of its own and start its Install-VISE.cmd for the VODKA folder. Do this before the pack goes in.
   When it asks which menu you want, take 1, VISE Menu: Kerosene is in our pack. Our two settings for it, the menu on Home and no script data inside the story save, come with "Add our small changes".
   Not in the pack: on December 29, 2026 Windows Defender took two files of VISE 1.2.0 away as trojans, plugins\vise-vfs.asi and vise_core.dll. Its author calls such alarms false and says that 1.2.1 was changed to cause fewer of them. We do not know whether they are false. Read that page and decide for yourself. If your protection takes a file away, VISE does not work, and its author is the one to ask.
4. Close the game and the launcher.

**Keep your foreign shaders.** The launcher has a button **Remove foreign shaders** in **PC Setup**. It also takes out shader files that a mod put into `shader-replace`: that is how we lost Realistic Rain on Glass. If you use such a mod, do not press it. A whole shader pack from another VODKA fork is different: the launcher warns that it can turn the world black, and then the button is right.

**Many scripts?** VISE only takes as many `.luau` scripts as `max_scripts` under `[luau]` in `vise.ini` allows. With more than that in the folder `scripts` it loads no new ones, and `vise.log` says so. In the source of VISE 1.2.0 the limit is 64 when the file names none, and it can go up to 256; we have not read that of 1.2.1. A `vise.ini` from an older version may still say 32. Close the game before you change it.

## Two ways to put it in

- **With the installer:** `HustleCity-Complete-Edition-controller.exe`, `manifest.json` and every `.partN.zip` into one folder, then start the exe.
- **Without an exe:** the `-files.zip` holds the same files, sorted by the folder they go into. Its README says where to copy them.

`SETUP.txt` goes through the rest step by step.

## What it changes, and how to go back

- It puts files into your VODKA folder. It changes nothing else in Windows, downloads nothing and sends nothing.
- It keeps every file it replaces. In this version nothing goes into the game folder, and no file of the game itself is swapped.
- If Truekeys is in your game folder already, the installer sees `amd_fidelityfx_loader_xbox_original.dll` there, says so and changes nothing. Press **Uninstall** with the version you have first. That file is the game's own: never delete it.
- **Uninstall** in the same window puts everything back.
- The exe is not signed, so Windows may warn about it. Compare your download with `SHA256SUMS.txt`. Leave your protection on; if it names a file, stop and tell us.

## Playing with a controller

**Nobody has tried this version with a controller in the game yet.** What stands here is read from the files of HustleCity 0.2.1.1 and from the source of Truekeys. If something does not work, tell us what you pressed and which controller you have.

Truekeys is not in this version. In the other versions it lets a controller through only while keyboard and mouse are left alone, and that is why this version exists. Here the game's own controls apply: the last table of the controller map in `docs/KEYS.md` shows them.

**The keyboard keys of this edition do not apply.** They are set in `truekeys.ini`, which is not in this version. So the keys in `docs/KEYS.md` in this repo that the game itself answers to do not fit here, and Num Lock does not matter for them. HustleCity reads its own keys itself, and so do the mod menus as far as we know; nobody has tried them without Truekeys.

**HustleCity works with a controller only in part:** the controller map in `docs/KEYS.md` shows what works, and names what has keys or the mouse only. So keep a keyboard within reach. Two faults we know of in HustleCity 0.2.1.1:

- **The pack and your files hear only keys.** You can open them from TRAP with the controller, but no button moves in them or closes them. While one is open, the game's controls are held: on foot you can walk and nothing else. Right click, `Ctrl` or `Backspace` closes it.
- **The brake at a drop-off.** With a customer in your car, holding `LT` holds all controls, steering too. Let go of `LT`, then of every button: it ends when all buttons are up, 1.5 seconds later at most.

**Menus on the controller.** `RB` + `D-pad left` opens Kerosene; it keeps both buttons from the game for a moment. The VISE menu opens on buttons of the controller too. Which ones, we do not know: its settings name `RB` + `A`, `RB` + `D-pad left`, `LB` + `D-pad left` and `LB` + `D-pad right`, and until December 22, 2026 it was always `LB` + `D-pad right`, which is also HustleCity's TRAP. While the VISE menu is open, the game gets nothing from the controller; `B` closes it. If it gets in your way: VISE menu, Settings, "Xbox Gamepad Navigation" off. On the keyboard, `Home` opens VISE and `F4` Kerosene.

**Sit Anywhere,** if you add it: **Add our small changes** sets it to the keyboard only, so sitting is on `F6`.

**If Truekeys was in this game folder before:** it turned VODKA's own keyboard bindings off and wrote `Enabled = 0  # truekeys; before: ...` into VODKA's `bindings.ini`. Taking it out does not put that back. With a controller alone you do not need it. For the keyboard, turn VODKA's own keyboard bindings on again in the launcher's settings, or set that line back to what stands after `before:`. The keys are then VODKA's, not ours.

**For keyboard and mouse** take one of the other two versions, with `no-snow` or `snow` in their file names: those have Truekeys and the keys of this edition.

## Changing keys

Keep a copy of a file before you change it. The files open with Notepad.

- **The game's keys and buttons:** in the other versions `truekeys.ini` sets them, for keyboard and mouse only. It is not in this version, and it never set a controller's buttons. We know no file in this pack that sets a controller's buttons.
- **HustleCity's own keys:** `scripts\lib\hc_config.luau` in the VODKA folder, the lines that begin with `key_`. The number is the Windows code of the key: `key_yes = 0x59` is Y. Start the game again after a change. Installing the pack again may put its own file back, so keep yours.
- **Other mods** have their own settings files; the guide names them mod by mod.
- `docs/KEYS.md` in this repo shows every key that is taken, so you can pick a free one.

## What is in it, and who made it

| Mod | Version | Author | Licence |
|---|---|---|---|
| [ViceHook](https://github.com/0x000NULL/vicehook) | 0.37.0 | Ethan Aldrich (0x000NULL) | MIT |
| [Kerosene](https://github.com/ACDevkit/Kerosene) | 0.15.0-alpha | ACDevkit and contributors | MIT |
| HustleCity | 0.2.1.1 | built on VICEHUSTLING by sylvester; CREDITS.txt names everybody | CC-BY-NC-4.0; the traffic stops in it GPL-3.0 |
| [Outfit-Bag, the bags and charms](https://github.com/1FalseMemory/Outfit-Bag) | 2.0.0 | 1FalseMemory | MIT |
| [Fire Rate Fix](https://github.com/kGierek/fire-rate-fix) | 1.0.0 | kGierek (lagman) | GPL-3.0 |
| [Slide](https://github.com/undefined20m/slide-mod-vi) | 0.36.0 | undefined20m | MIT |
| [Extended Trunk Outfits](https://github.com/Vausito/extended-trunk-outfits) | 1.0.1 | Vausito | MIT |
| [Back Seat Bags](https://github.com/ZBGC/Back-Seat-Bags) | 1.0.0 | ZBGC | MIT |
| [Modmee Character Editor](https://github.com/Modmee/modmee-character-editor) | 0.42.4 | Modmee contributors | GPL-3.0 |
| [Wear Hat, Mask and Glasses Together](https://github.com/Yuskay0/Wear-Hat-Mask-Glasses-Together-GTA-VI) | 1.0.0 | Yuskay0 | MIT |
| [Realistic Trunks](https://github.com/Tokochev23/realistic-trunks) | 1.0.0 | Tokochev23 | MIT |
| [Bank Heist Mod](https://github.com/SIEMIPIER/Bank-Heist-Mod) | 1.1.0 | SIEMIPIER | Bank Heist Mod License: free to share, with a public credit |
| [Street Names](https://github.com/DarthPotato/street-names) | 0.7.3 | DarthPotato | MIT |
| [District Logos](https://github.com/clemthohere/district-logos-always) | 1.0.0 | clemtho (clemthohere) | GPL-3.0 |

**Bank Heist Mod by SIEMIPIER, https://github.com/SIEMIPIER/Bank-Heist-Mod, changed by us.**

HustleCity is built on **VICEHUSTLING by sylvester** (CC BY-NC 4.0) and has been changed a great deal: never sell it. Everybody else whose work is in it: `licenses\HustleCity\CREDITS.txt`. Each mod's licence is in the folder `licenses`, the source of the GPL mods in the sources zip, and the files we changed are named in `SETUP.txt`.

About 36 more mods come from their authors' own pages, because they may not be passed on or we could not find out. The installer lists them under **Get the other mods**. All of those are optional.

Fan-made. Not made or endorsed by Rockstar Games or Take-Two Interactive.
