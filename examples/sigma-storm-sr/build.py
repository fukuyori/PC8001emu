"""Builds the memory images of SIGMA STORM SR. Run from the root of PC8001emu:

    python -X utf8 examples/sigma-storm-sr/build.py
    sigma examples/sigma-storm-sr/make.fs
    python -X utf8 examples/sigma-storm-sr/tape.py

storm.low goes to the RAM under the ROM: pictures, draw.asm and rules.asm.
storm.img is FORTH SIGMA SR with engine.asm above it; make.fs compiles storm.gen in it.
"""
from math import sin, atan, pi
from pathlib import Path
import json
import re
import sys

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent
REPO = HERE.parents[1]
SYSTEM = REPO / 'roms/forth-sigma'      # FORTH SIGMA SR itself, never changed
OUT = REPO / 'roms/sigma-storm-sr'      # everything made from it; not for distribution
sys.path[:0] = [str(HERE), str(SYSTEM)]
from assemble import assemble, fixed
import data
import music

fixed.update({'IN A,(C)': b'\xed\x78', 'OUT (C),A': b'\xed\x79'})
FILES = ('stage', 'score', 'game')
BASE = 0x8888
TOP = 0xdda0        # above it are the stack of the drawing code and FORTH SIGMA's own code
LIST = (0x9ce0, 0x9e79)     # the same for the entries of our words, behind an operand which is in use
PAINT = (0xb0da, 0xb358)    # the body of a word the game does without; engine.asm goes there
ROWS = 0x7e00       # row addresses: low bytes, and high bytes a page later
SIZES = dict(MAXFOE=16, MAXSHOT=24, MAXBUL=48, MAXBOOM=12, MAXSTAR=32, MAXEV=12, MAXMSG=6)
# the lists of a page for ERASE: dots, small things, rectangles
DOTS = 2 * SIZES['MAXSTAR'] + 2
ORBS = 2 * (SIZES['MAXSHOT'] + SIZES['MAXBUL']) + 2
LISTS = DOTS + ORBS + 4 * (SIZES['MAXFOE'] + SIZES['MAXBOOM'] + SIZES['MAXMSG'] + 12) + 2


def db(label, values):
    return f'{label}: DB ' + ','.join(str(int(v)) for v in values)


def labels(source):
    return re.findall(r'(?m)^([A-Z]\w*):', source)


def link(source, org, others):
    """Assembles with the labels of the other half given, and returns code and its own labels."""
    names = labels(source)
    head = [f'ORG {org}'] + [f'{k} EQU {v}' for k, v in others.items()]
    _, code = assemble('\n'.join(head) + '\n' + source + '\nDW ' + ','.join(names))
    end = len(code) - 2 * len(names)
    return code[:end], {n: int.from_bytes(code[end + 2 * i:end + 2 * i + 2], 'little') for i, n in enumerate(names)}


# hit points, half width, half height, picture, by the number of the type
TYPES = {1: ('WEAVE', 1, 5, 5), 2: ('DART', 1, 4, 5), 3: ('SWOOP', 1, 5, 5), 4: ('HUNT', 1, 4, 4),
         5: ('GUN', 18, 9, 10), 6: ('SPIN', 12, 8, 8), 7: ('MINE', 3, 4, 5), 8: ('CANON', 70, 6, 5),
         11: ('GEM', 1, 9, 9), 12: ('CAPP', 1, 9, 9), 13: ('CAPB', 1, 9, 9),
         14: (64, 750 & 255, 18, 19), 15: (65, 150, 14, 16)}


def state():
    out = ['STATE: DB 0', 'STATE1:']
    def var(names, size):
        out.extend(f'{n}: DB ' + ','.join('0' * size) for n in names.split())
    var('CLOCK LAST FRAMES SPSAVE WSP SPEED AMP BPTR GSRC GTOS LZX LZV LDOT LORB LRECT BIGPG MUPTR MUBASE', 2)
    var('FXTONE', 1); var('FXTONEH', 1); var('FXNOISE', 1); var('FXNOISEH', 1)
    var('PX', 1); var('PXH', 1); var('PY', 1); var('PYH', 1)
    var('BACK LOAD SKIP VISR GAP COL0 COLN NCOL BULX KIND INV DEAD BANKED HURTS KILLED FIRED NTYPE NX NY BCOL BANG', 1)
    var('EVN MSGN SLEN GBACK GPAGE GCOL GX GROW GW GH LZT LZTOP BOSSH ANYSHOT WIPES BANK MUON MUTICK MUPOS FXRANKT FXRANKN', 1)
    var('FOES', 18 * SIZES['MAXFOE']); var('DUMMY', 18)
    out.append('STATEND: DB 0\nOLDVEC: DW 0')
    return '\n'.join(out).replace('LZX: DB 0,0', 'LZX: DB 0\nLZXH: DB 0')


