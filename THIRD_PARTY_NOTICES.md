# Third-party notices

## Forth Sigma

`vendor/sigma/bus.fs`, `vendor/sigma/cpu.fs`, and `tests/cpu.fs` come from
<https://github.com/fukuyori/ForthSigma>, local checkout
`D:\home\source\zig\forthz`, revision
`275b87a093d45bf54ea132588363ce8d55e8ec83` (version 0.15.2).
The CPU and bus files are unmodified. The test include path is changed.
Copyright (c) 2026 fukuyori. MIT license: [vendor/sigma/LICENSE](vendor/sigma/LICENSE).

## PC8001FabGL

The Forth peripheral implementations are developed with reference to/adapted
from the PC8001FabGL device implementations by Basara767676 (Copyright 2022),
revision `8e3c59d81474a459cf4573953ab09503b1a5eae2`:
<https://github.com/basara767676/PC8001FabGL>.
In particular: `pd3301.cpp`, `pd8257.cpp`, `pcg8100.cpp`, `dr320.cpp`,
`pc80s31.cpp`, `i8255.cpp`, `pd765c.cpp`, and `d88.cpp`.
GPL version 3 or later. This project's original/derived Forth code is distributed
under GPL-3.0-or-later; the license text is in [LICENSE](LICENSE).
No FabGL or Arduino runtime is required by this Forth implementation.

## MAME

Hardware map, keyboard matrix and ROM identity cross-checks:
<https://github.com/mamedev/mame/blob/master/src/mame/nec/pc8001.cpp>
and <https://github.com/mamedev/mame/blob/master/src/mame/nec/pc88_kbd.cpp>.
MAME's source files identify their BSD-3-Clause license and respective authors.
Keyboard matrix facts are represented as Forth data, without MAME runtime code.

## ROM and media images

ROMs and user-supplied tape/disk software are not covered by the above licenses.
`/roms/` is excluded from Git and must not be bundled in build/install artifacts.
