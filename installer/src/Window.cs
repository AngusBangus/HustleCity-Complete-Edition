// The window of the installer and of the backup tool, and the same without one for tests:
//   <exe> /install|/changes|/check|/uninstall /vodka <folder> /game <folder> /log <file> [/progress yes] [/older-over-newer yes]
// Exit codes: 0 good, 1 something is wrong (see the log), 2 stopped by an error.
// Resources: manifest.json, SETUP.txt, and banner.png (art/banner.png; without it the top is plain). The icon comes with /win32icon.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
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
                if (a == "/install" || a == "/changes" || a == "/check" || a == "/uninstall" || a == "/check-update") what = a;
                else if (i + 1 < args.Length) o[a] = args[++i];
            }
            if (what != null) return Quiet(what, o);
            Theme.SharpOnHighDpi();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try { Application.Run(new Window(Manifest.Read(Resource("manifest.json")), Resource("SETUP.txt"))); return 0; }
            catch (Exception e) { MessageBox.Show(e.Message, "HustleCity Complete Edition", MessageBoxButtons.OK, MessageBoxIcon.Error); return 2; }
        }

        static int Quiet(string what, Dictionary<string, string> o)
        {
            StringBuilder log = new StringBuilder();
            int code = 0;
            try
            {
                if (what == "/check-update")
                {
                    // asks GitHub and says what it has; downloads nothing. 0: nothing newer, 1: a newer one is out, 2: could not ask
                    Manifest mine = Manifest.Read(Resource("manifest.json"));
                    Release r = Updater.Newer(mine, new GitHubNet());
                    log.AppendLine("This is " + mine.Version + ". " + (r == null ? "GitHub has nothing newer." : "On GitHub: " + r.Tag + ", " + r.Page));
                    if (o.ContainsKey("/log")) File.WriteAllText(o["/log"], log.ToString());
                    return r == null ? 0 : 1;
                }
                Setup s = new Setup(Manifest.Read(Resource("manifest.json")), AppDomain.CurrentDomain.BaseDirectory, o["/vodka"], o["/game"]);
                s.Log = delegate(string t) { log.AppendLine(t); };
                s.OverNewer = o.ContainsKey("/older-over-newer") && o["/older-over-newer"] == "yes";
                if (what == "/install") { foreach (string n in s.Notes()) log.AppendLine("Note: " + n); if (s.Problems().Count == 0 && s.Found().Length > 0) log.AppendLine("Found: " + s.Found()); s.WithProgress = o.ContainsKey("/progress") && o["/progress"] == "yes"; log.AppendLine("Put in: " + s.Install()); }
                if (what == "/changes") log.AppendLine("Changed: " + s.AddChanges());
                if (what == "/uninstall") log.AppendLine("Taken out: " + s.Uninstall());
                if (what == "/check") { CheckResult r = s.Check(); log.Append(Tell(r)); foreach (string n in s.Needs()) log.AppendLine("Note: " + n); if (r.Missing.Count + r.Changed.Count > 0 || !s.Playable()) code = 1; }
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
            Lines(b, "Settings or progress changed since (normal)", r.Settings);
            return b.ToString();
        }

        static void Lines(StringBuilder b, string title, List<string> l)
        {
            if (l.Count == 0) return;
            b.AppendLine(title + ": " + l.Count);
            foreach (string s in l) b.AppendLine("  " + s);
        }
    }

    // The one place where the look is decided: colours, fonts, and the pieces drawn in them.
    public static class Theme
    {
        public static readonly Color Back = ColorTranslator.FromHtml("#28282F");       // the window
        public static readonly Color Panel = ColorTranslator.FromHtml("#48484E");      // boxes, grey buttons, the track of the bar
        public static readonly Color PanelHover = ColorTranslator.FromHtml("#56565D");
        public static readonly Color PanelDown = ColorTranslator.FromHtml("#3E3E45");
        public static readonly Color Border = ColorTranslator.FromHtml("#66666E");
        public static readonly Color Muted = ColorTranslator.FromHtml("#9696A0");      // titles of fields, side notes, disabled text
        public static readonly Color Text = ColorTranslator.FromHtml("#C9C9CF");       // what is read
        public static readonly Color TextBright = ColorTranslator.FromHtml("#CCCCD2"); // what is typed
        public static readonly Color Heading = Color.White;
        public static readonly Color Accent = ColorTranslator.FromHtml("#DB2938");     // the one main action
        public static readonly Color AccentHover = ColorTranslator.FromHtml("#FF4449");
        public static readonly Color AccentDown = ColorTranslator.FromHtml("#B8222F");
        public static readonly Color Field = ColorTranslator.FromHtml("#1F1F25");      // inside a text box: a shade darker than the window, so it reads as a box

        public static readonly Font Body = new Font("Segoe UI", 10f);
        public static readonly Font Small = new Font("Segoe UI", 9f);
        public static readonly Font Title = new Font("Segoe UI Semibold", 18f);
        public static readonly Font ButtonFont = new Font("Segoe UI Semibold", 10f);

        public const int Margin = 24;
        public const int Gap = 12;
        public const int Radius = 6;

        // Every window: dark, scaled by the screen's DPI, the exe's own icon, a dark title bar where Windows can do that (10 build 1809 and up).
        public static void Dress(Form f)
        {
            f.BackColor = Back;
            f.ForeColor = Text;
            f.Font = Body;
            f.AutoScaleMode = AutoScaleMode.Dpi;
            f.AutoScaleDimensions = new SizeF(96f, 96f);
            f.ShowIcon = true;
            try { f.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch (ArgumentException) { }
            f.HandleCreated += delegate { DarkTitleBar(f.Handle); };
        }

        public static Label Make(string text, Color colour, Font font)
        {
            Label l = new Label();
            l.Text = text;
            l.ForeColor = colour;
            l.BackColor = Color.Transparent;
            l.Font = font;
            l.AutoEllipsis = true;
            l.UseMnemonic = false;
            return l;
        }

        // A text box in a 1 px frame. The frame is a panel, because a text box can only draw a Windows-coloured border.
        public static Panel Frame(TextBoxBase box)
        {
            Panel p = new Panel();
            p.BackColor = Border;
            p.Padding = new Padding(1);
            box.BorderStyle = BorderStyle.None;
            box.BackColor = Field;
            box.ForeColor = TextBright;
            box.Font = Body;
            box.Dock = DockStyle.Fill;
            Dark(box);
            Panel inner = new Panel();     // room between the frame and the letters
            inner.BackColor = Field;
            inner.Padding = box.Multiline ? new Padding(10, 8, 2, 8) : new Padding(8, 5, 8, 0);
            inner.Dock = DockStyle.Fill;
            inner.Controls.Add(box);
            p.Controls.Add(inner);
            return p;
        }

        // The pages of text: a scroll bar only when there is more than fits, no blue links.
        public static RichTextBox Page()
        {
            RichTextBox r = new RichTextBox();
            r.ReadOnly = true;
            r.DetectUrls = false;
            r.ScrollBars = RichTextBoxScrollBars.Vertical;
            r.WordWrap = true;
            return r;
        }

        public static GraphicsPath Round(Rectangle r, int radius)
        {
            GraphicsPath p = new GraphicsPath();
            int d = radius * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d - 1, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d - 1, r.Bottom - d - 1, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d - 1, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        // A picture built into the exe. Null when it was built without it.
        public static Image Picture(string name)
        {
            Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
            if (s == null) return null;
            MemoryStream m = new MemoryStream();     // stays open: the Image reads from it for as long as it lives
            using (s) s.CopyTo(m);
            m.Position = 0;
            return Image.FromStream(m);
        }

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        static extern int SetWindowTheme(IntPtr hwnd, string app, string ids);

        // Windows 10 1809 and up draw the scroll bars of a control dark when it is told so. Older ones ignore it.
        public static void Dark(Control c)
        {
            c.HandleCreated += delegate
            {
                try { SetWindowTheme(c.Handle, "DarkMode_Explorer", null); }
                catch (DllNotFoundException) { }
                catch (EntryPointNotFoundException) { }
            };
        }

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        static void DarkTitleBar(IntPtr hwnd)
        {
            int on = 1;
            try { if (DwmSetWindowAttribute(hwnd, 20, ref on, 4) != 0) DwmSetWindowAttribute(hwnd, 19, ref on, 4); }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
        }

        [DllImport("user32.dll")]
        static extern bool SetProcessDPIAware();

        // Without this Windows stretches the window like a picture at 150%. With it the fonts are drawn sharp at that size.
        public static void SharpOnHighDpi()
        {
            try { SetProcessDPIAware(); }
            catch (EntryPointNotFoundException) { }
        }
    }

    // A rounded flat button that draws itself, so that it also looks right when it is disabled or hovered.
    public class FlatButton : Button
    {
        bool over, down;
        public bool Primary;    // red: the one main action
        public bool Quiet;      // no frame, plain text: a side action

        public FlatButton()
        {
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Font = Theme.ButtonFont;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        }

        protected override void OnMouseEnter(EventArgs e) { over = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { over = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent == null ? Theme.Back : Parent.BackColor);
            Rectangle r = ClientRectangle;
            Color fill, text, frame;
            if (!Enabled) { fill = Quiet ? Theme.Back : Theme.PanelDown; text = Theme.Muted; frame = Quiet ? Theme.Back : Theme.Border; }
            else if (Primary) { fill = down ? Theme.AccentDown : over ? Theme.AccentHover : Theme.Accent; text = Color.White; frame = fill; }
            else if (Quiet) { fill = down ? Theme.PanelDown : over ? Theme.Panel : Theme.Back; text = over ? Theme.Heading : Theme.Text; frame = over ? Theme.Border : fill; }
            else { fill = down ? Theme.PanelDown : over ? Theme.PanelHover : Theme.Panel; text = Theme.Heading; frame = Theme.Border; }
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath p = Theme.Round(r, Theme.Radius))
            {
                using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, p);
                using (Pen pen = new Pen(frame)) g.DrawPath(pen, p);
            }
            g.SmoothingMode = SmoothingMode.Default;
            TextFormatFlags f = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            if (Quiet) { r.Inflate(-12, 0); f |= TextFormatFlags.Left; } else f |= TextFormatFlags.HorizontalCenter;
            TextRenderer.DrawText(g, Text, Font, r, text, f);
            if (Focused && ShowFocusCues && Enabled)
                using (Pen p = new Pen(Primary ? Color.White : Theme.Muted)) { p.DashStyle = DashStyle.Dot; g.DrawRectangle(p, r.X + 3, r.Y + 3, r.Width - 7, r.Height - 7); }
        }
    }

    // A thin progress bar in our colours. The one of Windows cannot be recoloured.
    public class Bar : Control
    {
        int at;

        public Bar()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            TabStop = false;
            Height = 6;
        }

        public int Value
        {
            get { return at; }
            set { int v = Math.Max(0, Math.Min(100, value)); if (v != at) { at = v; Invalidate(); } }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent == null ? Theme.Back : Parent.BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int rr = Math.Max(1, ClientSize.Height / 2 - 1);
            using (GraphicsPath p = Theme.Round(ClientRectangle, rr))
            using (SolidBrush b = new SolidBrush(Theme.Panel)) g.FillPath(b, p);
            int w = ClientSize.Width * at / 100;
            if (w >= rr * 2 + 2)
                using (GraphicsPath p = Theme.Round(new Rectangle(0, 0, w, ClientSize.Height), rr))
                using (SolidBrush b = new SolidBrush(Theme.Accent)) g.FillPath(b, p);
        }
    }

    // The picture across the top: as wide as the window, cut to its height, fading into the page at the bottom.
    public class Banner : Control
    {
        readonly Image art;

        public Banner(Image picture)
        {
            art = picture;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            TabStop = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Rectangle r = ClientRectangle;
            if (art == null)
            {
                using (LinearGradientBrush b = new LinearGradientBrush(r, Theme.Panel, Theme.Back, 90f)) g.FillRectangle(b, r);
            }
            else
            {
                int ch = Math.Min(art.Height, (int)((long)art.Width * r.Height / Math.Max(1, r.Width)));   // the rows of the picture that fit
                int cy = (art.Height - ch) * 40 / 100;                                                      // the title sits in the upper half
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                using (ImageAttributes a = new ImageAttributes())
                {
                    a.SetWrapMode(WrapMode.TileFlipXY);     // no light seam at the edges
                    g.DrawImage(art, r, 0, cy, art.Width, ch, GraphicsUnit.Pixel, a);
                }
            }
            int fade = Math.Min(40, r.Height / 4);
            Rectangle f = new Rectangle(r.X, r.Bottom - fade, r.Width, fade);
            using (LinearGradientBrush b = new LinearGradientBrush(f, Color.FromArgb(0, Theme.Back), Theme.Back, 90f))
            {
                b.WrapMode = WrapMode.TileFlipXY;
                g.FillRectangle(b, f);
            }
        }
    }

    public class Window : Form
    {
        readonly Manifest m;
        readonly string byHand;
        readonly TextBox vodka = new TextBox(), game = new TextBox();
        readonly RichTextBox log = Theme.Page();
        readonly FlatButton install = new FlatButton(), check = new FlatButton(), repair = new FlatButton(), remove = new FlatButton();
        readonly FlatButton steps = new FlatButton(), links = new FlatButton(), changes = new FlatButton();
        readonly FlatButton play = new FlatButton(), finish = new FlatButton(), more = new FlatButton();
        readonly FlatButton update = new FlatButton();
        readonly BackgroundWorker net = new BackgroundWorker();     // the update check and the download, beside the window
        string netDoing;         // "check", "download" or null
        bool netAsked;           // the player clicked Check for updates: then the answer is always said
        readonly FlatButton yes = new FlatButton(), no = new FlatButton(), cancel = new FlatButton();
        readonly CheckBox progress = new CheckBox();
        bool overNewer;      // only the question below sets it, for one run
        readonly Bar bar = new Bar();
        readonly Label status, now, percent;
        readonly BackgroundWorker work = new BackgroundWorker();
        readonly string where;   // the folder under VODKA\_backups that holds what was replaced
        Action<DialogResult> answer;     // what happens after the question on the page
        string about = "";       // the overview, as it stands in the box
        bool overview;           // the box shows it now
        string running = "";     // the work going on: install, changes, uninstall, check
        readonly List<Control> actions = new List<Control>(), asking = new List<Control>(), done = new List<Control>();

        public Window(Manifest manifest, string byHandText)
        {
            m = manifest;
            byHand = byHandText.Replace("\r\n", "\n").Replace("\n", "\r\n");     // the box shows only these as new lines
            Theme.Dress(this);
            Text = m.Edition + " " + m.Version;
            where = m.Local ? "Backup-Restore" : "Complete-Edition";

            // 900 x 760 at 100%. On a screen too low for that the picture gets lower first, then the box of text at the bottom.
            float dpi;
            using (Graphics g = CreateGraphics()) dpi = g.DpiY / 96f;
            int height = Math.Max(600, Math.Min(760, (int)(Screen.PrimaryScreen.WorkingArea.Height / dpi) - 48));
            int art = Math.Min(300, Math.Max(150, height - 460));
            ClientSize = new Size(900, height);
            MinimumSize = new Size(760, 560);
            StartPosition = FormStartPosition.CenterScreen;

            int x = Theme.Margin, right = ClientSize.Width - Theme.Margin, w = right - x;
            AnchorStyles wide = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            Banner top = new Banner(Theme.Picture("banner.png"));
            top.SetBounds(0, 0, ClientSize.Width, art);
            top.Anchor = wide;
            Controls.Add(top);

            Label title = Theme.Make(m.Edition, Theme.Heading, Theme.Title);
            int tw = TextRenderer.MeasureText(m.Edition, Theme.Title).Width + 4;
            title.SetBounds(x - 2, art + 4, tw, 36);
            Controls.Add(title);
            Label version = Theme.Make(m.Version, Theme.Accent, Theme.Title);
            version.SetBounds(x + tw + 6, art + 4, w - tw - 8, 36);
            version.Anchor = wide;
            Controls.Add(version);
            Label sub = Theme.Make(SubLine(), Theme.Muted, Theme.Small);
            sub.SetBounds(x, art + 42, w, 20);
            sub.Anchor = wide;
            Controls.Add(sub);

            Row("VODKA folder", vodka, art + 72, "vodka-continued.exe");
            Row("Game folder", game, art + 112, m.GameExe);

            status = Theme.Make("", Theme.TextBright, Theme.Body);
            status.SetBounds(x, art + 156, w, 44);
            status.Anchor = wide;
            Controls.Add(status);

            int y = art + 208, bh = 38;
            Put(install, m.Local ? "Put it back" : "Install", x, y, 160, bh, true, false, actions);
            Put(check, "Verify", install.Right + Theme.Gap, y, 110, bh, false, false, actions);
            if (m.Local) Put(remove, "Undo that", check.Right + Theme.Gap, y, 120, bh, false, false, actions);
            else
            {
                Put(repair, "Repair", check.Right + Theme.Gap, y, 110, bh, false, false, actions);
                Put(remove, "Uninstall", repair.Right + Theme.Gap, y, 120, bh, false, false, actions);
            }
            Put(play, "Play now", x, y, 160, bh, true, false, done);
            Put(finish, "Finish", play.Right + Theme.Gap, y, 110, bh, false, false, done);
            Put(more, "More options", finish.Right + Theme.Gap, y, 0, bh, false, true, done);
            Put(yes, "", x, y, 180, bh, true, false, asking);
            Put(no, "", yes.Right + Theme.Gap, y, 180, bh, false, false, asking);
            Put(cancel, "Cancel", no.Right + Theme.Gap, y, 110, bh, false, false, asking);
            y += bh + 6;
            if (m.Local)
            {
                progress.Text = "Also put back my saves and progress (what I played since then is set aside, not deleted)";
                progress.FlatStyle = FlatStyle.Flat;
                progress.ForeColor = Theme.Text;
                progress.FlatAppearance.BorderColor = Theme.Border;
                progress.FlatAppearance.CheckedBackColor = Theme.Panel;
                progress.FlatAppearance.MouseOverBackColor = Theme.Panel;
                progress.FlatAppearance.MouseDownBackColor = Theme.PanelDown;
                progress.SetBounds(x, y + 6, w, 24);
                progress.Anchor = wide;
                Controls.Add(progress);
                actions.Add(progress);
                Put(steps, "Setup guide", x - 12, y + 34, 0, 32, false, true, actions);
                y += 66;
            }
            else
            {
                Put(links, "Get the other mods", x - 12, y, 0, 32, false, true, actions);
                Put(changes, "Add our small changes", links.Right + 4, y, 0, 32, false, true, actions);
                Put(steps, "Setup guide", changes.Right + 4, y, 0, 32, false, true, actions);
                if (CanUpdate) Put(update, "Check for updates", steps.Right + 4, y, 0, 32, false, true, actions);
                y += 32;
            }
            y += 14;

            bar.SetBounds(x, y, w, 6);
            bar.Anchor = wide;
            Controls.Add(bar);
            now = Theme.Make("", Theme.Muted, Theme.Small);
            now.SetBounds(x, y + 12, w - 60, 20);
            now.Anchor = wide;
            Controls.Add(now);
            percent = Theme.Make("", Theme.Muted, Theme.Small);
            percent.TextAlign = ContentAlignment.TopRight;
            percent.SetBounds(right - 56, y + 12, 56, 20);
            percent.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            Controls.Add(percent);
            y += 42;

            Panel logFrame = Theme.Frame(log);
            logFrame.SetBounds(x, y, w, Math.Max(80, ClientSize.Height - Theme.Margin - y));
            logFrame.Anchor = wide | AnchorStyles.Bottom;
            Controls.Add(logFrame);
            if (logFrame.Bottom + Theme.Margin > ClientSize.Height) ClientSize = new Size(ClientSize.Width, logFrame.Bottom + Theme.Margin);

            vodka.Text = Vodka.Find(Places(Vodka.Folders));
            game.Text = Guess(new string[] { "Games\\Grand Theft Auto VI\\game", "Grand Theft Auto VI\\game", "Games\\Grand Theft Auto VI", "Grand Theft Auto VI" }, m.GameExe);

            install.Click += delegate { StartInstall(false); };
            repair.Click += delegate { StartInstall(true); };
            check.Click += delegate { Run("check"); };
            remove.Click += delegate { StartUninstall(); };
            steps.Click += delegate { log.Text = byHand; log.Select(0, 0); };
            links.Click += delegate { OpenLinks(); };
            changes.Click += delegate { Run("changes"); };
            play.Click += delegate { Play(); };
            finish.Click += delegate { Close(); };
            more.Click += delegate { Mode(actions); Overview(); Status(); };
            update.Click += delegate { CheckUpdate(true); };
            net.WorkerReportsProgress = true;
            net.DoWork += NetWork;
            net.ProgressChanged += delegate(object s, ProgressChangedEventArgs e)
            {
                bar.Value = Math.Max(0, Math.Min(100, e.ProgressPercentage));
                percent.Text = bar.Value + "%";
                now.Text = (string)e.UserState;
            };
            net.RunWorkerCompleted += NetDone;
            yes.Click += delegate { Answer(DialogResult.Yes); };
            no.Click += delegate { Answer(DialogResult.No); };
            cancel.Click += delegate { Answer(DialogResult.Cancel); };
            vodka.TextChanged += delegate { Status(); Base(); };
            game.TextChanged += delegate { Status(); Base(); };
            log.TextChanged += delegate { overview = false; };      // Overview and Base set it again
            work.WorkerReportsProgress = true;
            work.DoWork += Work;
            work.ProgressChanged += delegate(object s, ProgressChangedEventArgs e)
            {
                if (e.ProgressPercentage < 0) { Say((string)e.UserState); return; }
                bar.Value = e.ProgressPercentage;
                percent.Text = Math.Min(100, e.ProgressPercentage) + "%";
                now.Text = Phase(running, e.ProgressPercentage, (string)e.UserState);
            };
            work.RunWorkerCompleted += Finished;
            FormClosing += delegate(object s, FormClosingEventArgs e)
            {
                if (work.IsBusy || netDoing == "download") { e.Cancel = true; Say("Still working. The window closes when this is done."); }
            };
            Mode(actions);
            Overview();
            Status();
            Shown += delegate { install.Focus(); if (CanUpdate) CheckUpdate(false); };
        }

        // Only the installer that people download: it knows its repo and whether it is the snow version or the other.
        bool CanUpdate { get { return !m.Local && m.Updates.Length > 0 && Updater.Kind(m.Version).Length > 0; } }

        // Asks GitHub's public list of releases whether a newer version of the same kind is out. Nothing is downloaded here.
        void CheckUpdate(bool asked)
        {
            if (net.IsBusy || work.IsBusy || answer != null) return;
            netAsked = asked;
            netDoing = "check";
            if (asked) Tell("Asking GitHub for the newest version.");
            net.RunWorkerAsync(null);
        }

        void NetWork(object sender, DoWorkEventArgs e)
        {
            Release r = e.Argument as Release;
            if (r == null) { e.Result = Updater.Newer(m, new GitHubNet()); return; }
            string kind = Updater.Kind(m.Version);
            string into = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "HustleCity-Complete-Edition-" + r.Version + "-" + kind);
            e.Result = Updater.Download(r, kind, into, new GitHubNet(), delegate(int p, string t) { net.ReportProgress(p, t); });
        }

        void NetDone(object sender, RunWorkerCompletedEventArgs e)
        {
            string did = netDoing;
            netDoing = null;
            if (did == "download")
            {
                Buttons(true);
                if (e.Error != null)
                {
                    now.Text = "Stopped";
                    Say("Stopped: " + e.Error.Message);
                    Say("This version works on as it is. The new one is also on the release page, to download by hand.");
                    Tell("The update was not downloaded: " + FirstLine(e.Error.Message));
                    return;
                }
                string exe = (string)e.Result;
                Say("Downloaded and checked against SHA256SUMS.txt: " + exe);
                try
                {
                    ProcessStartInfo i = new ProcessStartInfo(exe);
                    i.WorkingDirectory = Path.GetDirectoryName(exe);
                    i.UseShellExecute = true;
                    using (Process p = Process.Start(i)) { }
                    Close();
                }
                catch (Exception x) { Say(x.Message); Tell("The new installer is downloaded but did not start. Start it yourself: " + exe); }
                return;
            }
            if (e.Error != null)
            {
                // by itself at the start: no connection is nobody's problem, the installer works without one
                if (netAsked) Tell("GitHub could not be asked: " + FirstLine(e.Error.Message) + " Nothing was changed; this version works as it is.");
                return;
            }
            Release r = (Release)e.Result;
            if (r == null) { if (netAsked) Tell("This is the newest version (" + m.Version + ")."); return; }
            if (work.IsBusy || answer != null || !install.Visible) return;      // in the middle of something else: Check for updates asks again
            log.Clear();
            Say("You have " + m.Version + ". On GitHub: " + r.Version + (r.Page.Length > 0 ? "  (" + r.Page + ")" : ""));
            Say("");
            Say("Yes: the new installer and its part file are downloaded from GitHub into a new folder beside this program, compared with the SHA256SUMS.txt of that release, and started. Nothing about you or your PC is sent. Your game folders are not touched before you click Install in the new one.");
            Say("");
            Say("Not now: this version works on as it is. Check for updates under the buttons asks again.");
            Ask("Version " + r.Version + " is out. Download it from GitHub and start it?", "Yes, download", "Not now", delegate(DialogResult a)
            {
                if (a != DialogResult.Yes) { Overview(); return; }
                log.Clear();
                bar.Value = 0;
                percent.Text = "";
                Buttons(false);
                netDoing = "download";
                Tell("Downloading version " + r.Version + ". Leave the window open.");
                net.RunWorkerAsync(r);
            });
        }

        string SubLine()
        {
            long all = 0;
            foreach (FileItem f in m.Files) all += f.Size;
            return (m.Local ? "Your own backup, made " : "Built ") + m.Built + " for GTA VI " + m.GameBuild + "  \u00B7  " + m.Files.Count + " files, " + (all >> 20) + " MB";
        }

        void Row(string title, TextBox box, int y, string file)
        {
            int x = Theme.Margin, right = ClientSize.Width - Theme.Margin, bw = 110, lw = 120;
            Label l = Theme.Make(title, Theme.Muted, Theme.Body);
            l.SetBounds(x, y + 6, lw, 22);
            Panel frame = Theme.Frame(box);
            frame.SetBounds(x + lw, y, right - bw - Theme.Gap - x - lw, 32);
            frame.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            FlatButton b = new FlatButton();
            b.Text = "Browse";
            b.SetBounds(right - bw, y, bw, 32);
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
            Controls.Add(frame);
            Controls.Add(b);
        }

        void Put(FlatButton b, string text, int x, int y, int w, int h, bool primary, bool quiet, List<Control> group)
        {
            b.Text = text;
            b.Primary = primary;
            b.Quiet = quiet;
            if (w == 0) w = TextRenderer.MeasureText(text, b.Font).Width + 24;
            b.SetBounds(x, y, w, h);
            Controls.Add(b);
            group.Add(b);
        }

        // The page has three states in the same place: the actions, a question, and the end.
        void Mode(List<Control> shown)
        {
            foreach (List<Control> g in new List<Control>[] { actions, asking, done })
                foreach (Control c in g) c.Visible = g == shown;
        }

        // The buttons of a group that are shown, one beside the other: no hole where a hidden one would be.
        static void Line(List<Control> group)
        {
            int x = group[0].Left;
            foreach (Control c in group) if (c.Visible) { c.Left = x; x = c.Right + Theme.Gap; }
        }

        // These folders on every fixed drive.
        static List<string> Places(string[] folders)
        {
            List<string> l = new List<string>();
            foreach (DriveInfo d in DriveInfo.GetDrives())
                if (d.DriveType == DriveType.Fixed && d.IsReady)
                    foreach (string f in folders) l.Add(Path.Combine(d.RootDirectory.FullName, f));
            return l;
        }

        static string Guess(string[] folders, string file)
        {
            foreach (string p in Places(folders)) if (File.Exists(Path.Combine(p, file))) return p;
            return "";
        }

        void Say(string s) { log.AppendText(s + "\r\n"); }

        // One sentence: what is the case, and what to do next.
        void Status()
        {
            if (work.IsBusy || answer != null) return;
            string v = vodka.Text.Trim(), g = game.Text.Trim();
            string go = m.Local ? "Put it back" : "Install";
            if (v.Length == 0 && g.Length == 0) Tell("Pick the VODKA folder and the game folder, then click " + go + ".");
            else if (v.Length == 0) Tell("Pick the VODKA folder, then click " + go + ".");
            else if (g.Length == 0) Tell("Pick the game folder, then click " + go + ".");
            else if (!Directory.Exists(v)) Tell("There is no such VODKA folder. Pick the right one, then click " + go + ".");
            else if (!Directory.Exists(g)) Tell("There is no such game folder. Pick the right one, then click " + go + ".");
            else if (Files.Running(m.Closed).Count > 0) Tell("The game is running. Close it, then click " + go + ".");
            else if (Missing().Length > 0) Tell(Missing() + " not in that folder yet. Click Get the other mods, get " + (Missing().EndsWith("are") ? "them from their authors" : "it from its author") + ", then click Install.");
            else if (Installed(v)) Tell(m.Local ? "This backup is in place. Verify checks it; Undo that goes back to before it." : "The pack is installed. Verify checks it, Repair puts any file back, Uninstall takes it all out.");
            else if (!m.Local && Make().Needs().Count > 0) Tell("You can install. First read what is in the box below.");
            else Tell(m.Local ? "Ready. Click Put it back to go back to this backup." : "Ready. Click Install to put the mod pack in.");
        }

        // The needed mods that are not there: "VODKA 0.9.2 and VISE 1.2.0 are", "VISE 1.2.0 is", or nothing.
        string Missing()
        {
            if (m.Local) return "";
            Setup s = Make();
            List<string> l = new List<string>();
            foreach (LinkItem x in m.Links) if (x.Needed && x.Look.Count > 0 && !s.IsThere(x)) l.Add(x.Name + " " + x.Version);
            return l.Count == 0 ? "" : string.Join(" and ", l.ToArray()) + (l.Count == 1 ? " is" : " are");
        }

        // What is to be said about VODKA and VISE, on top of the overview. Asked again when a folder changes.
        void Base()
        {
            if (m.Local || work.IsBusy || answer != null || !overview) return;
            string v = vodka.Text.Trim(), g = game.Text.Trim();
            string told = "";
            if (Directory.Exists(v) && Directory.Exists(g)) told = string.Join("\r\n\r\n", Make().Needs().ToArray());
            log.Text = (told.Length == 0 ? "" : told + "\r\n\r\n") + about;
            log.Select(0, 0);
            overview = true;
        }

        bool Installed(string v)
        {
            string f = Path.Combine(v, "_backups", where);
            if (!Directory.Exists(f)) return false;
            foreach (string d in Directory.GetDirectories(f)) if (File.Exists(Path.Combine(d, "journal.txt"))) return true;
            return false;
        }

        void Tell(string sentence) { status.Text = sentence; }

        void Overview()
        {
            SortedDictionary<string, long[]> by = new SortedDictionary<string, long[]>(StringComparer.OrdinalIgnoreCase);
            foreach (FileItem f in m.Files)
            {
                if (!by.ContainsKey(f.Mod)) by[f.Mod] = new long[2];
                by[f.Mod][0]++;
                by[f.Mod][1] += f.Size;
            }
            StringBuilder b = new StringBuilder();
            if (m.Local) b.AppendLine("Your own backup. Never pass it on. Your saves and progress are in it, and only go back with the tick above.");
            else
            {
                b.AppendLine("How it goes:");
                b.AppendLine("  1. Get the other mods: VODKA Continued first, then VISE, each from its author's page. They are not in this pack.");
                b.AppendLine("  2. Install.");
                b.AppendLine("  3. Get the other mods you want.");
                b.AppendLine("  4. Add our small changes.");
                b.AppendLine();
                b.AppendLine("What it changes: it puts " + m.Files.Count + " files into the two folders above, nothing anywhere else. The files come from the part file beside this program, and nothing in Windows is changed.");
                if (CanUpdate) b.AppendLine("When it starts, it asks GitHub once whether a newer version is out: the public list of this project's releases, and nothing about you or your PC is sent. A newer one is downloaded only after your yes.");
                foreach (FileItem f in m.Files) if (f.KeepAs.Length > 0) b.AppendLine("One file of the game is swapped: " + f.Path + " (" + f.Mod + "). The game's own is kept beside it as " + f.KeepAs + ".");
                b.AppendLine("Your saves and progress are not touched. Settings files you already have stay yours.");
            }
            b.AppendLine("Everything that gets replaced is kept in VODKA\\_backups\\" + where + ", so " + (m.Local ? "Undo that" : "Uninstall") + " puts it back.");
            b.AppendLine();
            b.AppendLine("In this pack:");
            foreach (KeyValuePair<string, long[]> k in by) b.AppendLine("  " + k.Key + ": " + k.Value[0] + " files, " + (k.Value[1] / 1048576.0).ToString("0.0") + " MB");
            about = b.ToString();
            log.Text = about;
            log.Select(0, 0);
            overview = true;
            Base();
        }

        Setup Make()
        {
            Setup s = new Setup(m, AppDomain.CurrentDomain.BaseDirectory, vodka.Text.Trim(), game.Text.Trim());
            s.WithProgress = progress.Checked;
            s.OverNewer = overNewer;
            return s;
        }

        // The author's page opens in the browser. Nothing is downloaded from here.
        void OpenLinks()
        {
            Setup s = null;
            try { if (vodka.Text.Trim().Length > 0 && game.Text.Trim().Length > 0) s = Make(); }
            catch (Exception e) { Say(e.Message); }
            using (LinkWindow w = new LinkWindow(m, s)) w.ShowDialog(this);
            Status();
            Base();
        }

        bool Ready()
        {
            if (vodka.Text.Trim().Length > 0 && game.Text.Trim().Length > 0) return true;
            Tell("Pick both folders first.");
            return false;
        }

        // What stands in the way goes into the box; the first line of it is the sentence on top.
        void InTheWay(List<string> bad)
        {
            log.Text = string.Join("\r\n", bad.ToArray()) + "\r\n";
            Tell(bad[0]);
        }

        // A question on the page itself, in place of the buttons. The long part of it, if any, is in the box below.
        void Ask(string question, string yesText, string noText, Action<DialogResult> then)
        {
            answer = then;
            Tell(question);
            yes.Text = yesText;
            no.Text = noText ?? "";
            Mode(asking);
            no.Visible = noText != null;
            Line(asking);
            vodka.Enabled = game.Enabled = false;
            yes.Focus();
        }

        void Answer(DialogResult r)
        {
            Action<DialogResult> then = answer;
            answer = null;
            vodka.Enabled = game.Enabled = true;
            Mode(actions);
            Status();
            if (then != null) then(r);
        }

        void StartInstall(bool again)
        {
            if (!Ready()) return;
            try
            {
                Setup s = Make();
                List<string> bad = s.InstallProblems();
                if (bad.Count > 0) { InTheWay(bad); return; }
                overNewer = false;
                List<string> notes = s.Notes();
                log.Clear();
                Say("Into: " + vodka.Text.Trim());
                Say("And:  " + game.Text.Trim());
                if (notes.Count > 0) { Say(""); Say("Good to know:"); foreach (string n in notes) Say("  - " + n); }
                string found = m.Local ? "" : s.Found();
                int old = m.Local ? 0 : s.Leftovers().Count;
                if (found.Length > 0) { Say(""); Say("Found: " + found); }
                if (old > 0) { Say("The old files:"); foreach (string p in s.Leftovers()) Say("  " + p); }
                string q = old > 0 ? "An older HustleCity is in this folder. Update it: move its " + old + " old files to the backup folder and put in what is missing or changed? Your progress and settings stay."
                    : again ? "Put back every file of the pack that is missing or changed? Your settings, saves and progress stay."
                    : m.Local ? "Put this backup back into the two folders above? Everything that gets replaced is kept."
                    : "Put " + m.Files.Count + " files into the two folders above? Everything that gets replaced is kept, and settings files that are there stay.";
                Ask(q, again ? "Yes, repair" : m.Local ? "Yes, put it back" : "Yes, install", null, delegate(DialogResult r)
                {
                    if (r != DialogResult.Yes) { Overview(); return; }
                    if (!progress.Checked) { Run("install"); return; }
                    AskNewer(s.NewerProgress(), "are newer than the ones in this backup", delegate(bool go) { if (go) Run("install"); else Overview(); });
                });
            }
            catch (Exception e) { Say(e.Message); Tell(FirstLine(e.Message)); }
        }

        void StartUninstall()
        {
            if (!Ready()) return;
            try
            {
                List<string> bad = Make().UninstallProblems();
                if (bad.Count > 0) { InTheWay(bad); return; }
                log.Clear();
                if (!m.Local) { Say("Realistic Trunks: take the extra bags out of your trunks in the game first, and save."); Say(""); }
                Say("Everything this program put in comes out, and what was there before goes back.");
                string q = m.Local ? "Go back to how it was before the backup was put in?" : "Take out everything this installer put in, and put back what was there before?";
                Ask(q, m.Local ? "Yes, undo it" : "Yes, uninstall", null, delegate(DialogResult r)
                {
                    if (r != DialogResult.Yes) { Overview(); return; }
                    if (!m.Local) { Run("uninstall"); return; }
                    AskNewer(Make().PlayedSince(), "were written after the backup was put back", delegate(bool go) { if (go) Run("uninstall"); else Overview(); });
                });
            }
            catch (Exception e) { Say(e.Message); Tell(FirstLine(e.Message)); }
        }

        // Yes: the older ones go over them. No: these stay, the rest goes on. Cancel: nothing at all.
        void AskNewer(List<string> newer, string how, Action<bool> then)
        {
            overNewer = false;
            if (newer.Count == 0) { then(true); return; }
            log.Clear();
            Say(newer.Count + " of your saves and progress files " + how + ":");
            foreach (string n in newer) Say("  " + n);
            Say("");
            Say("Older ones in: these are set aside (not deleted) and the older ones take their place. Keep mine: these stay as they are, the rest goes on.");
            Ask("Put the OLDER saves and progress in the place of these " + newer.Count + "? You lose what you played since then.", "Older ones in", "Keep mine", delegate(DialogResult r)
            {
                overNewer = r == DialogResult.Yes;
                then(r != DialogResult.Cancel);
            });
        }

        void Run(string what)
        {
            if (!Ready() || work.IsBusy) return;
            log.Clear();
            bar.Value = 0;
            percent.Text = "";
            running = what;
            Buttons(false);
            Tell(what == "install" ? "Installing. This takes a few minutes; leave the window open." : what == "uninstall" ? "Taking the files out. Leave the window open." : what == "changes" ? "Adding our small changes." : "Checking every file against the pack.");
            now.Text = Phase(what, 0, "");
            try { work.RunWorkerAsync(new object[] { what, Make() }); }
            catch (Exception e) { Say(e.Message); Buttons(true); Status(); }
        }

        void Buttons(bool on)
        {
            foreach (Control c in actions) c.Enabled = on;
            vodka.Enabled = game.Enabled = on;
        }

        // What the bar is doing, in words a player understands. The detail from the engine follows in the same line.
        static string Phase(string what, int p, string detail)
        {
            string phase;
            if (p >= 100) phase = "Done";
            else if (what == "check") phase = "Verifying the installed files";
            else if (what == "uninstall") phase = "Taking the files out and putting the old ones back";
            else if (what == "changes") phase = "Adding our small changes";
            else if (p < 15) phase = "Checking the downloaded parts";
            else if (p < 30) phase = "Looking at what is there already";
            else if (p < 75) phase = "Unpacking the files";
            else phase = "Putting the files in place";
            return detail.Length == 0 || detail == "Done" || detail.StartsWith("Looking at") ? phase : phase + "  \u00B7  " + detail;
        }

        void Work(object sender, DoWorkEventArgs e)
        {
            object[] a = (object[])e.Argument;
            string what = (string)a[0];
            Setup s = (Setup)a[1];
            s.Log = delegate(string t) { work.ReportProgress(-1, t); };
            s.Progress = delegate(int p, string t) { work.ReportProgress(p, t); };
            // what goes into the box, the sentence on top, and whether the game can be played now
            if (what == "install")
            {
                int put = s.Install();
                List<string> needs = s.Needs();
                bool ready = s.Playable();
                e.Result = new object[] { (needs.Count > 0 ? "\r\n" + string.Join("\r\n\r\n", needs.ToArray()) + "\r\n" : "") + (m.Local ? "\r\n" + put + " files put in.\r\n\r\n" + byHand : "\r\nMore options brings the other buttons back. The setup guide says how it goes on, with the mods from their authors."),
                    m.Local ? "Done. Your backup is back in place." : ready ? "Installed. Click More options, then Add our small changes. After that you can play." : "Installed, but something is missing before you can play. It is named in the box below.", ready };
            }
            else if (what == "changes") { int n = s.AddChanges(); e.Result = new object[] { n + " files changed.", n == 0 ? "Nothing to change: our changes are in already, or the mods they belong to are not there yet." : "Done. Our small changes are in.", true }; }
            else if (what == "uninstall") e.Result = new object[] { s.Uninstall() + " files taken out or put back.", m.Local ? "Done. Everything is as it was before the backup went in." : "Done. Everything is as it was before the install.", false };
            else
            {
                CheckResult r = s.Check();
                int off = r.Missing.Count + r.Changed.Count;
                List<string> needs = s.Needs();
                e.Result = new object[] { (needs.Count > 0 ? string.Join("\r\n\r\n", needs.ToArray()) + "\r\n\r\n" : "") + Program.Tell(r), off == 0 && !s.Playable() ? "Our " + r.Good + " files are in place, but something from another author is missing. It is named in the box below." : off == 0 ? "All " + r.Good + " files are in place and as they should be." : off + " files are missing or changed; the list is below. Click " + (m.Local ? "Put it back" : "Repair") + " to put them right.", false };
            }
        }

        void Finished(object sender, RunWorkerCompletedEventArgs e)
        {
            overNewer = false;
            Buttons(true);
            if (e.Error != null)
            {
                now.Text = "Stopped";
                Say("Stopped: " + e.Error.Message);
                Tell("Stopped: " + FirstLine(e.Error.Message));
                return;
            }
            object[] r = (object[])e.Result;
            now.Text = "Done";
            bar.Value = 100;
            percent.Text = "100%";
            Say((string)r[0]);
            log.Select(0, 0);
            log.ScrollToCaret();
            Tell((string)r[1]);
            if (running == "check") return;      // a look at the files: the actions stay
            Mode(done);
            play.Visible = (bool)r[2];
            Line(done);
            finish.Focus();
        }

        // Opens VODKA's launcher, then this window goes.
        void Play()
        {
            string exe = Vodka.Start(vodka.Text.Trim());
            if (exe == null) { Tell("There is no VODKA in the VODKA folder, so the game cannot be started from here."); return; }
            try
            {
                ProcessStartInfo i = new ProcessStartInfo(exe);
                i.WorkingDirectory = Path.GetDirectoryName(exe);
                i.UseShellExecute = true;
                using (Process p = Process.Start(i)) { }
                Close();
            }
            catch (Exception e) { Say(e.Message); Tell("The game did not start: " + FirstLine(e.Message)); }
        }

        static string FirstLine(string s)
        {
            int i = s.IndexOf('\n');
            return (i < 0 ? s : s.Substring(0, i)).Trim();
        }
    }

    public class LinkWindow : Form
    {
        readonly Manifest m;
        readonly Setup setup;
        readonly ListView list = new ListView();
        readonly RichTextBox about = Theme.Page();
        readonly FlatButton open = new FlatButton(), again = new FlatButton(), close = new FlatButton();

        public LinkWindow(Manifest manifest, Setup s)
        {
            m = manifest;
            setup = s;
            Theme.Dress(this);
            Text = "Get these from their authors";
            ClientSize = new Size(820, 560);
            MinimumSize = new Size(640, 420);
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MinimizeBox = false;
            int x = Theme.Margin, w = ClientSize.Width - 2 * Theme.Margin;
            AnchorStyles wide = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            Label title = Theme.Make("Get these from their authors", Theme.Heading, Theme.Title);
            title.SetBounds(x - 2, 20, w, 36);
            title.Anchor = wide;
            Label sub = Theme.Make("These mods are not in the pack. Pick one to read about it, then open its page and download it the way that page wants it.", Theme.Muted, Theme.Body);
            sub.SetBounds(x, 60, w, 22);
            sub.Anchor = wide;

            list.SetBounds(x, 98, w, 262);
            list.Anchor = wide | AnchorStyles.Bottom;
            list.View = View.Details;
            list.FullRowSelect = true;
            list.MultiSelect = false;
            list.HideSelection = false;
            list.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            list.BorderStyle = BorderStyle.FixedSingle;
            list.BackColor = Theme.Field;
            list.ForeColor = Theme.Text;
            list.Font = Theme.Body;
            list.OwnerDraw = true;
            Theme.Dark(list);
            list.DrawColumnHeader += DrawHeader;
            list.DrawSubItem += DrawCell;
            list.DrawItem += delegate(object o, DrawListViewItemEventArgs e) { };   // the cells draw the row
            list.Columns.Add("Mod", 236);
            list.Columns.Add("Author", 200);
            list.Columns.Add("Version we use", 110);
            list.Columns.Add("Needed", 80);
            list.Columns.Add("Installed", 100);
            list.Resize += delegate { Fit(); };

            Panel frame = Theme.Frame(about);
            frame.SetBounds(x, 372, w, 112);
            frame.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

            open.Text = "Open its page";
            open.Primary = true;
            open.SetBounds(x, 500, 160, 38);
            open.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            open.Enabled = false;
            again.Text = "Look again";
            again.SetBounds(x + 160 + Theme.Gap, 500, 130, 38);
            again.Anchor = open.Anchor;
            close.Text = "Close";
            close.SetBounds(ClientSize.Width - Theme.Margin - 110, 500, 110, 38);
            close.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            close.DialogResult = DialogResult.Cancel;
            CancelButton = close;

            Controls.Add(title);
            Controls.Add(sub);
            Controls.Add(list);
            Controls.Add(frame);
            Controls.Add(open);
            Controls.Add(again);
            Controls.Add(close);
            list.SelectedIndexChanged += delegate { ShowOne(); };
            list.DoubleClick += delegate { OpenPage(); };
            open.Click += delegate { OpenPage(); };
            again.Click += delegate { Fill(); };
            Fill();
        }

        // The last column takes the rest of the width: no bare end in the header, no scroll bar sideways.
        void Fit()
        {
            int rest = list.ClientSize.Width;
            for (int i = 0; i < 4; i++) rest -= list.Columns[i].Width;
            if (rest >= 60 && list.Columns[4].Width != rest) list.Columns[4].Width = rest;
        }

        void DrawHeader(object sender, DrawListViewColumnHeaderEventArgs e)
        {
            using (SolidBrush b = new SolidBrush(Theme.Panel)) e.Graphics.FillRectangle(b, e.Bounds);
            using (Pen p = new Pen(Theme.Border)) e.Graphics.DrawLine(p, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
            Rectangle r = e.Bounds;
            r.Inflate(-8, 0);
            TextRenderer.DrawText(e.Graphics, e.Header.Text, Theme.Small, r, Theme.Muted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        void DrawCell(object sender, DrawListViewSubItemEventArgs e)
        {
            bool picked = e.Item.Selected;
            using (SolidBrush b = new SolidBrush(picked ? Theme.Panel : Theme.Field)) e.Graphics.FillRectangle(b, e.Bounds);
            Rectangle r = e.Bounds;
            r.Inflate(-8, 0);
            Color c = e.ColumnIndex == 0 || picked ? Theme.Heading : Theme.Text;
            if (e.ColumnIndex == 4) c = e.SubItem.Text == "yes" ? Theme.Text : e.SubItem.Text == "no" || e.SubItem.Text == "not whole" ? Theme.AccentHover : Theme.Muted;
            TextRenderer.DrawText(e.Graphics, e.SubItem.Text, Theme.Body, r, c, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        void Fill()
        {
            list.Items.Clear();
            foreach (LinkItem l in m.Links)
            {
                string there = "look yourself";
                if (l.Look.Count > 0 && setup != null)
                {
                    LinkState s = setup.Look(l);
                    there = !s.There ? "no" : !s.Whole ? "not whole" : s.Version.Length > 0 && s.Version != l.Version ? "yes, " + s.Version : "yes";
                }
                ListViewItem i = new ListViewItem(new string[] { l.Name, l.Author, l.Version, l.Needed ? "needed" : "optional", there });
                i.Tag = l;
                list.Items.Add(i);
            }
            Fit();
            about.Text = setup == null ? "Pick both folders in the main window first, and the Installed column says which ones are there already." : "Pick a mod to read about it.";
            open.Enabled = false;
        }

        LinkItem Picked() { return list.SelectedItems.Count == 0 ? null : (LinkItem)list.SelectedItems[0].Tag; }

        void ShowOne()
        {
            LinkItem l = Picked();
            open.Enabled = l != null && l.Url.Length > 0;
            if (l == null) return;
            StringBuilder b = new StringBuilder();
            if (setup != null) foreach (string t in setup.Look(l).Told) b.AppendLine(t);
            b.AppendLine(l.What);
            b.AppendLine("Page: " + (l.Url.Length > 0 ? l.Url : "none known"));
            b.AppendLine("Where it goes: " + l.Where);
            if (l.Settings.Length > 0) b.AppendLine("Settings: " + l.Settings);
            if (l.Note.Length > 0) b.AppendLine(l.Note);
            about.Text = b.ToString();
            about.Select(0, 0);
        }

        void OpenPage()
        {
            LinkItem l = Picked();
            if (l == null || !l.Url.StartsWith("https://", StringComparison.Ordinal)) return;
            try { using (Process p = Process.Start(l.Url)) { } }
            catch (Exception e) { about.Text = l.Url + "\r\n" + e.Message; }
        }
    }
}
