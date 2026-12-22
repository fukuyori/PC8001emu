\ SPDX-License-Identifier: MIT
\ Remaining adapter boundary contracts. No ROM or host device.
INCLUDE src/sr-opn-native.fs
ALSO AUDIO ALSO PC8001-OPN-NATIVE DEFINITIONS
INCLUDE tests/sr-opn-pattern.fs
VARIABLE CHECKS VARIABLE FAILURES
: CHECK { actual expected a n -- }
 1 CHECKS +! actual expected <> IF 1 FAILURES +! ." FAIL " a n TYPE
 ." got=" actual . ." expected=" expected . CR THEN ;
: NEGATIVE-TIME -1 OPN4-TO ;
: TOO-LARGE 9223372036854775501 OPN4-TO ;
: INVALID-VALUE 256 0 2000 OPN4-INPUT! ;
: INVALID-LINE 1 2 2000 OPN4-INPUT! ;
: CLOSED-TO OPN4-NOW @ OPN4-TO ;
: STATE-UNCHANGED ( -- )
 OPN4-NOW @ 1000 S" rejected request preserves adapter time" CHECK
 OPN4-I-HANDLE @ SND-CHIP-TIME THROW 1000 S" rejected request preserves chip time" CHECK
 OPN4-SAMPLES @ 12 S" rejected request preserves sample count" CHECK
 OPN4-BUFFER NIP 12 S" rejected request preserves buffer count" CHECK ;
: TEST-REJECT ( -- )
 OPN4-RESET PATCH 1000 OPN4-TO
 ['] NEGATIVE-TIME CATCH -9011 S" negative time rejected" CHECK STATE-UNCHANGED
 ['] TOO-LARGE CATCH -9011 S" near-limit time rejected before rendering" CHECK STATE-UNCHANGED
 ['] INVALID-VALUE CATCH -24 S" invalid input byte rejected before advancing" CHECK STATE-UNCHANGED
 ['] INVALID-LINE CATCH -24 S" invalid input line rejected before advancing" CHECK STATE-UNCHANGED ;
: TEST-DC-TAIL ( -- )
 OPN4-RESET PATCH 200000 OPN4-TO OPN4-DROP
 OPN4-I-DC @ ABS { before }
 FALSE OPN4-I-PRESENT ! 210000 OPN4-TO
 OPN4-I-DC @ ABS before < TRUE S" muted DC history decays" CHECK
 OPN4-BUFFER { a n } 0 { peak }
 n 0 DO a I 2* + DUP C@ SWAP 1+ C@ 8 LSHIFT OR
  DUP 32767 > IF 65536 - THEN ABS peak MAX TO peak LOOP
 n 120 S" mute preserves sample cadence" CHECK
 peak before 16 RSHIFT 8 / 1+ <= TRUE S" mute contains bounded DC tail only" CHECK
 TRUE OPN4-I-PRESENT ! OPN4-RESET OPN4-I-DC @ 0 S" reset clears DC history" CHECK ;
: DO-THROW -7777 THROW ;
: TEST-OWNER ( -- )
 OPN4-RESET 1000 OPN4-TO OPN4-I-HANDLE @ { owner }
 OPN4-OPEN OPN4-I-HANDLE @ owner S" repeated open keeps owner" CHECK
 ['] DO-THROW CATCH -7777 S" arbitrary THROW caught" CHECK
 owner SND-CHIP-TIME THROW 1000 S" THROW preserves chip" CHECK
 OPN4-CLOSE ['] CLOSED-TO CATCH -521 S" closed adapter cannot advance" CHECK
 64 0 DO OPN4-RESET 1000 OPN4-TO OPN4-CLOSE LOOP
 OPN4-RESET OPN4-I-HANDLE @ 0> TRUE S" repeated reset/close has no slot leak" CHECK ;
TEST-REJECT TEST-DC-TAIL TEST-OWNER OPN4-CLOSE
DEPTH 0 S" stack balanced" CHECK
CHECKS @ . ." native boundary checks; " FAILURES @ . ." failures" CR
: FINISH FAILURES @ IF -4699 THROW THEN ; FINISH BYE
