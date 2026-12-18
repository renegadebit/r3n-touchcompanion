# Layout file reference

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

