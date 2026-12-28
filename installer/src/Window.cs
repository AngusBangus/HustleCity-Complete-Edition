// The window, and the same without one for tests:
//   HustleCity-Complete-Edition.exe /install|/check|/uninstall /vodka <folder> /game <folder> /log <file>
// Exit codes: 0 good, 1 something is wrong (see the log), 2 stopped by an error.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows.Forms;

[assembly: AssemblyTitle("HustleCity Complete Edition")]
[assembly: AssemblyProduct("HustleCity Complete Edition")]
[assembly: AssemblyDescription("Puts the whole mod setup in, checks it, takes it out again")]

namespace CompleteEdition
{
    public static class Program
    {
        static string Resource(string name)
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            using (StreamReader r = new StreamReader(s, Encoding.UTF8))
                return r.ReadToEnd();
        }

        [STAThread]
        public static int Main(string[] args)
        {
            Dictionary<string, string> o = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string what = null;
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i].ToLowerInvariant();
                if (a == "/install" || a == "/check" || a == "/uninstall") what = a;
                else if (i + 1 < args.Length) o[a] = args[++i];
            }
            if (what != null) return Quiet(what, o);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try { Application.Run(new Window(Manifest.Read(Resource("manifest.json")), Resource("BY-HAND.txt"))); return 0; }
            catch (Exception e) { MessageBox.Show(e.Message, "HustleCity Complete Edition", MessageBoxButtons.OK, MessageBoxIcon.Error); return 2; }
        }

        static int Quiet(string what, Dictionary<string, string> o)
        {
            StringBuilder log = new StringBuilder();
            int code = 0;
            try
            {
                Setup s = new Setup(Manifest.Read(Resource("manifest.json")), AppDomain.CurrentDomain.BaseDirectory, o["/vodka"], o["/game"]);
                s.Log = delegate(string t) { log.AppendLine(t); };
                if (what == "/install") { foreach (string n in s.Notes()) log.AppendLine("Note: " + n); log.AppendLine("Put in: " + s.Install()); }
                if (what == "/uninstall") log.AppendLine("Taken out: " + s.Uninstall());
                if (what == "/check") { CheckResult r = s.Check(); log.Append(Tell(r)); if (r.Missing.Count + r.Changed.Count > 0) code = 1; }
            }
            catch (Exception e) { log.AppendLine("ERROR: " + e.Message); code = 2; }
            if (o.ContainsKey("/log")) File.WriteAllText(o["/log"], log.ToString());
            return code;
        }

        public static string Tell(CheckResult r)
        {
            StringBuilder b = new StringBuilder();
            b.AppendLine(r.Good + " files are as they should be.");
            Lines(b, "Missing", r.Missing);
            Lines(b, "Changed", r.Changed);
            Lines(b, "Settings changed since (normal)", r.Settings);
            return b.ToString();
        }

        static void Lines(StringBuilder b, string title, List<string> l)
        {
            if (l.Count == 0) return;
            b.AppendLine(title + ": " + l.Count);
            foreach (string s in l) b.AppendLine("  " + s);
        }
    }

    public class Window : Form
    {
        readonly Manifest m;
        readonly string byHand;
        readonly TextBox vodka = new TextBox(), game = new TextBox(), log = new TextBox();
        readonly Button install = new Button(), check = new Button(), remove = new Button(), steps = new Button();
        readonly ProgressBar bar = new ProgressBar();
        readonly Label now = new Label();
        readonly BackgroundWorker work = new BackgroundWorker();

        public Window(Manifest manifest, string byHandText)
        {
            m = manifest;
            byHand = byHandText;
            Text = m.Edition + " " + m.Version;
            Font = new Font("Segoe UI", 9f);
            ClientSize = new Size(760, 560);
            MinimumSize = new Size(640, 480);
            StartPosition = FormStartPosition.CenterScreen;

            Row("VODKA folder", vodka, 14, "vodka.exe");
            Row("Game folder", game, 46, m.GameExe);
            Put(install, "Install", 14, 84);
            Put(check, "Check my files", 194, 84);
            Put(remove, "Uninstall", 374, 84);
            Put(steps, "Steps by hand", 554, 84);
            bar.SetBounds(14, 126, 732, 16);
            bar.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            now.SetBounds(14, 146, 732, 20);
            now.Anchor = bar.Anchor;
            log.SetBounds(14, 170, 732, 376);
            log.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            log.Multiline = true;
            log.ReadOnly = true;
            log.ScrollBars = ScrollBars.Vertical;
            Controls.Add(bar);
            Controls.Add(now);
            Controls.Add(log);

            vodka.Text = Guess(new string[] { "Games\\VODKA", "VODKA" }, "vodka.exe");
            game.Text = Guess(new string[] { "Games\\Grand Theft Auto VI\\game", "Grand Theft Auto VI\\game", "Games\\Grand Theft Auto VI", "Grand Theft Auto VI" }, m.GameExe);

            install.Click += delegate { StartInstall(); };
            check.Click += delegate { Run("check"); };
            remove.Click += delegate { StartUninstall(); };
            steps.Click += delegate { log.Text = byHand; };
            work.WorkerReportsProgress = true;
            work.DoWork += Work;
            work.ProgressChanged += delegate(object s, ProgressChangedEventArgs e)
            {
                if (e.ProgressPercentage < 0) { Say((string)e.UserState); return; }
                bar.Value = Math.Min(100, e.ProgressPercentage);
                now.Text = (string)e.UserState;
            };
            work.RunWorkerCompleted += Finished;
            FormClosing += delegate(object s, FormClosingEventArgs e)
            {
                if (work.IsBusy) { e.Cancel = true; Say("Still working. It closes when this is done."); }
            };
            Overview();
        }

        void Row(string title, TextBox box, int y, string file)
        {
            Label l = new Label();
            l.Text = title;
            l.SetBounds(14, y + 3, 100, 20);
            box.SetBounds(118, y, 520, 23);
            box.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            Button b = new Button();
            b.Text = "Browse...";
            b.SetBounds(646, y - 1, 100, 25);
            b.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            b.Click += delegate
            {
                using (FolderBrowserDialog d = new FolderBrowserDialog())
                {
                    d.Description = title + " (the folder with " + file + " in it)";
                    if (Directory.Exists(box.Text)) d.SelectedPath = box.Text;
                    if (d.ShowDialog(this) == DialogResult.OK) box.Text = d.SelectedPath;
                }
            };
            Controls.Add(l);
            Controls.Add(box);
            Controls.Add(b);
        }

        void Put(Button b, string text, int x, int y)
        {
            b.Text = text;
            b.SetBounds(x, y, 170, 32);
            Controls.Add(b);
        }

        static string Guess(string[] folders, string file)
        {
            foreach (DriveInfo d in DriveInfo.GetDrives())
            {
                if (d.DriveType != DriveType.Fixed || !d.IsReady) continue;
                foreach (string f in folders)
                {
                    string p = Path.Combine(d.RootDirectory.FullName, f);
                    if (File.Exists(Path.Combine(p, file))) return p;
                }
            }
            return "";
        }

        void Say(string s) { log.AppendText(s + "\r\n"); }

        void Overview()
        {
            SortedDictionary<string, long[]> by = new SortedDictionary<string, long[]>(StringComparer.OrdinalIgnoreCase);
            long all = 0;
            foreach (FileItem f in m.Files)
            {
                if (!by.ContainsKey(f.Mod)) by[f.Mod] = new long[2];
                by[f.Mod][0]++;
                by[f.Mod][1] += f.Size;
                all += f.Size;
            }
            StringBuilder b = new StringBuilder();
            b.AppendLine("Built " + m.Built + " for GTA VI " + m.GameBuild + ". " + m.Files.Count + " files, " + (all >> 20) + " MB.");
            b.AppendLine("Saves and progress are not in it and are not touched. What gets replaced is kept in VODKA\\_backups\\Complete-Edition.");
            b.AppendLine();
            foreach (KeyValuePair<string, long[]> k in by) b.AppendLine(k.Key + ": " + k.Value[0] + " files, " + (k.Value[1] / 1048576.0).ToString("0.0") + " MB");
            log.Text = b.ToString();
            log.Select(0, 0);
        }

        Setup Make() { return new Setup(m, AppDomain.CurrentDomain.BaseDirectory, vodka.Text.Trim(), game.Text.Trim()); }

        bool Ready()
        {
            if (vodka.Text.Trim().Length > 0 && game.Text.Trim().Length > 0) return true;
            Say("Pick both folders first.");
            return false;
        }

        void StartInstall()
        {
            if (!Ready()) return;
            try
            {
                Setup s = Make();
                List<string> bad = s.Problems();
                if (bad.Count > 0) { log.Text = string.Join("\r\n", bad.ToArray()) + "\r\n"; return; }
                List<string> notes = s.Notes();
                string t = "Put " + m.Files.Count + " files into\r\n" + vodka.Text + "\r\n" + game.Text + "\r\n\r\nEverything that gets replaced is kept.";
                if (notes.Count > 0) t += "\r\n\r\nGood to know:\r\n- " + string.Join("\r\n- ", notes.ToArray());
                if (MessageBox.Show(this, t, Text, MessageBoxButtons.OKCancel, MessageBoxIcon.Question) == DialogResult.OK) Run("install");
            }
            catch (Exception e) { Say(e.Message); }
        }

        void StartUninstall()
        {
            if (!Ready()) return;
            try
            {
                List<string> bad = Make().UninstallProblems();
                if (bad.Count > 0) { log.Text = string.Join("\r\n", bad.ToArray()) + "\r\n"; return; }
                string t = "Take out everything this installer put in, and put back what was there before?\r\n\r\nRealistic Trunks: take the extra bags out of your trunks in the game first, and save.";
                if (MessageBox.Show(this, t, Text, MessageBoxButtons.OKCancel, MessageBoxIcon.Warning) == DialogResult.OK) Run("uninstall");
            }
            catch (Exception e) { Say(e.Message); }
        }

        void Run(string what)
        {
            if (!Ready() || work.IsBusy) return;
            log.Clear();
            Buttons(false);
            try { work.RunWorkerAsync(new object[] { what, Make() }); }
            catch (Exception e) { Say(e.Message); Buttons(true); }
        }

        void Buttons(bool on) { install.Enabled = check.Enabled = remove.Enabled = steps.Enabled = vodka.Enabled = game.Enabled = on; }

        void Work(object sender, DoWorkEventArgs e)
        {
            object[] a = (object[])e.Argument;
            string what = (string)a[0];
            Setup s = (Setup)a[1];
            s.Log = delegate(string t) { work.ReportProgress(-1, t); };
            s.Progress = delegate(int p, string t) { work.ReportProgress(p, t); };
            if (what == "install") e.Result = s.Install() + " files put in.\r\n\r\n" + byHand;
            else if (what == "uninstall") e.Result = s.Uninstall() + " files taken out or put back.";
            else e.Result = Program.Tell(s.Check());
        }

        void Finished(object sender, RunWorkerCompletedEventArgs e)
        {
            Buttons(true);
            now.Text = e.Error == null ? "Done" : "Stopped";
            if (e.Error != null) Say("Stopped: " + e.Error.Message);
            else Say((string)e.Result);
        }
    }
}
