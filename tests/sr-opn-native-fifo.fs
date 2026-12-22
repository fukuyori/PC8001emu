\ SPDX-License-Identifier: MIT
\ Raw API capacity and resumption tests, alongside adapter-level tests.
INCLUDE src/sr-opn-native.fs
ALSO AUDIO ALSO PC8001-OPN-NATIVE DEFINITIONS
INCLUDE tests/sr-opn-pattern.fs
4800 CONSTANT N-FRAMES
CREATE EXPECTED N-FRAMES 16 * ALLOT
CREATE ACTUAL N-FRAMES 16 * ALLOT
VARIABLE CHECKS VARIABLE FAILURES
: CHECK { actual expected a n -- }
 1 CHECKS +! actual expected <> IF 1 FAILURES +! ." FAIL " a n TYPE
 ." got=" actual . ." expected=" expected . CR THEN ;
: RAW-RUN ( target a cap -- events frames reached )
 >R >R >R OPN4-I-PARTS 0 R> R> R> OPN4-I-HANDLE @ SND-CHIP-RUN THROW ;
: TEST-FIFO { | reached frames done -- }
 OPN4-RESET PATCH
 400000 EXPECTED N-FRAMES RAW-RUN
 400000 S" full run reaches target" CHECK
 N-FRAMES S" full run frame count" CHECK 0 S" no events" CHECK
 OPN4-RESET PATCH
 400000 ACTUAL 0 RAW-RUN TO reached TO frames DROP
 frames 0 S" zero output capacity" CHECK
 reached 400000 < TRUE S" FIFO bound stops before target" CHECK
 OPN4-I-HANDLE @ SND-CHIP-TIME THROW reached S" stopped chip time" CHECK
 99 1 400000 OPN4-I-HANDLE @ SND-CHIP-WRITE
 -528 S" full FIFO write rejected" CHECK
 OPN4-I-HANDLE @ SND-CHIP-TIME THROW reached S" rejected write preserves time" CHECK
 88 0 400000 OPN4-I-HANDLE @ SND-CHIP-INPUT
 -528 S" full FIFO input rejected" CHECK
 1 400000 OPN4-I-HANDLE @ SND-CHIP-READ
 -528 S" full FIFO read rejected" CHECK DROP
 0 TO done
 BEGIN done N-FRAMES < WHILE
  400000 ACTUAL done 16 * + 1 RAW-RUN TO reached TO frames DROP
  frames 1 S" micro drain returns one frame" CHECK
  frames +TO done
 REPEAT
 reached 400000 S" micro drain reaches target" CHECK
 EXPECTED N-FRAMES 16 * ACTUAL N-FRAMES 16 * COMPARE
 0 S" resumed parts PCM byte-identical" CHECK
 400000 ACTUAL 1 RAW-RUN
 400000 S" empty drain time" CHECK 0 S" no hidden frames" CHECK DROP ;
CREATE EVENTS 6 32 * ALLOT
: LE64! { value a -- } 8 0 DO value I 8 * RSHIFT 255 AND a I + C! LOOP ;
: EVENT! { tick opcode port value index -- }
 EVENTS index 32 * + { a }
 tick a LE64! opcode a 8 + LE64! port a 16 + LE64! value a 24 + LE64! ;
: TEST-EVENTS { | used got reached done committed -- }
 0 0 0 7 0 EVENT! 0 0 1 0 1 EVENT! 0 1 0 17 2 EVENT!
 100000 1 0 34 3 EVENT! 400000 1 1 51 4 EVENT! 400000 0 0 15 5 EVENT!
 OPN4-RESET PATCH
 EVENTS 6 400000 EXPECTED N-FRAMES OPN4-I-HANDLE @ SND-CHIP-RUN THROW
 400000 S" events full target" CHECK
 N-FRAMES S" events full frames" CHECK 6 S" all event records committed" CHECK
 OPN4-RESET PATCH
 EVENTS 6 400000 ACTUAL 0 OPN4-I-HANDLE @ SND-CHIP-RUN THROW
 TO reached TO got TO used
 used 4 S" partial run commits only events before capacity boundary" CHECK
 BEGIN done N-FRAMES < WHILE
  EVENTS used 32 * + 6 used - 400000 ACTUAL done 16 * + 1
  OPN4-I-HANDLE @ SND-CHIP-RUN THROW TO reached TO got TO committed
  committed +TO used got +TO done
 REPEAT
 used 6 S" resume commits remaining events once" CHECK
 reached 400000 S" event resume target" CHECK
 EXPECTED N-FRAMES 16 * ACTUAL N-FRAMES 16 * COMPARE
 0 S" opcode0/1 resume PCM byte-identical" CHECK
 1 400000 OPN4-I-HANDLE @ SND-CHIP-READ THROW
 51 S" same-tick input then address read" CHECK ;
TEST-FIFO TEST-EVENTS OPN4-CLOSE
DEPTH 0 S" stack balanced" CHECK
CHECKS @ . ." native FIFO checks; " FAILURES @ . ." failures" CR
: FINISH FAILURES @ IF -4699 THROW THEN ; FINISH BYE
