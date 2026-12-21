\ SPDX-License-Identifier: GPL-3.0-or-later
\ Configuration checks are ROM-independent; loader section uses local user ROMs.
INCLUDE src/machine.fs
INCLUDE src/model.fs
ALSO Z80 ALSO PC8001 DEFINITIONS DECIMAL
VARIABLE CHECKS VARIABLE FAILURES
: CHECK { actual expected a n -- }
 1 CHECKS +! actual expected <> IF 1 FAILURES +! ." FAIL " a n TYPE CR THEN ;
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
TEST-LOADERS
DEPTH 0 S" ROM loader stack balanced" CHECK
: FINISH ( -- ) CHECKS @ . ." model ROM checks, " FAILURES @ . ." failures" CR FAILURES @ IF -4699 THROW THEN ;
FINISH BYE
