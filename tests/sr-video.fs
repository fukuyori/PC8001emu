\ SPDX-License-Identifier: GPL-3.0-or-later
INCLUDE tests/sr-support.fs
: DOT ( x y -- color ) 640 * + PIXELS + C@ ;
: SCENE ( -- )
 SR-TEST-START
 1 DISPLAY-ON ! 4 DMA-MODE ! $F000 DMA-FRAME-BASE ! $F000 2 DMA-ADDRESS !
 78 CRT-PARAMS C! 24 CRT-PARAMS 1+ C! 7 CRT-PARAMS 2 + C!
 $40 CRT-PARAMS 4 + C! 1 $30 PORT!
 RAM $F000 + 3000 ERASE FONT-ROM 8192 ERASE PCG-RAM 2048 ERASE
 0 RAM $F050 + C! $48 RAM $F051 + C! 1 $53 PORT! ;
: TEST-COLOR ( -- )
 SCENE $19 $31 PORT!
 $55 GRAPHICS-RAM C! $33 GRAPHICS-RAM 16384 + C! $0F GRAPHICS-RAM 32768 + C!
 $01 GRAPHICS-RAM 15999 + C! RENDER
 8 0 DO I 0 DOT I S" 640 all color numbers" CHECK LOOP
 639 199 DOT 1 S" 640 last pixel" CHECK 638 199 DOT 0 S" 640 preceding pixel" CHECK
 3 $53 PORT! RENDER 7 0 DOT 0 S" 640 global graph mask" CHECK
 GRAPHICS-RAM C@ $55 S" graph mask retains memory" CHECK
 1 $53 PORT! $1D $31 PORT! RENDER
 8 0 DO I 2* 0 DOT I S" 320 page0 colors" CHECK I 2* 1+ 0 DOT I S" 320 double pixels" CHECK LOOP
 $FF GRAPHICS-RAM 8192 + C! $FF GRAPHICS-RAM 24576 + C!
 $FF GRAPHICS-RAM 40960 + C! RENDER
 0 0 DOT 7 S" page0 zero exposes page1" CHECK 2 0 DOT 1 S" page0 nonzero wins" CHECK
 $84 $33 PORT! RENDER 2 0 DOT 7 S" page1 priority" CHECK
 5 $53 PORT! RENDER 2 0 DOT 1 S" page1 masked" CHECK
 3 $53 PORT! RENDER 2 0 DOT 7 S" page0 masked" CHECK
 7 $53 PORT! RENDER 2 0 DOT 0 S" both pages masked" CHECK
 1 $53 PORT! $80 $33 PORT!
 $01 GRAPHICS-RAM 8192 7999 + + C! RENDER
 638 199 DOT 1 S" 320 page1 last pixel" CHECK 639 199 DOT 1 S" 320 page1 last doubled pixel" CHECK ;
: TEST-ATTRIBUTES ( -- )
 SCENE $09 $31 PORT! $80 GRAPHICS-RAM C! RENDER
 0 0 DOT 2 S" attribute red" CHECK 1 0 DOT 0 S" attribute black background" CHECK
 3 0 DO
  GRAPHICS-RAM 49152 ERASE $80 0 I SR-PLANE-ADDRESS C!
  1 $53 PORT! RENDER 0 0 DOT 2 S" each 640 plane contributes" CHECK
  1 2 I LSHIFT OR $53 PORT! RENDER 0 0 DOT 0 S" each 640 plane mask" CHECK
 LOOP
 $0D $31 PORT!
 6 0 DO
  GRAPHICS-RAM 49152 ERASE $80 I 3 / 8192 * I 3 MOD SR-PLANE-ADDRESS C!
  1 $53 PORT! RENDER 0 0 DOT 2 S" each 320 attribute page contributes" CHECK
  1 2 I LSHIFT OR $53 PORT! RENDER 0 0 DOT 0 S" each 320 attribute page mask" CHECK
 LOOP
 GRAPHICS-RAM 49152 ERASE 1 $53 PORT!
 $41 CRT-PARAMS 4 + C! 1 RAM $F052 + C! 4 RAM $F053 + C!
 RENDER 0 0 DOT 0 S" 320 left nonreverse" CHECK
 8 0 DOT 2 S" 320 right reverses clear bit once" CHECK
 0 $30 PORT! RENDER 8 0 DOT 0 S" 40 columns shares left attribute" CHECK
 1 $30 PORT! $FF GRAPHICS-RAM C! RENDER
 0 0 DOT 2 S" 320 left foreground" CHECK 8 0 DOT 0 S" 320 right reversed set bit once" CHECK
 $88 RAM $F053 + C! RENDER
 0 0 DOT 2 S" 320 left attribute color" CHECK 8 0 DOT 4 S" 320 right attribute color" CHECK
 127 $53 PORT! RENDER 0 0 DOT 0 S" all pages masked ignores reverse" CHECK ;
