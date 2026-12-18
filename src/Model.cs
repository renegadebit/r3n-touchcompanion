// TouchCompanion - floating touchscreen buttons for Windows games
// Copyright (C) 2026 R3N
// SPDX-License-Identifier: GPL-3.0-or-later
﻿using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace TouchCompanion
{
    internal static class Paths
    {
        internal static string Root { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TouchCompanion"); } }
        internal static string Games { get { return Path.Combine(Root, "games"); } }
        internal static string Settings { get { return Path.Combine(Root, "settings.json"); } }

        internal static void WriteAtomic(string path, string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + ".tmp";
            File.WriteAllText(temp, text, new UTF8Encoding(false));
            if (File.Exists(path)) File.Replace(temp, path, null); else File.Move(temp, path);
        }
    }

    internal static class ColorText
    {
        internal static string ToHex(Color c)
        {
            return c.A == 255
                ? string.Format("#{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B)
                : string.Format("#{0:X2}{1:X2}{2:X2}{3:X2}", c.A, c.R, c.G, c.B);
        }
        // "#RRGGBB" or "#AARRGGBB".
        internal static bool TryParse(string s, out Color c)
        {
            c = Color.Empty;
            if (string.IsNullOrEmpty(s)) return false;
            s = s.Trim();
            if (s.StartsWith("#")) s = s.Substring(1);
            uint v;
            if ((s.Length != 6 && s.Length != 8) || !uint.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v)) return false;
            if (s.Length == 6) v |= 0xFF000000;
            c = Color.FromArgb(unchecked((int)v));
            return true;
        }
        internal static Color Read(IDictionary<string, object> d, string key, Color def)
        {
            Color c;
            return TryParse(JRead.Str(d, key, null), out c) ? c : def;
        }
    }

    // Key text such as "J", "Tab", "F5" or "Ctrl+Shift+S".
    internal static class KeyChord
    {
        private static readonly Dictionary<string, Keys> Aliases = new Dictionary<string, Keys>(StringComparer.OrdinalIgnoreCase)
        {
            { "ctrl", Keys.ControlKey }, { "control", Keys.ControlKey }, { "lctrl", Keys.LControlKey }, { "rctrl", Keys.RControlKey },
            { "shift", Keys.ShiftKey }, { "lshift", Keys.LShiftKey }, { "rshift", Keys.RShiftKey },
            { "alt", Keys.Menu }, { "lalt", Keys.LMenu }, { "ralt", Keys.RMenu },
            { "win", Keys.LWin }, { "windows", Keys.LWin },
            { "esc", Keys.Escape }, { "enter", Keys.Return }, { "return", Keys.Return },
            { "del", Keys.Delete }, { "ins", Keys.Insert }, { "pgup", Keys.PageUp }, { "pgdn", Keys.PageDown },
            { "backspace", Keys.Back }, { "caps", Keys.CapsLock }, { "spacebar", Keys.Space }
        };

        internal static bool IsModifier(Keys k)
        {
            switch (k)
            {
                case Keys.ShiftKey: case Keys.LShiftKey: case Keys.RShiftKey:
                case Keys.ControlKey: case Keys.LControlKey: case Keys.RControlKey:
                case Keys.Menu: case Keys.LMenu: case Keys.RMenu:
                case Keys.LWin: case Keys.RWin:
                    return true;
            }
            return false;
        }

        private static bool TryKey(string t, out Keys k)
        {
            k = Keys.None;
            if (Aliases.TryGetValue(t, out k)) return true;
            if (t.Length == 1 && t[0] >= '0' && t[0] <= '9') { k = Keys.D0 + (t[0] - '0'); return true; }
            if (t.Length == 4 && t.StartsWith("num", StringComparison.OrdinalIgnoreCase) && char.IsDigit(t[3])) { k = Keys.NumPad0 + (t[3] - '0'); return true; }
            if (t.IndexOf(',') >= 0) return false;
            if (!Enum.TryParse<Keys>(t, true, out k)) return false;
            return k != Keys.None && ((int)k & ~0xFFFF) == 0;
        }

        // Modifiers come first in the result; at most one non-modifier key.
        internal static bool TryParse(string text, out Keys[] keys, out string error)
        {
            keys = new Keys[0]; error = null;
            if (string.IsNullOrEmpty(text) || text.Trim().Length == 0) { error = "No key set"; return false; }
            List<Keys> result = new List<Keys>();
            Keys main = Keys.None;
            foreach (string raw in text.Split('+'))
            {
                string t = raw.Trim();
                Keys k;
                if (t.Length == 0) { error = "Empty part in \"" + text + "\""; return false; }
                if (!TryKey(t, out k)) { error = "Unknown key \"" + t + "\""; return false; }
                if (IsModifier(k)) { if (!result.Contains(k)) result.Add(k); }
                else if (main != Keys.None) { error = "Only one non-modifier key is allowed"; return false; }
                else main = k;
            }
            if (main != Keys.None) result.Add(main);
            keys = result.ToArray();
            return true;
        }

        internal static string Name(Keys code)
        {
            if (code >= Keys.D0 && code <= Keys.D9) return ((int)(code - Keys.D0)).ToString(CultureInfo.InvariantCulture);
            switch (code)
            {
                case Keys.ControlKey: case Keys.LControlKey: return "Ctrl";
                case Keys.RControlKey: return "RCtrl";
                case Keys.ShiftKey: case Keys.LShiftKey: return "Shift";
                case Keys.RShiftKey: return "RShift";
                case Keys.Menu: case Keys.LMenu: return "Alt";
                case Keys.RMenu: return "RAlt";
                case Keys.LWin: case Keys.RWin: return "Win";
                case Keys.Return: return "Enter";
                case Keys.Next: return "PageDown";
                case Keys.Prior: return "PageUp";
                case Keys.Capital: return "CapsLock";
                case Keys.Escape: return "Escape";
            }
            return code.ToString();
        }

        // Formats WinForms key data (code plus modifier flags) as chord text.
        internal static string Format(Keys keyData)
        {
            Keys code = keyData & Keys.KeyCode;
            List<string> parts = new List<string>();
            string name = Name(code);
            if ((keyData & Keys.Control) != 0 && name != "Ctrl" && name != "RCtrl") parts.Add("Ctrl");
            if ((keyData & Keys.Shift) != 0 && name != "Shift" && name != "RShift") parts.Add("Shift");
            if ((keyData & Keys.Alt) != 0 && name != "Alt" && name != "RAlt") parts.Add("Alt");
            parts.Add(name);
            return string.Join("+", parts.ToArray());
        }

        internal static object[] CommonNames()
        {
            List<object> n = new List<object> { "Tab", "Escape", "Space", "Enter", "Back", "Shift", "Ctrl", "Alt" };
            for (char c = 'A'; c <= 'Z'; c++) n.Add(c.ToString());
            for (int i = 0; i <= 9; i++) n.Add(i.ToString(CultureInfo.InvariantCulture));
            for (int i = 1; i <= 12; i++) n.Add("F" + i);
            n.AddRange(new object[] { "Up", "Down", "Left", "Right", "Home", "End", "PageUp", "PageDown", "Insert", "Delete", "CapsLock", "Ctrl+S", "Ctrl+Z", "Alt+Enter" });
            return n.ToArray();
        }
    }

    internal enum ButtonAction { Tap, Hold, Toggle, WheelUp, WheelDown }

    internal sealed class ButtonDef
    {
        internal string Label = "Button", Key = "";
        internal ButtonAction Action = ButtonAction.Tap;
        internal double X = 0.5, Y = 0.5;   // centre, as a fraction of the primary screen
        internal int Size = 76;             // diameter in logical (96 dpi) pixels
        internal Color? Fill, TextColor;    // null = theme colour
        internal string Icon = "";          // image path relative to the game folder (absolute until the game is saved)
        internal bool IconTint = true;      // recolour the image with the text colour (for single-colour glyphs)
        internal bool ShowLabel;            // show the label under the image
        internal bool TopRightAnchor;      // default placement; dragging switches back to x/y
        internal bool HasIcon { get { return !string.IsNullOrEmpty(Icon); } }

        internal bool UsesKey { get { return Action == ButtonAction.Tap || Action == ButtonAction.Hold || Action == ButtonAction.Toggle; } }
        internal ButtonDef Clone() { return (ButtonDef)MemberwiseClone(); }

        internal static double EdgePosition(int screenExtent, int size, float dpi)
        {
            return (size / 2.0 + 16) * dpi / Math.Max(1, screenExtent);
        }

        internal double Position(bool horizontal, int screenExtent, float dpi)
        {
            if (!TopRightAnchor) return horizontal ? X : Y;
            double inset = EdgePosition(screenExtent, Size, dpi);
            return horizontal ? 1 - inset : inset;
        }

        internal void MoveTo(double x, double y)
        {
            X = x; Y = y; TopRightAnchor = false;
        }

        internal static string ActionName(ButtonAction a)
        {
            switch (a)
            {
                case ButtonAction.Hold: return "hold";
                case ButtonAction.Toggle: return "toggle";
                case ButtonAction.WheelUp: return "wheelUp";
                case ButtonAction.WheelDown: return "wheelDown";
                default: return "tap";
            }
        }
        internal static ButtonAction ParseAction(string s)
        {
            switch ((s ?? "").Trim().ToLowerInvariant())
            {
                case "hold": return ButtonAction.Hold;
                case "toggle": return ButtonAction.Toggle;
                case "wheelup": return ButtonAction.WheelUp;
                case "wheeldown": return ButtonAction.WheelDown;
                default: return ButtonAction.Tap;
            }
        }

        internal JObj ToJson()
        {
            JObj o = new JObj();
            o.Add("label", Label);
            o.Add("action", ActionName(Action));
            if (UsesKey) o.Add("key", Key);
            o.Add("x", Math.Round(X, 4));
            o.Add("y", Math.Round(Y, 4));
            o.Add("size", Size);
            if (TopRightAnchor) o.Add("anchor", "topRight");
            if (Fill.HasValue) o.Add("fill", ColorText.ToHex(Fill.Value));
            if (TextColor.HasValue) o.Add("text", ColorText.ToHex(TextColor.Value));
            if (!string.IsNullOrEmpty(Icon))
            {
                o.Add("icon", Icon.Replace('\\', '/'));
                o.Add("tint", IconTint);
                o.Add("showLabel", ShowLabel);
            }
            return o;
        }

        internal static ButtonDef FromJson(IDictionary<string, object> d)
        {
            ButtonDef b = new ButtonDef();
            b.Label = JRead.Str(d, "label", "Button");
            b.Action = ParseAction(JRead.Str(d, "action", "tap"));
            b.Key = JRead.Str(d, "key", "");
            b.X = Clamp(JRead.Num(d, "x", 0.5), -2, 3);
            b.Y = Clamp(JRead.Num(d, "y", 0.5), -2, 3);
            b.Size = (int)Clamp(JRead.Num(d, "size", 76), 36, 240);
            b.TopRightAnchor = string.Equals(JRead.Str(d, "anchor", ""), "topRight", StringComparison.OrdinalIgnoreCase);
            Color c;
            if (ColorText.TryParse(JRead.Str(d, "fill", null), out c)) b.Fill = c;
            if (ColorText.TryParse(JRead.Str(d, "text", null), out c)) b.TextColor = c;
            b.Icon = JRead.Str(d, "icon", "").Trim();
            b.IconTint = JRead.Bool(d, "tint", true);
            b.ShowLabel = JRead.Bool(d, "showLabel", false);
            return b;
        }

        internal static double Clamp(double v, double lo, double hi) { return double.IsNaN(v) ? lo : Math.Max(lo, Math.Min(hi, v)); }
    }

    internal sealed class GameDef
    {
        internal const string JsonName = "game.json", IconFolder = "icons";
        internal string Folder;     // folder name under games\, e.g. "disco-elysium-the-final-cut"; null until first saved
        internal string Name = "New game / app", Notes = "";
        internal bool UseScanCodes = true;
        internal List<ButtonDef> Buttons = new List<ButtonDef>();

        internal string FolderPath { get { return Folder == null ? null : Path.Combine(Paths.Games, Folder); } }
        internal string JsonPath { get { return Folder == null ? null : Path.Combine(FolderPath, JsonName); } }

        // Absolute path of a button image, or null.
        internal string IconPath(ButtonDef b)
        {
            if (!b.HasIcon) return null;
            try
            {
                if (Path.IsPathRooted(b.Icon)) return b.Icon;
                return Folder == null ? null : Path.GetFullPath(Path.Combine(FolderPath, b.Icon.Replace('/', '\\')));
            }
            catch (ArgumentException) { return null; }
            catch (NotSupportedException) { return null; }
        }

        internal GameDef Clone()
        {
            GameDef g = (GameDef)MemberwiseClone();
            g.Buttons = new List<ButtonDef>();
            foreach (ButtonDef b in Buttons) g.Buttons.Add(b.Clone());
            return g;
        }

        internal string ToJsonText()
        {
            JObj o = new JObj();
            o.Add("name", Name);
            if (!string.IsNullOrEmpty(Notes)) o.Add("notes", Notes);
            o.Add("useScanCodes", UseScanCodes);
            List<object> list = new List<object>();
            foreach (ButtonDef b in Buttons) list.Add(b.ToJson());
            o.Add("buttons", list);
            return Json.Write(o);
        }

        internal static GameDef Load(string folderPath)
        {
            IDictionary<string, object> d = Json.Parse(File.ReadAllText(Path.Combine(folderPath, JsonName)));
            GameDef g = new GameDef();
            g.Folder = Path.GetFileName(folderPath);
            g.Name = JRead.Str(d, "name", g.Folder);
            g.Notes = JRead.Str(d, "notes", "");
            g.UseScanCodes = JRead.Bool(d, "useScanCodes", true);
            IList list = JRead.List(d, "buttons");
            if (list != null)
                foreach (object o in list)
                {
                    IDictionary<string, object> b = o as IDictionary<string, object>;
                    if (b != null) g.Buttons.Add(ButtonDef.FromJson(b));
                }
            return g;
        }

        internal void Save()
        {
            if (Folder == null) Folder = UniqueFolder(Slug(Name));
            Directory.CreateDirectory(FolderPath);
            ImportIcons();
            Paths.WriteAtomic(JsonPath, ToJsonText());
        }

        // Copies images chosen from elsewhere into this game's icons folder so the folder is self-contained.
        private void ImportIcons()
        {
            string iconDir = Path.Combine(FolderPath, IconFolder);
            string root = Path.GetFullPath(FolderPath).TrimEnd('\\') + "\\";
            foreach (ButtonDef b in Buttons)
            {
                if (!b.HasIcon || !Path.IsPathRooted(b.Icon)) continue;
                string src = Path.GetFullPath(b.Icon);
                if (src.StartsWith(root, StringComparison.OrdinalIgnoreCase)) { b.Icon = src.Substring(root.Length).Replace('\\', '/'); continue; }
                if (!File.Exists(src)) continue;
                Directory.CreateDirectory(iconDir);
                string baseName = Slug(Path.GetFileNameWithoutExtension(src)), ext = Path.GetExtension(src).ToLowerInvariant();
                if (baseName == "game") baseName = "icon";
                string name = baseName + ext;
                for (int n = 2; File.Exists(Path.Combine(iconDir, name)); n++) name = baseName + "-" + n + ext;
                File.Copy(src, Path.Combine(iconDir, name));
                b.Icon = IconFolder + "/" + name;
            }
        }

        internal static string Slug(string name)
        {
            StringBuilder sb = new StringBuilder();
            foreach (char c in (name ?? "").ToLowerInvariant())
            {
                if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9')) sb.Append(c);
                else if (sb.Length > 0 && sb[sb.Length - 1] != '-') sb.Append('-');
            }
            string slug = sb.ToString().Trim('-');
            if (slug.Length > 40) slug = slug.Substring(0, 40).Trim('-');
            return slug.Length == 0 ? "game" : slug;
        }

        internal static string UniqueFolder(string slug)
        {
            string name = slug;
            for (int n = 2; Directory.Exists(Path.Combine(Paths.Games, name)) || File.Exists(Path.Combine(Paths.Games, name)); n++) name = slug + "-" + n;
            return name;
        }

        // v2.0 kept games as games\<name>.json; move each into its own folder as game.json.
        // Returns old file name -> new folder name, so the active game can follow.
        internal static Dictionary<string, string> MigrateFlatFiles(List<string> errors)
        {
            Dictionary<string, string> moved = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            Directory.CreateDirectory(Paths.Games);
            foreach (string f in Directory.GetFiles(Paths.Games, "*.json"))
            {
                try
                {
                    string folder = UniqueFolder(Slug(Path.GetFileNameWithoutExtension(f)));
                    Directory.CreateDirectory(Path.Combine(Paths.Games, folder));
                    File.Move(f, Path.Combine(Paths.Games, folder, JsonName));
                    moved[Path.GetFileName(f)] = folder;
                }
                catch (Exception e) { errors.Add(Path.GetFileName(f) + ": " + e.Message); }
            }
            return moved;
        }

        // Game folders shipped next to the exe (games\<name>\game.json) are copied into the
        // user's library once each. A game the user later deletes is not brought back.
        internal static bool InstallBundled(List<string> installed)
        {
            bool changed = false;
            string bundled = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "games");
            if (!Directory.Exists(bundled) || string.Equals(Path.GetFullPath(bundled).TrimEnd('\\'), Path.GetFullPath(Paths.Games).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) return false;
            foreach (string dir in Directory.GetDirectories(bundled))
            {
                string name = Path.GetFileName(dir);
                if (installed.Contains(name) || !File.Exists(Path.Combine(dir, JsonName))) continue;
                string target = Path.Combine(Paths.Games, name);
                try
                {
                    if (!Directory.Exists(target)) CopyTree(dir, target);
                    else MergeBundle(dir, target);
                }
                catch { continue; }
                installed.Add(name);
                changed = true;
            }
            return changed;
        }

        // The user already has this game (e.g. migrated from an older version): add the bundle's
        // missing files and give image-less buttons the bundle's image for the same label.
        // Positions, keys and anything the user set are kept.
        private static void MergeBundle(string from, string to)
        {
            CopyMissing(from, to);
            if (!File.Exists(Path.Combine(to, JsonName))) return;
            GameDef bundle = Load(from), mine = Load(to);
            bool changed = false;
            foreach (ButtonDef b in mine.Buttons)
            {
                if (b.HasIcon) continue;
                ButtonDef match = bundle.Buttons.Find(delegate(ButtonDef x) { return x.HasIcon && string.Equals(x.Label, b.Label, StringComparison.OrdinalIgnoreCase); });
                if (match == null) continue;
                b.Icon = match.Icon; b.IconTint = match.IconTint; b.ShowLabel = match.ShowLabel;
                changed = true;
            }
            if (changed) mine.Save();
        }

        private static void CopyMissing(string from, string to)
        {
            Directory.CreateDirectory(to);
            foreach (string f in Directory.GetFiles(from))
            {
                string dest = Path.Combine(to, Path.GetFileName(f));
                if (!File.Exists(dest)) File.Copy(f, dest);
            }
            foreach (string d in Directory.GetDirectories(from)) CopyMissing(d, Path.Combine(to, Path.GetFileName(d)));
        }

        private static void CopyTree(string from, string to)
        {
            Directory.CreateDirectory(to);
            foreach (string f in Directory.GetFiles(from)) File.Copy(f, Path.Combine(to, Path.GetFileName(f)));
            foreach (string d in Directory.GetDirectories(from)) CopyTree(d, Path.Combine(to, Path.GetFileName(d)));
        }

        internal static List<GameDef> LoadAll(List<string> errors)
        {
            Directory.CreateDirectory(Paths.Games);
            List<GameDef> games = new List<GameDef>();
            foreach (string dir in Directory.GetDirectories(Paths.Games))
            {
                if (!File.Exists(Path.Combine(dir, JsonName))) continue;
                try { games.Add(Load(dir)); }
                catch (Exception e) { errors.Add(Path.GetFileName(dir) + ": " + e.Message); }
            }
            games.Sort(delegate(GameDef a, GameDef b) { return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase); });
            return games;
        }

        private static void Add(GameDef g, string label, ButtonAction action, string key, double x, double y)
        {
            ButtonDef b = new ButtonDef();
            b.Label = label; b.Action = action; b.Key = key; b.X = x; b.Y = y;
            g.Buttons.Add(b);
        }

        internal static GameDef DiscoElysium()
        {
            GameDef g = new GameDef();
            g.Name = "Disco Elysium - The Final Cut";
            g.Notes = "Use borderless or windowed mode. Tap the game once so it has keyboard focus.";
            Add(g, "Highlight", ButtonAction.Toggle, "Tab", 0.0365, 0.4375);
            Add(g, "Pause", ButtonAction.Tap, "Escape", 0.969, 0.039);
            g.Buttons[g.Buttons.Count - 1].TopRightAnchor = true;
            Add(g, "Zoom +", ButtonAction.WheelUp, "", 0.0365, 0.3125);
            Add(g, "Zoom -", ButtonAction.WheelDown, "", 0.0365, 0.5625);
            return g;
        }
    }

    internal sealed class Theme
    {
        internal string Name = "R3N", HubLabel = "TC", FontName = "Bahnschrift SemiBold";
        internal Color Fill, Ring, Text, Active, ActiveText, Pressed, Disabled, HubFill, HubRing, HubText;
        internal int RingWidth = 3, HubSize = 64;
        internal double Opacity = 0.94;

        internal Theme Clone() { return (Theme)MemberwiseClone(); }

        private static Color C(string hex) { Color c; ColorText.TryParse(hex, out c); return c; }

        internal static Theme R3N()
        {
            Theme t = new Theme();
            t.Fill = C("#0E0E10"); t.Ring = C("#E10600"); t.Text = C("#F2F2F2");
            t.Active = C("#E10600"); t.ActiveText = C("#FFFFFF"); t.Pressed = C("#7A0A06"); t.Disabled = C("#5A5A5E");
            t.HubFill = C("#E10600"); t.HubRing = C("#0E0E10"); t.HubText = C("#0E0E10");
            return t;
        }

        internal static Theme Stealth()
        {
            Theme t = R3N();
            t.Name = "R3N Stealth";
            t.Fill = C("#A0000000"); t.Ring = C("#C0E10600"); t.Text = C("#E6E6E6"); t.Pressed = C("#5A0000");
            t.HubFill = C("#A0000000"); t.HubRing = C("#E10600"); t.HubText = C("#E10600");
            t.RingWidth = 2; t.Opacity = 0.85;
            return t;
        }

        internal static Theme Classic()
        {
            Theme t = new Theme();
            t.Name = "Classic"; t.HubLabel = "TC"; t.FontName = "Segoe UI Semibold";
            t.Fill = C("#2C3039"); t.Ring = C("#535C6E"); t.Text = C("#F5F5F5");
            t.Active = C("#1F7663"); t.ActiveText = C("#FFFFFF"); t.Pressed = C("#535C6E"); t.Disabled = C("#80808A");
            t.HubFill = C("#17191E"); t.HubRing = C("#535C6E"); t.HubText = C("#C0C0C0");
            t.RingWidth = 2; t.Opacity = 0.92;
            return t;
        }

        internal static Theme[] Presets() { return new Theme[] { Stealth(), R3N(), Classic() }; }
        internal static Theme Default() { return Stealth(); }

        internal static bool IsPresetName(string name)
        {
            foreach (Theme t in Presets())
                if (string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        internal bool IsUnchangedPreset()
        {
            foreach (Theme t in Presets())
                if (Json.Write(t.ToJson()) == Json.Write(ToJson())) return true;
            return false;
        }

        internal JObj ToJson()
        {
            JObj o = new JObj();
            o.Add("name", Name);
            o.Add("buttonFill", ColorText.ToHex(Fill)); o.Add("buttonRing", ColorText.ToHex(Ring)); o.Add("buttonText", ColorText.ToHex(Text));
            o.Add("activeFill", ColorText.ToHex(Active)); o.Add("activeText", ColorText.ToHex(ActiveText));
            o.Add("pressedFill", ColorText.ToHex(Pressed)); o.Add("disabledText", ColorText.ToHex(Disabled));
            o.Add("hubFill", ColorText.ToHex(HubFill)); o.Add("hubRing", ColorText.ToHex(HubRing)); o.Add("hubText", ColorText.ToHex(HubText));
            o.Add("hubLabel", HubLabel); o.Add("font", FontName);
            o.Add("ringWidth", RingWidth); o.Add("hubSize", HubSize); o.Add("opacity", Math.Round(Opacity, 2));
            return o;
        }

        internal static Theme FromJson(IDictionary<string, object> d)
        {
            Theme t = Default();
            if (d == null) return t;
            t.Name = JRead.Str(d, "name", t.Name);
            t.Fill = ColorText.Read(d, "buttonFill", t.Fill); t.Ring = ColorText.Read(d, "buttonRing", t.Ring); t.Text = ColorText.Read(d, "buttonText", t.Text);
            t.Active = ColorText.Read(d, "activeFill", t.Active); t.ActiveText = ColorText.Read(d, "activeText", t.ActiveText);
            t.Pressed = ColorText.Read(d, "pressedFill", t.Pressed); t.Disabled = ColorText.Read(d, "disabledText", t.Disabled);
            t.HubFill = ColorText.Read(d, "hubFill", t.HubFill); t.HubRing = ColorText.Read(d, "hubRing", t.HubRing); t.HubText = ColorText.Read(d, "hubText", t.HubText);
            t.HubLabel = JRead.Str(d, "hubLabel", t.HubLabel); t.FontName = JRead.Str(d, "font", t.FontName);
            t.RingWidth = (int)ButtonDef.Clamp(JRead.Num(d, "ringWidth", t.RingWidth), 0, 12);
            t.HubSize = (int)ButtonDef.Clamp(JRead.Num(d, "hubSize", t.HubSize), 40, 160);
            t.Opacity = ButtonDef.Clamp(JRead.Num(d, "opacity", t.Opacity), 0.3, 1);
            return t;
        }
    }

    // Edits are made on a copy; the editor commits the library together with the active theme.
    internal sealed class ThemeLibrary
    {
        internal readonly List<Theme> Items = new List<Theme>();

        internal ThemeLibrary Clone()
        {
            ThemeLibrary copy = new ThemeLibrary();
            foreach (Theme t in Items) copy.Items.Add(t.Clone());
            return copy;
        }

        internal int Find(string name)
        {
            return Items.FindIndex(delegate(Theme t) { return string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase); });
        }

        internal string UniqueName(string basis)
        {
            if (basis.Length > 72) basis = basis.Substring(0, 72).TrimEnd();
            string name = basis;
            for (int n = 2; Find(name) >= 0 || Theme.IsPresetName(name); n++) name = basis + " " + n;
            return name;
        }

        internal void Store(Theme theme, string originalName)
        {
            string name = (theme.Name ?? "").Trim();
            if (name.Length == 0) throw new ArgumentException("Give your theme a name.");
            if (name.Length > 80) throw new ArgumentException("Theme names can have up to 80 characters.");
            if (Theme.IsPresetName(name)) throw new ArgumentException("That name belongs to a built-in theme. Choose a different name for your version.");
            int original = Find(originalName), duplicate = Find(name);
            if (duplicate >= 0 && duplicate != original) throw new ArgumentException("A saved theme already has that name. Choose another name, or load that theme to edit it.");
            Theme copy = theme.Clone(); copy.Name = name;
            if (original >= 0) Items[original] = copy; else Items.Add(copy);
            theme.Name = name;
        }

        internal List<object> ToJson()
        {
            List<object> result = new List<object>();
            foreach (Theme t in Items) result.Add(t.ToJson());
            return result;
        }

        internal static ThemeLibrary FromJson(IList list)
        {
            ThemeLibrary library = new ThemeLibrary();
            if (list != null) foreach (object item in list)
            {
                IDictionary<string, object> data = item as IDictionary<string, object>;
                if (data == null) continue;
                Theme theme = Theme.FromJson(data);
                try { library.Store(theme, null); } catch (ArgumentException) { }
            }
            return library;
        }
    }

    internal sealed class AppSettings
    {
        internal string ActiveGame = "";
        internal double HubX, HubY;
        internal bool HubPositionSet;
        internal bool ButtonsHidden;
        internal Theme Theme = Theme.Default();
        internal ThemeLibrary CustomThemes = new ThemeLibrary();
        internal List<string> InstalledBundles = new List<string>();

        internal double HubPosition(bool horizontal, int screenExtent, int hubSize, float dpi)
        {
            if (HubPositionSet) return horizontal ? HubX : HubY;
            // 16 logical pixels of padding, independent of resolution, scaling or theme size.
            return ButtonDef.EdgePosition(screenExtent, hubSize, dpi);
        }

        internal static AppSettings Load()
        {
            AppSettings s = new AppSettings();
            try
            {
                if (!File.Exists(Paths.Settings)) return s;
                IDictionary<string, object> d = Json.Parse(File.ReadAllText(Paths.Settings));
                s.ActiveGame = JRead.Str(d, "activeGame", "");
                IDictionary<string, object> hub = JRead.Obj(d, "hub");
                s.HubPositionSet = JRead.Get(hub, "x") != null && JRead.Get(hub, "y") != null;
                s.HubX = ButtonDef.Clamp(JRead.Num(hub, "x", s.HubX), -2, 3);
                s.HubY = ButtonDef.Clamp(JRead.Num(hub, "y", s.HubY), -2, 3);
                s.ButtonsHidden = JRead.Bool(d, "buttonsHidden", false);
                s.Theme = Theme.FromJson(JRead.Obj(d, "theme"));
                s.CustomThemes = ThemeLibrary.FromJson(JRead.List(d, "customThemes"));
                IList bundles = JRead.List(d, "installedBundles");
                if (bundles != null) foreach (object b in bundles) if (b is string) s.InstalledBundles.Add((string)b);
            }
            catch { }
            return s;
        }

        internal bool Save()
        {
            try
            {
                JObj o = new JObj();
                o.Add("activeGame", ActiveGame ?? "");
                JObj hub = new JObj();
                if (HubPositionSet) { hub.Add("x", Math.Round(HubX, 4)); hub.Add("y", Math.Round(HubY, 4)); }
                o.Add("hub", hub);
                o.Add("buttonsHidden", ButtonsHidden);
                o.Add("theme", Theme.ToJson());
                o.Add("customThemes", CustomThemes.ToJson());
                o.Add("installedBundles", new List<object>(InstalledBundles.ToArray()));
                Paths.WriteAtomic(Paths.Settings, Json.Write(o));
                return true;
            }
            catch { return false; }
        }
    }
}
