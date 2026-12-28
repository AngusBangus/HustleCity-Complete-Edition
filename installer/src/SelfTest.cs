// build.ps1 runs this before it packs anything: small made-up folders in TEMP, the real code. Exit code 0 = all good.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace CompleteEdition
{
    public static class SelfTest
    {
        static int failed;
        static string top;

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
                if (f.IndexOf("Complete-Edition") < 0) l.Add(f.Substring(folder.Length) + "=" + Files.Sha(f));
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

        static void Old(string v, string g)
        {
            Put(v + "\\mods\\a.dll", "older a");
            Put(v + "\\mods\\mine.ini", "not ours");
            Put(v + "\\plugins\\modmee_saved\\outfit_1.txt", "his newer look");
            Put(v + "\\scripts\\.data\\drug_empire.json", "progress");
            Put(g + "\\truekeys.ini", "older keys");
            Put(g + "\\game.txt", "the game");
        }

        public static int Main()
        {
            top = Path.Combine(Path.GetTempPath(), "hc-selftest-" + Guid.NewGuid().ToString("N"));
            try { All(); }
            catch (Exception e) { Console.WriteLine("FAIL  " + e); failed++; }
            finally { if (Directory.Exists(top)) Directory.Delete(top, true); }
            Console.WriteLine(failed == 0 ? "SELF TEST GOOD" : failed + " FAILED");
            return failed == 0 ? 0 : 1;
        }

        static void All()
        {
            string v = top + "\\from\\vodka", g = top + "\\from\\game", o = top + "\\out";
            Directory.CreateDirectory(o);
            Put(v + "\\mods\\a.dll", "new a");
            Put(v + "\\mods\\deep\\er\\b.bin", new string('b', 300000));
            Put(v + "\\mods\\a.ini", "x=1");
            Put(v + "\\mods\\a.log", "log");
            Put(v + "\\plugins\\modmee_saved\\outfit_1.txt", "look");
            Put(v + "\\scripts\\.data\\drug_empire.json", "his progress");
            Put(v + "\\mods\\rpf\\data.rpf", "game");
            Put(g + "\\truekeys.ini", "new keys");
            Put(g + "\\game_scarlett_master.exe", "x");
            string rules = "{\"edition\":\"T\",\"gameBuild\":\"1\",\"gameExe\":\"game_scarlett_master.exe\",\"gameExeTimestamp\":1,\"closed\":[],"
                + "\"never\":[{\"why\":\"no\",\"vodka\":[\"scripts/.data/**\",\"*.log\",\"*.rpf\"]}],\"keep\":{\"about\":\"k\",\"vodka\":[\"plugins/modmee_saved/**\"]},"
                + "\"mods\":[{\"name\":\"A\",\"vodka\":[\"mods/a.*\",\"mods/deep/**\"]},{\"name\":\"M\",\"vodka\":[\"plugins/modmee_saved/**\"]},{\"name\":\"K\",\"game\":[\"/truekeys*\"]}],"
                + "\"hand\":[],\"settingsMayChange\":[\"*.ini\"],\"allowText\":[]}";
            Builder b = new Builder(rules, v, g);
            b.Plan();
            Is(b.M.Files.Count == 5 && b.Unknown.Count == 0 && b.Twice.Count == 0, "picks the five files, no progress, no log, no archive");
            Put(v + "\\mods\\stranger.dll", "?");
            Builder b2 = new Builder(rules, v, g);
            b2.Plan();
            Is(b2.Unknown.Count == 1, "names a file nobody listed");
            File.Delete(v + "\\mods\\stranger.dll");

            Put(v + "\\mods\\a.ini", "path=C:\\Users\\Someone1\\x");
            Put(v + "\\mods\\a.dll", "\0\0\0c:/users/someone1/pdb");
            Builder b3 = new Builder(rules, v, g);
            b3.Plan();
            b3.Scan(new string[] { "someone1" }, delegate(int p) { });
            Is(b3.Found.Count == 2, "finds his name in a text and in a program");
            Put(v + "\\mods\\a.ini", "t=ghp_" + new string('a', 36));
            Put(v + "\\mods\\a.dll", "new a");
            Builder b4 = new Builder(rules, v, g);
            b4.Plan();
            b4.Scan(new string[] { "someone1" }, delegate(int p) { });
            Is(b4.Found.Count == 1 && b4.Found[0].IndexOf("ghp_") < 0, "finds a token and does not repeat it");
            Put(v + "\\mods\\a.ini", "x=1");

            b.Pack(o, "1", delegate(int p) { });
            b.Verify(o);
            Manifest m = Manifest.Read(Manifest.Write(b.M));
            Is(m.Files.Count == 5 && m.Parts.Count == 1 && m.Files[0].Sha == b.M.Files[0].Sha, "the list survives writing and reading");
            foreach (string bad in new string[] { "../x", "a/../../x", "C:/x", "/x", "scripts/.data/x.json", "a//b", "mods/rpf/data.rpf" })
            {
                FileItem f = new FileItem();
                f.Root = "vodka";
                f.Path = bad;
                Is(Throws(delegate { Manifest.CheckPath(f); }) != null, "refuses " + bad);
            }

            // into empty folders, check, out again
            string v1 = top + "\\empty\\vodka", g1 = top + "\\empty\\game";
            Directory.CreateDirectory(v1);
            Directory.CreateDirectory(g1);
            Setup s = new Setup(m, o, v1, g1);
            Is(s.Install() == 5, "puts five files into empty folders");
            CheckResult r = s.Check();
            Is(r.Good == 5 && r.Missing.Count + r.Changed.Count == 0, "check: all good");
            Is(s.Install() == 0, "a second time there is nothing to do");
            File.WriteAllText(v1 + "\\mods\\a.dll", "broken");
            File.WriteAllText(v1 + "\\mods\\a.ini", "x=2");
            File.Delete(g1 + "\\truekeys.ini");
            r = s.Check();
            Is(r.Changed.Count == 1 && r.Settings.Count == 1 && r.Missing.Count == 1, "check: one broken, one setting, one missing");
            Is(s.Install() == 3, "puts back only those three");
            s.Uninstall();
            Is(!File.Exists(v1 + "\\mods\\a.dll") && !File.Exists(g1 + "\\truekeys.ini"), "uninstall takes it all out");
            Is(Directory.GetFiles(v1, "*", SearchOption.AllDirectories).Length > 0, "what was changed since is kept aside");

            // over an older setup, out again: byte for byte as before
            string v2 = top + "\\old\\vodka", g2 = top + "\\old\\game";
            Old(v2, g2);
            string was = Picture(v2) + Picture(g2);
            s = new Setup(m, o, v2, g2);
            Is(s.Install() == 4, "four files over an older setup");
            Is(File.ReadAllText(v2 + "\\plugins\\modmee_saved\\outfit_1.txt") == "his newer look", "his own look stays");
            Is(File.ReadAllText(v2 + "\\scripts\\.data\\drug_empire.json") == "progress", "progress stays");
            s.Uninstall();
            Is(Picture(v2) + Picture(g2) == was, "after uninstall everything is as before");

            // an error at every single step
            int broke = 0;
            bool same = true;
            for (int at = 1; at < 200; at++)
            {
                int n = 0;
                bool hit = false;
                s = new Setup(m, o, v2, g2);
                s.Step = delegate(string where) { if (where != "undo" && ++n == at) { hit = true; throw new IOException("made up"); } };
                string e = Throws(delegate { s.Install(); });
                if (!hit) { s.Uninstall(); break; }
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
                s = new Setup(m, o, v2, g2);
                s.Step = delegate(string where) { if (dead || ++n == at) { dead = true; throw new IOException("power cut"); } };
                Throws(delegate { s.Install(); });
                if (!dead) { s.Uninstall(); break; }
                s = new Setup(m, o, v2, g2);
                if (s.Install() != 4) same = false;
                s.Uninstall();
                if (Picture(v2) + Picture(g2) != was) same = false;
            }
            Is(same, "a power cut at any step: the next install puts it right");

            // a damaged part changes nothing
            string part = o + "\\" + m.Parts[0].Name;
            byte[] bytes = File.ReadAllBytes(part);
            bytes[bytes.Length / 2] ^= 1;
            File.WriteAllBytes(part, bytes);
            Is(Throws(delegate { new Setup(m, o, v2, g2).Install(); }) != null && Picture(v2) + Picture(g2) == was, "a damaged part: refused, nothing touched");

            // Outfitters still in while the loader would go
            bytes[bytes.Length / 2] ^= 1;
            File.WriteAllBytes(part, bytes);
            s = new Setup(m, o, v1, g1);
            s.Install();
            string run = Directory.GetDirectories(v1 + "\\_backups\\Complete-Edition")[0];
            foreach (string d in Directory.GetDirectories(v1 + "\\_backups\\Complete-Edition")) if (File.Exists(d + "\\journal.txt")) run = d;
            string j = File.ReadAllText(run + "\\journal.txt");
            File.WriteAllText(run + "\\journal.txt", "NEW\tvodka\tmods/ViceHook.dll\t0\n" + j);
            Put(v1 + "\\mods\\WardrobeStudio.asi", "x");
            Is(s.UninstallProblems().Count == 1, "will not take the loader away under Leonida Outfitters");
        }
    }
}