: TEST-COMPOSITE ( -- )
 SCENE $19 $31 PORT! 0 $53 PORT!
 $41 RAM $F000 + C! $80 PCG-RAM $41 8 * + C!
 $C0 GRAPHICS-RAM C! RENDER
 0 0 DOT 2 S" red text above blue graph" CHECK 1 0 DOT 1 S" empty glyph transparent" CHECK
 $08 RAM $F051 + C! RENDER 0 0 DOT 0 S" black text opaque" CHECK
 $88 $33 PORT! RENDER 0 0 DOT 1 S" graph above black text" CHECK
 0 GRAPHICS-RAM C! RENDER 0 0 DOT 0 S" graph zero exposes black text" CHECK
 $48 RAM $F051 + C! RENDER 0 0 DOT 2 S" graph zero exposes red text" CHECK
 6 $54 PORT! RENDER 0 0 DOT 2 S" palette zero does not change priority" CHECK
 1 0 DOT 6 S" palette zero colors background" CHECK
 $80 GRAPHICS-RAM C! 4 $55 PORT! RENDER
 0 0 DOT 4 S" graph palette programmable" CHECK
 $80 $33 PORT! RENDER 0 0 DOT 2 S" text palette remains fixed" CHECK
 1 $53 PORT! RENDER 0 0 DOT 4 S" hide text" CHECK
 $11 $31 PORT! RENDER 0 0 DOT 6 S" graph disabled" CHECK
 TEXT-COVERAGE @ 0 S" coverage restored" CHECK
 TEXT-REVERSE-COLOR @ 0 S" reverse-color restored" CHECK ;
: TEST-GLYPHS ( -- )
 SCENE FALSE PCG-ENABLED !
 FONT-ROM 2048 $11 FILL FONT-ROM 2048 + 2048 $22 FILL PCG-RAM 2048 $33 FILL
 $A0 0 FALSE GLYPH $11 S" katakana default" CHECK
 $90 $33 PORT!
 $9F 0 FALSE GLYPH $11 S" before hira range" CHECK
 $A0 0 FALSE GLYPH $22 S" hira lower boundary" CHECK
 $DF 7 FALSE GLYPH $22 S" hira upper boundary" CHECK
 $E0 0 FALSE GLYPH $11 S" after hira range" CHECK
 $A0 8 FALSE GLYPH 0 S" raster outside glyph" CHECK
 TRUE PCG-ENABLED ! $A0 0 FALSE GLYPH $22 S" hira with PCG enabled" CHECK
 $9F 0 FALSE GLYPH $33 S" neighboring PCG glyph retained" CHECK
 PCG-RAM $500 + C@ $33 S" kana switch leaves PCG memory intact" CHECK
 $A0 0 TRUE GLYPH 0 S" semigraphics independent of kana" CHECK
 $80 $33 PORT! $A0 0 FALSE GLYPH $33 S" katakana restores PCG glyph" CHECK
 MODEL-MK2 MODE-N80 MODEL! $90 PORTS $33 + C!
 $A0 0 FALSE GLYPH $33 S" mkII glyph independent of SR latch" CHECK
 MODEL-SR MODE-SR MODEL! SR-TEST-RESET ;
