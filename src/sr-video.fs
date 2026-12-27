\ SPDX-License-Identifier: GPL-3.0-or-later
\ Independently implements the approved SR pixel/port model.
\ See docs/sr-implementation-design.md; no reference implementation code imported.
ALSO Z80 ALSO PC8001 DEFINITIONS DECIMAL
CREATE SR-GRAPH-PIXELS 640 200 * ALLOT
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
\ The front page wins wherever any of its three plane bits is set.
\ Combine eight pixels before using the existing doubled-pixel table.
: SR-320-COLOR { | front back blue red green mask dest -- }
 GRAPHICS-RAM TO front GRAPHICS-RAM 8192 + TO back
 $53 SR-REG@ 2 AND IF back TO front THEN
 $53 SR-REG@ 4 AND IF front TO back THEN
 $33 SR-REG@ 4 AND IF front back TO front TO back THEN
 SR-GRAPH-PIXELS TO dest
 8000 0 DO
  front C@ TO blue front 16384 + C@ TO red front 32768 + C@ TO green
  blue red OR green OR INVERT TO mask
  LINE16 4096 + back C@ mask AND blue OR 16 * + TO blue
  LINE16 8192 + back 16384 + C@ mask AND red OR 16 * + TO red
  LINE16 16384 + back 32768 + C@ mask AND green OR 16 * + TO green
  16 1 CELLS / 0 DO
   blue I CELLS + @ red I CELLS + @ OR green I CELLS + @ OR dest I CELLS + !
  LOOP
  1 +TO front 1 +TO back 16 +TO dest
 LOOP ;
: SR-COLOR-RENDER ( -- )
 SR-NARROW? IF SR-320-COLOR ELSE
  16000 0 DO I SR-GRAPH-PIXELS I 8 * + SR-EXPAND-COLOR LOOP
 THEN ;
\ Merge enabled bitplanes in packed form before expanding the attribute colors.
CREATE SR-ATTR-BITS 16000 ALLOT
: SR-ATTR-MERGE { size pages | source dest -- }
 SR-ATTR-BITS size ERASE
 pages 0 DO
  $53 SR-REG@ 2 I LSHIFT AND 0= IF
   I 3 / 8192 * I 3 MOD SR-PLANE-ADDRESS TO source
   SR-ATTR-BITS TO dest
   size 1 CELLS / 0 DO
    source @ dest @ OR dest !
    1 CELLS +TO source 1 CELLS +TO dest
   LOOP
  THEN
 LOOP ;
: SR-ATTRIBUTE-ROW { y | pattern cell dest left right -- }
 y RASTER-HEIGHT / 24 MIN 80 * TO cell
 SR-GRAPH-PIXELS y 640 * + TO dest
 SR-NARROW? IF
  40 0 DO
   SR-ATTR-BITS y 40 * + I + C@ TO pattern
   pattern TO left pattern TO right
   MK2-CELL-REVERSE cell + C@ IF left $F0 XOR TO left THEN
   MK2-CELL-REVERSE cell 1+ + C@ IF right $0F XOR TO right THEN
   LINE16 MK2-CELL-COLOR cell + C@ 256 * left + 16 * + dest 8 MOVE
   LINE16 MK2-CELL-COLOR cell 1+ + C@ 256 * right + 16 * + 8 + dest 8 + 8 MOVE
   2 +TO cell 16 +TO dest
  LOOP
 ELSE
  80 0 DO
   SR-ATTR-BITS y 80 * + I + C@ TO pattern
   MK2-CELL-REVERSE cell + C@ IF pattern 255 XOR TO pattern THEN
   LINE8 MK2-CELL-COLOR cell + C@ 256 * pattern + 8 * + dest 8 MOVE
   1 +TO cell 8 +TO dest
  LOOP
 THEN ;
: SR-ATTR-RENDER ( -- )
 SR-NARROW? IF 8000 6 ELSE 16000 3 THEN SR-ATTR-MERGE
 200 0 DO I SR-ATTRIBUTE-ROW LOOP ;
