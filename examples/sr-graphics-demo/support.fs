\ SPDX-License-Identifier: GPL-3.0-or-later
\ Shared helpers for enter.fs and check.fs. Run from the repository root.
INCLUDE src/all.fs
INCLUDE src/sr-audio.fs
ALSO Z80 ALSO PC8001 DEFINITIONS DECIMAL
CREATE TEXT-ROW 80 ALLOT
: ASSERT { flag a n -- } flag 0= IF ." FAIL " a n TYPE CR TEXT-SCREEN -4699 THROW THEN ;
: SCREEN-HAS? { a n -- flag }
 ROWS 0 DO
  CRT-WIDTH 0 DO VRAM J STRIDE * + I + VIDEO-MEMORY@ TEXT-ROW I + C! LOOP
  PORTS $30 + C@ 1 AND 0= IF CRT-WIDTH 2/ 0 DO TEXT-ROW I 2* + C@ TEXT-ROW I + C! LOOP THEN
  TEXT-ROW PORTS $30 + C@ 1 AND IF CRT-WIDTH ELSE CRT-WIDTH 2/ THEN a n SEARCH
  IF 2DROP TRUE UNLOOP EXIT THEN 2DROP
 LOOP FALSE ;
: NO-ERROR ( -- )
 S" rror" SCREEN-HAS? 0= S" no BASIC error" ASSERT
 S" Illegal" SCREEN-HAS? 0= S" no illegal function call" ASSERT
 S" Overflow" SCREEN-HAS? 0= S" no overflow" ASSERT
 S" Out of" SCREEN-HAS? 0= S" memory and data available" ASSERT ;
: WAIT-TEXT { a n limit -- }
 limit 0 DO FRAME I 15 AND 0= IF a n SCREEN-HAS? IF UNLOOP EXIT THEN THEN LOOP
 FALSE a n ASSERT ;
: CONSUME ( -- ) SR-AUDIO-SYNC SOUND-DROP ;
: BOOT-SR ( -- )
 MODEL-SR MODE-SR MODEL! POWER-DEVICES ['] CONSUME IS SOUND-SYNC 120 FRAMES-RUN
 S" Ok" SCREEN-HAS? S" BASIC ready" ASSERT ;
