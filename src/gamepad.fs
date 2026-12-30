\ SPDX-License-Identifier: GPL-3.0-or-later
\ Slots 0..31 are buttons, 32..35 hat U/R/D/L, 36..39 axes L/R/U/D.
ALSO GRAPHICS ALSO PC8001 DEFINITIONS
40 CONSTANT PAD-SLOTS
\ Keys 0..79 are matrix indices. The keyboard has no left or down key, so
\ 80 is left (SHIFT+right) and 81 is down (SHIFT+up), as in POLL-MATRIX.
82 CONSTANT PAD-KEYS
CREATE PAD-MAP PAD-SLOTS ALLOT PAD-MAP PAD-SLOTS 255 FILL
VARIABLE PAD-ENABLED FALSE PAD-ENABLED !

: PAD-AXIS-BITS ( value -- pair )
 DUP -16384 <= IF DROP 1 EXIT THEN 16384 >= IF 2 ELSE 0 THEN ;
: PAD-MASK { buttons mapped hat x y -- mask }
 \ Sigma synthesizes hat 0 from buttons 11..14 on mapped pads.
 \ Keep the hat only, so a direction cannot trigger two assignments.
 mapped IF buttons $7800 INVERT AND TO buttons THEN
 buttons $FFFFFFFF AND hat 15 AND 32 LSHIFT OR
 x PAD-AXIS-BITS 36 LSHIFT OR y PAD-AXIS-BITS 38 LSHIFT OR ;
: PAD-READ ( -- mask )
 GAMEPAD-POLL 1 < IF 0 EXIT THEN
 0 GAMEPAD-BUTTONS 0 GAMEPAD-MAPPED?
 0 GAMEPAD-HATS IF 0 0 GAMEPAD-HAT ELSE 0 THEN
 0 GAMEPAD-AXES { axes }
 axes IF 0 0 GAMEPAD-AXIS ELSE 0 THEN
 axes 1 > IF 1 0 GAMEPAD-AXIS ELSE 0 THEN PAD-MASK ;
DEFER PAD-INPUT ( -- mask ) ' PAD-READ IS PAD-INPUT
: PAD-KEY-DOWN ( key -- )
 DUP PAD-KEYS < 0= IF DROP EXIT THEN
 DUP 80 = IF DROP 8 2 KEY-DOWN 8 6 KEY-DOWN EXIT THEN
 DUP 81 = IF DROP 8 1 KEY-DOWN 8 6 KEY-DOWN EXIT THEN
 DUP 8 / SWAP 7 AND KEY-DOWN ;
: PAD-APPLY ( -- )
 \ POLL-MATRIX has already released last frame's keys and applied the keyboard.
 PAD-ENABLED @ 0= IF EXIT THEN
 PAD-INPUT { mask }
 PAD-SLOTS 0 DO
  mask 0= IF LEAVE THEN
  mask 1 AND IF
   PAD-MAP I + C@ PAD-KEY-DOWN
  THEN
  mask 1 RSHIFT TO mask
 LOOP ;
PREVIOUS PREVIOUS DEFINITIONS
