// Both build scripts run this before they pack anything: small made-up folders in TEMP, the real code. Exit code 0 = all good.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace CompleteEdition
{
    public static class SelfTest
    {
        static int failed;
        static string top;
        const string Head = "\"edition\":\"T\",\"gameBuild\":\"1\",\"gameExe\":\"g.exe\",\"gameExeTimestamp\":1,\"closed\":[]";

        static void Is(bool good, string what)
        {
            Console.WriteLine((good ? "ok    " : "FAIL  ") + what);
            if (!good) failed++;
        }

        static void Put(string file, string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllText(file, text);
        }

        // Everything in a folder as one text, without what the installer keeps for itself.
        static string Picture(string folder)
        {
            List<string> l = new List<string>();
            foreach (string f in Directory.GetFiles(folder, "*", SearchOption.AllDirectories))
                if (f.IndexOf("_backups") < 0) l.Add(f.Substring(folder.Length) + "=" + Files.Sha(f));
            foreach (string d in Directory.GetDirectories(folder, "*", SearchOption.AllDirectories))
                if (d.IndexOf("_backups") < 0) l.Add(d.Substring(folder.Length) + "\\");
            l.Sort(StringComparer.Ordinal);
            return string.Join("\n", l.ToArray());
        }

        static string Throws(Action a)
        {
            try { a(); return null; }
            catch (Exception e) { return e.Message; }
        }

        static void Nothing(int p) { }

        // The small made-up pack by itself, for the test of the window (tests/WindowTest.cs): the parts are in <folder>\out.
        public static Manifest Pack(string folder)
        {
            top = folder;
            Directory.CreateDirectory(top + "\\out");
            return Building();
        }

        public static int Main()
        {
            top = Path.Combine(Path.GetTempPath(), "hc-selftest-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(top + "\\out");
                Manifest m = Building();
                Edition();
                Scanning();
                Installing(m);
                Cleaning(m);
                Updating();
                Changing();
                Needing();
                Launching();
                Counting();
                Picking(m);
                Setting();
                Local();
            }
            catch (Exception e) { Console.WriteLine("FAIL  " + e); failed++; }
            finally { if (Directory.Exists(top)) Directory.Delete(top, true); }
            Console.WriteLine(failed == 0 ? "SELF TEST GOOD" : failed + " FAILED");
            return failed == 0 ? 0 : 1;
        }

        static Builder Public(string v, string g, string[] leave)
        {
            string pack = "{" + Head + ",\"never\":[\"*.log\",\"**/.data/**\"],\"skipFolders\":[\"_backups/\"],\"notOurs\":[{\"what\":\"The loader\",\"files\":[\"loader_*.asi\"]}],\"mods\":["
                + "{\"id\": \"a\",\"name\":\"A\",\"licence\":\"MIT\",\"url\":\"https://a.example/\",\"where\":\"into mods\",\"files\":[\"mods/a.*\",\"mods/deep/**\"],\"changed\":[\"mods/ours.dll\"],\"edit\":[{\"path\":\"mods/ours.dll\",\"is\":\"for somebody\",\"becomes\":\"for all\"}],\"settings\":[{\"path\":\"mods/a.ini\",\"set\":{\"[S] x\":\"5\"}}]},"
                + "{\"id\": \"k\",\"name\":\"K\",\"licence\":\"GPL-3.0\",\"gameFiles\":[\"/truekeys*\",\"/loader.dll\"],\"changed\":[\"/loader.dll\"],\"keep\":{\"/loader.dll\":\"loader_original.dll\"},\"notices\":[\"THIRD.txt\"],\"source\":\"k-1.zip\",\"sourceHas\":[\"src/main.c\"],\"settings\":[{\"root\":\"game\",\"path\":\"truekeys.ini\",\"lines\":\"tk.json\"}]}]}";
            Builder b = new Builder();
            b.PlanPublic(pack, "{\"links\":[{\"name\":\"V\",\"url\":\"https://v.example/\",\"needed\":true,\"look\":[\"vodka/vodka.exe\"]}]}", v, g, top + "\\orig", top + "\\none", top + "\\ours", top + "\\temp", leave);
            return b;
        }

        static void Zip(params string[] entries)
        {
            string z = top + "\\orig\\source\\k-1.zip";
            Directory.CreateDirectory(Path.GetDirectoryName(z));
            if (File.Exists(z)) File.Delete(z);
            using (System.IO.Compression.ZipArchive a = System.IO.Compression.ZipFile.Open(z, System.IO.Compression.ZipArchiveMode.Create))
            foreach (string entry in entries)
                using (StreamWriter w = new StreamWriter(a.CreateEntry(entry).Open())) w.Write("int main;");
        }

        static Manifest Building()
        {
            string v = top + "\\from\\vodka", g = top + "\\from\\game", a = top + "\\orig\\a", k = top + "\\orig\\k";
            string big = new string('b', 300000);
            Put(v + "\\mods\\a.dll", "new a"); Put(a + "\\x\\a.dll", "new a");
            Put(v + "\\mods\\deep\\er\\b.bin", big); Put(a + "\\b.bin", big);
            Put(v + "\\mods\\ours.dll", "ours for somebody"); Put(a + "\\ours.dll", "theirs");
            Put(v + "\\mods\\a.ini", "[S]\r\nx=99\r\nname=private"); Put(a + "\\a.ini", "; note\r\n[R]\r\nx=1\r\n[S]\r\nx = 1\r\ny=2");
            Put(v + "\\mods\\a.log", "log");
            Put(v + "\\scripts\\.data\\p.json", "progress");
            Put(a + "\\LICENSE", "MIT License\ntext"); Put(k + "\\LICENSE.txt", "  GNU GENERAL PUBLIC LICENSE\ntext");
            Put(g + "\\truekeys.ini", "the keys of this PC"); Put(k + "\\truekeys.ini", "[foot]\r\nC = LOOK # note\r\nC = OTHER\r\n[car]\r\nC = HORN");
            Put(g + "\\g.exe", "x");
            Put(g + "\\loader.dll", "ours loader");
            Builder b = Public(v, g, new string[0]);
            Is(b.Problems.Count == 3, "no source, no notice, no list of our key changes: each stops the build");
            Put(k + "\\THIRD.txt", "thanks");
            Put(top + "\\ours\\tk.json", "{\"changes\":[{\"section\":\"foot\",\"was\":\"C = LOOK\",\"becomes\":\"C = SHOULDER\",\"why\":\"\"}]}");
            Zip("wrong.c");
            Is(Public(v, g, new string[0]).Problems.Count == 2, "a wrong source zip and a change without a reason stop it too");
            Zip("k/src/main.c");
            Put(top + "\\ours\\tk.json", "{\"changes\":[{\"section\":\"foot\",\"was\":\"C = LOOK\",\"becomes\":\"C = SHOULDER\",\"why\":\"w\"},{\"section\":\"car\",\"was\":\"\",\"becomes\":\"X = Y\",\"why\":\"w\"}]}");
            b = Public(v, g, new string[0]);
            Is(b.M.Files.Count == 9 && File.ReadAllText(b.Source["game/truekeys.ini"]) == "[foot]\r\nC = SHOULDER\r\nC = OTHER\r\n[car]\r\nC = HORN\r\nX = Y", "keys: the author's file with our named lines, not the one of this PC");
            Is(b.Problems.Count == 0 && b.M.Files.Count == 9 && b.SourceCode.Count == 1, "takes nine files, no log, no progress");
            Is(File.ReadAllText(b.Source["vodka/mods/ours.dll"]) == "ours for all" && File.ReadAllText(v + "\\mods\\ours.dll") == "ours for somebody", "a text in a file we changed is another one in the pack, the file here stays");
            FileItem loader = b.M.Files.Find(delegate(FileItem x) { return x.Path == "loader.dll"; });
            Is(loader != null && loader.KeepAs == "loader_original.dll", "the loader knows the name the game's own file is kept under");
            Is(File.ReadAllText(b.Source["vodka/mods/a.ini"]) == "; note\r\n[R]\r\nx=1\r\n[S]\r\nx = 5\r\ny=2", "settings: the author's file with our value, not the one of this PC");
            Put(v + "\\mods\\a.dll", "somebody changed it");
            Is(Public(v, g, new string[0]).Problems.Count == 1, "a file that is not the author's stops the build");
            Put(v + "\\mods\\a.dll", "new a");
            Put(v + "\\mods\\a.copy", "new a");
            Is(Public(v, g, new string[0]).Problems.Count == 1, "a leftover with an author's bytes under another name stops the build");
            File.Delete(v + "\\mods\\a.copy");
            Put(a + "\\LICENSE", "A Licence\nMIT License");
            Is(Public(v, g, new string[0]).Problems.Count == 1, "a licence text that is not the licence named stops the build");
            Put(a + "\\LICENSE", "MIT License\ntext");
            Put(v + "\\mods\\deep\\loader_x.asi", "x"); Put(a + "\\loader_x.asi", "x");
            Is(Public(v, g, new string[0]).Problems.Count == 1, "what we do not hand out stops the build, also when its author allows it");
            File.Delete(v + "\\mods\\deep\\loader_x.asi");
            Zip("k/src/main.c", "bin/loader_y.asi");
            Is(Public(v, g, new string[0]).Problems.Count == 1, "... and in a source zip");
            Zip("k/src/main.c");
            Builder c = Public(v, g, new string[] { "a" });
            Is(c.Problems.Count == 0 && c.M.Links.Count == 2 && c.M.Files.Count == 4, "a mod left out is linked instead");
            Is(c.M.Links[1].Settings == "" && c.M.Links[1].Where == "into mods", "... its link says where it goes, and its list of settings files is not shown as a sentence: '" + c.M.Links[1].Settings + "'");
            Is(c.M.Changes.Count == 1 && c.M.Changes[0].Path == "mods/a.ini" && b.M.Changes.Count == 0, "... and our values for it go in with our small changes");

            b.Pack(top + "\\out", "t", "1", Nothing);
            b.Verify(top + "\\out");
            Manifest m = Manifest.Read(Manifest.Write(b.M));
            Is(m.Files.Count == 9 && m.Parts.Count == 1 && m.Links.Count == 1 && m.Links[0].Needed && m.Files[0].Sha == b.M.Files[0].Sha && m.Files.Find(delegate(FileItem x) { return x.Path == "loader.dll"; }).KeepAs == "loader_original.dll", "the list survives writing and reading");
            foreach (string bad in new string[] { "../x", "a/../../x", "C:/x", "/x", "scripts/.data/x.json", "scripts/lib/.data/x", "vise.storage.json", "a//b", "mods/rpf/data.rpf", "mods/Homestead/homestead-owned.tsv" })
                Is(Throws(delegate { Manifest.CheckPath("vodka", bad, false); }) != null, "refuses " + bad);
            return m;
        }

        // Our own release: files that stay out of this edition, and a text named by a pattern.
        static void Edition()
        {
            string h = top + "\\own";
            Put(h + "\\LICENSE.txt", "terms");
            Put(h + "\\files\\scripts\\a.luau", "-- for Ann's game (1)\n-- for Bob's game (2)\n");
            Put(h + "\\files\\scripts\\ring.wav", "not known whose");
            foreach (string times in new string[] { "2", "1" })
            {
                string pack = "{" + Head + ",\"mods\":[{\"id\": \"hustlecity\",\"name\":\"H\",\"licence\":\"ours\",\"without\":[{\"files\":[\"scripts/ring.wav\"],\"why\":\"w\"}],"
                    + "\"edit\":[{\"path\":\"scripts/a.luau\",\"like\":\"for \\\\w+'s game\",\"times\":\"" + times + "\",\"becomes\":\"for $1 all\"}]}]}";
                Builder b = new Builder();
                string wrong = Throws(delegate { b.PlanPublic(pack, "{\"links\":[]}", top + "\\from\\vodka", top + "\\from\\game", top + "\\orig", h, top + "\\ours", top + "\\temp", new string[0]); });
                if (times == "1") { Is(wrong != null, "a pattern that fits more often than it says stops the build"); continue; }
                Is(b.Problems.Count == 0 && b.M.Files.Count == 2 && !b.Source.ContainsKey("vodka/scripts/ring.wav") && b.Told.Count == 1, "a file of our own that stays out is not packed, and it is said");
                Is(File.ReadAllText(b.Source["vodka/scripts/a.luau"]) == "-- for $1 all (1)\n-- for $1 all (2)\n", "a text named by a pattern is another one in the pack");
            }
        }

        static void Scanning()
        {
            string z = new string('x', 5 << 20);
            string[][] tests = new string[][]
            {
                new string[] { "user folder in a text", "p=C:\\Users\\Someone1\\x" },
                new string[] { "name in a text", "; made for someone1" },
                new string[] { "user folder in a program", "\0\0\0c:/users/someone1/pdb" },
                new string[] { "name in a program", "\0\0made by Someone1\0\0" },
                new string[] { "name in a program, wide", "\0\0 \0S\0o\0m\0e\0o\0n\0e\01\0 \0" },
                new string[] { "GitHub token", "t=ghp_" + new string('a', 36) },
                new string[] { "refreshToken", "{\"refreshToken\":\"AQB1/x+yz0123456789abc==\"}" },
                new string[] { "accessToken in a program", "\0\0{\"accessToken\":\"AQB1/x+yz0123456789abc\"}" },
                new string[] { "token=", "url?token=abc123def456ghi789" },
                new string[] { "Bearer", "Authorization: Bearer abc123def456ghi789" },
                new string[] { "client_id", "client_id = 0123456789abcdef0123456789abcdef" },
                new string[] { "a short password", "[x]\npassword = hunter2" },
                new string[] { "a token deep in a big program", "\0" + z + "\"access_token\":\"abc123def456ghi789\"" + z },
                new string[] { "a name deep in a big text", z + " someone1 " + z }
            };
            foreach (string[] t in tests)
            {
                Put(top + "\\scan\\f.ini", t[1]);
                Builder b = new Builder();
                FileItem f = new FileItem();
                f.Root = "vodka"; f.Path = "f.ini"; f.Size = new FileInfo(top + "\\scan\\f.ini").Length;
                b.M.Files.Add(f);
                b.Source[f.Entry] = top + "\\scan\\f.ini";
                b.Scan(new string[] { "Someone1" }, new string[0], Nothing);
                Is(b.Found.Count >= 1 && b.Found[0].IndexOf("abc123") < 0, "scan finds: " + t[0]);
            }
            Put(top + "\\scan\\f.ini", "[a]\nkey = 5\n; tokens and passwords are not in here\nspeed=1200\n");
            Builder q = new Builder();
            FileItem h = new FileItem();
            h.Root = "vodka"; h.Path = "f.ini"; h.Size = 10;
            q.M.Files.Add(h);
            q.Source[h.Entry] = top + "\\scan\\f.ini";
            q.Scan(new string[] { "Someone1" }, new string[0], Nothing);
            Is(q.Found.Count == 0, "scan lets an ordinary file through");
        }

        static void Installing(Manifest m)
        {
            string o = top + "\\out";
            string v1 = top + "\\empty\\vodka", g1 = top + "\\empty\\game";
            Directory.CreateDirectory(v1);
            Directory.CreateDirectory(g1);
            Is(new Setup(m, o, v1, g1).Problems().Count == 1, "without VODKA it does not start");
            Put(v1 + "\\vodka.exe", "x");
            Is(Stops(new Setup(m, o, v1, g1)).Count == 1, "without the game's own loader it does not start");
            Put(g1 + "\\loader.dll", "the game's loader");
            Setup s = new Setup(m, o, v1, g1);
            Is(s.IsThere(m.Links[0]), "sees that a linked mod is there");
            Is(s.Install() == 9, "puts nine files into fresh folders");
            Is(File.ReadAllText(g1 + "\\loader.dll") == "ours loader" && File.ReadAllText(g1 + "\\loader_original.dll") == "the game's loader", "the game's own loader is kept beside ours under its _original name");
            CheckResult r = s.Check();
            Is(r.Good == 9 && r.Missing.Count + r.Changed.Count == 0, "check: all good");
            Is(s.Install() == 0, "a second time there is nothing to do");
            File.WriteAllText(v1 + "\\mods\\a.dll", "broken");
            File.WriteAllText(v1 + "\\mods\\a.ini", "x=2");
            File.Delete(g1 + "\\truekeys.ini");
            r = s.Check();
            Is(r.Changed.Count == 1 && r.Settings.Count == 1 && r.Missing.Count == 1, "check: one broken, one setting, one missing");
            Is(s.Install() == 2 && File.ReadAllText(v1 + "\\mods\\a.ini") == "x=2", "a reinstall mends two files and leaves the changed settings");

            string g9 = top + "\\other\\game";
            Directory.CreateDirectory(g9);
            Setup wrong = new Setup(m, o, v1, g9);
            Is(wrong.Problems().Count == 1 && Throws(delegate { wrong.Uninstall(); }) != null, "another game folder: refuses to install and to uninstall");
            Is(File.Exists(g1 + "\\truekeys.ini") && Directory.GetFiles(g9).Length == 0, "and touches neither");
            s.Uninstall();
            Is(!File.Exists(v1 + "\\mods\\a.dll") && !File.Exists(g1 + "\\truekeys.ini") && File.Exists(v1 + "\\vodka.exe"), "uninstall takes it all out");
            Is(File.ReadAllText(g1 + "\\loader.dll") == "the game's loader" && !File.Exists(g1 + "\\loader_original.dll"), "and the game's own loader is back in its place");
            Put(g1 + "\\loader.dll", "the game's loader");
            s.Install();
            File.Delete(g1 + "\\loader_original.dll");
            s.Uninstall();
            Is(File.ReadAllText(g1 + "\\loader.dll") == "ours loader", "the kept loader gone: ours stays, so the game has a working file");
            File.Delete(g1 + "\\loader.dll");
            Is(Directory.GetFiles(v1 + "\\_backups", "a.ini", SearchOption.AllDirectories).Length == 1, "the changed settings are kept aside");

            // over an older setup, out again: byte for byte as before
            string v2 = top + "\\old\\vodka", g2 = top + "\\old\\game";
            Put(v2 + "\\vodka.exe", "x");
            Put(v2 + "\\mods\\a.dll", "older a");
            Put(v2 + "\\mods\\a.ini", "x=older");
            Put(v2 + "\\mods\\mine.ini", "not ours");
            Put(v2 + "\\scripts\\.data\\p.json", "progress");
            Put(g2 + "\\truekeys.ini", "older keys");
            Put(g2 + "\\game.txt", "the game");
            Put(g2 + "\\loader.dll", "the game's loader");
            string was = Picture(v2) + Picture(g2);
            s = new Setup(m, o, v2, g2);
            int count = s.Install();
            Is(count == 7 && File.ReadAllText(g2 + "\\truekeys.ini") == "older keys" && File.ReadAllText(v2 + "\\mods\\a.ini") == "x=older", "over an older setup: settings and keys that are there stay");
            Is(File.ReadAllText(v2 + "\\scripts\\.data\\p.json") == "progress", "progress stays");
            s.Uninstall();
            Is(Picture(v2) + Picture(g2) == was, "after uninstall everything is as before");

            // a file in use: the others still go back, and the next time finishes it
            s.Install();
            using (FileStream held = new FileStream(v2 + "\\mods\\ours.dll", FileMode.Open, FileAccess.Read, FileShare.None))
            {
                string told = Throws(delegate { s.Uninstall(); });
                Is(told != null && told.IndexOf("ours.dll") >= 0 && File.ReadAllText(v2 + "\\mods\\a.dll") == "older a", "a locked file: named, all others are back");
            }
            s.Uninstall();
            Is(Picture(v2) + Picture(g2) == was, "run again: all as before");

            // an error at every single step
            int broke = 0;
            bool same = true;
            for (int at = 1; at < 200; at++)
            {
                int n = 0;
                bool hit = false;
                Setup t = new Setup(m, o, v2, g2);
                t.Step = delegate(string where) { if (where != "undo" && !hit && ++n == at) { hit = true; throw new IOException("made up"); } };
                string e = Throws(delegate { t.Install(); });
                t.Step = delegate(string where) { };
                if (!hit) { t.Uninstall(); break; }
                broke++;
                if (e == null || Picture(v2) + Picture(g2) != was) same = false;
            }
            Is(broke > 10 && same, "an error at any of " + broke + " steps: everything as before");

            // a power cut: the undo does not run either, the next start repairs it
            same = true;
            for (int at = 1; at < 200; at++)
            {
                int n = 0;
                bool dead = false;
                Setup t = new Setup(m, o, v2, g2);
                t.Step = delegate(string where) { if (dead || ++n == at) { dead = true; throw new IOException("power cut"); } };
                Throws(delegate { t.Install(); });
                t = new Setup(m, o, v2, g2);
                if (!dead) { t.Uninstall(); break; }
                if (t.Install() != count) same = false;
                t.Uninstall();
                if (Picture(v2) + Picture(g2) != was) same = false;
            }
            Is(same && Picture(v2) + Picture(g2) == was, "a power cut at any step: the next install puts it right");

            string part = o + "\\" + m.Parts[0].Name;
            byte[] bytes = File.ReadAllBytes(part);
            bytes[bytes.Length / 2] ^= 1;
            File.WriteAllBytes(part, bytes);
            Is(Throws(delegate { new Setup(m, o, v2, g2).Install(); }) != null && Picture(v2) + Picture(g2) == was, "a damaged part: refused, nothing touched");
            bytes[bytes.Length / 2] ^= 1;
            File.WriteAllBytes(part, bytes);

            // a link on the way out of the folder
            string v3 = top + "\\link\\vodka", away = top + "\\link\\away";
            Put(v3 + "\\vodka.exe", "x");
            Directory.CreateDirectory(away);
            System.Diagnostics.ProcessStartInfo pi = new System.Diagnostics.ProcessStartInfo("cmd.exe", "/c mklink /J \"" + v3 + "\\mods\" \"" + away + "\"");
            pi.UseShellExecute = false;
            pi.CreateNoWindow = true;
            using (System.Diagnostics.Process p = System.Diagnostics.Process.Start(pi)) p.WaitForExit();
            Is(Directory.Exists(v3 + "\\mods") && Throws(delegate { new Setup(m, o, v3, g1).Install(); }) != null && Directory.GetFileSystemEntries(away).Length == 0, "nothing goes through a link to another place");
            Directory.Delete(v3 + "\\mods");

            // the loader must not go while Leonida Outfitters needs it
            Put(v1 + "\\_backups\\Complete-Edition\\000099-x\\journal.txt", "NEW\tvodka\tmods/ViceHook.dll\t0\nDONE\t\t\t\n");
            Put(v1 + "\\mods\\WardrobeStudio.asi", "x");
            Is(new Setup(m, o, v1, g1).UninstallProblems().Count == 1, "will not take the loader away under Leonida Outfitters");
        }

        // An older HustleCity in the folder, put there by hand: its files that this version no longer has go to our backup folder, and come back with Uninstall.
        static void Cleaning(Manifest m)
        {
            string o = top + "\\out", v = top + "\\clean\\vodka", g = top + "\\clean\\game";
            List<object> gone = new List<object>(new object[] { "scripts/drug_trap.luau", "scripts/lib/hc_m_knife.luau", "scripts/hc_ui/trap_bg.png", "scripts/hc_config.luau", "scripts/hc_never_there.luau" });
            foreach (string bad in new string[] { "scripts/quick_draw.luau", "mods/a.dll", "scripts/drug_trap.asi", "scripts/../mods/hc_x.luau", "scripts/other/hc_x.luau", "scripts/.data/hc_x.luau", "mods/a.ini" })
                Is(Throws(delegate { Manifest.Read("{" + Head + ",\"files\":[],\"parts\":[],\"gone\":[\"" + bad + "\"]}"); }) != null, "the list of old files refuses a name that is not ours: " + bad);
            Is(Throws(delegate { Manifest.Read("{" + Head + ",\"parts\":[],\"gone\":[\"scripts/hc_a.luau\"],\"files\":[{\"root\":\"vodka\",\"path\":\"scripts/hc_a.luau\",\"mod\":\"H\",\"sha256\":\"0\",\"size\":1,\"part\":\"p\"}]}"); }) != null, "and a file that the pack itself puts in");
            Manifest back = Manifest.Read(Manifest.Write(Manifest.Read("{" + Head + ",\"updates\":\"4711\",\"files\":[],\"parts\":[],\"gone\":[\"scripts/hc_a.luau\"]}")));
            Is(back.Gone.Count == 1 && back.Gone[0] == "scripts/hc_a.luau" && back.Updates == "4711", "the list and the update address go through the manifest");
            foreach (string bad in new string[] { "https://evil.example/x", "o/r", "4711/../1", "47 11" })
                Is(Throws(delegate { Manifest.Read("{" + Head + ",\"updates\":\"" + bad + "\",\"files\":[],\"parts\":[]}"); }) != null, "an update address that is not a repo's number is refused: " + bad);

            Put(v + "\\vodka.exe", "x");
            Put(g + "\\loader.dll", "the game's loader");
            Setup s = new Setup(m, o, v, g);
            Is(s.Found() == "", "an empty VODKA folder: no HustleCity found");
            Put(v + "\\scripts\\drug_trap.luau", "old trap");
            Put(v + "\\scripts\\lib\\hc_m_knife.luau", "old knife");
            Put(v + "\\scripts\\hc_ui\\trap_bg.png", "old picture");
            Put(v + "\\scripts\\hc_config.luau", "local M = { build = \"0.2.0.1\" }");
            Put(v + "\\scripts\\drug_trap_plus.luau", "another author's, like ours by name");
            Put(v + "\\scripts\\quick_draw.luau", "whose?");
            Put(v + "\\scripts\\lib\\other.luau", "another mod");
            Put(v + "\\mods\\mine.ini", "not ours");
            Put(v + "\\scripts\\.data\\hc_save.json", "progress");
            string was = Picture(v) + Picture(g);
            m.AddGone(gone);
            string found = s.Found();
            Is(found.IndexOf("0.2.0.1") > 0 && found.IndexOf("did not put it there") > 0 && found.IndexOf("4 of its files") > 0, "an older HustleCity put in by hand is found and named");
            List<string> log = new List<string>();
            s.Log = delegate(string line) { log.Add(line); };
            int count = s.Install();
            Is(count == 9 + 4 && !File.Exists(v + "\\scripts\\drug_trap.luau") && !File.Exists(v + "\\scripts\\lib\\hc_m_knife.luau") && !File.Exists(v + "\\scripts\\hc_ui\\trap_bg.png") && !File.Exists(v + "\\scripts\\hc_config.luau"), "old and new mixed: the four old files are out of the way");
            Is(string.Join("\n", log.ToArray()).IndexOf("4 files of an older HustleCity moved out of the way") >= 0, "and the log says so");
            Is(Directory.GetFiles(v + "\\_backups", "drug_trap.luau", SearchOption.AllDirectories).Length == 1 && File.ReadAllText(Directory.GetFiles(v + "\\_backups", "hc_config.luau", SearchOption.AllDirectories)[0]).IndexOf("0.2.0.1") > 0, "they are in the backup folder, not deleted");
            Is(File.ReadAllText(v + "\\scripts\\drug_trap_plus.luau") == "another author's, like ours by name" && File.ReadAllText(v + "\\scripts\\quick_draw.luau") == "whose?" && File.ReadAllText(v + "\\scripts\\lib\\other.luau") == "another mod" && File.ReadAllText(v + "\\mods\\mine.ini") == "not ours", "other mods' files are not touched");
            Is(File.ReadAllText(v + "\\scripts\\.data\\hc_save.json") == "progress", "progress stays");
            Is(s.Install() == 0 && s.Found().IndexOf("of its files") < 0, "a second time there is nothing to clean");
            Put(v + "\\scripts\\drug_trap.luau", "old trap again");
            Is(s.Install() == 1 && !File.Exists(v + "\\scripts\\drug_trap.luau"), "an old file that comes back later is cleaned by a repair");
            Put(v + "\\scripts\\drug_trap.luau", "old trap");
            s.Uninstall();
            Is(Picture(v) + Picture(g) == was, "uninstall puts the old HustleCity back byte for byte");

            int broke = 0;
            bool same = true;
            for (int at = 1; at < 200; at++)
            {
                int n = 0;
                bool hit = false;
                Setup t = new Setup(m, o, v, g);
                t.Step = delegate(string where) { if (where != "undo" && !hit && ++n == at) { hit = true; throw new IOException("made up"); } };
                string e = Throws(delegate { t.Install(); });
                t.Step = delegate(string where) { };
                if (!hit) { t.Uninstall(); break; }
                broke++;
                if (e == null || Picture(v) + Picture(g) != was) same = false;
            }
            Is(broke > 12 && same && Picture(v) + Picture(g) == was, "an error at any of " + broke + " steps of the cleanup: everything as before");
            m.Gone.Clear();
        }

        class FakeNet : INet
        {
            public Dictionary<string, string> Texts = new Dictionary<string, string>();
            public Dictionary<string, string> Downloads = new Dictionary<string, string>();
            public List<string> Asked = new List<string>();
            public bool Offline;
            public string Text(string url)
            {
                Asked.Add(url);
                if (Offline || !Texts.ContainsKey(url)) throw new IOException("GitHub could not be reached (made up).");
                return Texts[url];
            }
            public void File(string url, string file, Action<long> got)
            {
                Asked.Add(url);
                if (Offline || !Downloads.ContainsKey(url)) throw new IOException("GitHub could not be reached (made up).");
                System.IO.File.WriteAllText(file, Downloads[url]);
                if (got != null) got(Downloads[url].Length);
            }
        }

        static string Rel(string tag, bool draft, bool pre, params string[] assets)
        {
            List<string> a = new List<string>();
            foreach (string name in assets) a.Add("{\"name\":\"" + name + "\",\"id\":" + (7000 + a.Count) + ",\"url\":\"https://evil.example/a\",\"browser_download_url\":\"https://evil.example/" + name + "\"}");
            return "{\"tag_name\":\"" + tag + "\",\"html_url\":\"" + (tag.IndexOf("0.2.9") > 0 ? "https://evil.example/page" : "https://github.com/o/r/releases/tag/" + tag) + "\",\"draft\":" + (draft ? "true" : "false") + ",\"prerelease\":" + (pre ? "true" : "false") + ",\"assets\":[" + string.Join(",", a.ToArray()) + "]}";
        }

        static void Updating()
        {
            Is(Updater.Compare("0.2.10", "0.2.9") > 0 && Updater.Compare("0.2.1.1", "0.2.1") > 0 && Updater.Compare("0.2.3", "0.2.3.0") == 0 && Updater.Compare("0.2.2", "0.2.3") < 0, "versions are compared as numbers");
            Is(Throws(delegate { Updater.Compare("0.2.x", "0.2.3"); }) != null, "what is not a number is not a version");
            Is(Updater.Kind("0.2.3-no-snow") == "no-snow" && Updater.Kind("0.2.3-snow") == "snow" && Updater.Kind("0.2.3") == "" && Updater.Number("0.2.3-no-snow") == "0.2.3", "the kind comes from the version");
            Is(Updater.Allowed("https://github.com/o/r/releases/download/v1/x.exe") && Updater.Allowed("https://api.github.com/repositories/4711/releases") && Updater.Allowed("https://release-assets.githubusercontent.com/x"), "GitHub's own hosts are opened");
            foreach (string bad in new string[] { "http://github.com/o/r", "https://github.com.evil.example/x", "https://evil.example/github.com", "https://user@github.com/x", "https://github.com:8443/x", "https://githubusercontent.com.evil.example/x", "file:///c:/x", "https://notgithub.com/x" })
                Is(!Updater.Allowed(bad), "not opened: " + bad);

            string api = "https://api.github.com/repositories/4711/releases?per_page=30", exe = "HustleCity-Complete-Edition-no-snow.exe", part = "HustleCity-Complete-Edition-no-snow.part1.zip";
            string head = "\"edition\":\"T\",\"gameBuild\":\"1\",\"gameExe\":\"g.exe\",\"gameExeTimestamp\":1,\"closed\":[],\"updates\":\"4711\",\"files\":[],\"parts\":[]";
            Manifest mine = Manifest.Read("{" + head + "}");
            mine.Version = "0.2.3-no-snow";
            FakeNet net = new FakeNet();
            net.Texts[api] = "[" + Rel("v0.2.2-no-snow", false, false) + "," + Rel("v0.2.4-no-snow", false, false, exe, part, "SHA256SUMS.txt", "../evil.exe") + "," + Rel("v0.2.9-snow", false, false) + "," + Rel("v0.3.0-no-snow", true, false) + "," + Rel("v0.2.10-no-snow", false, true) + "," + Rel("try/v9.9.9-no-snow", false, false) + "," + Rel("v9.9.9-no-snow-evil", false, false) + "]";
            Release r = Updater.Newer(mine, net);
            Is(r != null && r.Version == "0.2.4" && r.Tag == "v0.2.4-no-snow", "a newer release of the same kind is found; drafts, pre-releases, the other kind and odd tags are not");
            Is(r != null && r.Assets.Count == 3 && r.Assets[exe] == "https://api.github.com/repositories/4711/releases/assets/7000" && r.Page == "https://github.com/o/r/releases/tag/v0.2.4-no-snow", "the download address is built from the numbers of repo and file, not taken from the answer");
            Is(net.Asked.Count == 1 && net.Asked[0] == api, "one question, to GitHub's list of releases, and nothing about the player in it");
            mine.Version = "0.2.4-no-snow";
            Is(Updater.Newer(mine, net) == null, "the same version: nothing to do");
            mine.Version = "0.2.5-no-snow";
            Is(Updater.Newer(mine, net) == null, "GitHub has an older one: nothing to do");
            mine.Version = "0.2.3-snow";
            Release snow = Updater.Newer(mine, net);
            Is(snow != null && snow.Tag == "v0.2.9-snow" && snow.Page == "", "the snow version is offered the snow release; a page that is not on github.com is not shown");
            mine.Version = "0.2.3-no-snow";
            net.Offline = true;
            string told = Throws(delegate { Updater.Newer(mine, net); });
            Is(told != null && told.IndexOf("could not be reached") >= 0, "offline: a plain sentence, nothing else happens");
            net.Offline = false;
            int before = net.Asked.Count;
            Manifest none = Manifest.Read("{" + Head + ",\"files\":[],\"parts\":[]}");
            none.Version = "0.2.3-no-snow";
            mine.Version = "0.2.3";
            Is(Updater.Newer(none, net) == null && Updater.Newer(mine, net) == null && net.Asked.Count == before, "no update address, or no kind: the net is not asked at all");

            string site = "https://api.github.com/repositories/4711/releases/assets/", into = top + "\\update\\new", sums = site + "7002";
            net.Downloads[site + "7000"] = "the new installer";
            net.Downloads[site + "7001"] = "the new part";
            net.Texts[sums] = Files.ShaText("something else") + "  " + exe + "\n" + Files.ShaText("the new part") + "  " + part + "\n";
            told = Throws(delegate { Updater.Download(r, "no-snow", into, net, null); });
            Is(told != null && told.IndexOf("SHA256SUMS.txt") > 0 && !Directory.Exists(into), "a download with a wrong checksum is refused, and nothing of it is left");
            net.Texts[sums] = Files.ShaText("the new part") + "  " + part + "\n";
            Is(Throws(delegate { Updater.Download(r, "no-snow", into, net, null); }) != null && !Directory.Exists(into), "an installer without a checksum is refused before anything is downloaded");
            net.Texts[sums] = Files.ShaText("the new installer") + "  " + exe + "\r\n" + Files.ShaText("the new part") + " *" + part + "\r\n";
            string got = Updater.Download(r, "no-snow", into, net, null);
            Is(got == into + "\\" + exe && File.ReadAllText(got) == "the new installer" && Directory.GetFiles(into).Length == 1, "the right checksum: the new installer is there, and nothing else; it gets the parts it needs itself");
            Is(Throws(delegate { Updater.Download(r, "no-snow", into, net, null); }) != null && File.Exists(got), "a folder that is there already is not written over");
            r.Assets.Remove("SHA256SUMS.txt");
            Is(Throws(delegate { Updater.Download(r, "no-snow", top + "\\update\\other", net, null); }) != null && !Directory.Exists(top + "\\update\\other"), "a release without checksums: nothing is downloaded");

            // the exe alone: it gets its own part files, by the sums that are built into it
            string beside = top + "\\update\\alone", p1 = beside + "\\" + part;
            Directory.CreateDirectory(beside);
            mine.Version = "0.2.4-no-snow";
            List<PartInfo> want = new List<PartInfo>();
            want.Add(new PartInfo { Name = part, Size = "the new part".Length, Sha = Files.ShaText("the new part") });
            net.Downloads[site + "7001"] = "the bad part";
            told = Throws(delegate { Updater.GetParts(mine, want, beside, net, null); });
            Is(told != null && told.IndexOf(part) >= 0 && Directory.GetFiles(beside).Length == 0, "a part that is not the one this installer was built with is refused, and nothing of it is left");
            net.Downloads[site + "7001"] = "the new part";
            Put(p1, "half of i"); Put(p1 + Files.Half, "cut off");
            int percent = 0;
            Updater.GetParts(mine, want, beside, net, delegate(int n, string t) { percent = n; });
            Is(File.ReadAllText(p1) == "the new part" && Directory.GetFiles(beside).Length == 1 && percent > 50, "the right one takes the place of one that was not complete, and the bar moves");
            mine.Version = "0.2.1-no-snow";
            Is(Throws(delegate { Updater.GetParts(mine, want, beside, net, null); }) != null, "a version that is not on GitHub any more: said");
        }

        static void Changing()
        {
            string v = top + "\\change\\vodka", g = top + "\\change\\game";
            string theirs = "one line of theirs\r\nanother line of theirs\r\n", want = "one line of theirs\nOURS\nanother line of theirs\n";
            Put(v + "\\vodka.exe", "x");
            Directory.CreateDirectory(g);
            Put(v + "\\scripts\\p.luau", theirs);
            Put(v + "\\mods\\s.ini", "[S]\r\na = 1 \r\n");
            string clean = theirs.Replace("\r\n", "\n");
            string json = "{" + Head + ",\"files\":[],\"parts\":[],\"links\":[],\"changes\":["
                + "{\"mod\":\"P\",\"path\":\"scripts/p.luau\",\"what\":\"w\",\"patch\":{\"from\":\"" + Files.ShaText(clean) + "\",\"to\":\"" + Files.ShaText(want) + "\",\"put\":[[0,19],\"OURS\\n\",[19,23]]}},"
                + "{\"mod\":\"S\",\"path\":\"mods/s.ini\",\"what\":\"w\",\"set\":{\"[S] a\":\"7\"}},"
                + "{\"mod\":\"Gone\",\"path\":\"mods/gone.ini\",\"what\":\"w\",\"set\":{\"a\":\"7\"}}]}";
            Setup s = new Setup(Manifest.Read(json), top, v, g);
            Is(s.AddChanges() == 2 && File.ReadAllText(v + "\\scripts\\p.luau") == want && File.ReadAllText(v + "\\mods\\s.ini") == "[S]\r\na = 7\r\n", "our changes go onto the author's files");
            Is(s.AddChanges() == 0, "a second time there is nothing to change");
            s.Uninstall();
            Is(File.ReadAllText(v + "\\scripts\\p.luau") == theirs && File.ReadAllText(v + "\\mods\\s.ini") == "[S]\r\na = 1 \r\n", "and come out again");
            Put(v + "\\scripts\\p.luau", theirs + "newer");
            Is(s.AddChanges() == 1 && File.ReadAllText(v + "\\scripts\\p.luau") == theirs + "newer", "another version is left alone");
        }

        // VODKA itself: the original and VODKA Continued, whose programs have other names.
        static void Launching()
        {
            string old = top + "\\launch\\old", now = top + "\\launch\\now", both = top + "\\launch\\both", none = top + "\\launch\\none";
            Put(old + "\\vodka.exe", "x"); Put(old + "\\vodka-launcher.exe", "x");
            Put(now + "\\vodka-continued.exe", "x"); Put(now + "\\vodka-continued-launcher.exe", "x");
            Put(both + "\\vodka.exe", "x"); Put(both + "\\vodka-continued.exe", "x");
            Directory.CreateDirectory(none);
            Is(Vodka.IsIn(old) && Vodka.IsIn(now) && !Vodka.IsIn(none) && !Vodka.IsIn("") && !Vodka.IsIn(top + "\\launch\\nowhere"), "knows a VODKA folder: the original and Continued");
            Is(Vodka.Start(now) == now + "\\vodka-continued-launcher.exe" && Vodka.Start(old) == old + "\\vodka-launcher.exe", "the game is started through the launcher, which has the player's settings");
            Is(Vodka.Start(both) == both + "\\vodka-continued.exe" && Vodka.Start(none) == null, "without a launcher the program itself, Continued first; nothing there: nothing");
            Is(Vodka.Find(new string[] { none, old, now }) == now && Vodka.Find(new string[] { none, old }) == old && Vodka.Find(new string[] { none }) == "", "of two folders it offers Continued");
        }

        // More scripts than vise.ini allows and VISE loads none: said before anything goes in. The numbers are those of VISE's own source.
        static void Counting()
        {
            Is(Vise.MaxScripts("") == 64 && Vise.MaxScripts("[vise]\nx = 1") == 64, "no max_scripts in vise.ini: VISE's own 64");
            Is(Vise.MaxScripts("[ LUAU ]\r\nMax_Scripts = 32 ; note\r\n") == 32 && Vise.MaxScripts("max_scripts=5") == 5 && Vise.MaxScripts("[vise]\nmax_scripts=6") == 6, "read as VISE reads it: no matter the case, with a note, above all sections, under [vise]");
            Is(Vise.MaxScripts("[scripts]\nmax_scripts = 9") == 64 && Vise.MaxScripts("[luau]\n; max_scripts = 9\nmax_scripts = many") == 64, "another section, a note or a word instead of a number does not count");
            Is(Vise.MaxScripts("[luau]\nmax_scripts = 0") == 1 && Vise.MaxScripts("[luau]\nmax_scripts = 999") == 256 && Vise.MaxScripts("[luau]\nmax_scripts = 99999999999999999999999") == 256, "never below 1, never above 256");

            string v = top + "\\count\\vodka", g = top + "\\count\\game", ini = v + "\\vise.ini";
            Put(v + "\\vodka.exe", "x");
            Directory.CreateDirectory(g);
            Put(v + "\\scripts\\one.luau", "x"); Put(v + "\\scripts\\Two.luau", "x");
            Put(v + "\\scripts\\lib\\part.luau", "x"); Put(v + "\\scripts\\off.luau.disabled", "x"); Put(v + "\\scripts\\sound.wav", "x");
            Put(v + "\\scripts\\huge.luau", new string('x', 256 * 1024 + 1));
            Put(ini, "[luau]\r\nmax_scripts = 3\r\n");
            Manifest m = Manifest.Read("{" + Head + ",\"files\":[],\"parts\":[],\"links\":[],\"changes\":[]}");
            foreach (string p in new string[] { "scripts/two.luau", "scripts/three.luau", "scripts/four.luau", "scripts/lib/more.luau", "mods/no.luau" })
                m.Files.Add(new FileItem { Root = "vodka", Path = p, Mod = "P", Sha = "", Size = 1, Part = "" });
            Setup s = new Setup(m, top, v, g);
            Plan p1 = s.MakePlan();
            Is(p1.Scripts == 4 && p1.MaxScripts == 3 && p1.NewMaxScripts == 128 && p1.Problems.Count == 0, "too many scripts for vise.ini: its number goes up; one there already counts once, parts, disabled and too large ones do not");
            Put(ini, "[luau]\r\nmax_scripts = 4\r\n");
            Is(s.MakePlan().NewMaxScripts == 0, "exactly as many as allowed: vise.ini stays as it is");
            Put(ini, "[luau]\r\nmax_scripts = 3\r\nmax_source_bytes = 1048576\r\n");
            Is(s.MakePlan().Scripts == 5, "a larger size allowed in vise.ini: the large one counts too");
            File.Delete(ini);
            Is(s.MakePlan().NewMaxScripts == 0, "without a vise.ini VISE takes 64");
            Put(v + "\\scripts\\vise.ini", "[luau]\r\nmax_scripts = 3\r\n");
            Is(s.MakePlan().NewMaxScripts == 128, "a vise.ini in the scripts folder counts when there is none above it");
            string said;
            for (int i = 0; i < 260; i++) Put(v + "\\scripts\\n" + i + ".luau", "x");
            said = string.Join("\n", Stops(s).ToArray());
            Is(said.IndexOf(" 264 ") >= 0 && said.IndexOf("at least 8") >= 0, "more than VISE can ever load: says how many have to go");
            m.Local = true;
            Is(Stops(new Setup(m, top, v, g)).Count == 0, "a backup is put back whole, with its own vise.ini");
        }

        // A pack with scripts, a loader, a mod that needs it and a large one, packed by the real code.
        static Manifest Choice(string o)
        {
            string from = top + "\\choice-from\\";
            Builder b = new Builder();
            b.Big = 50000;
            string[][] files = { new string[] { "HustleCity", "scripts/hc_a.luau" }, new string[] { "HustleCity", "scripts/hc_b.luau" }, new string[] { "Large", "mods/large.bin" }, new string[] { "ViceHook", "mods/ViceHook.dll" }, new string[] { "Trunks", "mods/trunks.asi" }, new string[] { "Trunks", "mods/trunks.ini" } };
            foreach (string[] f in files)
            {
                Put(from + f[1], f[0] == "Large" ? new string('L', 60000) : "new " + f[1]);
                FileItem i = new FileItem { Root = "vodka", Path = f[1], Mod = f[0], Size = new FileInfo(from + f[1]).Length, Keep = f[1].EndsWith(".ini") };
                b.M.Files.Add(i);
                b.Source[i.Entry] = from + f[1];
            }
            b.M.ReadHead(Manifest.Json("{" + Head + "}"));
            b.M.Mods.Add(new ModInfo { Id = "hustlecity", Name = "HustleCity", What = "w", Version = "1" });
            b.M.Mods.Add(new ModInfo { Id = "large", Name = "Large", What = "w", Version = "1" });
            b.M.Mods.Add(new ModInfo { Id = "vicehook", Name = "ViceHook", What = "w", Version = "1" });
            b.M.Mods.Add(new ModInfo { Id = "trunks", Name = "Trunks", What = "w", Version = "1", Needs = new List<string>(new string[] { "ViceHook" }) });
            Directory.CreateDirectory(o);
            b.Pack(o, "c", "1", Nothing);
            b.Verify(o);
            return Manifest.Read(Manifest.Write(b.M));
        }

        static List<string> Stops(Setup s)
        {
            List<string> l = s.Problems();
            if (l.Count > 0) return l;
            Plan p = s.MakePlan();
            l.AddRange(p.Problems);
            l.AddRange(p.PartProblems());
            return l;
        }

        static HashSet<string> Only(params string[] names) { return new HashSet<string>(names); }
        static ModState Of(Setup s, string name) { return s.States().Find(delegate(ModState x) { return x.Mod.Name == name; }); }

        // Pick what you want: only ticked mods go in, unticked ones that we put in come out, others' are left alone.
        static void Picking(Manifest m)
        {
            string o = top + "\\choice-out", v = top + "\\choice\\vodka", g = top + "\\choice\\game", ini = v + "\\vise.ini";
            Manifest c = Choice(o);
            Is(c.Parts.Count == 2 && c.Files.Find(delegate(FileItem f) { return f.Mod == "Large"; }).Part == "c.part2.zip" && c.Files.FindAll(delegate(FileItem f) { return f.Part == "c.part1.zip"; }).Count == 5, "a large mod has a part file of its own");
            Is(c.Mods.Count == 4 && c.Mod("Trunks").Needs.Count == 1 && c.WithNeeds(Only("Trunks")).SetEquals(Only("Trunks", "ViceHook")), "the mods and what they need go through the manifest");
            Is(Throws(delegate { Manifest.Read("{" + Head + ",\"parts\":[],\"files\":[],\"mods\":[{\"id\":\"a\",\"name\":\"A\",\"needs\":[\"B\"]}]}"); }) != null, "a list that needs a mod it does not have is refused");

            Put(v + "\\vodka.exe", "x");
            Directory.CreateDirectory(g);
            Put(ini, "; mine\r\n[luau]\r\nmax_scripts = 3 ; few\r\nother = 1\r\n");
            Put(v + "\\scripts\\x1.luau", "x"); Put(v + "\\scripts\\x2.luau", "x");
            string was = Picture(v);
            Setup s = new Setup(c, o, v, g);
            Is(Setup.Usual(c, s.States()).Count == 4, "a folder with nothing of the pack: everything is ticked");
            s.Pick = Only("Trunks");
            Is(Stops(s).Count == 1 && Stops(s)[0].IndexOf("ViceHook") > 0 && Throws(delegate { s.Install(); }) != null && Picture(v) == was, "a mod without the one it needs: said, and nothing goes in");
            s.Pick = Only("HustleCity");
            File.Move(o + "\\c.part2.zip", o + "\\away.zip");
            Is(s.MakePlan().Missing.Count == 0, "the part file of a mod that is not ticked is not needed");
            Is(s.Install() == 3 && File.Exists(v + "\\scripts\\hc_a.luau") && !File.Exists(v + "\\mods\\ViceHook.dll"), "HustleCity alone goes in");
            Is(File.ReadAllText(ini) == "; mine\r\n[luau]\r\nmax_scripts = 128 ; few\r\nother = 1\r\n", "4 scripts where vise.ini takes 3: its number goes up, the rest of it stays");
            Is(s.Install() == 0 && s.Check().Good == 2 && new Setup(c, o, v, g).Check().Missing.Count == 0, "a second time nothing to do, and Verify looks for no mod that was not ticked");
            Is(Of(s, "HustleCity").Same && Of(s, "HustleCity").ByUs && !Of(s, "Large").There, "the list says what is in");
            Is(Setup.Usual(c, s.States()).SetEquals(Only("HustleCity")), "and the ticks begin with what is there");

            s.Pick = Only("HustleCity", "Large");
            Is(Stops(s).Count == 1 && s.MakePlan().Missing[0].Name == "c.part2.zip", "a part file that is needed and not there: named");
            File.Move(o + "\\away.zip", o + "\\c.part2.zip");
            s.Pick = Only("HustleCity", "Large", "Trunks", "ViceHook");
            Is(s.Install() == 4, "three more are ticked: only they go in");
            File.WriteAllText(v + "\\mods\\trunks.ini", "my setting");
            File.WriteAllText(v + "\\scripts\\hc_a.luau", "older");
            Is(Of(s, "HustleCity").Other == 1 && !Of(s, "HustleCity").Same && Of(s, "Trunks").Same, "another version of a file is seen; changed settings are nobody's fault");
            string full;
            s.Pick = Only("HustleCity");
            Plan plan = s.MakePlan();
            Is(string.Join(",", plan.Update.ToArray()) == "HustleCity" && plan.New.Count == 0 && string.Join(",", plan.Away.ToArray()) == "ViceHook,Trunks,Large", "the question can say what is updated and what is taken out");
            Is(s.Install() == 1 + 3 && File.ReadAllText(v + "\\scripts\\hc_a.luau") == "new scripts/hc_a.luau" && !File.Exists(v + "\\mods\\large.bin") && !File.Exists(v + "\\mods\\ViceHook.dll") && !File.Exists(v + "\\mods\\trunks.asi"), "the tick taken off: what we put in comes out, the older file is updated");
            Is(File.ReadAllText(v + "\\mods\\trunks.ini") == "my setting" && !Of(s, "Trunks").There, "the settings of a mod that is taken out stay for the next time");
            s.Uninstall();
            File.Delete(Directory.GetFiles(v + "\\_backups", "trunks.ini", SearchOption.AllDirectories)[0]);
            Is(Picture(v) == was, "uninstall after all that: as it was before the first one, vise.ini too");

            // somebody else's ViceHook: it counts as there, and it is never taken out
            Put(v + "\\mods\\ViceHook.dll", "another version");
            s.Pick = Only("Trunks");
            Is(s.Install() == 2 && File.ReadAllText(v + "\\mods\\ViceHook.dll") == "another version", "a mod from somewhere else that is not ticked stays as it is, and is good enough for what needs it");
            s.Pick = Only();
            Is(s.Install() == 1 && File.Exists(v + "\\mods\\ViceHook.dll"), "nothing ticked: ours comes out, theirs stays");
            s.Uninstall();
            Put(v + "\\mods\\trunks.asi", "the trunks of our last pack"); Put(v + "\\scripts\\hc_a.luau", "an old one, copied by hand");
            Is(Of(s, "ViceHook").Theirs && Of(s, "Trunks").Theirs && !Of(s, "HustleCity").Theirs && Setup.Usual(c, s.States()).SetEquals(Only("HustleCity")), "another version that is not from us gets no tick, it may be newer; an old HustleCity does");
            c.Mod("Trunks").Was.Add(Files.ShaText("the trunks of our last pack"));
            c = Manifest.Read(Manifest.Write(c));
            s = new Setup(c, o, v, g);
            Is(Setup.Usual(c, s.States()).SetEquals(Only("HustleCity", "Trunks")), "a file of an earlier pack of ours is known as older and is updated; the ViceHook it needs is there and stays");
            File.Delete(v + "\\mods\\trunks.asi"); File.Delete(v + "\\scripts\\hc_a.luau");
            File.Delete(v + "\\mods\\ViceHook.dll");
            s.Pick = null;
            s.Install();
            Put(v + "\\mods\\WardrobeStudio.asi", "x");
            s.Pick = Only("HustleCity");
            Is(Stops(s).Count == 1 && Stops(s)[0].IndexOf("Outfitters") > 0, "ViceHook is not taken out under Leonida Outfitters");

            // the player updates one of ours by hand: it is theirs from then on
            string v3 = top + "\\choice3\\vodka", g3 = top + "\\choice3\\game";
            Put(v3 + "\\vodka.exe", "x"); Directory.CreateDirectory(g3);
            s = new Setup(c, o, v3, g3);
            s.Install();
            Put(v3 + "\\mods\\ViceHook.dll", "newer, from its author");
            Is(Of(s, "ViceHook").Theirs && !Setup.Usual(c, s.States()).Contains("ViceHook") && Setup.Usual(c, s.States()).Contains("Trunks"), "a mod of ours that the player updated since is the player's: no tick, and what needs it keeps its own");
            s.Pick = Only("HustleCity");
            s.Install();
            Is(File.ReadAllText(v3 + "\\mods\\ViceHook.dll") == "newer, from its author" && !File.Exists(v3 + "\\mods\\trunks.asi"), "and it is not taken out with ours");
            Put(v3 + "\\mods\\trunks.asi", "trunks, from the author");
            s.Uninstall();
            Is(File.ReadAllText(v3 + "\\mods\\trunks.asi") == "trunks, from the author" && !File.Exists(v3 + "\\scripts\\hc_a.luau"), "what the player put in after a mod was taken out stays at uninstall");

            // an install that is cut off: seen, put back first, and the ticks are not made from the half of it
            string v4 = top + "\\choice4\\vodka", g4 = top + "\\choice4\\game";
            Put(v4 + "\\vodka.exe", "x"); Directory.CreateDirectory(g4);
            was = Picture(v4);
            s = new Setup(c, o, v4, g4);
            int steps = 0;
            s.Step = delegate(string where) { if (++steps > 12) throw new IOException("power cut"); };
            Throws(delegate { s.Install(); });
            s = new Setup(c, o, v4, g4);
            Is(s.CutOff() && Picture(v4) != was, "an install that was cut off is seen");
            s.Mend();
            Is(!s.CutOff() && Picture(v4) == was && Setup.Usual(c, s.States()).Count == 4, "and put back, so everything is ticked again as at the first time");

            string cpart = o + "\\c.part1.zip";
            byte[] whole = File.ReadAllBytes(cpart), hurt = (byte[])whole.Clone();
            hurt[hurt.Length / 2] ^= 1;
            File.WriteAllBytes(cpart, hurt);
            Is(s.MakePlan().Missing.Count == 1, "a damaged part file of the right size counts as missing, so it is downloaded again");
            File.WriteAllBytes(cpart, whole);

            // the game's own loader, which ours stands in for
            string v2 = top + "\\choice2\\vodka", g2 = top + "\\choice2\\game", o2 = top + "\\out";
            Put(v2 + "\\vodka.exe", "x"); Put(g2 + "\\loader.dll", "the game's loader");
            was = Picture(v2) + Picture(g2);
            s = new Setup(m, o2, v2, g2);
            Is(!Of(s, "K").There, "the game's own loader is not taken for ours");
            s.Install();
            Is(Of(s, "K").Same, "with ours in its place the mod is there");
            full = Picture(v2) + Picture(g2);
            s.Pick = Only("A");
            Is(s.Install() > 0 && File.ReadAllText(g2 + "\\loader.dll") == "the game's loader" && !File.Exists(g2 + "\\loader_original.dll") && File.Exists(g2 + "\\truekeys.ini") && File.Exists(v2 + "\\mods\\a.dll"), "its tick taken off: the game's own loader has its name back, the key settings stay");
            string[] runs = Directory.GetDirectories(v2 + "\\_backups\\Complete-Edition");
            Array.Sort(runs, StringComparer.Ordinal);
            Is(!File.ReadAllText(runs[runs.Length - 1] + "\\journal.txt").StartsWith("TOOL\tedition\t") && File.ReadAllText(runs[runs.Length - 2] + "\\journal.txt").StartsWith("TOOL\tedition\t"), "a run that gave the game its file back has a mark the older installers refuse: they do not know how to undo it");
            string less = Picture(v2) + Picture(g2);
            s.Pick = null;
            s.Install();
            Is(Picture(v2) + Picture(g2) == full, "ticked again: all as it was with it");
            s.Uninstall();
            Is(Picture(v2) + Picture(g2) == was, "and uninstall gives the game its own file back");

            // an error, and a power cut, at every step of taking a mod out
            s.Install();
            int broke = 0;
            bool same = true;
            for (int at = 1; at < 200; at++)
            {
                int n = 0;
                bool hit = false;
                Setup t = new Setup(m, o2, v2, g2);
                t.Pick = Only("A");
                t.Step = delegate(string where) { if (where != "undo" && !hit && ++n == at) { hit = true; throw new IOException("made up"); } };
                Throws(delegate { t.Install(); });
                if (!hit) break;
                broke++;
                if (Picture(v2) + Picture(g2) != full) same = false;
            }
            Is(broke >= 3 && same, "an error at any of " + broke + " steps of taking a mod out: everything as before");
            s.Uninstall();
            s.Install();
            for (int at = 1; at < 200; at++)
            {
                int n = 0;
                bool dead = false;
                Setup t = new Setup(m, o2, v2, g2);
                t.Pick = Only("A");
                t.Step = delegate(string where) { if (dead || ++n == at) { dead = true; throw new IOException("power cut"); } };
                Throws(delegate { t.Install(); });
                if (!dead) break;
                t = new Setup(m, o2, v2, g2);
                t.Pick = Only("A");
                t.Install();
                if (Picture(v2) + Picture(g2) != less) same = false;
                t.Uninstall();
                if (Picture(v2) + Picture(g2) != was) same = false;
                t.Pick = null;
                t.Install();
            }
            Is(same, "a power cut at any of them: the next install puts it right");
        }

        static void Setting()
        {
            Is(Vise.WithMaxScripts("max_scripts=5\n[vise]\nmax_scripts = 9\n[other]\nmax_scripts = 7", 128) == "max_scripts=128\n[vise]\nmax_scripts = 128\n[other]\nmax_scripts = 7", "every place VISE reads it from is changed, no other");
            foreach (string ini in new string[] { "", "[luau]\r\nx = 1\r\n", "[vise]\na = 1", "; max_scripts = 3\n[luau]\nmax_scripts = many", "[LUAU]\nx=1\n" })
                Is(Vise.MaxScripts(Vise.WithMaxScripts(ini, 128)) == 128, "and VISE reads the new number: " + ini.Replace("\r", "").Replace("\n", " | "));
        }

        // A mod everything needs, from its author: missing, not whole, another version, something in the way.
        static void Needing()
        {
            string v = top + "\\need\\vodka", g = top + "\\need\\game";
            Put(v + "\\vodka.exe", "x");
            Directory.CreateDirectory(g);
            string json = "{" + Head + ",\"files\":[],\"parts\":[],\"links\":[{\"name\":\"L\",\"url\":\"https://l.example/1.2\",\"version\":\"1.2\",\"needed\":true,\"look\":[\"vodka/core.dll\"],\"parts\":[\"vodka/plugins/one.asi\"],"
                + "\"versionIn\":\"vodka/bundle.json\",\"clash\":[{\"file\":\"vodka/plugins/keys.asi\",\"what\":\"Take keys.asi out.\"}]},{\"name\":\"O\",\"url\":\"https://o.example/\",\"look\":[\"vodka/o.dll\"]}],"
                + "\"changes\":[{\"mod\":\"L\",\"path\":\"l.ini\",\"what\":\"w\",\"add\":true,\"set\":{\"[a] blob\":\"false\",\"[new] n\":\"1\"}},{\"mod\":\"L\",\"path\":\"plugins/l.json\",\"what\":\"w\",\"set\":{\"toggle\":\"36\"}}]}";
            Setup s = new Setup(Manifest.Read(Manifest.Write(Manifest.Read(json))), top, v, g);
            Is(s.Problems().Count == 1 && s.Problems()[0].IndexOf("L 1.2") >= 0 && s.Needs().Count == 1 && !s.Playable(), "a needed mod is missing: named with its version, nothing is put in");
            Put(v + "\\core.dll", "x"); Put(v + "\\bundle.json", "{\"version\":\"1.2\"}");
            Is(s.Problems().Count == 0 && s.Needs().Count == 1 && s.Needs()[0].IndexOf("plugins\\one.asi") >= 0 && !s.Playable(), "a file of it is gone: named, and the game is not offered");
            Put(v + "\\plugins\\one.asi", "x");
            Is(s.Needs().Count == 0 && s.Playable(), "the right version, whole: nothing to say");
            Put(v + "\\bundle.json", "{\"version\":\"1.3\"}");
            Is(s.Needs().Count == 1 && s.Needs()[0].IndexOf("1.3") >= 0 && s.Playable(), "another version: said, and no obstacle");
            Put(v + "\\bundle.json", "not json");
            Is(s.Needs().Count == 1 && s.Playable(), "a version that cannot be read: said");
            Put(v + "\\bundle.json", "{\"version\":\"1.2\"}");
            Put(v + "\\plugins\\keys.asi", "x");
            Is(s.Needs().Count == 1 && s.Needs()[0] == "Take keys.asi out.", "a file in the way: said what to do");
            Put(v + "\\l.ini", "[a]\r\nx = 1\r\n"); Put(v + "\\plugins\\l.json", "{\"ui\": {\"toggle\": 45, \"b\": 1}}");
            Is(s.AddChanges() == 2 && File.ReadAllText(v + "\\l.ini") == "[a]\r\nblob = false\r\nx = 1\r\n[new]\r\nn = 1\r\n" && File.ReadAllText(v + "\\plugins\\l.json") == "{\"ui\": {\"toggle\": 36, \"b\": 1}}", "values its settings do not have yet are written in, a json value is changed in place");
            Is(s.AddChanges() == 0, "and a second time there is nothing to change");
            s.Uninstall();
            Is(File.ReadAllText(v + "\\l.ini") == "[a]\r\nx = 1\r\n" && File.ReadAllText(v + "\\plugins\\l.json") == "{\"ui\": {\"toggle\": 45, \"b\": 1}}", "and they come out again");
        }

        static void Local()
        {
            string v = top + "\\local\\vodka", g = top + "\\local\\game", sv = top + "\\local\\saves", o = top + "\\local-out";
            Directory.CreateDirectory(o);
            Put(v + "\\vodka.exe", "x"); Put(v + "\\set.ini", "his"); Put(v + "\\scripts\\.data\\p.json", "day 1"); Put(v + "\\plugins\\auth.json", "login");
            Put(g + "\\keys.ini", "k"); Put(g + "\\game.bin", "the game"); Put(sv + "\\s.sav", "save 1");
            string rules = "{" + Head + ",\"roots\":[{\"root\":\"vodka\",\"skipFolders\":[\"_backups/\"],\"never\":[{\"why\":\"login\",\"files\":[\"auth.json\"]}],\"progress\":[\"**/.data/**\"]},"
                + "{\"root\":\"game\",\"only\":[\"/keys*\"]},{\"root\":\"saves\",\"progress\":[\"**\"]}]}";
            Dictionary<string, string> roots = new Dictionary<string, string>();
            roots["vodka"] = v; roots["game"] = g; roots["saves"] = sv;
            Builder b = new Builder();
            b.PlanLocal(rules, roots);
            Is(b.M.Files.Count == 5 && b.LeftOut.Count == 1, "backup: progress and saves are in, the login and the game are not");
            b.Pack(o, "b", "1", Nothing);
            b.Verify(o);
            Manifest m = Manifest.Read(Manifest.Write(b.M));
            Put(v + "\\set.ini", "broken"); Put(v + "\\scripts\\.data\\p.json", "day 2"); Put(sv + "\\s.sav", "save 2");
            Dictionary<string, string> more = new Dictionary<string, string>();
            more["saves"] = sv;
            Setup s = new Setup(m, o, v, g, more);
            Is(s.Install() == 1 && File.ReadAllText(v + "\\set.ini") == "his" && File.ReadAllText(v + "\\scripts\\.data\\p.json") == "day 2", "put back: settings yes, progress only when asked");
            File.SetLastWriteTimeUtc(sv + "\\s.sav", DateTime.UtcNow.AddHours(1));
            File.SetLastWriteTimeUtc(v + "\\scripts\\.data\\p.json", DateTime.UtcNow.AddHours(-9));
            s.WithProgress = true;
            Is(s.NewerProgress().Count == 1 && s.NewerProgress()[0].IndexOf("s.sav") >= 0, "names the save that is newer than the backup");
            Is(s.Install() == 1 && File.ReadAllText(sv + "\\s.sav") == "save 2" && File.ReadAllText(v + "\\scripts\\.data\\p.json") == "day 1", "the older progress goes back, the newer save stays");
            s.OverNewer = true;
            Is(s.Install() == 1 && File.ReadAllText(sv + "\\s.sav") == "save 1", "after a plain yes the older save goes over the newer one");
            s.OverNewer = false;
            Is(s.PlayedSince().Count == 0, "nothing played since");

            // the public installer on the same folder keeps its hands off
            Setup pub = new Setup(Manifest.Read("{" + Head + ",\"files\":[],\"parts\":[],\"changes\":[{\"mod\":\"S\",\"path\":\"mods/s.ini\",\"what\":\"w\",\"set\":{\"a\":\"7\"}}]}"), o, v, g, more);
            Is(Throws(delegate { pub.Uninstall(); }) != null && File.ReadAllText(sv + "\\s.sav") == "save 1", "the public uninstall does not undo a backup");
            Put(v + "\\mods\\s.ini", "a=1");
            Is(pub.AddChanges() == 1 && Throws(delegate { s.Uninstall(); }) != null, "the backup is not undone under what the installer put in later");
            pub.Uninstall();
            File.Delete(v + "\\mods\\s.ini");

            File.WriteAllText(sv + "\\s.sav", "save 3");
            Is(s.PlayedSince().Count == 1, "names the save written since");
            s.Uninstall();
            Is(File.ReadAllText(sv + "\\s.sav") == "save 3" && File.ReadAllText(v + "\\set.ini") == "broken" && File.ReadAllText(v + "\\scripts\\.data\\p.json") == "day 2", "undone: the save written since stays, the rest is as before");
            string deep = v;
            while (deep.Length < 225) deep += "\\a-long-folder";
            Directory.CreateDirectory(deep);
            Put(deep + "\\vodka.exe", "x");
            Is(Throws(delegate { new Setup(m, o, deep, g, more).Install(); }) != null && Directory.GetFileSystemEntries(deep).Length <= 2, "too long a path: said before anything is copied");
        }
    }
}
