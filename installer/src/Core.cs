// The part without a window: used by the installer, by build.ps1 and by the self test.
// C# 5 only: the csc.exe that comes with Windows builds it.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

namespace CompleteEdition
{
    public class PartInfo
    {
        public string Name;
        public long Size;
        public string Sha;
    }

    public class FileItem
    {
        public string Root;   // vodka, game or hand
        public string Path;   // with /
        public string Mod;
        public string Sha;
        public long Size;
        public string Part;
        public bool Keep;     // only put in where there is none yet
        public bool Setting;  // the game or he may change it later
        public string Entry { get { return Root + "/" + Path; } }
    }

    public class Manifest
    {
        public string Edition = "";
        public string Version = "";
        public string Built = "";
        public string GameBuild = "";
        public string GameExe = "";
        public long GameExeTimestamp;
        public List<string> Closed = new List<string>();
        public List<PartInfo> Parts = new List<PartInfo>();
        public List<FileItem> Files = new List<FileItem>();

        public static Manifest Read(string json)
        {
            JavaScriptSerializer js = new JavaScriptSerializer();
            js.MaxJsonLength = int.MaxValue;
            Dictionary<string, object> d = (Dictionary<string, object>)js.DeserializeObject(json);
            Manifest m = new Manifest();
            m.Edition = Text(d, "edition");
            m.Version = Text(d, "version");
            m.Built = Text(d, "built");
            m.GameBuild = Text(d, "gameBuild");
            m.GameExe = Text(d, "gameExe");
            m.GameExeTimestamp = Convert.ToInt64(d["gameExeTimestamp"]);
            foreach (object o in (IEnumerable)d["closed"]) m.Closed.Add((string)o);
            foreach (object o in (IEnumerable)d["parts"])
            {
                Dictionary<string, object> p = (Dictionary<string, object>)o;
                PartInfo i = new PartInfo();
                i.Name = Text(p, "name");
                i.Size = Convert.ToInt64(p["size"]);
                i.Sha = Text(p, "sha256");
                if (i.Name != Path.GetFileName(i.Name)) throw new InvalidDataException("Bad part name: " + i.Name);
                m.Parts.Add(i);
            }
            Dictionary<string, bool> seen = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            foreach (object o in (IEnumerable)d["files"])
            {
                Dictionary<string, object> p = (Dictionary<string, object>)o;
                FileItem f = new FileItem();
                f.Root = Text(p, "root");
                f.Path = Text(p, "path");
                f.Mod = Text(p, "mod");
                f.Sha = Text(p, "sha256");
                f.Size = Convert.ToInt64(p["size"]);
                f.Part = Text(p, "part");
                f.Keep = p.ContainsKey("keep") && (bool)p["keep"];
                f.Setting = p.ContainsKey("setting") && (bool)p["setting"];
                CheckPath(f);
                if (seen.ContainsKey(f.Entry)) throw new InvalidDataException("Twice in the list: " + f.Entry);
                seen[f.Entry] = true;
                m.Files.Add(f);
            }
            return m;
        }

        static string Text(Dictionary<string, object> d, string key)
        {
            object v;
            return d.TryGetValue(key, out v) && v != null ? v.ToString() : "";
        }

        // Second lock beside the 'never' list of setup.json: saves and progress cannot even be named.
        public static void CheckPath(FileItem f)
        {
            if (f.Root != "vodka" && f.Root != "game" && f.Root != "hand") throw new InvalidDataException("Unknown root: " + f.Root);
            string p = f.Path;
            if (p.Length == 0 || p.IndexOf('\\') >= 0 || p.IndexOf(':') >= 0 || p[0] == '/') throw new InvalidDataException("Bad path: " + p);
            foreach (string s in p.Split('/'))
                if (s.Length == 0 || s == "." || s == ".." || s.EndsWith(" ") || s.EndsWith(".")) throw new InvalidDataException("Bad path: " + p);
            string low = p.ToLowerInvariant();
            if (low.StartsWith("scripts/.data/") || low.StartsWith("data/") || low.StartsWith("_backups/") || low.EndsWith(".sav") || low.EndsWith(".rpf") || low.StartsWith("pack/"))
                throw new InvalidDataException("Saves, progress and game archives are never touched: " + p);
        }

