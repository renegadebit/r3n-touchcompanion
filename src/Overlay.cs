// TouchCompanion - floating touchscreen buttons for Windows games
// Copyright (C) 2026 R3N
// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace TouchCompanion
{
    internal sealed class Overlay : ApplicationContext
    {
        internal readonly AppSettings Settings;
        internal GameDef Game;
        internal bool ControlsEnabled = true, EditMode;
        internal Icon AppIcon;

        private Theme preview;
        private List<GameDef> games = new List<GameDef>();
        private readonly InputController input = new InputController();
        private readonly List<GameButton> buttons = new List<GameButton>();
        private readonly Hub hub;
        private readonly Toast toast = new Toast();
        private readonly Timer timer = new Timer();
        private readonly NotifyIcon tray = new NotifyIcon();
        private readonly int processId = Process.GetCurrentProcess().Id;
        private ContextMenuStrip menu;
        private DateTime menuClosedAt = DateTime.MinValue;
        private bool menuWasOpen, dialogOpen, exiting;
        private string lastError = "", loadProblem;

        internal Theme Theme { get { return preview ?? Settings.Theme; } }

        internal Overlay()
        {
            Settings = AppSettings.Load();
            InputLog.Enabled = Settings.LogInput;
            InputLog.Write("---- started");
            LoadGames(Settings.ActiveGame);
            hub = new Hub(this);
            hub.ShowBubble();
            BuildButtons();
            AppIcon = MakeIcon(Theme);
            tray.Icon = AppIcon; tray.Text = "TouchCompanion"; tray.Visible = true;
            tray.MouseClick += delegate { Defer(delegate { ShowMenu(true); }); };
            timer.Interval = 250; timer.Tick += delegate { Tick(); }; timer.Start();
            SystemEvents.SessionSwitch += SessionSwitch;
            SystemEvents.PowerModeChanged += PowerChanged;
            SystemEvents.DisplaySettingsChanged += DisplayChanged;
            Application.ApplicationExit += delegate { input.ReleaseAll(); };
            Notice(loadProblem ?? (Game.Name + "\nTap the game first, then use the buttons.\nTap " + Theme.HubLabel + " for the menu, drag it to move it."));
        }

        // ---------- games ----------

        private void LoadGames(string preferred)
        {
            List<string> errors = new List<string>();
            string movedTo;
            if (preferred != null && GameDef.MigrateFlatFiles(errors).TryGetValue(preferred, out movedTo)) preferred = movedTo;
            if (GameDef.InstallBundled(Settings.InstalledBundles)) Settings.Save();
            games = GameDef.LoadAll(errors);
            if (games.Count == 0 && errors.Count == 0)
            {
                GameDef seed = GameDef.DiscoElysium();
                try { seed.Save(); } catch { }
                games.Add(seed);
            }
            if (games.Count == 0) games.Add(GameDef.DiscoElysium()); // every file was unreadable
            Game = games.Find(delegate(GameDef g) { return string.Equals(g.Folder, preferred, StringComparison.OrdinalIgnoreCase); }) ?? games[0];
            Settings.ActiveGame = Game.Folder ?? "";
            input.ScanCodes = Game.UseScanCodes;
            loadProblem = errors.Count > 0 ? "Could not read " + errors[0] : null;
        }

        private void BuildButtons()
        {
            CancelAllInput();
            input.ReleaseAll();
            foreach (GameButton b in buttons) { b.Close(); b.Dispose(); }
            buttons.Clear();
            foreach (Bitmap bmp in icons.Values) if (bmp != null) bmp.Dispose();
            icons.Clear();
            for (int i = 0; i < Game.Buttons.Count; i++)
            {
                GameButton b = new GameButton(this, Game.Buttons[i], i);
                buttons.Add(b);
                if (!Settings.ButtonsHidden) b.ShowBubble();
            }
        }

        private void SwitchGame(GameDef g)
        {
            Game = g; Settings.ActiveGame = g.Folder ?? ""; input.ScanCodes = g.UseScanCodes;
            BuildButtons(); SaveSettings();
            Notice(g.Name);
        }

        private void Reload()
        {
            LoadGames(Settings.ActiveGame);
            BuildButtons(); SaveSettings();
            Notice(loadProblem ?? "Reloaded " + games.Count + (games.Count == 1 ? " game" : " games"));
        }

        // ---------- button events (called by the circles) ----------

        private readonly Dictionary<string, Bitmap> icons = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);

        // Button image for the active game, cached until the buttons are rebuilt. Null if none or unreadable.
        internal Bitmap GetIcon(ButtonDef b)
        {
            string path = Game.IconPath(b);
            if (path == null) return null;
            Bitmap bmp;
            if (!icons.TryGetValue(path, out bmp)) { bmp = ImageFile.Load(path); icons[path] = bmp; }
            return bmp;
        }

        internal bool IsActive(GameButton b) { return b.Def.Action != ButtonAction.Tap && input.IsHeld(b.Id); }

        private bool Chord(GameButton b, out Keys[] chord)
        {
            string error;
            if (KeyChord.TryParse(b.Def.Key, out chord, out error)) return true;
            Notice(b.Def.Label + ": " + error);
            return false;
        }

        private bool TargetReady()
        {
            IntPtr target = Native.GetForegroundWindow();
            uint pid;
            Native.GetWindowThreadProcessId(target, out pid);
            if (target == IntPtr.Zero || pid == (uint)processId) { Notice("Tap the game first so it has focus"); return false; }
            if (input.Target != target) input.ReleaseAll();
            input.Target = target; input.Error = "";
            return true;
        }

        internal void ButtonDown(GameButton b)
        {
            if (EditMode || !ControlsEnabled || b.Def.Action != ButtonAction.Hold) return;
            Keys[] chord;
            if (!Chord(b, out chord) || !TargetReady()) return;
            input.Press(b.Id, chord, true);
            AfterInput();
        }

        internal void ButtonUp(GameButton b, bool inside, bool moved)
        {
            if (EditMode)
            {
                int index = b.Index;
                if (!moved) Defer(delegate { OpenGameEditor(Game, index); });
                return;
            }
            InputLog.Write(b.Name + " released inside=" + inside + " moved=" + moved + " action=" + b.Def.Action + " controlsOn=" + ControlsEnabled);
            if (b.Def.Action == ButtonAction.Hold) { input.Release(b.Id); AfterInput(); return; }
            if (!inside) return;
            if (!ControlsEnabled) { Notice("Controls are off. Turn them on from the " + Theme.HubLabel + " menu."); return; }
            Keys[] chord;
            switch (b.Def.Action)
            {
                case ButtonAction.Tap:
                    if (Chord(b, out chord) && TargetReady()) input.Press(b.Id, chord, false);
                    break;
                case ButtonAction.Toggle:
                    if (input.IsHeld(b.Id)) input.Release(b.Id);
                    else if (Chord(b, out chord) && TargetReady()) input.Press(b.Id, chord, true);
                    break;
                case ButtonAction.WheelUp:
                case ButtonAction.WheelDown:
                    if (TargetReady()) Wheel(b.Def.Action == ButtonAction.WheelUp ? 120 : -120);
                    break;
            }
            AfterInput();
        }

        internal void ButtonCancel(GameButton b)
        {
            if (b.Def.Action == ButtonAction.Hold) { input.Release(b.Id); AfterInput(); }
        }

        internal void ButtonMoved()
        {
            try { Game.Save(); Settings.ActiveGame = Game.Folder; }
            catch (Exception e) { Notice("Layout not saved: " + e.Message); }
        }

        private void AfterInput()
        {
            timer.Interval = 35;
            if (input.Error.Length > 0 && input.Error != lastError) Notice(input.Error);
            lastError = input.Error;
            RefreshActive();
        }

        private void RefreshActive()
        {
            foreach (GameButton b in buttons)
            {
                bool a = IsActive(b);
                if (a != b.ShownActive) { b.ShownActive = a; b.Render(); }
            }
        }

        private void Wheel(int delta)
        {
            Native.RECT r;
            if (!Native.GetWindowRect(input.Target, out r)) return;
            Rectangle v = Rectangle.Intersect(Rectangle.FromLTRB(r.left, r.top, r.right, r.bottom), Screen.FromHandle(input.Target).Bounds);
            if (v.IsEmpty) return;
            Point[] spots = {
                new Point(v.Left + v.Width / 2, v.Top + v.Height / 2),
                new Point(v.Left + v.Width / 3, v.Top + v.Height / 2),
                new Point(v.Left + v.Width * 2 / 3, v.Top + v.Height / 2),
                new Point(v.Left + v.Width / 2, v.Top + v.Height / 3)
            };
            foreach (Point p in spots) if (!OverOverlay(p)) { input.Wheel(delta, p); return; }
            Notice("Move buttons away from the centre of the game to zoom");
        }

        private bool OverOverlay(Point p)
        {
            if (hub.Visible && hub.ScreenRect.Contains(p)) return true;
            foreach (GameButton b in buttons) if (b.Visible && b.ScreenRect.Contains(p)) return true;
            return false;
        }

        // ---------- hub and menu ----------

        internal void HubMoved(double x, double y) { Settings.HubX = x; Settings.HubY = y; SaveSettings(); }

        internal void HubPressed()
        {
            menuWasOpen = (menu != null && menu.Visible) || (DateTime.UtcNow - menuClosedAt).TotalMilliseconds < 300;
        }

        internal void HubTapped()
        {
            InputLog.Write("hub tapped, menu was open=" + menuWasOpen);
            if (menuWasOpen) { CloseMenu(); return; }
            Defer(delegate { ShowMenu(false); });
        }

        private void ShowMenu(bool atCursor)
        {
            if (dialogOpen || exiting) return;
            CloseMenu();
            menu = BuildMenu();
            DateTime shownAt = DateTime.UtcNow;
            // A finger tap on the hub is followed ~20-60 ms later by a mouse click that Windows
            // generates from the touch. The menu's mouse hook sees it as a click outside the menu
            // and would close it at once, so ignore an "outside" click on the hub just after opening.
            menu.Closing += delegate(object s, ToolStripDropDownClosingEventArgs e)
            {
                if (e.CloseReason == ToolStripDropDownCloseReason.AppClicked && (DateTime.UtcNow - shownAt).TotalMilliseconds < 500 && hub.ScreenRect.Contains(Cursor.Position))
                    e.Cancel = true;
            };
            menu.Closed += delegate(object s, ToolStripDropDownClosedEventArgs e) { InputLog.Write("menu closed: " + e.CloseReason); menuClosedAt = DateTime.UtcNow; };
            InputLog.Write("menu shown");
            if (atCursor) menu.Show(Cursor.Position);
            else
            {
                Rectangle h = hub.ScreenRect, s = Screen.FromRectangle(h).Bounds;
                if (h.Left + h.Width / 2 > s.Left + s.Width / 2) menu.Show(new Point(h.Left - 6, h.Top), ToolStripDropDownDirection.BelowLeft);
                else menu.Show(new Point(h.Right + 6, h.Top), ToolStripDropDownDirection.BelowRight);
            }
            timer.Interval = 40;
        }

        private void CloseMenu()
        {
            if (menu == null) return;
            ContextMenuStrip m = menu;
            menu = null;
            m.Close();
            Defer(delegate { m.Dispose(); });
        }

        private bool InsideMenu(Point p)
        {
            if (menu == null) return false;
            if (menu.Bounds.Contains(p) || hub.ScreenRect.Contains(p)) return true;
            foreach (ToolStripItem i in menu.Items)
            {
                ToolStripMenuItem mi = i as ToolStripMenuItem;
                if (mi != null && mi.HasDropDownItems && mi.DropDown.Visible && mi.DropDown.Bounds.Contains(p)) return true;
            }
            return false;
        }

        private ContextMenuStrip BuildMenu()
        {
            ThemedRenderer renderer = new ThemedRenderer(Theme);
            ContextMenuStrip m = new ContextMenuStrip();
            m.Renderer = renderer;
            m.Font = new Font("Segoe UI", 12f);
            m.ShowImageMargin = false; m.ShowCheckMargin = true;

            ToolStripMenuItem title = Item(m.Items, Game.Name, false, null);
            title.Font = new Font(m.Font, FontStyle.Bold);
            m.Items.Add(new ToolStripSeparator());
            Item(m.Items, "Controls on", ControlsEnabled, ToggleControls);
            Item(m.Items, "Edit layout", EditMode, ToggleEdit);
            Item(m.Items, "Hide buttons", Settings.ButtonsHidden, ToggleHidden);
            m.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem sw = Item(m.Items, "Switch game", false, null);
            ToolStripDropDownMenu sub = (ToolStripDropDownMenu)sw.DropDown;
            sub.Renderer = renderer; sub.Font = m.Font; sub.ShowImageMargin = false; sub.ShowCheckMargin = true;
            foreach (GameDef g in games)
            {
                GameDef target = g;
                Item(sw.DropDownItems, g.Name, g == Game, delegate { SwitchGame(target); });
            }
            Item(m.Items, "Edit this game...", false, delegate { OpenGameEditor(Game, -1); });
            Item(m.Items, "New game...", false, delegate { OpenGameEditor(new GameDef(), -1); });
            Item(m.Items, "Reload game files", false, Reload);
            Item(m.Items, "Open game folder", false, delegate
            {
                string dir = Game.FolderPath != null && System.IO.Directory.Exists(Game.FolderPath) ? Game.FolderPath : Paths.Games;
                try { Process.Start("explorer.exe", "\"" + dir + "\""); } catch (Exception e) { Notice(e.Message); }
            });
            m.Items.Add(new ToolStripSeparator());
            Item(m.Items, "Theme...", false, OpenThemeEditor);
            m.Items.Add(new ToolStripSeparator());
            Item(m.Items, "Log touch input", InputLog.Enabled, delegate
            {
                InputLog.Enabled = Settings.LogInput = !InputLog.Enabled; SaveSettings();
                if (InputLog.Enabled) InputLog.Write("---- logging started");
                Notice(InputLog.Enabled ? "Logging touch input to\n" + InputLog.FilePath : "Touch logging off");
            });
            Item(m.Items, "Close TouchCompanion", false, Exit);
            return m;
        }

        private ToolStripMenuItem Item(ToolStripItemCollection items, string text, bool check, Action click)
        {
            ToolStripMenuItem i = new ToolStripMenuItem(text);
            i.Checked = check;
            i.Padding = new Padding(4, 7, 4, 7);
            if (click != null) i.Click += delegate { Defer(click); };
            items.Add(i);
            return i;
        }

        private void ToggleControls()
        {
            ControlsEnabled = !ControlsEnabled;
            CancelAllInput(); input.ReleaseAll(); RenderAll();
            Notice(ControlsEnabled ? "Controls on" : "Controls off - keys released");
        }

        private void ToggleEdit()
        {
            EditMode = !EditMode;
            CancelAllInput(); input.ReleaseAll();
            if (EditMode && Settings.ButtonsHidden) ToggleHidden();
            RenderAll();
            Notice(EditMode ? "Edit layout: drag circles to place them.\nTap a circle to edit it." : "Layout locked");
        }

        private void ToggleHidden()
        {
            Settings.ButtonsHidden = !Settings.ButtonsHidden;
            CancelAllInput(); input.ReleaseAll();
            foreach (GameButton b in buttons) { if (Settings.ButtonsHidden) b.Hide(); else b.ShowBubble(); }
            SaveSettings();
        }

        // ---------- editors ----------

        private void OpenGameEditor(GameDef source, int select)
        {
            if (dialogOpen || exiting) return;
            CloseMenu(); CancelAllInput(); input.ReleaseAll();
            dialogOpen = true;
            try
            {
                using (GameEditor ed = new GameEditor(this, source.Clone(), select))
                {
                    DialogResult r = ed.ShowDialog();
                    if (r == DialogResult.OK)
                    {
                        LoadGames(ed.Game.Folder); BuildButtons(); SaveSettings();
                        Notice("Saved " + Game.Name);
                    }
                    else if (r == DialogResult.Abort)
                    {
                        LoadGames(string.Equals(Settings.ActiveGame, source.Folder, StringComparison.OrdinalIgnoreCase) ? "" : Settings.ActiveGame);
                        BuildButtons(); SaveSettings();
                        Notice("Deleted " + source.Name);
                    }
                }
            }
            finally { dialogOpen = false; }
        }

        private void OpenThemeEditor()
        {
            if (dialogOpen || exiting) return;
            CloseMenu(); CancelAllInput(); input.ReleaseAll();
            dialogOpen = true;
            try
            {
                using (ThemeEditor ed = new ThemeEditor(this, Settings.Theme.Clone()))
                {
                    if (ed.ShowDialog() == DialogResult.OK) { Settings.Theme = ed.Work; SaveSettings(); }
                }
            }
            finally
            {
                dialogOpen = false; preview = null;
                ApplyIcon(); RenderAll();
            }
        }

        internal void PreviewTheme(Theme t) { preview = t; RenderAll(); }

        // ---------- housekeeping ----------

        internal void Notice(string text)
        {
            if (exiting || hub == null || hub.IsDisposed) return;
            toast.Say(text, hub.ScreenRect, hub.Dpi, Theme);
        }

        private void Defer(Action a) { if (!exiting && hub != null && hub.IsHandleCreated && !hub.IsDisposed) hub.BeginInvoke(a); }

        private void RenderAll() { hub.Render(); foreach (GameButton b in buttons) b.Render(); }

        private void CancelAllInput() { if (hub != null) hub.CancelInput(); foreach (GameButton b in buttons) b.CancelInput(); }

        private void SaveSettings() { if (!Settings.Save()) Notice("Settings not saved"); }

        private void Tick()
        {
            input.Tick();
            if (input.Error.Length > 0 && input.Error != lastError) Notice(input.Error);
            lastError = input.Error;
            RefreshActive();
            bool menuOpen = menu != null && menu.Visible;
            // A tap on the game does not reach our menu's message filter, so close it ourselves.
            if (menuOpen && (Native.GetAsyncKeyState(0x01) & 0x8000) != 0 && !InsideMenu(Cursor.Position)) CloseMenu();
            timer.Interval = input.HasHeld || menuOpen ? 40 : 250;
        }

        private void StopInput()
        {
            CancelAllInput(); input.ReleaseAll();
            ControlsEnabled = false;
            RenderAll();
        }

        private void SessionSwitch(object sender, SessionSwitchEventArgs e) { Defer(StopInput); }
        private void PowerChanged(object sender, PowerModeChangedEventArgs e) { if (e.Mode == PowerModes.Suspend) Defer(StopInput); }
        private void DisplayChanged(object sender, EventArgs e) { Defer(RenderAll); }

        private void ApplyIcon()
        {
            Icon old = AppIcon;
            AppIcon = MakeIcon(Theme);
            tray.Icon = AppIcon;
            if (old != null) old.Dispose();
        }

        private static Icon MakeIcon(Theme t)
        {
            using (Bitmap bmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    Bubble.DrawDisc(g, 32, 2f, UiKit.Opaque(t.HubFill), UiKit.Opaque(t.HubRing), false);
                    Layered.FitText(g, t.HubLabel, t.FontName, UiKit.Opaque(t.HubText), new RectangleF(4, 4, 24, 24), 12f, 6f);
                }
                IntPtr h = bmp.GetHicon();
                try { return (Icon)Icon.FromHandle(h).Clone(); }
                finally { Native.DestroyIcon(h); }
            }
        }

        private void Exit()
        {
            if (exiting) return;
            CloseMenu(); CancelAllInput();
            exiting = true;
            timer.Stop();
            input.ReleaseAll(); input.ReleaseAll();
            SaveSettings();
            SystemEvents.SessionSwitch -= SessionSwitch;
            SystemEvents.PowerModeChanged -= PowerChanged;
            SystemEvents.DisplaySettingsChanged -= DisplayChanged;
            tray.Visible = false; tray.Dispose();
            foreach (GameButton b in buttons) b.Close();
            hub.Close(); toast.Close();
            ExitThread();
        }
    }

    internal sealed class ThemedRenderer : ToolStripProfessionalRenderer
    {
        private readonly Theme theme;
        internal ThemedRenderer(Theme t) : base(new ThemedColors(t)) { theme = t; RoundedEdges = false; }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = UiKit.Opaque(!e.Item.Enabled ? theme.Disabled : e.Item.Selected ? theme.ActiveText : theme.Text);
            base.OnRenderItemText(e);
        }
        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = UiKit.Opaque(e.Item != null && e.Item.Selected ? theme.ActiveText : theme.Text);
            base.OnRenderArrow(e);
        }
        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            Rectangle r = e.ImageRectangle;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color c = UiKit.Opaque(e.Item.Selected ? theme.ActiveText : theme.Ring);
            using (Pen p = new Pen(c, Math.Max(2f, r.Height / 7f)))
                e.Graphics.DrawLines(p, new PointF[] {
                    new PointF(r.Left + r.Width * 0.18f, r.Top + r.Height * 0.52f),
                    new PointF(r.Left + r.Width * 0.42f, r.Top + r.Height * 0.76f),
                    new PointF(r.Left + r.Width * 0.84f, r.Top + r.Height * 0.26f) });
        }
    }

    internal sealed class ThemedColors : ProfessionalColorTable
    {
        private readonly Color back, select, ring;
        internal ThemedColors(Theme t) { back = UiKit.Opaque(t.Fill); select = UiKit.Opaque(t.Active); ring = UiKit.Opaque(t.Ring); UseSystemColors = false; }
        public override Color ToolStripDropDownBackground { get { return back; } }
        public override Color ImageMarginGradientBegin { get { return back; } }
        public override Color ImageMarginGradientMiddle { get { return back; } }
        public override Color ImageMarginGradientEnd { get { return back; } }
        public override Color MenuBorder { get { return ring; } }
        public override Color MenuItemBorder { get { return select; } }
        public override Color MenuItemSelected { get { return select; } }
        public override Color MenuItemSelectedGradientBegin { get { return select; } }
        public override Color MenuItemSelectedGradientEnd { get { return select; } }
        public override Color MenuItemPressedGradientBegin { get { return select; } }
        public override Color MenuItemPressedGradientMiddle { get { return select; } }
        public override Color MenuItemPressedGradientEnd { get { return select; } }
        public override Color SeparatorDark { get { return Color.FromArgb(255, (ring.R + back.R) / 2, (ring.G + back.G) / 2, (ring.B + back.B) / 2); } }
        public override Color SeparatorLight { get { return back; } }
        public override Color CheckBackground { get { return back; } }
        public override Color CheckSelectedBackground { get { return select; } }
        public override Color CheckPressedBackground { get { return select; } }
    }
}
