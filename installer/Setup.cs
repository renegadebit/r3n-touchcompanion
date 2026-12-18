// R3N TouchCompanion Setup - per-user installer and uninstaller
// Copyright (C) 2026 R3N
// SPDX-License-Identifier: GPL-3.0-or-later
//
// Package.bat embeds the release zip as the resource "payload.zip" and adds the version.
// Setup installs into %LOCALAPPDATA%\Programs\R3N TouchCompanion without admin rights,
// adds Start menu (and optional desktop) shortcuts and an entry in Settings > Apps.
// A copy of this exe is kept as Uninstall.exe; run with /uninstall it removes exactly the
// files in its payload. The user's layouts in %LOCALAPPDATA%\TouchCompanion are never touched.
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("R3N TouchCompanion Setup")]
[assembly: AssemblyDescription("Installer for R3N TouchCompanion")]
[assembly: AssemblyProduct("R3N TouchCompanion")]
[assembly: AssemblyCompany("R3N")]
[assembly: AssemblyCopyright("Copyright (C) 2026 R3N. Licensed under GPL-3.0-or-later.")]

namespace TouchCompanionSetup
{
    internal static class Setup
    {
        internal const string Product = "R3N TouchCompanion";
        internal const string AppExe = "TouchCompanion.exe";
        private const string AppProcess = "TouchCompanion";
        private const string UninstallerExe = "Uninstall.exe";
        private const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\R3N.TouchCompanion";
        private const string Url = "https://github.com/renegadebit/r3n-touchcompanion";

        internal static string Version
        {
            get
            {
                object[] a = Assembly.GetExecutingAssembly().GetCustomAttributes(typeof(AssemblyInformationalVersionAttribute), false);
                return a.Length > 0 ? ((AssemblyInformationalVersionAttribute)a[0]).InformationalVersion : "";
            }
        }