        public static string Write(Manifest m)
        {
            JavaScriptSerializer js = new JavaScriptSerializer();
            StringBuilder b = new StringBuilder();
            b.Append("{\n\"edition\":" + js.Serialize(m.Edition) + ",\"version\":" + js.Serialize(m.Version) + ",\"built\":" + js.Serialize(m.Built));
            b.Append(",\n\"gameBuild\":" + js.Serialize(m.GameBuild) + ",\"gameExe\":" + js.Serialize(m.GameExe) + ",\"gameExeTimestamp\":" + m.GameExeTimestamp);
            b.Append(",\n\"closed\":" + js.Serialize(m.Closed) + ",\n\"parts\":[");
            for (int i = 0; i < m.Parts.Count; i++)
            {
                PartInfo p = m.Parts[i];
                b.Append((i > 0 ? "," : "") + "\n{\"name\":" + js.Serialize(p.Name) + ",\"size\":" + p.Size + ",\"sha256\":\"" + p.Sha + "\"}");
            }
            b.Append("],\n\"files\":[");
            for (int i = 0; i < m.Files.Count; i++)
            {
                FileItem f = m.Files[i];
                b.Append((i > 0 ? "," : "") + "\n{\"root\":\"" + f.Root + "\",\"path\":" + js.Serialize(f.Path) + ",\"size\":" + f.Size + ",\"sha256\":\"" + f.Sha + "\",\"mod\":" + js.Serialize(f.Mod) + ",\"part\":" + js.Serialize(f.Part));
                if (f.Keep) b.Append(",\"keep\":true");
                if (f.Setting) b.Append(",\"setting\":true");
                b.Append("}");
            }
            b.Append("\n]}\n");
            return b.ToString();
        }
    }

    public static class Files
    {
        public static string Hex(byte[] h)
        {
            StringBuilder b = new StringBuilder(h.Length * 2);
            foreach (byte x in h) b.Append(x.ToString("x2"));
            return b.ToString();
        }

        public static string Sha(string path)
        {
            using (FileStream s = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20))
            using (SHA256 h = new SHA256CryptoServiceProvider())
                return Hex(h.ComputeHash(s));
        }

        // Copies and gives the sha256 of what went through.
        public static string CopySha(Stream from, Stream to)
        {
            using (SHA256 h = new SHA256CryptoServiceProvider())
            {
                byte[] buf = new byte[1 << 20];
                int n;
                while ((n = from.Read(buf, 0, buf.Length)) > 0)
                {
                    h.TransformBlock(buf, 0, n, null, 0);
                    to.Write(buf, 0, n);
                }
                h.TransformFinalBlock(buf, 0, 0);
                return Hex(h.Hash);
            }
        }

        // When a program was built, as its own header says (seconds since 1970). 0 = not a program.
        public static long PeTimestamp(string path)
        {
            using (FileStream s = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (BinaryReader r = new BinaryReader(s))
            {
                if (s.Length < 0x100 || r.ReadUInt16() != 0x5A4D) return 0;
                s.Position = 0x3C;
                uint pe = r.ReadUInt32();
                if (pe + 12 > s.Length) return 0;
                s.Position = pe;
                if (r.ReadUInt32() != 0x4550) return 0;
                r.ReadUInt32();
                return r.ReadUInt32();
            }
        }

        public static List<string> Running(IEnumerable<string> names)
        {
            List<string> l = new List<string>();
            foreach (string n in names)
            {
                Process[] ps = Process.GetProcessesByName(n);
                if (ps.Length > 0) l.Add(n + ".exe");
                foreach (Process p in ps) p.Dispose();
            }
            return l;
        }
    }

