// TouchCompanion - floating touchscreen buttons for Windows games
// Copyright (C) 2026 R3N
// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Windows.Forms;

namespace TouchCompanion
{
    internal static class UiKit
    {
        internal static readonly Color Back = Color.FromArgb(18, 18, 20), Field = Color.FromArgb(34, 34, 38), Hover = Color.FromArgb(52, 52, 58), Hint = Color.FromArgb(150, 150, 158), Bad = Color.FromArgb(255, 120, 110);

        internal static Color Opaque(Color c) { return Color.FromArgb(255, c.R, c.G, c.B); }
        internal static Color Contrast(Color c) { return (c.R * 299 + c.G * 587 + c.B * 114) / 1000 > 140 ? Color.Black : Color.White; }

        internal static void Style(Control c, Theme t)
        {
            string tag = c.Tag as string;
            Button b = c as Button;
            if (b != null)
            {
                b.FlatStyle = FlatStyle.Flat; b.UseVisualStyleBackColor = false;
                b.FlatAppearance.BorderColor = Opaque(t.Ring);
                if (tag == "primary") { b.BackColor = Opaque(t.Active); b.ForeColor = Opaque(t.ActiveText); b.FlatAppearance.MouseOverBackColor = Opaque(t.Pressed); }
                else if (tag != "swatch") { b.BackColor = Field; b.ForeColor = Opaque(t.Text); b.FlatAppearance.MouseOverBackColor = Hover; }
                b.FlatAppearance.MouseDownBackColor = Opaque(t.Pressed);
            }
            else if (c is TextBox || c is ListBox || c is ComboBox || c is NumericUpDown || c is PictureBox)
            {
                c.BackColor = Field; c.ForeColor = Opaque(t.Text);
                ComboBox cb = c as ComboBox;
                if (cb != null) cb.FlatStyle = FlatStyle.Flat;
            }
            else
            {
                c.BackColor = Back;
                if (tag != "hint") c.ForeColor = Opaque(t.Text);
            }
            foreach (Control child in c.Controls) Style(child, t);
        }

        // Owner-drawn so drop-down lists and list boxes follow the theme instead of white/blue system colours.
        internal static void DarkItems(ListControl c, Func<Theme> theme)
        {
            DrawItemEventHandler draw = delegate(object s, DrawItemEventArgs e)
            {
                if (e.Index < 0) { e.DrawBackground(); return; }
                Theme t = theme();
                bool selected = (e.State & DrawItemState.Selected) != 0 && (e.State & DrawItemState.ComboBoxEdit) == 0;
                using (SolidBrush back = new SolidBrush(selected ? Opaque(t.Active) : Field)) e.Graphics.FillRectangle(back, e.Bounds);
                object item = c is ComboBox ? ((ComboBox)c).Items[e.Index] : ((ListBox)c).Items[e.Index];
                TextRenderer.DrawText(e.Graphics, Convert.ToString(item), e.Font, e.Bounds, Opaque(selected ? t.ActiveText : t.Text),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            };
            ComboBox cb = c as ComboBox;
            if (cb != null) { cb.DrawMode = DrawMode.OwnerDrawFixed; cb.DrawItem += draw; }
            ListBox lb = c as ListBox;
            if (lb != null)
            {
                lb.DrawMode = DrawMode.OwnerDrawFixed;
                lb.ItemHeight = (int)Math.Ceiling(lb.Font.GetHeight() * 1.35);
                lb.DrawItem += draw;
            }
        }

        internal static Button Btn(string text, EventHandler click)
        {
            Button b = new Button();
            b.Text = text; b.AutoSize = true; b.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            b.Padding = new Padding(10, 5, 10, 5); b.Margin = new Padding(4);
            if (click != null) b.Click += click;
            return b;
        }

        internal static Label Lbl(string text)
        {
            Label l = new Label();
            l.Text = text; l.AutoSize = true; l.Anchor = AnchorStyles.Left; l.Margin = new Padding(4, 8, 10, 4);
            return l;
        }

        internal static Label HintLbl(string text, int maxWidth)
        {
            Label l = Lbl(text);
            l.Tag = "hint"; l.ForeColor = Hint; l.MaximumSize = new Size(maxWidth, 0); l.Margin = new Padding(4, 2, 4, 8);
            return l;
        }

        internal static TableLayoutPanel Grid(params SizeType[] columns)
        {
            TableLayoutPanel g = new TableLayoutPanel();
            g.ColumnCount = columns.Length; g.AutoSize = true; g.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            g.Dock = DockStyle.Fill; g.Margin = new Padding(0);
            foreach (SizeType s in columns) g.ColumnStyles.Add(s == SizeType.Percent ? new ColumnStyle(SizeType.Percent, 100) : new ColumnStyle(SizeType.AutoSize));
            return g;
        }

        internal static FlowLayoutPanel Flow(params Control[] children)
        {
            FlowLayoutPanel f = new FlowLayoutPanel();
            f.AutoSize = true; f.AutoSizeMode = AutoSizeMode.GrowAndShrink; f.WrapContents = true;
            f.Dock = DockStyle.Fill; f.Margin = new Padding(0);
            f.Controls.AddRange(children);
            return f;
        }

        internal static void Swatch(Button b, Color? c, string emptyText)
        {
            b.Tag = "swatch";
            if (c.HasValue) { b.BackColor = Opaque(c.Value); b.ForeColor = Contrast(c.Value); b.Text = ColorText.ToHex(c.Value); }
            else { b.BackColor = Field; b.ForeColor = Hint; b.Text = emptyText; }
            b.FlatAppearance.MouseOverBackColor = b.BackColor;
        }

        internal static bool PickColor(IWin32Window owner, ref Color c)
        {
            using (ColorDialog d = new ColorDialog())
            {
                d.FullOpen = true; d.Color = Opaque(c);
                if (d.ShowDialog(owner) != DialogResult.OK) return false;
                c = Color.FromArgb(c.A == 0 ? 255 : c.A, d.Color); // keep any alpha set in JSON
                return true;
            }
        }
    }

