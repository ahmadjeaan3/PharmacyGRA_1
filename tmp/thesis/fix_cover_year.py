from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont


ROOT = Path(r"C:\Users\Re\source\repos\PharmacyGRA_1\tmp\thesis")
SOURCE = ROOT / "cover-300.png"
OUTPUT = ROOT / "cover-corrected-300.png"

image = Image.open(SOURCE).convert("RGB")

# The original Word cover wrote the academic year in reverse order.  Remove
# only the dark teal glyph pixels and interpolate the untouched background on
# each scanline; this retains the diagonal pale-blue cover artwork.
pixels = np.array(image)
x0, y0, x1, y1 = 995, 2718, 1560, 2840
region = pixels[y0:y1, x0:x1].copy()
mask_array = (
    (region[:, :, 0] < 205)
    & (region[:, :, 1] < 215)
    & (region[:, :, 2] < 215)
    & ((region[:, :, 1].astype(int) - region[:, :, 0].astype(int)) > 7)
)
mask = Image.fromarray((mask_array * 255).astype("uint8")).filter(ImageFilter.MaxFilter(7))
mask_array = np.array(mask) > 0

for row_index, row_mask in enumerate(mask_array):
    indices = np.flatnonzero(row_mask)
    if len(indices) == 0:
        continue
    splits = np.split(indices, np.where(np.diff(indices) > 1)[0] + 1)
    for segment in splits:
        start, end = int(segment[0]), int(segment[-1])
        left = max(0, start - 2)
        right = min(region.shape[1] - 1, end + 2)
        left_color = region[row_index, left].astype(float)
        right_color = region[row_index, right].astype(float)
        span = max(1, end - start)
        for offset, column in enumerate(range(start, end + 1)):
            ratio = offset / span
            region[row_index, column] = np.rint(
                left_color * (1 - ratio) + right_color * ratio
            ).astype("uint8")

pixels[y0:y1, x0:x1] = region
image = Image.fromarray(pixels)
draw = ImageDraw.Draw(image)

font = ImageFont.truetype(r"C:\Windows\Fonts\times.ttf", 102)
text = "2025–2026"
color = (39, 100, 103)
box = draw.textbbox((0, 0), text, font=font)
width = box[2] - box[0]
height = box[3] - box[1]
x = (image.width - width) // 2
y = 2740 - box[1]
draw.text((x, y), text, font=font, fill=color)

image.save(OUTPUT, dpi=(300, 300))
print(OUTPUT)
