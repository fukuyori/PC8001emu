\ SPDX-License-Identifier: GPL-3.0-or-later
\ uPD3301 text/attributes and PCG glyphs. See THIRD_PARTY_NOTICES.md.
ALSO Z80 ALSO PC8001 DEFINITIONS
CREATE PALETTE $000000 , $0000FF , $FF0000 , $FF00FF , $00FF00 , $00FFFF , $FFFF00 , $FFFFFF ,
CREATE ROW-ATTRS 80 ALLOT
CREATE LINE8 8 256 * 8 * ALLOT
CREATE LINE16 8 256 * 16 * ALLOT
CREATE COVERAGE8 256 8 * ALLOT
CREATE COVERAGE16 256 16 * ALLOT
VARIABLE COLOR-ATTR VARIABLE DECOR-ATTR
VARIABLE TEXT-COVERAGE
VARIABLE TEXT-REVERSE-COLOR
: PATTERN! { color pattern -- }
 color 256 * pattern + { index }
 8 0 DO pattern 128 I RSHIFT AND IF color ELSE 0 THEN
  DUP LINE8 index 8 * + I + C!
  DUP LINE16 index 16 * + I 2* + C!
  LINE16 index 16 * + I 2* 1+ + C! LOOP ;
: VIDEO-TABLES ( -- ) 8 0 DO 256 0 DO J I PATTERN! LOOP LOOP ;
VIDEO-TABLES
: COVERAGE-TABLES ( -- )
 256 0 DO 8 0 DO
  J 128 I RSHIFT AND 0<> 255 AND
  DUP COVERAGE8 J 8 * + I + C!
  DUP COVERAGE16 J 16 * + I 2* + C!
  COVERAGE16 J 16 * + I 2* 1+ + C!
 LOOP LOOP ;
COVERAGE-TABLES
: CRT-WIDTH ( -- n ) CRT-PARAMS C@ 127 AND 2 + 80 MIN ;
: COLOR-MODE? ( -- flag ) CRT-PARAMS 4 + C@ $E0 AND $40 = ;
: NO-ATTRS? ( -- flag ) CRT-PARAMS 4 + C@ $E0 AND $20 = ;
: BLINK-OFF? ( -- flag )
 CRT-PARAMS 1+ C@ 6 RSHIFT 1+ 16 * { period }
 FRAMES @ period / 1 AND 0<> ;
: EXPAND-ATTRS { row | base offset start finish value end -- }
 ROW-ATTRS 80 ERASE NO-ATTRS? IF EXIT THEN
 VRAM row STRIDE * + CRT-WIDTH + TO base
 base VIDEO-MEMORY@ IF
  base VIDEO-MEMORY@ 80 MIN TO end
  ROW-ATTRS end base 1+ VIDEO-MEMORY@ FILL 2 TO offset
 THEN
 ATTR-COUNT 2* offset - 0 MAX 0 ?DO
  base I + VIDEO-MEMORY@ 80 MIN TO start
  base I + offset + 1+ VIDEO-MEMORY@ TO value
  I 2 + ATTR-COUNT 2* < IF base I + 2 + VIDEO-MEMORY@ ELSE 80 THEN
  DUP 0= IF DROP 80 THEN 80 MIN TO finish
  finish start > IF ROW-ATTRS start + finish start - value FILL THEN
  finish 80 = IF LEAVE THEN
 2 +LOOP ;
: DEFAULT-GLYPH { character raster semi -- pattern }
 semi IF
  raster 2/ 3 AND { bit }
  character 1 bit LSHIFT AND IF $F0 ELSE 0 THEN
  character 16 bit LSHIFT AND IF $0F ELSE 0 THEN OR EXIT
 THEN
 raster 8 >= IF 0 EXIT THEN
 PCG-ENABLED @ IF PCG-RAM ELSE FONT-ROM THEN character 8 * + raster + C@ ;
