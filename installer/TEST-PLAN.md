# Test plan

The C# and the PowerShell were written on a machine without Windows and have **never been compiled or run**. Expect small build errors first. Game and launcher closed. Stop at the first surprise.

## The backup first

1. `local-backup\backup.ps1 -To <other drive> -List`: "SELF TEST GOOD" must be there. No Spotify `data`, `cache`, `auth.json`, `credentials` in it.
2. Without `-List`. Then **Check my files** in the program it made: all good.
3. Put it back into a **copy** of the VODKA folder, never first into the real one: change one `.ini`, delete one `.dll`, Put it back, compare hashes, Undo that. The program also knows the real saves folder: leave the tick for saves and progress off in this test. Then once with the tick, only up to the question: it must name the newer saves with their dates. **Cancel.**

## The public pack

4. `build.ps1 ... -List`.
   - "not in its author's download": another version, or a file we changed. Find out which. Do not just add it to `changed`.
   - "no .ini in its download": start that mod once in a clean folder and see what it writes.
   - A personal thing: take it out of the file. `-FalseAlarm` only after reading the line.
   - Truekeys: `python installer\name_changes.py <the author's truekeys.ini> <ours> > installer\ours\truekeys-changes.json`, then write a reason into every line and take out personal taste. Without it the build stops.
   - Truekeys: are all its files in the game folder called `truekeys*`? If not, name them in `gameFiles`.
   - HustleCity's wheel opens VISE on Home and Kerosene on F4 in this edition (`edit` in `pack.json`).
5. Build. Read `manifest.json`. Unpack a part and search it for names yourself, too.
6. **A clean setup:** a new folder with VODKA from its own page and nothing else, and an empty folder as the game folder.
   ```
   $p = Start-Process .\HustleCity-Complete-Edition.exe "/install /vodka C:\t\VODKA /game C:\t\game /log C:\t\1.txt" -Wait -PassThru; $p.ExitCode
   $p = Start-Process .\HustleCity-Complete-Edition.exe "/check /vodka C:\t\VODKA /game C:\t\game /log C:\t\2.txt" -Wait -PassThru; $p.ExitCode
   ```
   Both 0.
7. **The window:** From their authors (every page opens, "There?" is right), Check, change an `.ini` and delete a `.dll`, Install again: the `.dll` comes back, the `.ini` stays.
8. **In the game,** with a spare save: VISE on Home, Kerosene on F4, wheel, phone, slide, sit, sirens, street names, snow, and every key in docs/KEYS.md that belongs to a packed mod. No `[ERROR]` in `vise.log`.
9. **Linked mods:** put in two from their pages, then Add our small changes: only the known version is changed.
10. **Uninstall** while one file is held open: it is named, the rest goes. Close it, once more: only `_backups` and files the game wrote are left.
11. **Follow docs/SETUP.md** from the top as if you knew nothing. Every sentence that does not fit gets changed.
12. Nothing goes online before the owner of this repo says so. Then a draft release: `.exe`, all parts, `sources.zip`, `manifest.json`, `SETUP.txt`, `SHA256SUMS.txt`.
