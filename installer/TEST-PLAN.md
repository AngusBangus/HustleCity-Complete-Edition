# Test plan, for 47

Only after Angus said 0.2.0 is stable. Game and launcher closed. Stop at the first surprise and write it down.

The C# and the PowerShell have **never been compiled or run**: they were written on a machine without Windows. Expect small build errors first.

1. **Look first.** `build.ps1 -List`. It writes nothing outside TEMP.
   - "SELF TEST GOOD" must be there.
   - A file "setup.json does not know": give it a mod or a reason to stay out. Do not widen a pattern just to get through.
   - A personal thing found: take it out of the file, or leave the file out. `allowText` only for a proven false alarm; read the line yourself.
   - Add his e-mail addresses: `-AlsoLookFor 'a@b.c','d@e.f'`. Never write them into the repo.
   - "No file found for: Truekeys" means its files have another name: look in the game folder, fix the rule.
2. **Build.** `build.ps1` (with `-OutfittersZip <file>` if he has the 2.3.1 zip). Expect about 4.4 GB of files in 3 parts, each under 1.9 GB.
3. **Read `manifest.json`:** no `.data`, `credentials`, `token`, `.rpf`, `.log`. Open one part and look around.
4. **Into empty folders** (not his game):
   ```
   $t = 'E:\Projects\HustleCity\complete-test'; mkdir "$t\VODKA","$t\game"
   $p = Start-Process .\HustleCity-Complete-Edition.exe "/install /vodka $t\VODKA /game $t\game /log $t\1.txt" -Wait -PassThru; $p.ExitCode
   $p = Start-Process .\HustleCity-Complete-Edition.exe "/check /vodka $t\VODKA /game $t\game /log $t\2.txt" -Wait -PassThru; $p.ExitCode
   ```
   Both 0. Then compare with the real folder by `Get-FileHash`, ten files of ten mods.
5. **The window:** start the `.exe` by hand, pick the test folders, Check my files, change one `.ini`, delete one `.dll`, check again, Install again: only those come back.
6. **Start the game** from the test folder, with a spare save: VISE, ViceHook and Truekeys load, no `[ERROR]` in `vise.log`, wheel, phone, one car of Valoria, one sound of the subwoofer, rain on glass. Leonida Outfitters is not in there: that is right.
7. **Uninstall** with `/uninstall`: only `_backups`, and files the game wrote itself, are left.
8. **Over a filled folder:** copy the test VODKA, install over it, uninstall, compare all hashes with before.
9. **His real folder:** only "Check my files", which reads and nothing else. No install there.
10. **Online:** ask Angus first. Then a **draft** release in this private repo with the `.exe`, all parts, `manifest.json`, `BY-HAND.txt` and `SHA256SUMS.txt`. Download it once and compare the sums.