        internal static string DefaultDir
        {
            get
            {
                string known = InstalledDir();
                if (known != null) return known;
                return Path.Combine(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs"), Product);
            }
        }

        private static string StartMenuLink { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), Product + ".lnk"); } }
        private static string DesktopLink { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Product + ".lnk"); } }

        [STAThread]
        private static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            bool uninstall = HasArg(args, "/uninstall");
            silent = HasArg(args, "/silent");
            try
            {
                if (uninstall) return Uninstall() ? 0 : 1;
                if (silent)
                {
                    if (AppRunning()) return 2;
                    Install(TargetDir(DefaultDir), false);
                    return 0;
                }
                Application.Run(new SetupForm());
                return 0;
            }
            catch (Exception e)
            {
                if (!silent) MessageBox.Show(e.Message, Product + " Setup", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
        }

        // /silent installs to the default folder without a desktop shortcut, or with
        // /uninstall removes without asking. Exit code 2: TouchCompanion is running.
        private static bool silent;

        private static bool HasArg(string[] args, string name)
        {
            return Array.Exists(args, delegate(string a) { return a.Equals(name, StringComparison.OrdinalIgnoreCase); });
        }

        // The folder chosen by the user always ends in "R3N TouchCompanion", so setup only
        // ever writes into a folder of its own.
        internal static string TargetDir(string chosen)
        {
            string dir = Path.GetFullPath(chosen.Trim()).TrimEnd('\\');
            if (!string.Equals(Path.GetFileName(dir), Product, StringComparison.OrdinalIgnoreCase)) dir = Path.Combine(dir, Product);
            return dir;
        }

        internal static bool AppRunning()
        {
            Process[] running = Process.GetProcessesByName(AppProcess);
            foreach (Process p in running) p.Dispose();
            return running.Length > 0;
        }

        // Asks the user to close TouchCompanion until it's closed or they cancel.
        internal static bool WaitForAppClosed(IWin32Window owner)
        {
            while (AppRunning())
            {
                if (MessageBox.Show(owner, "TouchCompanion is running. Close it first: tap the TC hub, then choose Close TouchCompanion.\n\nThen choose Retry.",
                    Product + " Setup", MessageBoxButtons.RetryCancel, MessageBoxIcon.Warning) != DialogResult.Retry) return false;
            }
            return true;
        }

        private static string InstalledDir()
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(UninstallKey))
            {
                string dir = k == null ? null : k.GetValue("InstallLocation") as string;
                return string.IsNullOrEmpty(dir) ? null : dir;
            }
        }

        private delegate void PayloadAction(string relativePath, ZipArchiveEntry entry);

        // Visits each file in the embedded zip, without the zip's top folder.
        private static void ForEachPayloadFile(PayloadAction action)
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.zip"))
            {
                if (s == null) throw new InvalidOperationException("This setup file is incomplete: it contains no TouchCompanion files.");
                using (ZipArchive zip = new ZipArchive(s, ZipArchiveMode.Read))
                {
                    foreach (ZipArchiveEntry e in zip.Entries)
                    {
                        string name = e.FullName.Replace('\\', '/');
                        int slash = name.IndexOf('/');
                        if (slash < 0) continue;
                        name = name.Substring(slash + 1);
                        if (name.Length == 0 || name.EndsWith("/")) continue;
                        action(name.Replace('/', '\\'), e);
                    }
                }
            }
        }

        private static string Inside(string dir, string relative)
        {
            string full = Path.GetFullPath(Path.Combine(dir, relative));
            if (!full.StartsWith(dir.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Unexpected file in setup: " + relative);
            return full;
        }

        internal static void Install(string dir, bool desktopShortcut)
        {
            Directory.CreateDirectory(dir);
            // The bundled layouts are replaced as a whole. The user's own layouts are in
            // %LOCALAPPDATA%\TouchCompanion\games, a different folder.
            string games = Path.Combine(dir, "games");
            if (Directory.Exists(games)) Directory.Delete(games, true);

            long bytes = 0;
            ForEachPayloadFile(delegate(string relative, ZipArchiveEntry e)
            {
                string target = Inside(dir, relative);
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                using (Stream from = e.Open())
                using (FileStream to = File.Create(target)) from.CopyTo(to);
                bytes += e.Length;
            });

            string uninstaller = Path.Combine(dir, UninstallerExe);
            if (!string.Equals(Path.GetFullPath(Application.ExecutablePath), uninstaller, StringComparison.OrdinalIgnoreCase))
                File.Copy(Application.ExecutablePath, uninstaller, true);
            bytes += new FileInfo(uninstaller).Length;

            string exe = Path.Combine(dir, AppExe);
            CreateShortcut(StartMenuLink, exe, dir);
            if (desktopShortcut) CreateShortcut(DesktopLink, exe, dir);
            else if (File.Exists(DesktopLink)) File.Delete(DesktopLink);

            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(UninstallKey))
            {
                k.SetValue("DisplayName", Product);
                k.SetValue("DisplayVersion", Version);
                k.SetValue("Publisher", "R3N");
                k.SetValue("DisplayIcon", exe);
                k.SetValue("InstallLocation", dir);
                k.SetValue("UninstallString", "\"" + uninstaller + "\" /uninstall");
                k.SetValue("URLInfoAbout", Url);
                k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                k.SetValue("EstimatedSize", (int)(bytes / 1024), RegistryValueKind.DWord);
            }
        }

        private static void CreateShortcut(string link, string target, string workingDir)
        {
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            object shell = Activator.CreateInstance(shellType);
            object shortcut = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { link });
            Type t = shortcut.GetType();
            t.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { target });
            t.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { workingDir });
            t.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { "Touchscreen buttons for Windows games and apps" });
            t.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { target + ",0" });
            t.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
        }

        private static bool Uninstall()
        {
            string dir = InstalledDir();
            if (dir == null)
            {
                string own = Path.GetDirectoryName(Application.ExecutablePath);
                if (File.Exists(Path.Combine(own, AppExe))) dir = own;
            }
            if (dir == null)
            {
                if (!silent) MessageBox.Show(Product + " isn't installed.", Product + " Setup", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            dir = dir.TrimEnd('\\');
            if (silent)
            {
                if (AppRunning()) Environment.Exit(2);
            }
            else if (MessageBox.Show("Remove " + Product + " from this PC?\n\nYour layouts and settings in %LOCALAPPDATA%\\TouchCompanion are kept. Delete that folder yourself if you don't need them.",
                Product + " Setup", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return false;
            if (!WaitForAppClosed(null)) return false;

            if (Directory.Exists(dir))
            {
                ForEachPayloadFile(delegate(string relative, ZipArchiveEntry e)
                {
                    string file = Inside(dir, relative);
                    if (File.Exists(file)) File.Delete(file);
                });
                RemoveEmptyFolders(dir);
            }
            if (File.Exists(StartMenuLink)) File.Delete(StartMenuLink);
            if (File.Exists(DesktopLink)) File.Delete(DesktopLink);
            Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false);

            string uninstaller = Path.Combine(dir, UninstallerExe);
            if (string.Equals(Path.GetFullPath(Application.ExecutablePath), uninstaller, StringComparison.OrdinalIgnoreCase))
            {
                // A running exe can't delete itself: remove it, and the folder if it's then
                // empty, a moment after this process exits.
                ProcessStartInfo cleanup = new ProcessStartInfo(Environment.GetEnvironmentVariable("ComSpec") ?? "cmd.exe",
                    "/c ping 127.0.0.1 -n 3 >nul & del /f /q \"" + uninstaller + "\" & rd \"" + dir + "\"");
                cleanup.CreateNoWindow = true;
                cleanup.UseShellExecute = false;
                Process.Start(cleanup);
            }
            else
            {
                if (File.Exists(uninstaller)) File.Delete(uninstaller);
                if (Directory.Exists(dir) && Directory.GetFileSystemEntries(dir).Length == 0) Directory.Delete(dir);
            }
            if (!silent) MessageBox.Show(Product + " was removed.", Product + " Setup", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return true;
        }

        private static void RemoveEmptyFolders(string dir)
        {
            foreach (string sub in Directory.GetDirectories(dir))
            {
                RemoveEmptyFolders(sub);
                if (Directory.GetFileSystemEntries(sub).Length == 0) Directory.Delete(sub);
            }
        }
    }

    internal sealed class SetupForm : Form
    {
        private readonly TextBox path = new TextBox();
        private readonly CheckBox desktop = new CheckBox();
        private readonly CheckBox launch = new CheckBox();

        internal SetupForm()
        {
            Text = Setup.Product + " " + Setup.Version + " Setup";
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            Font = new Font("Segoe UI", 11f);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(Font.Height);
            int width = Font.Height * 28;

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.AutoSize = true;
            layout.ColumnCount = 1;
            layout.Location = new Point(Font.Height, Font.Height / 2);
            Controls.Add(layout);

            Label heading = new Label();
            heading.Text = "Install " + Setup.Product;
            heading.Font = new Font("Segoe UI", 15f, FontStyle.Bold);
            heading.AutoSize = true;
            layout.Controls.Add(heading);

            Label info = new Label();
            info.Text = "Touchscreen buttons for Windows games and apps, with a ready-made layout for Disco Elysium: The Final Cut.\n\n"
                + "It installs for your Windows account only, so no administrator rights are needed.";
            info.AutoSize = true;
            info.MaximumSize = new Size(width, 0);
            info.Margin = new Padding(3, 8, 3, 12);
            layout.Controls.Add(info);

            Label folder = new Label();
            folder.Text = "Install folder:";
            folder.AutoSize = true;
            layout.Controls.Add(folder);

            FlowLayoutPanel folderRow = new FlowLayoutPanel();
            folderRow.AutoSize = true;
            folderRow.WrapContents = false;
            path.Text = Setup.DefaultDir;
            path.Width = width - Font.Height * 6;
            folderRow.Controls.Add(path);
            Button browse = MakeButton("Change...");
            browse.Click += delegate { Browse(); };
            folderRow.Controls.Add(browse);
            layout.Controls.Add(folderRow);

            desktop.Text = "Create a desktop shortcut";
            desktop.Checked = true;
            desktop.AutoSize = true;
            desktop.Margin = new Padding(3, 10, 3, 3);
            layout.Controls.Add(desktop);

            launch.Text = "Start TouchCompanion when setup finishes";
            launch.Checked = true;
            launch.AutoSize = true;
            layout.Controls.Add(launch);

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.AutoSize = true;
            buttons.FlowDirection = FlowDirection.RightToLeft;
            buttons.Anchor = AnchorStyles.Right;
            buttons.Margin = new Padding(3, 16, 3, 3);
            Button cancel = MakeButton("Cancel");
            cancel.DialogResult = DialogResult.Cancel;
            Button install = MakeButton("Install");
            install.Click += delegate { DoInstall(); };
            buttons.Controls.Add(cancel);
            buttons.Controls.Add(install);
            layout.Controls.Add(buttons);

            AcceptButton = install;
            CancelButton = cancel;
            ActiveControl = install;
        }

        // Large enough to tap with a finger.
        private Button MakeButton(string text)
        {
            Button b = new Button();
            b.Text = text;
            b.AutoSize = true;
            b.MinimumSize = new Size(Font.Height * 5, Font.Height * 2 + 6);
            return b;
        }

        private void Browse()
        {
            using (FolderBrowserDialog d = new FolderBrowserDialog())
            {
                d.Description = "Choose where to install. A folder named \"" + Setup.Product + "\" is created inside it.";
                if (d.ShowDialog(this) == DialogResult.OK) path.Text = Setup.TargetDir(d.SelectedPath);
            }
        }

        private void DoInstall()
        {
            string dir;
            try { dir = Setup.TargetDir(path.Text); }
            catch (Exception)
            {
                MessageBox.Show(this, "That isn't a valid folder.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!Setup.WaitForAppClosed(this)) return;

            Enabled = false;
            UseWaitCursor = true;
            try { Setup.Install(dir, desktop.Checked); }
            catch (Exception e)
            {
                UseWaitCursor = false;
                Enabled = true;
                MessageBox.Show(this, "Setup couldn't finish:\n\n" + e.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            UseWaitCursor = false;

            if (launch.Checked)
            {
                ProcessStartInfo start = new ProcessStartInfo(Path.Combine(dir, Setup.AppExe));
                start.WorkingDirectory = dir;
                try { Process.Start(start); } catch (Exception) { }
            }
            MessageBox.Show(this, Setup.Product + " is installed. You'll find it in the Start menu.\n\n"
                + "Open your app or game and tap it once before using the buttons. For games, use borderless or windowed mode.",
                Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            Close();
        }
    }
}
