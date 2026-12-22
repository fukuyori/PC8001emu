\ SPDX-License-Identifier: GPL-3.0-or-later
\ Private system media; all guest writes and exports use .work copies.
INCLUDE src/all.fs
INCLUDE src/sr-audio.fs
ALSO Z80 ALSO PC8001 DEFINITIONS DECIMAL
VARIABLE CHECKS VARIABLE FAILURES VARIABLE CONFIG VARIABLE DEVICE
CREATE DISK-TEXT 2048 ALLOT VARIABLE DISK-TEXT#
CREATE OUTPUT-PATH 128 ALLOT VARIABLE OUTPUT-PATH#
CREATE CASE-STAGE 2 ALLOT
: CHECK { flag a n -- }
 1 CHECKS +! flag 0= IF 1 FAILURES +! ." FAIL " a n TYPE CR THEN ;
: DISK-SCREEN ( -- )
 0 DISK-TEXT# ! $30 SR-REG@ 1 AND IF 80 ELSE 40 THEN { columns }
 ROWS 0 DO columns 0 DO
  VRAM J STRIDE * + I 80 columns / * + VIDEO-MEMORY@
  DISK-TEXT DISK-TEXT# @ + C! 1 DISK-TEXT# +!
 LOOP 10 DISK-TEXT DISK-TEXT# @ + C! 1 DISK-TEXT# +! LOOP ;
: DISK-HAS? ( a n -- flag )
 >R >R DISK-SCREEN DISK-TEXT DISK-TEXT# @ R> R> SEARCH NIP NIP ;
: DISK-FRAMES ( n -- ) 0 ?DO FRAME SOUND-DROP LOOP ;
: CONSUME ( -- ) MODEL-ID @ MODEL-SR = IF SR-AUDIO-SYNC ELSE SOUND-TICK THEN SOUND-DROP ;
: COMMAND ( a n -- ) 2DUP TYPE CR TYPE-LINE 240 DISK-FRAMES ;
: CLEAR-TEXT ( -- )
 S" PRINT 987654" COMMAND S" 987654" DISK-HAS? S" clear-screen marker visible" CHECK
 S" PRINT CHR$(12)" COMMAND S" 987654" DISK-HAS? 0= S" clear-screen marker removed" CHECK
 S" Error" DISK-HAS? S" error" DISK-HAS? OR 0= S" clear-screen command accepted" CHECK ;
: DEVICE-ROM ( -- a n ) DEVICE @ IF S" roms/system/mk2fr_disk.rom" ELSE S" roms/system/disk.rom" THEN ;
: MEDIA ( -- a n )
 CONFIG @ CASE
  0 OF S" roms/games/BASIC/PC-8001/N-BASIC System Disk PC-8034-2W.d88" ENDOF
  1 OF S" roms/games/BASIC/PC-8001mkII/N80-BASIC System Disk.d88" ENDOF
  2 OF S" roms/games/BASIC/PC-8001/N-BASIC System Disk PC-8034-2W.d88" ENDOF
  3 OF S" roms/games/BASIC/PC-8001mkII/N80-BASIC System Disk.d88" ENDOF
  4 OF S" roms/games/BASIC/PC-8001mkIISR/N80SR-BASIC System Disk PC-8037SR.d88" ENDOF
 ENDCASE ;
: SELECT-CONFIG ( -- )
 CONFIG @ 2 < IF MODEL-MK2 CONFIG @ ELSE MODEL-SR CONFIG @ 2 - THEN MODEL! ;
: COPY-INPUT ( -- )
 MEDIA 33554432 READ-BLOB { data size }
 data size S" .work/mk2-sr-disk-input.d88" WRITE-BLOB data FREE THROW ;
: MAKE-OUTPUT ( -- )
 S" .work/mk2-sr-disk-" DUP OUTPUT-PATH# ! OUTPUT-PATH SWAP MOVE
 CONFIG @ 2* DEVICE @ + [CHAR] 0 + OUTPUT-PATH OUTPUT-PATH# @ + C! 1 OUTPUT-PATH# +!
 S" .d88" OUTPUT-PATH OUTPUT-PATH# @ + SWAP MOVE 4 OUTPUT-PATH# +! ;
