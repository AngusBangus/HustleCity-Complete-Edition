// The part without a window. The installer, the local backup tool, the builders and the self test all use it.
// C# 5 only: the csc.exe that comes with Windows builds it.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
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
        public string Root;      // vodka, game or extra; the backup tool also knows saves and launcher
        public string Path;      // with /
        public string Mod;
        public string Sha;
        public long Size;
        public string Part;
        public bool Keep;        // a settings file: one that is there already is never replaced
        public bool Progress;    // backup tool only: saves and progress, put back only when asked for
        public string KeepAs = ""; // the game's own file ours stands in for (Truekeys' loader DLL): renamed to this name beside it, not backed up, and put back at uninstall
        public string Time = "";  // backup tool only: when it was last written (UTC, sortable)
        public string Entry { get { return Root + "/" + Path; } }
    }

    // One mod of the pack, as the player picks it.
    public class ModInfo
    {
        public string Id, Name, What, Version;
        public List<string> Needs = new List<string>();  // names of other mods of this pack it does not run without
        public List<string> Was = new List<string>();    // sums of its files in earlier packs of ours: these are older, any other is a version of the player's own
    }

    // A mod of the pack beside what is in the player's folders.
    public class ModState
    {
        public ModInfo Mod;
        public int Good, Other, Gone;                    // its files: the same, another version, not there. Settings files and licence texts do not count
        public int Own;                                  // of the other versions: those that are not from a pack of ours
        public bool ByUs;                                // this installer put it in, and it is still what we put in
        public bool There { get { return Good + Other > 0; } }
        public bool Same { get { return There && Other + Gone == 0; } }
        public bool Theirs { get { return Own > 0; } }     // the player got it somewhere else, maybe a newer one: all of it stays unless it is ticked by hand
    }

    // What comes out of a folder: an old or unticked file of ours. KeepAs: the game's own file goes back to its name.
    public class OutItem
    {
        public string Root, Path, Mod = "", KeepAs = "";
    }

    // All that one Install would do. Made before anything moves, so the player reads it first.
    public class Plan
    {
        public List<FileItem> Put = new List<FileItem>();
        public List<OutItem> Out = new List<OutItem>();      // of mods that are not ticked
        public List<OutItem> Old = new List<OutItem>();      // of an older HustleCity
        public List<PartInfo> Missing = new List<PartInfo>();    // part files it needs that are not beside the installer, or not whole
        public List<string> Problems = new List<string>();
        public long Bytes;
        public int Scripts, MaxScripts, NewMaxScripts;       // NewMaxScripts 0: vise.ini stays as it is
        public List<string> New = new List<string>(), Update = new List<string>(), Away = new List<string>();     // the same by mod, for the question
        public bool Nothing { get { return Put.Count + Out.Count + Old.Count + NewMaxScripts == 0; } }

        public List<string> PartProblems()
        {
            List<string> l = new List<string>();
            foreach (PartInfo x in Missing) l.Add("Not beside the installer, or damaged: " + x.Name + ". Download it again.");
            return l;
        }
    }

    // A mod that has to come from its author.
    public class LinkItem
    {
        public string Name, Author, What, Url, Version, Where, Settings, Note;
        public bool Needed;                              // without it nothing is put in
        public List<string> Look = new List<string>();   // "vodka/mods/x.asi": there if one of them is there
        public List<string> Parts = new List<string>();  // all of these have to be there too, else it is not whole
        public string VersionIn = "";                    // a json file of its own with a "version" in it
        public List<string[]> Clash = new List<string[]>();   // a file that must not be there, and what to do about it
    }

    // What the folders say about a mod that comes from its author. Only looks whether files are there; never opens a program.
    public class LinkState
    {
        public bool There, Whole = true, Unknown;
        public string Version = "";                      // as its own file says; "" = not known
        public List<string> Told = new List<string>();   // plain sentences: what is missing, another version, what clashes
    }

    // Something of ours for a file that came from its author: a patch or a few settings.
    public class ChangeItem
    {
        public string Mod, Path, What;
        public Dictionary<string, object> Patch;
        public Dictionary<string, object> Set;
        public bool Add;         // a value of Set that the file does not have yet is written into its section
    }

    public class Manifest
    {
        public string Edition = "", Version = "", Built = "", GameBuild = "", GameExe = "";
        public string Updates = "";                              // GitHub's number of the repo whose releases are asked for a newer version; "" = never asks
        public List<string> Gone = new List<string>();           // files of older HustleCity versions that this one no longer has, in the VODKA folder
        public long GameExeTimestamp;
        public bool Local;       // made by the backup tool, for this one PC
        public List<string> Closed = new List<string>();
        public List<PartInfo> Parts = new List<PartInfo>();
        public List<FileItem> Files = new List<FileItem>();
        public List<ModInfo> Mods = new List<ModInfo>();
        public List<LinkItem> Links = new List<LinkItem>();
        public List<ChangeItem> Changes = new List<ChangeItem>();

        public static Dictionary<string, object> Json(string text)
        {
            JavaScriptSerializer js = new JavaScriptSerializer();
            js.MaxJsonLength = int.MaxValue;
            return (Dictionary<string, object>)js.DeserializeObject(text);
        }

        public static string Str(Dictionary<string, object> d, string key)
        {
            object v;
            return d.TryGetValue(key, out v) && v != null ? v.ToString() : "";
        }

        public static bool Yes(Dictionary<string, object> d, string key)
        {
            object v;
            return d.TryGetValue(key, out v) && v is bool && (bool)v;
        }

        public static List<object> Many(Dictionary<string, object> d, string key)
        {
            List<object> l = new List<object>();
            object v;
            if (d.TryGetValue(key, out v) && v != null) foreach (object o in (IEnumerable)v) l.Add(o);
            return l;
        }

        public void ReadHead(Dictionary<string, object> d)
        {
            Edition = Str(d, "edition");
            GameBuild = Str(d, "gameBuild");
            GameExe = Str(d, "gameExe");
            GameExeTimestamp = Convert.ToInt64(d["gameExeTimestamp"]);
            foreach (object o in Many(d, "closed")) Closed.Add((string)o);
            Updates = Str(d, "updates");
            if (Updates.Length > 0 && !System.Text.RegularExpressions.Regex.IsMatch(Updates, "^[0-9]{1,12}$")) throw new InvalidDataException("Not GitHub's number of a repo: " + Updates);
        }

        static ModInfo ReadMod(Dictionary<string, object> p)
        {
            ModInfo i = new ModInfo();
            i.Id = Str(p, "id");
            i.Name = Str(p, "name");
            i.What = Str(p, "what");
            i.Version = Str(p, "version");
            foreach (object o in Many(p, "needs")) i.Needs.Add((string)o);
            foreach (object o in Many(p, "was")) i.Was.Add((string)o);
            return i;
        }

        public ModInfo Mod(string name) { return Mods.Find(delegate(ModInfo i) { return i.Name == name; }); }

        // These mods and all they do not run without.
        public HashSet<string> WithNeeds(IEnumerable<string> names)
        {
            HashSet<string> all = new HashSet<string>();
            Queue<string> todo = new Queue<string>(names);
            while (todo.Count > 0)
            {
                string n = todo.Dequeue();
                ModInfo i = Mod(n);
                if (i == null) throw new InvalidDataException("Not a mod of this pack: " + n);
                if (all.Add(n)) foreach (string x in i.Needs) todo.Enqueue(x);
            }
            return all;
        }

        public static LinkItem ReadLink(Dictionary<string, object> p)
        {
            LinkItem l = new LinkItem();
            l.Name = Str(p, "name");
            l.Author = Str(p, "author");
            l.What = Str(p, "what");
            l.Url = Str(p, "url");
            l.Version = Str(p, "version");
            l.Where = Str(p, "where");
            l.Settings = Str(p, "settings");
            l.Note = Str(p, "note");
            l.Needed = Yes(p, "needed");
            foreach (object o in Many(p, "look")) l.Look.Add(Place((string)o));
            foreach (object o in Many(p, "parts")) l.Parts.Add(Place((string)o));
            l.VersionIn = Str(p, "versionIn");
            if (l.VersionIn.Length > 0) Place(l.VersionIn);
            foreach (object o in Many(p, "clash"))
            {
                Dictionary<string, object> d = (Dictionary<string, object>)o;
                l.Clash.Add(new string[] { Place(Str(d, "file")), Str(d, "what") });
            }
            if (l.Url.Length > 0 && !l.Url.StartsWith("https://", StringComparison.Ordinal)) throw new InvalidDataException("Not a page: " + l.Url);
            return l;
        }

        // "vodka/..." or "game/...", and never out of that folder
        static string Place(string s)
        {
            int i = s.IndexOf('/');
            if (i < 1) throw new InvalidDataException("Bad place: " + s);
            CheckPath(s.Substring(0, i), s.Substring(i + 1), false);
            return s;
        }

        public static ChangeItem ReadChange(Dictionary<string, object> p)
        {
            ChangeItem c = new ChangeItem();
            c.Mod = Str(p, "mod");
            c.Path = Str(p, "path");
            c.What = Str(p, "what");
            object v;
            if (p.TryGetValue("patch", out v)) c.Patch = v as Dictionary<string, object>;
            if (p.TryGetValue("set", out v)) c.Set = v as Dictionary<string, object>;
            c.Add = Yes(p, "add");
            CheckPath("vodka", c.Path, false);
            return c;
        }

        public static Manifest Read(string json)
        {
            Dictionary<string, object> d = Json(json);
            Manifest m = new Manifest();
            m.ReadHead(d);
            m.Version = Str(d, "version");
            m.Built = Str(d, "built");
            m.Local = Yes(d, "local");
            foreach (object o in Many(d, "parts"))
            {
                Dictionary<string, object> p = (Dictionary<string, object>)o;
                PartInfo i = new PartInfo();
                i.Name = Str(p, "name");
                i.Size = Convert.ToInt64(p["size"]);
                i.Sha = Str(p, "sha256");
                if (i.Name.Length == 0 || i.Name != Path.GetFileName(i.Name)) throw new InvalidDataException("Bad part name: " + i.Name);
                m.Parts.Add(i);
            }
            Dictionary<string, bool> seen = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            foreach (object o in Many(d, "files"))
            {
                Dictionary<string, object> p = (Dictionary<string, object>)o;
                FileItem f = new FileItem();
                f.Root = Str(p, "root");
                f.Path = Str(p, "path");
                f.Mod = Str(p, "mod");
                f.Sha = Str(p, "sha256");
                f.Size = Convert.ToInt64(p["size"]);
                f.Part = Str(p, "part");
                f.Keep = Yes(p, "keep");
                f.Progress = Yes(p, "progress");
                f.KeepAs = Str(p, "keepAs");
                f.Time = Str(p, "time");
                CheckPath(f.Root, f.Path, m.Local);
                if (seen.ContainsKey(f.Entry)) throw new InvalidDataException("Twice in the list: " + f.Entry);
                seen[f.Entry] = true;
                m.Files.Add(f);
            }
            foreach (object o in Many(d, "mods")) m.Mods.Add(ReadMod((Dictionary<string, object>)o));
            foreach (ModInfo i in m.Mods)
                foreach (string n in i.Needs) if (m.Mod(n) == null) throw new InvalidDataException(i.Name + " needs " + n + ", which is not in this pack.");
            if (m.Mods.Count > 0)
                foreach (FileItem f in m.Files) if (m.Mod(f.Mod) == null) throw new InvalidDataException("A file of a mod that is not on the list: " + f.Entry);
            foreach (object o in Many(d, "links")) m.Links.Add(ReadLink((Dictionary<string, object>)o));
            foreach (object o in Many(d, "changes")) m.Changes.Add(ReadChange((Dictionary<string, object>)o));
            m.AddGone(Many(d, "gone"));
            return m;
        }

        // Only names that are ours can be cleaned away: the list is checked again where it is read, so a wrong list cannot reach another mod's file.
        public static bool OursByName(string path)
        {
            return System.Text.RegularExpressions.Regex.IsMatch(path, "^scripts/((lib/)?(hc|drug)_[a-z0-9_]+\\.(luau|png|wav)|(hc_ui|hc_pack|hc_speedo|drug_sounds)/[a-z0-9_]+\\.(png|wav))$");
        }

        public void AddGone(List<object> paths)
        {
            Dictionary<string, bool> have = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            foreach (FileItem f in Files) if (f.Root == "vodka") have[f.Path] = true;
            foreach (object o in paths)
            {
                string p = (string)o;
                CheckPath("vodka", p, Local);
                if (!OursByName(p)) throw new InvalidDataException("Not a name of HustleCity's own, so it cannot be on the list of old files: " + p);
                if (have.ContainsKey(p)) throw new InvalidDataException("On the list of old files, but this pack has it: " + p);
                if (!Gone.Contains(p)) Gone.Add(p);
            }
        }

        // A second lock beside the lists: in the public pack saves, progress and game archives cannot even be named.
        public static void CheckPath(string root, string p, bool local)
        {
            bool known = root == "vodka" || root == "game" || root == "extra" || (local && (root == "saves" || root == "launcher"));
            if (!known) throw new InvalidDataException("Unknown root: " + root);
            if (p.Length == 0 || p.IndexOf('\\') >= 0 || p.IndexOf(':') >= 0 || p.IndexOf('\t') >= 0 || p[0] == '/') throw new InvalidDataException("Bad path: " + p);
            foreach (string s in p.Split('/'))
                if (s.Length == 0 || s == "." || s == ".." || s.EndsWith(" ") || s.EndsWith(".")) throw new InvalidDataException("Bad path: " + p);
            string low = "/" + p.ToLowerInvariant();
            if (low.StartsWith("/_backups/")) throw new InvalidDataException("Backups are never touched: " + p);
            if (local) return;
            if (low.IndexOf("/.data/") >= 0 || low.IndexOf("/vise.storage") >= 0 || low.IndexOf("/homestead-") >= 0 && low.EndsWith(".tsv")
                || low.StartsWith("/data/") || low.StartsWith("/pack/") || low.EndsWith(".sav") || low.EndsWith(".rpf"))
                throw new InvalidDataException("Saves, progress and game archives are never touched: " + p);
        }

        public static string Write(Manifest m)
        {
            JavaScriptSerializer js = new JavaScriptSerializer();
            js.MaxJsonLength = int.MaxValue;
            List<object> parts = new List<object>(), links = new List<object>(), changes = new List<object>();
            foreach (PartInfo p in m.Parts)
            {
                Dictionary<string, object> d = new Dictionary<string, object>();
                d["name"] = p.Name; d["size"] = p.Size; d["sha256"] = p.Sha;
                parts.Add(d);
            }
            foreach (LinkItem l in m.Links)
            {
                Dictionary<string, object> d = new Dictionary<string, object>();
                d["name"] = l.Name; d["author"] = l.Author; d["what"] = l.What; d["url"] = l.Url; d["version"] = l.Version;
                d["where"] = l.Where; d["settings"] = l.Settings; d["note"] = l.Note; d["needed"] = l.Needed; d["look"] = l.Look;
                if (l.Parts.Count > 0) d["parts"] = l.Parts;
                if (l.VersionIn.Length > 0) d["versionIn"] = l.VersionIn;
                List<object> clash = new List<object>();
                foreach (string[] x in l.Clash)
                {
                    Dictionary<string, object> k = new Dictionary<string, object>();
                    k["file"] = x[0]; k["what"] = x[1];
                    clash.Add(k);
                }
                if (clash.Count > 0) d["clash"] = clash;
                links.Add(d);
            }
            foreach (ChangeItem c in m.Changes)
            {
                Dictionary<string, object> d = new Dictionary<string, object>();
                d["mod"] = c.Mod; d["path"] = c.Path; d["what"] = c.What;
                if (c.Patch != null) d["patch"] = c.Patch;
                if (c.Set != null) d["set"] = c.Set;
                if (c.Add) d["add"] = true;
                changes.Add(d);
            }
            List<object> mods = new List<object>();
            foreach (ModInfo i in m.Mods)
            {
                Dictionary<string, object> d = new Dictionary<string, object>();
                d["id"] = i.Id; d["name"] = i.Name; d["what"] = i.What; d["version"] = i.Version;
                if (i.Needs.Count > 0) d["needs"] = i.Needs;
                if (i.Was.Count > 0) d["was"] = i.Was;
                mods.Add(d);
            }
            StringBuilder b = new StringBuilder();
            b.Append("{\n\"edition\":" + js.Serialize(m.Edition) + ",\"version\":" + js.Serialize(m.Version) + ",\"built\":" + js.Serialize(m.Built));
            b.Append(",\"local\":" + (m.Local ? "true" : "false"));
            b.Append(",\n\"gameBuild\":" + js.Serialize(m.GameBuild) + ",\"gameExe\":" + js.Serialize(m.GameExe) + ",\"gameExeTimestamp\":" + m.GameExeTimestamp);
            b.Append(",\n\"closed\":" + js.Serialize(m.Closed) + ",\"updates\":" + js.Serialize(m.Updates) + ",\n\"gone\":" + js.Serialize(m.Gone) + ",\n\"parts\":" + js.Serialize(parts));
            b.Append(",\n\"mods\":" + js.Serialize(mods) + ",\n\"links\":" + js.Serialize(links) + ",\n\"changes\":" + js.Serialize(changes) + ",\n\"files\":[");
            for (int i = 0; i < m.Files.Count; i++)
            {
                FileItem f = m.Files[i];
                b.Append((i > 0 ? "," : "") + "\n{\"root\":" + js.Serialize(f.Root) + ",\"path\":" + js.Serialize(f.Path) + ",\"size\":" + f.Size + ",\"sha256\":" + js.Serialize(f.Sha)
                    + ",\"mod\":" + js.Serialize(f.Mod) + ",\"part\":" + js.Serialize(f.Part) + (f.Keep ? ",\"keep\":true" : "") + (f.Progress ? ",\"progress\":true" : "") + (f.KeepAs.Length > 0 ? ",\"keepAs\":" + js.Serialize(f.KeepAs) : "") + (f.Time.Length > 0 ? ",\"time\":" + js.Serialize(f.Time) : "") + "}");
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

        public static string ShaText(string text)
        {
            using (SHA256 h = new SHA256CryptoServiceProvider())
                return Hex(h.ComputeHash(new UTF8Encoding(false).GetBytes(text)));
        }

        // Copies and gives the sha256 of what went through.
        public static string CopySha(Stream input, Stream output)
        {
            using (SHA256 h = new SHA256CryptoServiceProvider())
            {
                byte[] buf = new byte[1 << 20];
                int n;
                while ((n = input.Read(buf, 0, buf.Length)) > 0)
                {
                    h.TransformBlock(buf, 0, n, null, 0);
                    output.Write(buf, 0, n);
                }
                h.TransformFinalBlock(buf, 0, 0);
                return Hex(h.Hash);
            }
        }

        public const string Half = ".hc-part";

        // Never leaves half a file under the real name, also when the two folders are on different drives.
        public static void Move(string source, string target)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            if (string.Equals(Path.GetPathRoot(source), Path.GetPathRoot(target), StringComparison.OrdinalIgnoreCase)) { File.Move(source, target); return; }
            string half = target + Half;
            if (File.Exists(half)) File.Delete(half);
            using (FileStream a = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (FileStream b = new FileStream(half, FileMode.CreateNew, FileAccess.Write))
            {
                a.CopyTo(b);
                b.Flush(true);
            }
            File.SetLastWriteTimeUtc(half, File.GetLastWriteTimeUtc(source));
            File.Move(half, target);
            File.Delete(source);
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
                if ((long)pe + 12 > s.Length) return 0;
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

    // The program that runs the game: VODKA Continued, or the original it goes on from. Continued gave its programs other names.
    public static class Vodka
    {
        static readonly string[] Programs = { "vodka-continued.exe", "vodka.exe" };
        static readonly string[] Launchers = { "vodka-continued-launcher.exe", "vodka-launcher.exe" };
        public static readonly string[] Folders = { "Games\\vodka-continued-win64", "vodka-continued-win64", "Games\\VODKA", "VODKA" };     // where people put it

        static string First(string folder, string[] names)
        {
            foreach (string n in names) if (File.Exists(Path.Combine(folder, n))) return Path.Combine(folder, n);
            return null;
        }

        public static bool IsIn(string folder) { return folder.Length > 0 && First(folder, Programs) != null; }

        // What starts the game: the launcher, because it knows the player's settings.
        public static string Start(string folder) { return First(folder, Launchers) ?? First(folder, Programs); }

        // Continued before the original, whatever the order of the folders.
        public static string Find(IEnumerable<string> folders)
        {
            foreach (string n in Programs)
                foreach (string f in folders)
                    if (File.Exists(Path.Combine(f, n))) return f;
            return "";
        }
    }

    // How many scripts VISE takes. Read from vise.ini the way VISE 1.2.0's own source does it (plugins/luau: luau_config.cpp, directory_watch.cpp).
    public static class Vise
    {
        public const int MostScripts = 256;
        public const int RoomFor = 128;      // what we set when the player's number is too low: room for more mods later

        public static int MaxScripts(string ini) { return Number(ini, "max_scripts", 64, 1, MostScripts); }
        public static int MaxSource(string ini) { return Number(ini, "max_source_bytes", 256 << 10, 4 << 10, 1024 << 10); }

        // Keys count above all sections and under [vise] and [luau]; the last one wins; a value that is no number is passed over.
        static int Number(string ini, string key, int usual, int least, int most)
        {
            int n = usual;
            Each(ini.Split('\n'), key, delegate(int i, string value)
            {
                long big;
                n = !long.TryParse(value, out big) || big > most ? most : big < least ? least : (int)big;
            });
            return n;
        }

        static void Each(string[] lines, string key, Action<int, string> found)
        {
            bool ours = true;
            for (int i = 0; i < lines.Length; i++)
            {
                int note = lines[i].IndexOfAny(new char[] { '#', ';' });
                string line = (note < 0 ? lines[i] : lines[i].Substring(0, note)).Trim();
                if (line.StartsWith("["))
                {
                    string section = line.EndsWith("]") ? line.Substring(1, line.Length - 2).Trim().ToLowerInvariant() : "";
                    ours = section == "vise" || section == "luau";
                    continue;
                }
                int eq = line.IndexOf('=');
                if (!ours || eq < 0 || line.Substring(0, eq).Trim().ToLowerInvariant() != key) continue;
                string value = line.Substring(eq + 1).Trim();
                if (Regex.IsMatch(value, "^[0-9]+$")) found(i, value);
            }
        }

        // The same text with room for this many scripts: the number is changed where it stands, or put in under [luau]. Nothing else changes.
        public static string WithMaxScripts(string ini, int most)
        {
            string[] lines = ini.Split('\n');
            bool there = false;
            Each(lines, "max_scripts", delegate(int i, string value)
            {
                int at = lines[i].IndexOf('=') + 1;
                while (!char.IsDigit(lines[i][at])) at++;
                lines[i] = lines[i].Substring(0, at) + most + lines[i].Substring(at + value.Length);
                there = true;
            });
            if (there) return string.Join("\n", lines);
            Dictionary<string, object> set = new Dictionary<string, object>();
            set["[luau] max_scripts"] = most.ToString();
            return Change.Set(ini, set, new List<string>(), true);
        }
    }

    // Our changes to a text file somebody else wrote.
    public static class Change
    {
        // Holds only what we wrote and places in the original. Null = the file is not the version this was made for.
        public static string Patch(string original, Dictionary<string, object> patch)
        {
            string text = original.TrimStart('\uFEFF').Replace("\r\n", "\n");
            if (Files.ShaText(text) != Manifest.Str(patch, "from")) return null;
            StringBuilder b = new StringBuilder();
            foreach (object o in Manifest.Many(patch, "put"))
            {
                string ours = o as string;
                if (ours != null) { b.Append(ours); continue; }
                List<int> at = new List<int>();
                foreach (object n in (IEnumerable)o) at.Add(Convert.ToInt32(n));
                b.Append(text, at[0], at[1]);
            }
            string done = b.ToString();
            if (Files.ShaText(done) != Manifest.Str(patch, "to")) throw new InvalidDataException("The patch did not come out right.");
            return done;
        }

        // "[Section] key" or "key". Changes the value only, keeps every note. Missing collects what the file does not have.
        // add: a value the file does not have goes to the top of its section, and a section it does not have to the end.
        public static string Set(string text, Dictionary<string, object> set, List<string> missing, bool add = false)
        {
            List<string> lines = new List<string>(text.Split('\n'));
            string end = text.IndexOf("\r\n", StringComparison.Ordinal) >= 0 ? "\r" : "";
            foreach (KeyValuePair<string, object> k in set)
            {
                string section = "", key = k.Key;
                if (key.StartsWith("[")) { int e = key.IndexOf(']'); section = key.Substring(1, e - 1); key = key.Substring(e + 1).Trim(); }
                Regex line = new Regex("^(\\s*" + Regex.Escape(key) + "\\s*=[ \\t]*)[^\\r]*?(\\r?)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
                string now = "";
                bool found = false;
                int top = section.Length == 0 ? 0 : -1;
                for (int i = 0; i < lines.Count && !found; i++)
                {
                    string t = lines[i].Trim();
                    if (t.StartsWith("[") && t.EndsWith("]"))
                    {
                        now = t.Substring(1, t.Length - 2);
                        if (top < 0 && string.Equals(now, section, StringComparison.OrdinalIgnoreCase)) top = i + 1;
                        continue;
                    }
                    if (section.Length > 0 && !string.Equals(now, section, StringComparison.OrdinalIgnoreCase)) continue;
                    Match m = line.Match(lines[i]);
                    if (!m.Success) continue;
                    lines[i] = m.Groups[1].Value + k.Value + m.Groups[2].Value;
                    found = true;
                }
                if (found) continue;
                if (!add) { missing.Add(k.Key); continue; }
                if (top < 0)
                {
                    while (lines.Count > 0 && lines[lines.Count - 1].Trim().Length == 0) lines.RemoveAt(lines.Count - 1);
                    if (lines.Count > 0 && !lines[lines.Count - 1].EndsWith("\r")) lines[lines.Count - 1] += end;
                    lines.Add("[" + section + "]" + end);
                    lines.Add(key + " = " + k.Value + end);
                    lines.Add("");
                }
                else lines.Insert(top, key + " = " + k.Value + end);
            }
            return string.Join("\n", lines.ToArray());
        }

        // The same for a json file: "key": value, changed where it stands. The key has to be there exactly once.
        public static string SetJson(string text, Dictionary<string, object> set, List<string> missing)
        {
            foreach (KeyValuePair<string, object> k in set)
            {
                Regex r = new Regex("(\"" + Regex.Escape(k.Key) + "\"\\s*:\\s*)(\"[^\"\\\\]*\"|[^\\s,}\\]\"\\[{]+)", RegexOptions.CultureInvariant);
                if (r.Matches(text).Count != 1) { missing.Add(k.Key); continue; }
                string value = k.Value.ToString();
                text = r.Replace(text, delegate(Match m) { return m.Groups[1].Value + value; });
            }
            return text;
        }
    }

    // Named changes to a file with repeated keys (truekeys.ini): a whole line in a section becomes another one.
    public static class Lines
    {
        static string Bare(string line)     // without its note, single spaces
        {
            return Regex.Replace(Regex.Replace(line, @"(^|\s)#.*$", ""), @"\s+", " ").Trim();
        }

        public static string Change(string text, List<object> changes, List<string> wrong)
        {
            List<string> lines = new List<string>(text.Replace("\r\n", "\n").Split('\n'));
            foreach (object o in changes)
            {
                Dictionary<string, object> d = (Dictionary<string, object>)o;
                string section = Manifest.Str(d, "section"), was = Bare(Manifest.Str(d, "was")), becomes = Manifest.Str(d, "becomes");
                if (Manifest.Str(d, "why").Trim().Length == 0) { wrong.Add("no reason given for [" + section + "] " + was + " -> " + becomes); continue; }
                string now = "";
                int at = -1, hits = 0, end = section.Length == 0 ? 0 : -1;
                for (int i = 0; i < lines.Count; i++)
                {
                    string t = Bare(lines[i]);
                    if (t.StartsWith("[") && t.EndsWith("]")) { now = t.Substring(1, t.Length - 2); if (string.Equals(now, section, StringComparison.OrdinalIgnoreCase)) end = i + 1; continue; }
                    if (!string.Equals(now, section, StringComparison.OrdinalIgnoreCase)) continue;
                    if (t.Length > 0) end = i + 1;
                    if (was.Length > 0 && t == was) { at = i; hits++; }
                }
                if (was.Length == 0)
                {
                    if (end < 0) wrong.Add("no section [" + section + "]");
                    else lines.Insert(end, becomes);
                }
                else if (hits != 1) wrong.Add("[" + section + "] " + was + ": there " + hits + " times");
                else if (becomes.Length == 0) lines.RemoveAt(at);
                else lines[at] = becomes;
            }
            return string.Join("\r\n", lines.ToArray());
        }
    }

    public class CheckResult
    {
        public int Good;
        public List<string> Missing = new List<string>();
        public List<string> Changed = new List<string>();
        public List<string> Theirs = new List<string>();      // mods in another version that is not from us
        public List<string> Settings = new List<string>();
    }

    public class Setup
    {
        public const string ExtraFolder = "Complete Edition";

        readonly Manifest m;
        readonly string parts;
        readonly Dictionary<string, string> roots = new Dictionary<string, string>();
        public bool WithProgress;                                      // backup tool: also saves and progress
        public HashSet<string> Pick;                                   // names of the mods that are ticked; null = all of them
        public bool OverNewer;                                         // ... also over ones that are newer. Only after a plain yes
        public Action<string> Log = delegate(string s) { };
        public Action<int, string> Progress = delegate(int percent, string what) { };
        public Action<string> Step = delegate(string where) { };      // the self test breaks in here

        public Setup(Manifest manifest, string partsFolder, string vodka, string game) : this(manifest, partsFolder, vodka, game, null) { }

        // more: where saves and launcher are; only the self test gives other places than Windows does.
        public Setup(Manifest manifest, string partsFolder, string vodka, string game, Dictionary<string, string> more)
        {
            m = manifest;
            parts = Path.GetFullPath(partsFolder);
            roots["vodka"] = Clean(vodka);
            roots["game"] = Clean(game);
            roots["extra"] = Path.Combine(roots["vodka"], ExtraFolder);
            foreach (KeyValuePair<string, string> k in more ?? LocalRoots()) roots[k.Key] = Clean(k.Value);
        }

        public static Dictionary<string, string> LocalRoots()
        {
            Dictionary<string, string> d = new Dictionary<string, string>();
            d["saves"] = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "larp", "data");
            d["launcher"] = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "app.skuza.vodka");
            return d;
        }

        static string Clean(string folder)
        {
            string f = Path.GetFullPath(folder);
            if (f.Length <= 3) throw new InvalidDataException("Pick a folder, not a whole drive: " + f);
            return f.TrimEnd('\\', '/');
        }

        // The installer and the backup tool each have a folder and a mark of their own, and never undo what the other did.
        string Tool { get { return m.Local ? "backup" : "edition"; } }
        // Behind the mark of a run with a BACK line. The installers before 0.2.5 do not know that line and would leave the game without its own file: they refuse a mark they do not know.
        const string Since025 = "-0.2.5";
        string Own { get { return m.Local ? "_backups/Backup-Restore" : "_backups/Complete-Edition"; } }
        string OwnFolder { get { return Path.Combine(roots["vodka"], Own.Replace('/', Path.DirectorySeparatorChar)); } }
        string OtherFolder { get { return Path.Combine(roots["vodka"], "_backups", m.Local ? "Complete-Edition" : "Backup-Restore"); } }
        string OtherName { get { return m.Local ? "the Complete Edition installer" : "the backup tool (Put-Backup-Back.exe)"; } }

        string Target(string root, string path)
        {
            string r = roots[root];
            if (path.Length == 0) return r;
            string full = Path.GetFullPath(Path.Combine(r, path.Replace('/', Path.DirectorySeparatorChar)));
            if (!full.StartsWith(r + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Outside the folder: " + path);
            // a link on the way could lead anywhere
            for (string d = full; d.Length > r.Length; d = Path.GetDirectoryName(d))
                if ((File.Exists(d) || Directory.Exists(d)) && (File.GetAttributes(d) & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("This is a link to another place, so nothing goes through it: " + d);
            return full;
        }

        static bool Same(string a, string b) { return string.Equals(a, b, StringComparison.OrdinalIgnoreCase); }

        // What stands in the way. Empty = go.
        public List<string> Problems()
        {
            List<string> l = new List<string>();
            foreach (string r in Files.Running(m.Closed)) l.Add("Still running, close it first: " + r);
            if (!Directory.Exists(roots["vodka"])) l.Add("The VODKA folder does not exist: " + roots["vodka"]);
            else foreach (LinkItem x in m.Links)
                if (x.Needed && x.Look.Count > 0 && !IsThere(x)) l.Add(x.Name + " " + x.Version + " is not in that folder yet. Get it from its author first: \"Get the other mods\" opens the page.");
            if (!Directory.Exists(roots["game"])) l.Add("The game folder does not exist: " + roots["game"]);
            if (Same(roots["vodka"], roots["game"])) l.Add("VODKA and the game cannot be the same folder.");
            if (l.Count == 0) { l.AddRange(OtherFolders()); l.AddRange(OtherTool(false)); }
            return l;
        }

        bool Ticked(string mod) { return Pick == null || Pick.Contains(mod); }
        bool TickedId(string id)
        {
            ModInfo i = m.Mods.Find(delegate(ModInfo x) { return x.Id == id; });
            return i == null || Ticked(i.Name);
        }

        // Does this file say whether its mod is there? Settings stay behind when a mod goes, and licence texts do nothing.
        static bool Counts(FileItem f) { return f.Root != "extra" && !f.Keep && !f.Progress; }

        // Is it there? Where the game has a file of the same name, only if that one is kept beside it: else what stands there is the game's.
        bool IsIn(FileItem f) { return File.Exists(Target(f.Root, f.Path)) && (f.KeepAs.Length == 0 || File.Exists(Target(f.Root, f.KeepAs))); }

        // What this installer put in and did not take out again: root/path, and the sum it had.
        Dictionary<string, string> Ours()
        {
            Dictionary<string, string> l = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            List<string> runs = Runs();
            for (int i = runs.Count - 1; i >= 0; i--)      // the oldest first
            {
                if (!Finished(runs[i])) continue;
                foreach (string s in File.ReadAllLines(Path.Combine(runs[i], "journal.txt")))
                {
                    string[] c = s.Split('\t');
                    if (c[0] == "NEW" || c[0] == "OLD" || c[0] == "KEPT") l[c[1] + "/" + c[2]] = c[3];
                    else if (c[0] == "GONE" || c[0] == "BACK") l.Remove(c[1] + "/" + c[2]);
                }
            }
            return l;
        }

        // Every mod of the pack beside what is in the folders now.
        public List<ModState> States()
        {
            Dictionary<string, ModState> by = new Dictionary<string, ModState>();
            List<ModState> all = new List<ModState>();
            foreach (ModInfo i in m.Mods) { ModState s = new ModState(); s.Mod = i; by[i.Name] = s; all.Add(s); }
            Dictionary<string, string> ours = Ours();
            for (int i = 0; i < m.Files.Count; i++)
            {
                FileItem f = m.Files[i];
                if (i % 50 == 0) Progress(i * 100 / m.Files.Count, "Looking at " + f.Mod);
                ModState s;
                if (!Counts(f) || !by.TryGetValue(f.Mod, out s)) continue;
                string t = Target(f.Root, f.Path);
                if (!IsIn(f)) { s.Gone++; continue; }
                string sum = Files.Sha(t), put;
                if (!ours.TryGetValue(f.Entry, out put)) put = "";
                if (put == sum || put.Length > 0 && s.Mod.Id == "hustlecity") s.ByUs = true;
                if (sum == f.Sha) { s.Good++; continue; }
                s.Other++;
                if (s.Mod.Id != "hustlecity" && put != sum && !s.Mod.Was.Contains(sum)) s.Own++;
            }
            return all;
        }

        // The ticks to begin with: what is there already, or everything in a folder with nothing of the pack in it.
        public static HashSet<string> Usual(Manifest m, List<ModState> states)
        {
            List<string> ours = new List<string>(), all = new List<string>();
            bool any = false;
            foreach (ModState s in states)
            {
                if (s.There && s.Mod.Id == "hustlecity" || s.There && !s.Theirs) ours.Add(s.Mod.Name);
                if (s.Theirs) any = true; else all.Add(s.Mod.Name);
            }
            return With(m, states, ours.Count > 0 ? ours : any ? m.Mods.FindAll(delegate(ModInfo i) { return i.Id == "hustlecity"; }).ConvertAll(delegate(ModInfo i) { return i.Name; }) : all);
        }

        // These mods and what they do not run without, but for a mod that is there from somewhere else already.
        public static HashSet<string> With(Manifest m, List<ModState> states, IEnumerable<string> names)
        {
            HashSet<string> asked = new HashSet<string>(names), all = m.WithNeeds(asked);
            if (states != null) foreach (ModState s in states) if (s.Theirs && s.Gone == 0 && !asked.Contains(s.Mod.Name)) all.Remove(s.Mod.Name);
            return all;
        }

        public Plan MakePlan()
        {
            Plan p = new Plan();
            p.Problems.AddRange(MissingOriginals());
            HashSet<string> there = new HashSet<string>();
            for (int i = 0; i < m.Files.Count; i++)
            {
                FileItem f = m.Files[i];
                if (i % 50 == 0) Progress(i * 30 / m.Files.Count, "Looking at what is there");
                if (!Ticked(f.Mod) || f.Progress && !WithProgress) continue;
                string t = Target(f.Root, f.Path);
                if (Counts(f) && IsIn(f)) there.Add(f.Mod);
                if (Directory.Exists(t)) throw new IOException("A folder stands where a file has to go: " + t);
                if (File.Exists(t))
                {
                    if (new FileInfo(t).Length == f.Size && Files.Sha(t) == f.Sha) continue;
                    if (f.Keep && !m.Local) { Log("Your own settings stay: " + f.Path); continue; }
                    if (f.Progress && !OverNewer && IsNewer(f, t)) { Log("Newer than the backup, so it stays: " + f.Entry); continue; }
                }
                p.Put.Add(f);
                p.Bytes += f.Size;
            }
            foreach (PartInfo x in m.Parts)
            {
                if (!p.Put.Exists(delegate(FileItem f) { return f.Part == x.Name; })) continue;
                FileInfo f2 = new FileInfo(Path.Combine(parts, x.Name));
                if (!f2.Exists || f2.Length != x.Size || Files.Sha(f2.FullName) != x.Sha) p.Missing.Add(x);
            }
            foreach (FileItem f in p.Put)
            {
                List<string> l = there.Contains(f.Mod) ? p.Update : p.New;
                if (!l.Contains(f.Mod)) l.Add(f.Mod);
            }
            if (m.Local) return p;      // a backup is put back whole, with its own vise.ini
            if (TickedId("hustlecity"))
                foreach (string old in Leftovers()) { OutItem o = new OutItem(); o.Root = "vodka"; o.Path = old; o.Mod = "HustleCity"; p.Old.Add(o); }
            TakeOut(p);
            foreach (OutItem o in p.Out) if (!p.Away.Contains(o.Mod)) p.Away.Add(o.Mod);
            CheckNeeds(p);
            CountScripts(p);
            return p;
        }

        // A mod that is not ticked comes out if this installer put it in. One from somewhere else, or updated by the player since, is not ours to move. Its settings stay for the next time.
        void TakeOut(Plan p)
        {
            if (Pick == null) return;
            Dictionary<string, string> ours = Ours();
            HashSet<string> stay = new HashSet<string>();
            foreach (ModState s in States()) if (s.Theirs) stay.Add(s.Mod.Name);
            foreach (FileItem f in m.Files)
            {
                if (Ticked(f.Mod) || stay.Contains(f.Mod) || f.Keep || !ours.ContainsKey(f.Entry) || !File.Exists(Target(f.Root, f.Path))) continue;
                if (f.KeepAs.Length > 0 && !File.Exists(Target(f.Root, f.KeepAs)))
                {
                    Log("The game's own " + f.Path + " is not here as " + f.KeepAs + ", so ours stays. Verify the game's files in its launcher to get the game's back.");
                    continue;
                }
                OutItem o = new OutItem();
                o.Root = f.Root; o.Path = f.Path; o.Mod = f.Mod; o.KeepAs = f.KeepAs;
                p.Out.Add(o);
            }
            if (Outfitters() && p.Out.Exists(delegate(OutItem o) { return Same(o.Path, "mods/ViceHook.dll"); })) p.Problems.Add("Leonida Outfitters is still in and needs ViceHook. Tick ViceHook, or run Outfitters' own Uninstall.bat first, or car sales and payouts in the save pay far too much.");
        }

        bool Outfitters() { return File.Exists(Path.Combine(roots["vodka"], "mods", "WardrobeStudio.asi")) || Directory.Exists(Path.Combine(roots["game"], "pack", "wardrobe000")); }

        void CheckNeeds(Plan p)
        {
            if (Pick == null) return;
            foreach (ModInfo i in m.Mods)
                if (Ticked(i.Name))
                    foreach (string n in i.Needs)
                        if (!Ticked(n) && !StaysThere(n, p)) p.Problems.Add(i.Name + " does not run without " + n + ". Tick " + n + " too, or take the tick off " + i.Name + ".");
        }

        // Not ticked, but all of it is in the folder from somewhere else and stays.
        bool StaysThere(string mod, Plan p)
        {
            bool any = false;
            foreach (FileItem f in m.Files)
            {
                if (f.Mod != mod || !Counts(f)) continue;
                if (!File.Exists(Target(f.Root, f.Path)) || p.Out.Exists(delegate(OutItem o) { return o.Root == f.Root && o.Path == f.Path; })) return false;
                any = true;
            }
            return any;
        }

        string ViseIni()
        {
            return !File.Exists(Target("vodka", "vise.ini")) && File.Exists(Target("vodka", "scripts/vise.ini")) ? "scripts/vise.ini" : "vise.ini";
        }

        // Above max_scripts VISE loads none of the scripts at its start, the player's own included. So the number goes up with the scripts.
        // It counts the .luau files right in the scripts folder, without links and without files over its size limit.
        void CountScripts(Plan p)
        {
            string folder = Target("vodka", "scripts"), ini = Target("vodka", ViseIni());
            string settings = File.Exists(ini) ? File.ReadAllText(ini) : "";
            int size = Vise.MaxSource(settings);
            p.MaxScripts = Vise.MaxScripts(settings);

            HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (Directory.Exists(folder))
                foreach (FileInfo f in new DirectoryInfo(folder).GetFiles())
                    if (f.Extension == ".luau" && f.Length <= size && (f.Attributes & FileAttributes.ReparsePoint) == 0) names.Add(f.Name);
            foreach (List<OutItem> l in new List<OutItem>[] { p.Out, p.Old })
                foreach (OutItem o in l) if (o.Root == "vodka" && Same(Path.GetDirectoryName(o.Path), "scripts")) names.Remove(Path.GetFileName(o.Path));
            bool more = false;
            foreach (FileItem f in m.Files)
                if (Ticked(f.Mod) && f.Root == "vodka" && Same(Path.GetDirectoryName(f.Path), "scripts") && Path.GetExtension(f.Path) == ".luau" && f.Size <= size) { names.Add(Path.GetFileName(f.Path)); more = true; }
            p.Scripts = names.Count;
            if (!more || p.Scripts <= p.MaxScripts) return;
            if (p.Scripts > Vise.MostScripts)
                p.Problems.Add("Nothing was put in: there would be " + p.Scripts + " scripts, and VISE never takes more than " + Vise.MostScripts + ". Above that it loads none of them, yours included. Move at least " + (p.Scripts - Vise.MostScripts) + " scripts you do not need out of " + folder + ".");
            else p.NewMaxScripts = Math.Max(Vise.RoomFor, p.Scripts);
        }

        // A file of ours that stands in for one of the game's own: the game's must be there, in its place or kept beside it.
        List<string> MissingOriginals()
        {
            List<string> l = new List<string>();
            foreach (FileItem f in m.Files)
                if (f.KeepAs.Length > 0 && Ticked(f.Mod) && !File.Exists(Target(f.Root, f.Path)) && !File.Exists(Target(f.Root, f.KeepAs)))
                    l.Add("The game's own " + f.Path + " is missing (not there, not as " + f.KeepAs + "). Verify the game's files in its launcher first.");
            return l;
        }

        // The game's own file that ours stands in for, when it is still in ours' place: it is renamed to the kept name, not backed up.
        string Kept(FileItem f, bool had)
        {
            if (!had || f.KeepAs.Length == 0 || File.Exists(Target(f.Root, f.KeepAs))) return null;
            return Target(f.Root, f.KeepAs);
        }

        // An install belongs to the two folders it was made for.
        List<string> OtherFolders()
        {
            List<string> l = new List<string>();
            foreach (string run in Runs())
                foreach (string s in File.ReadAllLines(Path.Combine(run, "journal.txt")))
                {
                    string[] c = s.Split('\t');
                    if (c[0] == "TOOL" && c.Length > 1 && c[1] != Tool && c[1] != Tool + Since025) l.Add("This was put in by " + OtherName + ", not by this program: " + run);
                    if (c.Length < 3 || c[0] != "ROOT") continue;
                    if (!roots.ContainsKey(c[1]) || Same(roots[c[1]], c[2])) continue;
                    string t = "What is in this VODKA folder was put in together with another folder. Pick that one: " + c[2];
                    if (!l.Contains(t)) l.Add(t);
                }
            return l;
        }

        // What the other program put in after us has to go first, or old files would land on top of its work.
        List<string> OtherTool(bool undo)
        {
            List<string> l = new List<string>();
            List<string> theirs = RunsIn(OtherFolder), ours = Runs();
            foreach (string run in theirs)
                if (!Finished(run)) l.Add("An install by " + OtherName + " was cut off. Start that one first, it repairs it.");
            if (undo && theirs.Count > 0 && ours.Count > 0 && Number(theirs[0]) > Number(ours[0]))
                l.Add("Files were put in by " + OtherName + " after this. Undo that there first.");
            return l;
        }

        static int Number(string run)
        {
            int n;
            return int.TryParse(Path.GetFileName(run).Split('-')[0], out n) ? n : 0;
        }

        static bool Finished(string run)
        {
            string[] lines = File.ReadAllLines(Path.Combine(run, "journal.txt"));
            return lines.Length > 0 && lines[lines.Length - 1].StartsWith("DONE\t");
        }

        // Inside, every time is UTC (the manifest, the comparisons). What a person reads is the clock of this PC (one clock for all).
        static string When(string file) { return File.GetLastWriteTimeUtc(file).ToString("yyyy-MM-dd HH:mm:ss"); }
        static string Shown(string file) { return File.GetLastWriteTime(file).ToString("yyyy-MM-dd HH:mm"); }
        static string Shown(string utc, string none)
        {
            DateTime time;
            if (!DateTime.TryParseExact(utc, "yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal, out time)) return none;
            return time.ToLocalTime().ToString("yyyy-MM-dd HH:mm");
        }

        // Saves and progress that would go although they are newer than what comes: name, date now, date of the backup.
        public List<string> NewerProgress()
        {
            List<string> l = new List<string>();
            foreach (FileItem f in m.Files)
            {
                if (!f.Progress) continue;
                string t = Target(f.Root, f.Path);
                if (File.Exists(t) && IsNewer(f, t)) l.Add(f.Entry + "   now: " + Shown(t) + "   backup: " + Shown(f.Time, "unknown"));
            }
            return l;
        }

        static bool IsNewer(FileItem f, string t)
        {
            if (new FileInfo(t).Length == f.Size && Files.Sha(t) == f.Sha) return false;
            return f.Time.Length == 0 || string.CompareOrdinal(When(t), f.Time) > 0;
        }

        // Saves and progress that were written after the backup was put back: undoing would put older ones there.
        public List<string> PlayedSince()
        {
            List<string> l = new List<string>();
            foreach (string run in Runs())
                foreach (string s in File.ReadAllLines(Path.Combine(run, "journal.txt")))
                {
                    string[] c = s.Split('\t');
                    if (c.Length < 5 || c[4] != "P") continue;
                    string t = Target(c[1], c[2]);
                    if (!File.Exists(t) || Files.Sha(t) == c[3]) continue;
                    string b = BackupOf(run, c[1], c[2]);
                    l.Add(c[1] + "/" + c[2] + "   now: " + Shown(t) + "   before: " + (File.Exists(b) ? Shown(b) : "none"));
                }
            return l;
        }

        // The old limit of Windows. Said before anything is copied.
        void CheckLengths(List<FileItem> todo)
        {
            List<string> l = new List<string>();
            foreach (FileItem f in todo)
            {
                string p = f.Path.Replace('/', Path.DirectorySeparatorChar);
                int most = Math.Max(roots[f.Root].Length + 1 + p.Length, OwnFolder.Length + "/000001-20260101-000000/changed/".Length + f.Root.Length + 1 + p.Length) + Files.Half.Length;
                if (most >= 248) l.Add(f.Entry);
            }
            if (l.Count > 0) throw new PathTooLongException("These paths get too long for Windows. Use a VODKA folder with a shorter path:\r\n" + string.Join("\r\n", l.ToArray()));
        }

        // Worth knowing, does not stop anything.
        public List<string> Notes()
        {
            List<string> l = Needs();
            string exe = Path.Combine(roots["game"], m.GameExe);
            if (!File.Exists(exe)) l.Add("No " + m.GameExe + " in the game folder. Fine for a test, else pick the folder that holds it.");
            else if (Files.PeTimestamp(exe) != m.GameExeTimestamp) l.Add("This is not game build " + m.GameBuild + ". Many of the mods only work with that one.");
            if (!HasDotNet10()) l.Add(".NET 10 Desktop Runtime (x64) was not found. The subwoofer needs it.");
            return l;
        }

        public static bool HasDotNet10()
        {
            string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "dotnet", "shared", "Microsoft.WindowsDesktop.App");
            return Directory.Exists(d) && Directory.GetDirectories(d, "10.*").Length > 0;
        }

        string PlaceOf(string s)
        {
            int i = s.IndexOf('/');
            return Path.Combine(roots[s.Substring(0, i)], s.Substring(i + 1).Replace('/', Path.DirectorySeparatorChar));
        }

        public bool IsThere(LinkItem l)
        {
            foreach (string s in l.Look)
            {
                string p = PlaceOf(s);
                if (File.Exists(p) || Directory.Exists(p)) return true;
            }
            return false;
        }

        public LinkState Look(LinkItem l)
        {
            LinkState r = new LinkState();
            r.Unknown = l.Look.Count == 0;
            r.There = IsThere(l);
            if (!r.There)
            {
                if (l.Needed && !r.Unknown) r.Told.Add(l.Name + " " + l.Version + " is missing. Nothing of this works without it. Get it from its author: " + l.Url);
                return r;
            }
            List<string> gone = new List<string>();
            foreach (string s in l.Parts) if (!File.Exists(PlaceOf(s))) gone.Add(s.Substring(s.IndexOf('/') + 1).Replace('/', '\\'));
            if (gone.Count > 0)
            {
                r.Whole = false;
                r.Told.Add(l.Name + " is not whole. Missing: " + string.Join(", ", gone.ToArray()) + ". If your antivirus took a file away, leave it there and ask the author of " + l.Name + ": we cannot tell whether it is a false alarm.");
            }
            if (l.VersionIn.Length > 0)
            {
                try { r.Version = Manifest.Str(Manifest.Json(File.ReadAllText(PlaceOf(l.VersionIn))), "version"); }
                catch (Exception e) { if (!(e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is InvalidOperationException || e is InvalidCastException)) throw; }
                if (r.Version.Length == 0) r.Told.Add("Which version of " + l.Name + " this is cannot be seen. This edition was put together with " + l.Version + ".");
                else if (r.Version != l.Version) r.Told.Add(l.Name + " " + r.Version + " is there. This edition was put together with " + l.Version + "; we have not tried " + r.Version + ".");
            }
            foreach (string[] c in l.Clash) if (File.Exists(PlaceOf(c[0]))) r.Told.Add(c[1]);
            return r;
        }

        // About the mods nothing works without: what is missing, not whole, another version, in the way. Empty = all good.
        public List<string> Needs()
        {
            List<string> l = new List<string>();
            foreach (LinkItem x in m.Links) if (x.Needed) l.AddRange(Look(x).Told);
            return l;
        }

        // Can the game be played with this? The needed mods are there and whole; another version is no obstacle.
        public bool Playable()
        {
            foreach (LinkItem x in m.Links)
            {
                if (!x.Needed) continue;
                LinkState s = Look(x);
                if (!s.Unknown && !(s.There && s.Whole)) return false;
            }
            return true;
        }

        static void Free(string folder, long need)
        {
            DriveInfo d = new DriveInfo(Path.GetPathRoot(folder));
            if (d.AvailableFreeSpace < need) throw new IOException("Not enough space on " + d.Name + " It takes " + (need >> 20) + " MB.");
        }

        static void Stop(List<string> bad)
        {
            if (bad.Count > 0) throw new InvalidOperationException(string.Join("\r\n", bad.ToArray()));
        }

        // Returns how many files went in. Everything is unpacked and checked before the first file in the folders moves.
        public int Install()
        {
            Stop(Problems());
            FinishBroken();
            Plan plan = MakePlan();
            Stop(plan.Problems);
            Stop(plan.PartProblems());
            List<FileItem> todo = plan.Put;
            if (plan.Nothing) { Log("Everything is in place already."); return 0; }
            CheckLengths(todo);
            long need = plan.Bytes + (200L << 20);
            Dictionary<string, long> others = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
            foreach (FileItem f in todo)
            {
                string drive = Path.GetPathRoot(roots[f.Root]);
                if (Same(drive, Path.GetPathRoot(roots["vodka"]))) continue;
                long n;
                others.TryGetValue(drive, out n);
                others[drive] = n + f.Size;
                string there = Target(f.Root, f.Path);
                if (File.Exists(there)) need += new FileInfo(there).Length;     // the old one is kept on VODKA's drive
            }
            Free(roots["vodka"], need);
            foreach (KeyValuePair<string, long> k in others) Free(k.Key, k.Value + (50L << 20));

            string run = NewRun();
            string stage = Path.Combine(run, "new");
            try
            {
                Unpack(todo, stage, plan.Bytes);
                if (plan.NewMaxScripts > 0) todo.Add(MoreScripts(plan, stage));
            }
            catch { Directory.Delete(run, true); throw; }
            List<OutItem> gone = new List<OutItem>(plan.Old);
            gone.AddRange(plan.Out);
            PutAll(todo, run, stage, gone);
            if (plan.Old.Count > 0) Log(plan.Old.Count + " files of an older HustleCity moved out of the way, to " + Path.Combine(run, "before"));
            if (plan.Out.Count > 0) Log(plan.Out.Count + " files of mods that are not ticked taken out, to " + Path.Combine(run, "before"));
            return todo.Count + gone.Count;
        }

        // vise.ini with room for all the scripts. It goes in like every other file: the old one is kept, Uninstall puts it back.
        FileItem MoreScripts(Plan plan, string stage)
        {
            FileItem f = new FileItem();
            f.Root = "vodka"; f.Path = ViseIni(); f.Mod = "VISE";
            string t = Target(f.Root, f.Path), s = Path.Combine(stage, f.Entry.Replace('/', Path.DirectorySeparatorChar));
            bool there = File.Exists(t);
            Directory.CreateDirectory(Path.GetDirectoryName(s));
            File.WriteAllText(s, Vise.WithMaxScripts(there ? File.ReadAllText(t) : "", plan.NewMaxScripts), new UTF8Encoding(there && HasMark(t)));
            f.Sha = Files.Sha(s);
            Log("VISE was set to take " + plan.MaxScripts + " scripts, and there are " + plan.Scripts + " now. Above its number it loads none at all, so max_scripts in " + f.Path + " is " + plan.NewMaxScripts + " now.");
            return f;
        }

        // Files of an older HustleCity that this version no longer has. Left beside the new ones, the game loads both and the phone apps stop opening.
        // Only the exact paths of the list, only names of our own, and never a file this pack puts in.
        public List<string> Leftovers()
        {
            List<string> found = new List<string>();
            foreach (string p in m.Gone)
                if (Manifest.OursByName(p) && File.Exists(Target("vodka", p))) found.Add(p);
            return found;
        }

        // What stands in the VODKA folder before an install, in words for the player. "" = no HustleCity there.
        public string Found()
        {
            string config = Target("vodka", "scripts/lib/hc_config.luau"), old = Target("vodka", "scripts/hc_config.luau");
            string build = "";
            foreach (string f in new string[] { config, old })
                if (build.Length == 0 && File.Exists(f))
                {
                    System.Text.RegularExpressions.Match x = System.Text.RegularExpressions.Regex.Match(File.ReadAllText(f), "build\\s*=\\s*\"([0-9][0-9A-Za-z.\\-]*)\"");
                    if (x.Success) build = x.Groups[1].Value;
                }
            int left = Leftovers().Count;
            bool there = build.Length > 0 || left > 0 || File.Exists(Target("vodka", "scripts/hc_app.luau")) || File.Exists(Target("vodka", "scripts/hc_wheel.luau"));
            if (!there) return "";
            bool byUs = Runs().Count > 0;
            string text = "HustleCity" + (build.Length > 0 ? " " + build : "") + " is in this VODKA folder already" + (byUs ? "." : ", and this installer did not put it there.");
            if (left > 0) text += " " + left + " of its files are from an older version and this one no longer has them. Left in place they stop the phone apps from opening, so they are moved to " + Own + " in your VODKA folder (nothing is deleted, and Uninstall puts them back).";
            return text + " Your progress and your own settings stay.";
        }

        // Our own small changes to mods that came from their authors: what each of these files would become. A file that is not the known version stays as it is.
        public Dictionary<ChangeItem, string> Changes()
        {
            Dictionary<ChangeItem, string> l = new Dictionary<ChangeItem, string>();
            foreach (ChangeItem c in m.Changes)
            {
                string t = Target("vodka", c.Path);
                if (!File.Exists(t)) { Log(c.Mod + ": not there"); continue; }
                string was = File.ReadAllText(t), now;
                if (c.Patch != null)
                {
                    if (Files.ShaText(was.TrimStart('\uFEFF').Replace("\r\n", "\n")) == Manifest.Str(c.Patch, "to")) { Log(c.Mod + ": already in"); continue; }
                    now = Change.Patch(was, c.Patch);
                    if (now == null) { Log(c.Mod + ": another version, or changed by somebody. Left as it is"); continue; }
                }
                else
                {
                    List<string> missing = new List<string>();
                    now = c.Path.EndsWith(".json", StringComparison.OrdinalIgnoreCase) ? Change.SetJson(was, c.Set, missing) : Change.Set(was, c.Set, missing, c.Add);
                    if (missing.Count > 0) { Log(c.Mod + ": its settings file does not know " + string.Join(", ", missing.ToArray()) + ". Left as it is"); continue; }
                    if (now == was) { Log(c.Mod + ": already in"); continue; }
                }
                l[c] = now;
            }
            return l;
        }

        public int AddChanges()
        {
            Stop(Problems());
            FinishBroken();
            Dictionary<ChangeItem, string> wanted = Changes();
            if (wanted.Count == 0) return 0;
            string run = NewRun();
            string stage = Path.Combine(run, "new");
            List<FileItem> todo = new List<FileItem>();
            foreach (KeyValuePair<ChangeItem, string> k in wanted)
            {
                string t = Target("vodka", k.Key.Path);
                FileItem f = new FileItem();
                f.Root = "vodka";
                f.Path = k.Key.Path;
                f.Mod = k.Key.Mod;
                string s = Path.Combine(stage, f.Entry.Replace('/', Path.DirectorySeparatorChar));
                Directory.CreateDirectory(Path.GetDirectoryName(s));
                File.WriteAllText(s, k.Value, new UTF8Encoding(k.Key.Patch == null && HasMark(t)));
                f.Sha = Files.Sha(s);
                todo.Add(f);
                Log(k.Key.Mod + ": " + k.Key.What);
            }
            try { CheckLengths(todo); }
            catch { Directory.Delete(run, true); throw; }
            PutAll(todo, run, stage, new List<OutItem>());
            return todo.Count;
        }

        static bool HasMark(string file)
        {
            using (FileStream s = File.OpenRead(file)) return s.ReadByte() == 0xEF && s.ReadByte() == 0xBB && s.ReadByte() == 0xBF;
        }

        // Numbered through both programs, so that the order does not hang on the clock.
        string NewRun()
        {
            int last = 0;
            foreach (string folder in new string[] { OwnFolder, OtherFolder })
                if (Directory.Exists(folder))
                    foreach (string d in Directory.GetDirectories(folder)) last = Math.Max(last, Number(d));
            string run = Path.Combine(OwnFolder, (last + 1).ToString("D6") + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            Target("vodka", Own);
            Directory.CreateDirectory(Path.Combine(run, "new"));
            return run;
        }

        void PutAll(List<FileItem> todo, string run, string stage, List<OutItem> gone)
        {
            string journal = Path.Combine(run, "journal.txt");
            try
            {
                bool[] had = WriteJournal(todo, journal, gone);
                for (int i = 0; i < todo.Count; i++)
                {
                    if (i % 20 == 0) Progress(75 + i * 25 / todo.Count, "Putting in " + todo[i].Path);
                    PutIn(todo[i], had[i], run, stage);
                }
                foreach (OutItem o in gone)
                {
                    string t = Target(o.Root, o.Path);
                    Step("gone");
                    File.SetAttributes(t, FileAttributes.Normal);
                    Files.Move(t, BackupOf(run, o.Root, o.Path));
                    if (o.KeepAs.Length == 0) continue;
                    Step("back");
                    Files.Move(Target(o.Root, o.KeepAs), t);      // the game's own file gets its name back
                }
                using (StreamWriter j = new StreamWriter(new FileStream(journal, FileMode.Append, FileAccess.Write), new UTF8Encoding(false)))
                    j.WriteLine("DONE\t\t\t");
            }
            catch (Exception e)
            {
                Log("Stopped: " + e.Message + " Putting everything back.");
                if (File.Exists(journal)) Undo(run);
                throw;
            }
            try { Directory.Delete(stage, true); } catch (IOException) { }   // only empty folders are left in it
            Log(todo.Count + " files put in. What was there before: " + run);
            Progress(100, "Done");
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
                using (ZipArchive z = ZipFile.OpenRead(Path.Combine(parts, k.Key)))
                {
                    Dictionary<string, ZipArchiveEntry> entries = new Dictionary<string, ZipArchiveEntry>();
                    foreach (ZipArchiveEntry x in z.Entries) entries[x.FullName] = x;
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
                        {
                            sha = Files.CopySha(a, b);
                            b.Flush(true);
                        }
                        DateTime time;
                        if (DateTime.TryParseExact(f.Time, "yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal, out time)) File.SetLastWriteTimeUtc(t, time);
                        if (sha != f.Sha) throw new InvalidDataException("Damaged: " + f.Entry);
                        done += f.Size;
                        Progress(30 + (int)(done * 45 / Math.Max(1, bytes)), "Unpacking " + f.Mod);
                    }
                }
        }

        // The whole journal is on the disk before the first file moves, so a power cut can always be undone.
        bool[] WriteJournal(List<FileItem> todo, string journal, List<OutItem> gone)
        {
            bool[] had = new bool[todo.Count];
            Dictionary<string, bool> planned = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            using (FileStream s = new FileStream(journal, FileMode.CreateNew, FileAccess.Write))
            using (StreamWriter j = new StreamWriter(s, new UTF8Encoding(false)))
            {
                j.WriteLine("TOOL\t" + Tool + (gone.Exists(delegate(OutItem o) { return o.KeepAs.Length > 0; }) ? Since025 : "") + "\t\t");
                foreach (string k in new string[] { "vodka", "game", "saves", "launcher" })
                    if (roots.ContainsKey(k) && (m.Local || k == "vodka" || k == "game")) j.WriteLine("ROOT\t" + k + "\t" + roots[k] + "\t");
                for (int i = 0; i < todo.Count; i++)
                {
                    FileItem f = todo[i];
                    string t = Target(f.Root, f.Path);
                    string r = roots[f.Root];
                    Stack<string> make = new Stack<string>();
                    for (string d = Path.GetDirectoryName(t); d.Length >= r.Length && !Directory.Exists(d) && !planned.ContainsKey(d); d = Path.GetDirectoryName(d)) make.Push(d);
                    while (make.Count > 0)
                    {
                        string d = make.Pop();
                        planned[d] = true;
                        j.WriteLine("DIR\t" + f.Root + "\t" + (d.Length > r.Length ? d.Substring(r.Length + 1).Replace('\\', '/') : "") + "\t");
                    }
                    had[i] = File.Exists(t);
                    bool kept = Kept(f, had[i]) != null;
                    j.WriteLine((kept ? "KEPT" : had[i] ? "OLD" : "NEW") + "\t" + f.Root + "\t" + f.Path + "\t" + f.Sha + (kept ? "\t" + f.KeepAs : f.Progress ? "\tP" : ""));
                }
                foreach (OutItem o in gone) j.WriteLine((o.KeepAs.Length > 0 ? "BACK" : "GONE") + "\t" + o.Root + "\t" + o.Path + "\t" + Files.Sha(Target(o.Root, o.Path)) + (o.KeepAs.Length > 0 ? "\t" + o.KeepAs : ""));
                j.Flush();
                s.Flush(true);
            }
            return had;
        }

        void PutIn(FileItem f, bool had, string run, string stage)
        {
            string t = Target(f.Root, f.Path);
            Step("before");
            if (had)
            {
                File.SetAttributes(t, FileAttributes.Normal);
                string kept = Kept(f, had);
                Files.Move(t, kept != null ? kept : BackupOf(run, f.Root, f.Path));
                Step("between");
            }
            Files.Move(Path.Combine(stage, f.Entry.Replace('/', Path.DirectorySeparatorChar)), t);
            Step("after");
        }

        static string BackupOf(string run, string root, string path)
        {
            return Path.Combine(run, "before", root, path.Replace('/', Path.DirectorySeparatorChar));
        }

        // The installs that are in now, the newest first.
        List<string> Runs() { return RunsIn(OwnFolder); }

        static List<string> RunsIn(string folder)
        {
            List<string> l = new List<string>();
            if (Directory.Exists(folder))
                foreach (string d in Directory.GetDirectories(folder))
                    if (File.Exists(Path.Combine(d, "journal.txt"))) l.Add(d);
            l.Sort(StringComparer.Ordinal);
            l.Reverse();
            return l;
        }

        // An install that a power cut broke off: back to before. Happens at the next Install or Uninstall.
        void FinishBroken()
        {
            if (Directory.Exists(OwnFolder))
                foreach (string d in Directory.GetDirectories(OwnFolder))
                    if (!File.Exists(Path.Combine(d, "journal.txt")) && Directory.Exists(Path.Combine(d, "new"))) Directory.Delete(Path.Combine(d, "new"), true);
            foreach (string run in Runs())
            {
                if (Finished(run)) continue;
                Log("An earlier install was cut off. Putting that back first.");
                Undo(run);
            }
        }

        // An install was broken off: what is in the folders now is half of it, so no list and no plan is made from that.
        public bool CutOff() { return Runs().Exists(delegate(string run) { return !Finished(run); }); }

        public void Mend()
        {
            List<string> l = new List<string>();
            foreach (string r in Files.Running(m.Closed)) l.Add("Still running, close it first: " + r);
            l.AddRange(OtherFolders());
            Stop(l);
            FinishBroken();
        }

        public List<string> UninstallProblems()
        {
            List<string> l = new List<string>();
            foreach (string r in Files.Running(m.Closed)) l.Add("Still running, close it first: " + r);
            List<string> runs = Runs();
            if (runs.Count == 0) l.Add("This program has put nothing into that folder.");
            l.AddRange(OtherFolders());
            l.AddRange(OtherTool(true));
            bool loaderGoes = false;
            foreach (string run in runs)
                foreach (string s in File.ReadAllLines(Path.Combine(run, "journal.txt")))
                    if (s.StartsWith("NEW\tvodka\tmods/ViceHook.dll\t", StringComparison.OrdinalIgnoreCase)) loaderGoes = true;
            if (loaderGoes && Outfitters()) l.Add("Leonida Outfitters is still in. Run its own Uninstall.bat first, or car sales and payouts in the save pay far too much.");
            return l;
        }

        public int Uninstall()
        {
            Stop(UninstallProblems());
            int n = 0;
            List<string> runs = Runs();
            List<string> theirs = RunsIn(OtherFolder);
            HashSet<string> leave = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < runs.Count; i++)
            {
                if (theirs.Count > 0 && Number(theirs[0]) > Number(runs[i]))
                {
                    Log("There is more to take out, but files were put in between by " + OtherName + ". Undo that there, then run this again.");
                    break;
                }
                Progress(i * 100 / runs.Count, "Taking out " + Path.GetFileName(runs[i]));
                n += Undo(runs[i], leave);     // stops here when a file is locked: an older install must not be undone over a newer one
            }
            Progress(100, "Done");
            return n;
        }

        // Backwards through one journal. A file that cannot be moved is left for the next time; all the others go on.
        int Undo(string run) { return Undo(run, new HashSet<string>()); }

        // leave: what the player put where a file of ours had been taken out. No older run touches it.
        int Undo(string run, HashSet<string> leave)
        {
            string journal = Path.Combine(run, "journal.txt");
            string[] lines = File.ReadAllLines(journal);
            List<string> stuck = new List<string>();
            int n = 0;
            for (int i = lines.Length - 1; i >= 0; i--)
            {
                string[] c = lines[i].Split('\t');
                if (c.Length < 4 || c[0] == "DONE" || c[0] == "ROOT" || c[0] == "TOOL") continue;
                try
                {
                    if (UndoLine(run, c, leave)) n++;
                }
                catch (IOException e) { stuck.Add(c[2] + ": " + e.Message); }
                catch (UnauthorizedAccessException e) { stuck.Add(c[2] + ": " + e.Message); }
            }
            if (stuck.Count > 0)
                throw new IOException(stuck.Count + " files could not be put back. Close whatever uses them and run this again:\r\n" + string.Join("\r\n", stuck.ToArray()));
            string done = Path.Combine(run, "undone.txt");
            if (File.Exists(done)) File.Delete(done);
            File.Move(journal, done);
            string stage = Path.Combine(run, "new");
            if (Directory.Exists(stage)) Directory.Delete(stage, true);
            return n;
        }

        bool UndoLine(string run, string[] c, HashSet<string> leave)
        {
            string t = Target(c[1], c[2]), entry = c[1] + "/" + c[2];
            if (leave.Contains(entry)) return false;
            if (c[0] == "DIR")
            {
                if (Directory.Exists(t) && Directory.GetFileSystemEntries(t).Length == 0) Directory.Delete(t);
                return false;
            }
            Step("undo");
            if (File.Exists(t + Files.Half)) File.Delete(t + Files.Half);
            string b = c[0] == "KEPT" ? Target(c[1], c[4]) : BackupOf(run, c[1], c[2]);
            if (c[0] == "BACK")
            {
                // ours was taken out and the game's own file got its name back: the game's is kept under the other name again, ours returns
                string kept = Target(c[1], c[4]);
                if (File.Exists(kept + Files.Half)) File.Delete(kept + Files.Half);
                if (!File.Exists(b)) return false;
                if (File.Exists(t) && File.Exists(kept)) { Log("Something new stands at " + c[2] + ", so ours stays in " + b); leave.Add(entry); return false; }
                if (File.Exists(t)) Files.Move(t, kept);
                Step("undo");
                Files.Move(b, t);
                return true;
            }
            if (c[0] == "GONE")
            {
                // an old file that was moved out of the way: it goes back where it was, unless something stands there now
                if (!File.Exists(b)) return false;
                if (File.Exists(t)) { Log("Something new stands at " + c[2] + ", so the old one stays in " + b); leave.Add(entry); return false; }
                Files.Move(b, t);
                return true;
            }
            if (c[0] == "OLD" && !File.Exists(b)) return false;     // had not moved yet, or is back already
            if (c[0] == "KEPT" && !File.Exists(b))
            {
                // the game's own file is not kept beside ours: ours stays, so the game keeps a working file
                if (File.Exists(t) && Files.Sha(t) == c[3]) Log("The game's own " + c[2] + " is not here as " + c[4] + ", so ours stays. Verify the game's files in its launcher to get the game's back.");
                return false;
            }
            if (File.Exists(t))
            {
                File.SetAttributes(t, FileAttributes.Normal);
                if (Files.Sha(t) == c[3]) File.Delete(t);
                else if (c.Length > 4 && c[4] == "P" && !OverNewer)
                {
                    Log("Written since the backup was put back, so it stays: " + c[2] + (c[0] == "OLD" ? ". The one from before: " + b : ""));
                    return false;
                }
                else
                {
                    // changed since, by you or by the game: set aside, never thrown away
                    string a = Path.Combine(run, "changed", c[1], c[2].Replace('/', Path.DirectorySeparatorChar));
                    while (File.Exists(a)) a += ".1";
                    Files.Move(t, a);
                    Log("Changed since the install, kept in " + a);
                }
            }
            if (c[0] == "OLD" || c[0] == "KEPT") Files.Move(b, t);
            return true;
        }

        // When nobody says which mods: those that are there or that this installer put in, or the whole pack if there are none.
        public CheckResult Check()
        {
            CheckResult r = new CheckResult();
            HashSet<string> mods = Pick;
            if (m.Mods.Count > 0)
            {
                HashSet<string> there = new HashSet<string>(), theirs = new HashSet<string>();
                Dictionary<string, string> ours = Ours();
                foreach (ModState s in States())
                {
                    bool put = m.Files.Exists(delegate(FileItem f) { return f.Mod == s.Mod.Name && Counts(f) && ours.ContainsKey(f.Entry); });
                    if (s.Theirs && !put) { theirs.Add(s.Mod.Name); if (mods == null || mods.Contains(s.Mod.Name)) r.Theirs.Add(s.Mod.Name); }
                    else if (s.There || put) there.Add(s.Mod.Name);
                }
                if (mods == null) mods = there.Count + theirs.Count > 0 ? there : m.WithNeeds(m.Mods.ConvertAll(delegate(ModInfo x) { return x.Name; }));
                else { mods = new HashSet<string>(mods); mods.ExceptWith(theirs); }
            }
            for (int i = 0; i < m.Files.Count; i++)
            {
                FileItem f = m.Files[i];
                if (i % 20 == 0) Progress(i * 100 / m.Files.Count, "Checking " + f.Mod);
                if (mods != null && !mods.Contains(f.Mod)) continue;
                string t = Target(f.Root, f.Path);
                if (!File.Exists(t)) r.Missing.Add(f.Entry);
                else if (new FileInfo(t).Length == f.Size && Files.Sha(t) == f.Sha) r.Good++;
                else if (f.Keep || f.Progress) r.Settings.Add(f.Entry);
                else r.Changed.Add(f.Entry);
            }
            Progress(100, "Done");
            return r;
        }
    }

    public class Release
    {
        public string Tag = "", Version = "", Page = "";
        public Dictionary<string, string> Assets = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);   // file name -> where it is downloaded
    }

    // How the updater reaches the net. The self test puts made-up answers here, so every rule below is tested without a connection.
    public interface INet
    {
        string Text(string url);                 // a small text
        void File(string url, string file, Action<long> got);      // a download, written to this new file; got: bytes so far
    }

    // The update check. It asks GitHub's public list of this repo's releases and nothing else, sends nothing about the player or the PC,
    // and downloads only after a yes. What it downloads is compared with the release's SHA256SUMS.txt before it is started.
    public static class Updater
    {
        public const string Api = "https://api.github.com/repositories/";

        // "0.2.3-no-snow" -> "no-snow". A version without a kind never updates: we would not know which one to offer.
        public static string Kind(string version)
        {
            if (version.EndsWith("-no-snow", StringComparison.Ordinal)) return "no-snow";
            if (version.EndsWith("-snow", StringComparison.Ordinal)) return "snow";
            return "";
        }

        public static string Number(string version)
        {
            string k = Kind(version);
            return k.Length > 0 ? version.Substring(0, version.Length - k.Length - 1) : version;
        }

        // Numbers between dots, compared as numbers: 0.2.10 is newer than 0.2.9, 0.2.1.1 newer than 0.2.1. Not a number: an InvalidDataException.
        public static int Compare(string a, string b)
        {
            string[] x = a.Split('.'), y = b.Split('.');
            for (int i = 0; i < Math.Max(x.Length, y.Length); i++)
            {
                long p = i < x.Length ? Part(x[i], a) : 0, q = i < y.Length ? Part(y[i], b) : 0;
                if (p != q) return p < q ? -1 : 1;
            }
            return 0;
        }

        static long Part(string s, string whole)
        {
            if (!Regex.IsMatch(s, "^[0-9]{1,9}$")) throw new InvalidDataException("Not a version number: " + whole);
            return long.Parse(s);
        }

        // Only github.com and GitHub's own download hosts, only https. A redirect anywhere else is refused.
        public static bool Allowed(string url)
        {
            Uri u;
            if (!Uri.TryCreate(url, UriKind.Absolute, out u) || u.Scheme != "https" || u.UserInfo.Length > 0 || !u.IsDefaultPort) return false;
            string h = u.Host.ToLowerInvariant();
            return h == "github.com" || h == "api.github.com" || h.EndsWith(".githubusercontent.com", StringComparison.Ordinal);
        }

        // The newest published release of this kind in GitHub's answer. Drafts, pre-releases and tags of another form are not looked at.
        public static Release Newest(string json, string repo, string kind, string exactly = null)
        {
            JavaScriptSerializer js = new JavaScriptSerializer();
            js.MaxJsonLength = 1 << 26;
            object[] all = js.DeserializeObject(json) as object[];
            if (all == null) throw new InvalidDataException("GitHub's answer is not a list of releases.");
            Release best = null;
            foreach (object o in all)
            {
                Dictionary<string, object> d = o as Dictionary<string, object>;
                if (d == null || Flag(d, "draft") || Flag(d, "prerelease")) continue;
                string tag = d.ContainsKey("tag_name") ? d["tag_name"] as string : null;
                if (tag == null) continue;
                Match x = Regex.Match(tag, "^v([0-9]{1,9}(\\.[0-9]{1,9}){1,4})-(no-snow|snow)$");
                if (!x.Success || x.Groups[3].Value != kind) continue;
                if (exactly != null && x.Groups[1].Value != exactly) continue;
                if (best != null && Compare(x.Groups[1].Value, best.Version) <= 0) continue;
                Release r = new Release();
                r.Tag = tag;
                r.Version = x.Groups[1].Value;
                string page = d.ContainsKey("html_url") ? d["html_url"] as string : null;
                if (page != null && page.StartsWith("https://github.com/", StringComparison.Ordinal) && Allowed(page)) r.Page = page;      // only shown to the player, never opened by us
                // the addresses are built here from the repo's number and the file's number: nothing in GitHub's answer can point the download elsewhere
                object[] assets = d.ContainsKey("assets") ? d["assets"] as object[] : null;
                if (assets != null)
                    foreach (object a in assets)
                    {
                        Dictionary<string, object> ad = a as Dictionary<string, object>;
                        string name = ad != null && ad.ContainsKey("name") ? ad["name"] as string : null;
                        string id = ad != null && ad.ContainsKey("id") && (ad["id"] is int || ad["id"] is long) ? Convert.ToInt64(ad["id"]).ToString() : "";
                        if (name != null && Regex.IsMatch(id, "^[0-9]{1,18}$") && Regex.IsMatch(name, "^[A-Za-z0-9][A-Za-z0-9._-]{0,120}$")) r.Assets[name] = Api + repo + "/releases/assets/" + id;
                    }
                best = r;
            }
            return best;
        }

        static bool Flag(Dictionary<string, object> d, string key) { return d.ContainsKey(key) && d[key] is bool && (bool)d[key]; }

        // null = nothing newer. Throws when GitHub cannot be reached or answers something else: the caller says so in plain words and goes on.
        public static Release Newer(Manifest m, INet net)
        {
            string kind = Kind(m.Version);
            if (m.Updates.Length == 0 || kind.Length == 0) return null;
            Release r = Newest(net.Text(Api + m.Updates + "/releases?per_page=30"), m.Updates, kind);
            return r != null && Compare(r.Version, Number(m.Version)) > 0 ? r : null;
        }

        // Downloads the new installer into a new folder and compares it with the release's SHA256SUMS.txt. Returns the new exe.
        // Its parts it gets itself, and only those it needs. Not the file it should be: it is taken away again and nothing is started.
        public static string Download(Release r, string kind, string into, INet net, Action<int, string> progress)
        {
            string exe = "HustleCity-Complete-Edition-" + kind + ".exe", sum = null;
            if (!r.Assets.ContainsKey("SHA256SUMS.txt")) throw new InvalidDataException("The release " + r.Tag + " has no SHA256SUMS.txt, so its files cannot be checked. Nothing was downloaded.");
            foreach (string line in net.Text(r.Assets["SHA256SUMS.txt"]).Split('\n'))
            {
                Match x = Regex.Match(line.Trim(), "^([0-9a-fA-F]{64})\\s+\\*?(\\S+)$");
                if (x.Success && string.Equals(x.Groups[2].Value, exe, StringComparison.OrdinalIgnoreCase)) sum = x.Groups[1].Value.ToLowerInvariant();
            }
            if (!r.Assets.ContainsKey(exe) || sum == null) throw new InvalidDataException(exe + " is not in the release " + r.Tag + " or not in its SHA256SUMS.txt. Nothing was downloaded.");
            if (Directory.Exists(into) && Directory.GetFileSystemEntries(into).Length > 0) throw new IOException("There is a folder with this name already: " + into + ". Move it away or start the installer that is in it.");
            Directory.CreateDirectory(into);
            string file = Path.Combine(into, exe);
            try
            {
                if (progress != null) progress(0, "Downloading " + exe);
                net.File(r.Assets[exe], file, null);
                if (Files.Sha(file) != sum) throw new InvalidDataException(exe + " is not the file that SHA256SUMS.txt of " + r.Tag + " names. It was not started and is deleted again.");
            }
            catch
            {
                if (File.Exists(file)) File.Delete(file);
                if (Directory.GetFileSystemEntries(into).Length == 0) Directory.Delete(into);
                throw;
            }
            return file;
        }

        // The part files of this very version that are not beside the installer. What comes must be the file the list built into this program names.
        public static void GetParts(Manifest m, List<PartInfo> want, string into, INet net, Action<int, string> progress)
        {
            string kind = Kind(m.Version);
            if (m.Updates.Length == 0 || kind.Length == 0) throw new InvalidOperationException("This installer does not know where its part files are. Get them from the page it came from.");
            Release r = Newest(net.Text(Api + m.Updates + "/releases?per_page=30"), m.Updates, kind, Number(m.Version));
            if (r == null) throw new InvalidDataException("GitHub has no release " + m.Version + " any more. Get the newest installer: Check for updates.");
            foreach (PartInfo p in want) if (!r.Assets.ContainsKey(p.Name)) throw new InvalidDataException(p.Name + " is not in the release " + r.Tag + ".");
            long all = 1, done = 0;
            foreach (PartInfo p in want) all += p.Size;
            foreach (PartInfo p in want)
            {
                string file = Path.Combine(into, p.Name), half = file + Files.Half;
                if (File.Exists(half)) File.Delete(half);      // our own, from a download that was cut off
                try
                {
                    net.File(r.Assets[p.Name], half, delegate(long n) { if (progress != null) progress((int)((done + Math.Min(n, p.Size)) * 100 / all), "Downloading " + p.Name + ", " + ((done + n) >> 20) + " of " + (all >> 20) + " MB"); });
                    if (new FileInfo(half).Length != p.Size || Files.Sha(half) != p.Sha) throw new InvalidDataException(p.Name + " did not arrive as it should. It is deleted again; click Install to try once more.");
                    if (File.Exists(file)) File.Delete(file);      // the same part, not complete
                    File.Move(half, file);
                }
                catch { if (File.Exists(half)) File.Delete(half); throw; }
                done += p.Size;
            }
        }
    }

    // The real net: plain HTTPS requests with Windows' own classes. Every address, and every redirect, must pass Updater.Allowed.
    public class GitHubNet : INet
    {
        System.Net.HttpWebResponse Open(string url)
        {
            System.Net.ServicePointManager.SecurityProtocol |= (System.Net.SecurityProtocolType)3072;      // TLS 1.2, which .NET 4 does not switch on by itself
            for (int hop = 0; hop < 6; hop++)
            {
                if (!Updater.Allowed(url)) throw new IOException("Not an address of GitHub, so it is not opened: " + url);
                System.Net.HttpWebRequest q = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(url);
                q.Method = "GET";
                q.AllowAutoRedirect = false;
                q.UserAgent = "HustleCity-Complete-Edition-installer";
                q.Accept = url.IndexOf("/releases/assets/", StringComparison.Ordinal) > 0 ? "application/octet-stream" : url.StartsWith(Updater.Api, StringComparison.Ordinal) ? "application/vnd.github+json" : "*/*";
                q.Timeout = 15000;
                q.ReadWriteTimeout = 30000;
                System.Net.HttpWebResponse a;
                try { a = (System.Net.HttpWebResponse)q.GetResponse(); }
                catch (System.Net.WebException e)
                {
                    System.Net.HttpWebResponse bad = e.Response as System.Net.HttpWebResponse;
                    string told = bad != null ? "GitHub answered " + (int)bad.StatusCode + "." : "GitHub could not be reached (" + e.Status + ").";
                    if (bad != null) bad.Close();
                    throw new IOException(told);
                }
                int code = (int)a.StatusCode;
                if (code == 200) return a;
                string next = a.Headers["Location"];
                a.Close();
                if ((code == 301 || code == 302 || code == 303 || code == 307 || code == 308) && !string.IsNullOrEmpty(next)) { url = new Uri(new Uri(url), next).AbsoluteUri; continue; }
                throw new IOException("GitHub answered " + code + ".");
            }
            throw new IOException("Too many redirects.");
        }

        public string Text(string url)
        {
            using (System.Net.HttpWebResponse a = Open(url))
            using (Stream s = a.GetResponseStream())
            using (MemoryStream to = new MemoryStream())
            {
                byte[] buffer = new byte[65536];
                int n;
                while ((n = s.Read(buffer, 0, buffer.Length)) > 0)
                {
                    to.Write(buffer, 0, n);
                    if (to.Length > (8 << 20)) throw new IOException("GitHub's answer is too long.");
                }
                return new UTF8Encoding(false).GetString(to.ToArray());
            }
        }

        public void File(string url, string file, Action<long> got)
        {
            using (System.Net.HttpWebResponse a = Open(url))
            using (Stream s = a.GetResponseStream())
            using (FileStream to = new FileStream(file, FileMode.CreateNew, FileAccess.Write))
            {
                byte[] buffer = new byte[1 << 20];
                int n;
                DateTime said = DateTime.MinValue;
                while ((n = s.Read(buffer, 0, buffer.Length)) > 0)
                {
                    to.Write(buffer, 0, n);
                    if (got != null && (DateTime.UtcNow - said).TotalMilliseconds > 200) { said = DateTime.UtcNow; got(to.Length); }
                    if (to.Length > (4L << 30)) throw new IOException("The download is larger than any file of ours.");
                }
            }
        }
    }
}
