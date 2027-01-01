// The updater against the real GitHub: asks this repo's published releases as an installer of an old version would,
// downloads the newest installer into a new folder and compares it with that release's SHA256SUMS.txt; then, as that installer
// would, it gets the smallest of its part files and compares it with the release's manifest.json.
// It starts nothing. tests\update_live.ps1 compiles and runs it.
using System;
using System.IO;

namespace CompleteEdition
{
    public static class UpdateLive
    {
        public static int Main(string[] args)
        {
            if (args.Length != 3) { Console.WriteLine("UpdateLive <repo number> <no-snow|snow> <new folder>"); return 2; }
            try
            {
                Manifest m = Manifest.Read("{\"edition\":\"T\",\"gameBuild\":\"1\",\"gameExe\":\"g.exe\",\"gameExeTimestamp\":1,\"closed\":[],\"updates\":\"" + args[0] + "\",\"files\":[],\"parts\":[]}");
                INet net = new GitHubNet();
                m.Version = "999.0.0-" + args[1];
                if (Updater.Newer(m, net) != null) { Console.WriteLine("FAIL  a version far ahead was offered an update"); return 1; }
                Console.WriteLine("ok    version 999: GitHub has nothing newer");
                m.Version = "0.0.1-" + args[1];
                Release r = Updater.Newer(m, net);
                if (r == null) { Console.WriteLine("FAIL  no published release of the kind " + args[1]); return 1; }
                Console.WriteLine("ok    version 0.0.1 is offered " + r.Tag + " with " + r.Assets.Count + " files");
                string exe = Updater.Download(r, args[1], args[2], net, null);
                Manifest theirs = Manifest.Read(net.Text(r.Assets["manifest.json"]));
                theirs.Parts.Sort(delegate(PartInfo a, PartInfo b) { return a.Size.CompareTo(b.Size); });
                Updater.GetParts(theirs, theirs.Parts.GetRange(0, 1), args[2], net, null);
                foreach (string f in Directory.GetFiles(args[2])) Console.WriteLine("ok    downloaded and compared: " + Path.GetFileName(f) + ", " + new FileInfo(f).Length + " bytes, sha256 " + Files.Sha(f));
                return File.Exists(exe) ? 0 : 1;
            }
            catch (Exception e) { Console.WriteLine("FAIL  " + e.Message); return 1; }
        }
    }
}
