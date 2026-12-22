\ SPDX-License-Identifier: GPL-3.0-or-later
\ Optional test. Supply a private Mario Bros. Special T88 as the argument.
\ No game image or code is distributed with this test.
INCLUDE src/all.fs
REQUIRE-GRAPHICS
ALSO GRAPHICS ALSO Z80 ALSO PC8001 DEFINITIONS DECIMAL
CREATE MARIO-MEDIA 4096 ALLOT VARIABLE MARIO-MEDIA# VARIABLE MARIO-CHECKS
VARIABLE MARIO-PCM-SAMPLES VARIABLE MARIO-PCM-ACTIVE
CREATE MARIO-TITLE 128000 ALLOT
: MARIO-CHECK { flag text n -- }
 1 MARIO-CHECKS +! flag 0= IF ." FAIL " text n TYPE CR -4699 THROW THEN ;
: MARIO-MEDIA! { path n -- }
 n 0> n 4095 <= AND S" private media path provided" MARIO-CHECK
 path MARIO-MEDIA n MOVE n MARIO-MEDIA# ! ;
: MARIO-PCM ( -- )
 SOUND-BUFFER { data count } count MARIO-PCM-SAMPLES +!
 count 0 ?DO data I 2* + LE16@ IF 1 MARIO-PCM-ACTIVE +! THEN LOOP SOUND-DROP ;
: MARIO-FRAMES ( n -- ) 0 ?DO FRAME MARIO-PCM LOOP ;
: MARIO-CONSUME ( -- ) SOUND-TICK SOUND-DROP ;
: MARIO-SNAPSHOT { path n -- }
 RENDER 640 200 GFX-INIT PIXELS 640 200 PALETTE 0 0 -1 GFX-INDEXED path n SAVE-PNG ;
: MARIO-BOOT ( -- )
 EXP-NONE EXPANSION! MODEL-MK2 MODE-N80 MODEL! DISK-OFF POWER-DEVICES
 ['] MARIO-CONSUME IS SOUND-SYNC 120 MARIO-FRAMES
 MARIO-MEDIA MARIO-MEDIA# @ TAPE-LOAD
 S\" CLOAD \"*\"" TYPE-LINE 700 MARIO-FRAMES
 S" RUN" TYPE-LINE
 TAPE-EVENT# @ 1- TAPE-EVENT @ FRAME-T / 600 + MARIO-FRAMES
 ['] SOUND-TICK IS SOUND-SYNC
 TAPE-NEXT @ TAPE-EVENT# @ = S" loader consumes complete tape timeline" MARIO-CHECK
 SOUND-DROPPED @ 0= S" loading produces no dropped sound samples" MARIO-CHECK ;
: MARIO-HOLD { character frames -- }
 character ASCII-KEY { row bit shifted }
 KEYS-UP row bit KEY-DOWN shifted IF 8 6 KEY-DOWN THEN
 frames MARIO-FRAMES KEYS-UP ;
: MARIO-START ( character -- ) 8 MARIO-HOLD 120 MARIO-FRAMES ;
: MARIO-STEP ( character frames -- ) MARIO-HOLD 30 MARIO-FRAMES ;
: MARIO-MATRIX-STEP { row bit frames -- }
 KEYS-UP row bit KEY-DOWN frames MARIO-FRAMES KEYS-UP ;
: MARIO-RIGHT ( frames -- ) 0 6 ROT MARIO-MATRIX-STEP ;
: MARIO-LEFT ( frames -- ) 0 4 ROT MARIO-MATRIX-STEP ;
: MARIO-JUMP ( -- ) 9 6 8 MARIO-MATRIX-STEP ;
\ The initial phase has one player in this lower field, outside the edge pipes.
\ Confirmed from the private snapshots; no game code or RAM locations are used.
: MARIO-PLAYER-X { | x -- n }
 640 TO x 200 170 DO 608 32 DO PIXELS J 640 * + I + C@ IF x I MIN TO x THEN LOOP LOOP x ;
: MARIO-PLAYER-Y { | y -- n }
 200 TO y 200 170 DO 608 32 DO PIXELS J 640 * + I + C@ IF y J MIN TO y THEN LOOP LOOP y ;
: MARIO-RAM-PC? ( -- flag ) R.PC @ DUP READ-ENTRY + RAM DUP 65536 + WITHIN ;
: MARIO-SMOKE { | idle-x idle-y right-x changed -- }
 RENDER PIXELS MARIO-TITLE 128000 MOVE
 S" .work/mario-special-title.png" MARIO-SNAPSHOT
 60 MARIO-FRAMES RENDER
 128000 0 DO PIXELS I + C@ MARIO-TITLE I + C@ <> IF 1 +TO changed THEN LOOP
 ." title idle changed pixels=" changed . CR
 32 MARIO-START 360 MARIO-FRAMES RENDER 0 TO changed
 128000 0 DO PIXELS I + C@ MARIO-TITLE I + C@ <> IF 1 +TO changed THEN LOOP
 changed 2000 > S" SPACE enters observed phase-one play screen" MARIO-CHECK
 MARIO-RAM-PC? S" CPU executes loaded RAM" MARIO-CHECK
 S" .work/mario-special-play.png" MARIO-SNAPSHOT
 0 MARIO-PCM-SAMPLES ! 0 MARIO-PCM-ACTIVE !
 MARIO-PLAYER-X TO idle-x MARIO-PLAYER-Y TO idle-y
 idle-x 608 < S" player visible in initial lower playfield" MARIO-CHECK
 30 MARIO-FRAMES RENDER
 MARIO-PLAYER-X idle-x - ABS 4 <= S" no-input player position stays stable" MARIO-CHECK
 6 MARIO-RIGHT RENDER MARIO-PLAYER-X TO right-x
 right-x idle-x 8 + > S" keypad6 moves player right" MARIO-CHECK
 S" .work/mario-special-right-final.png" MARIO-SNAPSHOT
 6 MARIO-LEFT RENDER
 MARIO-PLAYER-X right-x 8 - < S" keypad4 moves player left" MARIO-CHECK
 MARIO-JUMP RENDER
 MARIO-PLAYER-Y idle-y 4 - < S" SPACE raises player sprite" MARIO-CHECK
 S" .work/mario-special-jump-final.png" MARIO-SNAPSHOT
 600 MARIO-FRAMES RENDER
 MARIO-RAM-PC? S" game continues executing loaded RAM" MARIO-CHECK
 MARIO-PCM-SAMPLES @ 0> S" gameplay generates PCM" MARIO-CHECK
 MARIO-PCM-ACTIVE @ 0> S" gameplay produces nonzero PCM" MARIO-CHECK
 SOUND-DROPPED @ 0= S" gameplay PCM consumed without drops" MARIO-CHECK
 ." gameplay PCM samples=" MARIO-PCM-SAMPLES @ . ." active=" MARIO-PCM-ACTIVE @ . CR
 S" .work/mario-special-continue-final.png" MARIO-SNAPSHOT ;
[UNDEFINED] COMPAT-LIBRARY [IF]
NEXT-ARG MARIO-MEDIA! MARIO-BOOT MARIO-SMOKE
TAPE-EJECT
DEPTH 0= S" stack balanced" MARIO-CHECK
MARIO-CHECKS @ . ." Mario Special compatibility checks passed" CR BYE
[THEN]