: TEST-COMPATIBILITY ( -- )
 SCENE $F8 $31 PORT! 0 $33 PORT! $1B GRAPHICS-RAM C! RENDER
 0 0 DOT 0 S" compatibility value0" CHECK 2 0 DOT 2 S" compatibility value1" CHECK
 4 0 DOT 4 S" compatibility value2" CHECK 6 0 DOT 7 S" compatibility value3" CHECK ;
: FAIL-GLYPH ( character raster semi -- pattern ) DROP 2DROP -4698 THROW ;
: TEST-EXCEPTION ( -- )
 SCENE 0 $53 PORT! ['] FAIL-GLYPH IS GLYPH
 ['] RENDER CATCH ['] SR-GLYPH IS GLYPH -4698 S" render error propagated" CHECK
 TEXT-COVERAGE @ 0 S" exception restores coverage" CHECK
 TEXT-REVERSE-COLOR @ 0 S" exception restores reverse color" CHECK ;
CREATE CACHED-FRAME 128000 ALLOT
: CHECK-REDRAW ( -- )
 RENDER PIXELS CACHED-FRAME 128000 MOVE
 SR-INVALIDATE RENDER
 PIXELS 128000 CACHED-FRAME 128000 COMPARE 0 S" cached and full redraw match" CHECK ;
: TEST-TEXT-CACHE ( -- )
 SCENE $1D $31 PORT! 0 $53 PORT! TRUE PCG-ENABLED !
 $41 RAM $F000 + C! $AA PCG-RAM $41 8 * + C!
 CHECK-REDRAW SR-TEXT-VALID @ TRUE S" physical text cached" CHECK
 SR-TEXT-CHANGED? FALSE S" unchanged text reusable" CHECK
 $FF GRAPHICS-RAM C! CHECK-REDRAW
 $C0 $33 PORT! $80 $35 PORT! 1 $34 PORT! $FF $8001 WRITE CHECK-REDRAW
 $84 $33 PORT! CHECK-REDRAW 7 $54 PORT! CHECK-REDRAW
 $55 PCG-RAM $41 8 * + C! CHECK-REDRAW
 $42 RAM $F000 + C! CHECK-REDRAW $41 RAM $F000 + C! CHECK-REDRAW
 $88 RAM $F051 + C! CHECK-REDRAW
 FALSE PCG-ENABLED ! CHECK-REDRAW $F0 FONT-ROM $41 8 * + C! CHECK-REDRAW
 TRUE CURSOR-ON ! 0 CURSOR-X ! 0 CURSOR-Y ! CHECK-REDRAW
 $27 CRT-PARAMS 2 + C! 0 FRAMES ! CHECK-REDRAW 16 FRAMES ! CHECK-REDRAW
 TRUE DISPLAY-REVERSE ! CHECK-REDRAW
 0 DMA-MODE ! CHECK-REDRAW 4 DMA-MODE ! CHECK-REDRAW
 $0D $31 PORT! CHECK-REDRAW 0 $30 PORT! CHECK-REDRAW
 MK2-RENDER SR-TEXT-VALID @ FALSE S" mkII invalidates shared text" CHECK CHECK-REDRAW
 $FFF0 DMA-FRAME-BASE ! CHECK-REDRAW
 SR-TEXT-VALID @ FALSE S" wrapped DMA draws without reuse" CHECK ;
TEST-COLOR TEST-ATTRIBUTES TEST-COMPOSITE TEST-GLYPHS TEST-COMPATIBILITY TEST-TEXT-CACHE TEST-EXCEPTION FINISH BYE
