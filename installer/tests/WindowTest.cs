// The window itself, clicked through with a small made-up pack: every button, every sentence that follows, a picture of each step.
// It opens real windows, so it is for the machine on GitHub (.github/workflows/windows.yml), not for a PC somebody is using.
//   windowtest.exe <folder for the pictures>      Exit code 0 = all good.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

namespace CompleteEdition
{
    public static class WindowTest
    {
        static int failed, shot;
        static string pictures;
        static Window w;

        static void Is(bool good, string what)
        {
            Console.WriteLine((good ? "ok    " : "FAIL  ") + what);
            if (!good && w != null && !w.IsDisposed) Console.WriteLine("      the window says: " + Sentence);
            if (!good) failed++;
        }

        static T Get<T>(object o, string name)
        {
            FieldInfo f = o.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            if (f == null) throw new MissingFieldException(name);
            return (T)f.GetValue(o);
        }

        static string Sentence { get { return Get<Label>(w, "status").Text; } }
        static string Box { get { return Get<RichTextBox>(w, "log").Text; } }

        static void Pump(int ms)
        {
            DateTime end = DateTime.UtcNow.AddMilliseconds(ms);
            do { Application.DoEvents(); Thread.Sleep(5); } while (DateTime.UtcNow < end);
        }

        static void Click(string button)
        {
            Button b = Get<Button>(w, button);
            Is(b.Visible && b.Enabled, "can be clicked: " + b.Text);
            b.PerformClick();
            Pump(50);
            System.ComponentModel.BackgroundWorker work = Get<System.ComponentModel.BackgroundWorker>(w, "work");
            for (int i = 0; work.IsBusy && i < 600; i++) Pump(50);
            Is(!work.IsBusy, "and is done within 30 seconds");
            Pump(100);
            Looked();
        }

        static void Looked()
        {
            System.ComponentModel.BackgroundWorker look = Get<System.ComponentModel.BackgroundWorker>(w, "look");
            for (int i = 0; look.IsBusy && i < 600; i++) Pump(20);
            Pump(50);
        }

        static void Folder(string box, string path) { Get<TextBox>(w, box).Text = path; Pump(50); Looked(); }

        static ListViewItem Row(string name)
        {
            foreach (ListViewItem i in Get<Table>(w, "mods").Items) if (i.Text == name) return i;
            throw new Exception("No row: " + name);
        }

        static void Tick(string name, bool on) { Row(name).Checked = on; Pump(50); }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern bool PrintWindow(IntPtr window, IntPtr dc, int how);

        // Every visible button shows its whole text, and nothing lies over another or outside the window.
        static void Layout(Form f, string when)
        {
            List<Control> seen = new List<Control>();
            foreach (Control c in f.Controls) if (c.Visible) seen.Add(c);
            foreach (Control c in seen)
            {
                if (!f.ClientRectangle.Contains(c.Bounds)) Is(false, when + ": outside the window: " + c.GetType().Name + " '" + c.Text + "'");
                if (c is Button && TextRenderer.MeasureText(c.Text, c.Font).Width > c.Width) Is(false, when + ": the text is cut: " + c.Text);
            }
            for (int i = 0; i < seen.Count; i++)
                for (int j = i + 1; j < seen.Count; j++)
                    if ((seen[i] is Button || seen[j] is Button) && seen[i].Bounds.IntersectsWith(seen[j].Bounds)) Is(false, when + ": '" + seen[i].Text + "' and '" + seen[j].Text + "' overlap");
            using (Bitmap b = new Bitmap(f.Width, f.Height))
            {
                // as the screen shows it: DrawToBitmap leaves text boxes empty
                using (Graphics g = Graphics.FromImage(b)) { IntPtr dc = g.GetHdc(); PrintWindow(f.Handle, dc, 2); g.ReleaseHdc(dc); }
                b.Save(Path.Combine(pictures, (++shot).ToString("00") + "-" + when.Replace(' ', '-') + ".png"), ImageFormat.Png);
            }
            Is(true, "looked at: " + when);
        }

