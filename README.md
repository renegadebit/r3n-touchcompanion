# R3N TouchCompanion

<img src="assets/touchcompanion.png" alt="R3N TouchCompanion icon" width="128">

**A lightweight, customisable touchscreen control overlay for Windows games and desktop apps, with ready-made controls for Disco Elysium: The Final Cut.**

R3N TouchCompanion puts round, finger-friendly buttons over games and apps that
expect a keyboard and mouse or have awkward touchscreen controls. Add key presses, hold or toggle actions and mouse-wheel
controls, then drag the buttons wherever your thumbs rest. Create your own
layouts for games, art and drawing apps, and other desktop software, with named
themes and your choice of icons, colours and opacity.

It runs on your Windows touchscreen device alongside an app, game or streaming client,
without taking keyboard focus away from it. **Tested and working on a Windows tablet.**

![R3N TouchCompanion in action over Disco Elysium, showing the app-icon hub and illustrated touch controls](docs/images/touchcompanion-in-action.png)

*TouchCompanion in action with the included Disco Elysium layout.*

## Art, drawing and other desktop apps

TouchCompanion can also put shortcut buttons beside your canvas or workspace in
apps that are difficult to use with touch alone. Build a layout around the
shortcuts your app supports, for example:

- **Undo, redo and save** without reaching for a keyboard.
- **Tool switching and brush-size shortcuts** beside your drawing hand.
- **Modifier keys** such as Shift, Ctrl, Alt or Space, held while using another control or toggled until you tap again.
- **Mouse-wheel controls** for apps that use the wheel to zoom or scroll.

Choose **New game** in the hub menu to create a layout for an app, give it the
app's name, and add its shortcuts. The same editor and themes work for both games
and apps; the menu currently calls these layouts "games".

These buttons send existing keyboard shortcuts and mouse-wheel input. The
drawing app still handles drawing, pen input and gestures. Art and drawing app
layouts haven't been tested yet; behaviour depends on the target app's shortcuts
and how it handles input.

## Disco Elysium layout included

The project started because I wanted to play Disco Elysium: The Final Cut on a
Windows tablet. Its included layout covers the keyboard and mouse-wheel actions
that are awkward to reach with touch alone:

- **Highlight** holds Tab, so interactive objects stay highlighted until you tap again.
- **Pause** opens the game menu (Escape).
- **Zoom + / Zoom −** zoom the view in and out, one mouse-wheel notch per tap.

You can add your own buttons for other keys, such as the journal (J) or inventory (I), and drag every button to wherever your thumbs rest.

## Local apps, games or Steam Remote Play

TouchCompanion always runs on the Windows touchscreen device you're touching. It sends key presses and mouse-wheel input to whichever window is in front: a desktop app, a local game, or the window showing a stream.

- **Local apps and games.** Run TouchCompanion alongside the app or game on your Windows tablet.
- **Steam Remote Play (tested).** Disco Elysium: The Final Cut has also been tested streamed from a PC to a Windows tablet. TouchCompanion runs on the tablet receiving the stream, and its buttons work in the game.

Other apps, games and streaming clients haven't been tested. TouchCompanion isn't tied to Disco Elysium, so you can create layouts for other Windows software. Some apps, games or clients may handle synthetic input differently.

## Get it

