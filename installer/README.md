# The installer

One `HustleCity-Complete-Edition.exe` and a few `.partN.zip` files beside it. **Private: most of these mods may not be passed on.** Not built yet: it is made from the real game folder once 0.2.0 is stable.

## Using it

1. Put the `.exe` and **all** part files from the release into one folder.
2. Close the game and the VODKA launcher. Start the `.exe`.
3. Check the two folders: the one with `vodka.exe`, and the game's one with `game_scarlett_master.exe`. **Install**.
4. Do the steps it shows at the end ([BY-HAND.txt](BY-HAND.txt)). Leonida Outfitters, the Spotify login and .NET are among them.

| Button | What it does |
|---|---|
| **Install** | Checks every part, unpacks, checks every file, and only then puts them in. Whatever it replaces is kept in `VODKA\_backups\Complete-Edition`. If something goes wrong it puts everything back |
| **Check my files** | Compares every file with the list. Changed settings are listed apart: that is normal |
| **Uninstall** | Takes out what it put in and puts back what was there. Files changed since are kept aside |

Saves and progress are never touched, and are **not in this backup**. A look you saved in the character editor is only put in where there is none.

**Windows will warn.** The program is not signed, so SmartScreen says "unknown publisher". That is expected for a program we built ourselves. Compare it with `SHA256SUMS.txt` (`Get-FileHash .\HustleCity-Complete-Edition.exe`) and decide for yourself. Leave your protection on. If an antivirus objects to a file, stop and find out why.

The parts are plain zip files: without the installer, `vodka\` goes into the VODKA folder and `game\` into the game's.

## What it needs

- GTA VI for PC, build **1.0.2.1**. The game is not in here
- Windows 10 or 11, 64 bit, about **9 GB** free while installing
- An RTX or RX 6000 card or newer, 8 GB of video memory (VODKA's own minimum)
- [.NET 10 Desktop Runtime x64](https://dotnet.microsoft.com/download/dotnet/10.0) for the subwoofer
- Microsoft Edge WebView2 for VODKA's launcher (Windows 11 has it)
- The internet once, for the graphics files VODKA fetches itself
- Leonida Outfitters 2.3.1, from its own page

## Building it

`powershell -NoProfile -ExecutionPolicy Bypass -File installer\build.ps1`

Uses only what is in Windows. `-List` shows what would go in and writes nothing. It stops when `setup.json` does not know a file, when it finds a name, e-mail or login, or when its self test fails. How to test the result: [TEST-PLAN.md](TEST-PLAN.md).

| File | What it is |
|---|---|
| `setup.json` | Which file belongs to which mod, and what stays out and why |
| `src/Core.cs` | Install, check, uninstall |
| `src/Window.cs` | The window |
| `src/Build.cs` | Picks, scans and packs |
| `src/SelfTest.cs` | Runs before every build |
| `tests/` | `python3 -I tests/test_setup.py` and `test_journal.py`, run anywhere |
