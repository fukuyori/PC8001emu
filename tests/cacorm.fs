\ SPDX-License-Identifier: GPL-3.0-or-later
\ Optional smoke test: sigma tests/cacorm.fs d88|cmt|wav user-media-path
\ Only test logic is distributed. The user supplies all ROMs and game media.
INCLUDE src/all.fs
REQUIRE-GRAPHICS
ALSO GRAPHICS ALSO Z80 ALSO PC8001 DEFINITIONS
VARIABLE GAME-MODE CREATE GAME-MEDIA 4096 ALLOT VARIABLE GAME-MEDIA#
CREATE TITLE-PIXELS 640 200 * ALLOT VARIABLE CHECKS
: GAME-CHECK { flag text len -- }
 flag 0= IF ." FAIL " text len TYPE CR -4699 THROW THEN 1 CHECKS +! ;
: GAME-FRAMES ( n -- ) 0 ?DO FRAME SOUND-DROP LOOP ;
: GAME-ARGS ( -- )
 NEXT-ARG 2DUP S" d88" COMPARE 0= IF 2DROP 0 ELSE
  2DUP S" cmt" COMPARE 0= IF 2DROP 1 ELSE
   S" wav" COMPARE 0= IF 2 ELSE -4603 THROW THEN
  THEN
 THEN GAME-MODE !
 NEXT-ARG DUP 0> OVER 4095 <= AND S" media path provided" GAME-CHECK
 DUP GAME-MEDIA# ! GAME-MEDIA SWAP MOVE ;
: GAME-LOAD ( -- )
 DISK-OFF POWER-DEVICES
 GAME-MODE @ 0= IF
  S" roms/system/disk.rom" DISK-START GAME-MEDIA GAME-MEDIA# @ 0 D88-MOUNT
  1200 GAME-FRAMES
 ELSE
  120 GAME-FRAMES S" MON" TYPE-LINE 60 GAME-FRAMES
  GAME-MEDIA GAME-MEDIA# @ TAPE-LOAD
  GAME-MODE @ 2 = IF WAV-FRAMING-ERRORS @ 0= S" WAV framing errors are zero" GAME-CHECK THEN
  S" L" TYPE-LINE
  \ Respect the actual tape timeline, including leader and silence.
  TAPE-EVENT# @ 1- TAPE-EVENT @ FRAME-T / 600 + GAME-FRAMES
  TAPE-NEXT @ TAPE-EVENT# @ = S" ROM monitor consumes all tape events" GAME-CHECK
  $8100 MEMORY@ $F5 = $8101 MEMORY@ $E5 = AND $8102 MEMORY@ $D5 = AND
  S" monitor loads the observed program entry bytes" GAME-CHECK
  S" G8100" TYPE-LINE 600 GAME-FRAMES
 THEN ;
: GAME-SMOKE { | lit changed -- }
 R.PC @ $8100 $A000 WITHIN S" CPU executes the loaded game" GAME-CHECK
 RENDER PIXELS TITLE-PIXELS 640 200 * MOVE
 640 200 * 0 DO PIXELS I + C@ IF 1 +TO lit THEN LOOP
 lit 500 > S" game title renders visible pixels" GAME-CHECK
 32 TYPE-CHAR 120 GAME-FRAMES RENDER
 640 200 * 0 DO PIXELS I + C@ TITLE-PIXELS I + C@ <> IF 1 +TO changed THEN LOOP
 changed 1000 > S" SPACE changes title into the observed game screen" GAME-CHECK
 SCREEN DRAW-TO 640 200 GFX-INIT PIXELS 640 200 PALETTE 0 0 -1 GFX-INDEXED
 GAME-MODE @ CASE
  0 OF S" .work/cacorm-d88-smoke.png" ENDOF
  1 OF S" .work/cacorm-cmt-smoke.png" ENDOF
  2 OF S" .work/cacorm-wav-smoke.png" ENDOF
 ENDCASE SAVE-PNG
 0 D88-EJECT TAPE-EJECT
 DEPTH 0= S" balanced data stack" GAME-CHECK
 CHECKS @ . ." Cacorm smoke checks passed" CR ;
GAME-ARGS GAME-LOAD GAME-SMOKE BYE
