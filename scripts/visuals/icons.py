#!/usr/bin/env python3
"""Génère le logo et les icônes. Nécessite rsvg-convert. Usage : python3 scripts/visuals/icons.py"""
import pathlib
import struct
import subprocess

ROOT = pathlib.Path(__file__).resolve().parents[2]
ASSETS = ROOT / "src/Heater.App/Assets"
VISUALS = ROOT / "docs/visuels"
TONES = {"heating": "#FF8C42", "ventilation": "#4CC2FF", "idle": "#C9C9C9", "off": "#9A9A9A"}
SIZES = (16, 20, 24, 32, 48, 64, 256)


def waves(color, width):
    path = "M{x} 52c-30 28 30 48 0 76s30 48 0 76"
    lines = "".join(f'<path d="{path.format(x=x)}"/>' for x in (72, 128, 184))
    return f'<g fill="none" stroke="{color}" stroke-width="{width}" stroke-linecap="round">{lines}</g>'


def svg(body):
    return f'<svg xmlns="http://www.w3.org/2000/svg" width="256" height="256" viewBox="0 0 256 256">{body}</svg>\n'


def tray(color):
    # Sans fond, agrandi et épaissi pour rester lisible à 16 px.
    return svg(f'<g transform="translate(128 128) scale(1.22) translate(-128 -128)">{waves(color, 24)}</g>')


def tile():
    return svg('<rect x="8" y="8" width="240" height="240" rx="56" fill="#2C2C2C"/>' + waves("#FF8C42", 22))


def png(source, size):
    return subprocess.run(["rsvg-convert", "-w", str(size), "-h", str(size)],
                          input=source.encode(), capture_output=True, check=True).stdout


def ico(source, target):
    images = [png(source, s) for s in SIZES]
    offset = 6 + 16 * len(images)
    header = struct.pack("<HHH", 0, 1, len(images))
    for size, data in zip(SIZES, images):
        header += struct.pack("<BBBBHHII", size % 256, size % 256, 0, 0, 1, 32, len(data), offset)
        offset += len(data)
    target.write_bytes(header + b"".join(images))


VISUALS.mkdir(parents=True, exist_ok=True)
(VISUALS / "logo.svg").write_text(tile())
(VISUALS / "logo.png").write_bytes(png(tile(), 512))
ico(tile(), ASSETS / "app.ico")
for name, color in TONES.items():
    ico(tray(color), ASSETS / f"{name}.ico")
print("Icônes générées.")
