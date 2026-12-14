\ SPDX-License-Identifier: GPL-3.0-or-later
INCLUDE src/machine.fs
INCLUDE src/expansion.fs
INCLUDE src/dma.fs
ALSO Z80 ALSO PC8001 DEFINITIONS DECIMAL
VARIABLE CHECKS VARIABLE FAILURES
: CHECK { actual expected a n -- }
 1 CHECKS +! actual expected <> IF
  1 FAILURES +! ." FAIL " a n TYPE ." : got " actual . ." expected " expected . CR
 THEN ;
: FRESH-EXP { model -- }
 BASIC-ROM 24576 $AA FILL RESET-MACHINE DMA-RESET model EXPANSION! EXPANSION-POWER ;
: TEST-NONE ( -- )
 EXP-NONE FRESH-EXP
 $12 $0000 WRITE $0000 READ $AA S" no board preserves BASIC ROM" CHECK
 $12 $6000 WRITE $6000 READ 255 S" no board preserves empty ROM socket" CHECK
 $55 $8000 WRITE $8000 READ $55 S" no board keeps upper main RAM" CHECK
 $E2 EXP-PORT@ 255 S" absent board E2 read" CHECK
 $11 $E2 EXP-PORT! EXP-MODEL @ 0 S" absent board ignores control" CHECK ;
: TEST-8011 ( -- )
 EXP-PC8011 FRESH-EXP
 $55 $1234 WRITE $1234 READ $AA S" PC8011 mode0 reads BASIC ROM" CHECK
 PC8011-RAM $1234 + C@ $55 S" PC8011 mode0 writes RAM under ROM" CHECK
 $44 $7FFF WRITE $7FFF READ 255 S" PC8011 user ROM remains readable" CHECK
 0 $E2 EXP-PORT! $1234 READ $55 S" PC8011 mode2 reads expansion RAM" CHECK
 $7FFF READ $44 S" PC8011 RAM covers lower32KiB" CHECK
 $66 $1234 WRITE $1234 READ $66 S" PC8011 mode2 writes RAM" CHECK
 $5A $8000 WRITE 0 $E0 EXP-PORT! $8000 READ $5A S" PC8011 switching preserves upper RAM" CHECK
 $1234 READ $AA S" PC8011 mode0 restored ROM" CHECK
 0 $E2 EXP-PORT! 0 $E1 EXP-PORT!
 $1234 READ $66 S" unimplemented PROM mode does not invent a map" CHECK
 EXP-UNSUPPORTED @ 1 S" PC8011 PROM mode diagnostic" CHECK
 0 $E3 EXP-PORT! $1234 READ $AA S" PC8011 mode3 reference ROM alias" CHECK
 EXPANSION-RESET 0 $E2 EXP-PORT! $1234 READ $66 S" PC8011 warm reset preserves RAM" CHECK
 EXPANSION-POWER 0 $E2 EXP-PORT! $1234 READ 0 S" PC8011 cold power clears model RAM" CHECK ;
