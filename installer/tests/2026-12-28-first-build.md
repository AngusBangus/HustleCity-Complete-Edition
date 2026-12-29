# First build of the installer, Dec 28, 2026, 8:10 to 8:15 PM PC time (Diana)

Branch `cloud/installer-build` from `cloud/installer` 501cf9a. Windows 11, csc of .NET Framework 4.8, PowerShell 5.1. No game, no download: everything on an empty folder in the session's scratch folder. Nothing of this is in a game.

## What was done, in the order of TEST-PLAN.md
- **Compile:** `Core.cs`, `Build.cs`, `SelfTest.cs`, `Window.cs`: all three targets compile at the first try, no warning at `/warn:4`.
- **Self test:** 2 of 70 failed. Cause: `Builder.Settings()` returned "not found" for a settings file that was in the author's download but had a fault in our change list, so the mod got a second, wrong problem, "none of its files found". Repaired in b04767b: the return value means "the author's file is there". After it: `SELF TEST GOOD`. `tests/test_lists.py` LISTS GOOD, `tests/test_journal.py` all ok.
- **Steps 1 to 3 (local-backup):** not done. They read a real VODKA folder: 47's.
- **Step 4, `-List`:** with every mod but HustleCity in `-LeaveOut` (the authors' downloads are not on this PC in `originals\<id>` form, and Diana does not download). HustleCity from a draft of the release packer: `python tools/release/build.py 0.2.1 <out> complete` on hustlecity `cloud/pc-scripts` (= release-0.2.1), unpacked. Empty folders for `-Vodka`, `-Game`, `-Originals`. `names.local.txt` with four placeholder words. Result: 208 files, 14.1 MB, HustleCity; 20 mods linked; 5 patches left out (no originals); no personal hit. `Good. Nothing was written.`
- **Step 5, build:** exe 133,632 bytes, part1.zip 11.9 MB, sources.zip empty (no GPL mod packed), manifest.json 208 files 55 links 4 changes, SETUP.txt, SHA256SUMS.txt. Searched by hand: no user name, no user folder, no `E:\`, no scratch path in manifest, SETUP or the exe's strings. `scan-zip.py` on the part: one hit, the bytes `e:/` inside `outfit_bag/lucia_3.png`, random picture data, not a path.
- **Step 6, clean setup:** `C:\...\t\VODKA` with a placeholder `vodka.exe` (a text file; the installer only asks whether it is there), empty `game` folder. `/install`: exit 0, "208 files put in", note "No game_scarlett_master.exe in the game folder. Fine for a test". `/check`: exit 0, "208 files are as they should be". `hc_wheel.luau` carries `vise_key = 0x24` and `kerosene_key = 0x73` (the `edit` of pack.json: Home and F4).
- **Step 7 by command line:** `plugins\drug-inv.asi` deleted, a line appended to `scripts\hc_wheel.luau`. `/check`: exit 1, Missing 1, Changed 1, both named. `/install`: exit 0, "2 files put in", the asi is back, the changed script is replaced by ours (it is no settings file, so that is right), and the changed copy is kept under `_backups\Complete-Edition\000001-...\changed\`. `/check`: exit 0, 208.
- **Step 10, uninstall:** exit 0, "Taken out: 210"; left: `_backups\` (two runs, with `undone.txt` and the kept change) and the placeholder `vodka.exe`. Nothing else.
- **The window:** starts, title "HustleCity Complete Edition 0.2.1", alive after 4 s, stopped by its pid. Not looked at, not clicked: that needs eyes.
- **Step 8 (in the game), 9 (linked mods), 11 (SETUP.md as a newcomer), 12 (release):** not done.

## What was seen that is not a fault, for the lead
- All times were UTC: the backup folders were called `000001-20261229-041318` and the manifest said built `2026-12-29` while the PC clock stood at 8:13 PM PST, Dec 28. Settled by Angus's rule of 8:18 PM PST (one clock): what a person reads (backup folder names, the built date, the dates of newer saves) is now the clock of the PC; inside, the manifest's times and the comparisons stay UTC. Self test green after it.
- `pack.json` names the versions of before Dec 28 (VISE 1.1.0, ViceHook 0.31.0, Truekeys 0.5.2, HustleCity 0.2.0, Valoria 0.4.4, Kerosene 0.15.0-alpha). Not changed here.
- The build needs `installer\names.local.txt` with at least two real lines (names, user names, e-mails) besides USERNAME and COMPUTERNAME. Only Angus can write that list.

## For 47 (needs a game or his folders)
1. TEST-PLAN steps 1 to 3 on a copy of VODKA: `local-backup\backup.ps1 -To <other drive> -List`, then without, then Put it back into a copy.
2. A full build with the authors' downloads unpacked into `originals\<id>` and the source zips of the seven GPL/AGPL mods in `originals\source`, after `pack.json` has the versions of his game.
3. Step 7 in the window, and step 8 in the test copy with a spare save: VISE on Home, Kerosene on F4, wheel, phone, every key of docs/KEYS.md that belongs to a packed mod, no `[ERROR]` in vise.log.
