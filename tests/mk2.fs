\ SPDX-License-Identifier: GPL-3.0-or-later
INCLUDE src/all.fs
[UNDEFINED] MK2-CONTROL [IF] INCLUDE src/mk2.fs [THEN]
ALSO Z80 ALSO PC8001 DEFINITIONS DECIMAL
VARIABLE CHECKS VARIABLE FAILURES
: CHECK { got expected a n -- } 1 CHECKS +! got expected <> IF 1 FAILURES +! ." FAIL " a n TYPE ." got=" got . CR THEN ;
TRUE MK2-VIDEO-READY !
: TEST-MEMORY ( -- )
 EXP-NONE EXPANSION! MODEL-MK2 MODE-N80 MODEL!
 BASIC-ROM 24576 $A1 FILL BASIC-ROM 24576 + 8192 $B2 FILL RESET-DEVICES
 $0000 READ $A1 S" base ROM" CHECK $7FFF READ $B2 S" extension ROM upper boundary" CHECK
 $99 0 WRITE RAM C@ 0 S" ROM under RAM write disabled" CHECK
 0 $31 PORT! $6000 READ 255 S" external socket selected" CHECK
 $5FFF READ $A1 S" socket switch preserves BASIC" CHECK
 $10 $E2 PORT! $44 0 WRITE $55 $7FFF WRITE
 0 READ $A1 S" write-only retains ROM" CHECK $01 $E2 PORT!
 0 READ $44 S" independent RAM read" CHECK $7FFF READ $55 S" lower RAM upper boundary" CHECK
 $66 0 WRITE 0 READ $44 S" read-only blocks write" CHECK
 2 $31 PORT! $66 0 WRITE 0 READ $66 S" RAM mode overrides E2" CHECK
 0 $E2 PORT! 0 READ $66 S" RAMmode retains read priority" CHECK
 $77 $8000 WRITE $88 $BFFF WRITE 0 $5C PORT!
 $22 $8000 WRITE $33 $BFFF WRITE
 GRAPHICS-RAM C@ $22 S" VRAM lower boundary" CHECK
 GRAPHICS-RAM 16383 + C@ $33 S" VRAM upper boundary" CHECK
 0 $5F PORT! $8000 READ $77 S" upper RAM restored" CHECK $BFFF READ $88 S" upper RAM last byte" CHECK
 $80 $53 PORT! PORTS $53 + C@ $80 S" mask latch" CHECK
 FRAME-T 65080 S" frame duration" CHECK
 RESET-DEVICES RAM C@ $66 S" reset preserves RAM" CHECK GRAPHICS-RAM C@ $22 S" reset preserves VRAM" CHECK
 $31 PORT@ $B9 S" DIP2 read" CHECK
 MODEL-MK2 MODE-N MODEL! RESET-DEVICES $30 PORT@ $FE S" N mode switch" CHECK
 MODEL-MK2 MODE-N80 MODEL! RESET-DEVICES $30 PORT@ $FF S" N80 mode switch" CHECK
 0 $E2 PORT! $E2 PORT@ 255 S" E2 inverted readback" CHECK
 0 0 MK2-WAIT 1 S" M1 standard wait" CHECK 0 1 MK2-WAIT 0 S" standard data read" CHECK
 TRUE MK2-EXTRA-READ-WAIT ! 0 1 MK2-WAIT 1 S" additional data read wait" CHECK
 0 0 MK2-WAIT 1 S" added read wait does not double M1" CHECK
 0 2 MK2-WAIT 0 S" writes no wait" CHECK FALSE MK2-EXTRA-READ-WAIT !
 0 CYCLES ! 8 $31 PORT! 0 $5C PORT!
 $8000 1 MK2-WAIT 68 S" visible VRAM read reference wait" CHECK
 $BFFF 2 MK2-WAIT 68 S" visible VRAM write reference wait" CHECK
 $8000 0 MK2-WAIT 69 S" visible VRAM M1 adds fetch wait" CHECK
 TRUE MK2-EXTRA-READ-WAIT !
 $8000 0 MK2-WAIT 68 S" VRAM M1 extra-read mode uses reference total" CHECK
 FALSE MK2-EXTRA-READ-WAIT !
 FRAME-T 200 * 260 / 1+ CYCLES !
 $8000 1 MK2-WAIT 0 S" blank VRAM reference wait" CHECK
 $8000 0 MK2-WAIT 1 S" blank VRAM M1 normal wait" CHECK
 TRUE MK2-EXTRA-READ-WAIT !
 $8000 0 MK2-WAIT 1 S" blank VRAM M1 keeps manual minimum wait" CHECK
 FALSE MK2-EXTRA-READ-WAIT !
 MK2-POWER RAM C@ 0 S" cold power clears RAM" CHECK GRAPHICS-RAM C@ 0 S" cold power clears VRAM" CHECK
 MODEL-PC8001 MODE-N MODEL! RESET-DEVICES
 ACTION-OF MACHINE-IN ['] PC8001-PORT@ = TRUE S" switching back restores IO" CHECK
 0 1 MACHINE-WAIT 1 S" switching back restores initial wait" CHECK ;
TEST-MEMORY DEPTH 0 S" stack balanced" CHECK
: FINISH CHECKS @ . ." mkII checks, " FAILURES @ . ." failures" CR FAILURES @ IF -4699 THROW THEN ; FINISH BYE
