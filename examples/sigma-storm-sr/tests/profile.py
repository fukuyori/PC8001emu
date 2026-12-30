"""Shares of the time by the nearest label below each sampled address: python profile.py LOG [how many]"""
import bisect, json, re, sys
from collections import Counter
from pathlib import Path
OUT = Path(__file__).resolve().parents[3] / 'roms/sigma-storm-sr'
names = {v: k for k, v in json.loads((OUT / 'storm.sym').read_text()).items() if v}
image = (OUT / 'storm.bin').read_bytes()
word = lambda a: int.from_bytes(image[a - 0x8888:a - 0x8886], 'little')
head = word(0x8899)
while head != 0xffff:
    at = head - 0x8888
    names[head] = 'forth ' + image[at + 1:at + 6].rstrip(b'\0').decode()
    head = word(head + 6)
at = sorted(names)
count = Counter()
for a, n in re.findall(r'PC (\d+) (\d+)', Path(sys.argv[1]).read_text(errors='ignore')):
    i = bisect.bisect(at, int(a)) - 1
    count[names[at[i]] if i >= 0 else '?'] += int(n)
total = sum(count.values())
print(', '.join(f'{k} {100 * v / total:.1f}%' for k, v in count.most_common(int(sys.argv[2]) if len(sys.argv) > 2 else 45)))
