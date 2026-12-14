\ SPDX-License-Identifier: GPL-3.0-or-later
INCLUDE src/machine.fs
INCLUDE src/video.fs
ALSO Z80 ALSO PC8001 DEFINITIONS
VARIABLE CHECKS VARIABLE FAILURES
: CHECK { actual expected a n -- }
 1 CHECKS +! actual expected <> IF 1 FAILURES +! ." FAIL " a n TYPE
 ."  expected=" expected . ." actual=" actual . CR THEN ;
: SCENE ( -- )
 RESET-MACHINE 1 DISPLAY-ON ! 4 DMA-MODE ! $F000 DMA-REGS 4 CELLS + !
 78 CRT-PARAMS C! 24 CRT-PARAMS 1+ C! 7 CRT-PARAMS 2 + C! 0 CRT-PARAMS 3 + C!
 $40 CRT-PARAMS 4 + C! 1 PORTS $30 + C!
 RAM $F000 + 3000 ERASE
 $41 RAM $F000 + C! 0 RAM $F050 + C! $48 RAM $F051 + C!
 FONT-ROM 2048 ERASE PCG-RAM 2048 ERASE $80 PCG-RAM $41 8 * + C! ;
: TEST-VIDEO ( -- )
 SCENE RENDER
 PIXELS C@ 2 S" color red" CHECK PIXELS 1+ C@ 0 S" glyph empty bit" CHECK
 PIXELS 640 + C@ 0 S" glyph second raster" CHECK
 0 PORTS $30 + C! RENDER PIXELS C@ 2 S" 40 columns first pixel" CHECK
 PIXELS 1+ C@ 2 S" 40 columns doubled pixel" CHECK PIXELS 2 + C@ 0 S" doubled empty bit" CHECK
 SCENE $58 RAM $F051 + C! 1 RAM $F000 + C! RENDER
 PIXELS C@ 2 S" semigraphic top left" CHECK PIXELS 4 + C@ 0 S" semigraphic top right" CHECK
 PIXELS 640 + C@ 2 S" semigraphic doubled vertical" CHECK PIXELS 1280 + C@ 0 S" semigraphic next cell" CHECK
 SCENE 0 CRT-PARAMS 4 + C! 4 RAM $F051 + C! RENDER
 PIXELS C@ 0 S" reverse glyph foreground" CHECK PIXELS 1+ C@ 7 S" reverse glyph background" CHECK
 SCENE 0 CRT-PARAMS 4 + C! 1 RAM $F051 + C! RENDER PIXELS C@ 0 S" secret" CHECK
 SCENE $A5 0 PORT! 0 1 PORT! $10 2 PORT! 0 2 PORT!
 PCG-RAM 1024 + C@ $A5 S" PCG write falling edge" CHECK
 $5A FONT-ROM 1024 + C! $30 2 PORT! 0 2 PORT!
 PCG-RAM 1024 + C@ $5A S" PCG ROM copy" CHECK
 SCENE RENDER PIXELS C@ 2 S" enabled display before disabling" CHECK
 0 DISPLAY-ON ! RENDER PIXELS C@ 0 S" disabled display black" CHECK
 SCENE RENDER PIXELS C@ 2 S" enabled DMA before disabling" CHECK
 0 DMA-MODE ! RENDER PIXELS C@ 0 S" disabled DMA black" CHECK
 SCENE $21 $51 PORT! RENDER
 PIXELS C@ 0 S" global reverse foreground" CHECK PIXELS 1+ C@ 2 S" global reverse background" CHECK
 $81 $51 PORT! 1 $50 PORT! 0 $50 PORT! RENDER
 PIXELS C@ 0 S" cursor command preserves global reverse" CHECK
 $51 PORT@ 16 S" display on status" CHECK 0 $51 PORT! $51 PORT@ 0 S" display off status" CHECK
 SCENE $80 PCG-RAM $41 8 * 7 + + C!
 0 CRT-PARAMS 4 + C! $10 RAM $F051 + C! RENDER
 PIXELS 1+ C@ 7 S" upperline" CHECK
 $20 RAM $F051 + C! RENDER PIXELS 7 640 * + 1+ C@ 7 S" underline" CHECK
 SCENE 1 CURSOR-ON ! 0 CURSOR-X ! 0 CURSOR-Y !
 $60 CRT-PARAMS 2 + C! \ 1 raster, blinking block cursor
 RENDER PIXELS C@ 0 S" block cursor foreground XOR" CHECK
 PIXELS 1+ C@ 2 S" block cursor background XOR" CHECK
 16 FRAMES ! RENDER PIXELS C@ 2 S" cursor blink off" CHECK
 SCENE 2 CRT-PARAMS 4 + C! \ 3 monochrome attributes, nonzero first position
 2 RAM $F050 + C! 4 RAM $F051 + C!
 5 RAM $F052 + C! 1 RAM $F053 + C!
 80 RAM $F054 + C! 0 RAM $F055 + C!
 0 EXPAND-ATTRS ROW-ATTRS C@ 4 S" nonzero first position fills prefix" CHECK
 ROW-ATTRS 2 + C@ 1 S" nonzero first position next interval" CHECK
 SCENE $20 CRT-PARAMS 4 + C! ATTR-COUNT 0 S" no attributes mode" CHECK
 STRIDE 80 S" no attributes DMA stride" CHECK
 POWER 120 0 DO FRAME LOOP RENDER
 DEPTH 0 S" stack balanced" CHECK ;
TEST-VIDEO
CHECKS @ . ." checks, " FAILURES @ . ." failures" CR
: FINISH FAILURES @ IF -4699 THROW THEN BYE ; FINISH
