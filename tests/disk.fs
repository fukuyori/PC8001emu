\ SPDX-License-Identifier: GPL-3.0-or-later
INCLUDE src/machine.fs
ALSO Z80
: MAIN-PC ( -- address ) R.PC @ ;
: MAIN-CYCLES ( -- n ) CYCLES @ ;
PREVIOUS
INCLUDE src/disk.fs
ALSO PC8001 DEFINITIONS
VARIABLE CHECKS VARIABLE FAILURES
: CHECK { actual expected text len -- }
 actual expected <> IF ." FAIL " text len TYPE ." : " actual . ." != " expected . CR 1 FAILURES +! THEN
 1 CHECKS +! ;
: TEST-PPI ( -- )
 DISK-RESET TRUE DISK-ENABLED !
 $82 $FF DISK-HOST! \ host A output, B input, C output
 $82 $FF SUB-PORT! \ device A output, B input, C output
 $A5 $FC DISK-HOST! $FD SUB-PORT@ $A5 S" host A -> device B" CHECK
 $5A $FC SUB-PORT! $FD DISK-HOST@ $5A S" device A -> host B" CHECK
 $81 $FF DISK-HOST! $81 $FF SUB-PORT! \ both high C output and low C input
 $A0 $FE DISK-HOST! $FE SUB-PORT@ $0A S" host high nibble -> device low" CHECK
 $50 $FE SUB-PORT! $FE DISK-HOST@ $A5 S" device high nibble -> host low" CHECK
 $0D $FF DISK-HOST! $FE SUB-PORT@ $5E S" BSR set C6" CHECK
 $0C $FF DISK-HOST! $FE SUB-PORT@ $5A S" BSR reset C6" CHECK ;
: TEST-CPU ( -- )
 DISK-RESET TRUE DISK-ENABLED !
 \ A tiny user-authored device program: configure B output and return $3C through B.
 SUB-MEMORY { m }
 $3E m C! $90 m 1+ C! $D3 m 2 + C! $FF m 3 + C!
 $3E m 4 + C! $3C m 5 + C! $D3 m 6 + C! $FD m 7 + C! $76 m 8 + C!
 $92 $FF DISK-HOST! 128 DISK-RUN
 $FC DISK-HOST@ $3C S" real device CPU OUT through PPI" CHECK
 SUB-PC 9 S" device HALT PC" CHECK
 SUB-CYCLES 128 S" independent clock" CHECK ;
: TEST-MEMORY ( -- )
 DISK-RESET
 SUB-MEMORY C@ { original }
 $13 0 SUB-WRITE 0 SUB-READ original S" ROM writes ignored" CHECK
 $27 $4000 SUB-WRITE $4000 SUB-READ $27 S" device RAM writable" CHECK
 $37 $8000 SUB-WRITE $8000 SUB-READ 255 S" unmapped device memory" CHECK
 $FFFF SUB-READ 255 S" top of unmapped memory" CHECK ;
1264 CONSTANT TEST-IMAGE-SIZE
CREATE TEST-IMAGE TEST-IMAGE-SIZE ALLOT
: BUILD-IMAGE ( -- )
 TEST-IMAGE TEST-IMAGE-SIZE ERASE TEST-IMAGE-SIZE TEST-IMAGE $1C + LE32!
 $2B0 TEST-IMAGE $20 + LE32! $3D0 TEST-IMAGE $24 + LE32!
 2 0 DO 2 0 DO
  TEST-IMAGE $2B0 + J $120 * + I $90 * + { h }
  J h 1+ C! I 1+ h 2 + C! 2 h 4 + LE16! 128 h 14 + LE16!
  h 16 + 128 J 2* I + 1+ $11 * FILL
 LOOP LOOP ;
