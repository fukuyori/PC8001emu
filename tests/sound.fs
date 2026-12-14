\ SPDX-License-Identifier: GPL-3.0-or-later
\ Deterministic tests. No sound device or copyrighted ROM is needed.
INCLUDE src/machine.fs
INCLUDE src/sound.fs
ALSO Z80 ALSO PC8001 DEFINITIONS DECIMAL
VARIABLE CHECKS VARIABLE FAILURES
: CHECK { actual expected name n -- }
 1 CHECKS +! actual expected <> IF
  1 FAILURES +! ." FAIL " name n TYPE ." : got " actual . ." expected " expected . CR
 THEN ;
: FRESH-SOUND ( -- ) 0 CYCLES ! SOUND-RESET 3 SOUND-VOICES ! ;
: TEST-MODE3 ( -- )
 FRESH-SOUND $36 PIT-CONTROL 4 0 PIT-DATA! 0 0 PIT-DATA!
 1 0 PIT-ADVANCE 1 S" mode3 load edge" CHECK
 2 0 PIT-ADVANCE 2 S" mode3 high half" CHECK
 2 0 PIT-ADVANCE 0 S" mode3 low half" CHECK
 40 0 PIT-ADVANCE 20 S" mode3 10 full periods" CHECK
 FRESH-SOUND $36 PIT-CONTROL 5 0 PIT-DATA! 0 0 PIT-DATA!
 1 0 PIT-ADVANCE DROP
 0 PIT-COUNT 5 S" odd divisor initial count" CHECK
 1 0 PIT-ADVANCE DROP 0 PIT-COUNT 4 S" odd divisor first decrement" CHECK
 2 0 PIT-ADVANCE 2 S" odd divisor 3 clocks high" CHECK
 0 PIT-OUT PIT@ FALSE S" odd divisor low phase" CHECK
 2 0 PIT-ADVANCE 0 S" odd divisor 2 clocks low" CHECK ;
: TEST-MODES ( -- )
 FRESH-SOUND $30 PIT-CONTROL 4 0 PIT-DATA! 0 0 PIT-DATA!
 1 0 PIT-ADVANCE 0 S" mode0 load edge output low" CHECK
 4 0 PIT-ADVANCE 0 S" mode0 counts low" CHECK
 0 PIT-OUT PIT@ TRUE S" mode0 terminal high" CHECK
 20 0 PIT-ADVANCE 20 S" mode0 stays high" CHECK
 FRESH-SOUND $34 PIT-CONTROL 4 0 PIT-DATA! 0 0 PIT-DATA!
 1 0 PIT-ADVANCE DROP 40 0 PIT-ADVANCE 30 S" mode2 one low clock every four" CHECK
 FRESH-SOUND $38 PIT-CONTROL 4 0 PIT-DATA! 0 0 PIT-DATA!
 1 0 PIT-ADVANCE DROP 4 0 PIT-ADVANCE 4 S" mode4 count high" CHECK
 1 0 PIT-ADVANCE 0 S" mode4 terminal strobe" CHECK
 8 0 PIT-ADVANCE 8 S" mode4 after strobe" CHECK
 FRESH-SOUND $32 PIT-CONTROL 4 0 PIT-DATA! 0 0 PIT-DATA!
 9 0 PIT-ADVANCE 9 S" mode1 waits for rising gate" CHECK
 FALSE 0 PIT-GATE! TRUE 0 PIT-GATE! 1 0 PIT-ADVANCE DROP
 FALSE 0 PIT-GATE! 4 0 PIT-ADVANCE 0 S" mode1 continues when gate falls" CHECK
 0 PIT-OUT PIT@ TRUE S" mode1 terminal high" CHECK
 TRUE 0 PIT-GATE! 1 0 PIT-ADVANCE DROP 2 0 PIT-ADVANCE DROP
 FALSE 0 PIT-GATE! TRUE 0 PIT-GATE! 1 0 PIT-ADVANCE DROP
 3 0 PIT-ADVANCE 0 S" mode1 retrigger restarts count" CHECK
 FRESH-SOUND $3A PIT-CONTROL 4 0 PIT-DATA! 0 0 PIT-DATA!
 FALSE 0 PIT-GATE! TRUE 0 PIT-GATE! 1 0 PIT-ADVANCE DROP
 4 0 PIT-ADVANCE 4 S" mode5 triggered count high" CHECK
 1 0 PIT-ADVANCE 0 S" mode5 terminal strobe" CHECK ;
