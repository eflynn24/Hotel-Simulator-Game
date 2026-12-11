"""Grade the CC0 casualsuit05 atlas for the motel wardrobe.

python grade_field_wardrobe.py Outfit-Albedo.png
"""

from pathlib import Path
import sys

from PIL import Image

path = Path(sys.argv[1])
texture = Image.open(path).convert("RGBA")
graded = []
for red, green, blue, alpha in texture.getdata():
    luma = .23 * red + .63 * green + .14 * blue
    denim = max(0, min(1, (blue - red - 9) / 20))
    stripe = max(0, min(1, (red - green - 11) / 25)) * (1 - denim)
    color = (
        (red * (1 - denim - stripe) + luma * (1.06 * denim + .87 * stripe)),
        (green * (1 - denim - stripe) + luma * (.89 * denim + .85 * stripe)),
        (blue * (1 - denim - stripe) + luma * (.73 * denim + .81 * stripe)),
    )
    graded.append(tuple(max(0, min(255, round(value))) for value in color) + (alpha,))
texture.putdata(graded)
texture.save(path)
