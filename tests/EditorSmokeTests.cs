// Exercises real WinForms editor controls without showing windows or writing user settings.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Runtime.Serialization;
using System.Windows.Forms;

namespace TouchCompanion
{
    internal static class EditorSmokeTests
    {
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;
        private static T Get<T>(object target, string name)
        {
            return (T)target.GetType().GetField(name, Fields).GetValue(target);
        }
        private static void Set(object target, string name, object value)
        {
            target.GetType().GetField(name, Fields).SetValue(target, value);
        }
        private static void Call(object target, string name)
        {
            target.GetType().GetMethod(name, Fields).Invoke(target, null);
        }
        private static void Check(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }

        [STAThread]
        private static int Main()
        {
            try
            {
                AppSettings settings = new AppSettings();
                Theme saved = Theme.Classic(); saved.Name = "Test theme";
                settings.CustomThemes.Store(saved, null);
                Overlay overlay = (Overlay)FormatterServices.GetUninitializedObject(typeof(Overlay));
                Set(overlay, "Settings", settings);
                Set(overlay, "buttons", new List<GameButton>());
                using (Bitmap artwork = Overlay.LoadHubImage())
                using (Hub hub = new Hub(overlay))
                {
                    Check(artwork.Width > 256 && artwork.Height > 256, "High-resolution hub artwork did not decode");
                    Set(overlay, "AppIconImage", artwork);
                    Set(overlay, "hub", hub);
                    using (Bitmap rendered = new Bitmap(96, 96))
                    using (Graphics graphics = Graphics.FromImage(rendered))
                        typeof(Hub).GetMethod("Draw", Fields).Invoke(hub, new object[] { graphics, 96 });
                    using (ThemeEditor editor = new ThemeEditor(overlay, settings.Theme.Clone()))
                    {
                        ComboBox picker = Get<ComboBox>(editor, "presetBox");
                        Check(picker.Items.Count == 4 && picker.SelectedIndex == 0, "Theme picker did not include built-ins and saved theme");
                        Check(!Get<Button>(editor, "deleteTheme").Enabled, "Built-in theme can be deleted");
                        picker.SelectedIndex = 3; Call(editor, "ApplyPreset");
                        Check(editor.Work.Name == "Test theme" && Get<Button>(editor, "deleteTheme").Enabled, "Saved theme could not be loaded");
                        Get<TextBox>(editor, "nameBox").Text = "Renamed theme";
                        Get<NumericUpDown>(editor, "ringBox").Value = 5;
                        Check(editor.Work.Name == "Renamed theme" && editor.Work.RingWidth == 5, "Editor fields did not update the draft");
                        Check(settings.CustomThemes.Items[0].Name == "Test theme" && settings.Theme.RingWidth == 2, "Unsaved edit changed settings");
                        Call(editor, "NewTheme");
                        Check(picker.SelectedIndex == -1 && editor.Work.Name == "Renamed theme copy", "New copy did not start an independent theme");
                        editor.Library.Items.Clear();
                    }
                    Check(settings.CustomThemes.Items.Count == 1, "Discarding editor changed the saved library");
                    using (ThemeEditor editor = new ThemeEditor(overlay, Theme.Default()))
                    {
                        Get<NumericUpDown>(editor, "hubSizeBox").Value = 80;
                        Check(!Theme.IsPresetName(editor.Work.Name) && editor.Work.HubSize == 80, "Editing a built-in did not create a custom name");
                        Check(Theme.Default().HubSize == 64, "Built-in theme was mutated");
                    }
                }
                Console.WriteLine("Theme editor control smoke checks passed; user settings untouched.");
                return 0;
            }
            catch (Exception e) { Console.Error.WriteLine(e); return 1; }
        }
    }
}
