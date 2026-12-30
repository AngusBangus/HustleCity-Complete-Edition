# Setting it up

From nothing to the whole edition. Take your time: the first four steps are enough to play.

**This is the CONTROLLER version.** It is for playing with a controller only. It is the version without snow with one mod less: [Truekeys](https://github.com/FiveNine/truekeys) by FiveNine is not in it, because it lets a controller through only while keyboard and mouse are left alone. So the keyboard keys of this edition, which `truekeys.ini` sets, do not apply here, and the game's own controls do. **Nobody has tried this version with a controller in the game yet.** For keyboard and mouse, take the version with `no-snow` or `snow` in its file names. The snow is one mod, [Valoria Weather, Noel](https://github.com/Biscuitfr/Valoria-Weather) by BSC (Valoria), from Dynamic Weather and Seasons by lagman (kGierek); the snow version has it and Truekeys. To change from one version to the other, press **Uninstall** with the one you have, then install the other.

## 1. What you need

- GTA VI for PC, build **1.0.2.1**, your own copy. Nothing of the game is in here
- Windows 10 or 11, 64 bit
- NVIDIA RTX or AMD RX 6000 and newer, 8 GB of video memory: what VODKA asks for
- A controller. HustleCity itself reads Xbox controllers and the DualSense
- A keyboard within reach: parts of HustleCity and most mod menus have keys only
- Single player only

**Back up your saves first.** They are in `%LOCALAPPDATA%\larp\data`.

## 2. VODKA Continued

### VODKA Continued

Runs the game on the PC. Everything else needs it.

- Author: ClemEsBot1 and many others, going on from VODKA by skuza
- Page: https://git.gtahub.st/ClemEsBot1/vodka-continued/releases
- Version we use: 1.1.4
- Where it goes: A folder of its own, outside the game folder.
- Settings: Pick the game folder under Settings, Launcher, Folders. Only with the snow version of this edition, for Valoria Weather: Settings, Game, Fixes, Rain fix off.
- The original VODKA has shut down; this one goes on from its last version. If you still have the original 0.9.2, the pack goes into that too. Not in the pack: get it only from this page. Its makers warn of a fake site, vodkacontinued[.]com, whose download steals passwords. Compare the download with SHA256SUMS.txt from the same release. Renderer: pick Legacy under Settings, Graphics. We have only played these mods on Legacy, not on Native.

Leave VODKA's own keyboard bindings as they are. The other versions have you turn them off because Truekeys does the keys there; this version has no Truekeys.

Start the game once with VODKA alone. If that does not work, mods will not mend it.

**Keep your foreign shaders.** The launcher has a button **Remove foreign shaders** in **PC Setup**. It also takes out shader files that a mod put into `shader-replace`: that is how we lost Realistic Rain on Glass. If you use such a mod, do not press it. A whole shader pack from another VODKA fork is different: the launcher warns that it can turn the world black, and then the button is right.

## 3. VISE

### VISE

Loads HustleCity and half of the other mods. Without it nothing of this works.

- Author: letilav0
- Page: https://github.com/letilav0/VISE/releases/tag/v1.2.1
- Version we use: 1.2.1
- Where it goes: Unpack VISE-Runner-Bundle-1.2.1-windows-x64.zip from that page into a folder of its own and start its Install-VISE.cmd for the VODKA folder. Do this before the pack goes in.
- Settings: When it asks which menu you want, take 1, VISE Menu: Kerosene is in our pack. Our two settings for it, the menu on Home and no script data inside the story save, come with "Add our small changes".
- Not in the pack: on December 29, 2026 Windows Defender took two files of VISE 1.2.0 away as trojans, plugins\vise-vfs.asi and vise_core.dll. Its author calls such alarms false and says that 1.2.1 was changed to cause fewer of them. We do not know whether they are false. Read that page and decide for yourself. If your protection takes a file away, VISE does not work, and its author is the one to ask.

If VISE asks later, at an update, whether it should move the `.asi` files out of `mods`, say **No**: they belong there.

**Many scripts?** VISE only takes as many `.luau` scripts as `max_scripts` under `[luau]` in `vise.ini` allows. With more than that in the folder `scripts` it loads no new ones, and `vise.log` says so. In the source of VISE 1.2.0 the limit is 64 when the file names none, and it can go up to 256; we have not read that of 1.2.1. A `vise.ini` from an older version may still say 32. Close the game before you change it.

## 4. The pack

1. Put `HustleCity-Complete-Edition-controller.exe` and all `.partN.zip` files from the release into one folder.
2. Close the game and the launcher. Start the `.exe`, check the two folders, **Install**. If VODKA or VISE is missing or not whole, it says so.
3. Start the game. On the controller, `RB` + `D-pad left` opens Kerosene. On the keyboard, `Home` opens VISE and `F4` Kerosene. What works with a controller: [Playing with a controller](#playing-with-a-controller), further down.

If VICEHUSTLING is installed, uninstall it first: HustleCity is built on it, and the two cannot run together.

Settings files you already have stay yours.

**Windows will warn you**: the program is not signed. Compare it with `SHA256SUMS.txt` from the release (`Get-FileHash` in PowerShell) and decide for yourself. Leave your protection on. If your antivirus names a file, stop and tell us.

**What it changes:** files in your VODKA folder, nothing else in Windows. Whatever it replaces, it keeps first, in `_backups\Complete-Edition` in the VODKA folder. In this version nothing goes into the game folder, and no file of the game itself is swapped. It downloads nothing and sends nothing.

**If Truekeys is in your game folder already,** from another version of this edition or put in by yourself: the installer sees `amd_fidelityfx_loader_xbox_original.dll` there, says so and changes nothing. Press **Uninstall** with the version you have first, then **Install** with this one. If you put Truekeys in yourself, take it out the way its author says. `amd_fidelityfx_loader_xbox_original.dll` is the game's own `amd_fidelityfx_loader_xbox.dll`: never delete it.

**How to go back:** **Uninstall** in the same window takes our files out and puts everything back that was there before. VODKA, VISE and the mods you got from their authors stay: those have their own way out. In the game, take the extra bags out of your trunks first (Realistic Trunks). If the power goes out in the middle, the next Install or Uninstall repairs it.

### What is in the pack

| Mod | Version | Author | Licence | Changed by us |
|---|---|---|---|---|
| [ViceHook](https://github.com/0x000NULL/vicehook) | 0.37.0 | Ethan Aldrich (0x000NULL) | MIT |  |
| [Kerosene](https://github.com/ACDevkit/Kerosene) | 0.15.0-alpha | ACDevkit and contributors | MIT |  |
| HustleCity | 0.2.1.1 | built on VICEHUSTLING by sylvester; CREDITS.txt names everybody | CC-BY-NC-4.0; the traffic stops in it GPL-3.0 |  |
| [Outfit-Bag, the bags and charms](https://github.com/1FalseMemory/Outfit-Bag) | 2.0.0 | 1FalseMemory | MIT |  |
| [Fire Rate Fix](https://github.com/kGierek/fire-rate-fix) | 1.0.0 | kGierek (lagman) | GPL-3.0 | Settings only |
| [Slide](https://github.com/undefined20m/slide-mod-vi) | 0.36.0 | undefined20m | MIT | No slide while the phone is out; it tells our roll when a slide begins |
| [Extended Trunk Outfits](https://github.com/Vausito/extended-trunk-outfits) | 1.0.1 | Vausito | MIT |  |
| [Back Seat Bags](https://github.com/ZBGC/Back-Seat-Bags) | 1.0.0 | ZBGC | MIT |  |
| [Modmee Character Editor](https://github.com/Modmee/modmee-character-editor) | 0.42.4 | Modmee contributors | GPL-3.0 |  |
| [Wear Hat, Mask and Glasses Together](https://github.com/Yuskay0/Wear-Hat-Mask-Glasses-Together-GTA-VI) | 1.0.0 | Yuskay0 | MIT |  |
| [Realistic Trunks](https://github.com/Tokochev23/realistic-trunks) | 1.0.0 | Tokochev23 | MIT |  |
| [Bank Heist Mod](https://github.com/SIEMIPIER/Bank-Heist-Mod) | 1.1.0 | SIEMIPIER | Bank Heist Mod License: free to share, with a public credit | scripts/bhm.luau and scripts/lib/bhm_heist.luau: nothing is asked for while the screen is dark (one open request at Load Game closed the game); the buttons shown are those of what was used last, not of what is connected; the marker no longer names another bank's place; somebody the player holds neither calls for help nor gets orders; something thrown is not a shot; the alarm is one person on the phone, whom you can see and stop, not a hidden clock; a Load Game puts cards, a cut alarm and a robbery not yet finished back. Switched on in the settings at the top: minigame_alarm, minigame_cctv and jason_can_drill (its author calls the last one untested) |
| [Street Names](https://github.com/DarthPotato/street-names) | 0.7.3 | DarthPotato | MIT | Settings only |
| [District Logos](https://github.com/clemthohere/district-logos-always) | 1.0.0 | clemtho (clemthohere) | GPL-3.0 |  |

Not in this version: [Truekeys](https://github.com/FiveNine/truekeys) by FiveNine. The other two versions have it.

The licence texts are in `Complete Edition\licenses` in your VODKA folder. The source code that the GPL and AGPL ask for is in `HustleCity-Complete-Edition-controller.sources.zip` beside the parts.

With thanks, as their authors ask:

- Modmee Character Editor, built on the research and data of KLVS and Z-ROX and on worldsmith by worldsmithh
- Bank Heist Mod by SIEMIPIER, https://github.com/SIEMIPIER/Bank-Heist-Mod, changed by us

Good to know:

- **Outfit-Bag, the bags and charms:** The script itself comes changed with HustleCity.
- **Realistic Trunks:** Take the extra bags out before you remove it.

## Playing with a controller

**Nobody has tried this version with a controller in the game yet.** What stands here is read from the files of HustleCity 0.2.1.1 and from the source of Truekeys. If something does not work, tell us what you pressed and which controller you have.

Truekeys is not in this version. In the other versions it lets a controller through only while keyboard and mouse are left alone, and that is why this version exists. Here the game's own controls apply: the last table of [the controller map](KEYS.md#controller) shows them.

**The keyboard keys of this edition do not apply.** They are set in `truekeys.ini`, which is not in this version. So the keys in [KEYS](KEYS.md) that the game itself answers to do not fit here, and Num Lock does not matter for them. HustleCity reads its own keys itself, and so do the mod menus as far as we know; nobody has tried them without Truekeys.

**HustleCity works with a controller only in part:** [the controller map](KEYS.md#controller) shows what works, and names what has keys or the mouse only. So keep a keyboard within reach. Two faults we know of in HustleCity 0.2.1.1:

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
- [KEYS](KEYS.md) shows every key that is taken, so you can pick a free one.

## 5. .NET 10

Only for the subwoofer mod. Without that mod, skip this.

### .NET 10 Desktop Runtime, x64

The subwoofer needs it.

- Author: Microsoft
- Page: https://dotnet.microsoft.com/download/dotnet/10.0
- Version we use: 10
- Where it goes: Its own installer.

## 6. The mods from their authors

These may not be passed on, or we could not find out. Please get them from the pages below, the way each page wants it: that way their authors see that you use them. All of them are optional. One at a time, and a look into the game after each.

In the installer, **Get the other mods** shows this list, opens the page and looks whether the mod is there. It downloads nothing.

We use the version named here. A newer one may be better or may not fit; our changes only go onto the version named.

### Subwoofer++ (MTX)

Boxes, bass and rattle in the trunk, F8.

- Author: Azzerrtix
- Page: https://libertycity.net/files/gta-6/251014-subwoofer-mtx-subwoofer-for-schafter-s.html
- Version we use: 1.5.1
- Where it goes: The mod's own readme says so.
- Settings: Then press "Add our small changes" in the installer. It only fits 1.5.1.

### Homestead

Buy homes, furniture, pets, garages. T on foot.

- Author: seven
- Page: https://git.gtahub.st/seven/homestead
- Version we use: 0.5.4
- Where it goes: The mod's own readme says so.
- Settings: Newer versions bring police raids of their own. Switch those off in its settings: HustleCity has its own raids.
- On December 29, 2026 Windows Defender called its app, Homestead.exe, a trojan (Win32/Malgent). We do not know whether that is a false alarm. Read its page and decide for yourself.

### VI Emotes

Emote wheel, dances.

- Author: skicarver522 and contributors
- Page: https://github.com/skicarver522/VI-Emotes
- Version we use: 2.0.1
- Where it goes: The mod's own readme says so.
- The code may be shared, its dances and music may not, so the whole mod comes from its page.

### Total Pain

Dives and slow-motion shooting, F3.

- Author: Reality Overlay
- Page: https://github.com/realityoverlaystudio/GTA-VI-Total-Pain-MOD
- Version we use: R61 beta
- Where it goes: Its own setup program.
- Settings: HustleCity turns the dive into Shift + Space twice.

### Fight Club VI

Fist fights to join after 10 PM.

- Author: eyedeuh (Veil Studios)
- Page: https://github.com/eyedeuh/Fight-Club-VI
- Version we use: 0.3.2 beta
- Where it goes: The mod's own readme says so.

### Southpaw

Jason gets Lucia's kicks and throws.

- Author: eyedeuh (Veil Studios)
- Page: https://github.com/eyedeuh/SOUTHPAW
- Version we use: 0.2.1
- Where it goes: The mod's own readme says so.

### Brutal Fistfights VI

Harder melee.

- Author: Ridz
- Page: https://gta6-mods.fr/en/gorevi/
- Version we use: 0.5.6
- Where it goes: The VODKA folder: mods.
- Settings: IncreasePerHit 5, MaximumPercent 35, DurationMs 50.

### Gore VI

More blood. F11 stops it.

- Author: Ridz
- Page: https://gta6-mods.fr/en/gorevi/
- Version we use: 0.6
- Where it goes: The VODKA folder: mods.
- Settings: Both Chance values 15, CorpseSeconds 240, MaxCorpses 10.

### Muzzle Blast

Smoke and blast from the muzzle.

- Author: AndrewFathMods (Fath)
- Page: https://libertycity.net/files/gta-6/251011-realistic-muzzle-effects.html
- Version we use: 1.2
- Where it goes: The VODKA folder: mods.
- Settings: smoke 0.4, air 0, heat 0. Else it gets in the way of aiming.

### Bullet Impacts

Better bullet hits.

- Author: AndrewFathMods (Fath)
- Page: https://gta6-mods.fr/en/faths-bullet-impacts/
- Version we use: 1.0
- Where it goes: The VODKA folder: mods.

### Real Gun Names

Real names on the guns.

- Author: AndrewFathMods (Fath)
- Page: https://libertycity.net/files/gta-6/251010-faths-real-gun-names-real-weapon-names.html
- Version we use: 1.1
- Where it goes: The VODKA folder: scripts.

### Enhanced Muzzle Flash

Better muzzle flash.

- Author: PXRPLEXUS
- Page: https://libertycity.net/files/gta-6/250665-enhanced-muzzle-flash-vfx-huge-update.html
- Version we use: 1.0.1
- Where it goes: The VODKA folder: mods.
- Use only the page's own download button: its author warns of a bad link in the comments.

### They Started It

Hitting back is no crime when they started it.

- Author: tomtom123
- Page: https://gta6-mods.fr/en/they-started-it-police-arrest-whoever-attacks-you/
- Version we use: 1.0.0
- Where it goes: The VODKA folder: plugins.

### Quit Freaking Out

People stop diving away from passing cars.

- Author: Cjsociwll
- Page: https://gta6-mods.fr/en/quit-freaking-out/
- Version we use: no version
- Where it goes: The VODKA folder: scripts.

### Valoria Real Vehicles

BMW M4, Testarossa, GT3 RS and Taycan.

- Author: Valoria Mods (BSC) and others
- Page: https://github.com/Biscuitfr/gta6-real-vehicles-pack-valoria
- Version we use: 2.1.0
- Where it goes: The mod's own readme says so.
- One of the four may be shared, but the pack belongs together, so it comes from its page.

### Real Car Logos

Real badges and names on the cars.

- Author: robin00795
- Page: https://github.com/robin00795/gta6-real-car-logos
- Version we use: 1.9
- Where it goes: The mod's own readme says so.
- Only for game build 1.0.2.1.

### Flash to Pass

High beams move traffic, Mouse 4.

- Author: Nosee (NoseeMods)
- Page: https://libertycity.net/files/gta-6/250649-nosee-flash-to-pass-headlight-flashing.html
- Version we use: 6.5
- Where it goes: The mod's own readme says so.

### Garage Lens

Car pictures in the garage list.

- Author: GreyTheImp and contributors
- Page: https://github.com/GreyTheImp/Garage-Lens
- Version we use: 0.5.1
- Where it goes: The mod's own readme says so.
- The code may be shared, its pictures may not.

### Sleeping Around, RV Camper

A camper you can live in.

- Author: sjackp
- Page: https://github.com/sjackp/sleeping-around-rv-camper
- Version we use: 0.9.0
- Where it goes: The mod's own readme says so.

### Bayside Safehouse

The Bayside flat back after chapter 3.

- Author: sjackp
- Page: https://github.com/sjackp/bayside-safehouse
- Version we use: 0.1.0
- Where it goes: The mod's own readme says so.

### Y Hotel Safehouse

The Y Hotel suite back after chapter 4.

- Author: sjackp
- Page: https://github.com/sjackp/y-hotel-safehouse
- Version we use: 0.1.0
- Where it goes: The mod's own readme says so.

### Sharper Far Textures

Textures stay sharp further away.

- Author: YourDevil54
- Page: https://libertycity.net/files/gta-6/251166-texture-quality-at-close-range-mod-vodka.html
- Version we use: 2.0.0
- Where it goes: The VODKA folder: mods.
- Settings: multiplier 2.
- Two visitors of its page say their scanner flagged it. Look at it yourself before you use it.

### No Honor

Your criminal profile stays Professional.

- Author: noburu
- Page: https://github.com/noburuboer/gta6-no-honor
- Version we use: 1.1.0
- Where it goes: The mod's own readme says so.

### Tuned Exhaust

Pops, bangs and flames.

- Author: KZIOX
- Page: https://libertycity.net/files/gta-6/251323-kziox-tuned-exhaust.html
- Version we use: 2.1.1
- Where it goes: The mod's own readme says so.

### Lights Out

Night vision goggles, hold Left.

- Author: bside
- Page: https://gta6-mods.fr/en/lights-out/
- Version we use: 1.0.0
- Where it goes: The mod's own readme says so.

### Realistic Rain on Glass

Drops on the glass that move with your speed.

- Author: Mixmad
- Page: https://gta6-mods.fr/en/realistic-rain-on-glass/
- Version we use: 1.0
- Where it goes: The mod's own readme says so.
- Made for VODKA 0.9.2. On VODKA Continued 1.1.4 with the Legacy renderer we saw the wet windscreen work, with 21 of its 41 files in use. On Native not tried. Take it out before you update VODKA.

### Brakes

Four brake kits in the car shop.

- Author: Paraxyoz
- Page: https://libertycity.net/files/gta-6/251161-brake-tuning-in-vehicle-workshops.html
- Version we use: 0.1.3
- Where it goes: The VODKA folder: plugins.
- The page calls it Brake Tuning in Vehicle Workshops.

### Enhanced Penetration

Bullets go through thin cover.

- Author: PXRPLEXUS
- Page: https://libertycity.net/files/gta-6/250761-enhanced-ballistic-mod-updated.html
- Version we use: 1.2.1
- Where it goes: The VODKA folder: mods.
- Its page calls it Enhanced Ballistic Mod and gives no version, so it may be newer than ours.

### Realistic Traffic and Pedestrian Density

Rush hours, quiet nights.

- Author: 204lama
- Page: https://libertycity.net/files/gta-6/251481-realistic-traffic-pedestrian-density.html
- Version we use: 0.9.0
- Where it goes: The VODKA folder: plugins.
- MIT by the licence file in its download. Its page does not say so, so it comes from there.

### Sprint Indoors and Hotel Fast Travel

Run indoors, travel between hotels.

- Author: Derksniff and contributors
- Page: https://gitlab.com/Derksniff/gta6-sprint-indoors-hotel-fast-travel
- Version we use: 1.0.0
- Where it goes: The VODKA folder: plugins\SprintIndoorsHotelFastTravel.asi and its two .ini files go into plugins.
- No longer in the pack: on December 30, 2026 VirusTotal showed 20 of 52 virus scanners flagging the file of 1.0.0. Its author says that antivirus programs flag it, and publishes the source. We do not know whether the alarm is false. Read its page and decide for yourself. Leave your protection on.

### Sit Anywhere

Sit down, F6.

- Author: FonZodiFonzi
- Page: https://libertycity.net/files/gta-6/251513-sit-anywhere-sit-on-sofas-chairs.html
- Version we use: 5.3-ground
- Where it goes: The VODKA folder: mods.
- Settings: SitKey F6, UseController 0, ShowNativePrompt 0.

### VIbrant

Brighter police lights and sirens.

- Author: Proper
- Page: https://github.com/properrrr/VIbrant
- Version we use: 0.15.7
- Where it goes: The mod's own readme says so.
- Its code is GPL-3.0, but its page says that the makers of its siren recordings are not known and that they are not under that licence. So it comes from its page.

### Auto Indicators

Turn signals by themselves.

- Author: LoronsoDev
- Page: https://github.com/LoronsoDev/gta6-vise-mods
- Version we use: 1.0.2
- Where it goes: The mod's own readme says so.
- It may be shared, but it is not in the setup we play right now, so it was not tried with this pack.

### Spotify for GTA VI

Spotify as a radio station.

- Author: MenfaMAN
- Page: https://github.com/MenfaMAN/gta-vi-spotify-radio
- Version we use: 0.2.0
- Where it goes: The mod's own readme says so.
- We play with a build of it that we changed (number pad keys, bass for the subwoofer). That one is not handed out yet, so this is its author's own. Spotify's player and your login are yours to add: sign in yourself.

### Valoria Weather, Noel

Snow and seasons.

- Author: BSC (Valoria), from Dynamic Weather and Seasons by lagman (kGierek)
- Page: https://github.com/Biscuitfr/Valoria-Weather
- Version we use: 0.4.4
- Where it goes: ValoriaNoelNatif.asi from its author's download goes into the folder mods in your VODKA folder.
- The snow version of this edition has it in the pack. Insert opens its menu, where the amount of snow is set. VODKA has a weather fix of its own. With this mod: launcher, Settings, Game, Fixes, Rain fix off.

## 7. Our small changes

Press **Add our small changes** once the mods are in. It changes only the files of a version it knows, and **Uninstall** takes the changes out again.

- **VISE 1.2.1:** no script data inside the story save (settings)
- **VISE 1.2.1 menu:** its menu on Home, because Insert belongs to Valoria Weather (settings)
- **Subwoofer++ (MTX) 1.5.1:** Spotify plays through the box, muffled sound from outside, a trunk lid that rattles, a new menu (only if the installer you have carries it)
- **Tuned Exhaust 2.1.1:** our changes (only if the installer you have carries it)
- **VI Emotes 2.0.1:** mouse, names, a bigger wheel (only if the installer you have carries it)
- **Brutal Fistfights VI 0.5.6:** toned down (settings)
- **Gore VI 0.6:** toned down (settings)
- **Muzzle Blast 1.2:** less smoke in front of the sight (settings)
- **Sit Anywhere 5.3-ground:** keyboard only (settings)

## 8. Leonida Outfitters, last

### Leonida Outfitters (Wardrobe Studio)

24,000 clothes, hair, tattoos.

- Author: SirReborn
- Page: https://github.com/SirReborn/leonida-outfitters
- Version we use: 2.3.3
- Where it goes: Its own Install.bat, after all other mods. It builds the clothes from your copy of the game; never copy its files by hand.
- Settings: Pick "Immersive" to buy the clothes in the game's shops.
- Keep the unpacked folder. Remove it only with its own Uninstall.bat, or payouts in your save go wrong.

## If something is wrong

1. Installer, **Verify**.
2. Take the last mod out that you put in.
3. `vise.log` in the VODKA folder and `mods\ViceHook.log` say what failed.

Fan-made. Not made or endorsed by Rockstar Games or Take-Two Interactive.
