\ SPDX-License-Identifier: GPL-3.0-or-later
INCLUDE src/machine.fs
INCLUDE src/model.fs
INCLUDE src/video.fs
INCLUDE src/mk2-video.fs
ALSO Z80 ALSO PC8001 DEFINITIONS DECIMAL
VARIABLE CHECKS VARIABLE FAILURES
: CHECK { got expected a n -- }
 1 CHECKS +! got expected <> IF 1 FAILURES +! ." FAIL " a n TYPE ." got=" got . ." expected=" expected . CR THEN ;
: SCENE ( -- )
 MODEL-PC8001 MODE-N MODEL! RESET-MACHINE MODEL-MK2 MODE-N80 MODEL!
 GRAPHICS-RAM 49152 ERASE
 1 DISPLAY-ON ! 4 DMA-MODE ! $F000 DMA-REGS 4 CELLS + !
 78 CRT-PARAMS C! 24 CRT-PARAMS 1+ C! 7 CRT-PARAMS 2 + C!
 $40 CRT-PARAMS 4 + C! 1 PORTS $30 + C!
 RAM $F000 + 3000 ERASE FONT-ROM 8192 ERASE PCG-RAM 2048 ERASE
 $41 RAM $F000 + C! 0 RAM $F050 + C! $48 RAM $F051 + C!
 1 PORTS $53 + C! ;
: TEST-MONO ( -- )
 SCENE $EC PORTS $31 + C! $81 GRAPHICS-RAM C! $01 GRAPHICS-RAM 15999 + C!
 RENDER PIXELS C@ 7 S" mono foreground selected white" CHECK
 PIXELS 1+ C@ 0 S" mono background black" CHECK
 PIXELS 7 + C@ 7 S" mono low bit rightmost" CHECK
 PIXELS 8 + C@ 0 S" next byte independent" CHECK
 PIXELS 127999 + C@ 7 S" final visible bit" CHECK
 PIXELS 127998 + C@ 0 S" final byte preceding bit" CHECK
 $4C PORTS $31 + C! RENDER PIXELS C@ 2 S" mono foreground selected red" CHECK
 3 PORTS $53 + C! RENDER PIXELS C@ 2 S" graph mask leaves background color" CHECK ;
: TEST-FOUR ( -- )
 SCENE $F8 PORTS $31 + C! $1B GRAPHICS-RAM C! RENDER
 PIXELS C@ 0 S" four-color value0 black" CHECK
 PIXELS 2 + C@ 2 S" four-color value1 red" CHECK
 PIXELS 4 + C@ 4 S" four-color value2 green" CHECK
 PIXELS 6 + C@ 7 S" four-color value3 selected background" CHECK
 PIXELS 7 + C@ 7 S" four-color pixel doubled" CHECK
 $FC PORTS $31 + C! RENDER
 PIXELS C@ 1 S" alternate value0 blue" CHECK
 PIXELS 2 + C@ 3 S" alternate value1 magenta" CHECK
 PIXELS 4 + C@ 5 S" alternate value2 cyan" CHECK ;
: TEST-ATTR ( -- )
 SCENE $28 PORTS $31 + C! $80 GRAPHICS-RAM C! RENDER
 PIXELS C@ 2 S" attribute foreground red" CHECK
 PIXELS 1+ C@ 1 S" attribute background blue" CHECK
 $41 CRT-PARAMS 4 + C!
 2 RAM $F052 + C! 4 RAM $F053 + C! RENDER
 PIXELS 16 + C@ 2 S" reverse attribute turns clear graph bits on" CHECK
 PIXELS 15 + C@ 1 S" previous attribute unchanged" CHECK ;
: TEST-ATTR-TEXT ( -- )
 SCENE $28 PORTS $31 + C! 0 PORTS $53 + C! $41 CRT-PARAMS 4 + C!
 2 RAM $F052 + C! 4 RAM $F053 + C! $41 RAM $F002 + C!
 $80 PCG-RAM $41 8 * + C! RENDER
 PIXELS 16 + C@ 1 S" reversed attribute glyph uses background color" CHECK
 PIXELS 17 + C@ 2 S" reversed attribute glyph empty bit exposes reversed bitmap" CHECK
 TEXT-COVERAGE @ 0 S" coverage hook restored" CHECK
 TEXT-REVERSE-COLOR @ 0 S" reverse color hook restored" CHECK ;
: TEST-40-ATTRIBUTES ( -- )
 SCENE $28 PORTS $31 + C! $42 CRT-PARAMS 4 + C!
 1 RAM $F052 + C! $88 RAM $F053 + C!
 3 RAM $F054 + C! 4 RAM $F055 + C!
 GRAPHICS-RAM 5 $80 FILL RENDER
 PIXELS 8 + C@ 4 S" 80-column odd cell color boundary" CHECK
 PIXELS 24 + C@ 1 S" 80-column odd cell reverse boundary" CHECK
 PIXELS 25 + C@ 4 S" 80-column reversed empty bit" CHECK
 0 PORTS $30 + C! RENDER
 PIXELS 8 + C@ 2 S" 40-column odd cell holds even red attribute" CHECK
 PIXELS 16 + C@ 4 S" 40-column next pair receives green attribute" CHECK
 PIXELS 24 + C@ 4 S" 40-column odd cell holds even nonreverse attribute" CHECK
 PIXELS 25 + C@ 1 S" 40-column odd empty bit remains background" CHECK
 PIXELS 32 + C@ 1 S" 40-column next pair receives reverse" CHECK
 PIXELS 33 + C@ 4 S" 40-column reverse covers next pair" CHECK ;
: TEST-TEXT ( -- )
 SCENE $EC PORTS $31 + C! 0 PORTS $53 + C!
 $FF GRAPHICS-RAM C! $80 PCG-RAM $41 8 * + C! RENDER
 PIXELS C@ 2 S" text foreground overlays graph" CHECK
 PIXELS 1+ C@ 7 S" empty glyph preserves graph" CHECK
 $08 RAM $F051 + C! RENDER
 PIXELS C@ 0 S" black text remains opaque" CHECK
 PIXELS 1+ C@ 7 S" black text empty bit transparent" CHECK
 1 PORTS $53 + C! RENDER PIXELS C@ 7 S" text mask hides glyph" CHECK
 0 PORTS $31 + C! RENDER PIXELS C@ 0 S" graph disable" CHECK
 0 PORTS $53 + C! $48 RAM $F051 + C! RENDER PIXELS C@ 2 S" text-only mode" CHECK
 MODEL-PC8001 MODE-N MODEL! RENDER PIXELS C@ 2 S" initial model routes text" CHECK
 TEXT-COVERAGE @ 0 S" initial model coverage pointer stays zero" CHECK ;
: TEST-ALL TEST-MONO TEST-FOUR TEST-ATTR TEST-ATTR-TEXT TEST-40-ATTRIBUTES TEST-TEXT
 DEPTH 0 S" stack balance" CHECK
 CHECKS @ . ." mkII video checks, " FAILURES @ . ." failures" CR FAILURES @ IF -4699 THROW THEN ;
TEST-ALL BYE
