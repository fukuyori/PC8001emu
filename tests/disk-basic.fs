\ SPDX-License-Identifier: GPL-3.0-or-later
\ Optional test using user-supplied Disk BASIC media. No ROM or media bytes are bundled.
\ Reads the source image into memory; writes only .work/disk-basic-*.d88.
INCLUDE src/all.fs
ALSO Z80 ALSO PC8001 DEFINITIONS
VARIABLE CHECKS VARIABLE FAILURES
CREATE DISK-TEXT 2048 ALLOT VARIABLE DISK-TEXT#
CREATE BASIC-MEDIA 4096 ALLOT VARIABLE BASIC-MEDIA#
: CHECK { flag a n -- }
 1 CHECKS +! flag 0= IF 1 FAILURES +! ." FAIL " a n TYPE CR THEN ;
: DISK-SCREEN ( -- )
 0 DISK-TEXT# ! PORTS $30 + C@ 1 AND IF 80 ELSE 40 THEN { columns }
 ROWS 0 DO columns 0 DO
  VRAM J STRIDE * + I 80 columns / * + MEMORY@
  DISK-TEXT DISK-TEXT# @ + C! 1 DISK-TEXT# +!
 LOOP 10 DISK-TEXT DISK-TEXT# @ + C! 1 DISK-TEXT# +! LOOP ;
: DISK-HAS? ( a n -- flag )
 >R >R DISK-SCREEN DISK-TEXT DISK-TEXT# @ R> R> SEARCH NIP NIP ;
: DISK-FRAMES ( n -- ) 0 ?DO FRAME SOUND-DROP LOOP ;
: DISK-COMMAND ( a n -- ) TYPE-LINE 240 DISK-FRAMES ;
: CLEAR-DISK-SCREEN ( -- )
 S" PRINT 987654" DISK-COMMAND
 S" 987654" DISK-HAS? S" clear-screen marker is present" CHECK
 S" PRINT CHR$(12)" DISK-COMMAND
 S" 987654" DISK-HAS? 0= S" documented clear removes old output" CHECK
 S" Error" DISK-HAS? S" error" DISK-HAS? OR 0= S" clear command has no BASIC error" CHECK ;
: BOOT-BASIC { media length rom n -- }
 0 D88-EJECT DISK-OFF POWER-DEVICES rom n DISK-START media length 0 D88-MOUNT
 600 DISK-FRAMES
 S" Two surface disk version" DISK-HAS? S" Disk BASIC loaded from real disk ROM" CHECK
 S" 3" DISK-COMMAND
 S" NEC PC-8001 BASIC" DISK-HAS? S" BASIC banner after file-count input" CHECK
 S" Ok" DISK-HAS? S" Disk BASIC ready" CHECK
 S" MOUNT 1" DISK-COMMAND
 S" Disk not mounted" DISK-HAS? 0= S" guest MOUNT completes" CHECK ;
: ROUNDTRIP { rom n output outlen -- }
 ." Disk BASIC with " rom n TYPE CR
 BASIC-MEDIA BASIC-MEDIA# @ rom n BOOT-BASIC
 S" 10 PRINT 12345*2" DISK-COMMAND
 S\" SAVE \"ROKUTEST\"" DISK-COMMAND 360 DISK-FRAMES
 DRIVE-DIRTY @ S" guest SAVE writes the in-memory image" CHECK
 output outlen 0 D88-SAVE
 DRIVE-DIRTY @ 0= S" export clears dirty flag" CHECK
 output outlen rom n BOOT-BASIC
 S" NEW" DISK-COMMAND
 S\" LOAD \"ROKUTEST\"" DISK-COMMAND 360 DISK-FRAMES
 CLEAR-DISK-SCREEN S" LIST" DISK-COMMAND
 S" 10 PRINT 12345*2" DISK-HAS? S" guest LOAD restores program from exported disk" CHECK
 CLEAR-DISK-SCREEN S" RUN" DISK-COMMAND
 S"  24690" DISK-HAS? S" restored disk program executes" CHECK
 S" Error" DISK-HAS? S" error" DISK-HAS? OR 0= S" no BASIC error in final screen" CHECK
 0 D88-EJECT ;
: MEDIA-ARG ( -- )
 NEXT-ARG DUP 0= IF 2DROP S" roms/games/BASIC/PC-8001/N-BASIC System Disk PC-8034-2W.d88" THEN
 DUP 4095 > IF -4623 THROW THEN DUP BASIC-MEDIA# ! BASIC-MEDIA SWAP MOVE ;
MEDIA-ARG
S" roms/system/disk.rom" S" .work/disk-basic-0.d88" ROUNDTRIP
S" roms/system/mk2fr_disk.rom" S" .work/disk-basic-1.d88" ROUNDTRIP
DEPTH 0= S" balanced data stack" CHECK
CHECKS @ . ." Disk BASIC checks, " FAILURES @ . ." failures" CR
FAILURES @ [IF] -4626 THROW [THEN] BYE
