\ SPDX-License-Identifier: GPL-3.0-or-later
\ Requires user-supplied N-BASIC/font and both 2-KiB device ROMs. No ROM bytes are patched.
INCLUDE src/all.fs
ALSO DISK-Z80
: DEVICE-BUS-BYTE ( -- byte ) BUS-BYTE @ ;
PREVIOUS
ALSO Z80 ALSO PC8001 DEFINITIONS
VARIABLE CHECKS VARIABLE FAILURES
CREATE ROM-SCREEN 2048 ALLOT VARIABLE ROM-SCREEN#
: CHECK { actual expected name len -- }
 1 CHECKS +! actual expected <> IF ." FAIL " name len TYPE ." : " actual . ." != " expected . CR 1 FAILURES +! THEN ;
: CAPTURE-SCREEN ( -- )
 0 ROM-SCREEN# ! PORTS $30 + C@ 1 AND IF 80 ELSE 40 THEN { columns }
 ROWS 0 DO columns 0 DO
  VRAM J STRIDE * + I 80 columns / * + MEMORY@
  ROM-SCREEN ROM-SCREEN# @ + C! 1 ROM-SCREEN# +!
 LOOP 10 ROM-SCREEN ROM-SCREEN# @ + C! 1 ROM-SCREEN# +! LOOP ;
: SCREEN-HAS? ( a n -- flag ) >R >R ROM-SCREEN ROM-SCREEN# @ R> R> SEARCH NIP NIP ;
: ROM-BOOT { name len -- }
 ." Device ROM: " name len TYPE CR
 DISK-OFF POWER-DEVICES name len DISK-START
 DEVICE-BUS-BYTE 0 S" PC-80S31 interrupt acknowledge bus is NOP" CHECK
 600 0 DO FRAME LOOP CAPTURE-SCREEN
 S" NEC PC-8001 BASIC" SCREEN-HAS? TRUE S" N-BASIC initial banner" CHECK
 S" Ok" SCREEN-HAS? TRUE S" N-BASIC ready after disk initialization" CHECK
 FDC-STATUS $80 S" FDC idle after absent-media initialization" CHECK
 SUB-PC $C1 $F0 WITHIN TRUE S" firmware returned to host command wait" CHECK
 PPI-LATCHES 7 + C@ $91 S" firmware configured device PPI" CHECK
 DRIVE-IMAGES @ 0 S" no disk image mounted" CHECK DRIVE-IMAGES CELL+ @ 0 S" no second disk image mounted" CHECK
 ."   mainPC=" R.PC @ . ." subPC=" SUB-PC . ." frames=" FRAMES @ . CR ;
S" roms/system/disk.rom" ROM-BOOT
S" roms/system/mk2fr_disk.rom" ROM-BOOT
DEPTH 0 S" balanced data stack" CHECK
." Device ROM checks: " CHECKS @ . ." failures: " FAILURES @ . CR
FAILURES @ [IF] -4626 THROW [THEN] BYE
