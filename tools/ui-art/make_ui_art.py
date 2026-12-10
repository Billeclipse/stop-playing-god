"""Builds godot/assets/pixel-ui-pack/ui/*.png from Kenney's Pixel UI pack (CC0) – v0.3 G4, D94.

One-off asset step, standard library only. Usage (from the repo root):
    python -I tools/ui-art/make_ui_art.py "C:/dev/spg-art-source/Pixel UI pack"

Every output is the pack's own pixels, only cut out and scaled 2x with nearest neighbour (so one art pixel is 2 logical
px: crisp at 1280x720 and exactly 3 screen px at 1920x1080), plus two changes that add no new art: the 3-tile bars are
joined without the sheet's 2 px gaps, and the right/left arrows are the down triangle rotated.
"""
import os
import struct
import sys
import zlib

SCALE = 2


def load(path):
    d = open(path, 'rb').read()
    assert d[:8] == b'\x89PNG\r\n\x1a\n', path
    i, idat = 8, b''
    while i < len(d):
        ln, = struct.unpack('>I', d[i:i + 4])
        t, c = d[i + 4:i + 8], d[i + 8:i + 8 + ln]
        i += 12 + ln
        if t == b'IHDR':
            w, h, bd, ct, _, _, il = struct.unpack('>IIBBBBB', c)
            assert bd == 8 and ct == 6 and il == 0, path
        elif t == b'IDAT':
            idat += c
    raw, bpp = zlib.decompress(idat), 4
    stride, out, prev, p = w * bpp, [], bytearray(w * bpp), 0
    for _ in range(h):
        f = raw[p]
        line = bytearray(raw[p + 1:p + 1 + stride])
        p += 1 + stride
        for x in range(stride):
            a = line[x - bpp] if x >= bpp else 0
            b = prev[x]
            c = prev[x - bpp] if x >= bpp else 0
            if f == 1:
                line[x] = (line[x] + a) & 255
            elif f == 2:
                line[x] = (line[x] + b) & 255
            elif f == 3:
                line[x] = (line[x] + ((a + b) >> 1)) & 255
            elif f == 4:
                pa, pb, pc = abs(b - c), abs(a - c), abs(a + b - 2 * c)
                line[x] = (line[x] + (a if pa <= pb and pa <= pc else b if pb <= pc else c)) & 255
        out.append([tuple(line[x * 4:x * 4 + 4]) for x in range(w)])
        prev = line
    return out  # rows of RGBA tuples


def save(path, img):
    h, w = len(img), len(img[0])
    raw = b''.join(b'\x00' + bytes(v for px in row for v in px) for row in img)

    def chunk(t, data):
        return struct.pack('>I', len(data)) + t + data + struct.pack('>I', zlib.crc32(t + data) & 0xffffffff)

    with open(path, 'wb') as f:
        f.write(b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, 6, 0, 0, 0))
                + chunk(b'IDAT', zlib.compress(raw, 9)) + chunk(b'IEND', b''))


def crop(img, x, y, w, h):
    return [row[x:x + w] for row in img[y:y + h]]


def scaled(img):
    return [[px for px in row for _ in range(SCALE)] for row in img for _ in range(SCALE)]


def tile(sheet, col, row):
    return crop(sheet, col * 18, row * 18, 16, 16)  # 16 px tiles, 2 px margin


def joined(sheet, cols, row, top, height):
    """Three tiles of a bar side by side without the sheet's gaps, rows top..top+height."""
    parts = [crop(tile(sheet, c, row), 0, top, 16, height) for c in cols]
    return [sum((p[y] for p in parts), []) for y in range(height)]


def rotate_cw(img):
    h, w = len(img), len(img[0])
    return [[img[h - 1 - x][y] for x in range(h)] for y in range(w)]


def main():
    src = sys.argv[1]
    out = os.path.join(os.path.dirname(__file__), '..', '..', 'godot', 'assets', 'pixel-ui-pack', 'ui')
    os.makedirs(out, exist_ok=True)
    nine = os.path.join(src, '9-Slice')
    slices = {
        'panel': 'Ancient/brown.png',
        'inlay': 'Ancient/brown_inlay.png',
        'button': 'Ancient/tan.png',
        'button_pressed': 'Ancient/tan_pressed.png',
        'button_disabled': 'Ancient/grey.png',
        'danger': 'Colored/red.png',
        'danger_pressed': 'Colored/red_pressed.png',
    }
    for name, rel in slices.items():
        save(os.path.join(out, name + '.png'), scaled(load(os.path.join(nine, rel))))

    sheet = load(os.path.join(src, 'Spritesheet', 'UIpackSheet_transparent.png'))
    boxes = {'check_off': (9, 22), 'check_on': (9, 24), 'check_off_disabled': (3, 22), 'check_on_disabled': (3, 24)}
    for name, (c, r) in boxes.items():
        save(os.path.join(out, name + '.png'), scaled(crop(tile(sheet, c, r), 1, 1, 14, 14)))

    down = crop(tile(sheet, 5, 10), 4, 6, 8, 5)
    arrows = {'arrow_down': down}
    arrows['arrow_left'] = rotate_cw(down)
    arrows['arrow_right'] = rotate_cw(rotate_cw(rotate_cw(down)))
    for name, img in arrows.items():
        save(os.path.join(out, name + '.png'), scaled(img))

    bars = {'bar_empty': ((6, 7, 8), 25), 'bar_yellow': ((0, 1, 2), 27), 'bar_green': ((3, 4, 5), 27),
            'bar_orange': ((6, 7, 8), 27), 'bar_blue': ((9, 10, 11), 27)}
    for name, (cols, row) in bars.items():
        save(os.path.join(out, name + '.png'), scaled(joined(sheet, cols, row, 3, 10)))


if __name__ == '__main__':
    main()
