\ Shared by make.fs and the tests: the machine, a line at a time to FORTH SIGMA, memory.
INCLUDE src/all.fs
INCLUDE src/host.fs
INCLUDE src/sr-audio.fs
ALSO GRAPHICS ALSO Z80 ALSO PC8001 DEFINITIONS
INCLUDE roms/sigma-storm-sr/storm-map.fs
: FR 0 ?DO FRAME SOUND-DROP LOOP ;
: BYTE! RAM + C! ;
: W16! 2DUP BYTE! SWAP 8 RSHIFT SWAP 1+ BYTE! ;
: W16@ DUP MEMORY@ SWAP 1+ MEMORY@ 8 LSHIFT OR ;
: R16@ RAM + DUP C@ SWAP 1+ C@ 8 LSHIFT OR ;
\ The interpreter ends every line in a trap, which this undoes before saving.
CREATE TRAP-WAS 16 ALLOT
: TRAP-ON RAM $88F8 + TRAP-WAS 16 MOVE
 $53ED $88F8 W16! $8010 $88FA W16! $013E $88FC W16!
 $32 $88FE BYTE! $DFFF $88FF W16! $FE18 $8901 W16! ;
: START-TEXT { a n -- }
 a RAM $8402 + n MOVE 13 $8402 n + BYTE! 10 $8403 n + BYTE! 0 $8404 n + BYTE!
 $8402 $888C W16! $8300 $8888 W16! 0 $DFFF BYTE!
 $8702 R.SP ! $8502 R.IY ! $891F R.PC ! 0 HALTED ! ;
: RUN-TEXT ( a n -- ) START-TEXT
 900 0 DO 1 FR $DFFF MEMORY@ IF UNLOOP EXIT THEN LOOP
 ." timeout " R.PC @ . TEXT-SCREEN -4100 THROW ;
\ What the first part of the cassette leaves in the RAM under the ROM.
: LOW-LOAD S" roms/sigma-storm-sr/storm.low" SLURP-FILE RAM SWAP MOVE ;
: STORM-BOOT ( image n -- )
 MODEL-AUDIO-RESTORE MODEL-SR MODE-SR MODEL! DISK-OFF POWER-DEVICES 180 FR S" MON" TYPE-LINE 50 FR
 SLURP-FILE RAM $8888 + SWAP MOVE LOW-LOAD $88B0 R.PC ! 60 FR TRAP-ON ;
: SNAP RENDER 200 0 DO PIXELS I 640 * + DISPLAY-PIXELS I 1280 * + 640 MOVE PIXELS I 640 * + DISPLAY-PIXELS I 1280 * 640 + + 640 MOVE LOOP 640 400 GFX-INIT DISPLAY-PIXELS 640 400 PALETTE 0 0 -1 GFX-INDEXED SAVE-PNG ;
: ALIVE { a n size -- k } 0 n 0 DO a I size * + RAM + C@ 0<> - LOOP ;
: INFO ." clock " S-CLOCK R16@ . ." frames " S-FRAMES R16@ . ." load " S-LOAD MEMORY@ .
 ." foes " S-FOES S-MAXFOE 18 ALIVE . ." shots " S-SHOTS S-MAXSHOT 4 ALIVE . ." bullets " S-BULLETS S-MAXBUL 9 ALIVE .
 ." fired " S-FIRED MEMORY@ . ." kills " S-KILLED MEMORY@ . ." hurt " S-HURTS MEMORY@ .
 ." ship " S-PXH MEMORY@ . S-PYH MEMORY@ . HEX R.PC @ . DECIMAL CR ;
\ Starts the game and gives up at once when no frame is drawn. GO begins to play from the title.
: STORM-RUN S" roms/sigma-storm-sr/storm.bin" STORM-BOOT S" STORM" START-TEXT 150 FR
 INFO S-FRAMES R16@ 0= IF ." NOT RUNNING" CR TEXT-SCREEN MODEL-AUDIO-CLOSE BYE THEN ;
: GO 9 6 KEY-DOWN 12 FR KEYS-UP 12 FR ;
\ The address of a VAR of the game, found through the dictionary: S" LIVES" CELL-OF
\ Read past the memory map, for the screen may be in the way
: SAME? { a n head | m -- f } head RAM + C@ n <> IF FALSE EXIT THEN
 n 5 MIN TO m TRUE m 0 DO a I + C@ head 1+ I + RAM + C@ = AND LOOP ;
: CELL-OF { a n | h -- addr } $8899 R16@ TO h
 BEGIN h $FFFF = IF a n TYPE ."  is not a word" CR -4674 THROW THEN a n h SAME? 0= WHILE h 6 + R16@ TO h REPEAT h 9 + ;
: V@ CELL-OF R16@ DUP 32767 > IF 65536 - THEN ;
: V! CELL-OF W16! ;
: STATUS ." lives " S" LIVES" V@ . ." score " S" SCORE" V@ . ." bombs " S" BOMBS" V@ . ." power " S" POWER" V@ .
 ." time " S" TIME" V@ . ." phase " S" PHASE" V@ . ." ended " S" ENDED" V@ . ." dead " S-DEAD MEMORY@ . INFO ;
VARIABLE BAD#
: OK? ( f a n -- ) ROT IF ." ok    " ELSE ." WRONG " 1 BAD# +! THEN TYPE CR ;
: FINISH BAD# @ IF ." FAILED" ELSE ." PASSED" THEN CR MODEL-AUDIO-CLOSE BYE ;
\ An empty stage in which nothing comes by itself, and the ship can be hit.
: QUIET 60 S" NEXTW" V! 0 S" TIME" V! 0 S" PHASE" V! 12 FR S-FOES S-MAXFOE 18 * 0 DO 0 OVER I + BYTE! LOOP DROP
 S-BULLETS RAM + S-MAXBUL 9 * ERASE 0 S-INV BYTE! ;
\ Enemy type at x, y from the ship, standing still but for its own word.
: PUT-FOE { type x y | e -- } S-FOES TO e e 18 0 DO 0 OVER I + BYTE! LOOP DROP
 S-PXH MEMORY@ x + e 3 + BYTE! S-PYH MEMORY@ y + e 5 + BYTE! 9 e 17 + BYTE! 1 e 14 + BYTE! type e BYTE! ;
: PUT-BULLET { x y | b -- } S-BULLETS RAM + TO b b 9 ERASE 2 b C! S-PXH MEMORY@ x + b 2 + C! S-PYH MEMORY@ y + b 6 + C! ;
CREATE HIST 65536 CELLS ALLOT HIST 65536 CELLS ERASE
\ n fields with the program counter noted every 256 T-states or so, for profile.py; before each runs xt.
: PROFILE { n xt -- } n 0 DO xt EXECUTE
 512 0 DO CYCLES @ 256 + SLICE SOUND-DROP 1 HIST R.PC @ $FFFF AND CELLS + +! LOOP
 CYCLES @ FRAME-END ! LOOP
 65536 0 DO HIST I CELLS + @ ?DUP IF ." PC " I . . CR THEN LOOP ;
