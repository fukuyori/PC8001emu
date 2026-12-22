\ SPDX-License-Identifier: GPL-3.0-or-later
\ User ROMs and self-authored BASIC only; generated media stay under .work.
INCLUDE src/all.fs
INCLUDE src/sr-audio.fs
ALSO Z80 ALSO PC8001 DEFINITIONS DECIMAL
VARIABLE CHECKS CREATE TEXT-ROW 80 ALLOT
: ASSERT { flag a n -- }
 1 CHECKS +! flag 0= IF ." FAIL " a n TYPE CR TEXT-SCREEN -4699 THROW THEN ;
: SCREEN-HAS? { a n -- flag }
 ROWS 0 DO
  CRT-WIDTH 0 DO VRAM J STRIDE * + I + VIDEO-MEMORY@ TEXT-ROW I + C! LOOP
  PORTS $30 + C@ 1 AND 0= IF CRT-WIDTH 2/ 0 DO TEXT-ROW I 2* + C@ TEXT-ROW I + C! LOOP THEN
  TEXT-ROW PORTS $30 + C@ 1 AND IF CRT-WIDTH ELSE CRT-WIDTH 2/ THEN a n SEARCH
  IF 2DROP TRUE UNLOOP EXIT THEN 2DROP
 LOOP FALSE ;
\ CHR$(12) is the documented clear code; plain CLS fails in N/N80.
: CLEAR-SCREEN ( -- )
 S" PRINT CHR$(12)" TYPE-LINE 30 FRAMES-RUN
 S" error" SCREEN-HAS? 0= S" screen clear has no BASIC error" ASSERT ;
: CHECK-CLEAR ( -- )
 S" PRINT 987*1000+654" TYPE-LINE 30 FRAMES-RUN
 S"  987654" SCREEN-HAS? S" marker result present before clear" ASSERT
 CLEAR-SCREEN S" 987654" SCREEN-HAS? 0= S" screen clear removes old marker" ASSERT ;
: CONSUME ( -- )
 MODEL-ID @ MODEL-SR = IF SR-AUDIO-SYNC ELSE SOUND-TICK THEN SOUND-DROP ;
: BOOT { model mode -- }
 TAPE-CLOSE TAPE-EJECT model mode MODEL! POWER-DEVICES ['] CONSUME IS SOUND-SYNC
 120 FRAMES-RUN S" Ok" SCREEN-HAS? S" BASIC ready before tape roundtrip" ASSERT CHECK-CLEAR
 ." model=" model . ." mode=" mode . CR ;
: ROUNDTRIP { path length -- }
 path length TYPE CR
 S" NEW" TYPE-LINE 30 FRAMES-RUN S" 10 PRINT 12345*2" TYPE-LINE 30 FRAMES-RUN
 path length TAPE-RECORD S\" CSAVE \"XMTEST\"" TYPE-LINE 1000 FRAMES-RUN
 TAPE-REC-BYTES @ 20 500 WITHIN S" CSAVE produced a small program" ASSERT
 TAPE-CLOSE S" NEW" TYPE-LINE 30 FRAMES-RUN
 CLEAR-SCREEN
 path length TAPE-LOAD S\" CLOAD \"XMTEST\"" TYPE-LINE 1000 FRAMES-RUN
 S" Found:XMTEST" SCREEN-HAS? S" CLOAD found recorded header" ASSERT
 CLEAR-SCREEN S" LIST" TYPE-LINE 30 FRAMES-RUN
 S" 10 PRINT 12345*2" SCREEN-HAS? S" program restored after NEW" ASSERT
 CLEAR-SCREEN S" RUN" TYPE-LINE 30 FRAMES-RUN
 S"  24690" SCREEN-HAS? S" restored program runs" ASSERT
 SOUND-DROPPED @ 0= S" audio consumed without dropping samples" ASSERT
 TAPE-EJECT ;
: TEST-ALL ( -- )
 MODEL-MK2 MODE-N BOOT
 S" .work/mk2-n-tape.cmt" ROUNDTRIP S" .work/mk2-n-tape.t88" ROUNDTRIP
 MODEL-MK2 MODE-N80 BOOT
 S" .work/mk2-n80-tape.cmt" ROUNDTRIP S" .work/mk2-n80-tape.t88" ROUNDTRIP
 MODEL-SR MODE-N BOOT
 S" .work/sr-n-tape.cmt" ROUNDTRIP S" .work/sr-n-tape.t88" ROUNDTRIP
 MODEL-SR MODE-N80 BOOT
 S" .work/sr-n80-tape.cmt" ROUNDTRIP S" .work/sr-n80-tape.t88" ROUNDTRIP
 MODEL-SR MODE-SR BOOT
 S" .work/sr-sr-tape.cmt" ROUNDTRIP S" .work/sr-sr-tape.t88" ROUNDTRIP
 MODEL-AUDIO-CLOSE TAPE-CLOSE TAPE-EJECT
 DEPTH 0= S" stack balanced" ASSERT
 CHECKS @ . ." mkII/SR tape checks passed" CR ;
TEST-ALL BYE