    internal class DialogBase : Form
    {
        protected readonly Overlay overlay;

        internal DialogBase(Overlay o, string title)
        {
            overlay = o;
            Text = title; Font = new Font("Segoe UI", 11f);
            StartPosition = FormStartPosition.CenterScreen; TopMost = true; ShowInTaskbar = true;
            MinimizeBox = false; MaximizeBox = false; FormBorderStyle = FormBorderStyle.Sizable;
            KeyPreview = true; BackColor = UiKit.Back;
            if (o.AppIcon != null) Icon = o.AppIcon;
        }

        protected int Em(double n) { return (int)Math.Round(Font.Height * n); }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try { int on = 1; Native.DwmSetWindowAttribute(Handle, 20, ref on, 4); } // dark title bar
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
        }

        protected override void OnLoad(EventArgs e) { UiKit.Style(this, overlay.Theme); base.OnLoad(e); }

        protected void Warn(string text) { MessageBox.Show(this, text, "TouchCompanion", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    internal sealed class GameEditor : DialogBase
    {
        internal readonly GameDef Game;
        private readonly bool isNew;
        private readonly TextBox nameBox = new TextBox(), labelBox = new TextBox();
        private readonly CheckBox scanBox = new CheckBox(), tintBox = new CheckBox(), showLabelBox = new CheckBox();
        private readonly PictureBox iconPreview = new PictureBox();
        private readonly ListBox list = new ListBox();
        private readonly ComboBox actionBox = new ComboBox(), keyBox = new ComboBox();
        private readonly NumericUpDown sizeBox = new NumericUpDown();
        private readonly Button captureBtn, fillBtn, textBtn;
        private readonly Label keyHint;
        private readonly TableLayoutPanel props;
        private bool loading, capturing;
        private static readonly string[] ActionNames = { "Tap key", "Hold key (while touched)", "Toggle key (on / off)", "Mouse wheel up", "Mouse wheel down" };

        internal GameEditor(Overlay o, GameDef game, int select) : base(o, game.Folder == null ? "Add game / app" : "Edit game / app")
        {
            Game = game; isNew = game.Folder == null;

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill; root.Padding = new Padding(12); root.ColumnCount = 2; root.RowCount = 3;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42)); root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize)); root.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            Controls.Add(root);

            // Header: name and input mode.
            TableLayoutPanel head = UiKit.Grid(SizeType.AutoSize, SizeType.Percent, SizeType.AutoSize);
            nameBox.Text = game.Name; nameBox.Dock = DockStyle.Fill; nameBox.Margin = new Padding(4, 6, 12, 8);
            scanBox.Text = "Send scan codes"; scanBox.Checked = game.UseScanCodes; scanBox.AutoSize = true; scanBox.Anchor = AnchorStyles.Left;
            head.Controls.Add(UiKit.Lbl("Game / app name"), 0, 0); head.Controls.Add(nameBox, 1, 0); head.Controls.Add(scanBox, 2, 0);
            root.Controls.Add(head, 0, 0); root.SetColumnSpan(head, 2);

