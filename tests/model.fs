\ SPDX-License-Identifier: GPL-3.0-or-later
\ Configuration checks are ROM-independent; loader section uses local user ROMs.
INCLUDE src/machine.fs
INCLUDE src/model.fs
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
CREATE EXPECTED 40960 ALLOT
: COMPARE-ROM { name n data size -- }
 name n ROM-PATH EXPECTED size READ-EXACT
 data size EXPECTED size COMPARE 0 S" loaded ROM bytes match original file" CHECK ;
: TEST-LOADERS ( -- )
 MODEL-MK2 MODE-N80 MODEL! MODEL-ROMS-LOAD
 S" pc8001mk2/n80_2.rom" BASIC-ROM 32768 COMPARE-ROM
 S" font.rom" FONT-ROM 2048 COMPARE-ROM
 MODEL-SR MODE-SR MODEL! MODEL-ROMS-LOAD
 S" pc8001mk2sr/n80_2sr.rom" BASIC-ROM 32768 COMPARE-ROM
 S" pc8001mk2sr/n80_3.rom" SR-BASIC-ROM 40960 COMPARE-ROM
 S" pc8001mk2sr/font80sr.rom" FONT-ROM 4096 COMPARE-ROM
 S" pc8001mk2sr/fonthira.rom" FONT-ROM 4096 + 2048 COMPARE-ROM
 S" font.rom" FONT-ROM 6144 + 2048 COMPARE-ROM
 MODEL-PC8001 MODE-N MODEL! MODEL-ROMS-LOAD
 S" n80v110.rom" BASIC-ROM 24576 COMPARE-ROM
 S" font.rom" FONT-ROM 2048 COMPARE-ROM ;
: TEST-INVALID-ROM ( -- )
 MODEL-PC8001 MODE-N MODEL!
 EXPECTED 1 S" .work/model-short.rom" WRITE-BLOB
 S" .work" ROM-DIR!
 S" model-short.rom" DUP BASIC-FILENAME# ! BASIC-FILENAME SWAP MOVE
 ['] MODEL-ROMS-LOAD CATCH -4601 S" wrong BASIC ROM size rejected" CHECK
 S" missing-model-rom.rom" DUP BASIC-FILENAME# ! BASIC-FILENAME SWAP MOVE
 ['] MODEL-ROMS-LOAD CATCH 0<> TRUE S" missing BASIC ROM rejected" CHECK
 S" roms/system" ROM-DIR! 110 BASIC-VERSION! ;
TEST-CONFIG TEST-GUARD TEST-LOADERS TEST-INVALID-ROM
DEPTH 0 S" model operations keep stack balanced" CHECK
: FINISH ( -- ) CHECKS @ . ." model checks, " FAILURES @ . ." failures" CR
 FAILURES @ IF -4699 THROW THEN ;
FINISH BYE