def tables():
    """The larger tables, which only the code under the ROM uses."""
    def zeros(name, size):
        return db(name, [0] * size)
    return '\n'.join([zeros('SBUF', 21), zeros('MSGS', 24 * SIZES['MAXMSG']), zeros('EVENTS', 3 * SIZES['MAXEV']),
                      'BOOMS: DB 0', zeros('BOOMS1', 4 * SIZES['MAXBOOM'] - 1), zeros('SHOTS', 4 * SIZES['MAXSHOT']),
                      zeros('BULLETS', 9 * SIZES['MAXBUL']), 'FIELDEND:', 'BIGPGA: DB 0', 'BIGPGB: DB 0', zeros('LISTSA', LISTS), zeros('LISTSB', LISTS)])


def sounds():
    tunes, effects = music.tunes(), music.effects()
    print('sound', len(tunes) + sum(map(len, effects)), 'bytes of notes')
    out = [db(f'TUNE{i}', tunes[384 * i:384 * i + 384]) for i in range(3)] + ['TUNES: DW TUNE0,TUNE1,TUNE2']
    out += [db(f'FX{i}', e) for i, e in enumerate(effects)]
    out.append('FXTAB: DW ' + ','.join(f'FX{i}' for i in range(len(effects))))
    return '\n'.join(out + [db('NOTES', music.notes()), db('PATCHES', music.patches()), db('KIT', music.KIT)])


