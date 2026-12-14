\ SPDX-License-Identifier: GPL-3.0-or-later
INCLUDE src/machine.fs
INCLUDE src/rtc.fs
ALSO Z80 ALSO PC8001 DEFINITIONS
VARIABLE CHECKS
: ASSERT= { actual expected a n -- }
 actual expected <> IF ." FAIL: " a n TYPE ."  expected " expected . ." got " actual . CR -1 THROW THEN
 1 CHECKS +! ;
: ASSERT ( flag a n -- ) >R >R 0<> TRUE R> R> ASSERT= ;
: FRESH ( -- ) RESET-MACHINE RTC-RESET 58 59 23 31 12 6 RTC-SET ;
: COMMAND { command -- }
 command $10 PORT! 0 $40 PORT! 2 $40 PORT! 0 $40 PORT! ;
: PULSE ( -- ) 4 $40 PORT! 0 $40 PORT! ;
: READ40 ( -- packed )
 0 40 0 DO $40 PORT@ 16 AND IF 1 I LSHIFT OR THEN PULSE LOOP ;
: WRITE40 { packed -- }
 1 COMMAND 40 0 DO packed I RSHIFT 1 AND 3 LSHIFT 1 OR $10 PORT! PULSE LOOP ;
: AT-CYCLE ( n -- ) CYCLES ! RTC-SYNC ;
: READ-TIME ( -- packed ) 3 COMMAND 1 COMMAND READ40 ;
: TEST-READ ( -- )
 FRESH READ-TIME $C631235958 S" serial time read, 40 bits LSB first" ASSERT=
 RTC-SHIFT @ 0 S" forty zero input bits replace shift register" ASSERT=
 FRESH 3 COMMAND 8000000 AT-CYCLE 1 COMMAND READ40
 $C631235958 S" read snapshot remains latched while time advances" ASSERT=
 RTC-COUNTER @ $1001000000 S" calendar continues during shift read" ASSERT= ;
: TEST-EDGES ( -- )
 FRESH 3 $1F PORT! RTC-MODE @ 0 S" command pins alone do not latch" ASSERT=
 2 $4F PORT! RTC-MODE @ 3 S" mirrored strobe rising edge latches command" ASSERT=
 1 $10 PORT! 2 $40 PORT! RTC-MODE @ 3 S" held-high strobe does not relatch" ASSERT=
 0 $40 PORT! 2 $40 PORT! 0 $40 PORT! RTC-MODE @ 1 S" next rising strobe selects shift" ASSERT=
 RTC-SHIFT @ { original }
 4 $40 PORT! RTC-SHIFT @ original 1 RSHIFT S" rising clock shifts once" ASSERT=
 4 $40 PORT! RTC-SHIFT @ original 1 RSHIFT S" held-high clock does not shift" ASSERT=
 0 $40 PORT! RTC-SHIFT @ original 1 RSHIFT S" falling clock does not shift" ASSERT= ;
: TEST-SET ( -- )
 FRESH $C131235958 WRITE40 2 COMMAND
 RTC-COUNTER @ $C131235958 S" serial write then time set" ASSERT=
 12000000 AT-CYCLE RTC-COUNTER @ $C131235958 S" time set holds counter" ASSERT=
 5 COMMAND 20000000 AT-CYCLE RTC-COUNTER @ $C131235958 S" TP command does not release time-set hold" ASSERT=
 0 COMMAND 23999999 AT-CYCLE RTC-COUNTER @ $C131235958 S" hold release waits divider second" ASSERT=
 24000000 AT-CYCLE RTC-COUNTER @ $C131235959 S" clock resumes after register hold" ASSERT=
 FRESH $C131235958 WRITE40 2 COMMAND 62500 AT-CYCLE 0 COMMAND
 3999999 AT-CYCLE RTC-COUNTER @ $C131235958 S" 32Hz lower-divider phase before tick" ASSERT=
 4000000 AT-CYCLE RTC-COUNTER @ $C131235959 S" lower-divider phase retained on time-set release" ASSERT= ;
