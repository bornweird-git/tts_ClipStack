"""Draws ClipStack's icons with the standard library only.

Writes into src/ClipStack/Assets:
  tray-template.png  black glyph, macOS menu bar (recolored by macOS for light/dark)
  tray.png           colored, Windows system tray
  app.png / app.ico  application icon
  icon-1024.png      source for the macOS .icns (see publish-mac.sh)
"""
import os, struct, zlib

OUT = os.path.join(os.path.dirname(__file__), "..", "src", "ClipStack", "Assets")

def rrect(x, y, x0, y0, x1, y1, r):
    if not (x0 <= x <= x1 and y0 <= y <= y1):
        return False
    cx = min(max(x, x0 + r), x1 - r)
    cy = min(max(y, y0 + r), y1 - r)
    return (x - cx) ** 2 + (y - cy) ** 2 <= r * r

def glyph(x, y):
    """Clipboard with stacked lines, in a 0..1 square."""
    board_outer = rrect(x, y, 0.17, 0.13, 0.83, 0.93, 0.09)
    board_inner = rrect(x, y, 0.245, 0.205, 0.755, 0.855, 0.04)
    clip = rrect(x, y, 0.34, 0.05, 0.66, 0.23, 0.05)
    lines = any(rrect(x, y, 0.33, ly, 0.67 if i < 2 else 0.55, ly + 0.065, 0.03)
                for i, ly in enumerate((0.38, 0.52, 0.66)))
    return (board_outer and not board_inner) or clip or lines

def render(size, pixel):
    ss = 4
    rows = []
    for py in range(size):
        row = bytearray()
        for px in range(size):
            acc = [0, 0, 0, 0]
            for sy in range(ss):
                for sx in range(ss):
                    c = pixel((px + (sx + 0.5) / ss) / size, (py + (sy + 0.5) / ss) / size)
                    a = c[3]
                    acc[0] += c[0] * a; acc[1] += c[1] * a; acc[2] += c[2] * a; acc[3] += a
            n = ss * ss
            a = acc[3] / n
            if a > 0:
                row += bytes((round(acc[0] / acc[3]), round(acc[1] / acc[3]), round(acc[2] / acc[3]), round(a * 255)))
            else:
                row += b"\0\0\0\0"
        rows.append(row)
    return rows

def png(rows):
    size = len(rows)
    raw = b"".join(b"\0" + bytes(r) for r in rows)
    def chunk(t, d):
        return struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d) & 0xFFFFFFFF)
    return (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", size, size, 8, 6, 0, 0, 0))
            + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))

def template(x, y):
    return (0, 0, 0, 1.0) if glyph(x, y) else (0, 0, 0, 0.0)

def colored(x, y, inset=0.0):
    if not rrect(x, y, inset, inset, 1 - inset, 1 - inset, 0.22 * (1 - 2 * inset)):
        return (0, 0, 0, 0.0)
    gx, gy = (x - 0.2) / 0.6, (y - 0.2) / 0.6
    if 0 <= gx <= 1 and 0 <= gy <= 1 and glyph(gx, gy):
        return (255, 255, 255, 1.0)
    return forest(x, y)

# Forest gradient: sunlit moss at the top left, through fern, down to deep pine at the bottom right.
FOREST_STOPS = ((0.0, (88, 140, 78)), (0.45, (34, 88, 52)), (1.0, (10, 36, 24)))

def forest(x, y):
    t = min(max(0.35 * x + 0.65 * y, 0.0), 1.0)  # mostly top to bottom, leaning toward the bottom right
    for (t0, c0), (t1, c1) in zip(FOREST_STOPS, FOREST_STOPS[1:]):
        if t <= t1:
            f = (t - t0) / (t1 - t0)
            base = [c0[i] + (c1[i] - c0[i]) * f for i in range(3)]
            break
    # Soft light through the canopy, near the top left.
    d2 = (x - 0.28) ** 2 + (y - 0.12) ** 2
    glow = max(0.0, 1 - d2 / 0.30) ** 2 * 26
    return (round(min(255, base[0] + glow * 0.9)), round(min(255, base[1] + glow)), round(min(255, base[2] + glow * 0.6)), 1.0)

def tray_colored(x, y):
    # Windows tray: a light forest-green glyph that reads on both light and dark taskbars
    gx, gy = (x - 0.04) / 0.92, (y - 0.04) / 0.92
    if 0 <= gx <= 1 and 0 <= gy <= 1 and glyph(gx, gy):
        return (102, 178, 104, 1.0)
    return (0, 0, 0, 0.0)

def ico(pngs):
    header = struct.pack("<HHH", 0, 1, len(pngs))
    offset = 6 + 16 * len(pngs)
    entries, data = b"", b""
    for size, blob in pngs:
        entries += struct.pack("<BBBBHHII", size % 256, size % 256, 0, 0, 1, 32, len(blob), offset + len(data))
        data += blob
    return header + entries + data

def write(name, blob):
    with open(os.path.join(OUT, name), "wb") as f:
        f.write(blob)

os.makedirs(OUT, exist_ok=True)
write("tray-template.png", png(render(44, template)))
write("tray.png", png(render(32, tray_colored)))
write("app.png", png(render(256, lambda x, y: colored(x, y, 0.04))))
write("app.ico", ico([(s, png(render(s, lambda x, y: colored(x, y, 0.04)))) for s in (16, 32, 48, 256)]))
write("icon-1024.png", png(render(1024, lambda x, y: colored(x, y, 0.09))))
print("icons written to", os.path.abspath(OUT))
