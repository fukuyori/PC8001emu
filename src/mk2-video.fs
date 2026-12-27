\ SPDX-License-Identifier: GPL-3.0-or-later
\ mkII graphics: NEC User's Manual 12-7/8 and approved reference model.
\ Independently implemented from pixel layout and port behavior; see docs/mk2-video.md.
ALSO Z80 ALSO PC8001 DEFINITIONS DECIMAL
\ The SR renderer can reuse these buffers until another renderer writes them.
VARIABLE SR-TEXT-VALID
CREATE MK2-TEXT-MASK 640 200 * ALLOT
CREATE MK2-TEXT-PIXELS 640 200 * ALLOT
CREATE MK2-CELL-COLOR 80 25 * ALLOT
CREATE MK2-CELL-REVERSE 80 25 * ALLOT
CREATE MK2-BIT-LINES 8 8 * 256 * 8 * ALLOT
CREATE MK2-PAIR-LINES 8 2 * 256 * 8 * ALLOT
: MK2-BIT-LINE ( background foreground pattern -- address )
 >R SWAP 8 * + 256 * R> + 8 * MK2-BIT-LINES + ;
: MK2-PAIR-LINE ( background blue-bit pattern -- address )
 >R SWAP 2* + 256 * R> + 8 * MK2-PAIR-LINES + ;
: MK2-LINE-TABLES { | bg fg pattern dest value -- }
 8 0 DO I TO bg
  8 0 DO I TO fg
   256 0 DO I TO pattern bg fg pattern MK2-BIT-LINE TO dest
    8 0 DO pattern 128 I RSHIFT AND IF fg ELSE bg THEN dest I + C! LOOP
   LOOP
  LOOP
  2 0 DO I TO fg
   256 0 DO I TO pattern bg fg pattern MK2-PAIR-LINE TO dest
    8 0 DO pattern 6 I 6 AND - RSHIFT 3 AND TO value
     value 3 = IF bg ELSE value 2* fg OR THEN dest I + C! LOOP
   LOOP
  LOOP
 LOOP ;
MK2-LINE-TABLES
: MK2-BACKGROUND ( -- color ) PORTS $31 + C@ 5 RSHIFT 7 AND ;
: MK2-ATTRIBUTES { | attribute index -- }
 MK2-CELL-COLOR 2000 7 FILL MK2-CELL-REVERSE 2000 ERASE
 $E8 COLOR-ATTR ! 0 DECOR-ATTR !
 ROWS 0 DO I EXPAND-ATTRS
  CRT-WIDTH 0 DO
   ROW-ATTRS I + C@ TO attribute
   COLOR-MODE? attribute 8 AND AND IF attribute COLOR-ATTR ! ELSE attribute DECOR-ATTR ! THEN
   J 80 * I + TO index
   COLOR-MODE? IF COLOR-ATTR @ 5 RSHIFT 7 AND ELSE 7 THEN
   MK2-CELL-COLOR index + C!
   DECOR-ATTR @ 4 AND 0<> DISPLAY-REVERSE @ 0<> XOR MK2-CELL-REVERSE index + C!
   PORTS $30 + C@ 1 AND 0= I 1 AND AND IF
    MK2-CELL-COLOR index 1- + C@ MK2-CELL-COLOR index + C!
    MK2-CELL-REVERSE index 1- + C@ MK2-CELL-REVERSE index + C!
   THEN
  LOOP
 LOOP ;
: MK2-GRAPH-ROW { y | pattern cell line -- }
 80 0 DO
  GRAPHICS-RAM y 80 * + I + C@ TO pattern
  PORTS $31 + C@ 16 AND IF
   MK2-BACKGROUND PORTS $31 + C@ 2 RSHIFT 1 AND pattern MK2-PAIR-LINE TO line
  ELSE PORTS $31 + C@ 4 AND IF
   0 MK2-BACKGROUND pattern MK2-BIT-LINE TO line
  ELSE
   y RASTER-HEIGHT / 24 MIN 80 * I + TO cell
   MK2-CELL-REVERSE cell + C@ IF pattern 255 XOR TO pattern THEN
   MK2-BACKGROUND MK2-CELL-COLOR cell + C@ pattern MK2-BIT-LINE TO line
  THEN THEN
  line PIXELS y 640 * + I 8 * + 8 MOVE
 LOOP ;
: MK2-COMPOSITE { | offset mask -- }
 640 200 * 1 CELLS / 0 DO
  I CELLS TO offset MK2-TEXT-MASK offset + @ TO mask
  MK2-TEXT-PIXELS offset + @ mask AND
  PIXELS offset + @ mask INVERT AND OR PIXELS offset + !
 LOOP ;
: MK2-RENDER ( -- )
 FALSE SR-TEXT-VALID !
 MK2-ATTRIBUTES
 TEXT-COVERAGE @ { old-mask }
 TEXT-REVERSE-COLOR @ { old-reverse }
 PORTS $31 + C@ $1C AND 8 = IF MK2-BACKGROUND 1+ ELSE 0 THEN TEXT-REVERSE-COLOR !
 MK2-TEXT-MASK 640 200 * ERASE MK2-TEXT-MASK TEXT-COVERAGE !
 ['] RENDER-TEXT CATCH old-mask TEXT-COVERAGE ! old-reverse TEXT-REVERSE-COLOR ! THROW
 PIXELS MK2-TEXT-PIXELS 640 200 * MOVE
 PORTS $31 + C@ 8 AND PORTS $53 + C@ 2 AND 0= AND IF
  200 0 DO I MK2-GRAPH-ROW LOOP
 ELSE PIXELS 640 200 * MK2-BACKGROUND FILL THEN
 PORTS $53 + C@ 1 AND 0= IF
  MK2-COMPOSITE
 THEN ;
: MODEL-RENDER ( -- ) MODEL-ID @ MODEL-MK2 = IF MK2-RENDER ELSE RENDER-TEXT THEN ;
' MODEL-RENDER IS MACHINE-RENDER
TRUE MK2-VIDEO-READY !
PREVIOUS PREVIOUS DEFINITIONS
