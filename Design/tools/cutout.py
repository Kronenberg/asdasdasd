"""Remove the plain white background from a generated picture and crop to the object.
Pixels, colours and resolution are kept as they are (no pixelation, no resizing).
usage: cutout.py <src.png> <dst.png> [holes=0|1] [shadow=0|1]
   holes=1 also clears big white areas enclosed by the shape (the gap between Saturn and its rings).
   Off by default, because it would also cut out white highlights and polar caps.
   shadow=1 also removes a light grey/lavender drop shadow under the object (lower part of the image only);
   it spreads from the removed background and stops at the dark outline and at coloured pixels."""
import sys
from collections import deque
from PIL import Image

src, dst = sys.argv[1], sys.argv[2]
HOLES = (sys.argv[3] == "1") if len(sys.argv) > 3 else False
SHADOW = (sys.argv[4] == "1") if len(sys.argv) > 4 else False
THRESH = 225  # background = r, g and b all above this

img = Image.open(src).convert("RGBA")
w, h = img.size
px = img.load()


def white(p):
    return p[0] > THRESH and p[1] > THRESH and p[2] > THRESH


# 1) flood fill from the edges
seen = bytearray(w * h)
q = deque([(x, 0) for x in range(w)] + [(x, h - 1) for x in range(w)]
          + [(0, y) for y in range(h)] + [(w - 1, y) for y in range(h)])
while q:
    x, y = q.popleft()
    i = y * w + x
    if seen[i]:
        continue
    seen[i] = 1
    if not white(px[x, y]):
        continue
    px[x, y] = (0, 0, 0, 0)
    if x > 0: q.append((x - 1, y))
    if x < w - 1: q.append((x + 1, y))
    if y > 0: q.append((x, y - 1))
    if y < h - 1: q.append((x, y + 1))

# 2) optional: big enclosed white areas
if HOLES:
    min_hole = (w * h) // 2000
    for sy in range(h):
        for sx in range(w):
            if seen[sy * w + sx] or not white(px[sx, sy]):
                continue
            blob, stack = [], [(sx, sy)]
            seen[sy * w + sx] = 1
            while stack:
                x, y = stack.pop()
                blob.append((x, y))
                for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                    if 0 <= nx < w and 0 <= ny < h and not seen[ny * w + nx] and white(px[nx, ny]):
                        seen[ny * w + nx] = 1
                        stack.append((nx, ny))
            if len(blob) >= min_hole:
                for x, y in blob:
                    px[x, y] = (0, 0, 0, 0)

# 2b) optional: a soft drop shadow touching the background, in the lower part of the picture
def shadowish(p):
    lo, hi = min(p[:3]), max(p[:3])
    return lo >= 110 and hi - lo <= 80


if SHADOW:
    y_min = int(h * 0.45)
    q = deque()
    for y in range(y_min, h):
        for x in range(w):
            if px[x, y][3] == 0:
                q.append((x, y))
    while q:
        x, y = q.popleft()
        for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if 0 <= nx < w and y_min <= ny < h:
                p = px[nx, ny]
                if p[3] != 0 and shadowish(p):
                    px[nx, ny] = (0, 0, 0, 0)
                    q.append((nx, ny))

# 3) crop to the object
img = img.crop(img.getbbox())
img.save(dst)
print(dst, img.size)
