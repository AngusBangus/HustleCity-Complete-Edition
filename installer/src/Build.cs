// Only for the two build scripts: picks the files, looks for personal things, packs. Reads the folders, writes only to the output.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

namespace CompleteEdition
{
    public class Builder
    {
        const long PartLimit = 1800000000L;      // before packing
        const long PartHard = 1900000000L;       // GitHub takes files under 2 GB

        public Manifest M = new Manifest();
        public Dictionary<string, string> Source = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);   // entry -> real file
        public List<string> Problems = new List<string>();       // stop the build
        public SortedDictionary<string, long> LeftOut = new SortedDictionary<string, long>();
        public List<string> Found = new List<string>();          // personal things
        public SortedDictionary<string, string> SourceCode = new SortedDictionary<string, string>();   // GPL: name in sources.zip -> real file
        public List<string> Told = new List<string>();           // what the builder decided, for the reader

        // The same rules stand in tests/test_lists.py. Change both.
        public static Regex Pattern(string p)
        {
            string head = "^";
            if (p.StartsWith("/")) p = p.Substring(1);
            else if (p.IndexOf('/') < 0) head = "^(?:.*/)?";
            StringBuilder b = new StringBuilder(head);
            for (int i = 0; i < p.Length; i++)
            {
                if (p[i] != '*') { b.Append(Regex.Escape(p[i].ToString())); continue; }
                if (i + 1 < p.Length && p[i + 1] == '*')
                {
                    i++;
                    if (i + 1 < p.Length && p[i + 1] == '/') { i++; b.Append("(?:.*/)?"); }
                    else b.Append(".*");
                }
                else b.Append("[^/]*");
            }
            return new Regex(b.Append("$").ToString(), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }

        static List<Regex> Patterns(Dictionary<string, object> d, string key)
        {
            List<Regex> l = new List<Regex>();
            foreach (object o in Manifest.Many(d, key)) l.Add(Pattern((string)o));
            return l;
        }

        static bool Any(List<Regex> l, string path)
        {
            foreach (Regex r in l) if (r.IsMatch(path)) return true;
            return false;
        }

        FileItem Add(string root, string path, string real, string mod)
        {
            Manifest.CheckPath(root, path, M.Local);
            FileItem f = new FileItem();
            f.Root = root;
            f.Path = path;
            f.Mod = mod;
            f.Size = new FileInfo(real).Length;
            if (Source.ContainsKey(f.Entry))
            {
                if (Files.Sha(Source[f.Entry]) != Files.Sha(real)) Problems.Add("Two mods bring a different " + f.Entry + " (the second: " + mod + ")");
                return null;
            }
            Source.Add(f.Entry, real);
            M.Files.Add(f);
            return f;
        }

        void Sort() { M.Files.Sort(delegate(FileItem a, FileItem b) { return string.CompareOrdinal(a.Entry, b.Entry); }); }

        // Paths with / below a folder. Links to other places are named, never followed.
        List<string> Walk(string folder, List<Regex> skipFolders)
        {
            List<string> l = new List<string>();
            Stack<string> todo = new Stack<string>();
            todo.Push("");
            while (todo.Count > 0)
            {
                string rel = todo.Pop();
                string dir = rel.Length == 0 ? folder : folder + "\\" + rel.Replace('/', '\\');
                if (dir.Length >= 240) { Problems.Add("This path is too long for Windows, nothing in it can be copied: " + dir); continue; }
                foreach (string f in Directory.GetFiles(dir))
                {
                    if ((File.GetAttributes(f) & FileAttributes.ReparsePoint) != 0) { Problems.Add("A link to another place: " + f); continue; }
                    l.Add((rel.Length == 0 ? "" : rel + "/") + Path.GetFileName(f));
                }
                foreach (string d in Directory.GetDirectories(dir))
                {
                    string r = (rel.Length == 0 ? "" : rel + "/") + Path.GetFileName(d);
                    if (Any(skipFolders, r + "/")) continue;
                    if ((File.GetAttributes(d) & FileAttributes.ReparsePoint) != 0) { Problems.Add("A link to another place: " + d); continue; }
                    todo.Push(r);
                }
            }
            return l;
        }

        // ---- the local backup: everything, but for what local-backup/backup.json names ----

        public void PlanLocal(string rulesJson, Dictionary<string, string> roots)
        {
            Dictionary<string, object> rules = Manifest.Json(rulesJson);
            M.ReadHead(rules);
            M.Local = true;
            foreach (object o in Manifest.Many(rules, "roots"))
            {
                Dictionary<string, object> r = (Dictionary<string, object>)o;
                string root = Manifest.Str(r, "root");
                string folder = roots[root];
                if (!Directory.Exists(folder)) { Told.Add("Not there, so not in the backup: " + folder); continue; }
                List<Regex> only = Patterns(r, "only"), progress = Patterns(r, "progress"), skip = Patterns(r, "skipFolders");
                foreach (string path in Walk(folder, skip))
                {
                    if (only.Count > 0 && !Any(only, path)) continue;
                    string real = Path.Combine(folder, path.Replace('/', '\\'));
                    string why = null;
                    foreach (object n in Manifest.Many(r, "never"))
                    {
                        Dictionary<string, object> d = (Dictionary<string, object>)n;
                        if (Any(Patterns(d, "files"), path)) { why = Manifest.Str(d, "why"); break; }
                    }
                    if (why != null)
                    {
                        long sum;
                        LeftOut.TryGetValue(why, out sum);
                        LeftOut[why] = sum + new FileInfo(real).Length;
                        continue;
                    }
                    FileItem f = Add(root, path, real, root);
                    if (f == null) continue;
                    f.Progress = Any(progress, path);
                    f.Time = File.GetLastWriteTimeUtc(real).ToString("yyyy-MM-dd HH:mm:ss");
                }
            }
            Sort();
        }

        // ---- the public pack: only what pack.json allows, and only as its author published it ----

        // originals: one unpacked download for each mod, originals\<id>. A file goes in when it is byte for byte in there,
        // or when pack.json names it as changed by us. So nothing of the PC it is built on can slip in.
        // leaveOut: mods that are linked this time instead of packed. notIn: mods that this version does not have at all, neither packed nor linked
        // (the controller version: Truekeys). What links.json says only because of such a mod ('onlyWith') is not said then.
        public void PlanPublic(string packJson, string linksJson, string vodka, string game, string originals, string edition, string ours, string temp, string[] leaveOut, string[] notIn)
        {
            Dictionary<string, object> pack = Manifest.Json(packJson);
            M.ReadHead(pack);
            foreach (object o in Manifest.Many(Manifest.Json(linksJson), "links")) M.Links.Add(Manifest.ReadLink(Without((Dictionary<string, object>)o, notIn)));
            List<Regex> never = Patterns(pack, "never"), nothing = new List<Regex>();
            Dictionary<string, List<string>> all = new Dictionary<string, List<string>>();
            all["vodka"] = Walk(vodka, Patterns(pack, "skipFolders"));
            all["game"] = new List<string>();
            foreach (string f in Directory.GetFiles(game)) all["game"].Add(Path.GetFileName(f));     // only the top: the rest is the game

            foreach (object o in Manifest.Many(pack, "mods"))
            {
                Dictionary<string, object> mod = (Dictionary<string, object>)o;
                string id = Manifest.Str(mod, "id"), name = Manifest.Str(mod, "name"), licence = Manifest.Str(mod, "licence");
                if (Array.IndexOf(notIn, id) >= 0)
                {
                    if (Array.IndexOf(leaveOut, id) >= 0) Problems.Add(name + ": this version is without it, so it cannot be linked as well");
                    object kept;
                    if (mod.TryGetValue("keep", out kept))
                        foreach (KeyValuePair<string, object> k in (Dictionary<string, object>)kept)
                        {
                            LeftOutItem x = new LeftOutItem();
                            x.Mod = name; x.Root = "game"; x.File = (string)k.Value; x.For = k.Key.TrimStart('/');
                            Manifest.CheckPath(x.Root, x.File, false);
                            M.NotIn.Add(x);
                        }
                    Told.Add(name + ": not in this version, neither packed nor linked");
                    continue;
                }
                if (Array.IndexOf(leaveOut, id) >= 0)
                {
                    LinkItem l = Manifest.ReadLink(mod);
                    l.Settings = "";      // in pack.json 'settings' is a list of files, not a sentence for the player
                    M.Links.Add(l);
                    foreach (object x in Manifest.Many(mod, "settings"))
                    {
                        Dictionary<string, object> d = (Dictionary<string, object>)x;
                        if (Manifest.Str(d, "root").Length == 0 || Manifest.Str(d, "root") == "vodka") OurValues(name, Manifest.Str(d, "path"), Values(d));
                    }
                    Told.Add(name + ": not packed this time, linked instead");
                    continue;
                }
                string home = id == "hustlecity" ? edition : Path.Combine(originals, id);
                if (!Directory.Exists(home)) { Problems.Add(name + ": its own download is not there: " + home); continue; }
                // sum and name together: a leftover that a mod wrote on this PC can have the same bytes as a file of its author under another name
                Dictionary<string, bool> known = new Dictionary<string, bool>();
                List<string> theirs = Walk(home, nothing);
                foreach (string p in theirs) known[Files.Sha(Path.Combine(home, p.Replace('/', '\\'))) + Path.GetFileName(p).ToLowerInvariant()] = true;

                int took = 0;
                if (id == "hustlecity")
                {
                    List<Regex> without = new List<Regex>();
                    foreach (object x in Manifest.Many(mod, "without")) without.AddRange(Patterns((Dictionary<string, object>)x, "files"));
                    foreach (string p in theirs)
                        if (p.StartsWith("files/", StringComparison.Ordinal) && Any(without, p.Substring(6))) Told.Add(name + ": " + p.Substring(6) + " stays out");
                        else if (p.StartsWith("files/", StringComparison.Ordinal)) { Add("vodka", p.Substring(6), Edited(mod, p.Substring(6), Path.Combine(home, p.Replace('/', '\\')), temp), name); took++; }
                        else if (p.StartsWith("licenses/", StringComparison.Ordinal) || p == "CREDITS.txt" || p == "LICENSE.txt" || p == "KEYS.txt") Add("extra", "licenses/HustleCity/" + Path.GetFileName(p), Path.Combine(home, p.Replace('/', '\\')), name);
                }
                List<Regex> changed = Patterns(mod, "changed"), either = Patterns(mod, "ifTheirs");
                object kv;
                Dictionary<string, object> keep = mod.TryGetValue("keep", out kv) ? (Dictionary<string, object>)kv : new Dictionary<string, object>();
                List<string> set = new List<string>();
                foreach (object x in Manifest.Many(mod, "settings")) set.Add(Manifest.Str((Dictionary<string, object>)x, "path").ToLowerInvariant());
                foreach (string root in new string[] { "vodka", "game" })
                {
                    List<Regex> files = Patterns(mod, root == "vodka" ? "files" : "gameFiles");
                    foreach (string p in all[root])
                    {
                        bool must = Any(files, p), ch = Any(changed, p);
                        if (!must && !ch && !(root == "vodka" && Any(either, p))) continue;
                        if (Any(never, p) || set.Contains(p.ToLowerInvariant())) continue;
                        string real = Path.Combine(root == "vodka" ? vodka : game, p.Replace('/', '\\'));
                        bool same = known.ContainsKey(Files.Sha(real) + Path.GetFileName(p).ToLowerInvariant());
                        if (!same && !ch)
                        {
                            if (must) Problems.Add(name + ": " + p + " is not in its author's download, and pack.json does not call it changed by us");
                            continue;
                        }
                        if (!same) Told.Add(name + ": " + p + " goes in changed by us");
                        FileItem f = Add(root, p, same ? real : Edited(mod, p, real, temp), name);
                        foreach (string k in keep.Keys)
                            if (f != null && k.TrimStart('/') == p) { f.KeepAs = (string)keep[k]; Manifest.CheckPath(root, f.KeepAs, M.Local); }
                        took++;
                    }
                }
                foreach (object x in Manifest.Many(mod, "settings")) if (Settings((Dictionary<string, object>)x, name, home, theirs, temp, ours)) took++;
                foreach (object x in Manifest.Many(mod, "ours"))
                {
                    Dictionary<string, object> d = (Dictionary<string, object>)x;
                    FileItem f = Add("vodka", Manifest.Str(d, "path"), Path.Combine(ours, Manifest.Str(d, "file")), name);
                    if (f != null) f.Keep = true;
                }
                if (took == 0) Problems.Add(name + ": none of its files found");

                // The licence text: the file pack.json names (licenceFile), else the shortest LICENSE / COPYING path in the download.
                string text = null, wanted = Manifest.Str(mod, "licenceFile");
                foreach (string p in theirs)
                    if (wanted.Length > 0 ? p.Equals(wanted, StringComparison.OrdinalIgnoreCase)
                        : Regex.IsMatch(Path.GetFileName(p), "^(licen[cs]e|copying)([._-].*)?$", RegexOptions.IgnoreCase) && (text == null || p.Length < text.Length)) text = p;
                if (text != null && id != "hustlecity")
                {
                    // the text itself has to be the licence pack.json names: a mod can change its licence with a new version
                    string says = Manifest.Str(mod, "licenceSays"), head = File.ReadAllText(Path.Combine(home, text.Replace('/', '\\'))).TrimStart('\uFEFF', ' ', '\r', '\n', '\t');
                    if (says.Length == 0) says = licence == "MIT" ? "MIT License" : licence.StartsWith("AGPL-3.0") ? "GNU AFFERO GENERAL PUBLIC LICENSE" : licence.StartsWith("GPL-3.0") ? "GNU GENERAL PUBLIC LICENSE" : "";
                    if (says.Length == 0) Problems.Add(name + ": pack.json does not say how the text of its licence begins (licenceSays)");
                    else if (!head.StartsWith(says, StringComparison.OrdinalIgnoreCase)) Problems.Add(name + ": " + text + " does not begin with \"" + says + "\", so it is not " + licence + ". Read it before this is packed");
                }
                if (text == null) Problems.Add(name + ": no licence text in its download. " + licence + " asks for it");
                else if (id != "hustlecity") Add("extra", "licenses/" + id + "/" + Path.GetFileName(text), Path.Combine(home, text.Replace('/', '\\')), name);

                // Texts that have to go along beside the licence: other people's work inside the mod.
                foreach (object x in Manifest.Many(mod, "notices"))
                {
                    string n = null;
                    foreach (string p in theirs)
                        if (p.Equals((string)x, StringComparison.OrdinalIgnoreCase) || p.EndsWith("/" + (string)x, StringComparison.OrdinalIgnoreCase)) n = p;
                    if (n == null) Problems.Add(name + ": " + x + " is not in its download, and has to go along");
                    else Add("extra", "licenses/" + id + "/" + ((string)x).Replace('/', '-'), Path.Combine(home, n.Replace('/', '\\')), name);
                }

                // The source by its exact name, with the files in it that show it is the right one.
                bool gpl = licence.IndexOf("GPL", StringComparison.Ordinal) >= 0 && !Manifest.Yes(mod, "isItsOwnSource");
                string source = Manifest.Str(mod, "source");
                if (gpl && source.Length == 0) Problems.Add(name + ": pack.json names no source, and " + licence + " asks for it");
                if (source.Length > 0)
                {
                    string z = Path.Combine(originals, "source", source);
                    if (!File.Exists(z)) Problems.Add(name + ": " + licence + " needs the source beside it: " + z);
                    else
                    {
                        List<string> inside = new List<string>();
                        using (ZipArchive a = ZipFile.OpenRead(z)) foreach (ZipArchiveEntry e in a.Entries) inside.Add("/" + e.FullName.Replace('\\', '/'));
                        bool all_there = true;
                        foreach (object x in Manifest.Many(mod, "sourceHas"))
                            if (!inside.Exists(delegate(string e) { return e.EndsWith("/" + (string)x, StringComparison.OrdinalIgnoreCase); })) { Problems.Add(name + ": " + source + " has no " + x + ", so it is not the source of this version"); all_there = false; }
                        if (all_there) SourceCode[source] = z;
                    }
                }
            }
            foreach (string s in leaveOut)
                if (packJson.IndexOf("\"id\": \"" + s + "\"", StringComparison.Ordinal) < 0) Problems.Add("Nothing is called " + s + " in pack.json");
            foreach (string s in notIn)
                if (packJson.IndexOf("\"id\": \"" + s + "\"", StringComparison.Ordinal) < 0) Problems.Add("Nothing is called " + s + " in pack.json");
            foreach (object o in Manifest.Many(pack, "notOurs")) StayOut((Dictionary<string, object>)o);
            Sort();
        }

        // A link as this version says it: a sentence of its settings, or a clash, that is there only because of a mod this version is without goes out.
        Dictionary<string, object> Without(Dictionary<string, object> link, string[] without)
        {
            object v;
            Dictionary<string, object> l = new Dictionary<string, object>(link);
            if (link.TryGetValue("onlyWith", out v))
                foreach (KeyValuePair<string, object> k in (Dictionary<string, object>)v)
                {
                    string all = Manifest.Str(l, "settings"), part = (string)k.Value;
                    int at = all.IndexOf(part, StringComparison.Ordinal);
                    if (at < 0 || all.IndexOf(part, at + 1, StringComparison.Ordinal) >= 0) Problems.Add(Manifest.Str(link, "name") + ": links.json, onlyWith: not exactly once in its settings: " + part);
                    else if (Array.IndexOf(without, k.Key) >= 0) l["settings"] = all.Remove(at, part.Length).Trim();
                }
            List<object> clash = new List<object>();
            foreach (object o in Manifest.Many(link, "clash"))
                if (Array.IndexOf(without, Manifest.Str((Dictionary<string, object>)o, "onlyWith")) < 0) clash.Add(o);
            l["clash"] = clash;
            return l;
        }

        // What must not be in anything that is handed out, wherever it would come from: our own release, a mod, a source zip.
        void StayOut(Dictionary<string, object> d)
        {
            List<Regex> files = Patterns(d, "files");
            string what = Manifest.Str(d, "what");
            foreach (FileItem f in M.Files) if (Any(files, f.Path)) Problems.Add(what + " is not handed out by us: " + f.Entry + " (" + f.Mod + ")");
            foreach (KeyValuePair<string, string> k in SourceCode)
                using (ZipArchive z = ZipFile.OpenRead(k.Value))
                    foreach (ZipArchiveEntry e in z.Entries)
                        if (Any(files, e.FullName.Replace('\\', '/'))) Problems.Add(what + " is not handed out by us: " + k.Key + "/" + e.FullName);
        }

        // Our own files and the ones we changed: a text that is different in this edition. 'is' has to be there exactly once,
        // 'like' (a pattern, for a text that must not be repeated in pack.json) exactly 'times' times.
        static string Edited(Dictionary<string, object> mod, string path, string real, string temp)
        {
            string text = null;
            foreach (object o in Manifest.Many(mod, "edit"))
            {
                Dictionary<string, object> d = (Dictionary<string, object>)o;
                if (Manifest.Str(d, "path") != path) continue;
                if (text == null) text = File.ReadAllText(real);
                string like = Manifest.Str(d, "like");
                if (like.Length > 0)
                {
                    int found = Regex.Matches(text, like).Count;
                    if (found == 0 || found.ToString() != Manifest.Str(d, "times")) throw new InvalidDataException("pack.json, edit: there " + found + " times, not " + Manifest.Str(d, "times") + ", in " + path + ": " + like);
                    text = Regex.Replace(text, like, Manifest.Str(d, "becomes").Replace("$", "$$"));
                    continue;
                }
                string a = Manifest.Str(d, "is");
                int at = text.IndexOf(a, StringComparison.Ordinal);
                if (at < 0 || text.IndexOf(a, at + 1, StringComparison.Ordinal) >= 0) throw new InvalidDataException("pack.json, edit: not there exactly once in " + path + ": " + a);
                text = text.Replace(a, Manifest.Str(d, "becomes"));
            }
            return text == null ? real : Temp(temp, path, text);
        }

        static string Temp(string temp, string path, string text)
        {
            string t = Path.Combine(temp, "made", path.Replace('/', '\\'));
            Directory.CreateDirectory(Path.GetDirectoryName(t));
            File.WriteAllText(t, text, new UTF8Encoding(false));
            return t;
        }

        // The author's own settings file with our few values in it. Never the one from the game folder.
        // True = the author's file is there (a fault in our changes is a Problem of its own, not "none of its files found").
        bool Settings(Dictionary<string, object> d, string name, string home, List<string> theirs, string temp, string ours)
        {
            string path = Manifest.Str(d, "path"), found = null;
            foreach (string p in theirs)
                if (string.Equals(Path.GetFileName(p), Path.GetFileName(path), StringComparison.OrdinalIgnoreCase))
                {
                    if (found != null && Files.Sha(Path.Combine(home, p.Replace('/', '\\'))) != Files.Sha(Path.Combine(home, found.Replace('/', '\\')))) { Problems.Add(name + ": two different " + path + " in its download"); return true; }
                    found = p;
                }
            Dictionary<string, object> set = Values(d);
            if (found == null)
            {
                Told.Add(name + ": no " + path + " in its download, so the mod writes its own" + (set.Count > 0 ? ". Our values go in with 'Add our small changes'" : ""));
                OurValues(name, path, set);
                return false;
            }
            List<string> missing = new List<string>();
            string text = Change.Set(File.ReadAllText(Path.Combine(home, found.Replace('/', '\\'))), set, missing);
            if (missing.Count > 0) { Problems.Add(name + ": " + path + " does not know " + string.Join(", ", missing.ToArray())); return true; }
            string named = Manifest.Str(d, "lines");
            if (named.Length > 0)
            {
                string file = Path.Combine(ours, named);
                if (!File.Exists(file)) { Problems.Add(name + ": our changes to " + path + " are not written down yet: " + file + " (name_changes.py makes a draft)"); return true; }
                List<string> wrong = new List<string>();
                text = Lines.Change(text, Manifest.Many(Manifest.Json(File.ReadAllText(file)), "changes"), wrong);
                foreach (string w in wrong) Problems.Add(name + ": " + named + ": " + w);
                if (wrong.Count > 0) return true;
            }
            string add = Manifest.Str(d, "add");
            if (add.Length > 0) text = text.TrimEnd() + "\r\n" + add.Replace("\n", "\r\n") + "\r\n";
            FileItem f = Add(Manifest.Str(d, "root").Length > 0 ? Manifest.Str(d, "root") : "vodka", path, Temp(temp, path, text), name);
            if (f != null) f.Keep = true;
            return true;
        }

        static Dictionary<string, object> Values(Dictionary<string, object> d)
        {
            object v;
            return d.TryGetValue("set", out v) ? (Dictionary<string, object>)v : new Dictionary<string, object>();
        }

        // Our values for a settings file that we do not pack: they go in with 'Add our small changes', once the mod's own file is there.
        void OurValues(string name, string path, Dictionary<string, object> set)
        {
            if (set.Count == 0) return;
            ChangeItem c = new ChangeItem();
            c.Mod = name; c.Path = path; c.What = "our settings"; c.Set = set;
            M.Changes.Add(c);
        }

        // What we change in mods that are only linked. A patch file that is not there is left out, and said.
        public void AddChanges(string changesJson, string[] patchFolders)
        {
            foreach (object o in Manifest.Many(Manifest.Json(changesJson), "changes"))
            {
                Dictionary<string, object> d = (Dictionary<string, object>)o;
                ChangeItem c = Manifest.ReadChange(d);
                string file = Manifest.Str(d, "patchFile");
                if (file.Length > 0)
                {
                    foreach (string folder in patchFolders)
                        if (File.Exists(Path.Combine(folder, file))) { c.Patch = Manifest.Json(File.ReadAllText(Path.Combine(folder, file))); break; }
                    if (c.Patch == null) { Told.Add(c.Mod + ": no patch made, so our change is left out (" + c.What + ")"); continue; }
                    if (Manifest.Many(c.Patch, "put").Count == 0) { Problems.Add(c.Mod + ": " + file + " is not a patch of make_patch.py"); continue; }
                }
                M.Changes.Add(c);
            }
        }

        // ---- personal things ----

        // what it is, the pattern, words of which one must be there first (saves time), letters as they are
        static readonly string[][] Secrets = new string[][]
        {
            new string[] { "GitHub token", @"\b(gh[pousr]_[A-Za-z0-9]{30,}|github_pat_[A-Za-z0-9_]{30,})", "ghp_,gho_,ghu_,ghs_,ghr_,github_pat_" },
            new string[] { "AWS key", @"\bAKIA[0-9A-Z]{16}\b", "akia" },
            new string[] { "private key", @"-----BEGIN (RSA |EC |OPENSSH |DSA |ENCRYPTED )?PRIVATE KEY-----\s+[A-Za-z0-9+/=]{20}", "private key" },
            new string[] { "signed token", @"\beyJ[A-Za-z0-9_\-]{15,}\.[A-Za-z0-9_\-]{15,}\.[A-Za-z0-9_\-]{10,}", "eyj" },
            new string[] { "Discord webhook", @"(?i)discord(app)?\.com/api/webhooks/\d+/", "webhooks" },
            new string[] { "login value", @"(?i)((refresh|access|auth|session|bearer|id|client|api|user)[_\- ]?token|\btoken|client[_\- ]?(id|secret)|api[_\- ]?key|sp_dc|sp_key|passwo?r?d|passwd|secret)[""']?\s*[:=]\s*[""']?(?=[^\s""']*\d)[A-Za-z0-9_\-\.\/+=~]{16,}", "token,client,api,sp_dc,sp_key,passw,secret" },
            new string[] { "bearer", @"(?i)\bbearer\s+(?=[^\s""']*\d)[A-Za-z0-9_\-\.\/+=~]{16,}", "bearer" }
        };
        // a short password in a settings file
        static readonly Regex Short = new Regex(@"^\s*[""']?(\w*password|passwd|pwd|\w*secret)[""']?\s*[:=]\s*[""']?[^\s""',;]{4,}", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Multiline);
        static readonly Regex IsSettings = new Regex(@"\.(ini|json|toml|cfg|conf|xml|yaml|yml|env|txt)$", RegexOptions.IgnoreCase);

        // names: Windows name, PC name, first names, e-mails. They are given when it builds and never written down.
        public void Scan(string[] names, string[] allowed, Action<int> progress)
        {
            List<Regex> whole = new List<Regex>(), raw = new List<Regex>(), allow = new List<Regex>(), secrets = new List<Regex>();
            List<string> bytes = new List<string>();
            foreach (string a in allowed) allow.Add(Pattern(a));
            foreach (string[] s in Secrets) secrets.Add(new Regex(s[1], RegexOptions.CultureInvariant));
            foreach (string n in names)
            {
                if (n == null || n.Trim().Length < 3) continue;
                string low = n.Trim().ToLowerInvariant();
                whole.Add(new Regex("(?<![a-z0-9])" + Regex.Escape(low) + "(?![a-z0-9])", RegexOptions.CultureInvariant));
                if (low.Length >= 5)     // in a program, shorter ones turn up by chance
                {
                    raw.Add(whole[whole.Count - 1]);
                    raw.Add(new Regex("(?<![a-z0-9]\\x00)" + Regex.Escape(Wide(low)) + "(?![a-z0-9]\\x00)", RegexOptions.CultureInvariant));
                }
                foreach (string sep in new string[] { "\\", "/", "\\\\" }) { bytes.Add("users" + sep + low); bytes.Add(Wide("users" + sep + low)); }
                if (low.IndexOf('@') > 0) { bytes.Add(low); bytes.Add(Wide(low)); }
            }
            for (int i = 0; i < M.Files.Count; i++)
            {
                FileItem f = M.Files[i];
                progress(i * 100 / M.Files.Count);
                foreach (Regex r in whole) if (r.IsMatch(f.Path.ToLowerInvariant())) Found.Add(f.Entry + ": a personal name in the file's own name");
                if (Any(allow, f.Path)) continue;
                using (FileStream s = File.OpenRead(Source[f.Entry])) ScanStream(f.Entry, s, f.Size, whole, raw, bytes, secrets);
            }
            foreach (KeyValuePair<string, string> k in SourceCode)
                using (ZipArchive z = ZipFile.OpenRead(k.Value))
                    foreach (ZipArchiveEntry e in z.Entries)
                    {
                        string entry = k.Key + "/" + e.FullName;
                        if (e.Length == 0 || Any(allow, entry)) continue;
                        using (Stream s = e.Open()) ScanStream(entry, s, e.Length, whole, raw, bytes, secrets);
                    }
        }

        // Every file, whatever its size and kind, in pieces that overlap. Says where, never what: this goes into chats and logs.
        void ScanStream(string name, Stream s, long size, List<Regex> whole, List<Regex> raw, List<string> bytes, List<Regex> secrets)
        {
            const int Overlap = 8192;
            byte[] buf = new byte[(int)Math.Min(4L << 20, Math.Max(size, 1) + Overlap)];
            Encoding code = null;
            Dictionary<string, bool> said = new Dictionary<string, bool>();
            int kept = 0;
            {
                int n;
                while ((n = s.Read(buf, kept, buf.Length - kept)) > 0)
                {
                    int have = kept + n;
                    if (code == null) code = Kind(buf, have);
                    bool text = code != Latin;
                    string t = code.GetString(buf, 0, have), low = t.ToLowerInvariant();
                    foreach (string x in bytes) if (low.IndexOf(x, StringComparison.Ordinal) >= 0) said["a user folder or e-mail"] = true;
                    foreach (Regex r in text ? whole : raw) if (r.IsMatch(low)) said["a personal name"] = true;
                    for (int k = 0; k < secrets.Count; k++)
                    {
                        bool maybe = false;
                        foreach (string w in Secrets[k][2].Split(',')) if (low.IndexOf(w, StringComparison.Ordinal) >= 0) { maybe = true; break; }
                        if (maybe && secrets[k].IsMatch(t)) said[Secrets[k][0]] = true;
                    }
                    if (text && IsSettings.IsMatch(name) && Short.IsMatch(t)) said["a password"] = true;
                    kept = Math.Min(Overlap, have);
                    if (have < buf.Length) { kept = have; continue; }       // room left: read on into it
                    Buffer.BlockCopy(buf, have - kept, buf, 0, kept);
                }
            }
            foreach (string w in said.Keys) Found.Add(name + ": " + w);
        }

        static readonly Encoding Latin = Encoding.GetEncoding(28591);

        static Encoding Kind(byte[] b, int have)
        {
            if (have >= 2 && b[0] == 0xFF && b[1] == 0xFE) return Encoding.Unicode;
            if (have >= 2 && b[0] == 0xFE && b[1] == 0xFF) return Encoding.BigEndianUnicode;
            for (int i = 0; i < Math.Min(have, 8192); i++) if (b[i] == 0) return Latin;
            return Encoding.UTF8;
        }

        static string Wide(string s)
        {
            StringBuilder b = new StringBuilder();
            foreach (char c in s) { b.Append(c); b.Append('\0'); }
            return b.ToString();
        }

        // ---- packing ----

        public void Pack(string outFolder, string name, string version, Action<int> progress)
        {
            M.Version = version;
            M.Built = DateTime.Now.ToString("yyyy-MM-dd");      // the day on the clock of the PC that built it
            long all = 1, done = 0;
            foreach (FileItem f in M.Files) all += f.Size;
            int at = 0;
            while (at < M.Files.Count)
            {
                string part = name + ".part" + (M.Parts.Count + 1) + ".zip";
                string file = Path.Combine(outFolder, part);
                using (FileStream s = new FileStream(file, FileMode.CreateNew, FileAccess.ReadWrite))
                using (ZipArchive z = new ZipArchive(s, ZipArchiveMode.Create))
                {
                    long sum = 0;
                    int count = 0;
                    while (at < M.Files.Count && (count == 0 || (sum + M.Files[at].Size <= PartLimit && count < 60000)))
                    {
                        FileItem f = M.Files[at];
                        ZipArchiveEntry e = z.CreateEntry(f.Entry, CompressionLevel.Optimal);
                        using (FileStream a = new FileStream(Source[f.Entry], FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                        using (Stream b = e.Open())
                            f.Sha = Files.CopySha(a, b);
                        f.Part = part;
                        sum += f.Size;
                        done += f.Size;
                        count++;
                        at++;
                        progress((int)(done * 100 / all));
                    }
                }
                PartInfo p = new PartInfo();
                p.Name = part;
                p.Size = new FileInfo(file).Length;
                p.Sha = Files.Sha(file);
                if (!M.Local && p.Size > PartHard) throw new InvalidDataException(part + " is too big for GitHub.");
                M.Parts.Add(p);
            }
        }

        // Reads every part back from the disk and compares.
        public void Verify(string outFolder)
        {
            foreach (PartInfo p in M.Parts)
                using (ZipArchive z = ZipFile.OpenRead(Path.Combine(outFolder, p.Name)))
                {
                    Dictionary<string, ZipArchiveEntry> entries = new Dictionary<string, ZipArchiveEntry>();
                    foreach (ZipArchiveEntry e in z.Entries) entries[e.FullName] = e;
                    foreach (FileItem f in M.Files)
                    {
                        if (f.Part != p.Name) continue;
                        using (Stream s = entries[f.Entry].Open())
                        {
                            if (Files.CopySha(s, Stream.Null) != f.Sha) throw new InvalidDataException("Packed wrong: " + f.Entry);
                        }
                        if (entries[f.Entry].Length != f.Size) throw new InvalidDataException("It changed while it was packed: " + f.Entry);
                    }
                }
        }

        // The sources that the GPL asks for, as one more file beside the parts.
        public void PackSources(string file)
        {
            using (FileStream s = new FileStream(file, FileMode.CreateNew, FileAccess.ReadWrite))
            using (ZipArchive z = new ZipArchive(s, ZipArchiveMode.Create))
                foreach (KeyValuePair<string, string> k in SourceCode) z.CreateEntryFromFile(k.Value, k.Key, CompressionLevel.NoCompression);
        }
    }
}
