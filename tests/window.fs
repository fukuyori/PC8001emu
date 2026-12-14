\ SPDX-License-Identifier: GPL-3.0-or-later
\ Optional test: opens the native window and PCM device, auto-closes after 180 frames.
INCLUDE src/all.fs
INCLUDE src/host.fs
ALSO GRAPHICS ALSO AUDIO ALSO Z80 ALSO PC8001 DEFINITIONS
POWER-DEVICES
180 HOST-LIMIT !
VARIABLE LAST-UNDERRUNS
: MEASURE-WRITE { data count -- written }
 HOST-PCM @ PCM-UNDERRUNS THROW { underruns }
 HOST-FRAMES @ 10 < underruns LAST-UNDERRUNS @ <> OR IF
  ." before frame " HOST-FRAMES @ . ." queued=" HOST-PCM-QUEUED . ." underruns=" underruns . CR
 THEN underruns LAST-UNDERRUNS ! data count REAL-WRITE ;
' MEASURE-WRITE IS HOST-PCM-WRITE
: MEASURE-WINDOW ( -- )
 HOST-LOOP
 HOST-FRAMES @ . ." emulated frames" CR
 1000 WINDOW-PAINT-WAIT . ." paint-wait" CR
 WINDOW-FRAMES . . ." painted-through/shown" CR
 HOST-PCM @ IF HOST-PCM @ PCM-QUEUED THROW . ." PCM queued" CR
  HOST-PCM @ PCM-UNDERRUNS THROW . ." PCM underruns" CR
 ELSE ." No PCM device opened" CR THEN
 SOUND-DROPPED @ . ." sound samples dropped" CR
 HOST-FRAMES @ 180 <> SOUND-DROPPED @ 0<> OR IF -4699 THROW THEN
 DEPTH IF -4699 THROW THEN ;
: WINDOW-TEST ( -- )
 ['] MEASURE-WINDOW CATCH ['] HOST-CLOSE KEEP-FIRST
 ['] HOST-SOUND-CLOSE KEEP-FIRST ['] TAPE-CLOSE KEEP-FIRST THROW ;
WINDOW-TEST BYE
