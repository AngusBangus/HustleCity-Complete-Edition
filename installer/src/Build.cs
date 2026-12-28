// Only for build.ps1: picks the files, looks for personal things, packs. Reads his folders, writes only to the output folder.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace CompleteEdition
{
    public class Rule
    {
        public string Name;
        public Dictionary<string, List<Regex>> By = new Dictionary<string, List<Regex>>();
        public bool Fits(string root, string path)
        {
            List<Regex> l;
            if (!By.TryGetValue(root, out l)) return false;
            foreach (Regex r in l) if (r.IsMatch(path)) return true;
            return false;
        }
    }

    public class Builder
    {
        const long PartLimit = 1800000000L;      // before packing
        const long PartHard = 1900000000L;       // GitHub takes files under 2 GB

        readonly Dictionary<string, object> setup;
        readonly Dictionary<string, string> roots = new Dictionary<string, string>();
        readonly List<Rule> never = new List<Rule>();
        readonly List<Rule> mods = new List<Rule>();
        readonly Rule keep;
        readonly List<Regex> settings = new List<Regex>();
        readonly List<Regex> allow = new List<Regex>();

        public Manifest M = new Manifest();
        public Dictionary<string, string> Source = new Dictionary<string, string>();   // entry -> real file
        public List<string> Unknown = new List<string>();
        public List<string> Twice = new List<string>();
        public SortedDictionary<string, long> LeftOut = new SortedDictionary<string, long>();
        public List<string> Found = new List<string>();    // personal things

        public Builder(string setupJson, string vodka, string game)
        {
            JavaScriptSerializer js = new JavaScriptSerializer();
            js.MaxJsonLength = int.MaxValue;
            setup = (Dictionary<string, object>)js.DeserializeObject(setupJson);
            roots["vodka"] = Path.GetFullPath(vodka).TrimEnd('\\');
            roots["game"] = Path.GetFullPath(game).TrimEnd('\\');
            foreach (object o in (IEnumerable)setup["never"]) never.Add(MakeRule((Dictionary<string, object>)o, "why"));
            foreach (object o in (IEnumerable)setup["mods"]) mods.Add(MakeRule((Dictionary<string, object>)o, "name"));
            keep = MakeRule((Dictionary<string, object>)setup["keep"], "about");
            foreach (object o in (IEnumerable)setup["settingsMayChange"]) settings.Add(Pattern((string)o));
            foreach (object o in (IEnumerable)setup["allowText"]) allow.Add(Pattern((string)o));
            M.Edition = (string)setup["edition"];
            M.GameBuild = (string)setup["gameBuild"];
            M.GameExe = (string)setup["gameExe"];
            M.GameExeTimestamp = Convert.ToInt64(setup["gameExeTimestamp"]);
            foreach (object o in (IEnumerable)setup["closed"]) M.Closed.Add((string)o);
        }

        static Rule MakeRule(Dictionary<string, object> d, string nameKey)
        {
            Rule r = new Rule();
            r.Name = (string)d[nameKey];
            foreach (string root in new string[] { "vodka", "game" })
            {
                if (!d.ContainsKey(root)) continue;
                List<Regex> l = new List<Regex>();
                foreach (object o in (IEnumerable)d[root]) l.Add(Pattern((string)o));
                r.By[root] = l;
            }
            return r;
        }

        // The same rules stand in tests/test_setup.py. Change both.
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

        static bool Any(List<Regex> l, string path)
        {
            foreach (Regex r in l) if (r.IsMatch(path)) return true;
            return false;
        }

        public void Plan()
        {
            Dictionary<string, bool> hand = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            foreach (object o in (IEnumerable)setup["hand"])
            {
                Dictionary<string, object> d = (Dictionary<string, object>)o;
                string from = (string)d["from"], path = (string)d["path"];
                hand[from + "/" + path] = true;
                string real = Path.Combine(roots[from], path.Replace('/', '\\'));
                if (File.Exists(real)) Add("hand", (string)d["to"], real, (string)d["name"]);
            }
            Walk("vodka", roots["vodka"], "", hand);
            // In the game folder only what a rule names is looked at: the rest is the game itself.
            Walk("game", roots["game"], "", hand);
            M.Files.Sort(delegate(FileItem a, FileItem b) { return string.CompareOrdinal(a.Entry, b.Entry); });
        }

        public void AddByHand(string file, string to, string name)
        {
            Add("hand", to, Path.GetFullPath(file), name);
        }

        void Add(string root, string path, string real, string mod)
        {
            FileItem f = new FileItem();
            f.Root = root;
            f.Path = path;
            f.Mod = mod;
            f.Size = new FileInfo(real).Length;
            f.Keep = root != "hand" && keep.Fits(root, path);
            f.Setting = root != "hand" && Any(settings, path);
            Manifest.CheckPath(f);
            Source.Add(f.Entry, real);
            M.Files.Add(f);
        }

        void Walk(string root, string dir, string rel, Dictionary<string, bool> hand)
        {
            foreach (string real in Directory.GetFiles(dir))
            {
                string path = rel + Path.GetFileName(real);
                if (hand.ContainsKey(root + "/" + path)) continue;
                string why = null;
                foreach (Rule r in never) if (r.Fits(root, path)) { why = r.Name; break; }
                if (why != null)
                {
                    if (root == "game") continue;
                    long n;
                    LeftOut.TryGetValue(why, out n);
                    LeftOut[why] = n + new FileInfo(real).Length;
                    continue;
                }
                List<string> of = new List<string>();
                foreach (Rule r in mods) if (r.Fits(root, path)) of.Add(r.Name);
                if (of.Count == 0) { if (root != "game") Unknown.Add(root + "/" + path); continue; }
                if (of.Count > 1) Twice.Add(root + "/" + path + " (" + string.Join(", ", of.ToArray()) + ")");
                Add(root, path, real, of[0]);
            }
            foreach (string real in Directory.GetDirectories(dir))
            {
                if ((File.GetAttributes(real) & FileAttributes.ReparsePoint) != 0) { Unknown.Add(root + "/" + rel + Path.GetFileName(real) + " (a link to another folder)"); continue; }
                string name = Path.GetFileName(real);
                if (root == "game" && rel.Length == 0 && !name.StartsWith("truekeys", StringComparison.OrdinalIgnoreCase)) continue;
                Walk(root, real, rel + name + "/", hand);
            }
        }

        // ---- personal things ----

        static readonly string[][] Secrets = new string[][]
        {
            new string[] { "GitHub token", @"\b(gh[pousr]_[A-Za-z0-9]{30,}|github_pat_[A-Za-z0-9_]{30,})" },
            new string[] { "AWS key", @"\bAKIA[0-9A-Z]{16}\b" },
            new string[] { "private key", @"-----BEGIN (RSA |EC |OPENSSH |DSA )?PRIVATE KEY-----\s+[A-Za-z0-9+/=]{20}" },
            new string[] { "signed token", @"\beyJ[A-Za-z0-9_\-]{15,}\.[A-Za-z0-9_\-]{15,}\.[A-Za-z0-9_\-]{10,}" },
            new string[] { "Discord webhook", @"discord(app)?\.com/api/webhooks/\d+/" },
            new string[] { "login value", @"(client_secret|refresh_token|access_token|auth_token|api_?key|password|sp_dc)[""']?\s*[:=]\s*[""']?(?=[^\s""']*\d)[A-Za-z0-9_\-\.]{20,}" }
        };

        // names: his Windows name, PC name, e-mail, Spotify name. They come from the PC when it builds and are never written down.
        public void Scan(string[] names, Action<int> progress)
        {
            List<Regex> text = new List<Regex>();
            List<string> bytes = new List<string>();
            foreach (string n in names)
            {
                if (n == null || n.Trim().Length < 3) continue;
                text.Add(new Regex("(?<![A-Za-z0-9])" + Regex.Escape(n) + "(?![A-Za-z0-9])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant));
                string low = n.ToLowerInvariant();
                foreach (string sep in new string[] { "\\", "/", "\\\\" })
                {
                    bytes.Add("users" + sep + low);
                    bytes.Add(Wide("users" + sep + low));
                }
                if (low.IndexOf('@') > 0) { bytes.Add(low); bytes.Add(Wide(low)); }
            }
            List<Regex> secrets = new List<Regex>();
            foreach (string[] s in Secrets) secrets.Add(new Regex(s[1], RegexOptions.IgnoreCase | RegexOptions.CultureInvariant));

            for (int i = 0; i < M.Files.Count; i++)
            {
                FileItem f = M.Files[i];
                progress(i * 100 / M.Files.Count);
                foreach (Regex r in text) if (r.IsMatch(f.Path)) Found.Add(f.Entry + ": a personal name in the file's own name");
                if (Any(allow, f.Path)) continue;
                string t = AsText(Source[f.Entry], f.Size);
                if (t == null) { ScanBytes(f, bytes); continue; }
                for (int k = 0; k < text.Count; k++) Report(f, t, text[k], "a personal name");
                for (int k = 0; k < secrets.Count; k++) Report(f, t, secrets[k], Secrets[k][0]);
            }
        }

        // Says where, never what: the message goes into chats and logs.
        void Report(FileItem f, string t, Regex r, string what)
        {
            Match m = r.Match(t);
            if (!m.Success) return;
            int line = 1;
            for (int i = 0; i < m.Index; i++) if (t[i] == '\n') line++;
            Found.Add(f.Entry + ": " + what + ", line " + line);
        }

        static string Wide(string s)
        {
            StringBuilder b = new StringBuilder();
            foreach (char c in s) { b.Append(c); b.Append('\0'); }
            return b.ToString();
        }

        static string AsText(string real, long size)
        {
            if (size > 32L << 20) return null;
            byte[] b = File.ReadAllBytes(real);
            if (b.Length >= 2 && b[0] == 0xFF && b[1] == 0xFE) return Encoding.Unicode.GetString(b);
            if (b.Length >= 2 && b[0] == 0xFE && b[1] == 0xFF) return Encoding.BigEndianUnicode.GetString(b);
            int look = Math.Min(b.Length, 8192);
            for (int i = 0; i < look; i++) if (b[i] == 0) return null;
            return Encoding.UTF8.GetString(b);
        }

        void ScanBytes(FileItem f, List<string> needles)
        {
            Encoding latin = Encoding.GetEncoding(28591);
            byte[] buf = new byte[4 << 20];
            int kept = 0;
            using (FileStream s = File.OpenRead(Source[f.Entry]))
            {
                int n;
                while ((n = s.Read(buf, kept, buf.Length - kept)) > 0)
                {
                    int have = kept + n;
                    for (int i = kept; i < have; i++) if (buf[i] >= 65 && buf[i] <= 90) buf[i] += 32;
                    string t = latin.GetString(buf, 0, have);
                    foreach (string x in needles)
                        if (t.IndexOf(x, StringComparison.Ordinal) >= 0) { Found.Add(f.Entry + ": his user folder, inside a program or data file"); return; }
                    kept = Math.Min(512, have);
                    Buffer.BlockCopy(buf, have - kept, buf, 0, kept);
                }
            }
        }

        // ---- packing ----

        public void Pack(string outFolder, string version, Action<int> progress)
        {
            M.Version = version;
            M.Built = DateTime.UtcNow.ToString("yyyy-MM-dd");
            long all = 1, done = 0;
            foreach (FileItem f in M.Files) all += f.Size;
            int at = 0;
            while (at < M.Files.Count)
            {
                string name = "HustleCity-Complete-Edition.part" + (M.Parts.Count + 1) + ".zip";
                string file = Path.Combine(outFolder, name);
                using (FileStream s = new FileStream(file, FileMode.CreateNew, FileAccess.ReadWrite))
                using (ZipArchive z = new ZipArchive(s, ZipArchiveMode.Create))
                {
                    long sum = 0;
                    int count = 0;
                    while (at < M.Files.Count && (count == 0 || (sum + M.Files[at].Size <= PartLimit && count < 60000)))
                    {
                        FileItem f = M.Files[at];
                        ZipArchiveEntry e = z.CreateEntry(f.Entry, CompressionLevel.Optimal);
                        using (FileStream a = new FileStream(Source[f.Entry], FileMode.Open, FileAccess.Read, FileShare.Read))
                        using (Stream b = e.Open())
                            f.Sha = Files.CopySha(a, b);
                        f.Part = name;
                        sum += f.Size;
                        done += f.Size;
                        count++;
                        at++;
                        progress((int)(done * 100 / all));
                    }
                }
                PartInfo p = new PartInfo();
                p.Name = name;
                p.Size = new FileInfo(file).Length;
                p.Sha = Files.Sha(file);
                if (p.Size > PartHard) throw new InvalidDataException(name + " is too big for GitHub.");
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
                            if (Files.CopySha(s, Stream.Null) != f.Sha) throw new InvalidDataException("Packed wrong: " + f.Entry);
                    }
                }
        }
    }
}
