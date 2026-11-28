# Round 88r: enlarges one part of a few stills side by side, to judge an effect up close.
#   python -I Tools/PlayTest/r88r_zoom.py out.png <centre x> <centre y> <width> <height> <factor> still1.png still2.png ...
import sys

from PIL import Image

out, cx, cy, w, h, factor = sys.argv[1], int(sys.argv[2]), int(sys.argv[3]), int(sys.argv[4]), int(sys.argv[5]), float(sys.argv[6])
tiles = []
for path in sys.argv[7:]:
    image = Image.open(path).convert("RGB").crop((cx - w // 2, cy - h // 2, cx + w // 2, cy + h // 2))
    tiles.append(image.resize((int(w * factor), int(h * factor)), Image.LANCZOS))
sheet = Image.new("RGB", (sum(t.width for t in tiles), tiles[0].height))
x = 0
for tile in tiles:
    sheet.paste(tile, (x, 0))
    x += tile.width
sheet.save(out)
print(out, sheet.size)
