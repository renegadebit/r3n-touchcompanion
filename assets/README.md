# Icon artwork

`touchcompanion.png` is the full-resolution project icon. `touchcompanion.ico`
contains 16, 24, 32, 48, 64, 128 and 256 pixel versions and is embedded in both
the application and installer. The tray and editor windows use the executable's
embedded icon.

The flat red-and-black emblem shows a fingertip touching a circle,
reflecting the app's touchscreen overlay.

To regenerate the ICO from the PNG, install Pillow and run
`python assets/build-icon.py`. Normal app builds use the checked-in ICO and
do not need Python.

The four transparent PNGs in `games/disco-elysium-the-final-cut/icons/` are
original painterly detective-themed artwork. Their layout uses `tint: false`
to preserve the ivory, ochre, teal and rust colours.

Artwork was generated with the built-in image generation tool. The exact
prompts are recorded in `imagegen-prompts.json`. The artwork is distributed
under the project's GPL-3.0-or-later license.

Existing layouts are personal copies and are not overwritten by updates. To
use this artwork in an existing layout, copy the four bundled PNGs into that
layout's `icons` folder, then untick image tinting for those buttons in the
layout editor and reload the game files. Button positions and keys can stay as
they are.
