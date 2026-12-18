# R3N TouchCompanion

<img src="assets/touchcompanion.png" alt="R3N TouchCompanion icon" width="128">

**A lightweight, customisable touchscreen control overlay for Windows games and desktop apps, with ready-made controls for Disco Elysium: The Final Cut.**

Put finger-friendly shortcut buttons over games and apps that expect a keyboard
and mouse. Move them wherever suits you, create your own layouts, and customise
their icons, colours and themes.

It runs on your Windows touchscreen device alongside an app, game or streaming client,
without taking keyboard focus away from it. **Tested and working on a Windows tablet.**

![R3N TouchCompanion in action over Disco Elysium, showing the app-icon hub and illustrated touch controls](docs/images/touchcompanion-in-action.png)

*TouchCompanion in action with the included Disco Elysium layout.*

## Art, drawing and other desktop apps

Add touch buttons for shortcuts such as undo, save, tool switching and zoom in
apps that are awkward to use with touch alone. Choose **New game** to create a
layout for an app and add its shortcuts. Drawing apps haven't been tested yet.

## Disco Elysium layout included

The included Disco Elysium: The Final Cut layout provides:

- **Highlight** holds Tab, so interactive objects stay highlighted until you tap again.
- **Pause** opens the game menu (Escape).
- **Zoom + / Zoom −** zoom the view in and out.

You can add your own buttons for other keys, such as the journal (J) or inventory (I), and drag every button to wherever your thumbs rest.

## Local use or Steam Remote Play

Run TouchCompanion on the touchscreen device you're using, alongside your app,
game or stream. Disco Elysium has been tested on a Windows tablet and through
Steam Remote Play. Other apps and streaming clients haven't been tested yet.

## Get it

1. Download **`TouchCompanion-Setup-<version>.exe`** from the [latest release](https://github.com/renegadebit/r3n-touchcompanion/releases/latest) and run it. It installs for your Windows account only, so it doesn't need admin rights. It adds a Start menu shortcut and, if you want, a desktop shortcut.
2. Open your app, game or stream. For games, use **borderless or windowed** mode; exclusive fullscreen can hide overlays.
3. Open **R3N TouchCompanion** and **tap the target app, game or stream once** so it has keyboard focus, then use the buttons.

The download isn't code-signed, so Windows SmartScreen may warn you the first time. Choose **More info → Run anyway** if you trust it, or build it yourself from the source below. To remove it, go to **Settings → Apps → Installed apps**. Your layouts in `%LOCALAPPDATA%\TouchCompanion` are kept.

**Without the installer:** the same release has `TouchCompanion-<version>.zip`. Extract it anywhere and run `TouchCompanion.exe`, keeping the `games` folder next to it.

**Build it yourself:** download this repository (**Code → Download ZIP**), extract it, and double-click `Build.bat`. It needs nothing beyond Windows 10 or 11.

## Features

- Movable touch buttons with tap, hold, toggle and mouse-wheel actions.
- Custom layouts, shortcuts and icons for games and apps.
- Named themes with adjustable colours, font, size and opacity.
- Built-in editors and a ready-made Disco Elysium layout.

> R3N TouchCompanion is an independent project. It isn't affiliated with or endorsed by any game developer or publisher. Game names are used only to identify the layouts.

## Using it

The **app icon** in the top-left corner opens the hub menu. Drag it to move it.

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

Open **Theme...**, load a theme or choose **New copy**, then adjust its appearance
and give it a name. **Save and use** keeps it for later; **Cancel** discards your
changes. You can also rename or delete saved themes.

### Button actions

| Action | Behaviour |
| --- | --- |
| Tap | Presses the key once when you lift your finger. |
| Hold | Holds the key down while your finger stays on the circle. |
| Toggle | The first tap holds the key down (the circle lights up); the next tap releases it. |
| Wheel up / down | Sends a mouse-wheel step for zooming or scrolling. |

Choose a key or shortcut such as `Tab`, `Escape` or `Ctrl+S` in the editor, or use **Press key...** to capture it from your keyboard.

## Sharing layouts

Layouts are saved in `%LOCALAPPDATA%\TouchCompanion\games\`. To share one, zip
its folder. To install one, copy its folder there and choose **Reload game files**.

You can create and edit layouts inside the app. For hand-editing JSON, see the
[layout file reference](https://github.com/renegadebit/r3n-touchcompanion/blob/main/docs/layout-format.md).

## Settings

Settings and custom themes are saved in `%LOCALAPPDATA%\TouchCompanion\settings.json`.

## Troubleshooting

- **Buttons do nothing:** tap the target app first, and run both apps without administrator rights.
- **Streaming:** run TouchCompanion on the device receiving the stream.
- **Overlay hidden:** use borderless or windowed mode for games.
- **A key seems stuck:** turn controls off to release held keys. If the app was force-closed, press that key on a keyboard.

For gaming, TouchCompanion is intended for single-player use. Anti-cheat
compatibility hasn't been tested.

## Building from source

On Windows 10 or 11, run **Build.bat** to build the app; no Visual Studio is
required. **Package.bat** creates the installer and portable ZIP in `dist`.
Run **tests\Run.bat** to run the checks.

## License

Copyright (C) 2026 R3N.

Licensed under [GPL-3.0-or-later](LICENSE).
