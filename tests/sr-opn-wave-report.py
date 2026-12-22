"""Wrap self-authored comparison PCM in WAV and report objective differences."""
import array
import hashlib
import json
import math
from pathlib import Path
import sys
import wave


def samples(path, channels=1, frames=144000):
    data = path.read_bytes()
    pcm = array.array("h")
    pcm.frombytes(data)
    if sys.byteorder != "little":
        pcm.byteswap()
    if len(pcm) != frames * channels:
        raise ValueError(f"{path}: expected {frames} frames, {channels} channels")
    with wave.open(str(path.with_suffix(".wav")), "wb") as output:
        output.setparams((channels, 2, 48000, 0, "NONE", "not compressed"))
        output.writeframes(data)
    return pcm, hashlib.sha256(data).hexdigest()


def stats(pcm):
    return {
        "peak": max(abs(value) for value in pcm),
        "rms": round(math.sqrt(sum(value * value for value in pcm) / len(pcm)), 3),
        "mean": round(sum(pcm) / len(pcm), 3),
        "clipped": sum(value in (-32768, 32767) for value in pcm),
    }


def main():
    work = Path(__file__).resolve().parents[1] / ".work"
    reference, ref_hash = samples(work / "opn4-forth.pcm")
    native, native_hash = samples(work / "opn4-native.pcm")
    report = {"frames": len(native), "rate": 48000,
              "sha256": {"forth": ref_hash, "native": native_hash}, "segments": {}}
    for number, name in enumerate(("FM", "SSG", "mixed")):
        start = number * 48000
        a = reference[start:start + 48000]
        b = native[start:start + 48000]
        report["segments"][name] = {
            "forth": stats(a), "native": stats(b),
            "different_frames": sum(x != y for x, y in zip(a, b)),
            "difference_rms": round(math.sqrt(sum((x - y) ** 2 for x, y in zip(a, b)) / 48000), 3),
        }
    rhythm_path = work / "ym2608-rhythm.pcm"
    if rhythm_path.exists():
        rhythm, rhythm_hash = samples(rhythm_path, channels=2, frames=72000)
        report["ym2608_rhythm"] = {
            "frames": 72000, "channels": 2, "sha256": rhythm_hash, **stats(rhythm),
        }
    result = json.dumps(report, ensure_ascii=False, indent=2)
    (work / "opn4-wave-report.json").write_text(result + "\n", encoding="utf-8")
    print(result)


if __name__ == "__main__":
    main()