: TEST-CALENDAR ( -- )
 FRESH 8000000 AT-CYCLE RTC-COUNTER @ $1001000000 S" December/year/weekday rollover" ASSERT=
 59 59 23 30 4 4 RTC-SET CYCLES @ 4000000 + AT-CYCLE
 RTC-COUNTER @ $5501000000 S" thirty-day month rollover" ASSERT=
 59 59 23 28 2 2 RTC-SET CYCLES @ 4000000 + AT-CYCLE
 RTC-COUNTER @ $3301000000 S" no automatic leap day on yearless 1990A" ASSERT=
 59 59 23 29 2 4 RTC-SET CYCLES @ 4000000 + AT-CYCLE
 RTC-COUNTER @ $3501000000 S" manually set leap day can roll to March" ASSERT=
 14 12 2026 RTC-WEEKDAY 1 S" host weekday Monday" ASSERT=
 29 2 2024 RTC-WEEKDAY 4 S" host weekday leap Thursday" ASSERT= ;
: TEST-PULSES ( -- )
 FRESH 0 COMMAND CLOCK-STATUS { before }
 1999999 AT-CYCLE CLOCK-STATUS before S" hold mode pulse before half second" ASSERT=
 2000000 AT-CYCLE CLOCK-STATUS before 16 XOR S" hold mode 1Hz output" ASSERT=
 3 COMMAND CLOCK-STATUS TO before
 5999999 AT-CYCLE CLOCK-STATUS before S" time-read pulse before one second" ASSERT=
 6000000 AT-CYCLE CLOCK-STATUS before 16 XOR S" time-read mode 0.5Hz output" ASSERT=
 4 COMMAND 6031249 AT-CYCLE RTC-TP? 0 S" 64Hz TP before half period" ASSERT=
 6031250 AT-CYCLE RTC-TP? 1 S" 64Hz TP half period" ASSERT=
 5 COMMAND 6039062 AT-CYCLE RTC-TP? 0 S" 256Hz TP before half period" ASSERT=
 6039063 AT-CYCLE RTC-TP? 1 S" 256Hz TP half period" ASSERT=
 6 COMMAND 6040039 AT-CYCLE RTC-TP? 0 S" 2048Hz TP before half period" ASSERT=
 6040040 AT-CYCLE RTC-TP? 1 S" 2048Hz TP half period" ASSERT= ;
