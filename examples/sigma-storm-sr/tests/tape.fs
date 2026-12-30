\ Loads the real cassette with its startup script, then checks that the game is drawing.
\ sigma examples/sigma-storm-sr/tests/tape.fs --headless --script roms/scripts/sigma-storm-sr.boot
TRUE CONSTANT NO-APP-START
INCLUDE pc8001.fs
ALSO GRAPHICS ALSO Z80 ALSO PC8001 DEFINITIONS
INCLUDE roms/sigma-storm-sr/storm-map.fs
: W16@ DUP MEMORY@ SWAP 1+ MEMORY@ 8 LSHIFT OR ;
: CHECK-TAPE
 MODEL-AUDIO-RESTORE APP-SOURCE-ROOT APP-SOURCE-ROOT# @ APP-ROOT APP-ROOT# APP-STORE
 APP-DEFAULTS APP-PARSE APP-BODY
 400 0 DO FRAME SOUND-DROP LOOP
 ." FRAMES " S-FRAMES W16@ DUP . 40 < IF TEXT-SCREEN -4672 THROW THEN
 ." TAPE OK" CR TAPE-EJECT APP-EJECT-DISKS MODEL-AUDIO-CLOSE ;
CHECK-TAPE BYE