            // Left: list of buttons.
            TableLayoutPanel left = UiKit.Grid(SizeType.Percent);
            left.AutoSize = false;
            left.RowStyles.Add(new RowStyle(SizeType.AutoSize)); left.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); left.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            list.Dock = DockStyle.Fill; list.IntegralHeight = false; list.BorderStyle = BorderStyle.FixedSingle;
            left.Controls.Add(UiKit.Lbl("Buttons"), 0, 0);
            left.Controls.Add(list, 0, 1);
            left.Controls.Add(UiKit.Flow(UiKit.Btn("Add", delegate { AddButton(); }), UiKit.Btn("Copy", delegate { CopyButton(); }),
                UiKit.Btn("Remove", delegate { RemoveButton(); }), UiKit.Btn("Up", delegate { MoveButton(-1); }), UiKit.Btn("Down", delegate { MoveButton(1); })), 0, 2);
            root.Controls.Add(left, 0, 1);

            // Right: selected button.
            props = UiKit.Grid(SizeType.AutoSize, SizeType.Percent);
            props.Dock = DockStyle.Top; props.Padding = new Padding(12, 0, 0, 0);
            labelBox.Dock = DockStyle.Fill;
            actionBox.DropDownStyle = ComboBoxStyle.DropDownList; actionBox.Items.AddRange(ActionNames); actionBox.Dock = DockStyle.Fill;
            keyBox.DropDownStyle = ComboBoxStyle.DropDown; keyBox.Items.AddRange(KeyChord.CommonNames()); keyBox.Dock = DockStyle.Fill; keyBox.MaxDropDownItems = 14;
            captureBtn = UiKit.Btn("Press key...", delegate { StartCapture(); });
            TableLayoutPanel keyRow = UiKit.Grid(SizeType.Percent, SizeType.AutoSize);
            keyBox.Margin = new Padding(4, 8, 4, 4);
            keyRow.Controls.Add(keyBox, 0, 0); keyRow.Controls.Add(captureBtn, 1, 0);
            keyHint = UiKit.HintLbl("", Em(22));
            sizeBox.Minimum = 36; sizeBox.Maximum = 240; sizeBox.Increment = 4; sizeBox.Width = Em(5);
            fillBtn = UiKit.Btn("", delegate { PickColor(true); });
            textBtn = UiKit.Btn("", delegate { PickColor(false); });
            Button fillReset = UiKit.Btn("Use theme", delegate { if (Cur != null) { Cur.Fill = null; ShowColors(); } });
            Button textReset = UiKit.Btn("Use theme", delegate { if (Cur != null) { Cur.TextColor = null; ShowColors(); } });

            int row = 0;
            AddRow(row++, "Label", labelBox);
            AddRow(row++, "Action", actionBox);
            AddRow(row++, "Key", keyRow);
            props.Controls.Add(keyHint, 1, row++);
            AddRow(row++, "Size", sizeBox);
            AddRow(row++, "Fill colour", UiKit.Flow(fillBtn, fillReset));
            AddRow(row++, "Text colour", UiKit.Flow(textBtn, textReset));
            iconPreview.SizeMode = PictureBoxSizeMode.Zoom; iconPreview.Size = new Size(Em(2.2), Em(2.2)); iconPreview.Margin = new Padding(4, 6, 4, 4);
            AddRow(row++, "Image", UiKit.Flow(iconPreview, UiKit.Btn("Choose image...", delegate { ChooseIcon(); }),
                UiKit.Btn("No image", delegate { if (Cur != null) { Cur.Icon = ""; ShowImage(); RefreshItem(); } })));
            tintBox.Text = "Tint to text colour"; tintBox.AutoSize = true; tintBox.Margin = new Padding(4, 2, 16, 4);
            showLabelBox.Text = "Show label under image"; showLabelBox.AutoSize = true; showLabelBox.Margin = new Padding(4, 2, 4, 4);
            props.Controls.Add(UiKit.Flow(tintBox, showLabelBox), 1, row++);
            Label help = UiKit.HintLbl("To place buttons: close this, tap the app icon, choose Edit layout and drag the circles. In edit mode, tap a circle to open it here.", Em(30));
            help.Margin = new Padding(4, 16, 4, 4);
            props.Controls.Add(help, 0, row); props.SetColumnSpan(help, 2);
            root.Controls.Add(props, 1, 1);

            // Footer.
            TableLayoutPanel foot = UiKit.Grid(SizeType.AutoSize, SizeType.Percent, SizeType.AutoSize, SizeType.AutoSize);
            Button save = UiKit.Btn("Save", delegate { SaveGame(); }); save.Tag = "primary";
            foot.Controls.Add(UiKit.Btn(isNew ? "Discard" : "Delete layout...", delegate { DeleteGame(); }), 0, 0);
            foot.Controls.Add(new Label { AutoSize = true }, 1, 0);
            foot.Controls.Add(UiKit.Btn("Cancel", delegate { DialogResult = DialogResult.Cancel; }), 2, 0);
            foot.Controls.Add(save, 3, 0);
            root.Controls.Add(foot, 0, 2); root.SetColumnSpan(foot, 2);

