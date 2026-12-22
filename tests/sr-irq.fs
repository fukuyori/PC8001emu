\ SPDX-License-Identifier: GPL-3.0-or-later
INCLUDE tests/sr-support.fs
VARIABLE ACK-TIME
: RECORD-ACK ( -- ) CYCLES @ ACK-TIME ! SR-IRQ-ACK ;
: ENABLE-ALL ( -- ) 7 $E6 PORT! 8 $E4 PORT! ;
: TEST-CONTROLLER ( -- )
 SR-TEST-START
 SR-IRQ-PRIORITY @ 0 S" reset priority disabled" CHECK
 8 0 DO
  I $E6 PORT!
  $F8 I 4 AND IF 1 OR THEN I 2 AND IF 2 OR THEN I 1 AND IF 4 OR THEN
  SR-IRQ-INDIVIDUAL @ SWAP S" E6 input bit order" CHECK
 LOOP
 ENABLE-ALL
 8 0 DO I TRUE SR-IRQ-REQUEST LOOP
 10 0 DO
  I $E4 PORT! SR-IRQ-PRIORITY @ 1 I 8 MIN LSHIFT 1- S" E4 threshold" CHECK
 LOOP
 8 0 DO
  8 $E4 PORT! SR-IRQ-ACK BUS-BYTE @ I 2* S" highest priority vector" CHECK
  SR-IRQ-PRIORITY @ 0 S" acknowledge disables priority" CHECK
  INT-FROM @ NEVER S" acknowledge deasserts line" CHECK
 LOOP
 SR-IRQ-PENDING @ 0 S" all requests consumed" CHECK
 SR-TEST-RESET ENABLE-ALL 1 TRUE SR-IRQ-REQUEST 0 $E6 PORT!
 SR-IRQ-PENDING @ 2 AND 0 S" E6 disable discards request" CHECK
 1 TRUE SR-IRQ-REQUEST 2 $E6 PORT!
 SR-IRQ-PENDING @ 2 AND 0 S" E6 enable discards previously masked edge" CHECK
 SR-TEST-RESET ENABLE-ALL $82 $33 PORT! 4 TRUE SR-IRQ-REQUEST
 SR-IRQ-ELIGIBLE 0 S" sound mask blocks eligibility" CHECK
 SR-IRQ-PENDING @ 16 AND 16 S" sound request retained while masked" CHECK
 $80 $33 PORT! SR-IRQ-ELIGIBLE 16 S" sound unmask restores eligibility" CHECK
 0 $E6 PORT! SR-IRQ-ELIGIBLE 16 S" sound independent of E6 timer bit" CHECK
 4 $E4 PORT! SR-IRQ-ELIGIBLE 0 S" level4 excluded by E4=4" CHECK
 5 $E4 PORT! SR-IRQ-ELIGIBLE 16 S" level4 included by E4=5" CHECK ;
: TEST-PERIODS ( -- )
 SR-TEST-RESET 1 $E6 PORT! 3 $E4 PORT!
 INT-FROM @ 6667 S" rational first timer deadline" CHECK
 6666 CYCLES ! SR-IRQ-SYNC SR-IRQ-PENDING @ 4 AND 0 S" before timer edge" CHECK
 6667 CYCLES ! SR-IRQ-SYNC SR-IRQ-PENDING @ 4 AND 4 S" first timer edge" CHECK
 SR-IRQ-ACK 3 $E4 PORT! INT-FROM @ 13334 S" second rational timer edge" CHECK
 13334 CYCLES ! SR-IRQ-SYNC SR-IRQ-ACK 3 $E4 PORT!
 INT-FROM @ 20000 S" third rational timer edge" CHECK
 4000000 CYCLES ! SR-IRQ-SYNC SR-TIMER-COUNT @ 600 S" exactly 600 edges per second" CHECK
 SR-TEST-RESET 2 $E6 PORT! 2 $E4 PORT!
 INT-FROM @ SR-VRTC-START S" VRTC scheduled at blank start" CHECK
 SR-VRTC-START 1- CYCLES ! SR-IRQ-SYNC SR-VRTC-COUNT @ 0 S" before VRTC" CHECK
 SR-VRTC-START CYCLES ! SR-IRQ-SYNC SR-VRTC-COUNT @ 1 S" at VRTC" CHECK
 SR-IRQ-ACK 2 $E4 PORT!
 INT-FROM @ SR-VRTC-START FRAME-T + S" next frame VRTC" CHECK ;
