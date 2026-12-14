\ SPDX-License-Identifier: GPL-3.0-or-later
INCLUDE src/machine.fs
ALSO Z80 ALSO PC8001 DEFINITIONS
VARIABLE CHECKS VARIABLE FAILURES
: CHECK { actual expected a n -- }
 1 CHECKS +! actual expected <> IF 1 FAILURES +! ." FAIL: " a n TYPE
 ."  expected=" expected . ." actual=" actual . CR THEN ;
: FRAMES-RUN ( n -- ) 0 ?DO FRAME LOOP ;
: TEST-CORE ( -- )
 POWER
 $0000 READ BASIC-ROM C@ S" ROM mapped" CHECK
 $0000 MEMORY@ BASIC-ROM C@ S" display/debug reads use mapped program bus" CHECK
 $99 $0000 WRITE $0000 READ BASIC-ROM C@ S" BASIC ROM write protection" CHECK
 $99 $6000 WRITE $6000 READ 255 S" empty ROM socket" CHECK
 $5A $8000 WRITE $8000 READ $5A S" expansion area RAM" CHECK
 $A5 $FFFF WRITE $FFFF READ $A5 S" RAM top" CHECK
 2 3 KEY-DOWN 2 PORT@ $F7 S" keyboard active low" CHECK
 2 3 KEY-UP 2 PORT@ 255 S" key released" CHECK
 $AA $60 PORT! $80 $68 PORT! $BB $60 PORT!
 DMA-REGS @ $BBAA S" mode write preserves shared DMA first-last flip" CHECK
 120 FRAMES-RUN
 VRAM 62208 S" boot DMA address F300" CHECK
 ROWS 20 S" boot 20 rows" CHECK STRIDE 120 S" boot stride" CHECK
 VRAM MEMORY@ [CHAR] N S" N-BASIC boot banner" CHECK
 VRAM 2 + MEMORY@ [CHAR] E S" banner second letter in 40 columns" CHECK
 VRAM 360 + MEMORY@ [CHAR] O S" BASIC Ok prompt" CHECK
 VRAM 362 + MEMORY@ [CHAR] k S" BASIC Ok prompt second letter" CHECK
 $80 CRT-CMD! 1 CRT-DATA! 2 CRT-DATA! 3 CRT-DATA!
 CURSOR-X @ 1 S" cursor x" CHECK CURSOR-Y @ 2 S" cursor y" CHECK
 0 CRT-CMD! 8 0 DO I CRT-DATA! LOOP
 DEPTH 0 S" repeated extra CRTC data does not leak stack" CHECK ;
TEST-CORE
CHECKS @ . ." checks, " FAILURES @ . ." failures" CR
: FINISH ( -- ) FAILURES @ IF -4699 THROW THEN BYE ;
FINISH
