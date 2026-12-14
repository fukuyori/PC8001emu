\ SPDX-License-Identifier: GPL-3.0-or-later
INCLUDE src/machine.fs
INCLUDE src/keyboard.fs
ALSO Z80 ALSO PC8001 DEFINITIONS
VARIABLE CHECKS VARIABLE FAILURES
: CHECK { actual expected a n -- }
 1 CHECKS +! actual expected <> IF 1 FAILURES +! ." FAIL " a n TYPE
 ."  expected=" expected . ." actual=" actual . CR THEN ;
CREATE SCANS 256 ALLOT
: FAKE-SCAN ( n -- flag ) SCANS + C@ 0<> ; ' FAKE-SCAN IS HOST-SCAN?
: HAS-TEXT? { a n | same -- flag }
 2000 0 DO TRUE TO same n 0 ?DO
  VRAM J 80 / STRIDE * + J 80 MOD + I 2* + MEMORY@ a I + C@ <> IF FALSE TO same LEAVE THEN
 LOOP same IF TRUE UNLOOP EXIT THEN LOOP FALSE ;
: TEST-KEYS ( -- )
 SCANS 256 ERASE 1 SCANS 4 + C! POLL-MATRIX
 2 PORT@ 253 S" HID A maps row2bit1" CHECK
 1 SCANS 225 + C! POLL-MATRIX 8 PORT@ $BF S" HID shift" CHECK
 SCANS 256 ERASE 1 SCANS 80 + C! POLL-MATRIX
 8 PORT@ $BB S" left is shifted right" CHECK
 SCANS 256 ERASE 1 SCANS 136 + C! POLL-MATRIX
 8 PORT@ $DF S" kana toggle press" CHECK POLL-MATRIX 8 PORT@ $DF S" kana no repeat" CHECK
 SCANS 136 + 0 SWAP C! POLL-MATRIX 1 SCANS 136 + C! POLL-MATRIX
 8 PORT@ 255 S" kana toggles off" CHECK
 POWER 120 FRAMES-RUN S" PRINT 2+3" TYPE-LINE 30 FRAMES-RUN
 S" PRINT 2+3" HAS-TEXT? TRUE S" typed ASCII case preserved" CHECK
 VRAM 600 + MEMORY@ 32 S" result leading space" CHECK
 VRAM 602 + MEMORY@ [CHAR] 5 S" ROM calculates five" CHECK
 S" 10 PRINT 7*8" TYPE-LINE S" RUN" TYPE-LINE 30 FRAMES-RUN
 S" 56" HAS-TEXT? TRUE S" ROM runs stored BASIC program" CHECK
 DEPTH 0 S" stack balanced" CHECK ;
TEST-KEYS CHECKS @ . ." checks, " FAILURES @ . ." failures" CR
: FINISH FAILURES @ IF -4699 THROW THEN BYE ; FINISH