: SAVE-IMAGE ( -- ) TEST-IMAGE TEST-IMAGE-SIZE S" .work/disk-fixture.d88" WRITE-BLOB ;
: MOUNT-IMAGE ( -- ) SAVE-IMAGE S" .work/disk-fixture.d88" 0 D88-MOUNT ;
: BAD-IMAGE { expected -- }
 TEST-IMAGE TEST-IMAGE-SIZE ['] D88-CHECK CATCH DUP IF >R 2DROP R> THEN
 expected S" malformed D88 rejected" CHECK ;
: TEST-VALIDATION ( -- )
 BUILD-IMAGE TEST-IMAGE TEST-IMAGE-SIZE D88-CHECK
 1 TEST-IMAGE $1C + LE32! -4623 BAD-IMAGE
 BUILD-IMAGE $2A0 TEST-IMAGE $20 + LE32! -4623 BAD-IMAGE
 BUILD-IMAGE $FFFF TEST-IMAGE $2B0 + 14 + LE16! -4623 BAD-IMAGE
 BUILD-IMAGE 0 TEST-IMAGE $2B0 + 4 + LE16! -4623 BAD-IMAGE
 BUILD-IMAGE $10 TEST-IMAGE $1B + C! -4624 BAD-IMAGE
 BUILD-IMAGE MOUNT-IMAGE 0 DRIVE-READY? TRUE S" mounted drive ready" CHECK
 0 0 0 0 0 1 0 SECTOR-FIND 16 + C@ $11 S" sector lookup by CHRN" CHECK
 0 0 1 0 1 2 0 SECTOR-FIND 16 + C@ $44 S" opposite side CHRN" CHECK
 0 0 0 0 0 3 0 SECTOR-FIND 0 S" absent sector lookup" CHECK ;
CREATE READ-CMD $46 C, 0 C, 0 C, 0 C, 1 C, 0 C, 2 C, $1B C, 128 C,
CREATE WRITE-CMD $45 C, 0 C, 0 C, 0 C, 1 C, 0 C, 1 C, $1B C, 128 C,
: SEND-COMMAND { a n -- } n 0 DO a I + C@ FDC-DATA! LOOP ;
: DISCARD-RESULT ( -- ) 7 0 DO FDC-DATA@ DROP LOOP ;
: TEST-READ ( -- )
 DISK-RESET BUILD-IMAGE MOUNT-IMAGE
 READ-CMD 9 SEND-COMMAND FDC-STATUS $F0 S" read execution direction" CHECK
 128 0 DO FDC-DATA@ $11 S" first sector data" CHECK LOOP
 128 0 DO FDC-DATA@ $22 S" second sector data" CHECK LOOP
 FDC-STATUS $D0 S" result phase" CHECK
 FDC-DATA@ 0 S" ST0 normal" CHECK FDC-DATA@ 0 S" ST1 normal" CHECK FDC-DATA@ 0 S" ST2 normal" CHECK
 FDC-DATA@ 0 S" result cylinder" CHECK FDC-DATA@ 0 S" result head" CHECK
 FDC-DATA@ 2 S" result final sector" CHECK FDC-DATA@ 0 S" result size" CHECK
 FDC-STATUS $80 S" controller idle after result" CHECK
 READ-CMD 9 SEND-COMMAND FDC-DATA@ DROP FDC-TC FDC-STATUS $D0 S" terminal count ends execution" CHECK DISCARD-RESULT ;
: TEST-WRITE ( -- )
 DISK-RESET BUILD-IMAGE MOUNT-IMAGE
 WRITE-CMD 9 SEND-COMMAND FDC-STATUS $B0 S" write execution direction" CHECK
 128 0 DO I FDC-DATA! LOOP
 FDC-STATUS $D0 S" write result phase" CHECK DISCARD-RESULT
 0 0 0 0 0 1 0 SECTOR-FIND 16 + { a }
 128 0 DO a I + C@ I S" written sector data" CHECK LOOP
 DRIVE-DIRTY @ TRUE S" working copy dirty" CHECK
 S" .work/disk-export.d88" 0 D88-SAVE
 DRIVE-DIRTY @ 0 S" explicit export clears dirty" CHECK
 S" .work/disk-export.d88" 1 D88-MOUNT
 1 0 0 0 0 1 0 SECTOR-FIND 16 + 127 + C@ 127 S" exported data survives reload" CHECK
 S" .work/disk-fixture.d88" 1 D88-MOUNT
 1 0 0 0 0 1 0 SECTOR-FIND 16 + C@ $11 S" original image unchanged" CHECK
 FALSE 0 D88-WRITABLE! WRITE-CMD 9 SEND-COMMAND
 FDC-DATA@ $40 S" write protected ST0" CHECK FDC-DATA@ 2 S" write protected ST1" CHECK
 5 0 DO FDC-DATA@ DROP LOOP
 TRUE 0 D88-WRITABLE!
 0 D88-EJECT READ-CMD 9 SEND-COMMAND FDC-DATA@ $48 S" absent drive ST0" CHECK
 FDC-DATA@ 5 S" absent drive ST1" CHECK 5 0 DO FDC-DATA@ DROP LOOP ;
: TEST-COMMANDS ( -- )
 DISK-RESET BUILD-IMAGE MOUNT-IMAGE
 3 FDC-DATA! $DF FDC-DATA! 2 FDC-DATA! FDC-STATUS $80 S" specify returns idle" CHECK
 15 FDC-DATA! 0 FDC-DATA! 4 FDC-DATA! 8 FDC-DATA!
 FDC-DATA@ $20 S" seek interrupt status" CHECK FDC-DATA@ 4 S" seek cylinder" CHECK
 7 FDC-DATA! 0 FDC-DATA! 8 FDC-DATA!
 FDC-DATA@ $20 S" recalibrate status" CHECK FDC-DATA@ 0 S" recalibrate cylinder" CHECK
 4 FDC-DATA! 0 FDC-DATA! FDC-DATA@ $38 S" sense device ready track0" CHECK
 $4A FDC-DATA! 0 FDC-DATA!
 FDC-DATA@ 0 S" read ID status" CHECK 4 0 DO FDC-DATA@ DROP LOOP
 FDC-DATA@ 1 S" read ID sector" CHECK FDC-DATA@ 0 S" read ID size" CHECK
 $1F FDC-DATA! FDC-DATA@ $80 S" invalid command response" CHECK
 8 FDC-DATA! FDC-DATA@ $80 S" sense without pending seek" CHECK ;
: TEST-FORMAT ( -- )
 DISK-RESET BUILD-IMAGE MOUNT-IMAGE
 $4D FDC-DATA! 0 FDC-DATA! 0 FDC-DATA! 2 FDC-DATA! $1B FDC-DATA! $E5 FDC-DATA!
 2 0 DO 0 FDC-DATA! 0 FDC-DATA! I 1+ FDC-DATA! 0 FDC-DATA! LOOP
 FDC-DATA@ 0 S" format status" CHECK 6 0 DO FDC-DATA@ DROP LOOP
 0 0 0 0 0 1 0 SECTOR-FIND 16 + C@ $E5 S" format fills data" CHECK ;
: TEST-DELETED ( -- )
 DISK-RESET BUILD-IMAGE MOUNT-IMAGE
 0 0 0 0 0 1 0 SECTOR-FIND { h } 16 h 7 + C!
 READ-CMD 9 SEND-COMMAND 128 0 DO FDC-DATA@ DROP LOOP
 FDC-DATA@ $40 S" deleted mark mismatch ST0" CHECK FDC-DATA@ 0 S" deleted mark mismatch ST1" CHECK
 FDC-DATA@ $40 S" deleted mark mismatch ST2" CHECK 4 0 DO FDC-DATA@ DROP LOOP
 $66 READ-CMD C! READ-CMD 9 SEND-COMMAND
 128 0 DO FDC-DATA@ $22 S" SK skips deleted sector" CHECK LOOP
 DISCARD-RESULT
 $4C READ-CMD C! 1 READ-CMD 6 + C! READ-CMD 9 SEND-COMMAND
 128 0 DO FDC-DATA@ $11 S" read deleted sector" CHECK LOOP
 FDC-DATA@ 0 S" read deleted matching ST0" CHECK 6 0 DO FDC-DATA@ DROP LOOP
 $46 READ-CMD C! 2 READ-CMD 6 + C! ;
: TEST-CRC ( -- )
 DISK-RESET BUILD-IMAGE MOUNT-IMAGE
 0 0 0 0 0 1 0 SECTOR-FIND 8 + $20 SWAP C!
 READ-CMD 9 SEND-COMMAND 128 0 DO FDC-DATA@ DROP LOOP
 FDC-DATA@ $40 S" CRC abnormal ST0" CHECK
 FDC-DATA@ $20 S" CRC ST1" CHECK FDC-DATA@ $20 S" data CRC ST2" CHECK
 4 0 DO FDC-DATA@ DROP LOOP ;
: TEST-READ-ID-CYCLE ( -- )
 DISK-RESET BUILD-IMAGE MOUNT-IMAGE
 3 0 DO
  $4A FDC-DATA! 0 FDC-DATA! 5 0 DO FDC-DATA@ DROP LOOP
  FDC-DATA@ I 2 MOD 1+ S" read ID advances and wraps" CHECK FDC-DATA@ DROP
 LOOP ;
: TEST-UNSUPPORTED ( -- )
 DISK-RESET TRUE DISK-ENABLED !
 $C0 $FF ['] DISK-HOST! CATCH DUP IF >R 2DROP R> THEN
 -4621 S" unsupported 8255 mode rejected" CHECK
 $1E FDC-DATA! FDC-DATA@ $80 S" unknown opcode response" CHECK ;
CREATE TEST-ROM 2048 ALLOT
: TEST-START ( -- )
 TEST-ROM 2048 ERASE $76 TEST-ROM C!
 TEST-ROM 2048 S" .work/disk-test.rom" WRITE-BLOB
 DISK-OFF DISK-CONNECTED @ 0 S" disconnected flag" CHECK
 S" .work/disk-test.rom" DISK-START
 DISK-CONNECTED @ TRUE S" connected flag" CHECK
 128 DISK-RUN SUB-PC 1 S" started ROM actually executes" CHECK
 DISK-OFF $FC DISK-HOST@ 255 S" disconnected PPI open bus" CHECK ;
CREATE MAIN-PROGRAM
 $3E C, $82 C, $D3 C, $FF C, $3E C, $7B C, $D3 C, $FC C,
 $DB C, $FD C, $FE C, $2E C, $20 C, $FA C, $76 C,
CREATE SUB-PROGRAM
 $3E C, $82 C, $D3 C, $FF C, $DB C, $FD C, $FE C, $7B C,
 $20 C, $FA C, $EE C, $55 C, $D3 C, $FC C, $76 C,
: TEST-TWO-CPUS ( -- )
 BASIC-ROM 24576 ERASE MAIN-PROGRAM BASIC-ROM 15 MOVE RESET-MACHINE
 DISK-ROM 2048 ERASE SUB-PROGRAM DISK-ROM 15 MOVE DISK-RESET TRUE DISK-ENABLED !
 10 0 DO I 1+ 256 * SLICE LOOP
 MAIN-PC 15 S" main CPU handshake HALT" CHECK
 SUB-PC 15 S" sub CPU handshake HALT" CHECK
 MAIN-CYCLES 2560 2564 WITHIN TRUE S" main CPU clock whole instruction boundary" CHECK
 SUB-CYCLES MAIN-CYCLES S" sub CPU synchronized clock" CHECK
 $FD DISK-HOST@ $2E S" sub CPU reply crosses PPI" CHECK
 MAIN-CYCLES { before } DISK-RESET MAIN-CYCLES before S" sub reset does not reset main CPU" CHECK ;
CREATE SUB-READ-PROGRAM
 $F3 C, $21 C, $40 C, $00 C, $01 C, $FB C, $09 C, $ED C, $B3 C,
 $21 C, $00 C, $40 C, $01 C, $FB C, $00 C, $ED C, $B2 C,
 $21 C, $00 C, $41 C, $01 C, $FB C, $07 C, $ED C, $B2 C, $76 C,
: TEST-CPU-FDC ( -- )
 BUILD-IMAGE MOUNT-IMAGE DISK-ROM 2048 ERASE
 SUB-READ-PROGRAM DISK-ROM 26 MOVE READ-CMD DISK-ROM $40 + 9 MOVE
 DISK-RESET TRUE DISK-ENABLED ! 40000 DISK-RUN
 SUB-PC 26 S" device CPU FDC read reaches HALT" CHECK
 128 0 DO $4000 I + SUB-READ $11 S" CPU INIR first sector" CHECK LOOP
 128 0 DO $4080 I + SUB-READ $22 S" CPU INIR second sector" CHECK LOOP
 $4100 SUB-READ 0 S" CPU reads ST0" CHECK
 $4105 SUB-READ 2 S" CPU reads final R" CHECK
 FDC-STATUS $80 S" CPU consumes FDC result" CHECK ;
CREATE SCAN-CMD $51 C, 0 C, 0 C, 0 C, 1 C, 0 C, 1 C, $1B C, 1 C,
: SCAN-ONE { operation value -- st2 }
 operation SCAN-CMD C! SCAN-CMD 9 SEND-COMMAND
 128 0 DO value FDC-DATA! LOOP
 FDC-STATUS $D0 S" scan enters result" CHECK
 FDC-DATA@ DROP FDC-DATA@ DROP FDC-DATA@ 4 0 DO FDC-DATA@ DROP LOOP ;
: TEST-SCAN ( -- )
 DISK-RESET BUILD-IMAGE MOUNT-IMAGE
 $51 $11 SCAN-ONE 8 S" scan EQ hit" CHECK
 $51 $22 SCAN-ONE 4 S" scan EQ miss" CHECK
 $59 $22 SCAN-ONE 0 S" scan low accepted" CHECK
 $59 $11 SCAN-ONE 8 S" scan low equal hit" CHECK
 $59 $10 SCAN-ONE 4 S" scan low fails when disk greater" CHECK
 $5D $10 SCAN-ONE 0 S" scan high accepted" CHECK
 $5D $11 SCAN-ONE 8 S" scan high equal hit" CHECK
 $5D $22 SCAN-ONE 4 S" scan high fails when disk lower" CHECK
 $51 255 SCAN-ONE 4 S" scan FF is ordinary maximum value" CHECK
 2 SCAN-CMD 6 + C! $51 SCAN-CMD C! SCAN-CMD 9 SEND-COMMAND
 128 0 DO $22 FDC-DATA! LOOP FDC-PHASE @ 5 S" scan continues after first miss" CHECK
 128 0 DO $22 FDC-DATA! LOOP
 FDC-DATA@ DROP FDC-DATA@ DROP FDC-DATA@ 8 S" scan finds second sector" CHECK
 FDC-DATA@ DROP FDC-DATA@ DROP FDC-DATA@ 2 S" scan final R" CHECK FDC-DATA@ DROP
 1 SCAN-CMD 6 + C! ;
: TEST-TRACK-READ ( -- )
 DISK-RESET BUILD-IMAGE MOUNT-IMAGE
 0 0 0 0 0 1 0 SECTOR-FIND 2 + 9 SWAP C! \ deliberately nonsequential IDs
 $42 READ-CMD C! READ-CMD 9 SEND-COMMAND
 128 0 DO FDC-DATA@ $11 S" read track first physical sector" CHECK LOOP
 128 0 DO FDC-DATA@ $22 S" read track second physical sector" CHECK LOOP
 FDC-DATA@ DROP FDC-DATA@ DROP FDC-DATA@ DROP FDC-DATA@ DROP FDC-DATA@ DROP
 FDC-DATA@ 2 S" read track final physical R" CHECK FDC-DATA@ DROP
 $46 READ-CMD C! ;
: FORMAT-THREE ( -- )
 $4D FDC-DATA! 0 FDC-DATA! 1 FDC-DATA! 3 FDC-DATA! $1B FDC-DATA! $E5 FDC-DATA!
 3 0 DO 0 FDC-DATA! 0 FDC-DATA! I 1+ FDC-DATA! 1 FDC-DATA! LOOP ;
: TEST-REBUILD ( -- )
 DISK-RESET BUILD-IMAGE MOUNT-IMAGE
 FORMAT-THREE FDC-DATA@ 0 S" rebuilt format status" CHECK 6 0 DO FDC-DATA@ DROP LOOP
 0 IMAGE-SIZE@ 1792 S" rebuilt disk size" CHECK
 0 IMAGE@ 0 IMAGE-SIZE@ D88-CHECK
 0 IMAGE@ $24 + LE32@ 1504 S" next track offset moved" CHECK
 0 0 1 0 1 2 0 SECTOR-FIND 16 + C@ $44 S" other track data preserved" CHECK
 0 0 0 0 0 3 1 SECTOR-FIND DUP 0<> TRUE S" third sector created" CHECK
 14 + LE16@ 256 S" new sector length" CHECK
 15 FDC-DATA! 0 FDC-DATA! 1 FDC-DATA! 8 FDC-DATA! FDC-DATA@ DROP FDC-DATA@ DROP
 FORMAT-THREE FDC-DATA@ 0 S" format new track status" CHECK 6 0 DO FDC-DATA@ DROP LOOP
 0 IMAGE-SIZE@ 2608 S" new track grows disk" CHECK
 0 1 0 0 0 2 1 SECTOR-FIND 16 + C@ $E5 S" new track address and fill" CHECK
 0 0 1 0 1 1 0 SECTOR-FIND 16 + C@ $33 S" untouched side after append" CHECK
 0 IMAGE@ 0 IMAGE-SIZE@ D88-CHECK ;
: TEST-SCAN-MIXED ( -- )
 DISK-RESET BUILD-IMAGE MOUNT-IMAGE
 0 0 0 0 0 1 0 SECTOR-FIND 16 + { data }
 0 data C! $20 data 127 + C!
 $59 $11 SCAN-ONE 4 S" scan LE compares every byte, not just first difference" CHECK
 $20 data C! 0 data 127 + C!
 $5D $11 SCAN-ONE 4 S" scan GE compares every byte, not just first difference" CHECK ;
: TEST-FORMAT-ATOMIC ( -- )
 DISK-RESET BUILD-IMAGE MOUNT-IMAGE
 0 IMAGE@ { before } 0 IMAGE-SIZE@ { before-size }
 $4D FDC-DATA! 0 FDC-DATA! 1 FDC-DATA! 1 FDC-DATA! $1B FDC-DATA! $E5 FDC-DATA!
 0 FDC-DATA! 0 FDC-DATA! 1 FDC-DATA! 9 FDC-DATA!
 FDC-DATA@ $40 S" invalid format fails" CHECK 6 0 DO FDC-DATA@ DROP LOOP
 0 IMAGE@ before S" failed format preserves image allocation" CHECK
 0 IMAGE-SIZE@ before-size S" failed format preserves image length" CHECK
 0 0 0 0 0 1 0 SECTOR-FIND 16 + C@ $11 S" failed format preserves old data" CHECK
 0 IMAGE@ 0 IMAGE-SIZE@ D88-CHECK ;
TEST-PPI TEST-CPU TEST-MEMORY TEST-VALIDATION TEST-READ TEST-WRITE TEST-COMMANDS TEST-FORMAT
TEST-DELETED TEST-CRC TEST-READ-ID-CYCLE TEST-UNSUPPORTED TEST-START TEST-TWO-CPUS
TEST-CPU-FDC TEST-SCAN TEST-TRACK-READ TEST-REBUILD TEST-SCAN-MIXED TEST-FORMAT-ATOMIC
0 D88-EJECT 1 D88-EJECT
DEPTH 0 S" balanced data stack" CHECK
." Disk checks: " CHECKS @ . ." failures: " FAILURES @ . CR
FAILURES @ [IF] -4620 THROW [THEN] BYE