def main():
    low, at, image = data.build()
    # ---- the two halves of the machine code, each with the other's labels
    unrolled = '\n'.join(['LD A,(DE)', 'LD (HL),A', 'INC DE', 'ADD HL,BC'] * 48)
    thin, beam = data.beams()
    draw = '\n'.join([(HERE / 'draw.asm').read_text().replace(';ROWS\n', unrolled + '\n'), (HERE / 'rules.asm').read_text(),
                      (HERE / 'sound.asm').read_text().replace('NOTES-24', 'NOTESAT').replace('FXTAB-2', 'FXTABAT')
                      .replace('FXTONE+1', 'FXTONEH').replace('FXNOISE+1', 'FXNOISEH'), sounds(), data.orbs(),
                      db('STARS', data.stars(SIZES['MAXSTAR'])), db('THINS', thin), db('BEAMS', beam),
                      db('RAINBOW', (1, 5, 5, 7, 6, 2, 3)), 'RAINBOWEND:',
                      db('SINQ', [min(255, round(256 * sin(i * pi / 128))) for i in range(65)]),
                      db('ARCTAN', [round(atan(i / 32) * 128 / pi) for i in range(33)]), tables()])
    types = ['TYPES:']
    for i in range(1, 16):
        picture, hp, w, h = TYPES.get(i, ('GEM', 1, 0, 0))
        types.append(f'AI{i}: DW 0\nDB {image.get(picture, picture)},0,{w},{h},{hp},0')
    engine = '\n'.join(['RET', (HERE / 'engine.asm').read_text(), *types])
    clock = '\n'.join([(HERE / 'clock.asm').read_text(), 'PACE: DB 3', 'ME: DW FOES', state()])
    known = dict(SIZES, **at, PUT=0x9b78, TAKE=0x9b8e, IMGPAGE=0, DOTLEN=DOTS, ORBLEN=ORBS, FOESLEN=18 * SIZES['MAXFOE'] // 2, FOESLEN2=18 * SIZES['MAXFOE'] // 2, ROWPAGE=ROWS >> 8,
                 IMSHIP=image['SHIP'], IMFLAME=image['FLAME'],
                 IMSMALL=6 * 256 + image['BLAST'] + 2, IMBIG=8 * 256 + image['BOOM'] + 3)
    names = {n: 0 for text in (draw, engine, clock) for n in labels(text)}
    names.update(NOTESAT=0, FXTABAT=0, STATELEN=0, FIELDLEN=0, RAINEND=0)
    org = 0xc000
    for _ in range(3):
        made = []
        for text, start in ((draw, len(low)), (engine, PAINT[0]), (clock, org)):
            own = labels(text)
            code, found = link(text, start, dict(known, **{k: v for k, v in names.items() if k not in own}))
            made.append(code)
            names.update(found)
        org = TOP - len(code)
        names.update(NOTESAT=names['NOTES'] - 24, FXTABAT=names['FXTAB'] - 2, STATELEN=names['STATEND'] - names['STATE'], FIELDLEN=names['FIELDEND'] - names['BOOMS1'],
                     RAINEND=names['RAINBOWEND'] & 255)
    code, middle, high = made
    print('drawing and rules %04X-%04X' % (len(low), len(low) + len(code)), ' engine', len(middle), 'of', PAINT[1] - PAINT[0],
          ' cells %04X-%04X' % (org, TOP))
    assert len(low) + len(code) <= ROWS and len(middle) <= PAINT[1] - PAINT[0]
    # ---- under the ROM
    under = bytearray(32768)
    under[:len(low)] = low
    under[len(low):len(low) + len(code)] = code
    for y in range(200):
        under[ROWS + y] = y * 40 & 255
        under[ROWS + 256 + y] = y * 40 >> 8
    # ---- FORTH SIGMA SR without its game words, and ours after it
    mem = bytearray(65536)
    core = (SYSTEM / 'FORTH-SIGMA-SR-CORE.bin').read_bytes()
    mem[BASE:BASE + len(core)] = core
    mem[org:TOP] = high
    mem[PAINT[0]:PAINT[0] + len(middle)] = middle

    def put(a, v):
        mem[a:a + 2] = v.to_bytes(2, 'little')
    words = '''GINIT GEXIT DRAW STEP ENEMS ENEW VIS SWAY EVERY SINE AIM FIRE SNIPE SWING SHOOT FAN HEAD TURN FACE PIC MC MC!=XMCS MVX MVY
        T X@=XXF Y@=XYF P@=XAF Q@=XBF T!=XTS X!=XXS Y!=XYS VX!=XVXS VY!=XVYS P!=XAS Q!=XBS W!=XWS AT!=XATS
        MOVP HOME BOLT TRIGZ ESCK HELD BOOM DIE HARM LASER CALM CLEAN CROWD EVENT
        TUNE SFX FILL8 LABEL DIGITS GAUGE MSG HUSH'''.split()
    mem[0x9cd9] = 0xc9                      # LIST does nothing now
    forth = BASE + len(core)
    here, last = LIST[0], int.from_bytes(mem[0x8899:0x889b], 'little')
    for w in words:
        name, _, label = w.partition('=')
        if here < LIST[1] < here + 14:
            here, forth = forth, None
        mem[here:here + 9] = bytes([len(name)]) + name.encode()[:5].ljust(5, b'\0') + last.to_bytes(2, 'little') + b'\1'
        last, here = here, here + 9
        label = label or 'X' + name
        if PAINT[0] <= names[label] < PAINT[1]:
            mem[here] = 0xc3                # JP
            put(here + 1, names[label])
            here += 3
        else:
            mem[here] = 0xcd                # CALL LOWCALL
            put(here + 1, names['LOWCALL'])
            put(here + 3, names[label])
            here += 5
    here = here if forth is None else forth
    for a in (0x8891, 0x8893):
        put(a, here - 1)
    for a in (0x8899, 0x9cdd):
        put(a, last)
    put(0x889b, org - 1)
    OUT.mkdir(exist_ok=True)
    (OUT / 'storm.low').write_bytes(under)
    (OUT / 'storm.img').write_bytes(mem[BASE:0xde00])
    # ---- the Forth sources: one line for a definition, {NAME} for an address of the engine
    lines = []
    for name in FILES:
        text = (HERE / f'{name}.fs').read_text(encoding='ascii')
        text = re.sub(r'(?m)^\(.*\)$', '', text)
        text = re.sub(r'\{(\w+)\}', lambda m: str((names[m[1]] + 32768) % 65536 - 32768), text)
        word = ''
        for line in filter(None, (' '.join(t.split()) if '"' not in t else t.strip() for t in text.splitlines())):
            word = f'{word} {line}'.strip()
            if not word.startswith(':') or word.endswith(' ;'):
                lines.append(word)
                word = ''
        assert not word, word
    for line in lines:
        assert len(line) < 250, (len(line), line)
    (OUT / 'storm.gen').write_text('\n'.join(lines) + '\n', newline='\n')
    seen = 'CLOCK FRAMES LOAD PACE FOES BULLETS SHOTS BOOMS PX PXH PY PYH KILLED HURTS FIRED INV DEAD BACK DUMMY PWAIT VWAIT EVN BOSSH MSGN LZT LZXH LZV LZTOP MUON MUPOS MUBASE TUNE0 TUNE1 TUNE2 FXRANKT FXRANKN'
    (OUT / 'storm-map.fs').write_text(''.join(f'{names[k]} CONSTANT S-{k}\n' for k in seen.split())
                                      + ''.join(f'{v} CONSTANT S-{k}\n' for k, v in SIZES.items())
                                      + f'{here} CONSTANT S-DICT\n{org} CONSTANT S-ENGINE\n')
    (OUT / 'storm.sym').write_text(json.dumps(names))
    print('Forth starts at %04X, %d bytes to the engine' % (here, org - here))


if __name__ == '__main__':
    main()
