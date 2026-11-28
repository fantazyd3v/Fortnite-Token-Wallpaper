from collections import deque
from pathlib import Path
import struct
import sys

import numpy as np
from PIL import Image


def extract_dots(image, left, right):
    cropped = image[480:1620, left:right]
    height, width = cropped.shape
    levels = cropped.tobytes()
    bright = bytearray((cropped >= 20).astype(np.uint8).tobytes())

    for start in np.flatnonzero(cropped >= 20):
        start = int(start)
        if not bright[start]:
            continue
        bright[start] = 0
        queue = deque([start])
        area = energy = sum_x = sum_y = peak = 0
        while queue:
            index = queue.popleft()
            y, x = divmod(index, width)
            value = levels[index]
            area += 1
            energy += value
            sum_x += value * x
            sum_y += value * y
            peak = max(peak, value)
            for neighbor in (
                index - 1 if x else -1,
                index + 1 if x + 1 < width else -1,
                index - width if y else -1,
                index + width if y + 1 < height else -1,
            ):
                if neighbor != -1 and bright[neighbor]:
                    bright[neighbor] = 0
                    queue.append(neighbor)
        if 3 <= area <= 220 and peak >= 29:
            brightness = min(1.0, energy / 18200) ** 0.64
            strength = max(1, round(brightness * 255))
            yield round(left + sum_x / energy), round(480 + sum_y / energy), strength


if len(sys.argv) != 3:
    raise SystemExit('Usage: extract_hands.py <3840x2160 reference image> <hands.bin>')

wallpaper = np.asarray(Image.open(sys.argv[1]).convert('L'))
assert wallpaper.shape == (2160, 3840), wallpaper.shape
dots = list(extract_dots(wallpaper, 0, 1600)) + list(extract_dots(wallpaper, 2210, 3840))
assert 2200 < len(dots) < 6700, len(dots)
with Path(sys.argv[2]).open('wb') as output:
    output.write(struct.pack('<III', 3840, 2160, len(dots)))
    for dot in dots:
        output.write(struct.pack('<HHB', *dot))
print(f'{len(dots)} symbols. Left: {sum(x < 1920 for x, _, _ in dots)}. Right: {sum(x > 1920 for x, _, _ in dots)}.')

