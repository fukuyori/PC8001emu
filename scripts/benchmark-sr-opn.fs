\ SPDX-License-Identifier: MIT
\ Self-authored FM3 (all twelve operators active) + SSG3/noise/envelope.
[DEFINED] NATIVE-OPN [IF]
 INCLUDE src/sr-opn-native.fs ALSO PC8001-OPN-NATIVE
[ELSE]
 INCLUDE src/sr-opn.fs ALSO PC8001-OPN
[THEN]
DEFINITIONS DECIMAL
: BREG! { value reg -- } reg OPN4-NOW @ OPN4-ADDRESS! value OPN4-NOW @ OPN4-DATA! ;
: BPATCH
 3 0 DO
  7 $B0 I + BREG! $22 $A4 I + BREG! $69 I 20 * + $A0 I + BREG!
  4 0 DO
   1 $30 I 4 * + J + BREG! 32 $40 I 4 * + J + BREG!
   31 $50 I 4 * + J + BREG! 0 $60 I 4 * + J + BREG!
   0 $70 I 4 * + J + BREG! 15 $80 I 4 * + J + BREG!
  LOOP $F0 I OR $28 BREG!
 LOOP
 100 0 BREG! 0 1 BREG! 130 2 BREG! 0 3 BREG! 170 4 BREG! 0 5 BREG!
 7 6 BREG! 0 7 BREG! 16 8 BREG! 14 9 BREG! 13 10 BREG!
 10 11 BREG! 0 12 BREG! 10 13 BREG! ;
: BENCH { | start hash a count -- }
 OPN4-RESET BPATCH UTIME DROP TO start
 62 0 DO I 1+ 65080 * 4000000 MIN OPN4-TO
  OPN4-BUFFER TO count TO a count 2* 0 DO hash a I + C@ + $FFFFFFFF AND TO hash LOOP
  OPN4-DROP
 LOOP
 ." us=" UTIME DROP start - . ." samples=" OPN4-SAMPLES @ .
 ." dropped=" OPN4-DROPPED @ . ." checksum=" hash . CR ;
BENCH BENCH BENCH
[DEFINED] NATIVE-OPN [IF] OPN4-CLOSE [THEN]
BYE
