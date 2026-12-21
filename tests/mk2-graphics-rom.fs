\ SPDX-License-Identifier: GPL-3.0-or-later
\ Execute N80-BASIC graphics commands on the user's unchanged ROM.
INCLUDE src/all.fs
REQUIRE-GRAPHICS
ALSO GRAPHICS ALSO Z80 ALSO PC8001 DEFINITIONS DECIMAL
VARIABLE CHECKS VARIABLE FAILURES
: CHECK { got expected a n -- }
 1 CHECKS +! got expected <> IF 1 FAILURES +! ." FAIL " a n TYPE ." got=" got . CR THEN ;
: CONSUME SOUND-TICK SOUND-DROP ; ' CONSUME IS SOUND-SYNC
: RUN-FRAMES ( n -- ) 0 ?DO FRAME LOOP ;
: COMMAND ( a n -- ) TYPE-LINE 240 RUN-FRAMES ;
: DOT ( x y -- color ) 640 * + PIXELS + C@ ;
: TEST-GRAPHICS ( -- )
 EXP-NONE EXPANSION! MODEL-MK2 MODE-N80 MODEL! POWER-DEVICES 120 RUN-FRAMES
 S" CMD SCREEN 2,0,7" COMMAND
 PORTS $31 + C@ $18 AND $18 S" BASIC enables 320 graphics" CHECK
 S" CMD COLOR 3,0" COMMAND S" CMD CLS 2" COMMAND
 S" CMD LINE (0,0)-(319,199),3" COMMAND
 S" CMD PSET (10,20),1" COMMAND
 S" OUT &H53,1" COMMAND
 GRAPHICS-RAM C@ $C0 AND $C0 S" LINE begins at upper left" CHECK
 GRAPHICS-RAM 15999 + C@ 3 AND 3 S" LINE reaches lower right" CHECK
 GRAPHICS-RAM 1602 + C@ 12 AND 4 S" PSET writes the requested 2-bit pixel" CHECK
 RENDER 0 0 DOT 7 S" LINE upper left renders white" CHECK
 639 199 DOT 7 S" LINE lower right renders white" CHECK
 20 20 DOT 2 S" PSET renders red at doubled horizontal position" CHECK
 21 20 DOT 2 S" 320 pixel expands to two dots" CHECK
 22 20 DOT 0 S" neighboring pixel remains black" CHECK
 S" CMD SCREEN 2,1,7" COMMAND RENDER
 20 20 DOT 7 S" hiding graphics displays selected background" CHECK
 GRAPHICS-RAM 1602 + C@ 12 AND 4 S" hidden graphics data retained" CHECK
 S" CMD SCREEN 2,0,7" COMMAND RENDER
 20 20 DOT 2 S" graphics display restored" CHECK
 640 200 GFX-INIT PIXELS 640 200 PALETTE 0 0 -1 GFX-INDEXED
 S" .work/mk2-n80-graphics.png" SAVE-PNG
 SOUND-DROPPED @ 0 S" generated audio consumed" CHECK ;
TEST-GRAPHICS DEPTH 0 S" data stack balanced" CHECK
: FINISH CHECKS @ . ." mkII graphics ROM checks, " FAILURES @ . ." failures" CR
 FAILURES @ IF -4699 THROW THEN ;
FINISH BYE
