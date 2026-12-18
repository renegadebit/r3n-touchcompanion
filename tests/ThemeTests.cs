// Run with tests\Run.bat. Tests use dist\theme-tests, never the user's settings.
using System;
using System.Collections;
using System.Drawing;
using System.IO;

namespace TouchCompanion
{
    internal static class ThemeTests
    {
        private static int checks;
        private static void Check(bool ok, string message)
        {
            if (!ok) throw new Exception(message);
            checks++;
        }

        private static void Rejected(ThemeLibrary library, Theme theme, string original)
        {
            bool rejected = false;
            try { library.Store(theme, original); } catch (ArgumentException) { rejected = true; }
            Check(rejected, "Invalid theme was accepted: " + theme.Name);
        }

        private static int Main()
        {
            try
            {
                ThemeLibrary library = new ThemeLibrary();
                Theme custom = Theme.Classic();
                custom.Name = "  Night shift  "; custom.Fill = Color.FromArgb(100, 20, 30, 40);
                custom.Opacity = 0.65; custom.HubLabel = "GO";
                library.Store(custom, null);
                Check(custom.Name == "Night shift" && library.Items.Count == 1, "Create/trim failed");
                custom.Fill = Color.Red;
                Check(library.Items[0].Fill.A == 100, "Stored theme aliases its draft");
                ThemeLibrary draft = library.Clone();
                draft.Items[0].Name = "Discarded edit";
                draft.Items.Clear();
                Check(library.Items.Count == 1 && library.Items[0].Name == "Night shift", "Cancelled edits changed the original library");

                Theme rename = library.Items[0].Clone(); rename.Name = "After dark"; rename.RingWidth = 7;
                library.Store(rename, "NIGHT SHIFT");
                Check(library.Items.Count == 1 && library.Find("night shift") == -1 && library.Find("AFTER DARK") == 0, "Rename duplicated the theme");
                Check(library.Items[0].RingWidth == 7, "Edit was not stored");
                Theme second = Theme.R3N(); second.Name = "Second";
                library.Store(second, null);
                rename.Name = "SECOND";
                Rejected(library, rename, "After dark");
                Check(library.Items.Count == 2 && library.Items[0].Name == "After dark", "Failed rename changed the library");
                foreach (string name in new string[] { "", "  ", "Classic", "r3n stealth", new string('x', 81) })
                {
                    Theme invalid = Theme.Default(); invalid.Name = name;
                    Rejected(library, invalid, null);
                }
                Check(library.UniqueName("Second") == "Second 2", "Copy name is not unique");
                Check(library.UniqueName(new string('x', 90)).Length <= 80, "Copy name is too long");
                Check(Theme.Default().IsUnchangedPreset(), "Untouched preset was not recognized");
                Theme editedPreset = Theme.Default(); editedPreset.HubSize += 4;
                Check(!editedPreset.IsUnchangedPreset(), "Edited preset was recognized as unchanged");

                JObj document = new JObj();
                document.Add("theme", library.Items[0].ToJson());
                document.Add("customThemes", library.ToJson());
                string path = Path.GetFullPath(Path.Combine("dist", "theme-tests", "settings.json"));
                Paths.WriteAtomic(path, Json.Write(document));
                Paths.WriteAtomic(path, Json.Write(document)); // replacement path too
                var parsed = Json.Parse(File.ReadAllText(path));
                ThemeLibrary loaded = ThemeLibrary.FromJson(JRead.List(parsed, "customThemes"));
                Check(loaded.Items.Count == 2 && loaded.Items[0].Name == "After dark", "Library did not survive disk round trip");
                Check(loaded.Items[0].Fill.A == 100 && loaded.Items[0].RingWidth == 7 && loaded.Items[0].Opacity == 0.65 && loaded.Items[0].HubLabel == "GO", "Theme properties changed on disk");
                Theme active = Theme.FromJson(JRead.Obj(parsed, "theme"));
                Check(Json.Write(active.ToJson()) == Json.Write(loaded.Items[0].ToJson()), "Active theme changed on reload");
                var legacy = Json.Parse("{\"theme\": {\"name\":\"Old custom\",\"hubSize\":88},\"logInput\":true}");
                Check(ThemeLibrary.FromJson(JRead.List(legacy, "customThemes")).Items.Count == 0, "Old settings require a custom library");
                Check(Theme.FromJson(JRead.Obj(legacy, "theme")).HubSize == 88, "Old active theme was lost");
                ArrayList malformed = new ArrayList(); malformed.Add(null); malformed.Add("bad");
                malformed.Add(Json.Parse("{\"name\":\"Classic\"}"));
                malformed.Add(Json.Parse("{\"name\":\"Valid\",\"hubSize\":9999}"));
                malformed.Add(Json.Parse("{\"name\":\"valid\"}"));
                ThemeLibrary repaired = ThemeLibrary.FromJson(malformed);
                Check(repaired.Items.Count == 1 && repaired.Items[0].HubSize == 160, "Malformed library handling failed");
                loaded.Items.RemoveAt(0);
                document = new JObj(); document.Add("customThemes", loaded.ToJson());
                Paths.WriteAtomic(path, Json.Write(document));
                parsed = Json.Parse(File.ReadAllText(path));
                Check(ThemeLibrary.FromJson(JRead.List(parsed, "customThemes")).Find("After dark") == -1, "Deletion did not persist");
                AppSettings defaults = new AppSettings();
                Check(Math.Abs(defaults.HubPosition(true, 1920, 64, 1f) * 1920 - 32 - 16) < 0.001, "Default left padding is wrong");
                Check(Math.Abs(defaults.HubPosition(false, 1080, 80, 1.5f) * 1080 - 60 - 24) < 0.001, "Default top padding does not scale with DPI/theme size");
                defaults.HubPositionSet = true; defaults.HubX = 0.25; defaults.HubY = 0.4;
                Check(defaults.HubPosition(true, 1920, 64, 1f) == 0.25 && defaults.HubPosition(false, 1080, 64, 1f) == 0.4, "Saved hub position was overridden");
                ButtonDef pause = GameDef.DiscoElysium().Buttons.Find(delegate(ButtonDef b) { return b.Label == "Pause"; });
                foreach (float dpi in new float[] { 1f, 1.5f, 2f })
                {
                    double rightGap = 1920 - pause.Position(true, 1920, dpi) * 1920 - pause.Size * dpi / 2;
                    double topGap = pause.Position(false, 1080, dpi) * 1080 - pause.Size * dpi / 2;
                    Check(Math.Abs(rightGap - 16 * dpi) < 0.001 && Math.Abs(topGap - 16 * dpi) < 0.001, "Pause padding does not match the hub at this DPI");
                }
                ButtonDef restoredPause = ButtonDef.FromJson(Json.Parse(Json.Write(pause.ToJson())));
                Check(restoredPause.TopRightAnchor, "Pause anchor did not survive saving");
                restoredPause.MoveTo(0.8, 0.2);
                ButtonDef movedPause = ButtonDef.FromJson(Json.Parse(Json.Write(restoredPause.ToJson())));
                Check(!movedPause.TopRightAnchor && movedPause.Position(true, 1920, 2f) == 0.8 && movedPause.Position(false, 1080, 2f) == 0.2, "Dragged Pause position was overridden");
                ButtonDef legacyPause = ButtonDef.FromJson(Json.Parse("{\"x\":0.969,\"y\":0.039}"));
                Check(!legacyPause.TopRightAnchor && legacyPause.Position(true, 1920, 1f) == 0.969, "Legacy button position was overridden");
                File.Delete(path);
                Console.WriteLine("Passed " + checks + " theme checks.");
                return 0;
            }
            catch (Exception e) { Console.Error.WriteLine(e); return 1; }
        }
    }
}
