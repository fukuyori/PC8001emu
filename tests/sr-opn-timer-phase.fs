\ SPDX-License-Identifier: MIT
\ Diagnostic sweep: measure differences, do not silently accept them.
INCLUDE src/sr-opn.fs
ALSO PC8001-OPN ALSO PC88-OPN-PHASE
ALSO FORTH DEFINITIONS
: F-RESET OPN4-RESET ;
: F-TO OPN4-TO ;
: F-ADDRESS! OPN4-ADDRESS! ;
: F-REG! { value reg -- } reg OPN4-NOW @ OPN4-ADDRESS! value OPN4-NOW @ OPN4-DATA! ;
: F-NEXT OPN4-NEXT ;
: F-TICKS OPN4-I-PHASE OPH-TICKS@ ;
PREVIOUS PREVIOUS PREVIOUS DEFINITIONS
INCLUDE src/sr-opn-native.fs
ALSO PC8001-OPN-NATIVE DEFINITIONS
VARIABLE CASES VARIABLE DIFFERENCES VARIABLE BAD-PERIOD VARIABLE MAX-DIFFERENCE
: N-REG! { value reg -- } reg OPN4-NOW @ OPN4-ADDRESS! value OPN4-NOW @ OPN4-DATA! ;
: SCALE! { scale -- }
 scale 6 <> IF scale 3 = IF $2E ELSE $2F THEN { address }
  address 0 F-ADDRESS! address 0 OPN4-ADDRESS!
 THEN ;
: CASE-AT { start scale | f-first n-first f-second n-second period delta phase -- }
 F-RESET OPN4-RESET scale SCALE!
 start F-TO start OPN4-TO F-TICKS 15 AND TO phase
 1 $26 F-REG! 10 $27 F-REG! 1 $26 N-REG! 10 $27 N-REG!
 F-NEXT TO f-first OPN4-NEXT TO n-first
 f-first F-TO n-first OPN4-TO
 F-NEXT TO f-second OPN4-NEXT TO n-second
 255 192 * scale * TO period
 f-second f-first - period <> n-second n-first - period <> OR IF 1 BAD-PERIOD +! THEN
 n-first f-first - TO delta
 1 CASES +! delta IF 1 DIFFERENCES +! THEN
 delta ABS MAX-DIFFERENCE @ MAX MAX-DIFFERENCE !
 ." scale=" scale . ." start=" start . ." forth-phase=" phase .
 ." forth-first=" f-first . ." native-first=" n-first . ." delta=" delta .
 ." forth-period=" f-second f-first - . ." native-period=" n-second n-first - . CR ;
: SWEEP ( -- )
 3 0 DO I CASE 0 OF 6 ENDOF 1 OF 3 ENDOF 2 SWAP ENDCASE { scale }
  1153 0 DO I scale CASE-AT LOOP
 LOOP ;
SWEEP OPN4-CLOSE
." cases=" CASES @ . ." differences=" DIFFERENCES @ .
." bad-periods=" BAD-PERIOD @ . ." max-abs-delta=" MAX-DIFFERENCE @ . CR
: FINISH
 BAD-PERIOD @ DEPTH 1 <> OR IF -4699 THROW THEN
 [DEFINED] REQUIRE-TIMER-MATCH [IF] DIFFERENCES @ IF -4699 THROW THEN [THEN]
; FINISH BYE
