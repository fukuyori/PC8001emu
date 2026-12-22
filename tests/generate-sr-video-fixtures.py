#!/usr/bin/env python3
# SPDX-License-Identifier: GPL-3.0-or-later
"""ROM-free SR display oracle: evaluate individual pixels, independently of byte tables."""
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1] / '.work'
ROOT.mkdir(exist_ok=True)
graph = bytes(((i * 73) ^ (i >> 5) ^ (i >> 11) * 29) & 255 for i in range(49152))
(ROOT / 'sr-video-vram.bin').write_bytes(graph)


def render(mode, mask, priority, columns, reverse, palette):
    narrow = mode in (2, 3)
    colored = mode in (0, 2)
    width = 320 if narrow else 640
    stride = width // 8
    colors = [2 if col < 1 else 4 if col < 3 else 6 for col in range(80)]
    reverses = [5 <= col < 78 for col in range(80)]
    if columns == 40:
        colors = [colors[col // 2 * 2] for col in range(80)]
        reverses = [reverses[col // 2 * 2] for col in range(80)]
    result = bytearray()
    hidden = all(mask & (1 << (p + 1)) for p in range((2 if narrow else 1) if colored else (6 if narrow else 3)))
    for y in range(200):
        for x in range(640):
            gx = x // 2 if narrow else x
            address = y * stride + gx // 8
            bit = 1 << (7 - gx % 8)
            planes = [int(bool(graph[p * 16384 + page * 8192 + address] & bit))
                      for page in range(2 if narrow else 1) for p in range(3)]
            if colored:
                pages = [sum(planes[page * 3 + p] << p for p in range(3))
                         if not mask & (2 << page) else 0 for page in range(2 if narrow else 1)]
                if narrow and priority & 4:
                    pages.reverse()
                g = next((c for c in pages if c), 0)
            else:
                on = any(value for page, value in enumerate(planes) if not mask & (2 << page))
                g = colors[x // 8] if on != (reverses[x // 8] != bool(reverse)) else 0
            if hidden:
                g = 0
            # All cells contain artificial glyph $41; only raster 0/7 carry bits.
            pattern = 0xA5 if y % 8 == 0 else 0x3C if y % 8 == 7 else 0
            tx = x % (16 if columns == 40 else 8)
            ink = bool(pattern & (128 >> (tx // (2 if columns == 40 else 1))))
            color = colors[x // 8]
            if reverses[x // 8]:
                if colored:
                    ink = not ink
                else:
                    color = 0
            ink = ink != bool(reverse)
            if not mask & 1 and ink and (not priority & 8 or g == 0):
                result.append(color)
            else:
                result.append(palette[g])
    return result


cases = []
for mode in range(4):
    for mask in (0, 1, 2, 4, 8, 16, 32, 64, 6, 14, 126, 127):
        cases.append((mode, mask, 0, 80, 0, list(range(8))))
    for priority in (0, 4, 8, 12):
        for columns in (40, 80):
            cases.append((mode, 0, priority, columns, 1, [6, 3, 4, 1, 7, 2, 0, 5]))
with (ROOT / 'sr-video-oracle.bin').open('wb') as out:
    for mode, mask, priority, columns, reverse, palette in cases:
        out.write(bytes([mode, mask, priority, columns, reverse, *palette]))
        out.write(render(mode, mask, priority, columns, reverse, palette))
print(f'SR video oracle: {len(cases)} frames, {len(cases) * 128000} pixels')