: RECORD-STAGE ( phase -- )
 CASE-STAGE 1+ C! CONFIG @ 2* DEVICE @ + [CHAR] 0 + CASE-STAGE C!
 CASE-STAGE 2 S" .work/mk2-sr-disk-stage.txt" WRITE-BLOB ;
: BOOT-BASIC { media length -- }
 MODEL-AUDIO-CLOSE 0 D88-EJECT DISK-OFF SELECT-CONFIG POWER-DEVICES
 ['] CONSUME IS SOUND-SYNC
 ." selected model/mode=" MODEL-ID @ . MODEL-MODE @ . CR
 DEVICE-ROM DISK-START media length 0 D88-MOUNT 600 DISK-FRAMES
 CONFIG @ CASE
  0 OF S" Two surface disk version" ENDOF 1 OF S" N-80 Disk version" ENDOF
  2 OF S" Two surface disk version" ENDOF 3 OF S" N-80 Disk version" ENDOF
  4 OF S" N80SR-BASIC Disk version" ENDOF
 ENDCASE DISK-HAS? S" expected Disk BASIC loader" CHECK
 S" 3" COMMAND
 MODEL-MODE @ CASE MODE-N OF S" NEC PC-8001 BASIC" ENDOF
  MODE-N80 OF S" NEC N-80 BASIC" ENDOF MODE-SR OF S" NEC N80SR-BASIC" ENDOF
 ENDCASE DISK-HAS? S" expected BASIC banner" CHECK
 S" Ok" DISK-HAS? S" Disk BASIC ready" CHECK
 MODEL-MODE @ MODE-SR <> IF
  S" MOUNT 1" COMMAND S" Disk not mounted" DISK-HAS? 0= S" legacy guest mount completes" CHECK
 THEN ;
: ROUNDTRIP { config-index device-index -- }
 config-index CONFIG ! device-index DEVICE !
 CONFIG @ config-index = S" intended machine configuration selected" CHECK
 DEVICE @ device-index = S" intended device ROM selected" CHECK
 COPY-INPUT MAKE-OUTPUT
 ." configuration=" config-index . ." device=" device-index . ." output=" OUTPUT-PATH OUTPUT-PATH# @ TYPE CR
 [CHAR] S RECORD-STAGE
 S" .work/mk2-sr-disk-input.d88" BOOT-BASIC
 S" 10 PRINT 12345*2" COMMAND
 OUTPUT-PATH OUTPUT-PATH# @ 0 D88-SAVE
 DRIVE-DIRTY @ 0= S" clean baseline before SAVE" CHECK
 S\" SAVE \"ROKU3506\"" COMMAND 360 DISK-FRAMES
 DRIVE-DIRTY @ S" guest SAVE writes working image" CHECK
 S" Error" DISK-HAS? S" error" DISK-HAS? OR 0= S" SAVE reports no BASIC error" CHECK
 S" Ok" DISK-HAS? S" SAVE returns to prompt" CHECK
 OUTPUT-PATH OUTPUT-PATH# @ 0 D88-SAVE DRIVE-DIRTY @ 0= S" export clears dirty state" CHECK
 [CHAR] E RECORD-STAGE
 OUTPUT-PATH OUTPUT-PATH# @ BOOT-BASIC
 S" NEW" COMMAND S\" LOAD \"ROKU3506\"" COMMAND 360 DISK-FRAMES
 CLEAR-TEXT S" LIST" COMMAND
 S" 10 PRINT 12345*2" DISK-HAS? S" LOAD restores exported program" CHECK
 S" PRINT CHR$(12)" COMMAND S" RUN" COMMAND
 S"  24690" DISK-HAS? S" loaded program executes" CHECK
 S" Error" DISK-HAS? S" error" DISK-HAS? OR 0= S" no BASIC error" CHECK
 SOUND-DROPPED @ 0= S" audio consumed without drops" CHECK
 0 D88-EJECT [CHAR] C RECORD-STAGE
 ." completed configuration=" config-index . ." device=" device-index . CR ;
: TEST-ALL ( -- ) 5 0 DO 2 0 DO J I ROUNDTRIP LOOP LOOP ;
TEST-ALL MODEL-AUDIO-CLOSE DISK-OFF
DEPTH 0= S" balanced stack" CHECK
CHECKS @ . ." mkII/SR disk checks, " FAILURES @ . ." failures" CR
FAILURES @ [IF] -4626 THROW [THEN] BYE
