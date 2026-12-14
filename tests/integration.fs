\ SPDX-License-Identifier: GPL-3.0-or-later
\ All modules, real user ROM, no window/audio device and no ROM patches.
INCLUDE src/all.fs
ALSO Z80 ALSO PC8001 DEFINITIONS
VARIABLE CHECKS
CREATE TEXT-ROW 80 ALLOT
: ASSERT { flag a n -- }
 flag 0= IF ." FAIL " a n TYPE CR -4699 THROW THEN 1 CHECKS +! ;
: SCREEN-CONTAINS? { a n -- flag }
 ROWS 0 DO
  CRT-WIDTH 0 DO VRAM J STRIDE * + I + MEMORY@ TEXT-ROW I + C! LOOP
  PORTS $30 + C@ 1 AND 0= IF
   CRT-WIDTH 2/ 0 DO TEXT-ROW I 2* + C@ TEXT-ROW I + C! LOOP
  THEN
  TEXT-ROW PORTS $30 + C@ 1 AND IF CRT-WIDTH ELSE CRT-WIDTH 2/ THEN a n SEARCH
  IF 2DROP TRUE UNLOOP EXIT THEN 2DROP
 LOOP FALSE ;
\ A headless verifier consumes each synthesized batch, just as a real host does.
: CONSUME-AUDIO SOUND-TICK SOUND-DROP ; ' CONSUME-AUDIO IS SOUND-SYNC
: ROUNDTRIP { path length -- }
 TAPE-CLOSE TAPE-EJECT POWER-DEVICES 120 FRAMES-RUN
 S" NEC PC-8001 BASIC Ver 1.1" SCREEN-CONTAINS? S" full-machine ROM boot" ASSERT
 S" 10 PRINT 12345*2" TYPE-LINE
 path length TAPE-RECORD
 S\" CSAVE \"TEST\"" TYPE-LINE 1000 FRAMES-RUN
 ." CSAVE bytes=" TAPE-REC-BYTES @ . ." PC=" R.PC @ . ." cycles=" CYCLES @ . CR
 TAPE-REC-BYTES @ 20 500 WITHIN 0= IF TEXT-SCREEN THEN
 TAPE-REC-BYTES @ 20 500 WITHIN S" all-module ROM CSAVE bytes" ASSERT TAPE-CLOSE
 S" NEW" TYPE-LINE path length TAPE-LOAD
 S\" CLOAD \"TEST\"" TYPE-LINE 1000 FRAMES-RUN
 S" Found:TEST" SCREEN-CONTAINS? S" all-module ROM CLOAD" ASSERT
 S" RUN" TYPE-LINE 30 FRAMES-RUN
 S"  24690" SCREEN-CONTAINS? S" loaded program computes result" ASSERT
 DMA-BYTES @ 0> DMA-TSTATES @ 0> AND S" DMA runs while cassette operates" ASSERT
 WAIT-ENABLE @ S" memory WAIT active" ASSERT
 SOUND-SAMPLES @ 0> SOUND-DROPPED @ 0= AND S" sound clock consumed without loss" ASSERT
 RTC-OSC @ 0> S" RTC advances with CPU time" ASSERT
 RENDER TAPE-EJECT ;
: TEST-INTEGRATION ( -- )
 S" .work/integration.cmt" ROUNDTRIP
 S" .work/integration.t88" ROUNDTRIP
 55 34 12 14 12 1 RTC-SET 4000000 CYCLES +! RTC-SYNC
 RTC-COUNTER @ 255 AND $56 = S" RTC follows emulated time" ASSERT
 RESET-DEVICES RTC-COUNTER @ 255 AND $56 = S" reset retains guest RTC" ASSERT
 1 FRAMES-RUN
 CYCLES @ SOUND-TIME @ = S" reset keeps sound and CPU clocks aligned" ASSERT
 DEPTH 0= S" integrated stack balanced" ASSERT
 ." Integration: " CHECKS @ . ." checks passed" CR ;
TEST-INTEGRATION BYE
