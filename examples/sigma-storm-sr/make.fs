\ Compiles storm.gen with FORTH SIGMA itself and keeps the memory as storm.bin.
INCLUDE examples/sigma-storm-sr/tests/lib.fs
S" roms/sigma-storm-sr/storm.img" STORM-BOOT
VARIABLE BAD
: DEPTH-OK $8888 W16@ $8300 <> IF ." stack not empty" CR 1 BAD ! THEN ;
\ An unknown word or a nesting error leaves the compiler flag or the text on the screen.
: LINES { a n | s -- }
 a TO s
 a n + a ?DO I C@ 10 = IF
  $8893 W16@ { was }
  s I s - 2DUP RUN-TEXT DEPTH-OK
  s C@ [CHAR] : = $8893 W16@ was = AND $888F MEMORY@ 0<> OR IF ." FAILED: " 1 BAD ! THEN TYPE ."   " $8893 W16@ . CR  I 1+ TO s THEN LOOP ;
S" roms/sigma-storm-sr/storm.gen" SLURP-FILE LINES
TEXT-SCREEN
TRAP-WAS RAM $88F8 + 16 MOVE
$8893 W16@ 1+ DUP ." dictionary ends " . ." free to C000 " $C000 SWAP - . CR
: KEEP { | f } S" roms/sigma-storm-sr/storm.bin" W/O CREATE-FILE THROW TO f
 RAM $8888 + $DE00 $8888 - f WRITE-FILE THROW f CLOSE-FILE THROW ;
: DONE BAD @ IF ." COMPILE FAILED" ELSE KEEP ." COMPILED" THEN CR ;
DONE
MODEL-AUDIO-CLOSE BYE