: TEST-GATES ( -- )
 FRESH-SOUND $36 PIT-CONTROL 4 0 PIT-DATA! 0 0 PIT-DATA!
 3 0 PIT-ADVANCE DROP FALSE 0 PIT-GATE!
 20 0 PIT-ADVANCE 20 S" mode3 gate low forces high" CHECK
 TRUE 0 PIT-GATE! 1 0 PIT-ADVANCE DROP 4 0 PIT-ADVANCE 2 S" mode3 rising gate restarts" CHECK
 FRESH-SOUND $30 PIT-CONTROL 4 0 PIT-DATA! 0 0 PIT-DATA!
 2 0 PIT-ADVANCE DROP FALSE 0 PIT-GATE! 100 0 PIT-ADVANCE DROP
 0 PIT-COUNT 3 S" mode0 gate pauses count" CHECK
 TRUE 0 PIT-GATE! 3 0 PIT-ADVANCE DROP 0 PIT-OUT PIT@ TRUE S" mode0 gate resumes" CHECK ;
: TEST-WORDS ( -- )
 FRESH-SOUND $30 PIT-CONTROL $34 0 PIT-DATA!
 0 PIT-LOADED PIT@ FALSE S" LSB MSB pair remains incomplete" CHECK
 $12 0 PIT-DATA! 0 PIT-PERIOD $1234 S" LSB MSB pair" CHECK
 1 0 PIT-ADVANCE DROP $34 0 PIT-ADVANCE DROP
 0 PIT-CONTROL 0 PIT-DATA@ 0 S" latch low" CHECK
 10 0 PIT-ADVANCE DROP 0 PIT-DATA@ $12 S" latch high remains frozen" CHECK
 0 PIT-LATCHED PIT@ FALSE S" latch released after both bytes" CHECK
 $10 PIT-CONTROL $34 0 PIT-DATA! 0 PIT-PERIOD $34 S" LSB only zeroes MSB" CHECK
 $20 PIT-CONTROL $12 0 PIT-DATA! 0 PIT-PERIOD $1200 S" MSB only zeroes LSB" CHECK
 $30 PIT-CONTROL 0 0 PIT-DATA! 0 0 PIT-DATA! 0 PIT-PERIOD 65536 S" binary zero means 65536" CHECK
 $31 PIT-CONTROL 0 0 PIT-DATA! 0 0 PIT-DATA! 0 PIT-PERIOD 10000 S" BCD zero means 10000" CHECK
 $34 0 PIT-DATA! $12 0 PIT-DATA! 0 PIT-PERIOD 1234 S" packed BCD load" CHECK
 1 0 PIT-ADVANCE DROP 34 0 PIT-ADVANCE DROP 0 PIT-COUNT $1200 S" packed BCD read" CHECK
 $3C PIT-CONTROL 0 PIT-MODE PIT@ 2 S" mode6 aliases mode2" CHECK
 $3E PIT-CONTROL 0 PIT-MODE PIT@ 3 S" mode7 aliases mode3" CHECK ;
: PROGRAM-TONE { ch divisor -- }
 ch 6 LSHIFT $36 OR PIT-CONTROL divisor 255 AND ch PIT-DATA! divisor 8 RSHIFT ch PIT-DATA! ;
: SAMPLE@ ( n -- signed ) 2* SOUND-PCM + LE16@ DUP 32768 AND IF 65536 - THEN ;
CREATE SAVED-PCM 2048 ALLOT
: SIGN-CHANGES { | last changes -- n }
 0 SAMPLE@ 0< TO last
 SOUND-COUNT @ 1 DO I SAMPLE@ 0< DUP last <> IF 1 +TO changes THEN TO last LOOP changes ;