: SR-GRAPH-VISIBLE? ( -- flag )
 $31 SR-REG@ 8 AND 0= IF FALSE EXIT THEN
 SR-COLOR? IF SR-NARROW? IF 6 ELSE 2 THEN ELSE SR-NARROW? IF 126 ELSE 14 THEN THEN
 DUP $53 SR-REG@ AND <> ;
\ Both input bytes contain color indices 0..7. Only 64 pairs are reachable.
CREATE SR-PAIRS $708 CELLS ALLOT
: SR-MAP-PALETTE { | pair graph mapped -- }
 8 0 DO 8 0 DO
  J 8 LSHIFT I OR TO pair
  $54 J + SR-REG@ 7 AND 8 LSHIFT $54 I + SR-REG@ 7 AND OR
  SR-PAIRS pair CELLS + !
 LOOP LOOP
 128000 1 CELLS / 0 DO
  SR-GRAPH-PIXELS I CELLS + @ TO graph
  0 TO mapped
  1 CELLS 2/ 0 DO
   SR-PAIRS graph $707 AND CELLS + @ I 16 * LSHIFT mapped OR TO mapped
   graph 16 RSHIFT TO graph
  LOOP
  mapped PIXELS I CELLS + !
 LOOP ;
: SR-GRAPH-OVER-TEXT { | graph mask -- }
 128000 1 CELLS / 0 DO
  MK2-TEXT-MASK I CELLS + @ TO mask
  mask IF
   \ Test transparency before mapping. Spread each nonzero flag to its byte.
   SR-GRAPH-PIXELS I CELLS + @ TO graph
   graph graph 1 RSHIFT OR graph 2 RSHIFT OR $0101010101010101 AND
   255 * INVERT mask AND TO mask
   MK2-TEXT-PIXELS I CELLS + @ mask AND
   PIXELS I CELLS + @ mask INVERT AND OR PIXELS I CELLS + !
  THEN
 LOOP ;
: SR-COMPOSITE ( -- )
 TRUE 8 0 DO $54 I + SR-REG@ 7 AND I = AND LOOP
 IF SR-GRAPH-PIXELS PIXELS 128000 MOVE ELSE SR-MAP-PALETTE THEN
 $53 SR-REG@ 1 AND 0= IF
  $33 SR-REG@ 8 AND IF SR-GRAPH-OVER-TEXT ELSE MK2-COMPOSITE THEN
 THEN ;
\ Snapshot the text inputs only. Graphics, palette and priority still update every frame.
\ Fall back to drawing for custom memory/glyph words and wrapped DMA ranges.
CREATE SR-TEXT-STATE 12 CELLS ALLOT CREATE SR-LAST-STATE 12 CELLS ALLOT
CREATE SR-LAST-CRT 5 ALLOT CREATE SR-LAST-FONT 8192 ALLOT CREATE SR-LAST-PCG 2048 ALLOT
\ 25 rows of at most 129 character bytes and 40 attribute bytes.
CREATE SR-LAST-TEXT 4225 ALLOT
: SR-TEXT-STATE! ( -- )
 SR-TEXT-STATE
 DISPLAY-ON @ OVER ! CELL+ DMA-MODE @ OVER ! CELL+ DISPLAY-REVERSE @ OVER ! CELL+
 CURSOR-X @ OVER ! CELL+ CURSOR-Y @ OVER ! CELL+ CURSOR-ON @ OVER ! CELL+
 PCG-ENABLED @ OVER ! CELL+ BLINK-OFF? OVER ! CELL+
 $30 SR-REG@ OVER ! CELL+ SR-COLOR? OVER ! CELL+ $33 SR-REG@ 16 AND OVER ! CELL+
 VRAM SWAP ! ;
