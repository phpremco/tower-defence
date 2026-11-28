# Round 88r: one sheet for a group of creatures, a row each, from chosen frames of their strike stills
# (r88r_strike_stills.sh), cropped round the middle of the frame (DX, DY in the environment move the crop).
#   python -I Tools/PlayTest/r88r_group.py Logs/r88r/group_bats.png "0 2 3 4 6" 560 400 Logs/r88r/ember Logs/r88r/frost ...
import os
import sys

from PIL import Image

out, frames, w, h = sys.argv[1], [int(f) for f in sys.argv[2].split()], int(sys.argv[3]), int(sys.argv[4])
names = sys.argv[5:]
sheet = Image.new("RGB", (len(frames) * w, len(names) * h))
for row, name in enumerate(names):
    for column, frame in enumerate(frames):
        image = Image.open(f"{name}_{frame}.png").convert("RGB")
        cx, cy = image.width // 2 + int(os.environ.get("DX", "0")), image.height // 2 + int(os.environ.get("DY", "0"))
        sheet.paste(image.crop((cx - w // 2, cy - h // 2, cx + w // 2, cy + h // 2)), (column * w, row * h))
sheet.save(out)
print(out, sheet.size)