: TEST-8012 ( -- )
 EXP-PC8012 FRESH-EXP
 $E2 EXP-PORT@ $0F S" PC8012 reset readback inverted F0" CHECK
 $12 $1234 WRITE $34 $7FFF WRITE
 4 0 DO I EXP-BANK $1234 + C@ $12 S" reset broadcasts writes to each bank" CHECK
  I EXP-BANK $7FFF + C@ $34 S" broadcast covers bank upper limit" CHECK LOOP
 $40 $E2 EXP-PORT! $88 $1234 WRITE
 $1234 READ $AA S" PC8012 write-only retains ROM read" CHECK
 2 EXP-BANK $1234 + C@ $88 S" write-only selects bank2" CHECK
 1 EXP-BANK $1234 + C@ $12 S" independent bank1 unchanged" CHECK
 $04 $E2 EXP-PORT! $1234 READ $88 S" read-only selects bank2" CHECK
 $99 $1234 WRITE $1234 READ $88 S" read-only blocks RAM write" CHECK
 $5A $8000 WRITE $11 $E2 EXP-PORT! $1234 READ $12 S" bank0 isolated from bank2" CHECK
 $44 $1234 WRITE $8000 READ $5A S" PC8012 upper main RAM unchanged" CHECK
 $22 $E2 EXP-PORT! $1234 READ $12 S" bank1 independent before write" CHECK
 $55 $1234 WRITE $11 $E2 EXP-PORT! $1234 READ $44 S" bank0 retains own data" CHECK
 $22 $E2 EXP-PORT! $1234 READ $55 S" bank1 retains own data" CHECK
 $88 $E2 EXP-PORT! $66 $1234 WRITE $1234 READ $66 S" bank3 read/write" CHECK
 $A0 $E2 EXP-PORT! $77 $1234 WRITE
 1 EXP-BANK $1234 + C@ $77 S" multiwrite bank1" CHECK
 3 EXP-BANK $1234 + C@ $77 S" multiwrite bank3" CHECK
 0 EXP-BANK $1234 + C@ $44 S" multiwrite leaves unselected bank0" CHECK
 $0A $E2 EXP-PORT! $1234 READ $77 S" simultaneous read reference priority selects bank1" CHECK
 EXP-READ-CONFLICTS @ 1 S" simultaneous read selection diagnostic" CHECK
 $E2 EXP-PORT@ $F5 S" PC8012 readback includes all control bits" CHECK
 0 $E7 EXP-PORT! EXP-UNSUPPORTED @ 1 S" unknown PROM mode port records diagnostic" CHECK
 EXP-CONTROL @ $0A S" E7 is not guessed to be RAM bank selector" CHECK
 EXPANSION-RESET $80 $E2 EXP-PORT! $00 $1234 WRITE
 0 EXP-BANK $1234 + C@ $44 S" warm reset preserves PC8012 RAM" CHECK
 EXPANSION-POWER 4 0 DO I EXP-BANK $1234 + C@ 0 S" cold power clears all banks" CHECK LOOP ;
: TEST-ISOLATION ( -- )
 EXP-PC8011 FRESH-EXP $5A $8000 WRITE $33 $1000 WRITE
 EXP-PC8012 EXPANSION! $44 $1000 WRITE EXP-PC8011 EXPANSION!
 0 $E2 EXP-PORT! $1000 READ $33 S" board RAM buffers independent" CHECK
 EXP-NONE EXPANSION! $1000 READ $AA S" removing board restores original base read pages" CHECK
 $22 $1000 WRITE $1000 READ $AA S" removing board restores original write protection" CHECK
 $8000 READ $5A S" config switching keeps main upper RAM" CHECK
 DEPTH 0 S" config switching keeps stack balanced" CHECK ;
TEST-NONE TEST-8011 TEST-8012 TEST-ISOLATION
VARIABLE EXP-DMA-BYTE
: EXP-DMA-COLLECT ( byte channel -- ) DROP EXP-DMA-BYTE ! ;
: EXP-DMA-SUPPLY ( channel -- byte ) DROP $E6 ;
: EXP-DMA-WORD! { word reg -- }
 word 255 AND reg DMA-REGISTER! word 8 RSHIFT reg DMA-REGISTER! ;