        [STAThread]
        public static int Main(string[] args)
        {
            pictures = Path.GetFullPath(args[0]);
            Directory.CreateDirectory(pictures);
            string top = Path.Combine(Path.GetTempPath(), "hc-window-" + Guid.NewGuid().ToString("N"));
            try { Go(top); }
            catch (Exception e) { Console.WriteLine("FAIL  " + e); failed++; }
            finally { if (Directory.Exists(top)) Directory.Delete(top, true); }
            Console.WriteLine(failed == 0 ? "WINDOW GOOD" : failed + " FAILED");
            return failed == 0 ? 0 : 1;
        }

        static void Go(string top)
        {
            Manifest m = SelfTest.Pack(top);
            foreach (string p in Directory.GetFiles(top + "\\out")) File.Copy(p, Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Path.GetFileName(p)), true);
            m.Edition = "HustleCity Complete Edition";
            m.Version = "0.0.0";
            m.Links[0].Name = "VODKA Continued";
            m.Links[0].Version = "1.1.4";
            m.Links[0].Look.Clear();
            m.Links[0].Look.Add("vodka/vodka-continued.exe");
            string v = top + "\\player\\VODKA", g = top + "\\player\\game", exe = v + "\\vodka-continued.exe";
            Directory.CreateDirectory(v);
            Directory.CreateDirectory(g);
            File.WriteAllText(g + "\\loader.dll", "the game's loader");

            // Application.Run keeps this for a program; DoEvents alone drops it, and then the end of the work comes on another thread
            WindowsFormsSynchronizationContext.AutoInstall = false;
            SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
            Theme.SharpOnHighDpi();
            Application.EnableVisualStyles();
            w = new Window(m, "# Setting it up\nThe guide.\n");
            w.Show();
            Pump(300);
            Is(Get<Button>(w, "all").Visible && Get<Button>(w, "only").Visible && !Get<Button>(w, "back").Visible, "the list and its two buttons are there from the start");
            Folder("vodka", ""); Folder("game", "");
            Is(Sentence.StartsWith("Pick the VODKA folder and the game folder"), "no folders yet: says to pick both");
            Layout(w, "no folders");
            Folder("game", g); Folder("vodka", v + "-not-there");
            Is(Sentence.StartsWith("There is no such VODKA folder"), "a folder that is not there");
            Folder("vodka", v);
            Is(Sentence.StartsWith("VODKA Continued 1.1.4 is not in that folder yet"), "a folder without VODKA: named");
            Click("install");
            Is(!File.Exists(v + "\\mods\\a.dll") && Box.IndexOf("VODKA Continued 1.1.4") >= 0, "Install without VODKA: nothing goes in, and it says why");
            Layout(w, "without vodka");
            File.WriteAllText(exe, "x");
            Folder("vodka", ""); Folder("vodka", v);
            Is(Sentence.StartsWith("Ready."), "with VODKA Continued: ready");

            string me = System.Diagnostics.Process.GetCurrentProcess().ProcessName;
            m.Closed.Add(me);
            Folder("vodka", ""); Folder("vodka", v);
            Is(Sentence.StartsWith("The game is running"), "while the game runs it says to close it");
            Click("install");
            Is(!File.Exists(v + "\\mods\\a.dll"), "and Install puts nothing in");
            Layout(w, "game running");
            m.Closed.Remove(me);