    public class CheckResult
    {
        public int Good;
        public List<string> Missing = new List<string>();
        public List<string> Changed = new List<string>();
        public List<string> Settings = new List<string>();
    }

    public class Setup
    {
        public const string HandFolder = "Complete Edition - by hand";
        const string Own = "_backups/Complete-Edition";

        readonly Manifest m;
        readonly string parts, vodka, game;
        public Action<string> Log = delegate(string s) { };
        public Action<int, string> Progress = delegate(int percent, string what) { };
        public Action<string> Step = delegate(string where) { };   // the self test breaks in here

        public Setup(Manifest manifest, string partsFolder, string vodkaFolder, string gameFolder)
        {
            m = manifest;
            parts = Path.GetFullPath(partsFolder);
            vodka = Path.GetFullPath(vodkaFolder).TrimEnd('\\', '/');
            game = Path.GetFullPath(gameFolder).TrimEnd('\\', '/');
        }

        string OwnFolder { get { return Path.Combine(vodka, Own.Replace('/', Path.DirectorySeparatorChar)); } }

        string RootOf(string root)
        {
            if (root == "vodka") return vodka;
            if (root == "game") return game;
            if (root == "hand") return Path.Combine(vodka, HandFolder);
            throw new InvalidDataException("Unknown root: " + root);
        }

