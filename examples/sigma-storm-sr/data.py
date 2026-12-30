"""Pictures of Sigma Storm for the PC-8001mkIISR.

Taken from shmup-c64.fs by way of the FM77AV version (both MIT License,
Copyright (c) 2026 fukuyori), with the eight digital colors of the SR:
1 blue 2 red 3 purple 4 green 5 cyan 6 yellow 7 white, 0 clear.
Everything here goes to the RAM under the ROM.
"""
import math
import random

COLOR = {'.': 0, 'K': 0, 'W': 7, 'A': 7, 'C': 5, 'B': 5, 'N': 1, 'S': 7, 'T': 5,
         'U': 1, 'R': 2, 'D': 3, 'O': 6, 'Y': 6, 'G': 4, 'E': 4, 'P': 3, 'Q': 1,
         'M': 3, 'I': 7}


def half(rows):
    """Rows given as their left halves; the right halves mirror them."""
    rows = rows.split()
    width = max(map(len, rows))
    return [[COLOR[c] for c in (r + r[::-1]).center(2 * width, '.')] for r in rows]


SHIP = half('.....W .....W ....KA ....KC ...KCB ...KWB .K.KCN KAKBCN KCKBNC KBBNCA KNBNCW .KKTKC ...KUK')
BANKED = half('....W ....W ...KA ...KC ..KCB ..KWB .KCBN KABCN KBNNC KNNCW .KTKC ..KUK')
DART = half('.K... KRKKD KRDRD KDRRW .KRYY ..KDY ...KD')
WEAVER = half('..KKK .KPPA KPPAW KQPPP KQKQK .KOKK')
MINE = half('....K .KKDR ..KUT KKTYW KRTOY ..KUT .KKDR ....K')
CAP_P = half('.KKK KRIR KRRR KDRR KDDR .KKK')
CAP_B = half('.KKK KGWG KGGG KEGG KEEG .KKK')
GEM = half('.Y YW OY .O')
CANNON = half('..KKK .KUTS .KUOS .KUTT ..KUK ...KT ...KS')
HUNTER = half('....K ..KEE .KGEG KGEGG .KGGA ..KGW ...KG')
SWOOP = half('.....K .KCKNB KBNBCA .KNBCA ..KNBC ...KNB ....KN')


def sine(a):
    return round(1024 * math.sin(a * math.pi / 128))