            Click("install");
            Is(Get<Button>(w, "yes").Visible && !Get<Button>(w, "install").Visible, "Install asks first");
            Layout(w, "the question");
            foreach (Control b in Get<List<Control>>(w, "browse")) Is(!b.Enabled, "the folders cannot be changed during a question");
            Click("cancel");
            Is(!File.Exists(v + "\\mods\\a.dll") && Get<Button>(w, "install").Visible, "Cancel: nothing goes in");
            Click("install"); Click("yes");
            Is(File.Exists(v + "\\mods\\a.dll") && File.Exists(g + "\\truekeys.ini") && File.ReadAllText(g + "\\loader_original.dll") == "the game's loader", "Yes: the files are in, the game's own loader is kept");
            Is(Sentence.StartsWith("Done. You can play.") && Get<Button>(w, "play").Visible, "says so, and offers to play");
            Layout(w, "installed");
            Click("more");
            Is(Sentence.StartsWith("2 mods are in, nothing to update") && Row("A").SubItems[2].Text == "up to date" && Row("A").SubItems[4].Text == "stays as it is" && Get<Panel>(w, "pick").Visible, "the list says what is in");
            Click("install");
            Is(Sentence.StartsWith("Nothing to do") && Get<Button>(w, "back").Visible && !Get<Button>(w, "all").Visible, "Install with nothing to do: says so, no question");
            Click("back");
            Is(Get<Panel>(w, "pick").Visible, "Back to the list");
            Click("check");
            Is(Sentence.StartsWith("All 9 files of ours are in place"), "Verify: all good");
            File.WriteAllText(v + "\\mods\\a.dll", "broken");
            Click("check");
            Is(Sentence.StartsWith("1 files are missing or changed"), "Verify: a broken file is seen");
            Layout(w, "one file broken");
            Click("back");
            Is(Row("A").SubItems[2].Text == "another version" && Row("A").Checked, "the list sees it too, and looking again leaves the ticks alone");
            Folder("vodka", top + "\\player"); Folder("vodka", v);
            Is(!Row("A").Checked && Row("A").SubItems[4].Text == "stays as it is", "asked afresh, a version that is not from us has no tick");
            Tick("A", true);
            Is(Row("A").SubItems[4].Text == "replaced by ours", "ticked by hand it is replaced");
            Row("A").Selected = true; Pump(50);
            Is(Get<RichTextBox>(w, "detail").Text.StartsWith("A "), "a mod that is selected: what it is");
            Layout(w, "the list with one to update");
            Click("install");
            Is(Sentence.StartsWith("Update 1 mod?") && Box.StartsWith("Updated: A"), "the question names it");
            Layout(w, "the question to update");
            Click("yes");
            Is(File.ReadAllText(v + "\\mods\\a.dll") == "new a", "and Install puts it right");
            Click("more");
            Tick("K", false);
            Is(Row("K").SubItems[4].Text == "taken out" && Row("A").Checked, "a tick taken off: the list says it is taken out");
            Click("install");
            Is(Sentence.StartsWith("Take out 1 mod?"), "the question says so too");
            Click("yes");
            Is(File.ReadAllText(g + "\\loader.dll") == "the game's loader" && !File.Exists(g + "\\loader_original.dll") && File.Exists(v + "\\mods\\a.dll"), "it is out, the other one stays");
            Click("more");
            Is(!Row("K").Checked && Row("A").Checked, "and the ticks are what is in the folder");
            Click("all");
            Is(Row("K").Checked, "Tick everything");
            Tick("K", false);
            Click("steps");
            Is(Box.StartsWith("How it goes:") && Box.IndexOf("# Setting it up") > 0, "Setup guide shows the guide");
            Click("back");
            Is(!Row("K").Checked, "back from the guide the ticks are as they were");

            using (LinkWindow l = new LinkWindow(m, new Setup(m, AppDomain.CurrentDomain.BaseDirectory, v, g)))
            {
                l.Show();
                Pump(200);
                ListView list = Get<Table>(l, "list");
                Is(list.Items.Count == m.Links.Count && list.Items[0].SubItems[4].Text == "yes", "Get the other mods: VODKA Continued is there");
                list.Items[0].Selected = true;
                Pump(100);
                Is(Get<Button>(l, "open").Enabled && Get<RichTextBox>(l, "about").Text.IndexOf("Page: https://") >= 0, "a mod that is picked shows its page");
                Layout(l, "the other mods");
            }

            Click("remove"); Click("yes");
            Layout(w, "uninstall done");
            Is(!File.Exists(v + "\\mods\\a.dll") && File.ReadAllText(g + "\\loader.dll") == "the game's loader" && File.Exists(exe), "Uninstall takes it all out, the game's loader is back");
            Layout(w, "taken out");
            w.Close();
            Pump(100);
            Is(w.IsDisposed, "the window closes");
        }
    }
}
