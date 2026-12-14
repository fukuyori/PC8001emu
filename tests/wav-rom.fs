\ SPDX-License-Identifier: GPL-3.0-or-later
\ First sigma tests/tape-rom.fs, then python tests/generate-wav-fixtures.py.
\ The WAV fixture is encoded from the real ROM's own CSAVE data, with no ROM patch.
INCLUDE src/all.fs
ALSO PC8001 [UNDEFINED] WAV-LOAD PREVIOUS [IF] INCLUDE src/wav.fs [THEN]
ALSO Z80 ALSO PC8001 DEFINITIONS
VARIABLE CHECKS
CREATE WAV-TEXT-ROW 80 ALLOT
: ASSERT { flag a n -- }
 flag 0= IF ." FAIL: " a n TYPE CR -1 THROW THEN 1 CHECKS +! ;
: WAV-SCREEN? { a n -- flag }
 ROWS 0 DO
  CRT-WIDTH 0 DO VRAM J STRIDE * + I + MEMORY@ WAV-TEXT-ROW I + C! LOOP
  PORTS $30 + C@ 1 AND 0= IF
   CRT-WIDTH 2/ 0 DO WAV-TEXT-ROW I 2* + C@ WAV-TEXT-ROW I + C! LOOP
  THEN
  WAV-TEXT-ROW PORTS $30 + C@ 1 AND IF CRT-WIDTH ELSE CRT-WIDTH 2/ THEN a n SEARCH
  IF 2DROP TRUE UNLOOP EXIT THEN 2DROP
 LOOP FALSE ;
: CONSUME-AUDIO SOUND-TICK SOUND-DROP ; ' CONSUME-AUDIO IS SOUND-SYNC
: TEST-ROM ( -- )
 POWER-DEVICES 120 FRAMES-RUN
 S" NEC PC-8001 BASIC Ver 1.1" WAV-SCREEN? S" real ROM boots with WAV module" ASSERT
 S" .work/wav-rom.wav" TAPE-LOAD
 WAV-BYTES @ 20 500 WITHIN S" CSAVE-derived WAV contains BASIC image" ASSERT
 S\" CLOAD \"TEST\"" TYPE-LINE 1000 FRAMES-RUN
 S" Found:TEST" WAV-SCREEN? S" N-BASIC ROM CLOAD finds WAV header" ASSERT
 S" RUN" TYPE-LINE 30 FRAMES-RUN
 S"  24690" WAV-SCREEN? S" WAV-loaded BASIC program executes arithmetic" ASSERT
 TAPE-EJECT POWER-DEVICES 120 FRAMES-RUN
 S\" CLOAD \"TEST\"" TYPE-LINE 200 FRAMES-RUN
 S" .work/wav-rom.wav" TAPE-LOAD
 UART-STATUS @ 16 AND 0= S" late WAV mount does not inject overrun" ASSERT
 1000 FRAMES-RUN
 S" Found:TEST" WAV-SCREEN? S" waiting ROM CLOAD accepts late-mounted WAV" ASSERT
 S" RUN" TYPE-LINE 30 FRAMES-RUN
 S"  24690" WAV-SCREEN? S" late-mounted WAV program executes" ASSERT
 TAPE-EJECT DEPTH 0= S" WAV ROM test stack balanced" ASSERT
 ." WAV ROM: " CHECKS @ . ." checks passed" CR ;
TEST-ROM BYE
