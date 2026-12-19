// The setup window. The work is done in Installer.cs.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("OpenCode as Claude Setup")]
[assembly: AssemblyProduct("OpenCode as Claude (unofficial)")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace ClaudeKit
{
    internal class SetupWindow : Form
    {
        private static readonly Color Clay = Color.FromArgb(178, 82, 48), Cream = Color.FromArgb(250, 249, 245), Muted = Color.FromArgb(94, 93, 89);
        private readonly Installer installer = new Installer(null);
        private readonly FlowLayoutPanel page = new FlowLayoutPanel();
        private readonly Button start = new Button(), close = new Button();
        private readonly Label title = new Label(), status = new Label();
        private readonly Dictionary<Part, CheckBox> boxes = new Dictionary<Part, CheckBox>();
        private readonly bool uninstall;
        private readonly float scale;
        private readonly ProgressBar bar = new ProgressBar();
        private bool removed, running;

        [DllImport("user32.dll")] private static extern bool SetProcessDPIAware();

        [STAThread]
        private static int Main(string[] args)
        {
            string test = args.FirstOrDefault(a => a.StartsWith("/test:"));
            if (test != null) return Test(Path.GetFullPath(test.Substring(6)), args);
            bool first;
            using (new Mutex(true, "OpenCodeAsClaudeSetup", out first))
            {
                if (!first) return 1;
                SetProcessDPIAware();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new SetupWindow(args.Contains("/uninstall")));
            }
            return 0;
        }

        // Works inside a folder of its own and touches nothing else. Used by test.ps1.
        private static int Test(string dir, string[] args)
        {
            Directory.CreateDirectory(dir);
            var i = new Installer(dir);
            using (var file = new StreamWriter(Path.Combine(dir, "test.log"), true) { AutoFlush = true })
            {
                i.Log = file.WriteLine;
                // Obscura is a large download, so it is tested only on request: /obscura, or /obscura:file for a copy on this computer.
                string obscura = args.FirstOrDefault(a => a == "/obscura" || a.StartsWith("/obscura:"));
                if (obscura != null && obscura.Length > 9) i.ObscuraZip = Path.GetFullPath(obscura.Substring(9));
                if (args.Contains("/uninstall")) i.Uninstall(); else i.Install(obscura != null ? Part.All : Part.All & ~Part.Obscura);
            }
            return i.Problems.Count;
        }

        private SetupWindow(bool uninstall)
        {
            this.uninstall = uninstall;
            using (Graphics g = CreateGraphics()) scale = g.DpiX / 96f;
            Text = Installer.Product;
            Font = new Font("Segoe UI", 10f);
            BackColor = Cream;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(Px(660), Math.Min(Px(750), Screen.PrimaryScreen.WorkingArea.Height - Px(50)));
            Padding = new Padding(Px(20));

            title.Dock = DockStyle.Top; title.Font = new Font("Georgia", 18f); title.Height = Px(46);
            title.Text = uninstall ? "Remove " + Installer.Product : Installer.Product;
            status.Dock = DockStyle.Top; status.Height = Px(48); status.ForeColor = Muted;
            status.Text = uninstall
                ? "This removes the kit and restores your settings. OpenCode, your chats and files you changed stay."
                : "Gives OpenCode Desktop a warm look and a way of working inspired by Claude Code. Unofficial: not made by Anthropic or OpenCode.";

            page.Dock = DockStyle.Fill; page.FlowDirection = FlowDirection.TopDown; page.WrapContents = false; page.AutoScroll = true;
            if (!uninstall) AddChoices();

            var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft, Height = Px(54), Padding = new Padding(0, Px(12), 0, 0) };
            Style(start, uninstall ? "Remove" : "Install", true); Style(close, "Cancel", false);
            buttons.Controls.Add(close); buttons.Controls.Add(start);
            start.Click += delegate { Run(); };
            close.Click += delegate { Close(); };
            AcceptButton = start; CancelButton = close;
            bar.Dock = DockStyle.Bottom; bar.Height = Px(8); bar.Visible = false;
            FormClosing += OnClosingWindow;

            Controls.Add(page); Controls.Add(bar); Controls.Add(buttons); Controls.Add(status); Controls.Add(title);
            FormClosed += delegate { RemoveSelf(); };
        }

        private int Px(int value) { return (int)(value * scale); }

        private void Style(Button b, string text, bool main)
        {
            b.Text = text; b.AutoSize = true; b.MinimumSize = new Size(Px(110), Px(36)); b.FlatStyle = FlatStyle.Flat;
            b.BackColor = main ? Clay : Color.White;
            b.ForeColor = main ? Color.White : Color.Black;
            b.FlatAppearance.BorderColor = main ? Clay : Color.Silver;
        }

        private void AddChoices()
        {
            if (Installer.FindOpenCode() == null)
                Line("OpenCode Desktop was not found. Get it from opencode.ai. You can install this kit before or after it.", Color.Firebrick, false);
            string model = installer.CurrentModel();
            Choice(Part.Look, "Claude Style look", "Cream or charcoal colours, serif replies, rounded message box and a greeting.", true);
            Choice(Part.Commands, "Commands and agents", "/fix, /commit, /pr, /test, /simplify, /security-review, /explain and /remember, with two agents.", true);
            Choice(Part.Skills, "Skills under /", "Every skill you install gets its own / command, as in Claude Code.", true);
            Choice(Part.Humanizer, "Humanizer skill", "Makes AI-sounding text read naturally. Made by Siqi Chen, MIT licence.", true);
            Choice(Part.Obscura, "Obscura browser", "Downloads Obscura (73 MB) from github.com. OpenCode tries it first and your own browser second.", false);
            Choice(Part.Rules, "Working rules", "OpenCode fixes and re-tests errors by itself, plans big changes and reports honestly.", true);
            Choice(Part.English, "Always reply in English", "Even when you write in another language.", true);
            Choice(Part.Safety, "Safety questions", "Asks before common delete commands, git push, git reset --hard and git clean.", true);
            if (model == Jsonc.Quote(Installer.Model)) model = null;
            Choice(Part.FreeModel, "Free default model", model == null ? "Starts new chats with DeepSeek V4.1 Flash Free." : "You already use " + model.Trim('"') + ". Tick to change it to DeepSeek V4.1 Flash Free.", model == null);
        }

        private void Choice(Part part, string name, string about, bool on)
        {
            var box = new CheckBox { Text = name, Checked = on, AutoSize = true, Margin = new Padding(0, Px(8), 0, 0), AccessibleDescription = about };
            boxes[part] = box;
            page.Controls.Add(box);
            page.Controls.Add(new Label { Text = about, ForeColor = Muted, AutoSize = true, Margin = new Padding(Px(20), 0, 0, 0), MaximumSize = new Size(Px(570), 0) });
        }

        private void Run()
        {
            Part parts = Part.None;
            foreach (var pair in boxes) if (pair.Value.Checked) parts |= pair.Key;
            if (!uninstall && parts == Part.None) return;

            var log = new StringWriter();
            installer.Log = log.WriteLine;
            installer.Progress = delegate(int percent) { Ui(delegate { bar.Style = ProgressBarStyle.Continuous; bar.Value = Math.Min(percent, 100); }); };
            running = true;
            start.Enabled = page.Enabled = false;
            bar.Style = ProgressBarStyle.Marquee; bar.Visible = true;
            title.Text = uninstall ? "Removing..." : "Installing...";
            if ((parts & Part.Obscura) != 0) status.Text = "Downloading Obscura can take a few minutes. Please keep this window open.";
            new Thread(delegate()
            {
                try { if (uninstall) installer.Uninstall(); else installer.Install(parts); }
                catch (Exception e) { installer.Problems.Add(e.Message); log.WriteLine(e); }
                try { if (Directory.Exists(installer.Root)) File.WriteAllText(Path.Combine(installer.Root, "setup.log"), log.ToString()); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                Ui(delegate { Finish(parts); });
            }) { IsBackground = true }.Start();
        }

        private void Ui(Action action) { try { if (IsHandleCreated && !IsDisposed) BeginInvoke(action); } catch (InvalidOperationException) { } }

        private void OnClosingWindow(object sender, FormClosingEventArgs e)
        {
            if (!running) return;
            e.Cancel = true;
            if (!uninstall && MessageBox.Show(this, "Stop the installation?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes) installer.Stop = true;
        }

        private void Finish(Part parts)
        {
            bool ok = installer.Problems.Count == 0;
            running = false; bar.Visible = false; page.Enabled = true;
            page.Controls.Clear();
            start.Visible = false; close.Text = "Close"; close.Focus();
            removed = uninstall && ok;
            title.Text = uninstall ? (ok ? "Removed" : "Some things could not be removed") : (ok ? "Ready" : "Some parts were not installed");
            status.Text = uninstall ? "If OpenCode still shows the Claude Style theme, choose another one under Settings > Appearance."
                : ok ? "One last step for the look, then you can start." : "Run this setup again to retry.";
            if (!uninstall && ok && (parts & Part.Look) == 0) status.Text = "You can start now.";

            foreach (string problem in installer.Problems) Line("Problem - " + problem, Color.Firebrick, false);
            foreach (string note in installer.Notes) Line(note, Muted, false);
            if (uninstall) return;
            if ((parts & Part.Look) != 0)
            {
                Line("Turn on the look", Color.Black, true);
                Line("1.  Open OpenCode. If it was already open, close it fully and open it again.", Color.Black, false);
                Line("2.  Go to Settings > Appearance > Theme and choose \"Claude Style\".", Color.Black, false);
                Line("3.  Choose light or dark under Color scheme.", Color.Black, false);
            }
            if ((parts & Part.Commands) != 0)
            {
                Line("Use the commands", Color.Black, true);
                Line("Type / in the message box. For example: /fix the login page shows an error", Color.Black, false);
                Line("/commit and /pr need Git. /pr also needs the GitHub CLI.", Muted, false);
            }
            if ((parts & Part.Obscura) != 0 && ok)
            {
                Line("Use Obscura", Color.Black, true);
                Line("Ask OpenCode to open a web page. Obscura works in the background, so no window opens. You find it under Settings > Extensions.", Color.Black, false);
            }
            string exe = Installer.FindOpenCode();
            if (exe == null) return;
            var run = new Button(); Style(run, "Open OpenCode", true); run.Margin = new Padding(0, Px(14), 0, 0);
            run.Click += delegate { try { Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true }); } catch (Exception e) { MessageBox.Show(this, e.Message, Text); } };
            page.Controls.Add(run);
        }

        private void Line(string text, Color color, bool bold)
        {
            page.Controls.Add(new Label
            {
                Text = text, ForeColor = color, AutoSize = true, MaximumSize = new Size(Px(590), 0), UseMnemonic = false,
                Font = bold ? new Font(Font, FontStyle.Bold) : Font, Margin = new Padding(0, Px(bold ? 12 : 4), 0, 0)
            });
        }

        // Windows cannot delete a running program, so the kit's own folder goes a moment after this window closes.
        private void RemoveSelf()
        {
            if (!removed || !Directory.Exists(installer.Root)) return;
            Process.Start(new ProcessStartInfo("cmd.exe", "/c ping -n 3 127.0.0.1 >nul & rd /s /q \"" + installer.Root + "\"")
                { CreateNoWindow = true, UseShellExecute = false, WorkingDirectory = Path.GetTempPath() });
        }
    }
}
