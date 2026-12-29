# tools

## pii_check.py: nothing personal goes out

Looks through folders and zip files for anything that belongs to one person or one PC: names, user names, e-mails,
the PC's name, user folders in paths, IP and MAC addresses, tokens and passwords, private links, files of a game that
was played (logs, saves, progress, backups, Spotify data, shortcuts, desktop.ini, Thumbs.db) and metadata (zip
comments and owners, PNG text chunks, JPEG Exif, PE version strings, .pdb paths). Standard library only.

```
python -I tools/pii_check.py --patterns <private patterns file> <folder or zip> ...
```

- Every hit is one line, `file:line: kind: what`, with the hit masked. Exit code 1 when anything was found, 0 when
  clean, 2 when it could not run.
- The patterns file holds the private words (`kind: text`, one a line) and is **never published**: `tools/pii_patterns.txt`
  is in `.gitignore`, and the master copy lives outside the repo on the build PC. `--patterns FILE` or `$PII_PATTERNS`
  names it. `allow: REGEX` lines in it name false alarms.
- Files that belong to a run of the game are named, never opened. `vise-vfs.asi` and `Homestead.exe` are not opened
  either (the rule for helpers on the build PC); `--open-all` opens them.
- Word matches are whole words: a car called `wym...car` that happens to hold a user name is not a hit.

**Before every build**: run it over the unpacked HustleCity release, the installer's output folder (the parts, the
files zip, the sources zip, `manifest.json`, `SETUP.txt`) and the repo itself, and go on only when it says `clean`.

```
python -I tools/pii_check.py --patterns E:\...\pii_patterns.txt <release folder> installer\out\<build> .
```

Test: `python -I tools/tests/test_pii_check.py` (a made-up folder with one file of each kind and clean files;
everything in it is invented).
