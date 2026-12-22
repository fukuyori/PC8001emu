\ SPDX-License-Identifier: GPL-3.0-or-later
\ Independently implements the approved SR pixel/port model.
\ See docs/sr-implementation-design.md; no reference implementation code imported.
ALSO Z80 ALSO PC8001 DEFINITIONS DECIMAL
CREATE SR-GRAPH-PIXELS 640 200 * ALLOT
CREATE SR-COLOR-FIRST 8 ALLOT CREATE SR-COLOR-SECOND 8 ALLOT
CREATE SR-COLOR-ZERO 8 ALLOT SR-COLOR-ZERO 8 ERASE
: SR-GLYPH { character raster semi -- pattern }
 MODEL-ID @ MODEL-SR = $33 SR-REG@ 16 AND 0<> AND
 character $A0 $E0 WITHIN AND semi 0= AND raster 8 < AND IF
  FONT-ROM $800 + character 8 * + raster + C@
 ELSE character raster semi DEFAULT-GLYPH THEN ;
' SR-GLYPH IS GLYPH
: SR-NARROW? ( -- flag ) $31 SR-REG@ 4 AND 0<> ;
: SR-COLOR? ( -- flag ) $31 SR-REG@ 16 AND 0<> ;
: SR-EXPAND-COLOR { offset dest | blue red green -- }
 0 1 offset 0 SR-PLANE-ADDRESS C@ MK2-BIT-LINE TO blue
 0 2 offset 1 SR-PLANE-ADDRESS C@ MK2-BIT-LINE TO red
 0 4 offset 2 SR-PLANE-ADDRESS C@ MK2-BIT-LINE TO green
 8 1 CELLS / 0 DO
  blue I CELLS + @ red I CELLS + @ OR green I CELLS + @ OR dest I CELLS + !
 LOOP ;
: SR-COLOR-ROW { y | offset dest front back -- }
 SR-NARROW? IF
  $53 SR-REG@ 2 AND IF SR-COLOR-ZERO ELSE SR-COLOR-FIRST THEN TO front
  $53 SR-REG@ 4 AND IF SR-COLOR-ZERO ELSE SR-COLOR-SECOND THEN TO back
  $33 SR-REG@ 4 AND IF front back TO front TO back THEN
  40 0 DO
   y 40 * I + TO offset SR-GRAPH-PIXELS y 640 * + I 16 * + TO dest
   offset SR-COLOR-FIRST SR-EXPAND-COLOR offset 8192 + SR-COLOR-SECOND SR-EXPAND-COLOR
   8 0 DO
    front I + C@ DUP 0= IF DROP back I + C@ THEN
    DUP dest I 2* + C! dest I 2* 1+ + C!
   LOOP
  LOOP
 ELSE
  $53 SR-REG@ 2 AND 0= IF
   80 0 DO y 80 * I + SR-GRAPH-PIXELS y 640 * + I 8 * + SR-EXPAND-COLOR LOOP
  THEN
 THEN ;
: SR-ATTRIBUTE-BYTE { offset | pattern pages -- byte }
 0 TO pattern SR-NARROW? IF 6 ELSE 3 THEN TO pages
 pages 0 DO
  $53 SR-REG@ 2 I LSHIFT AND 0= IF
   offset I 3 / 8192 * + I 3 MOD SR-PLANE-ADDRESS C@ pattern OR TO pattern
  THEN
 LOOP pattern ;
: SR-ATTRIBUTE-ROW { y | pattern cell dest left right -- }
 SR-NARROW? IF 40 ELSE 80 THEN 0 DO
  y RASTER-HEIGHT / 24 MIN 80 * TO cell
  SR-GRAPH-PIXELS y 640 * + TO dest
  SR-NARROW? IF
   I 2* +TO cell I 16 * +TO dest y 40 * I + SR-ATTRIBUTE-BYTE TO pattern
   pattern TO left pattern TO right
   MK2-CELL-REVERSE cell + C@ IF left $F0 XOR TO left THEN
   MK2-CELL-REVERSE cell 1+ + C@ IF right $0F XOR TO right THEN
   LINE16 MK2-CELL-COLOR cell + C@ 256 * left + 16 * + dest 8 MOVE
   LINE16 MK2-CELL-COLOR cell 1+ + C@ 256 * right + 16 * + 8 + dest 8 + 8 MOVE
  ELSE
   I +TO cell I 8 * +TO dest y 80 * I + SR-ATTRIBUTE-BYTE TO pattern
   MK2-CELL-REVERSE cell + C@ IF pattern 255 XOR TO pattern THEN
   0 MK2-CELL-COLOR cell + C@ pattern MK2-BIT-LINE dest 8 MOVE
  THEN
 LOOP ;
: SR-GRAPH-VISIBLE? ( -- flag )
 $31 SR-REG@ 8 AND 0= IF FALSE EXIT THEN
 SR-COLOR? IF SR-NARROW? IF 6 ELSE 2 THEN ELSE SR-NARROW? IF 126 ELSE 14 THEN THEN
 DUP $53 SR-REG@ AND <> ;
: SR-COMPOSITE { | graph text-visible graph-first -- }
 $53 SR-REG@ 1 AND 0= TO text-visible $33 SR-REG@ 8 AND TO graph-first
 \ Default palette and text-above-graphics can use the existing cell-wide mask.
 TRUE 8 0 DO $54 I + SR-REG@ 7 AND I = AND LOOP
 IF
  text-visible 0= graph-first 0= OR IF
   SR-GRAPH-PIXELS PIXELS 128000 MOVE
   text-visible IF MK2-COMPOSITE THEN EXIT
  THEN
 THEN
 128000 0 DO
  SR-GRAPH-PIXELS I + C@ TO graph
  text-visible MK2-TEXT-MASK I + C@ 0<> AND
  graph-first 0= graph 0= OR AND IF MK2-TEXT-PIXELS I + C@
  ELSE $54 graph + SR-REG@ 7 AND THEN PIXELS I + C!
 LOOP ;
: SR-RENDER ( -- )
 SR-COLOR? 0= IF MK2-ATTRIBUTES THEN
 $53 SR-REG@ 1 AND 0= IF
  TEXT-COVERAGE @ { old-mask } TEXT-REVERSE-COLOR @ { old-reverse }
  SR-COLOR? IF 0 ELSE 1 THEN TEXT-REVERSE-COLOR !
  MK2-TEXT-MASK 128000 ERASE MK2-TEXT-MASK TEXT-COVERAGE !
  ['] RENDER-TEXT CATCH old-mask TEXT-COVERAGE ! old-reverse TEXT-REVERSE-COLOR ! THROW
  PIXELS MK2-TEXT-PIXELS 128000 MOVE
 THEN
 SR-GRAPH-PIXELS 128000 ERASE
 SR-GRAPH-VISIBLE? IF
  SR-COLOR? IF 200 0 DO I SR-COLOR-ROW LOOP ELSE 200 0 DO I SR-ATTRIBUTE-ROW LOOP THEN
 THEN SR-COMPOSITE ;
: SR-MODEL-RENDER ( -- )
 MODEL-ID @ MODEL-SR = IF SR-ACTIVE? IF SR-RENDER ELSE MK2-RENDER THEN
 ELSE MODEL-RENDER THEN ;
' SR-MODEL-RENDER IS MACHINE-RENDER
PREVIOUS PREVIOUS DEFINITIONS
