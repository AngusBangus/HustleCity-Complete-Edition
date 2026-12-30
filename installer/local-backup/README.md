# Your own backup

For your own PC only. **Never upload or pass on what it makes:** saves, settings and other people's mods are in it.

`powershell -NoProfile -ExecutionPolicy Bypass -File installer\local-backup\backup.ps1 -Vodka <folder with vodka-continued.exe> -Game <folder with game_scarlett_master.exe> -To D:\Backups`

Close the game and the VODKA launcher first. `-List` only shows what would go in. Best on another drive. It takes about as much space as your VODKA folder.

## What is in it

- The whole VODKA folder, with all mods, settings and the graphics files
- Progress: HustleCity and the other scripts (`scripts\.data`), Fight Club's records, Homestead's ledger, World Outfits, your characters and looks from the editor, Kerosene's state
- The game's saves and Homestead's homes (`%LOCALAPPDATA%\larp\data`)
- The launcher's settings, Truekeys, and the clothes Leonida Outfitters built into the game folder

Not in it: the game, logs, the installer's own `_backups` folder, and the Spotify login. Sign in to Spotify again after putting it back.

## Putting it back

Start `Put-Backup-Back.exe` in the backup's folder. The game has to be the same build.

| Button | What it does |
|---|---|
| **Put it back** | Checks the backup, then puts back every file that differs. What it replaces is kept |
| the tick | Also saves and progress. Without it they stay as they are now. If some are newer than the backup, it names them with their dates and asks before an older one goes over them |
| **Check my files** | Compares, changes nothing |
| **Undo that** | Back to before. Saves written since then stay, unless you say otherwise |

If the power goes out in the middle, the next **Put it back** or **Undo that** repairs it. If a file is in use, it is named: close what uses it and press the button again.