def rotate(rows, n):
    """n equal turns of a picture which faces down, by sampling around its center."""
    out = []
    w, h = len(rows[0]), len(rows)
    for i in range(n):
        s, c = sine(i * 256 // n), sine(i * 256 // n + 64)
        turned = []
        for dy in range(-9, 10):
            row = []
            for dx in range(-9, 10):
                x = (dx * c + dy * s + 512) // 1024 + w // 2
                y = (dy * c - dx * s + 512) // 1024 + h // 2
                row.append(rows[y][x] if 0 <= x < w and 0 <= y < h else 0)
            turned.append(row)
        out.append((turned, 9, 9))
    return out


def canvas(w, h):
    return [[0] * w for _ in range(h)]


def disc(rows, x, y, r, color):
    for j in range(len(rows)):
        for i in range(len(rows[0])):
            if (i - x) ** 2 + (j - y) ** 2 <= r * r + r * 0.6:
                rows[j][i] = color(i, j) if callable(color) else color


def spinner(frame):
    rows = canvas(23, 23)
    for arm in range(4):
        for i in range(12):
            a = (frame * 16 + arm * 64 + i * 3) * math.pi / 128
            r = (i + 2) * 0.625
            disc(rows, 11 + math.cos(a) * r, 11 + math.sin(a) * r, 1.6 if i < 7 else 1, 2 if i < 7 else 3)
    disc(rows, 11, 11, 4, 0)
    disc(rows, 11, 11, 3.4, 7)
    disc(rows, 11, 11, 1.8, 6)
    disc(rows, 11, 11, 0.5, 7)
    return rows


def blast(radius, age):
    """One step of an explosion: a hot disc which hollows out and breaks up."""
    size = 2 * radius + 3
    rows = canvas(size, size)
    c = size // 2
    r = radius * (0.5 + 0.5 * age)
    noise = random.Random(int(radius * 100 + age * 10))
    for y in range(size):
        for x in range(size):
            d = math.hypot(x - c, y - c) / r
            if d > 1 or d < 1.5 * age - 0.7 or age > 0.6 and noise.random() < age * 0.75:
                continue
            heat = d + age * 0.55
            rows[y][x] = 7 if heat < 0.45 else 6 if heat < 0.85 else 2 if heat < 1.35 else 3
    return rows


# Shades of a hull from edge to ridge. A pair is a stipple of two colors.
STEEL = [(0, 1), (1, 0), (1, 1), (1, 5), (5, 1), (5, 5), (5, 7), (7, 7)]
MOSS = [(0, 1), (1, 0), (1, 1), (4, 1), (4, 4), (4, 5), (5, 4), (7, 7)]
RED = [(0, 3), (3, 0), (3, 3), (2, 3), (2, 2), (2, 2), (6, 2), (7, 7)]


def hull(profile, world_rows, ramp, details):
    height = world_rows * 5 // 8
    width = 2 * (max(profile) * 5 // 8) + 2
    rows = canvas(width, height + 2)
    cx = width // 2
    for y in range(height):
        pos = y * (len(profile) - 1) / (height - 1)
        s = min(int(pos), len(profile) - 2)
        hw = int((profile[s] + (profile[s + 1] - profile[s]) * (pos - s)) * 0.625)
        for x in range(hw):
            level = (hw - x) * 7 // max(hw, 1)
            if (y + 3) % 7 == 0:
                level -= 2
            if (x + 4) % 8 == 0:
                level -= 1
            for px, lit in ((cx - x - 1, level), (cx + x, level - 1)):
                rows[y + 1][px] = ramp[max(0, min(7, lit))][(px + y) & 1]
    for kind, *args in details:
        if kind == 'lights':
            x, y, n, gap, color = args
            for i in range(n):
                px = round((x + i * gap) * 0.625)
                for xx in (cx + px, cx - px - 1):
                    rows[y * 5 // 8 + 1][xx] = color
        else:
            y, r, color = args
            disc(rows, cx - 0.5, y * 0.625, r * 0.625, color)
    return rows


GUN = hull((4, 10, 16, 17, 14, 9, 3), 26, RED,
           [('lights', 4, 12, 3, 4, 6), ('disc', 13, 6, 0), ('disc', 13, 4, 2), ('disc', 13, 2, 6)])
CARRIER = hull((10, 26, 34, 36, 36, 36, 34, 26, 14), 46, MOSS,
               [('lights', 6, 8, 4, 7, 6), ('lights', 6, 36, 4, 7, 6), ('disc', 22, 9, 0), ('disc', 22, 6, 2), ('disc', 22, 2, 7)])
BOSS = hull((5, 12, 24, 44, 60, 64, 52, 34, 28, 30, 16, 5), 66, STEEL,
            [('lights', 10, 22, 5, 11, 6), ('lights', 34, 34, 3, 9, 1), ('disc', 30, 15, 0),
             ('disc', 30, 12, 1), ('disc', 30, 9, 0), ('disc', 30, 7, 3), ('disc', 30, 3, 7), ('disc', 56, 5, 2)])


def centered(rows):
    return rows, len(rows[0]) // 2, len(rows) // 2


NAMES = {}


def sprites():
    """(name, picture, center x, center y) in the order of the image numbers."""
    out = []

    def add(name, *pictures):
        NAMES[name] = len(out) + 1
        out.extend(p if isinstance(p, tuple) else centered(p) for p in pictures)
    add('SHIP', SHIP)
    add('BANK', BANKED)
    add('WEAVE', WEAVER)
    add('DART', DART)
    add('MINE', MINE)
    add('GUN', GUN)
    add('CANON', CANNON)
    add('GEM', GEM)
    add('CAPP', CAP_P)
    add('CAPB', CAP_B)
    add('SWOOP', *rotate(SWOOP, 8))
    add('HUNT', *rotate(HUNTER, 8))
    add('SPIN', *(spinner(f) for f in range(4)))
    add('BLAST', *(blast(6, a) for a in (0.1, 0.45, 0.85)))
    add('BOOM', *(blast(8, a) for a in (0.1, 0.4, 0.65, 0.95)))
    add('FLAME', half('R O R'), half('R O O R'))
    return out


def crop(picture):
    rows, cx, cy = picture
    ys = [y for y, r in enumerate(rows) if any(r)]
    xs = [x for x in range(len(rows[0])) if any(r[x] for r in rows)]
    x0, y0 = min(xs), min(ys)
    return [r[x0:max(xs) + 1] for r in rows[y0:max(ys) + 1]], x0 - cx, y0 - cy


def bits(row, plane):
    return bytes(sum(bool(c & plane) << (7 - i) for i, c in enumerate(row[x:x + 8])) for x in range(0, len(row), 8))


WIDTH = 152


def pack(rows, shifts):
    """Shapes for SPR: byte columns, then for each ink its color and bytes by column; 0 ends."""
    h = len(rows)
    out = {}
    for s in shifts:
        lines = [[0] * s + r for r in rows]
        n = (len(lines[0]) + 7) // 8
        shape = [n]
        for ink in sorted({c for r in rows for c in r if c}):
            shape.append(ink)
            planes = [bytes(sum((c == ink) << (7 - i) for i, c in enumerate(r[x:x + 8]))
                            for x in range(0, 8 * n, 8)) for r in lines]
            for k in range(n):
                shape += [p[k] for p in planes]
        out[s] = bytes(shape + [0])
    return out


def font():
    glyphs = dict(zip('ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789 /-:.[\\]', (
        '0e11111f111111 1e11111e11111e 0f10101010100f 1e11111111111e 1f10101e10101f 1f10101e101010 '
        '0f10101711110f 1111111f111111 0e04040404040e 0702020212120c 11121418141211 1010101010101f '
        '111b1515111111 11191513111111 0e11111111110e 1e11111e101010 0e11111115120d 1e11111e141211 '
        '0f10100e01011e 1f040404040404 1111111111110e 11111111110a04 1111111515150a 11110a040a1111 '
        '11110a04040404 1f01020408101f 0e11131519110e 040c040404040e 0e11010204081f 1e01010e01011e '
        '02060a121f0202 1f10101e01011e 0e10101e11110e 1f010204080808 0e11110e11110e 0e11110f01010e '
        '00000000000000 01010204081010 0000001f000000 00040000000400 00000000000004 '
        '00040e1f150000 0e1f1f1f1f1f0e 1f1f1f1f1f1f1f').split()))
    blank = '00' * 7
    return bytes(v << 2 for ch in range(32, 94) for v in bytes.fromhex(glyphs.get(chr(ch), blank)))


def big(rows):
    """An opaque block for DBIG: its sizes, then three planes for a shift of 0 and of 4 dots."""
    w, h = len(rows[0]), len(rows)
    wide = (w + 4 + 7) // 8
    planes = [b''.join(bits(([0] * s + r + [0] * 16)[:8 * wide], p) for p in (1, 2, 4) for r in rows) for s in (0, 4)]
    return bytes([h, wide, w // 2, h // 2, wide * h & 255, wide * h >> 8]), planes


def bits(row, plane):
    return bytes(sum(bool(c & plane) << (7 - i) for i, c in enumerate(row[x:x + 8])) for x in range(0, len(row), 8))


def beams():
    """Masks of three bytes for the laser, shifted by 0 to 7 dots: the warning and the beam."""
    def shifted(v):
        return [b for s in range(8) for b in (v >> s).to_bytes(3, 'big')]
    return shifted(0x018000), shifted(0x7ffe00)


def orbs():
    """Machine code that draws an enemy shot at HL, DE = 40: the colored rim, then the white core."""
    def orb(name, rim, core, s):
        code = [name + ':']
        for k, rows in enumerate((rim, core)):
            if k:
                code += ['LD A,7', 'OUT (34H),A']
            words = [(v << (10 - s)) for v in rows]
            at = 0                      # the byte HL points to, counted from the first
            todo = [(40 * y + c, (v >> (8 - 8 * c)) & 255) for y, v in enumerate(words) for c in (0, 1)]
            todo = [t for t in todo if t[1]]
            code.append('PUSH HL')
            for where, v in todo:
                step = where - at
                if step == 40:
                    code.append('ADD HL,DE')
                elif step == 39:
                    code += ['ADD HL,DE', 'DEC HL']
                elif step == 41:
                    code += ['ADD HL,DE', 'INC HL']
                elif step == 1:
                    code.append('INC HL')
                elif step:
                    code += ['LD BC,%d' % step, 'ADD HL,BC']
                at = where
                code.append('LD (HL),%d' % v)
            code.append('POP HL')
        return code[:-1] + ['POP HL', 'RET']
    big_, small = ([0b011110, 0b111111, 0b111111, 0b111111, 0b111111, 0b011110], [0, 0, 0b001100, 0b001100]), \
                  ([0, 0b001100, 0b011110, 0b011110, 0b001100], [0, 0, 0b001100, 0b001100])
    out = []
    for name, (rim, core) in (('ORB', big_), ('DOT', small)):
        for s in range(8):
            out += orb(f'{name}{s}', rim, core, s)
    return '\n'.join(out + ['ORBS: DW ' + ','.join(f'{n}{s}' for n in ('ORB', 'DOT') for s in range(8))])


def stars(n):
    rng = random.Random(8001)
    return [v for i in range(n) for v in (rng.randrange(WIDTH), rng.randrange(200), (2, 4, 7)[i % 3])]


def build():
    """What the drawing code reads from low memory, and where it is."""
    low = bytearray()
    pictures = sprites()
    low += bytes(2 * len(pictures))
    glyphs = len(low)
    low += font()
    seen = {}

    def put(b):
        if b not in seen:
            seen[b] = len(low)
            low.extend(b)
        return seen[b]
    for i, p in enumerate(pictures):
        rows, dx, dy = crop(p)
        w = len(rows[0])
        shapes = pack(rows, (0, 2, 4, 6) if w > 14 else range(8))
        at = [put(shapes[s if s in shapes else s & 6]) for s in range(8)]
        low[2 * i:2 * i + 2] = len(low).to_bytes(2, 'little')
        low += bytes([-dx, -dy, len(rows)]) + b''.join(a.to_bytes(2, 'little') for a in at)
    print('pictures', len(pictures), 'in', len(low), 'bytes')
    heads = []
    for rows in (BOSS, CARRIER):
        head, planes = big(rows)
        at = [put(p) for p in planes]
        heads.append(len(low))
        low += head + b''.join(a.to_bytes(2, 'little') for a in at)
    table = len(low)
    low += b''.join(a.to_bytes(2, 'little') for a in heads)
    print('with the big ones', len(low), 'bytes')
    return bytes(low), dict(FONT=glyphs, BIGTAB=table), dict(NAMES)
