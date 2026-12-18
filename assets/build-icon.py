"""Export the generated master to a Windows ICO. Requires Pillow."""

from pathlib import Path

from PIL import Image


assets = Path(__file__).resolve().parent
with Image.open(assets / "touchcompanion.png") as image:
    image.convert("RGBA").save(
        assets / "touchcompanion.ico",
        format="ICO",
        sizes=[(size, size) for size in (16, 24, 32, 48, 64, 128, 256)],
    )
