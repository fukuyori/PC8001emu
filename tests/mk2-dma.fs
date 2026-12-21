\ SPDX-License-Identifier: GPL-3.0-or-later
\ Artificial ROM/RAM patterns; tests the selected DMA and display bus.
INCLUDE src/all.fs
[UNDEFINED] MK2-CONTROL [IF] INCLUDE src/mk2.fs [THEN]
[UNDEFINED] MK2-RENDER [IF] INCLUDE src/mk2-video.fs [THEN]
ALSO Z80 ALSO PC8001 DEFINITIONS DECIMAL
VARIABLE CHECKS VARIABLE FAILURES VARIABLE RECEIVED
: CHECK { actual expected a n -- }
 1 CHECKS +! actual expected <> IF 1 FAILURES +! ." FAIL " a n TYPE CR THEN ;
: CAPTURE-DMA ( byte channel -- ) DROP RECEIVED ! ;
: INPUT-DMA ( channel -- byte ) DROP $5A ;
' CAPTURE-DMA IS DMA-DELIVER ' INPUT-DMA IS DMA-SOURCE
: DMA-ONE { address kind -- }
 address 0 DMA-ADDRESS ! kind 14 LSHIFT 0 DMA-COUNT ! 1 DMA-MODE !
 1 0 DMA-TRANSFER 1 S" one DMA byte transferred" CHECK ;
: TEST-BUS ( -- )
 EXP-NONE EXPANSION! MODEL-MK2 MODE-N80 MODEL!
 RAM 65536 ERASE BASIC-ROM 32768 $B5 FILL RESET-DEVICES
 $A5 0 PHYSICAL-RAM!
 0 READ $B5 S" CPU reads ROM" CHECK
 0 2 DMA-ONE RECEIVED @ $A5 S" DMA reads physical RAM under ROM" CHECK
 0 1 DMA-ONE 0 PHYSICAL-RAM@ $5A S" DMA writes physical RAM under ROM" CHECK
 0 READ $B5 S" DMA write preserves CPU ROM" CHECK
 $11 $8000 PHYSICAL-RAM! $22 GRAPHICS-RAM C!
 0 $5C PORT! $8000 READ $22 S" CPU window selects graphics RAM" CHECK
 $8000 2 DMA-ONE RECEIVED @ $11 S" DMA bypasses graphics window" CHECK
 $8000 1 DMA-ONE $8000 PHYSICAL-RAM@ $5A S" DMA writes main RAM behind graphics" CHECK
 GRAPHICS-RAM C@ $22 S" DMA write preserves graphics data" CHECK
 $41 $8000 PHYSICAL-RAM! $42 GRAPHICS-RAM C!
 FONT-ROM 8192 ERASE PCG-RAM 2048 ERASE $80 PCG-RAM $41 8 * + C!
 78 CRT-PARAMS C! 0 CRT-PARAMS 1+ C! 7 CRT-PARAMS 2 + C!
 $40 CRT-PARAMS 4 + C! 1 PORTS $30 + C! 1 DISPLAY-ON ! 4 DMA-MODE !
 $8000 DMA-FRAME-BASE ! 0 $8050 PHYSICAL-RAM! $48 $8051 PHYSICAL-RAM!
 $8000 VIDEO-MEMORY@ $41 S" display reads main RAM behind graphics" CHECK
 RENDER PIXELS C@ 2 S" rendered glyph uses display bus" CHECK
 MODEL-PC8001 MODE-N MODEL! RESET-DEVICES
 ACTION-OF DMA-MEMORY@ ['] READ = TRUE S" initial DMA read bus restored" CHECK
 ACTION-OF DMA-MEMORY! ['] WRITE = TRUE S" initial DMA write bus restored" CHECK
 ACTION-OF VIDEO-MEMORY@ ['] MEMORY@ = TRUE S" initial display bus restored" CHECK ;
TEST-BUS DEPTH 0 S" data stack balanced" CHECK
: FINISH CHECKS @ . ." mkII DMA checks, " FAILURES @ . ." failures" CR
 FAILURES @ IF -4699 THROW THEN ;
FINISH BYE