: SR-TEXT-CACHEABLE? ( -- flag )
 ACTION-OF VIDEO-MEMORY@ ['] PHYSICAL-RAM@ <>
 ACTION-OF GLYPH ['] SR-GLYPH <> OR IF FALSE EXIT THEN
 VRAM ROWS STRIDE * + 65536 <= ;
: SR-TEXT-CHANGED? ( -- flag )
 ROWS STRIDE * { size }
 SR-TEXT-STATE!
 SR-TEXT-VALID @ IF
  SR-TEXT-STATE 12 CELLS SR-LAST-STATE 12 CELLS COMPARE
  CRT-PARAMS 5 SR-LAST-CRT 5 COMPARE OR
  FONT-ROM 8192 SR-LAST-FONT 8192 COMPARE OR
  PCG-RAM 2048 SR-LAST-PCG 2048 COMPARE OR
  RAM VRAM + size SR-LAST-TEXT size COMPARE OR 0= IF FALSE EXIT THEN
 THEN
 SR-TEXT-STATE SR-LAST-STATE 12 CELLS MOVE
 CRT-PARAMS SR-LAST-CRT 5 MOVE FONT-ROM SR-LAST-FONT 8192 MOVE
 PCG-RAM SR-LAST-PCG 2048 MOVE RAM VRAM + SR-LAST-TEXT size MOVE
 TRUE ;
: SR-RENDER-TEXT ( -- )
 SR-TEXT-CACHEABLE? { cacheable }
 cacheable IF SR-TEXT-CHANGED? 0= IF EXIT THEN THEN
 FALSE SR-TEXT-VALID !
 TEXT-COVERAGE @ { old-mask } TEXT-REVERSE-COLOR @ { old-reverse }
 SR-COLOR? IF 0 ELSE 1 THEN TEXT-REVERSE-COLOR !
 MK2-TEXT-MASK 128000 ERASE MK2-TEXT-MASK TEXT-COVERAGE !
 ['] RENDER-TEXT CATCH old-mask TEXT-COVERAGE ! old-reverse TEXT-REVERSE-COLOR ! THROW
 PIXELS MK2-TEXT-PIXELS 128000 MOVE
 cacheable SR-TEXT-VALID ! ;
\ Color planes do not depend on text attributes. Compare the actual VRAM so
\ direct stores, ALU operations and transfers use the same invalidation rule.
CREATE SR-LAST-GRAPH 49152 ALLOT
VARIABLE SR-COLOR-KEY
: SR-INVALIDATE ( -- ) FALSE SR-TEXT-VALID ! 0 SR-COLOR-KEY ! ;
: SR-RENDER-GRAPH ( -- )
 SR-GRAPH-VISIBLE? 0= IF
  0 SR-COLOR-KEY ! SR-GRAPH-PIXELS 128000 ERASE EXIT
 THEN
 SR-COLOR? 0= IF 0 SR-COLOR-KEY ! SR-ATTR-RENDER EXIT THEN
 \ A visible color mode always has bit 4 set. Zero denotes an invalid key.
 $31 SR-REG@ $1C AND $53 SR-REG@ 6 AND 8 LSHIFT OR
 $33 SR-REG@ 4 AND 16 LSHIFT OR { key }
 key SR-COLOR-KEY @ = IF
  GRAPHICS-RAM 49152 SR-LAST-GRAPH 49152 COMPARE 0= IF EXIT THEN
 THEN
 0 SR-COLOR-KEY ! SR-COLOR-RENDER
 GRAPHICS-RAM SR-LAST-GRAPH 49152 MOVE key SR-COLOR-KEY ! ;
: SR-RENDER ( -- )
 SR-COLOR? 0= IF MK2-ATTRIBUTES THEN
 $53 SR-REG@ 1 AND 0= IF SR-RENDER-TEXT THEN
 SR-RENDER-GRAPH SR-COMPOSITE ;
: SR-MODEL-RENDER ( -- )
 MODEL-ID @ MODEL-SR = IF SR-ACTIVE? IF SR-RENDER ELSE MK2-RENDER THEN
 ELSE MODEL-RENDER THEN ;
' SR-MODEL-RENDER IS MACHINE-RENDER
PREVIOUS PREVIOUS DEFINITIONS
