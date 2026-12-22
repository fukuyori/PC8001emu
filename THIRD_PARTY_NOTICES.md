# Third-party notices

## Forth Sigma

`vendor/sigma/bus.fs`, `vendor/sigma/cpu.fs`, and `tests/cpu.fs` come from
<https://github.com/fukuyori/ForthSigma>, local checkout
`D:\home\source\zig\forthz`, revision
`275b87a093d45bf54ea132588363ce8d55e8ec83` (version 0.15.2).
The bus is unmodified. The CPU has a local `MEMORY-WAIT-XT` extension for
M1/read/write cycles and repeated HALT fetches; it defaults to zero wait.
It also supports the IM0 NOP interrupt acknowledge used by PC-80S31.
The local `INT-ACKNOWLEDGE` hook lets the selected board supply an IM2 vector
and consume an interrupt request; its default is a no-op.
The test include path is changed and regression cases are extended.
Details: [docs/wait.md](docs/wait.md), [docs/disk-rom.md](docs/disk-rom.md).
Copyright (c) 2026 fukuyori. MIT license: [vendor/sigma/LICENSE](vendor/sigma/LICENSE).

## PC8001FabGL

The Forth peripheral implementations are developed with reference to/adapted
from the PC8001FabGL device implementations by Basara767676 (Copyright 2022),
revision `8e3c59d81474a459cf4573953ab09503b1a5eae2`:
<https://github.com/basara767676/PC8001FabGL>.
In particular: `pd3301.cpp`, `pd8257.cpp`, `pcg8100.cpp`, `dr320.cpp`,
`pc80s31.cpp`, `i8255.cpp`, `pd765c.cpp`, `d88.cpp`, and the expansion-RAM mapping
in `pc80vm.cpp`.
GPL version 3 or later. This project's original/derived Forth code is distributed
under GPL-3.0-or-later; the license text is in [LICENSE](LICENSE).
No FabGL or Arduino runtime is required by this Forth implementation.

## MAME

Hardware map, keyboard matrix and ROM identity cross-checks:
<https://github.com/mamedev/mame/blob/master/src/mame/nec/pc8001.cpp>
and <https://github.com/mamedev/mame/blob/master/src/mame/nec/pc88_kbd.cpp>.
MAME's source files identify their BSD-3-Clause license and respective authors.
Keyboard matrix facts are represented as Forth data, without MAME runtime code.
WAV cassette tone/baud behavior was cross-checked against `pc8001.cpp`;
the streaming PCM/FSK demodulator is independently implemented in Forth.

The RTC implementation is adapted with reference to MAME's `upd1990a.cpp`
(Curt Coder, hap). The 8257 DMA register/state model is checked against
MAME's `i8257.cpp` (Curt Coder, Carl). Both files are BSD-3-Clause.
The retained license notice follows:

Copyright (c) Curt Coder, hap, Carl, Angelo Salese. All rights reserved.

Redistribution and use in source and binary forms, with or without
modification, are permitted provided that the following conditions are met:

1. Redistributions of source code must retain the above copyright notice,
   this list of conditions and the following disclaimer.
2. Redistributions in binary form must reproduce the above copyright notice,
   this list of conditions and the following disclaimer in the documentation
   and/or other materials provided with the distribution.
3. Neither the name of the copyright holder nor the names of its contributors
   may be used to endorse or promote products derived from this software
   without specific prior written permission.

THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS "AS IS"
AND ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE
IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR PURPOSE
ARE DISCLAIMED. IN NO EVENT SHALL THE COPYRIGHT HOLDER OR CONTRIBUTORS BE
LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL, SPECIAL, EXEMPLARY, OR
CONSEQUENTIAL DAMAGES (INCLUDING, BUT NOT LIMITED TO, PROCUREMENT OF
SUBSTITUTE GOODS OR SERVICES; LOSS OF USE, DATA, OR PROFITS; OR BUSINESS
INTERRUPTION) HOWEVER CAUSED AND ON ANY THEORY OF LIABILITY, WHETHER IN
CONTRACT, STRICT LIABILITY, OR TORT (INCLUDING NEGLIGENCE OR OTHERWISE)
ARISING IN ANY WAY OUT OF THE USE OF THIS SOFTWARE, EVEN IF ADVISED OF THE
POSSIBILITY OF SUCH DAMAGE.

## CSCP behavior reference

The PC-8001 memory WAIT policy is independently encoded from an observed timing
table in Takeda Toshiya's Common Source Code Project, as documented in
[docs/wait.md](docs/wait.md). CSCP's GPLv2 source is not copied or translated
into this project. The policy is a reference-implementation model; its exact
agreement with PC-8001 hardware remains unverified.

The mkII memory/graphics and DMA behavior models are also independently encoded
from documented hardware layout and observable reference behavior, without copying
or translating CSCP code. Reference revisions, primary manuals and deliberate
differences are recorded in `docs/mk2-sr-spec.md`, `docs/mk2-memory.md`, and
`docs/mk2-video.md`. The initial-machine DMA path is retained; the mkII path uses
physical main RAM for DMA and text display according to the selected model.

## Reusable YM2203 core

`vendor/ym2203/*.fs` (16 files) are copied without modification from
<https://github.com/fukuyori/FM7emu/tree/e104ca867fa3ae4a60b660d937f16517084a16cf/src/audio>.
The reusable components originated in `fukuyori/PC8801emu` (MIT, copyright 2026
fukuyori) and include derived ymfm components (BSD-3-Clause, copyright 2021
Aaron Giles), based on ymfm revision `7c14828549bcfc0fde5347aa32518eb25386d68b`.
Original notices remain in each source file. Complete license texts are retained
in `vendor/ym2203/LICENSE-MIT.txt` and `vendor/ym2203/LICENSE-BSD-3-Clause.txt`.
The import revision, dependency closure and SHA-256 manifest are recorded in
`vendor/ym2203/README.md`. No FM-7 machine implementation or ROM is included.

`src/sr-opn.fs` adapts the event scheduling and PCM glue from FM7emu's
`src/fm-card.fs` and `src/synth.fs` at the same revision (MIT, copyright 2026
fukuyori). Its SSG mixing arithmetic derives from ymfm under BSD-3-Clause;
the BSD notice is retained in the adapter. The adapter is identified as
`MIT AND BSD-3-Clause` and uses the complete license texts listed above.

## Native YM2203 adapter and runtime

`src/sr-opn-native.fs` is the MIT-licensed adapter to Sigma's native ymfm API;
the complete MIT text is included in
`vendor/ym2203/LICENSE-MIT.txt`. The machine connection in `src/sr-audio.fs`
is GPL-3.0-or-later. The native ymfm code is linked into the supplied Sigma
runtime, rather than copied into this Forth adapter. Sigma's accompanying
`THIRD_PARTY_NOTICES.md`, including Aaron Giles's full BSD-3-Clause notice,
is retained in the distribution at `licenses/sigma/THIRD_PARTY_NOTICES.md`.

## ROM and media images

ROMs and user-supplied tape/disk software are not covered by the above licenses.
`/roms/` is excluded from Git and must not be bundled in build/install artifacts.
