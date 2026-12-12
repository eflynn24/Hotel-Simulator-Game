"""Bake a muted olive dye and fabric relief into the existing CC0 outfit atlas.

python finish_workwear_surface.py original-albedo original-normal output-albedo output-normal
"""
from math import pi, sin
from pathlib import Path
import sys

from PIL import Image, ImageFilter


albedo, normal, out_albedo, out_normal = map(Path, sys.argv[1:])
color = Image.open(albedo).convert('RGBA')
relief = Image.open(normal).convert('RGB')
if color.size != relief.size:
    raise ValueError('Outfit maps must use the same UV atlas')
width, height = color.size
soft = color.convert('L').filter(ImageFilter.GaussianBlur(2.7))
gray = color.convert('L')
colors, normals = color.load(), relief.load()
for y in range(height):
    for x in range(width):
        r, g, b, a = colors[x, y]
        # MakeHuman's grey-green jacket islands share the atlas with brown
        # trousers and the striped shirt. Preserve those original fabrics.
        if min(r, g, b) < 24 or g < r - 2 or g < b + 4 or g > 125:
            continue
        seam = max(-5, min(5, (gray.getpixel((x, y)) - soft.getpixel((x, y))) * .42))
        warp = sin(x * pi * .54 + y * .14)
        weft = sin(y * pi * .43 + x * .055)
        faded = 1.4 * sin(x * .013 + 1.6 * sin(y * .014)) + .7 * warp * weft
        colors[x, y] = (max(0, min(255, round(r + 12 + seam + faded))),
                        max(0, min(255, round(g + 10 + seam + faded))),
                        max(0, min(255, round(b + 4 + seam + faded))), a)
        nx, ny, nz = normals[x, y]
        normals[x, y] = (max(0, min(255, round(nx + 2.6 * warp))),
                         max(0, min(255, round(ny + 2.4 * weft))), nz)
color.save(out_albedo, optimize=True)
relief.save(out_normal, optimize=True)
