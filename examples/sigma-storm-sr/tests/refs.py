"""Finds references into a range of the SR image from outside it: refs.py 8BE6 9130 ..."""
import sys
from pathlib import Path
REPO=Path(__file__).resolve().parents[3]
HERE=Path(__file__).resolve().parent
SYSTEM=REPO/'roms/forth-sigma'      # FORTH SIGMA SR itself, never changed
OUT=REPO/'roms/sigma-storm-sr'      # everything made from it; not for distribution
sys.path.insert(0,str(SYSTEM))
import sys
b=0x8888;m=bytes(b)+(SYSTEM/'FORTH-SIGMA-SR-CORE.bin').read_bytes()
ops={0xc3,0xcd,0x21,0x11,0x01,0x22,0x2a,0x3a,0x32}|{0xc2+8*i for i in range(8)}|{0xc4+8*i for i in range(8)}
a=[int(x,16) for x in sys.argv[1:]]
for lo,hi in zip(a[::2],a[1::2]):
    r=[]
    for p in range(b,len(m)-2):
        if lo<=p<hi:continue
        v=m[p+1]|m[p+2]<<8
        if m[p] in ops and lo<=v<hi:r.append(f'{p:04X}->{v:04X}')
        if m[p] in(0x10,0x18,0x20,0x28,0x30,0x38):
            t=p+2+((m[p+1]^128)-128)
            if lo<=t<hi and p+1<lo+0 or lo<=t<hi and p>=hi:r.append(f'{p:04X}~{t:04X}')
    print(f'{lo:04X}-{hi:04X} {hi-lo} bytes:',' '.join(r))
