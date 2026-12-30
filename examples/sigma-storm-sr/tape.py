"""Makes the cassette, two files behind each other, from what build.py and make.fs saved.

The first holds storm.low, packed, and a routine at 9000H which spreads it out in the RAM
under the ROM. The second is storm.bin. MON, L, G9000, L, G88B0.
"""
from pathlib import Path
import sys

sys.dont_write_bytecode = True
REPO = Path(__file__).resolve().parents[2]
SYSTEM = REPO / 'roms/forth-sigma'      # FORTH SIGMA SR itself, never changed
OUT = REPO / 'roms/sigma-storm-sr'      # everything made from it; not for distribution
sys.path.insert(0, str(SYSTEM))
from assemble import assemble, extract

BASE, TOP, FIRST = 0x8888, 0xdda0, 0x9000

UNPACK = '''DI
LD A,17
OUT (0E2H),A
LD HL,DATA
LD DE,0
NEXT:
LD A,(HL)
INC HL
OR A
JR Z,DONE
JP M,COPY
LD C,A
LD B,0
LDIR
JR NEXT
COPY:
SUB 125
LD C,(HL)
INC HL
LD B,(HL)
INC HL
PUSH HL
LD H,D
LD L,E
OR A
SBC HL,BC
LD C,A
LD B,0
LDIR
POP HL
JR NEXT
DONE:
OUT (0E2H),A
EI
RET
DATA:'''


def pack(data):
    """n = 1..127: that many bytes follow. 128+n: n+3 bytes from a distance of the next word. 0 ends."""
    out, plain, seen, i = bytearray(), bytearray(), {}, 0

    def flush():
        while plain:
            part = plain[:127]
            out.append(len(part))
            out.extend(part)
            del plain[:127]
    while i < len(data):
        best, where = 0, 0
        for j in reversed(seen.get(data[i:i + 4], [])[-60:]):
            n = 4
            while n < 130 and i + n < len(data) and data[j + n] == data[i + n]:
                n += 1
            if n > best:
                best, where = n, j
        step = best or 1
        if best:
            flush()
            out += bytes([125 + best]) + (i - where).to_bytes(2, 'little')
        else:
            plain.append(data[i])
        for k in range(i, i + step):
            seen.setdefault(data[k:k + 4], []).append(k)
        i += step
    flush()
    return bytes(out) + b'\0'


def unpack(data):
    out, i = bytearray(), 0
    while data[i]:
        n = data[i]
        if n < 128:
            out += data[i + 1:i + 1 + n]
            i += n + 1
        else:
            far = int.from_bytes(data[i + 1:i + 3], 'little')
            for _ in range(n - 125):
                out.append(out[-far])
            i += 3
    return bytes(out)


def record(b):
    return b':' + b + bytes([-sum(b) % 256])


def tape(at, body):
    out = record(at.to_bytes(2, 'big'))
    for i in range(0, len(body), 255):
        part = body[i:i + 255]
        out += record(bytes([len(part)]) + part)
    out += record(b'\0')
    assert extract(out) == (at, body)
    return out


def t88(files):
    """A T88 image at 600 baud. The monitor's L waits for the carrier to begin, so every file needs
    a silence before its own carrier; a plain .cmt has only one carrier for the whole tape."""
    def tag(number, body):
        return number.to_bytes(2, 'little') + len(body).to_bytes(2, 'little') + body

    def times(start, length):           # 4800 to a second
        return start.to_bytes(4, 'little') + length.to_bytes(4, 'little')
    out, now = b'PC-8801 Tape Image(T88)\0' + tag(1, b'\0\1'), 0
    for body in files:
        for kind, length in ((0x102, 4800), (0x103, 9600)):
            out += tag(kind, times(now, length))
            now += length
        for i in range(0, len(body), 32768):
            part = body[i:i + 32768]
            out += tag(0x101, times(now, 88 * len(part)) + len(part).to_bytes(2, 'little') + b'\xcc\0' + part)
            now += 88 * len(part)
        out += tag(0x103, times(now, 1200))
        now += 1200
    print('tape', now // 4800, 'seconds')
    return out + tag(0, b'')


low = (OUT / 'storm.low').read_bytes()
packed = pack(low)
assert unpack(packed) == low
_, code = assemble(f'ORG {FIRST}\n{UNPACK}')
first = code + packed
second = (OUT / 'storm.bin').read_bytes()[:TOP - BASE]
assert FIRST + len(first) < 0xe000
image = t88([tape(FIRST, first), tape(BASE, second)])
(OUT / 'storm.first').write_bytes(first)
(REPO / 'roms/SIGMA-STORM-SR.t88').write_bytes(image)
print('SIGMA-STORM-SR.t88', len(first), '+', len(second), 'bytes, on tape', len(image))
