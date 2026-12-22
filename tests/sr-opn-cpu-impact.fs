\ SPDX-License-Identifier: MIT
\ Self-authored Z80 guest demonstrating observable Timer B effects.
\ Isolated IM1 harness: not the unfinished SR interrupt controller or a ROM boot.
INCLUDE src/cpu.fs
[DEFINED] NATIVE-OPN [IF]
 INCLUDE src/sr-opn-native.fs ALSO PC8001-OPN-NATIVE
[ELSE]
 INCLUDE src/sr-opn.fs ALSO PC8001-OPN
[THEN]
ALSO Z80 DEFINITIONS
VARIABLE CODE-POS VARIABLE SELECTED VARIABLE TIMER-START VARIABLE TIMER-DUE VARIABLE READ-AT
VARIABLE TEST-SCALE
: POKE ( value address -- ) RAM + C! ;
: BYTE, ( value -- ) CODE-POS @ POKE 1 CODE-POS +! ;
: WORD, ( value -- ) DUP 255 AND BYTE, 8 RSHIFT BYTE, ;
: LDA, ( byte -- ) $3E BYTE, BYTE, ;
: OUT, ( port -- ) $D3 BYTE, BYTE, ;
: REG, { value reg -- } reg LDA, $44 OUT, value LDA, $45 OUT, ;
: SOUND-OUT { value port -- }
 port 255 AND CASE
  $44 OF value SELECTED ! value CYCLES @ OPN4-ADDRESS! ENDOF
  $45 OF value CYCLES @ OPN4-DATA!
   SELECTED @ $27 = value 10 = AND IF
    CYCLES @ TIMER-START ! OPN4-NEXT TIMER-DUE !
    TIMER-DUE @ NEVER INT-SET
   THEN ENDOF
 ENDCASE ;
: SOUND-IN { port -- byte }
 port 255 AND $44 = IF CYCLES @ READ-AT ! CYCLES @ OPN4-STATUS@ ELSE 255 THEN ;
: FRESH ( -- )
 BUS-RESET PORTS-RESET RAM 65536 ERASE POWER-ON OPN4-RESET
 $8000 R.PC ! $F000 R.SP ! 1 R.IM ! 0 IFF1 ! 0 IFF2 !
 ['] SOUND-OUT PORT-OUT-XT ! ['] SOUND-IN PORT-IN-XT !
 0 TIMER-START ! 0 TIMER-DUE ! 0 READ-AT !
 $8000 CODE-POS ! ;
: SETUP-GUEST ( -- )
 TEST-SCALE @ CASE 6 OF $2D ENDOF 3 OF $2E ENDOF 2 OF $2F ENDOF -24 THROW ENDCASE
 LDA, $44 OUT, \ select the prescaler at guest tick14
 $03 BYTE, \ INC BC: six clocks of alignment, no outside clock adjustment
 110 0 DO 0 BYTE, LOOP
 1 $26 REG, 10 $27 REG, ;
: ASSERT= ( actual expected -- ) <> IF -4699 THROW THEN ;
: RUN-TO { target -- }
 BEGIN CYCLES @ target < WHILE
  CYCLES @ 4000 + target MIN RUN CYCLES @ OPN4-TO OPN4-DROP
 REPEAT ;
: COMMON-RESULT ( -- )
 TIMER-START @ 532 ASSERT=
 CYCLES @ OPN4-TO OPN4-DROPPED @ 0 ASSERT=
 ." scale=" TEST-SCALE @ . ." timer-start=" TIMER-START @ . ." timer-deadline=" TIMER-DUE @ . ;
: TEST-IRQ ( -- )
 FRESH SETUP-GUEST $21 BYTE, 0 WORD, $FB BYTE,
 CODE-POS @ { loop-address } $23 BYTE, $C3 BYTE, loop-address WORD,
 $22 $38 POKE 0 $39 POKE $90 $3A POKE $76 $3B POKE
 400000 RUN-TO COMMON-RESULT
 ." ISR-counter=" RAM $9000 + C@ RAM $9001 + C@ 8 LSHIFT OR . CR
 HALTED @ 1 ASSERT= ;
: TEST-POLL ( -- )
 FRESH SETUP-GUEST
 $01 BYTE, 5630 WORD, \ LD BC,5630
 $0B BYTE, $78 BYTE, $B1 BYTE, $20 BYTE, $FB BYTE, \ DEC BC / LD A,B / OR C / JR NZ
 $DB BYTE, $44 BYTE, $32 BYTE, $9002 WORD, $76 BYTE,
 150000 RUN-TO COMMON-RESULT
 READ-AT @ 146928 ASSERT=
 ." status-read-at=" READ-AT @ . ." guest-stored-status=" RAM $9002 + C@ . CR
 HALTED @ 1 ASSERT= ;
[DEFINED] IMPACT-SCALE [IF] IMPACT-SCALE [ELSE] 3 [THEN] TEST-SCALE !
TEST-IRQ TEST-POLL
[DEFINED] NATIVE-OPN [IF] OPN4-CLOSE [THEN]
DEPTH 0 ASSERT= BYE
