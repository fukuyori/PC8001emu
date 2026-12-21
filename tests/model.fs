\ SPDX-License-Identifier: GPL-3.0-or-later
\ Configuration, reset, remapping and synthetic ROM failure checks; no real ROM needed.
INCLUDE src/machine.fs
INCLUDE src/model.fs
INCLUDE src/expansion.fs
ALSO Z80 ALSO PC8001 DEFINITIONS DECIMAL
VARIABLE CHECKS VARIABLE FAILURES
: CHECK { actual expected a n -- }
 1 CHECKS +! actual expected <> IF 1 FAILURES +! ." FAIL " a n TYPE CR THEN ;
: BAD-CONFIG ( -- ) MODEL-PC8001 MODE-N80 MODEL! ;
: TEST-CONFIG ( -- )
 3 0 DO 3 0 DO J I MODEL-VALID? I J <= S" model mode combinations" CHECK LOOP LOOP
 MODEL-MK2 MODE-N80 MODEL!
 ['] BAD-CONFIG CATCH -4603 S" invalid combination rejected" CHECK
 MODEL-ID @ MODEL-MK2 S" invalid selection preserves model" CHECK
 MODEL-MODE @ MODE-N80 S" invalid selection preserves mode" CHECK
 -1 MODE-N MODEL-VALID? FALSE S" negative model rejected" CHECK
 MODEL-SR 3 MODEL-VALID? FALSE S" unknown mode rejected" CHECK
 MODEL-PC8001 MODE-N MODEL! ;
: TEST-GUARD ( -- )
 $A5 RAM $9000 + C! 123 CYCLES ! 77 FRAMES ! 85 PORTS $30 + C!
 MODEL-MK2 MODE-N80 MODEL!
 ['] RESET-MACHINE CATCH -4660 S" incomplete machine reset refused" CHECK
 ['] POWER CATCH -4660 S" incomplete machine power refused" CHECK
 RAM $9000 + C@ $A5 S" rejected reset preserves RAM" CHECK
 CYCLES @ 123 S" rejected reset preserves CPU time" CHECK
 FRAMES @ 77 S" rejected reset preserves frame state" CHECK
 PORTS $30 + C@ 85 S" rejected reset preserves ports" CHECK
 MODEL-SR MODE-SR MODEL!
 ['] POWER CATCH -4660 S" SR power refused before loading" CHECK
 MODEL-PC8001 MODE-N MODEL! MODEL-RUNNABLE? TRUE S" first generation runnable" CHECK ;
CREATE EXPECTED 1 ALLOT
: TEST-INVALID-ROM ( -- )
 MODEL-PC8001 MODE-N MODEL!
 EXPECTED 1 S" .work/model-short.rom" WRITE-BLOB
 S" .work" ROM-DIR!
 S" model-short.rom" DUP BASIC-FILENAME# ! BASIC-FILENAME SWAP MOVE
 ['] MODEL-ROMS-LOAD CATCH -4601 S" wrong BASIC ROM size rejected" CHECK
 S" missing-model-rom.rom" DUP BASIC-FILENAME# ! BASIC-FILENAME SWAP MOVE
 ['] MODEL-ROMS-LOAD CATCH 0<> TRUE S" missing BASIC ROM rejected" CHECK
 S" roms/system" ROM-DIR! 110 BASIC-VERSION! ;
CREATE SECOND-ROM 24576 ALLOT
: SECOND-MAP ( -- ) PC8001-MEMORY-MAP SECOND-ROM 0 96 MAP-ROM ;
: TEST-REMAP ( -- )
 MODEL-PC8001 MODE-N MODEL! EXP-NONE EXPANSION!
 RESET-MACHINE EXPANSION-RESET
 BASIC-ROM 24576 $A1 FILL SECOND-ROM 24576 $B2 FILL
 EXP-PC8012 EXPANSION! $11 $E2 EXP-PORT! $39 $1234 WRITE
 $71 $9000 WRITE 123456 CYCLES ! 55 FRAMES !
 ['] SECOND-MAP IS MACHINE-MEMORY-MAP REMAP-MACHINE
 $1234 READ $39 S" remap retains active overlay data" CHECK
 EXP-CONTROL @ $11 S" remap retains expansion control" CHECK
 EXP-NONE EXPANSION!
 $1234 READ $B2 S" removing overlay reveals new base ROM" CHECK
 $88 $1234 WRITE $1234 READ $B2 S" new base ROM stays protected" CHECK
 $9000 READ $71 S" remap preserves upper RAM" CHECK
 CYCLES @ 123456 S" remap preserves CPU time" CHECK
 FRAMES @ 55 S" remap preserves frame counter" CHECK
 EXP-FALLBACK-WRITE @ ['] EXP-WRITE-LOW <> TRUE S" wrapper never captures itself" CHECK
 ['] PC8001-MEMORY-MAP IS MACHINE-MEMORY-MAP REMAP-MACHINE
 $1234 READ $A1 S" subsequent remap uses first-generation map" CHECK ;
VARIABLE HOOK-ORDER
: TRACK-BEFORE 1 HOOK-ORDER ! ;
: TRACK-MEMORY-RESET HOOK-ORDER @ 1 S" before-reset precedes memory reset" CHECK 2 HOOK-ORDER ! PC8001-MEMORY-RESET ;
: TRACK-MAP HOOK-ORDER @ 2 S" memory reset precedes map" CHECK 3 HOOK-ORDER ! PC8001-MEMORY-MAP ;
: TRACK-MACHINE HOOK-ORDER @ 3 S" map precedes machine reset" CHECK 4 HOOK-ORDER ! ;
: TRACK-PERIPHERAL HOOK-ORDER @ 4 S" machine reset precedes peripherals" CHECK ;
: TEST-HOOKS ( -- )
 ['] TRACK-BEFORE IS BEFORE-RESET ['] TRACK-MEMORY-RESET IS MACHINE-MEMORY-RESET
 ['] TRACK-MAP IS MACHINE-MEMORY-MAP ['] TRACK-MACHINE IS MACHINE-RESET
 ['] TRACK-PERIPHERAL IS PERIPHERAL-RESET RESET-MACHINE
 ['] NOOP IS BEFORE-RESET ['] PC8001-MEMORY-RESET IS MACHINE-MEMORY-RESET
 ['] PC8001-MEMORY-MAP IS MACHINE-MEMORY-MAP ['] NOOP IS MACHINE-RESET
 ['] NOOP IS PERIPHERAL-RESET
 2 3 KEY-DOWN 2 PORT@ $F7 S" default input retains keyboard decode" CHECK
 $81 $30 PORT! PORTS $30 + C@ $81 S" default output retains port latch" CHECK
 $81 $31 PORT! PORTS $30 + C@ $81 S" first-generation port alias retained" CHECK ;
TEST-CONFIG TEST-GUARD TEST-INVALID-ROM TEST-REMAP TEST-HOOKS
DEPTH 0 S" model operations keep stack balanced" CHECK
: FINISH ( -- ) CHECKS @ . ." model checks, " FAILURES @ . ." failures" CR
 FAILURES @ IF -4699 THROW THEN ;
FINISH BYE
