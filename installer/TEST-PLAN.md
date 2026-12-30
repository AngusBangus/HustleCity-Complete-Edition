# Test plan

Game and launcher closed. Stop at the first surprise.

## The backup first

1. `local-backup\backup.ps1 -To <other drive> -List`: "SELF TEST GOOD" must be there. No Spotify `data`, `cache`, `auth.json`, `credentials` in it.
2. Without `-List`. Then **Check my files** in the program it made: all good.
3. Put it back into a **copy** of the VODKA folder, never first into the real one: change one `.ini`, delete one `.dll`, Put it back, compare hashes, Undo that. The program also knows the real saves folder: leave the tick for saves and progress off in this test. Then once with the tick, only up to the question: it must name the newer saves with their dates. **Cancel.**

## The public pack

4. `build.ps1 ... -List`, and once more with `-Snow`. There are two versions: without `-Snow` the mods of `snowOnly` in `pack.json` are linked (no-snow), with it they are packed (snow). Every step from here on is done for both.
   - "not in its author's download": another version, or a file we changed. Find out which. Do not just add it to `changed`.
   - "no .ini in its download": start that mod once in a clean folder and see what it writes.
   - A personal thing: take it out of the file. `-FalseAlarm` (the search before packing) and `pii_allow.txt` (the one after) only after reading the line.
   - Truekeys: `python installer\name_changes.py <the author's truekeys.ini> <ours> > installer\ours\truekeys-changes.json`, then write a reason into every line and take out personal taste. Without it the build stops.
   - Truekeys: are all its files in the game folder called `truekeys*`? If not, name them in `gameFiles`.
   - HustleCity's wheel opens VISE on Home and Kerosene on F4 in this edition (`edit` in `pack.json`).
   - The controller version: once more with `-Controller` (never with `-Snow`). Truekeys must be "not in this version, neither packed nor linked", and no file may go into the game folder. Then `python installer\tests\trial_over.py <the no-snow exe> <the controller exe> <new folder>`: OVER GOOD.
5. Build both. The folder, the window title and every file say `no-snow` or `snow`. Read `manifest.json`: the snow mod is among the files in one and among the links in the other. Unpack a part and search it for names yourself, too.
6. **A clean setup:** a new folder with VODKA and VISE from their own pages and nothing else, and an empty folder as the game folder.
   ```
   $p = Start-Process .\HustleCity-Complete-Edition-no-snow.exe "/install /vodka C:\t\VODKA /game C:\t\game /log C:\t\1.txt" -Wait -PassThru; $p.ExitCode
   $p = Start-Process .\HustleCity-Complete-Edition-no-snow.exe "/check /vodka C:\t\VODKA /game C:\t\game /log C:\t\2.txt" -Wait -PassThru; $p.ExitCode
   ```
   Both 0. Once more without VISE: the second one is 1 and names VISE.
7. **The window:** Get the other mods (every page opens, "There?" is right), Verify, change an `.ini` and delete a `.dll`, Install again: the `.dll` comes back, the `.ini` stays.
8. **In the game,** with a spare save: VISE on Home, Kerosene on F4, wheel, phone, slide, sit, sirens, street names, snow (in the snow version; none in the other), and every key in docs/KEYS.md that belongs to a packed mod. No `[ERROR]` in `vise.log`.
9. **Linked mods:** put in two from their pages, then Add our small changes: only the known version is changed.
10. **Uninstall** while one file is held open: it is named, the rest goes. Close it, once more: only `_backups` and files the game wrote are left.
11. **Follow docs/SETUP.md** (snow: docs/SETUP-SNOW.md) from the top as if you knew nothing. Every sentence that does not fit gets changed.
12. Nothing goes online before the owner of this repo says so. Then two draft releases, `v<version>-no-snow` and `v<version>-snow`, each with all the files of its folder: `.exe`, all parts, `sources.zip`, the `-files.zip`, `manifest.json`, `SETUP.txt`, `SHA256SUMS.txt`. The titles end in `: NO SNOW` and `: SNOW`, the texts are `RELEASE-NOTES.md` and `RELEASE-NOTES-SNOW.md`.
