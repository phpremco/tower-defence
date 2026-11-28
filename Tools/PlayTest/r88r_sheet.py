# Round 88r: tiles the stills of one strike (r88r_strike_stills.sh: <name>_0.png ...) into one sheet, each cropped
# round the middle of the frame (the probe puts the camera on the creature), so the sheet can be read zoomed in.
#   python -I Tools/PlayTest/r88r_sheet.py Logs/r88r crag [crop width] [crop height] [columns] [dx] [dy]
import glob
import os
import sys

from PIL import Image

folder, name = sys.argv[1], sys.argv[2]
crop_w = int(sys.argv[3]) if len(sys.argv) > 3 else 900
crop_h = int(sys.argv[4]) if len(sys.argv) > 4 else 600
columns = int(sys.argv[5]) if len(sys.argv) > 5 else 4
dx = int(sys.argv[6]) if len(sys.argv) > 6 else 0
dy = int(sys.argv[7]) if len(sys.argv) > 7 else 0
files = sorted(glob.glob(os.path.join(folder, name + "_[0-9]*.png")), key=lambda f: int(f.rsplit("_", 1)[1][:-4]))
tiles = []
for path in files:
    image = Image.open(path).convert("RGB")
    cx, cy = image.width // 2 + dx, image.height // 2 + dy
    tiles.append(image.crop((cx - crop_w // 2, cy - crop_h // 2, cx + crop_w // 2, cy + crop_h // 2)))
rows = (len(tiles) + columns - 1) // columns
sheet = Image.new("RGB", (columns * crop_w, rows * crop_h))
for i, tile in enumerate(tiles):
    sheet.paste(tile, ((i % columns) * crop_w, (i // columns) * crop_h))
out = os.path.join(folder, name + "_sheet.png")
sheet.save(out)
print(out, sheet.size, len(tiles))