DEFER GLYPH ' DEFAULT-GLYPH IS GLYPH
: CURSOR-HERE? { x row raster -- flag }
 CURSOR-ON @ 0= IF FALSE EXIT THEN
 row CURSOR-Y @ <> IF FALSE EXIT THEN
 PORTS $30 + C@ 1 AND IF x ELSE x -2 AND THEN CURSOR-X @ <> IF FALSE EXIT THEN
 CRT-PARAMS 2 + C@ 5 RSHIFT 3 AND { mode }
 mode 1 AND BLINK-OFF? AND IF FALSE EXIT THEN
 mode 2 AND IF TRUE ELSE raster RASTER-HEIGHT 1- = THEN ;
: CHARACTER-LINE { character raster x row | pattern decor color semi -- pattern color }
 COLOR-MODE? IF COLOR-ATTR @ 5 RSHIFT 7 AND TO color COLOR-ATTR @ 16 AND TO semi
 ELSE 7 TO color DECOR-ATTR @ 128 AND TO semi THEN
 DECOR-ATTR @ TO decor character raster semi GLYPH TO pattern
 decor 1 AND IF 0 TO pattern THEN
 x row raster CURSOR-HERE? IF pattern 255 XOR TO pattern
 ELSE decor 2 AND BLINK-OFF? AND IF 0 TO pattern THEN THEN
 raster 0= decor 16 AND AND IF 255 TO pattern THEN
 raster RASTER-HEIGHT 1- = decor 32 AND AND IF 255 TO pattern THEN
 decor 4 AND IF TEXT-REVERSE-COLOR @ IF TEXT-REVERSE-COLOR @ 1- TO color
  ELSE pattern 255 XOR TO pattern THEN THEN
 pattern color ;
: DRAW-CHAR { x row | character width decor color pattern y -- }
 PORTS $30 + C@ 1 AND IF 1 ELSE 2 THEN TO width
 VRAM row STRIDE * + x + VIDEO-MEMORY@ TO character
 RASTER-HEIGHT 0 DO
  row RASTER-HEIGHT * I + TO y y 200 < IF
   character I x row CHARACTER-LINE TO color TO pattern
   DISPLAY-REVERSE @ IF pattern 255 XOR TO pattern THEN
   TEXT-COVERAGE @ IF
    width 1 = IF COVERAGE8 pattern 8 * + ELSE COVERAGE16 pattern 16 * + THEN
    TEXT-COVERAGE @ y 640 * + x 8 * + width 8 * MOVE
   THEN
   color 256 * pattern +
   width 1 = IF 8 * LINE8 + ELSE 16 * LINE16 + THEN
   PIXELS y 640 * + x 8 * + width 8 * MOVE
  THEN
 LOOP ;
: RENDER-TEXT { | attribute -- }
 PIXELS 640 200 * ERASE DISPLAY-ON @ 0<> DMA-MODE @ 4 AND 0<> AND 0= IF EXIT THEN
 $E8 COLOR-ATTR ! 0 DECOR-ATTR !
 ROWS 0 DO I EXPAND-ATTRS
  CRT-WIDTH 0 DO
   ROW-ATTRS I + C@ TO attribute
   COLOR-MODE? attribute 8 AND AND IF attribute COLOR-ATTR ! ELSE attribute DECOR-ATTR ! THEN
   PORTS $30 + C@ 1 AND I 1 AND 0= OR IF I J DRAW-CHAR THEN
  LOOP
 LOOP ;
DEFER MACHINE-RENDER
' RENDER-TEXT IS MACHINE-RENDER
: RENDER ( -- ) MACHINE-RENDER ;
: TEXT-SCREEN ( -- )
 ROWS 0 DO CRT-WIDTH 0 DO
  PORTS $30 + C@ 1 AND I 1 AND 0= OR IF
   VRAM J STRIDE * + I + VIDEO-MEMORY@ DUP 32 127 WITHIN 0= IF DROP 32 THEN EMIT
  THEN LOOP CR LOOP ;
PREVIOUS PREVIOUS DEFINITIONS