: TEST-PCM ( -- )
 FRESH-SOUND 0 4000 PROGRAM-TONE 8 2 SOUND-WRITE
 40000 SOUND-TO SOUND-COUNT @ 480 S" 10ms produces 480 samples" CHECK
 SIGN-CHANGES 19 S" 1000Hz produces 19 sign changes in 10ms" CHECK
 SOUND-PCM SAVED-PCM 960 MOVE
 FRESH-SOUND 0 4000 PROGRAM-TONE 8 2 SOUND-WRITE
 100 0 DO I 1+ 400 * SOUND-TO LOOP
 SOUND-PCM 960 SAVED-PCM 960 COMPARE 0 S" sample output independent of sync chunk size" CHECK
 SOUND-BUFFER NIP 480 S" sound buffer count" CHECK SOUND-DROP
 SOUND-BUFFER NIP 0 S" sound drain drops buffered frames" CHECK
 SOUND-SAMPLES @ 480 S" drain preserves sample clock" CHECK
 FRESH-SOUND 1 4000 PROGRAM-TONE 64 2 SOUND-WRITE 1 SOUND-VOICES!
 4000 SOUND-TO 0 SAMPLE@ 0 S" mono mutes second voice" CHECK
 4000 CYCLES ! 3 SOUND-VOICES! 8000 SOUND-TO 49 SAMPLE@ 2200 S" three-voice unmutes second voice" CHECK
 FRESH-SOUND 32 64 SOUND-WRITE 40000 SOUND-TO SIGN-CHANGES 47 S" beeper is 2400Hz" CHECK
 FRESH-SOUND 83 CYCLES ! 32 64 SOUND-WRITE
 84 CYCLES ! 0 64 SOUND-WRITE 167 SOUND-TO
 0 SAMPLE@ 0 S" write at sample edge cannot change earlier sample" CHECK
 1 SAMPLE@ 18 S" one-clock beep pulse integrated into sample" CHECK
 FRESH-SOUND 400000 SOUND-TO
 SOUND-COUNT @ SOUND-CAPACITY S" PCM buffer bounded" CHECK
 SOUND-DROPPED @ 704 S" full buffer accounts for drops" CHECK
 SOUND-SAMPLES @ 4800 S" full buffer still advances machine time" CHECK
 123456 CYCLES ! SOUND-RESET 123539 SOUND-TO SOUND-COUNT @ 1 S" reset rebases sample clock" CHECK ;
: TEST-PORTS ( -- )
 RESET-MACHINE SOUND-RESET 3 SOUND-VOICES!
 $36 $0F PORT! $A0 $0C PORT! $0F $0C PORT!
 $76 $0F PORT! $A0 $0D PORT! $0F $0D PORT!
 $B6 $0F PORT! $A0 $0E PORT! $0F $0E PORT!
 $C8 2 PORT! $20 $40 PORT!
 83 CYCLES ! SOUND-SYNC
 0 SAMPLE@ 8100 S" PCG and beeper mix without clipping" CHECK
 0 2 PORT! 0 $40 PORT! 166 CYCLES ! SOUND-SYNC
 1 SAMPLE@ 0 S" disabled sound ports silence following sample" CHECK
 0 PIT-PERIOD 4000 S" PCG channel0 port" CHECK
 1 PIT-PERIOD 4000 S" PCG channel1 port" CHECK
 2 PIT-PERIOD 4000 S" PCG channel2 port" CHECK
 1010 CYCLES ! SOUND-SYNC
 0 PIT-COUNT 1982 S" PCG muted oscillator keeps counting" CHECK
 \ A tiny self-authored Z80 program, no ROM needed:
 \ LD A,36; OUT (0F),A; LD A,A0; OUT(0C),A;
 \ LD A,0F; OUT(0C),A; LD A,08; OUT(02),A; HALT.
 RESET-MACHINE SOUND-RESET
 $3E RAM $8000 + C! $36 RAM $8001 + C! $D3 RAM $8002 + C! $0F RAM $8003 + C!
 $3E RAM $8004 + C! $A0 RAM $8005 + C! $D3 RAM $8006 + C! $0C RAM $8007 + C!
 $3E RAM $8008 + C! $0F RAM $8009 + C! $D3 RAM $800A + C! $0C RAM $800B + C!
 $3E RAM $800C + C! $08 RAM $800D + C! $D3 RAM $800E + C! $02 RAM $800F + C!
 $76 RAM $8010 + C! $8000 R.PC ! 40000 SLICE
 SOUND-SAMPLES @ 480 S" sound sync during Z80 execution" CHECK
 SOUND-ENABLE @ 8 S" Z80 OUT enables PCG audio" CHECK
 0 PIT-PERIOD 4000 S" Z80 OUT programs timer" CHECK
 HALTED @ 1 S" sound program reaches HALT" CHECK
 \ A fresh CPU clock must explicitly reset audio; otherwise reject time travel.
 0 CYCLES ! ['] SOUND-SYNC CATCH -24 S" reject reset without sound rebase" CHECK
 SOUND-RESET SOUND-SAMPLES @ 0 S" sound reset clears lifetime sample count" CHECK
 SOUND-ENABLE @ 0 S" sound reset mutes all voices" CHECK
 SOUND-BUFFER NIP 0 S" sound reset empties buffer" CHECK ;
TEST-MODE3 TEST-MODES TEST-GATES TEST-WORDS TEST-PCM TEST-PORTS
DEPTH 0 S" data stack balanced" CHECK
: FINISH-SOUND ( -- )
 FAILURES @ IF FAILURES @ . ." sound failures / " CHECKS @ . CR -1 THROW
 ELSE CHECKS @ . ." sound checks passed" CR THEN ;
FINISH-SOUND BYE
