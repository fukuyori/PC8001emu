# SPDX-License-Identifier: GPL-3.0-or-later
"""Generate test-only PCM/FSK fixtures. The emulator runtime is Forth only."""
from __future__ import annotations

import argparse
import math
from pathlib import Path
import random
import struct

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / ".work"
PAYLOAD = b"WAV\x00\xff\x55\xaa"


def chunk(kind: bytes, data: bytes) -> bytes:
    return kind + struct.pack("<I", len(data)) + data + b"\0" * (len(data) & 1)


def wave_pcm(payload: bytes, *, rate=44100, bits=16, channels=1, baud=600,
             lead=1.0, dc=0, noise=0, invert=False, right_only=False,
             opposite=False, gap=False, metadata=False, speed=1.0,
             stop_bits=2, tail=True, trim_stop=0.0, interrupt=False) -> bytes:
    samples = bytearray()
    phase = 0.0
    elapsed = 0.0
    index = 0
    rng = random.Random(8001)

    def span(seconds: float, frequency: int | None):
        nonlocal phase, elapsed, index
        elapsed += seconds
        end = round(elapsed * rate)
        while index < end:
            value = 0 if frequency is None else round(11000 * math.sin(phase))
            if frequency is not None:
                phase = (phase + 2 * math.pi * frequency / rate) % (2 * math.pi)
            value += dc + rng.randint(-noise, noise)
            if invert:
                value = -value
            values = [value]
            if channels == 2:
                values = ([dc, value] if right_only else
                          [value, -value] if opposite else [value, value // 2])
            for item in values:
                item = min(32767, max(-32768, item))
                if bits == 8:
                    samples.append(min(255, max(0, item // 256 + 128)))
                else:
                    samples.extend(struct.pack("<h", item))
            index += 1

    span(0.2, None)
    span(lead, 2400)
    for number, byte in enumerate(payload):
        if gap and number == 3:
            span(0.15, None)
            span(0.4, 2400)
        for bit_index, bit in enumerate([0, *[(byte >> n) & 1 for n in range(8)], *([1] * stop_bits)]):
            span(1 / (baud * speed), (2400 if bit else 1200) * speed)
            if interrupt and number == 3 and bit_index == 4:
                span(0.1, None)
                span(0.4, 2400)
                break
    if trim_stop:
        cut = round(rate / baud * trim_stop) * channels * bits // 8
        del samples[-cut:]
    if tail:
        span(0.2, 2400)
        span(0.1, None)
    align = channels * bits // 8
    fmt = struct.pack("<HHIIHH", 1, channels, rate, rate * align, align, bits)
    content = b"WAVE"
    if metadata:
        content += chunk(b"JUNK", b"odd")
    content += chunk(b"fmt ", fmt)
    content += chunk(b"data", bytes(samples))
    return b"RIFF" + struct.pack("<I", len(content)) + content


def generate():
    OUT.mkdir(exist_ok=True)
    cases = {
        "wav-8-11025.wav": dict(rate=11025, bits=8, metadata=True),
        "wav-8-8000.wav": dict(rate=8000, bits=8),
        "wav-16-192000.wav": dict(rate=192000, bits=16),
        "wav-16-44100.wav": dict(rate=44100, bits=16, gap=True),
        "wav-1200-22050.wav": dict(rate=22050, bits=16, baud=1200),
        "wav-biased-noisy.wav": dict(rate=44100, bits=16, dc=3500, noise=700),
        "wav-stereo-right.wav": dict(rate=48000, bits=16, channels=2,
                                     right_only=True, dc=2500),
        "wav-stereo-inverted.wav": dict(rate=22050, bits=8, channels=2,
                                        opposite=True, invert=True),
        "wav-large.wav": dict(rate=48000, bits=16, channels=2, lead=60.0),
        "wav-speed-103.wav": dict(rate=44100, bits=16, speed=1.03),
        "wav-one-stop.wav": dict(rate=44100, bits=16, stop_bits=1),
        "wav-eof-8n1.wav": dict(rate=44100, bits=16, stop_bits=1, tail=False),
        "wav-eof-8n1-8000.wav": dict(rate=8000, bits=8, stop_bits=1, tail=False),
        "wav-eof-8n1-11025.wav": dict(rate=11025, bits=8, stop_bits=1, tail=False),
        "wav-eof-8n1-1200.wav": dict(rate=22050, bits=16, baud=1200, stop_bits=1, tail=False),
        "wav-eof-cut-stop.wav": dict(rate=44100, bits=16, stop_bits=1,
                                      tail=False, trim_stop=0.5),
        "wav-eof-cut-stop-8000.wav": dict(rate=8000, bits=8, stop_bits=1,
                                           tail=False, trim_stop=0.5),
        "wav-eof-cut-data.wav": dict(rate=44100, bits=16, stop_bits=1,
                                      tail=False, trim_stop=2.5),
        "wav-interrupted-frame.wav": dict(rate=44100, bits=16, interrupt=True),
    }
    for name, options in cases.items():
        (OUT / name).write_bytes(wave_pcm(PAYLOAD, **options))
    good = wave_pcm(PAYLOAD)
    (OUT / "wav-truncated.wav").write_bytes(good[:-1])
    bad_chunk = bytearray(good)
    struct.pack_into("<I", bad_chunk, 40, 0x7FFFFFFF)
    (OUT / "wav-bad-chunk.wav").write_bytes(bad_chunk)
    unsigned_chunk = bytearray(good)
    struct.pack_into("<I", unsigned_chunk, 40, 0xFFFFFFF8)
    (OUT / "wav-unsigned-chunk.wav").write_bytes(unsigned_chunk)
    bad_codec = bytearray(good)
    struct.pack_into("<H", bad_codec, 20, 3)
    (OUT / "wav-float.wav").write_bytes(bad_codec)
    bad_align = bytearray(good)
    struct.pack_into("<H", bad_align, 32, 1)
    (OUT / "wav-bad-align.wav").write_bytes(bad_align)
    bad_data = bytearray(good)
    struct.pack_into("<I", bad_data, 40, len(good) - 45)
    (OUT / "wav-bad-data-align.wav").write_bytes(bad_data)
    odd = bytearray(wave_pcm(PAYLOAD, metadata=True))
    del odd[23]
    struct.pack_into("<I", odd, 4, len(odd) - 8)
    (OUT / "wav-bad-pad.wav").write_bytes(odd)
    reordered = b"WAVE" + good[36:] + good[12:36]
    (OUT / "wav-data-first.wav").write_bytes(b"RIFF" + struct.pack("<I", len(reordered)) + reordered)
    (OUT / "wav-silence.wav").write_bytes(wave_pcm(b"", lead=0))
    saved = OUT / "tape-rom.cmt"
    if saved.exists():
        (OUT / "wav-rom.wav").write_bytes(wave_pcm(saved.read_bytes(), metadata=True))
    print(f"Generated {len(cases)} PCM fixtures and malformed WAV cases in {OUT}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--cmt", type=Path)
    parser.add_argument("--output", type=Path)
    args = parser.parse_args()
    if args.cmt:
        if not args.output:
            parser.error("--cmt requires --output")
        args.output.write_bytes(wave_pcm(args.cmt.read_bytes(), metadata=True))
        print(f"Encoded {args.cmt} as {args.output}")
    else:
        generate()


if __name__ == "__main__":
    main()
