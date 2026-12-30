# SPDX-License-Identifier: GPL-3.0-or-later
"""Run instrumented copies of the SR tests without changing the acceptance tests."""
import argparse
from pathlib import Path
import subprocess


def replace(source, old, new):
    if source.count(old) != 1:
        raise ValueError(f"Expected one instrumentation site: {old}")
    return source.replace(old, new)


def timed(word, counter):
    return f"UTIME DROP >R {word} UTIME DROP R> - {counter} +!"


def profile(folder, window):
    def copy(name, source):
        path = folder / name
        path.write_text(source, encoding="utf-8")
        return path.as_posix()

    def read(path):
        return Path(path).read_text(encoding="utf-8")

    if window:
        test = read("tests/sr-native-window.fs")
        host = read("src/host.fs")
        counters = ["P-ROWS", "P-INDEX", "P-SHOW", "P-SEND", "P-PACE"]
        # Include the emulated frame, redraw and queue depth before supplying PCM.
        host = replace(host, "FRAME FAST-UPDATE",
                       '." tick " HOST-FRAMES @ . HOST-PCM-QUEUED . '
                       'UTIME DROP >R FRAME UTIME DROP R> - . FAST-UPDATE')
        host = replace(host, "ELSE RENDER HOST-SEND-SOUND", 'ELSE '
                       'UTIME DROP >R RENDER UTIME DROP R> - . HOST-PCM-QUEUED . '
                       'HOST-PCM @ PCM-UNDERRUNS THROW . CR HOST-SEND-SOUND')
        host = replace(host, " 200 0 DO PIXELS", " UTIME DROP >R 200 0 DO PIXELS")
        host = replace(host, " DISPLAY-PIXELS 640 400 PALETTE 0 0 -1 GFX-INDEXED SHOW",
                       " UTIME DROP R> - P-ROWS +!\n " +
                       timed("DISPLAY-PIXELS 640 400 PALETTE 0 0 -1 GFX-INDEXED", "P-INDEX")
                       + " " + timed("SHOW", "P-SHOW"))
        host = replace(host, "HOST-SEND-SOUND 1 HOST-FRAMES +! HOST-PACE",
                       timed("HOST-SEND-SOUND", "P-SEND") + " 1 HOST-FRAMES +! " +
                       timed("HOST-PACE", "P-PACE"))
        test = replace(test, "INCLUDE src/host.fs", "INCLUDE " + copy("host.fs", host))
        start, end = "WINDOW-FRAMES SHOWN-BASE !", 'HOST-LOOP ." SR native mode=" CURRENT-MODE @ . CR'
    else:
        test = read("tests/sr-audio-rom.fs")
        counters = ["P-FRAME", "P-RENDER", "P-SYNC", "P-SCAN"]
        audio = replace(read("src/sr-audio.fs"), ": SR-AUDIO-SYNC ( -- )", ": P-RAW-SYNC ( -- )")
        audio = replace(audio, ": SR-AUDIO-RESET ", ": SR-AUDIO-SYNC " +
                        timed("P-RAW-SYNC", "P-SYNC") + " ;\n: SR-AUDIO-RESET ")
        test = replace(test, "INCLUDE src/sr-audio.fs", "INCLUDE " + copy("audio.fs", audio))
        test = replace(test, "count PCM-FRAMES +!", "UTIME DROP >R count PCM-FRAMES +!")
        test = replace(test, "LOOP SOUND-DROP", "LOOP UTIME DROP R> - P-SCAN +! SOUND-DROP")
        test = replace(test, "300 0 DO FRAME RENDER LOOP",
                       '." ports 31/33/53/palette (decimal) " $31 SR-REG@ . $33 SR-REG@ . '
                       '$53 SR-REG@ . 8 0 DO $54 I + SR-REG@ . LOOP CR\n 300 0 DO ' +
                       timed("FRAME", "P-FRAME") + " " + timed("RENDER", "P-RENDER") + " LOOP")
        start, end = "CYCLES @ START-CYCLES !", "UTIME DROP START-US @ - { elapsed }"
        # Only the original test measures realtime. Preserve all functional checks.
        test = replace(test, 'elapsed guest-us < TRUE S" SR CPU render and native audio sustain realtime" CHECK', '')

    test = replace(test, start, " ".join(f"0 {c} !" for c in counters) + "\n " + start)
    test = replace(test, end, end + "\n " + " ".join(f'." {c}=" {c} @ .' for c in counters) + " CR")
    return copy("profile.fs", "".join(f"VARIABLE {c}\n" for c in counters) + test)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--window", action="store_true", help="open four native windows with audio")
    parser.add_argument("--sigma", default="sigma")
    args = parser.parse_args()
    folder = Path(".work/profile-sr")
    folder.mkdir(parents=True, exist_ok=True)
    subprocess.run([args.sigma, profile(folder, args.window)], check=True)
