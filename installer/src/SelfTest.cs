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

        public static int Main()
        {
            top = Path.Combine(Path.GetTempPath(), "hc-selftest-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(top + "\\out");
                Manifest m = Building();
                Scanning();
                Installing(m);
                Changing();
                Local();
            }
            catch (Exception e) { Console.WriteLine("FAIL  " + e); failed++; }
            finally { if (Directory.Exists(top)) Directory.Delete(top, true); }
            Console.WriteLine(failed == 0 ? "SELF TEST GOOD" : failed + " FAILED");
            return failed == 0 ? 0 : 1;
        }

        static Builder Public(string v, string g, string[] leave)
        {
            string pack = "{" + Head + ",\"never\":[\"*.log\",\"**/.data/**\"],\"skipFolders\":[\"_backups/\"],\"mods\":["
                + "{\"id\": \"a\",\"name\":\"A\",\"licence\":\"MIT\",\"url\":\"https://a.example/\",\"files\":[\"mods/a.*\",\"mods/deep/**\"],\"changed\":[\"mods/ours.dll\"],\"edit\":[{\"path\":\"mods/ours.dll\",\"is\":\"for somebody\",\"becomes\":\"for all\"}],\"settings\":[{\"path\":\"mods/a.ini\",\"set\":{\"[S] x\":\"5\"}}]},"
                + "{\"id\": \"k\",\"name\":\"K\",\"licence\":\"GPL-3.0\",\"gameFiles\":[\"/truekeys*\",\"/loader.dll\"],\"changed\":[\"/loader.dll\"],\"keep\":{\"/loader.dll\":\"loader_original.dll\"},\"notices\":[\"THIRD.txt\"],\"source\":\"k-1.zip\",\"sourceHas\":[\"src/main.c\"],\"settings\":[{\"root\":\"game\",\"path\":\"truekeys.ini\",\"lines\":\"tk.json\"}]}]}";
            Builder b = new Builder();
            b.PlanPublic(pack, "{\"links\":[{\"name\":\"V\",\"url\":\"https://v.example/\",\"needed\":true,\"look\":[\"vodka/vodka.exe\"]}]}", v, g, top + "\\orig", top + "\\none", top + "\\ours", top + "\\temp", leave);
            return b;
        }

        static void Zip(string entry)
        {
            string z = top + "\\orig\\source\\k-1.zip";
            Directory.CreateDirectory(Path.GetDirectoryName(z));
            if (File.Exists(z)) File.Delete(z);
            using (System.IO.Compression.ZipArchive a = System.IO.Compression.ZipFile.Open(z, System.IO.Compression.ZipArchiveMode.Create))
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
            Put(a + "\\LICENSE", "MIT text"); Put(k + "\\LICENSE.txt", "GPL text");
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
            Builder c = Public(v, g, new string[] { "a" });
            Is(c.Problems.Count == 0 && c.M.Links.Count == 2 && c.M.Files.Count == 4, "a mod left out is linked instead");

            b.Pack(top + "\\out", "t", "1", Nothing);
            b.Verify(top + "\\out");
            Manifest m = Manifest.Read(Manifest.Write(b.M));
            Is(m.Files.Count == 9 && m.Parts.Count == 1 && m.Links.Count == 1 && m.Links[0].Needed && m.Files[0].Sha == b.M.Files[0].Sha && m.Files.Find(delegate(FileItem x) { return x.Path == "loader.dll"; }).KeepAs == "loader_original.dll", "the list survives writing and reading");
            foreach (string bad in new string[] { "../x", "a/../../x", "C:/x", "/x", "scripts/.data/x.json", "scripts/lib/.data/x", "vise.storage.json", "a//b", "mods/rpf/data.rpf", "mods/Homestead/homestead-owned.tsv" })
                Is(Throws(delegate { Manifest.CheckPath("vodka", bad, false); }) != null, "refuses " + bad);
            return m;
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
            Is(new Setup(m, o, v1, g1).Problems().Count == 1, "without the game's own loader it does not start");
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
