\ SPDX-License-Identifier: GPL-3.0-or-later
\ User-supplied Mappy D88 is read into memory; no game/ROM bytes are bundled.
\ SR real-ROM, native OPN path. Private evidence goes only under .work/.
INCLUDE src/all.fs
INCLUDE src/sr-audio.fs
REQUIRE-GRAPHICS
ALSO GRAPHICS ALSO Z80 ALSO PC8001-OPN-NATIVE ALSO PC8001 DEFINITIONS DECIMAL
VARIABLE MAPPY-SAMPLES VARIABLE MAPPY-NONZERO VARIABLE MAPPY-PEAK VARIABLE MAPPY-CLIPPED
VARIABLE MAPPY-CHECKS
CREATE MAPPY-TITLE 128000 ALLOT
: MAPPY-CHECK { flag a n -- }
 flag 0= IF ." FAIL " a n TYPE CR -4699 THROW THEN 1 MAPPY-CHECKS +! ;
: MAPPY-STATS-RESET ( -- )
 0 MAPPY-SAMPLES ! 0 MAPPY-NONZERO ! 0 MAPPY-PEAK ! 0 MAPPY-CLIPPED ! ;
: MAPPY-CONSUME { | data count sample -- }
 SR-AUDIO-SYNC SOUND-BUFFER TO count TO data
 count MAPPY-SAMPLES +!
 count 0 ?DO
  data I 2* + LE16@ DUP $8000 AND IF 65536 - THEN TO sample
  sample IF 1 MAPPY-NONZERO +! THEN
  sample ABS MAPPY-PEAK @ MAX MAPPY-PEAK !
  sample 32767 = sample -32768 = OR IF 1 MAPPY-CLIPPED +! THEN
 LOOP SOUND-DROP ;