            UiKit.DarkItems(list, delegate { return overlay.Theme; });
            UiKit.DarkItems(actionBox, delegate { return overlay.Theme; });
            list.SelectedIndexChanged += delegate { if (!loading) LoadProps(); };
            labelBox.TextChanged += delegate { if (loading || Cur == null) return; Cur.Label = labelBox.Text; RefreshItem(); };
            actionBox.SelectedIndexChanged += delegate { if (loading || Cur == null) return; Cur.Action = (ButtonAction)actionBox.SelectedIndex; CheckKey(); RefreshItem(); };
            keyBox.TextChanged += delegate { KeyEdited(); };
            keyBox.SelectedIndexChanged += delegate { KeyEdited(); };
            sizeBox.ValueChanged += delegate { if (loading || Cur == null) return; Cur.Size = (int)sizeBox.Value; };
            tintBox.CheckedChanged += delegate { if (loading || Cur == null) return; Cur.IconTint = tintBox.Checked; };
            showLabelBox.CheckedChanged += delegate { if (loading || Cur == null) return; Cur.ShowLabel = showLabelBox.Checked; };
            FormClosed += delegate { if (iconPreview.Image != null) iconPreview.Image.Dispose(); };

            ClientSize = new Size(Em(46), Em(31));
            MinimumSize = new Size(Em(36), Em(26));
            RefreshList();
            if (Game.Buttons.Count > 0) list.SelectedIndex = select >= 0 && select < Game.Buttons.Count ? select : 0;
            LoadProps();
        }

        private void AddRow(int row, string label, Control c)
        {
            props.Controls.Add(UiKit.Lbl(label), 0, row);
            c.Margin = c is TableLayoutPanel || c is FlowLayoutPanel ? new Padding(0) : new Padding(4, 8, 4, 4);
            props.Controls.Add(c, 1, row);
        }

        private ButtonDef Cur { get { return list.SelectedIndex >= 0 && list.SelectedIndex < Game.Buttons.Count ? Game.Buttons[list.SelectedIndex] : null; } }

        private static string Summary(ButtonDef b) { return Describe(b) + (b.HasIcon ? "  [image]" : ""); }

        private static string Describe(ButtonDef b)
        {
            switch (b.Action)
            {
                case ButtonAction.Hold: return b.Label + "   (hold " + b.Key + ")";
                case ButtonAction.Toggle: return b.Label + "   (toggle " + b.Key + ")";
                case ButtonAction.WheelUp: return b.Label + "   (wheel up)";
                case ButtonAction.WheelDown: return b.Label + "   (wheel down)";
                default: return b.Label + "   (" + b.Key + ")";
            }
        }

        private void RefreshList()
        {
            loading = true;
            list.BeginUpdate();
            list.Items.Clear();
            foreach (ButtonDef b in Game.Buttons) list.Items.Add(Summary(b));
            list.EndUpdate();
            loading = false;
        }

        private void RefreshItem()
        {
            int i = list.SelectedIndex;
            if (i < 0) return;
            loading = true;
            list.Items[i] = Summary(Game.Buttons[i]);
            list.SelectedIndex = i;
            loading = false;
        }

        private void LoadProps()
        {
            ButtonDef b = Cur;
            loading = true;
            props.Enabled = b != null;
            labelBox.Text = b == null ? "" : b.Label;
            actionBox.SelectedIndex = b == null ? -1 : (int)b.Action;
            keyBox.Text = b == null ? "" : b.Key;
            sizeBox.Value = b == null ? 76 : Math.Max(sizeBox.Minimum, Math.Min(sizeBox.Maximum, b.Size));
            loading = false;
            FinishCapture();
            ShowColors();
            ShowImage();
            CheckKey();
        }

        private void ShowImage()
        {
            ButtonDef b = Cur;
            Image old = iconPreview.Image;
            iconPreview.Image = b == null ? null : ImageFile.Load(Game.IconPath(b));
            if (old != null) old.Dispose();
            loading = true;
            tintBox.Checked = b != null && b.IconTint;
            showLabelBox.Checked = b != null && b.ShowLabel;
            loading = false;
            tintBox.Enabled = showLabelBox.Enabled = b != null && b.HasIcon;
        }

        private void ChooseIcon()
        {
            ButtonDef b = Cur;
            if (b == null) return;
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Title = "Choose an image for \"" + b.Label + "\"";
                d.Filter = "Images (*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.ico)|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.ico|All files (*.*)|*.*";
                string dir = Game.FolderPath == null ? null : Path.Combine(Game.FolderPath, GameDef.IconFolder);
                if (dir != null && Directory.Exists(dir)) d.InitialDirectory = dir;
                if (d.ShowDialog(this) != DialogResult.OK) return;
                using (Bitmap test = ImageFile.Load(d.FileName))
                    if (test == null) { Warn("That file could not be read as an image."); return; }
                b.Icon = d.FileName; // copied into the game's icons folder on Save
                ShowImage(); RefreshItem();
            }
        }

        private void KeyEdited()
        {
            if (loading || Cur == null) return;
            Cur.Key = keyBox.Text.Trim();
            CheckKey(); RefreshItem();
        }

        private void ShowColors()
        {
            ButtonDef b = Cur;
            UiKit.Swatch(fillBtn, b == null ? null : b.Fill, "Theme");
            UiKit.Swatch(textBtn, b == null ? null : b.TextColor, "Theme");
        }

        private void PickColor(bool fill)
        {
            ButtonDef b = Cur;
            if (b == null) return;
            Color c = fill ? (b.Fill ?? overlay.Theme.Fill) : (b.TextColor ?? overlay.Theme.Text);
            if (!UiKit.PickColor(this, ref c)) return;
            if (fill) b.Fill = c; else b.TextColor = c;
            ShowColors();
        }

        private void CheckKey()
        {
            ButtonDef b = Cur;
            bool usesKey = b != null && b.UsesKey;
            keyBox.Enabled = usesKey; captureBtn.Enabled = usesKey;
            keyHint.ForeColor = UiKit.Hint;
            if (b == null) { keyHint.Text = ""; return; }
            if (!usesKey) { keyHint.Text = "Sends one mouse-wheel step at the centre of the app or game window."; return; }
            Keys[] keys; string error;
            if (!KeyChord.TryParse(b.Key, out keys, out error))
            {
                keyHint.ForeColor = UiKit.Bad;
                keyHint.Text = error + ". Pick from the list, use Press key..., or type a name such as J, Tab, F5 or Ctrl+S.";
                return;
            }
            keyHint.Text = b.Action == ButtonAction.Hold ? "Held down while your finger stays on the circle."
                : b.Action == ButtonAction.Toggle ? "First tap holds the key down; the next tap releases it."
                : "Taps the key once.";
        }

        private void AddButton()
        {
            ButtonDef b = new ButtonDef();
            int n = Game.Buttons.Count;
            b.Label = "Button " + (n + 1);
            b.X = 0.5 + 0.04 * (n % 5 - 2); b.Y = 0.5 + 0.06 * (n / 5 % 3 - 1);
            Game.Buttons.Add(b);
            RefreshList();
            list.SelectedIndex = Game.Buttons.Count - 1;
            labelBox.Focus(); labelBox.SelectAll();
        }

        private void CopyButton()
        {
            ButtonDef b = Cur;
            if (b == null) return;
            ButtonDef c = b.Clone();
            c.Label = b.Label + " copy"; c.X = b.X - 0.04;
            c.TopRightAnchor = false;
            int i = list.SelectedIndex + 1;
            Game.Buttons.Insert(i, c);
            RefreshList();
            list.SelectedIndex = i;
        }

        private void RemoveButton()
        {
            int i = list.SelectedIndex;
            if (i < 0) return;
            Game.Buttons.RemoveAt(i);
            RefreshList();
            if (Game.Buttons.Count > 0) list.SelectedIndex = Math.Min(i, Game.Buttons.Count - 1); else LoadProps();
        }

        private void MoveButton(int delta)
        {
            int i = list.SelectedIndex, j = i + delta;
            if (i < 0 || j < 0 || j >= Game.Buttons.Count) return;
            ButtonDef b = Game.Buttons[i];
            Game.Buttons[i] = Game.Buttons[j]; Game.Buttons[j] = b;
            RefreshList();
            list.SelectedIndex = j;
        }

        private void StartCapture()
        {
            if (Cur == null || !Cur.UsesKey) return;
            capturing = true;
            captureBtn.Text = "Press now...";
        }

        private void FinishCapture()
        {
            capturing = false;
            captureBtn.Text = "Press key...";
        }

        // While capturing, every key (including Tab, Escape and Alt) is taken as the binding.
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (!capturing) return base.ProcessCmdKey(ref msg, keyData);
            keyBox.Text = KeyChord.Format(keyData);
            if (!KeyChord.IsModifier(keyData & Keys.KeyCode)) FinishCapture();
            return true;
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            if (capturing && KeyChord.IsModifier(e.KeyCode)) { FinishCapture(); e.Handled = true; }
            base.OnKeyUp(e);
        }

        private void SaveGame()
        {
            string name = nameBox.Text.Trim();
            if (name.Length == 0) { Warn("Give the game or app a name."); nameBox.Focus(); return; }
            for (int i = 0; i < Game.Buttons.Count; i++)
            {
                ButtonDef b = Game.Buttons[i];
                Keys[] keys; string error;
                if (b.UsesKey && !KeyChord.TryParse(b.Key, out keys, out error))
                {
                    list.SelectedIndex = i;
                    Warn("\"" + b.Label + "\": " + error + ".");
                    return;
                }
            }
            Game.Name = name;
            Game.UseScanCodes = scanBox.Checked;
            try { Game.Save(); }
            catch (Exception e) { Warn("Could not save the layout:\n" + e.Message); return; }
            DialogResult = DialogResult.OK;
        }

        private void DeleteGame()
        {
            if (isNew) { DialogResult = DialogResult.Cancel; return; }
            if (MessageBox.Show(this, "Delete \"" + Game.Name + "\"?\n\nThis removes the folder and everything in it, including its images:\n" + Game.FolderPath, "TouchCompanion", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            try { Directory.Delete(Game.FolderPath, true); }
            catch (Exception e) { Warn("Could not delete:\n" + e.Message); return; }
            DialogResult = DialogResult.Abort;
        }
    }

    internal sealed class ThemeEditor : DialogBase
    {
        internal Theme Work;
        internal readonly ThemeLibrary Library;
        private readonly Theme[] presets = Theme.Presets();
        private readonly ComboBox presetBox = new ComboBox(), fontBox = new ComboBox();
        private readonly TextBox nameBox = new TextBox();
        private readonly Button deleteTheme;
        private string originalName, loadedTheme;
        private readonly NumericUpDown ringBox = new NumericUpDown(), hubSizeBox = new NumericUpDown(), opacityBox = new NumericUpDown();
        private readonly List<ColorRow> rows = new List<ColorRow>();
        private bool loading;

        private sealed class ColorRow { internal Func<Theme, Color> Get; internal Action<Theme, Color> Set; internal Button Btn; }

        internal ThemeEditor(Overlay o, Theme t) : base(o, "Theme")
        {
            Work = t;
            Library = o.Settings.CustomThemes.Clone();
            originalName = Library.Find(t.Name) >= 0 ? t.Name : null;
            loadedTheme = Json.Write(Work.ToJson());
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill; root.Padding = new Padding(12); root.ColumnCount = 1; root.AutoScroll = true;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            Controls.Add(root);

            // Built-in and personal themes share the picker; built-ins are never overwritten.
            presetBox.DropDownStyle = ComboBoxStyle.DropDownList; presetBox.Width = Em(10);
            UiKit.DarkItems(presetBox, delegate { return Work; });
            presetBox.Margin = new Padding(4, 8, 4, 4);
            deleteTheme = UiKit.Btn("Delete saved theme", delegate { DeleteTheme(); });
            presetBox.SelectedIndexChanged += delegate { deleteTheme.Enabled = presetBox.SelectedIndex >= presets.Length; };
            root.Controls.Add(UiKit.Flow(UiKit.Lbl("Theme"), presetBox, UiKit.Btn("Load theme", delegate { ApplyPreset(); })));
            root.Controls.Add(UiKit.Flow(UiKit.Btn("New copy", delegate { NewTheme(); }), deleteTheme));
            nameBox.Width = Em(18); nameBox.MaxLength = 80;
            root.Controls.Add(UiKit.Flow(UiKit.Lbl("Theme name"), nameBox));
            RefreshThemes(Work.Name);

            // Colours, two per line.
            TableLayoutPanel colours = UiKit.Grid(SizeType.AutoSize, SizeType.AutoSize, SizeType.AutoSize, SizeType.AutoSize);
            colours.Margin = new Padding(0, 10, 0, 0);
            AddColor(colours, "Button fill", delegate(Theme x) { return x.Fill; }, delegate(Theme x, Color c) { x.Fill = c; });
            AddColor(colours, "Button ring", delegate(Theme x) { return x.Ring; }, delegate(Theme x, Color c) { x.Ring = c; });
            AddColor(colours, "Button text", delegate(Theme x) { return x.Text; }, delegate(Theme x, Color c) { x.Text = c; });
            AddColor(colours, "Pressed", delegate(Theme x) { return x.Pressed; }, delegate(Theme x, Color c) { x.Pressed = c; });
            AddColor(colours, "Toggled on fill", delegate(Theme x) { return x.Active; }, delegate(Theme x, Color c) { x.Active = c; });
            AddColor(colours, "Toggled on text", delegate(Theme x) { return x.ActiveText; }, delegate(Theme x, Color c) { x.ActiveText = c; });
            AddColor(colours, "Hub fill", delegate(Theme x) { return x.HubFill; }, delegate(Theme x, Color c) { x.HubFill = c; });
            AddColor(colours, "Hub ring", delegate(Theme x) { return x.HubRing; }, delegate(Theme x, Color c) { x.HubRing = c; });
            AddColor(colours, "Hub off mark", delegate(Theme x) { return x.HubText; }, delegate(Theme x, Color c) { x.HubText = c; });
            AddColor(colours, "Controls-off text", delegate(Theme x) { return x.Disabled; }, delegate(Theme x, Color c) { x.Disabled = c; });
            root.Controls.Add(colours);

            // Shape and text.
            TableLayoutPanel other = UiKit.Grid(SizeType.AutoSize, SizeType.AutoSize, SizeType.AutoSize, SizeType.AutoSize);
            other.Margin = new Padding(0, 10, 0, 0);
            fontBox.DropDownStyle = ComboBoxStyle.DropDown; fontBox.Width = Em(11); fontBox.MaxDropDownItems = 14;
            using (InstalledFontCollection fonts = new InstalledFontCollection())
                foreach (FontFamily f in fonts.Families) fontBox.Items.Add(f.Name);
            foreach (string extra in new string[] { "Bahnschrift SemiBold", "Bahnschrift Light", "Segoe UI Semibold", "Segoe UI Black" })
                if (!fontBox.Items.Contains(extra)) fontBox.Items.Add(extra);
            ringBox.Minimum = 0; ringBox.Maximum = 12; ringBox.Width = Em(4);
            hubSizeBox.Minimum = 40; hubSizeBox.Maximum = 160; hubSizeBox.Increment = 4; hubSizeBox.Width = Em(4);
            opacityBox.Minimum = 30; opacityBox.Maximum = 100; opacityBox.Increment = 5; opacityBox.Width = Em(4);
            AddField(other, 0, 0, "Font", fontBox);
            AddField(other, 1, 0, "Ring width", ringBox);
            AddField(other, 1, 2, "Hub size", hubSizeBox);
            AddField(other, 2, 0, "Opacity %", opacityBox);
            root.Controls.Add(other);

            root.Controls.Add(UiKit.HintLbl("Changes preview live. Save keeps your named theme for reuse; New copy starts another version. Cancel discards edits and deletions. Per-button colours override the theme.", Em(32)));

            TableLayoutPanel foot = UiKit.Grid(SizeType.Percent, SizeType.AutoSize, SizeType.AutoSize);
            Button save = UiKit.Btn("Save and use", delegate { SaveTheme(); }); save.Tag = "primary";
            foot.Controls.Add(new Label { AutoSize = true }, 0, 0);
            foot.Controls.Add(UiKit.Btn("Cancel", delegate { DialogResult = DialogResult.Cancel; }), 1, 0);
            foot.Controls.Add(save, 2, 0);
            root.Controls.Add(foot);

            fontBox.TextChanged += delegate { Changed(false); };
            fontBox.SelectedIndexChanged += delegate { Changed(false); };
            ringBox.ValueChanged += delegate { Changed(false); };
            hubSizeBox.ValueChanged += delegate { Changed(false); };
            opacityBox.ValueChanged += delegate { Changed(false); };
            nameBox.TextChanged += delegate { if (!loading) Work.Name = nameBox.Text; };

            ClientSize = new Size(Em(36), Em(29));
            MinimumSize = new Size(Em(30), Em(18));
            LoadFields();
        }

        private void AddColor(TableLayoutPanel grid, string label, Func<Theme, Color> get, Action<Theme, Color> set)
        {
            ColorRow r = new ColorRow();
            r.Get = get; r.Set = set;
            r.Btn = UiKit.Btn("", delegate
            {
                Color c = r.Get(Work);
                if (UiKit.PickColor(this, ref c)) { r.Set(Work, c); Changed(true); }
            });
            r.Btn.MinimumSize = new Size(Em(6), 0);
            int n = rows.Count;
            grid.Controls.Add(UiKit.Lbl(label), n % 2 * 2, n / 2);
            grid.Controls.Add(r.Btn, n % 2 * 2 + 1, n / 2);
            rows.Add(r);
        }

        private void AddField(TableLayoutPanel grid, int row, int col, string label, Control c)
        {
            c.Margin = new Padding(4, 8, 20, 4);
            grid.Controls.Add(UiKit.Lbl(label), col, row);
            grid.Controls.Add(c, col + 1, row);
        }

        private void LoadFields()
        {
            loading = true;
            nameBox.Text = Work.Name;
            fontBox.Text = Work.FontName;
            ringBox.Value = Math.Max(ringBox.Minimum, Math.Min(ringBox.Maximum, Work.RingWidth));
            hubSizeBox.Value = Math.Max(hubSizeBox.Minimum, Math.Min(hubSizeBox.Maximum, Work.HubSize));
            opacityBox.Value = Math.Max(opacityBox.Minimum, Math.Min(opacityBox.Maximum, (decimal)Math.Round(Work.Opacity * 100)));
            loading = false;
            foreach (ColorRow r in rows) UiKit.Swatch(r.Btn, r.Get(Work), "");
        }

        private void ApplyPreset()
        {
            if (presetBox.SelectedIndex < 0) return;
            if (!DiscardEdits()) return;
            int index = presetBox.SelectedIndex;
            Work = index < presets.Length ? presets[index].Clone() : Library.Items[index - presets.Length].Clone();
            originalName = index < presets.Length ? null : Work.Name;
            loadedTheme = Json.Write(Work.ToJson());
            LoadFields();
            UiKit.Style(this, Work); overlay.PreviewTheme(Work);
        }

        private void RefreshThemes(string selected)
        {
            presetBox.Items.Clear();
            int index = -1;
            foreach (Theme t in presets)
            {
                if (string.Equals(t.Name, selected, StringComparison.OrdinalIgnoreCase)) index = presetBox.Items.Count;
                presetBox.Items.Add("Built-in: " + t.Name);
            }
            foreach (Theme t in Library.Items)
            {
                if (string.Equals(t.Name, selected, StringComparison.OrdinalIgnoreCase)) index = presetBox.Items.Count;
                presetBox.Items.Add("Saved: " + t.Name);
            }
            presetBox.SelectedIndex = index;
            deleteTheme.Enabled = index >= presets.Length;
        }

        private bool DiscardEdits()
        {
            return Json.Write(Work.ToJson()) == loadedTheme || MessageBox.Show(this,
                "Discard the unsaved changes to this theme?", "Theme", MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) == DialogResult.Yes;
        }

        private void NewTheme()
        {
            // Copy the current draft, including its unsaved colours.
            Work = Work.Clone();
            Work.Name = Library.UniqueName(Work.Name.Trim() == "" ? "My theme" : Work.Name.Trim() + " copy");
            originalName = null;
            loadedTheme = Json.Write(Work.ToJson());
            RefreshThemes(null); LoadFields();
            nameBox.Focus(); nameBox.SelectAll();
        }

        private void DeleteTheme()
        {
            int index = presetBox.SelectedIndex - presets.Length;
            if (index < 0 || index >= Library.Items.Count) return;
            string name = Library.Items[index].Name;
            if (MessageBox.Show(this, "Delete saved theme \"" + name + "\"? Save and use confirms the deletion; Cancel restores it.",
                "Theme", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            Library.Items.RemoveAt(index);
            if (string.Equals(originalName, name, StringComparison.OrdinalIgnoreCase))
            {
                // Fall back to a built-in so saving does not recreate the deleted theme.
                originalName = null;
                Work = Theme.Default();
                loadedTheme = Json.Write(Work.ToJson());
                LoadFields();
                UiKit.Style(this, Work); overlay.PreviewTheme(Work);
            }
            RefreshThemes(Work.Name);
        }

        private void SaveTheme()
        {
            try
            {
                Work.Name = nameBox.Text.Trim();
                if (!Work.IsUnchangedPreset())
                {
                    Library.Store(Work, originalName);
                    originalName = Work.Name;
                }
                if (!overlay.SaveTheme(Work, Library)) { Warn("Your themes could not be saved. Check that the settings folder is writable, then try again."); return; }
                DialogResult = DialogResult.OK;
            }
            catch (ArgumentException e) { Warn(e.Message); nameBox.Focus(); }
        }

        private void Changed(bool restyle)
        {
            if (loading) return;
            if (fontBox.Text.Trim().Length > 0) Work.FontName = fontBox.Text.Trim();
            Work.RingWidth = (int)ringBox.Value;
            Work.HubSize = (int)hubSizeBox.Value;
            Work.Opacity = (double)opacityBox.Value / 100.0;
            if (Theme.IsPresetName(Work.Name) && !Work.IsUnchangedPreset())
            {
                Work.Name = Library.UniqueName(Work.Name + " custom");
                loading = true; nameBox.Text = Work.Name; loading = false;
            }
            foreach (ColorRow r in rows) UiKit.Swatch(r.Btn, r.Get(Work), "");
            if (restyle) UiKit.Style(this, Work);
            overlay.PreviewTheme(Work);
        }
    }
}
