"""Generated picture -> game pixel sprite, same recipe as Axiom.Core.PixelArt.Downscale.
1) remove the white background by flood fill from the edges
2) crop to the object
3) box-downscale to HEIGHT pixels, hard alpha
4) reduce colours with 4x4 Bayer dithering (LEVELS steps per channel)
5) optional 1-pixel ink outline
usage: pixelate.py <src.png> <dst.png> [height=44] [outline=0|1] [holes=0|1]
   holes=1 also clears big white areas enclosed by the shape (Saturn's ring gap).
   Off by default: it would also cut out white highlights and polar caps."""
import sys
from collections import deque
from PIL import Image

src, dst = sys.argv[1], sys.argv[2]
HEIGHT = int(sys.argv[3]) if len(sys.argv) > 3 else 44
OUTLINE = (sys.argv[4] == "1") if len(sys.argv) > 4 else False
HOLES = (sys.argv[5] == "1") if len(sys.argv) > 5 else False
LEVELS = 9
THRESH = 225
INK = (41, 36, 79, 255)  # PixelArt.Ink = (0.16, 0.14, 0.31)
BAYER = [0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5]

img = Image.open(src).convert("RGBA")
w, h = img.size
px = img.load()
seen = bytearray(w * h)
q = deque([(x, 0) for x in range(w)] + [(x, h - 1) for x in range(w)]
          + [(0, y) for y in range(h)] + [(w - 1, y) for y in range(h)])
while q:
    x, y = q.popleft()
    i = y * w + x
    if seen[i]:
        continue
    seen[i] = 1
    p = px[x, y]
    if not (p[0] > THRESH and p[1] > THRESH and p[2] > THRESH):
        continue
    px[x, y] = (0, 0, 0, 0)
    if x > 0: q.append((x - 1, y))
    if x < w - 1: q.append((x + 1, y))
    if y > 0: q.append((x, y - 1))
    if y < h - 1: q.append((x, y + 1))

# Background trapped inside the shape (e.g. the gap between Saturn and its rings) is not reachable
# from the edges. Clear enclosed near-white blobs too, but only big ones, so clouds and highlights stay.
MIN_HOLE = (w * h) // 2000
for sy in range(h if HOLES else 0):
    for sx in range(w):
        if seen[sy * w + sx]:
            continue
        p = px[sx, sy]
        if not (p[0] > THRESH and p[1] > THRESH and p[2] > THRESH):
            continue
        blob, stack = [], [(sx, sy)]
        seen[sy * w + sx] = 1
        while stack:
            x, y = stack.pop()
            blob.append((x, y))
            for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                if 0 <= nx < w and 0 <= ny < h and not seen[ny * w + nx]:
                    c = px[nx, ny]
                    if c[0] > THRESH and c[1] > THRESH and c[2] > THRESH:
                        seen[ny * w + nx] = 1
                        stack.append((nx, ny))
        if len(blob) >= MIN_HOLE:
            for x, y in blob:
                px[x, y] = (0, 0, 0, 0)

img = img.crop(img.getbbox())
w, h = img.size
px = img.load()
tw, th = max(1, round(w * HEIGHT / h)), HEIGHT
ow, oh = tw + 2, th + 2
out = Image.new("RGBA", (ow, oh), (0, 0, 0, 0))
op = out.load()
bx, by = w / tw, h / th


def quant(v, d):
    return max(0, min(255, round(round(v / 255 * LEVELS + d * 0.9) / LEVELS * 255)))


for ty in range(th):
    for tx in range(tw):
        x0, x1 = int(tx * bx), max(int(tx * bx) + 1, int((tx + 1) * bx))
        y0, y1 = int(ty * by), max(int(ty * by) + 1, int((ty + 1) * by))
        r = g = b = a = 0.0
        n = 0
        for yy in range(y0, min(y1, h)):
            for xx in range(x0, min(x1, w)):
                c = px[xx, yy]
                al = c[3] / 255
                r += c[0] * al; g += c[1] * al; b += c[2] * al; a += al
                n += 1
        if n == 0 or a / n < 0.5:
            continue
        d = (BAYER[(ty & 3) * 4 + (tx & 3)] + 0.5) / 16 - 0.5
        op[tx + 1, ty + 1] = (quant(r / a, d), quant(g / a, d), quant(b / a, d), 255)

if OUTLINE:
    solid = {(x, y) for y in range(oh) for x in range(ow) if op[x, y][3] > 0}
    for y in range(oh):
        for x in range(ow):
            if (x, y) in solid:
                continue
            if any((x + dx, y + dy) in solid for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                op[x, y] = INK

out.save(dst)
print(dst, out.size)