1. Download **`TouchCompanion-Setup-<version>.exe`** from the [latest release](https://github.com/renegadebit/r3n-touchcompanion/releases/latest) and run it. It installs for your Windows account only, so it doesn't need admin rights. It adds a Start menu shortcut and, if you want, a desktop shortcut.
2. Open your app, game or stream. For games, use **borderless or windowed** mode; exclusive fullscreen can hide overlays.
3. Open **R3N TouchCompanion** and **tap the target app, game or stream once** so it has keyboard focus, then use the buttons.

The download isn't code-signed, so Windows SmartScreen may warn you the first time. Choose **More info → Run anyway** if you trust it, or build it yourself from the source below. To remove it, go to **Settings → Apps → Installed apps**. Your layouts in `%LOCALAPPDATA%\TouchCompanion` are kept.

**Without the installer:** the same release has `TouchCompanion-<version>.zip`. Extract it anywhere and run `TouchCompanion.exe`, keeping the `games` folder next to it.

**Build it yourself:** download this repository (**Code → Download ZIP**), extract it, and double-click `Build.bat`. It needs nothing beyond Windows 10 or 11.

## Features

- **Buttons as circles.** Each button is its own see-through circle that you drag into place. You can hold one while tapping another.
- **Never steals focus.** The app, game or stream keeps keyboard focus while you tap.
- **Layouts for games and apps.** Each layout is a folder with a JSON file and its images, easy to share or edit by hand.
- **Editors built in.** Set up layouts, buttons, keys, icons and the theme inside the app.
- **Custom themes.** Choose R3N Stealth (default), R3N or Classic, or create, name and edit your own themes with colours, font, size and opacity.
- **Disco Elysium layout included.** Highlight, Pause and zoom buttons with icons, placed clear of the game's own HUD.

The app and installer share a flat red-and-black fingertip-and-touch-circle icon. The Disco Elysium
controls use original painterly artwork: a watchful eye, chipped pause bars and
antique magnifiers in ivory, ochre, teal and rust. See [the artwork notes](assets/README.md)
for generation prompts and how to apply the new icons to an existing saved layout.

> R3N TouchCompanion is an independent project. It isn't affiliated with or endorsed by any game developer or publisher. Game names are used only to identify the layouts.

## Using it

The **app icon** in the top-left corner is the hub. On first run, it starts with a
16-pixel gap from the top and left edges (scaled with Windows display scaling).
Drag it to move it, or tap it to open the menu. Your saved position is kept.

The included Disco Elysium layout places Pause 16 logical pixels from the top
and right edges, matching the hub's default padding. Dragging Pause saves your
own position instead. Existing saved layouts keep their positions.

| Menu item | What it does |
| --- | --- |
| Controls on | Turns all buttons on or off. Turning them off releases any held keys. |
| Edit layout | Drag circles to place them; positions save as you go. Tap a circle to edit it. |
| Hide buttons | Hides everything except the hub. |
| Switch game / Edit this game / New game | Manage layouts for games or desktop apps. |
| Reload game files | Picks up changes made to the JSON files by hand. |
| Open game folder | Opens the current game's folder. |
| Theme... | Opens the theme editor. |

A tray icon opens the same menu, in case the hub ends up out of reach.

### Your own themes

Open **Theme...** from the hub or tray menu. The theme picker contains the built-in
themes and your saved themes. Select one and choose **Load theme** to use it as
your starting point, or choose **New copy** to duplicate the current appearance.
Set a **Theme name**, adjust the colours, font, hub size, ring width and opacity,
then choose **Save and use**. Your theme stays in the picker after restarting.

To edit or rename a saved theme, load it, make your changes and save. Editing a
built-in theme gives your version a new name, keeping the original available.
Choose **Delete saved theme** to remove a personal theme, then **Save and use**
to confirm. **Cancel** discards edits and deletions and restores the active theme.
Per-button colours in the game editor still override the theme.

### Button actions

| Action | Behaviour |
| --- | --- |
| Tap | Presses the key once when you lift your finger. |
| Hold | Holds the key down while your finger stays on the circle. |
| Toggle | The first tap holds the key down (the circle lights up); the next tap releases it. |
| Wheel up / down | Sends one mouse-wheel notch at the centre of the target app or game window. |

Keys use names such as `J`, `Tab`, `Escape`, `Space`, `F5`, `1` or `Up`, or combinations such as `Ctrl+S` or `Alt+Enter`. In the game editor you can pick a key from the list, type it, or choose **Press key...** and press it on a keyboard.

## Game and app layouts

Layouts for both games and apps are stored per user, in `%LOCALAPPDATA%\TouchCompanion\games\`. Each layout has its own folder:

```
games\
  disco-elysium-the-final-cut\
    game.json
    icons\
      highlight.png
      pause.png
      zoom-in.png
      zoom-out.png
```

On first run, each layout in the `games` folder next to the exe is copied into your library once. To share a layout, zip its folder. To install someone else's layout, put the folder in your library and choose **Reload game files**.

```json
{
  "name": "Disco Elysium - The Final Cut",
  "useScanCodes": true,
  "buttons": [
    { "label": "Highlight", "action": "toggle", "key": "Tab", "x": 0.0365, "y": 0.4375, "size": 76, "icon": "icons/highlight.png", "tint": false },
    { "label": "Pause", "action": "tap", "key": "Escape", "x": 0.969, "y": 0.039, "size": 76, "anchor": "topRight" },
    { "label": "Zoom +", "action": "wheelUp", "x": 0.0365, "y": 0.3125, "size": 76 }
  ]
}
```

| Field | Meaning |
| --- | --- |
| `action` | `tap`, `hold`, `toggle`, `wheelUp` or `wheelDown`. |
| `key` | The key or combination to send (not used by the wheel actions). |
| `x`, `y` | The circle's centre as a fraction of the primary screen, from 0 to 1. Layouts keep their place when the resolution changes. |
| `size` | Diameter in pixels at 100% display scaling, from 36 to 240. |
| `anchor` | Optional `topRight` keeps the button 16 logical pixels from the top and right edges until you drag it. Otherwise `x` and `y` set its position. |
| `icon` | Optional image path relative to the game folder: PNG, JPG, BMP, GIF or ICO. If it's missing, the label is shown instead. |
| `tint` | `true` (default) recolours the image to the text colour; use it for single-colour glyphs. Set it to `false` for full-colour pictures. |
| `showLabel` | Shows the label in small text under the image. |
| `fill`, `text` | Optional colours for this button, as `#RRGGBB` or `#AARRGGBB`. |
| `useScanCodes` | `true` sends hardware scan codes. Set it to `false` if a game or streaming client ignores the keys. |

When you pick an image in the editor, it's copied into the game's `icons` folder, so the layout stays self-contained.

## Settings

The active theme, your named custom themes, the hub position, the active game and the hidden state are saved in `%LOCALAPPDATA%\TouchCompanion\settings.json`. Existing settings continue to work. Delete that file to reset them.

## Troubleshooting

- **Buttons do nothing.** Tap the target app or game first. Keys go to whichever window is in front, and TouchCompanion never takes focus away from it.
- **App or game runs as administrator.** TouchCompanion can't send input to an elevated window when running normally. Run both normally.
- **Keys don't reach the game through a stream.** Run TouchCompanion on the tablet that receives the stream, not on the PC running the game, and tap the stream window so it's in front. Steam Remote Play with Disco Elysium has been tested. If another client ignores the keys, try `"useScanCodes": false`.
- **Overlay hidden.** Switch the game to borderless or windowed mode.
- **A key seems stuck.** Toggled keys are released when you turn controls off, switch window, switch game, lock the PC or close the app. If the app is force-closed, press the key on a keyboard.

TouchCompanion sends standard Windows input (`SendInput`). For gaming, it's intended for single-player games and makes no claim of compatibility with anti-cheat software.

## Building from source

You need Windows with the .NET Framework 4.x, which is built into Windows 10 and 11. No SDK or Visual Studio is required.

- `Build.bat` compiles `src\*.cs` into `TouchCompanion.exe` with the framework's own C# compiler (`csc.exe`).
- `tests\Run.bat` checks theme storage, validation, hub positioning and the theme editor controls without changing your personal settings.
- `Package.bat` builds the app and creates the two release files in `dist\`:
  - `TouchCompanion-<version>.zip`: the exe, the `games` folder, this README and the license.
  - `TouchCompanion-Setup-<version>.exe`: a per-user installer built from `installer\Setup.cs`, with the zip embedded.

  The version comes from `src\AssemblyInfo.cs`. Attach both files to a GitHub release. `Setup.exe /silent` installs without prompts, and `Uninstall.exe /uninstall /silent` removes it.

| File | Contents |
| --- | --- |
| `src\Program.cs` | Entry point (one instance per session) |
| `src\Overlay.cs` | Hub menu, button actions, game loading, tray icon |
| `src\Bubble.cs` | Round layered windows, pointer/touch input, icon drawing, toast messages |
| `src\Input.cs` | Native calls and `SendInput` key/wheel handling |
| `src\Model.cs` | Games, buttons, themes, settings and key-name parsing |
| `src\Editors.cs` | Game editor and theme editor |
| `src\Json.cs` | Small JSON reader/writer |
| `installer\Setup.cs` | Installer and uninstaller (no admin rights, Start menu shortcut, Settings → Apps entry) |

## License

Copyright (C) 2026 R3N.

TouchCompanion is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version. See [LICENSE](LICENSE).