: MAPPY-FRAMES ( n -- ) 0 ?DO FRAME LOOP ;
: MAPPY-BOOT ( -- )
 MODEL-AUDIO-CLOSE 0 D88-EJECT DISK-OFF
 MODEL-SR MODE-SR MODEL! POWER-DEVICES
 ['] MAPPY-CONSUME IS SOUND-SYNC MAPPY-STATS-RESET
 S" roms/system/disk.rom" DISK-START
 S" roms/games/1986/PC-8001mkIISR/Mappy (1986)(Dempa).d88" 0 D88-MOUNT
 6000 MAPPY-FRAMES RENDER ;
: MAPPY-START ( -- )
 MAPPY-STATS-RESET 32 TYPE-CHAR 360 MAPPY-FRAMES RENDER ;
\ The game reads keypad row 0; cursor-key row 8 does not move this player.
: MAPPY-LEFT ( n -- ) KEYS-UP 0 4 KEY-DOWN MAPPY-FRAMES KEYS-UP RENDER ;
: MAPPY-RIGHT ( n -- ) KEYS-UP 0 6 KEY-DOWN MAPPY-FRAMES KEYS-UP RENDER ;
: MAPPY-STEP ( -- ) 10 MAPPY-LEFT 10 MAPPY-RIGHT 120 MAPPY-FRAMES RENDER ;
: MAPPY-SNAPSHOT ( path n -- )
 RENDER SCREEN DRAW-TO 640 200 GFX-INIT
 PIXELS 640 200 PALETTE 0 0 -1 GFX-INDEXED SAVE-PNG ;
: MAPPY-REPORT ( -- )
 ." PC=" R.PC @ . ." frame=" FRAMES @ . ." samples=" MAPPY-SAMPLES @ .
 ." nonzero=" MAPPY-NONZERO @ . ." peak=" MAPPY-PEAK @ . ." clipped=" MAPPY-CLIPPED @ .
 ." dropped=" SOUND-DROPPED @ . CR ;
: MAPPY-CLOSE ( -- ) KEYS-UP MODEL-AUDIO-CLOSE 0 D88-EJECT DISK-OFF ;
\ Observe blue/cyan mouse pixels on the starting floor, excluding the HUD,
\ paintings and the blue object farther left. No game memory is inspected.
: MAPPY-PLAYER-X { | sx count shade -- x }
 0 TO sx 0 TO count RENDER
 185 164 DO 440 300 DO
  PIXELS J 640 * + I + C@ TO shade
  shade 1 = shade 5 = OR IF sx I + TO sx count 1+ TO count THEN
 LOOP LOOP
 count 0> S" visible blue player on starting floor" MAPPY-CHECK sx count / ;
: MAPPY-TITLE-DIFF { | changed -- n }
 0 TO changed RENDER 200 0 DO 512 0 DO
  PIXELS J 640 * + I + C@ MAPPY-TITLE J 640 * + I + C@ <>
  IF changed 1+ TO changed THEN
 LOOP LOOP changed ;
: MAPPY-AUDIO-CHECK ( -- )
 MAPPY-SAMPLES @ 0> S" interval generated PCM" MAPPY-CHECK
 MAPPY-NONZERO @ 0> S" interval PCM is nonzero" MAPPY-CHECK
 MAPPY-PEAK @ 0> S" interval PCM amplitude" MAPPY-CHECK
 MAPPY-CLIPPED @ 0= S" interval PCM has no saturated samples" MAPPY-CHECK
 SOUND-DROPPED @ 0= S" no PCM overflow including key input" MAPPY-CHECK ;
: MAPPY-SMOKE { | initial idle leftx rightx prior-cycles -- }
 0 MAPPY-CHECKS !
 MAPPY-BOOT S" .work/mappy-title.png" MAPPY-SNAPSHOT MAPPY-REPORT
 MAPPY-AUDIO-CHECK PIXELS MAPPY-TITLE 128000 MOVE
 300 MAPPY-FRAMES
 MAPPY-TITLE-DIFF 0= S" introduction stays without start input (HUD excluded)" MAPPY-CHECK
 MAPPY-START S" .work/mappy-start.png" MAPPY-SNAPSHOT MAPPY-REPORT
 MAPPY-AUDIO-CHECK
 MAPPY-TITLE-DIFF 10000 > S" SPACE changes introduction into maze" MAPPY-CHECK
 MAPPY-PLAYER-X TO initial 30 MAPPY-FRAMES MAPPY-PLAYER-X TO idle
 ." player start=" initial . ." neutral=" idle . CR
 idle initial - ABS 4 < S" no-input interval does not move player" MAPPY-CHECK
 10 MAPPY-LEFT MAPPY-PLAYER-X TO leftx S" .work/mappy-left.png" MAPPY-SNAPSHOT
 ." keypad4 player=" leftx . CR
 idle leftx - 12 > S" keypad4 moves player left from idle position" MAPPY-CHECK
 10 MAPPY-RIGHT MAPPY-PLAYER-X TO rightx S" .work/mappy-right.png" MAPPY-SNAPSHOT
 ." keypad6 player=" rightx . CR
 rightx leftx - 12 > S" keypad6 moves player right from left position" MAPPY-CHECK
 MAPPY-STATS-RESET CYCLES @ TO prior-cycles
 120 MAPPY-FRAMES S" .work/mappy-checkpoint1.png" MAPPY-SNAPSHOT MAPPY-REPORT
 CYCLES @ prior-cycles > S" CPU continues at checkpoint one" MAPPY-CHECK MAPPY-AUDIO-CHECK
 MAPPY-STATS-RESET CYCLES @ TO prior-cycles
 300 MAPPY-FRAMES S" .work/mappy-checkpoint2.png" MAPPY-SNAPSHOT MAPPY-REPORT
 CYCLES @ prior-cycles > S" CPU continues at checkpoint two" MAPPY-CHECK MAPPY-AUDIO-CHECK
 MAPPY-CLOSE DEPTH 0= S" balanced stack" MAPPY-CHECK
 MAPPY-CHECKS @ . ." Mappy checks passed" CR ;
PREVIOUS PREVIOUS PREVIOUS PREVIOUS DEFINITIONS
[UNDEFINED] COMPAT-LIBRARY [IF] ALSO PC8001 MAPPY-SMOKE PREVIOUS BYE [THEN]