: INVALID-DATE ( -- ) 0 0 0 0 12 0 RTC-SET ;
: TEST-INVALID ( -- )
 FRESH ['] INVALID-DATE CATCH BAD-RTC-DATE S" invalid deterministic date rejected" ASSERT=
 RTC-COUNTER @ $C631235958 S" invalid set preserves time" ASSERT= ;
: TEST-FACTORY-MODE ( -- )
 FRESH 0 RTC-COUNTER ! 7 COMMAND
 3906 AT-CYCLE RTC-COUNTER @ 0 S" factory test before 1024Hz tick" ASSERT=
 3907 AT-CYCLE RTC-COUNTER @ 1 S" factory test binary counter tick" ASSERT=
 4000000 AT-CYCLE RTC-COUNTER @ 1024 S" factory test 1024 ticks per CPU second" ASSERT=
 0 COMMAND RTC-TEST @ 0 S" register hold cancels factory test" ASSERT=
 FRESH 7 COMMAND 3 COMMAND 1 COMMAND
 62500 AT-CYCLE RTC-TP? 1 S" factory shift mode TP is32Hz" ASSERT= ;
: TEST-CPU-RESET ( -- )
 FRESH 6000000 AT-CYCLE 3 COMMAND 1 COMMAND
 9 CLOCK-DATA! 4 CLOCK-CONTROL!
 RTC-SHIFT @ { shifted }
 RTC-SYNC RESET-MACHINE RTC-CPU-RESET
 RTC-COUNTER @ $C631235959 S" CPU reset retains guest calendar" ASSERT=
 RTC-OSC @ 6000000 S" CPU reset retains oscillator phase" ASSERT=
 RTC-NEXT-SECOND @ 2000000 S" CPU reset retains partial second" ASSERT=
 RTC-SHIFT @ shifted S" CPU reset retains RTC shift register" ASSERT=
 RTC-MODE @ 1 S" CPU reset retains RTC command" ASSERT=
 RTC-PINS @ 0 S" CPU reset clears external command/data latch" ASSERT=
 RTC-CONTROL-OLD @ 0 S" CPU reset clears external control latch" ASSERT=
 READ-TIME $C631235959 S" serial time read works after CPU reset" ASSERT=
 1999999 AT-CYCLE RTC-COUNTER @ $C631235959 S" retained half second before tick" ASSERT=
 2000000 AT-CYCLE RTC-COUNTER @ $1001000000 S" retained half second completes after reset" ASSERT= ;
: TEST-RTC ( -- )
 TEST-READ TEST-EDGES TEST-SET TEST-CALENDAR TEST-PULSES TEST-INVALID TEST-FACTORY-MODE TEST-CPU-RESET
 DEPTH 0 S" RTC stack balanced" ASSERT=
 ." RTC: " CHECKS @ . ." checks passed" CR ;
TEST-RTC
\ Optional real-ROM exercise. Unit tests above run without proprietary images.
S" roms/system/n80v110.rom" FILE-STATUS NIP 0=
S" roms/system/font.rom" FILE-STATUS NIP 0= AND [IF]
INCLUDE src/keyboard.fs
INCLUDE src/video.fs
CREATE RTC-TEXT-ROW 80 ALLOT
: RTC-SCREEN? { a n -- flag }
 ROWS 0 DO
  CRT-WIDTH 0 DO VRAM J STRIDE * + I + MEMORY@ RTC-TEXT-ROW I + C! LOOP
  PORTS $30 + C@ 1 AND 0= IF
   CRT-WIDTH 2/ 0 DO RTC-TEXT-ROW I 2* + C@ RTC-TEXT-ROW I + C! LOOP
  THEN
  RTC-TEXT-ROW PORTS $30 + C@ 1 AND IF CRT-WIDTH ELSE CRT-WIDTH 2/ THEN a n SEARCH
  IF 2DROP TRUE UNLOOP EXIT THEN 2DROP
 LOOP FALSE ;
: TEST-RTC-ROM ( -- )
 POWER RTC-RESET 120 FRAMES-RUN 50 34 12 14 12 1 RTC-SET
 S" PRINT TIME$" TYPE-LINE 20 FRAMES-RUN
 S" 12:34:" RTC-SCREEN? S" ROM TIME$ reads serial RTC" ASSERT
 S" PRINT DATE$" TYPE-LINE 20 FRAMES-RUN
 S" /12/14" RTC-SCREEN? S" ROM DATE$ reads RTC month/day" ASSERT
 S\" TIME$=\"01:02:03\"" TYPE-LINE 20 FRAMES-RUN
 RTC-COUNTER @ 16 RSHIFT 255 AND $01 S" ROM TIME$ writes hour through serial pins" ASSERT=
 RTC-COUNTER @ 8 RSHIFT 255 AND $02 S" ROM TIME$ writes minute" ASSERT=
 S\" DATE$=\"26/04/30\"" TYPE-LINE 20 FRAMES-RUN
 RTC-COUNTER @ 24 RSHIFT 255 AND $30 S" ROM DATE$ writes day" ASSERT=
 RTC-COUNTER @ 36 RSHIFT 15 AND 4 S" ROM DATE$ writes month" ASSERT=
 DEPTH 0 S" ROM RTC stack balanced" ASSERT=
 ." RTC including real ROM: " CHECKS @ . ." checks passed" CR ;
TEST-RTC-ROM
[ELSE] ." RTC ROM test skipped: user ROMs not present" CR [THEN]
PREVIOUS PREVIOUS DEFINITIONS
BYE