: POKE ( byte address -- ) RAM + C! ;
: INSTALL-CPU ( -- )
 SR-TEST-RESET 3 $31 PORT! RAM 65536 ERASE
 $8000 R.PC ! $F000 R.SP ! $20 R.I ! 2 R.IM !
 $00 $2000 POKE $90 $2001 POKE
 $00 $2002 POKE $90 $2003 POKE
 $00 $2004 POKE $90 $2005 POKE
 $3E $9000 POKE $41 $9001 POKE $32 $9002 POKE $00 $9003 POKE $A0 $9004 POKE $76 $9005 POKE
 0 ACK-TIME ! ['] RECORD-ACK IS INT-ACKNOWLEDGE ;
: TEST-CPU ( -- )
 INSTALL-CPU ENABLE-ALL 0 TRUE SR-IRQ-REQUEST
 $FB $8000 POKE $76 $8001 POKE 100 RUN
 ACK-TIME @ 8 S" EI delay includes following HALT" CHECK
 SR-IRQ-ACKS @ 1 S" one acknowledge" CHECK RAM $A000 + C@ $41 S" IM2 handler stores byte" CHECK
 RAM $EFFE + C@ 2 S" saved return PC low" CHECK RAM $EFFF + C@ $80 S" saved return PC high" CHECK
 INSTALL-CPU 1 $E6 PORT! 3 $E4 PORT! 1 IFF1 ! 1 IFF2 ! $76 $8000 POKE
 7000 RUN ACK-TIME @ 6668 S" timer IRQ at first completed HALT fetch" CHECK
 RAM $A000 + C@ $41 S" timer invokes IM2 handler" CHECK
 INSTALL-CPU 2 $E6 PORT! 2 $E4 PORT! 1 IFF1 ! $76 $8000 POKE
 51000 RUN ACK-TIME @ SR-VRTC-START 3 + 4 / 4 * S" VRTC IRQ on instruction boundary" CHECK
 RAM $A000 + C@ $41 S" VRTC invokes IM2 handler" CHECK
 INSTALL-CPU 1 $E6 PORT! 3 $E4 PORT! $F3 $8000 POKE $76 $8001 POKE
 7000 RUN BOARD-STEP SR-IRQ-ACKS @ 0 S" DI prevents acknowledgement" CHECK
 SR-IRQ-PENDING @ 4 AND 4 S" DI retains elapsed timer request" CHECK
 1 IFF1 ! 7100 RUN SR-IRQ-ACKS @ 1 S" later enable takes pending request" CHECK
 INSTALL-CPU 1 $E6 PORT! 3 $E4 PORT! 1 IFF1 ! $76 $8000 POKE
 7000 0 DO I 37 + 7000 MIN RUN 37 +LOOP
 ACK-TIME @ 6668 S" irregular RUN slicing preserves timer edge" CHECK
 RAM $A000 + C@ $41 S" sliced RUN invokes handler" CHECK
 MODEL-MK2 MODE-N80 MODEL! RESET-DEVICES
 ACTION-OF INT-ACKNOWLEDGE ['] NOOP = TRUE S" switching away restores CPU ack hook" CHECK
 ACTION-OF BOARD-STEP ['] DMA-BOARD-STEP = TRUE S" switching away restores board hook" CHECK
 MODEL-SR MODE-SR MODEL! SR-TEST-RESET ;
CREATE MODE-PROGRAM
 $3E C, $00 C, $D3 C, $33 C, $3A C, $00 C, $00 C, $32 C, $00 C, $A0 C,
 $3E C, $80 C, $D3 C, $33 C, $3A C, $00 C, $00 C, $32 C, $01 C, $A0 C, $76 C,
: TEST-GUEST-MODE-SWITCH ( -- )
 SR-TEST-RESET $A1 BASIC-ROM C! $C3 SR-BASIC-ROM C!
 MODE-PROGRAM RAM $8000 + 21 MOVE $8000 R.PC ! $F000 R.SP ! 250 RUN
 RAM $A000 + C@ $A1 S" guest OUT selects compatibility ROM" CHECK
 RAM $A001 + C@ $C3 S" guest OUT restores SR ROM" CHECK
 $33 SR-REG@ $80 S" guest leaves SR mode selected" CHECK ;
TEST-CONTROLLER TEST-PERIODS TEST-CPU TEST-GUEST-MODE-SWITCH FINISH BYE