        string Target(string root, string path)
        {
            string r = RootOf(root);
            string full = Path.GetFullPath(Path.Combine(r, path.Replace('/', Path.DirectorySeparatorChar)));
            if (!full.StartsWith(r + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Outside the folder: " + path);
            return full;
        }

        // What stands in the way. Empty = go.
        public List<string> Problems()
        {
            List<string> l = new List<string>();
            foreach (string r in Files.Running(m.Closed)) l.Add("Still running, close it first: " + r);
            if (!Directory.Exists(vodka)) l.Add("The VODKA folder does not exist: " + vodka);
            if (!Directory.Exists(game)) l.Add("The game folder does not exist: " + game);
            if (l.Count == 0 && Same(vodka, game)) l.Add("VODKA and the game cannot be the same folder.");
            foreach (PartInfo p in m.Parts)
            {
                FileInfo f = new FileInfo(Path.Combine(parts, p.Name));
                if (!f.Exists) l.Add("Missing beside the installer: " + p.Name);
                else if (f.Length != p.Size) l.Add("Not complete, download it again: " + p.Name);
            }
            return l;
        }

        static bool Same(string a, string b) { return string.Equals(a, b, StringComparison.OrdinalIgnoreCase); }

        // Worth knowing, does not stop anything.
        public List<string> Notes()
        {
            List<string> l = new List<string>();
            string exe = Path.Combine(game, m.GameExe);
            if (!File.Exists(exe)) l.Add("No " + m.GameExe + " in the game folder. Fine for a test, else pick the folder that holds it.");
            else if (Files.PeTimestamp(exe) != m.GameExeTimestamp) l.Add("This is not game build " + m.GameBuild + ". Many of the mods only work with that one.");
            if (!File.Exists(Path.Combine(vodka, "vodka.exe"))) l.Add("There is no VODKA in that folder yet. The one from this setup goes in.");
            if (!HasDotNet10()) l.Add(".NET 10 Desktop Runtime (x64) was not found. The subwoofer needs it.");
            return l;
        }

        public static bool HasDotNet10()
        {
            string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "dotnet", "shared", "Microsoft.WindowsDesktop.App");
            return Directory.Exists(d) && Directory.GetDirectories(d, "10.*").Length > 0;
        }

        static void Free(string folder, long need)
        {
            DriveInfo d = new DriveInfo(Path.GetPathRoot(folder));
            if (d.AvailableFreeSpace < need) throw new IOException("Not enough space on " + d.Name + " It takes " + (need >> 20) + " MB.");
        }

        // Returns how many files went in. Everything is unpacked and checked first, only then the first file of his moves.
        public int Install()
        {
            List<string> bad = Problems();
            if (bad.Count > 0) throw new InvalidOperationException(string.Join("\r\n", bad.ToArray()));
            FinishBroken();

            for (int i = 0; i < m.Parts.Count; i++)
            {
                PartInfo p = m.Parts[i];
                Progress(i * 15 / m.Parts.Count, "Checking " + p.Name);
                if (Files.Sha(Path.Combine(parts, p.Name)) != p.Sha) throw new InvalidDataException(p.Name + " is damaged. Download it again.");
            }

            List<FileItem> todo = new List<FileItem>();
            long bytes = 0;
            for (int i = 0; i < m.Files.Count; i++)
            {
                FileItem f = m.Files[i];
                if (i % 50 == 0) Progress(15 + i * 15 / m.Files.Count, "Looking at what is there");
                string t = Target(f.Root, f.Path);
                if (Directory.Exists(t)) throw new IOException("A folder stands where a file has to go: " + t);
                if (File.Exists(t) && (f.Keep || (new FileInfo(t).Length == f.Size && Files.Sha(t) == f.Sha))) continue;
                todo.Add(f);
                bytes += f.Size;
            }
            if (todo.Count == 0) { Log("Everything is in place already."); return 0; }
            Free(vodka, bytes + (200L << 20));
            if (!Same(Path.GetPathRoot(vodka), Path.GetPathRoot(game))) Free(game, 100L << 20);

            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
            string run = Path.Combine(OwnFolder, stamp);
            string stage = Path.Combine(run, "new");
            Directory.CreateDirectory(stage);
            try { Unpack(todo, stage, bytes); }
            catch { Directory.Delete(run, true); throw; }

            string journal = Path.Combine(run, "journal.txt");
            try
            {
                bool[] had = WriteJournal(todo, journal);
                for (int i = 0; i < todo.Count; i++)
                {
                    if (i % 20 == 0) Progress(75 + i * 25 / todo.Count, "Putting in " + todo[i].Path);
                    PutIn(todo[i], had[i], run, stage);
                }
                using (StreamWriter j = new StreamWriter(new FileStream(journal, FileMode.Append, FileAccess.Write), new UTF8Encoding(false)))
                    j.WriteLine("DONE\t\t\t");
            }
            catch (Exception e)
            {
                Log("Stopped: " + e.Message + " Putting everything back.");
                Undo(run);
                throw;
            }
            try { Directory.Delete(stage, true); } catch (IOException) { }   // only empty folders are left in it
            Log(todo.Count + " files put in. What was there before: " + run);
            Progress(100, "Done");
            return todo.Count;
        }

        void Unpack(List<FileItem> todo, string stage, long bytes)
        {
            Dictionary<string, List<FileItem>> by = new Dictionary<string, List<FileItem>>();
            foreach (FileItem f in todo)
            {
                if (!by.ContainsKey(f.Part)) by[f.Part] = new List<FileItem>();
                by[f.Part].Add(f);
            }
            long done = 0;
            foreach (KeyValuePair<string, List<FileItem>> k in by)
            {
                using (ZipArchive z = ZipFile.OpenRead(Path.Combine(parts, k.Key)))
                {
                    Dictionary<string, ZipArchiveEntry> entries = new Dictionary<string, ZipArchiveEntry>();
                    foreach (ZipArchiveEntry e in z.Entries) entries[e.FullName] = e;
                    foreach (FileItem f in k.Value)
                    {
                        Step("unpack");
                        ZipArchiveEntry e;
                        if (!entries.TryGetValue(f.Entry, out e)) throw new InvalidDataException("Not in " + k.Key + ": " + f.Entry);
                        string t = Path.Combine(stage, f.Entry.Replace('/', Path.DirectorySeparatorChar));
                        Directory.CreateDirectory(Path.GetDirectoryName(t));
                        string sha;
                        using (Stream a = e.Open())
                        using (FileStream b = new FileStream(t, FileMode.CreateNew, FileAccess.Write))
                            sha = Files.CopySha(a, b);
                        if (sha != f.Sha) throw new InvalidDataException("Damaged: " + f.Entry);
                        done += f.Size;
                        Progress(30 + (int)(done * 45 / Math.Max(1, bytes)), "Unpacking " + f.Mod);
                    }
                }
            }
        }

        // The whole journal is on the disk before the first file moves, so a power cut can always be undone.
        bool[] WriteJournal(List<FileItem> todo, string journal)
        {
            bool[] had = new bool[todo.Count];
            Dictionary<string, bool> planned = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            using (FileStream s = new FileStream(journal, FileMode.CreateNew, FileAccess.Write))
            using (StreamWriter j = new StreamWriter(s, new UTF8Encoding(false)))
            {
                for (int i = 0; i < todo.Count; i++)
                {
                    FileItem f = todo[i];
                    string t = Target(f.Root, f.Path);
                    string r = RootOf(f.Root);
                    Stack<string> make = new Stack<string>();
                    for (string d = Path.GetDirectoryName(t); !Directory.Exists(d) && !planned.ContainsKey(d); d = Path.GetDirectoryName(d)) make.Push(d);
                    while (make.Count > 0)
                    {
                        string d = make.Pop();
                        planned[d] = true;
                        j.WriteLine("DIR\t" + f.Root + "\t" + (d.Length > r.Length ? d.Substring(r.Length + 1).Replace('\\', '/') : "") + "\t");
                    }
                    had[i] = File.Exists(t);
                    j.WriteLine((had[i] ? "OLD" : "NEW") + "\t" + f.Root + "\t" + f.Path + "\t" + f.Sha);
                }
                j.Flush();
                s.Flush(true);
            }
            return had;
        }

        void PutIn(FileItem f, bool had, string run, string stage)
        {
            string t = Target(f.Root, f.Path);
            Directory.CreateDirectory(Path.GetDirectoryName(t));
            Step("before");
            if (had)
            {
                string b = BackupOf(run, f.Root, f.Path);
                Directory.CreateDirectory(Path.GetDirectoryName(b));
                File.SetAttributes(t, FileAttributes.Normal);
                File.Move(t, b);
                Step("between");
            }
            File.Move(Path.Combine(stage, f.Entry.Replace('/', Path.DirectorySeparatorChar)), t);
            Step("after");
        }

        static string BackupOf(string run, string root, string path)
        {
            return Path.Combine(run, "before", root, path.Replace('/', Path.DirectorySeparatorChar));
        }

        List<string> Runs()
        {
            List<string> l = new List<string>();
            if (Directory.Exists(OwnFolder))
                foreach (string d in Directory.GetDirectories(OwnFolder))
                    if (File.Exists(Path.Combine(d, "journal.txt"))) l.Add(d);
            l.Sort(StringComparer.Ordinal);
            l.Reverse();
            return l;
        }

        public bool Installed { get { return Runs().Count > 0; } }

        // An install that a power cut broke off: back to before, then start over.
        void FinishBroken()
        {
            if (Directory.Exists(OwnFolder))
                foreach (string d in Directory.GetDirectories(OwnFolder))
                    if (!File.Exists(Path.Combine(d, "journal.txt")) && Directory.Exists(Path.Combine(d, "new"))) Directory.Delete(Path.Combine(d, "new"), true);
            foreach (string run in Runs())
            {
                string[] lines = File.ReadAllLines(Path.Combine(run, "journal.txt"));
                if (lines.Length > 0 && lines[lines.Length - 1].StartsWith("DONE\t")) continue;
                Log("An earlier install was cut off. Putting that back first.");
                Undo(run);
            }
        }

        // What must be done by hand before taking everything out. Empty = go.
        public List<string> UninstallProblems()
        {
            List<string> l = new List<string>();
            foreach (string r in Files.Running(m.Closed)) l.Add("Still running, close it first: " + r);
            if (!Installed) l.Add("This installer has put nothing into that folder.");
            bool outfitters = File.Exists(Path.Combine(vodka, "mods", "WardrobeStudio.asi")) || Directory.Exists(Path.Combine(game, "pack", "wardrobe000"));
            bool loaderGoes = false;
            foreach (string run in Runs())
                foreach (string s in File.ReadAllLines(Path.Combine(run, "journal.txt")))
                    if (s.StartsWith("NEW\tvodka\tmods/ViceHook.dll\t", StringComparison.OrdinalIgnoreCase)) loaderGoes = true;
            if (outfitters && loaderGoes) l.Add("Leonida Outfitters is still in. Run its own Uninstall.bat first, or car sales and payouts in the save pay far too much.");
            return l;
        }

        public int Uninstall()
        {
            List<string> bad = UninstallProblems();
            if (bad.Count > 0) throw new InvalidOperationException(string.Join("\r\n", bad.ToArray()));
            int n = 0;
            List<string> runs = Runs();
            for (int i = 0; i < runs.Count; i++)
            {
                Progress(i * 100 / runs.Count, "Taking out " + Path.GetFileName(runs[i]));
                n += Undo(runs[i]);
            }
            Progress(100, "Done");
            return n;
        }

        // Backwards through one journal. Can be broken off and run again.
        int Undo(string run)
        {
            string journal = Path.Combine(run, "journal.txt");
            string[] lines = File.ReadAllLines(journal);
            int n = 0;
            for (int i = lines.Length - 1; i >= 0; i--)
            {
                string[] c = lines[i].Split('\t');
                if (c.Length < 4 || c[0] == "DONE") continue;
                if (c[0] == "DIR")
                {
                    string d = c[2].Length == 0 ? RootOf(c[1]) : Target(c[1], c[2]);
                    if (Directory.Exists(d) && Directory.GetFileSystemEntries(d).Length == 0) Directory.Delete(d);
                    continue;
                }
                Step("undo");
                string t = Target(c[1], c[2]);
                string b = BackupOf(run, c[1], c[2]);
                if (c[0] == "OLD" && !File.Exists(b)) continue;     // had not moved yet, or is back already
                if (File.Exists(t))
                {
                    File.SetAttributes(t, FileAttributes.Normal);
                    if (Files.Sha(t) == c[3]) File.Delete(t);
                    else
                    {
                        // changed since, by him or by the game: set aside, never thrown away
                        string a = Path.Combine(run, "changed-since", c[1], c[2].Replace('/', Path.DirectorySeparatorChar));
                        while (File.Exists(a)) a += ".1";
                        Directory.CreateDirectory(Path.GetDirectoryName(a));
                        File.Move(t, a);
                        Log("Changed since the install, kept in " + a);
                    }
                }
                if (c[0] == "OLD")
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(t));
                    File.Move(b, t);
                }
                n++;
            }
            string done = Path.Combine(run, "undone.txt");
            if (File.Exists(done)) File.Delete(done);
            File.Move(journal, done);
            string stage = Path.Combine(run, "new");
            if (Directory.Exists(stage)) Directory.Delete(stage, true);
            return n;
        }

        public CheckResult Check()
        {
            CheckResult r = new CheckResult();
            for (int i = 0; i < m.Files.Count; i++)
            {
                FileItem f = m.Files[i];
                if (i % 20 == 0) Progress(i * 100 / m.Files.Count, "Checking " + f.Mod);
                string t = Target(f.Root, f.Path);
                if (!File.Exists(t)) r.Missing.Add(f.Entry);
                else if (f.Keep || (new FileInfo(t).Length == f.Size && Files.Sha(t) == f.Sha)) r.Good++;
                else if (f.Setting) r.Settings.Add(f.Entry);
                else r.Changed.Add(f.Entry);
            }
            Progress(100, "Done");
            return r;
        }
    }
}
