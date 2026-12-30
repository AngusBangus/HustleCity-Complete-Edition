# The installer

Players: read [SETUP](../docs/SETUP.md), or [SETUP-SNOW](../docs/SETUP-SNOW.md) for the snow version. This page is for whoever builds it. **Nothing here has been released yet.**

## How it decides

| List | What is in it |
|---|---|
| [pack.json](pack.json) | The only mods that may be packed, each with its licence and where that is written |
| [links.json](links.json) | Everything else: author, page, version, where it goes |
| [changes.json](changes.json) | Our small changes to linked mods: settings, or patches without a word of the original |

- An unchanged file is packed only if it is **byte for byte in the author's own download**. A file we changed has to be named as such.
- `notOurs` in `pack.json` names what never goes out, wherever it comes from. The build stops at it, also inside a source zip. VISE is there since Windows Defender called one of its files a trojan (December 29, 2026) and nobody has shown that to be a false alarm.
- What the pack cannot do without (VODKA, VISE) is `needed` in `links.json`. The installer looks whether it is there, whole, and the version named, and says what is missing. It never opens or downloads it.
- Settings are the author's defaults with our few values in them, never a copy of somebody's own.
- Our key setup is the author's `truekeys.ini` with the lines named in `ours/truekeys-changes.json`, each with its reason. `name_changes.py` makes a draft.
- The build stops at a missing licence text, a missing source for a GPL mod, a name, an e-mail, or a login.
- The installer refuses to name saves, progress, or game archives at all.

## Building

1. Unpack each author's download into `originals\<id>` (the ids are in `pack.json`), and put the source of every GPL mod into `originals\source`, by the exact name in `pack.json`.
2. For patches: the originals of `vi-emotes` and `subwoofer` into folders of those names. Without an original the build takes the patch kept in [patches](patches), made from the versions in `changes.json`. What is in neither is left out, and the build says so.
   Not `tuned-exhaust`: its author allows changes only with permission, and we have none. No original in that folder, or the build makes its patch.
3. The private list of names, user names and e-mails that must not be in anything: `tools\pii_patterns.txt`, or `-Patterns <file>`. Git ignores it. [tools](../tools/README.md) says what goes in.
   At the end the build looks through everything it made with `tools\pii_check.py`, inside the zips too, and stops at any hit. A hit that was read and is nobody's secret goes into `pii_allow.txt`, with its reason.
4. Look, then build:

```
powershell -NoProfile -ExecutionPolicy Bypass -File installer\build.ps1 -Vodka <folder> -Game <folder> -HustleCity <unpacked release> -Originals <folder> -List
powershell -NoProfile -ExecutionPolicy Bypass -File installer\build.ps1 -Vodka <folder> -Game <folder> -HustleCity <unpacked release> -Originals <folder>
```

**Two versions come from the one list.** Without `-Snow` the build makes the **no-snow** version: the mods that `pack.json` names in `snowOnly` are linked instead of packed. With `-Snow` it makes the **snow** version, with them in the pack. The build writes `-no-snow` or `-snow` behind the version and into the name of every file itself, and takes the guide and the release page of that version. Build both, into two folders.

**A third version is for players with a controller alone:** `-Controller` makes the no-snow version without the mods that `pack.json` names in `keysOnly` (Truekeys, which lets a controller through only while keyboard and mouse are left alone). They are neither packed nor linked, and what `links.json` marks with `onlyWith` is not said. The build writes `-controller` behind the version and into every file name, and takes [SETUP-CONTROLLER](../docs/SETUP-CONTROLLER.md) and `RELEASE-NOTES-CONTROLLER.md`. Its installer puts nothing into the game folder. Where it finds Truekeys already in (the game's own file under its kept name), it says so and changes nothing: Uninstall first. Not together with `-Snow`.

`-LeaveOut id,id` links a mod this time instead of packing it. It needs Python 3; everything else is in Windows. Before you give it to anybody: [TEST-PLAN](TEST-PLAN.md).

| File | What it is |
|---|---|
| `src/Core.cs` | Install, check, uninstall, changes. Shared with the backup tool |
| `src/Build.cs` | Picks, searches for personal things, packs |
| `src/Window.cs` | The window |
| `src/SelfTest.cs` | Runs before every build |
| `make_setup.py` | Writes the guide and the text of the release page from the lists, for both versions: `docs/SETUP.md` and `RELEASE-NOTES.md` (no snow), `docs/SETUP-SNOW.md` and `RELEASE-NOTES-SNOW.md` (snow) |
| `make_files_zip.py` | The same files as one plain zip, for people who do not want an .exe |
| `make_patch.py` | Makes a patch that holds only our text |
| `patches/` | The patches as `make_patch.py` made them, for a build without the originals. Make them again when our version changes |
| `local-backup/` | [A full backup of your own setup](local-backup/README.md), for your own PC |
| `tests/` | `python3 tests/test_lists.py` and `test_journal.py`, on any system. `selftest.ps1`: the engine, no window. `trial.py <exe> <new folder>`: the built exe in made-up folders, no window. `trial_over.py <exe with Truekeys> <controller exe> <new folder>`: one version over the other, both ways |
| `../.github/workflows/windows.yml` | All of it on a Windows machine of GitHub's at every push, with the window clicked through and pictures of it. A tag `try/<release>` runs the real download of that release there, with a virus scan; `gh workflow run windows.yml -f release=<release>` does it again without a new tag |
