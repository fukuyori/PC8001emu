"""Tunes and effects of Sigma Storm for the YM2203 of the PC-8001mkIISR.

The tunes are those of the FM77AV version, the effects are made from the SWEEP, RUMBLE
and TWO-TONE of shmup-c64.fs (both MIT License, Copyright (c) 2026 fukuyori).
"""
import math

FIELDS = 60
RATE = 8000                 # samples a second of the original's effects
SSG = 125000                # the period of an SSG tone or noise is this by its frequency


# Tunes. Four strings to a bar: lead in eighths (MML), chord, bass note, drums.
CHORDS = dict(Am='4a 5c 5e 5a', F='4f 4a 5c 5f', G='4g 4b 5d 5g', Em='4e 4g 4b 5e', Dm='4d 4f 4a 5d',
              E='4e 4g# 4b 5e', C='4c 4e 4g 5c', D='4d 4f# 4a 5d', B='4b 5d# 5f# 5b')
BASS = dict(Am='2a', F='2f', G='2g', Em='2e', E='2e', Dm='2d', C='3c', D='2d', B='2b')
T1 = [(5, 'E4AB>C4<BA', 'Am'), (5, 'A4FGA4GF', 'F'), (5, 'G4DEF4ED', 'G'), (5, 'E2R4EF', 'Em'),
      (5, 'E4AB>CDE<B', 'Am'), (6, 'F4.EDC<A4', 'F'), (5, 'F4A>D4C<B4', 'Dm'), (5, 'G#2B2', 'E')]
T2 = [(5, 'G4E>C4<GE>C<', 'C'), (5, 'D4<B>G4DG4', 'G'), (5, 'E4C>C4<AEA', 'Am'), (5, 'F2A4G4', 'F'),
      (5, 'G4E>C4DE4', 'C'), (5, 'D4<B>D4GA4', 'G'), (5, 'A4FAG4FE', 'F'), (5, 'D2G2', 'G')]
TB = [(5, 'EGB>E<BGEB', 'Em'), (5, 'EG>C<GECEG', 'C'), (5, 'DF#A>D<AF#DA', 'D'), (5, 'D#F#B>D#<BF#D#B', 'B'),
      (5, 'E>E<BGE>E<BG', 'Em'), (5, 'E>E<CGE>E<CG', 'C'), (5, 'D>D<AF#D>D<AF#', 'D'), (5, 'F#2B2', 'B')]


def midi(name):
    return 12 * (int(name[0]) + 1) + {'c': 0, 'd': 2, 'e': 4, 'f': 5, 'g': 7, 'a': 9, 'b': 11}[name[1]] + ('#' in name)


def lead(octave, text):
    """Sixteen steps of an MML bar whose default length is an eighth."""
    out = []
    i = 0
    while i < len(text):
        c = text[i]
        i += 1
        if c in '<>':
            octave += 1 if c == '>' else -1
            continue
        sharp = text[i:i + 1] == '#'
        i += sharp
        steps = 2
        if text[i:i + 1].isdigit():
            steps = 16 // int(text[i])
            i += 1
            if text[i:i + 1] == '.':
                steps = steps * 3 // 2
                i += 1
        out += [0 if c == 'R' else midi(f'{octave}{c.lower()}{"#" * sharp}')] + [255] * (steps - 1)
    assert len(out) == 16, (text, len(out))
    return out


def tunes():
    """Rows of a sixteenth: lead, bass, arpeggio. Eight bars of 16 rows each."""
    out = bytearray()
    for tune in (T1, T2, TB):
        for octave, melody, chord in tune:
            arp = [midi(n) for n in CHORDS[chord].split()]
            low = midi(BASS[chord])
            bass = [low, 0, low, 0, low + 12, 0, low, 0] * 2
            for step, note in enumerate(lead(octave, melody)):
                out += bytes((note, bass[step], arp[step % 4]))
    assert len(out) == 3 * 384 and all(n in (0, 255) or 12 <= n <= 107 for n in out)
    return bytes(out)


def level(amp):
    """The SSG volume, 3 dB a step, for an amplitude of the original of up to 127."""
    return max(0, min(15, round(15 + 20 * math.log10(max(amp, 1) / 127) / 3)))


def fields(n):
    return range(math.ceil(n * FIELDS / RATE))


def sweep(n, p, dp, amp):
    """A square wave whose half period begins at p samples and grows by dp every 64."""
    out = []
    for f in fields(n):
        i = f * RATE // FIELDS
        period = round(2 * max(2, p + dp * (i // 64)) * SSG / RATE)
        out += [level(amp * (n - i) / n), period & 255, period >> 8 & 15]
    return out + [255]


def siren(n, p1, p2, amp, times):
    out = []
    for f in list(fields(n)) * times:
        period = round(2 * (p1 if f * RATE // FIELDS < n / 2 else p2) * SSG / RATE)
        out += [level(amp), period & 255, period >> 8 & 15]
    return out + [255]


def rumble(n, hold, dh, amp):
    """Noise whose steps last hold samples, dh more every 256. The SSG goes down to 31 only."""
    out = []
    for f in fields(n):
        i = f * RATE // FIELDS
        out += [level(amp * (n - i) / n), min(31, 5 * (hold + dh * (i // 256)))]
    return out + [255]


def effects():
    """In the order of SOUND in sound.asm."""
    return [sweep(500, 5, 1, 26), sweep(200, 14, 0, 34), sweep(900, 9, -1, 70), sweep(2400, 14, -2, 80),
            sweep(5000, 30, -3, 70), sweep(8000, 10, 3, 110), siren(8000, 12, 8, 90, 3),
            rumble(2400, 3, 1, 100), rumble(7000, 2, 1, 125), rumble(12000, 1, 1, 127)]


def notes():
    """Block and F number for the MIDI notes 12 to 107, high byte first."""
    table = (617, 654, 693, 734, 778, 824, 873, 925, 980, 1038, 1100, 1165)
    return [b for n in range(96) for v in [table[n % 12] | n // 12 << 11] for b in (v >> 8, v & 255)]


def patches():
    """Registers and values: three FM voices and their volumes, then the SSG silent."""
    ratios = ((1, 1, 1, 1), (1, 2, 3, 4), (1, 1, 2, 3), (1, 3, 5, 7))
    out = [40, 0, 40, 1, 40, 2]
    for channel, voice, volume in ((0, 1, 112), (1, 3, 116), (2, 3, 102)):
        decay = 14 if voice & 2 else 0
        out += [176 + channel, 7]
        for op in range(4):
            at = 48 + channel + 4 * op
            for step, value in enumerate((ratios[voice][op], 127 - volume, 31, decay, decay, 15, 0)):
                out += [at + 16 * step, value]
    return out + [7, 0x1c, 8, 0, 9, 0, 10, 0, 255]


# tone, noise and mixer of the drums on SSG A, then the length of its envelope
KIT = [5, 0, 0x1c, 0x8b, 2, 0, 3, 0x15, 0x9c, 0, 0, 14, 0x15, 0xd5, 1, 0, 3, 0x15, 0x9c, 0]