: TEST-EXP-DMA ( -- )
 EXP-PC8012 FRESH-EXP TRUE DISPLAY-ON !
 $11 $E2 EXP-PORT! $A1 $2000 WRITE
 $22 $E2 EXP-PORT! $A2 $2000 WRITE
 $12 $E2 EXP-PORT! $D5 $2000 WRITE
 $44 8 DMA-REGISTER! $2000 4 EXP-DMA-WORD! $8000 5 EXP-DMA-WORD!
 ['] EXP-DMA-COLLECT IS DMA-DELIVER 1 2 DMA-TRANSFER DROP
 EXP-DMA-BYTE @ $A2 S" DMA read follows independently selected read bank1" CHECK
 $42 8 DMA-REGISTER! $2000 2 EXP-DMA-WORD! $4000 3 EXP-DMA-WORD!
 ['] EXP-DMA-SUPPLY IS DMA-SOURCE 1 1 DMA-TRANSFER DROP
 0 EXP-BANK $2000 + C@ $E6 S" DMA write follows independently selected write bank0" CHECK
 1 EXP-BANK $2000 + C@ $A2 S" DMA write leaves read bank1 unchanged" CHECK
 $2000 READ $A2 S" DMA does not change CPU read selection" CHECK
 $A0 $E2 EXP-PORT!
 $42 8 DMA-REGISTER! $2000 2 EXP-DMA-WORD! $4000 3 EXP-DMA-WORD!
 1 1 DMA-TRANSFER DROP
 1 EXP-BANK $2000 + C@ $E6 S" DMA write broadcasts to bank1" CHECK
 3 EXP-BANK $2000 + C@ $E6 S" DMA write broadcasts to bank3" CHECK
 2 EXP-BANK $2000 + C@ 0 S" DMA write keeps unselected bank2 unchanged" CHECK
 $44 8 DMA-REGISTER! $1000 4 EXP-DMA-WORD! $8000 5 EXP-DMA-WORD!
 1 2 DMA-TRANSFER DROP EXP-DMA-BYTE @ $AA S" DMA read with banks disabled follows BASIC ROM" CHECK ;
TEST-EXP-DMA
[DEFINED] EXP-IN [IF]
CREATE EXP-CPU-PROGRAM
 $3E C, $10 C, $D3 C, $E2 C, $3E C, $5A C, $32 C, $00 C, $01 C,
 $3E C, $01 C, $D3 C, $E2 C, $3A C, $00 C, $01 C, $32 C, $00 C, $90 C,
 $3E C, $00 C, $D3 C, $E2 C, $76 C,
: TEST-EXP-CPU ( -- )
 EXP-PC8012 FRESH-EXP EXP-CPU-PROGRAM RAM $8000 + 24 MOVE $8000 R.PC ! 1000 RUN
 RAM $9000 + C@ $5A S" Z80 OUT E2 switches RAM for actual LD instruction" CHECK
 0 EXP-BANK $100 + C@ $5A S" Z80 write reaches expansion bank0" CHECK
 1 EXP-BANK $100 + C@ 0 S" Z80 single-bank write does not broadcast" CHECK
 BASIC-ROM $100 + C@ $AA S" Z80 RAM-under-ROM write protects BASIC ROM" CHECK
 $100 READ $AA S" final Z80 OUT restores ROM read" CHECK
 HALTED @ 1 S" guest RAM-switch program reaches HALT" CHECK ;
TEST-EXP-CPU
[THEN]
[DEFINED] EXP-ROM-TEST [IF]
INCLUDE src/keyboard.fs
INCLUDE src/video.fs
: EXP-PERIPHERALS ( -- ) DMA-RESET EXPANSION-RESET ; ' EXP-PERIPHERALS IS PERIPHERAL-RESET
' EXPANSION-POWER IS BEFORE-POWER
: TEST-EXP-ROM { model -- }
 model EXPANSION! POWER 120 FRAMES-RUN
 VRAM MEMORY@ [CHAR] N S" expanded model ROM boot banner" CHECK
 VRAM 360 + MEMORY@ [CHAR] O S" expanded model ROM Ok prompt" CHECK
 S" PRINT 2+3" TYPE-LINE 30 FRAMES-RUN
 VRAM 602 + MEMORY@ [CHAR] 5 S" expanded model ROM keyboard arithmetic" CHECK
 RENDER DMA-BYTES @ 0> TRUE S" expanded model keeps display DMA" CHECK
 model EXP-PC8011 = IF 0 $E2 ELSE $11 $E2 THEN EXP-PORT!
 $6B $1010 WRITE RESET-MACHINE
 model EXP-PC8011 = IF 0 $E2 ELSE $01 $E2 THEN EXP-PORT!
 $1010 READ $6B S" real machine reset preserves separate expansion RAM" CHECK
 POWER model EXP-PC8011 = IF 0 $E2 ELSE $01 $E2 THEN EXP-PORT!
 $1010 READ 0 S" cold POWER clears expansion RAM before guest execution" CHECK ;
EXP-PC8011 TEST-EXP-ROM EXP-PC8012 TEST-EXP-ROM
[THEN]
DEPTH 0 S" expansion data stack balanced" CHECK
: FINISH-EXP ( -- ) CHECKS @ . ." expansion checks, " FAILURES @ . ." failures" CR FAILURES @ IF -4599 THROW THEN ;
FINISH-EXP BYE
