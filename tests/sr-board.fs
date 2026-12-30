\ SPDX-License-Identifier: GPL-3.0-or-later
INCLUDE tests/sr-support.fs
: TEST-WAIT ( -- )
 SR-TEST-START
 3 0 DO 0 I MACHINE-WAIT 0 S" SR normal memory" CHECK LOOP
 TRUE SR-EXTRA-READ-WAIT !
 0 0 MACHINE-WAIT 1 S" extra M1" CHECK 0 1 MACHINE-WAIT 1 S" extra read" CHECK
 0 2 MACHINE-WAIT 0 S" extra writes free" CHECK FALSE SR-EXTRA-READ-WAIT !
 9 $31 PORT! 0 $5C PORT! 0 CYCLES !
 3 0 DO $8000 I MACHINE-WAIT 2 S" SR visible VRAM" CHECK LOOP
 $7FFF 1 MACHINE-WAIT 0 S" below VRAM" CHECK $C000 1 MACHINE-WAIT 0 S" above VRAM" CHECK
 FRAME-T 200 * 260 / CYCLES !
 3 0 DO $BFFF I MACHINE-WAIT 0 S" SR blank VRAM" CHECK LOOP
 0 CYCLES ! 0 $33 PORT!
 $8000 0 MACHINE-WAIT 69 S" compatibility visible M1" CHECK
 $8000 1 MACHINE-WAIT 68 S" compatibility visible read" CHECK
 $8000 2 MACHINE-WAIT 68 S" compatibility visible write" CHECK
 $10 $40 PORT! $8000 0 MACHINE-WAIT 3 S" compatibility short VRAM M1" CHECK
 $8000 1 MACHINE-WAIT 2 S" compatibility short VRAM read" CHECK
 TRUE SR-EXTRA-READ-WAIT ! $8000 0 MACHINE-WAIT 2 S" compatibility extra avoids double M1" CHECK
 FRAME-T 200 * 260 / CYCLES !
 $8000 0 MACHINE-WAIT 1 S" compatibility blank M1 minimum" CHECK
 $8000 1 MACHINE-WAIT 0 S" compatibility blank data" CHECK
 FALSE SR-EXTRA-READ-WAIT ! 0 CYCLES ! $C0 $33 PORT! $80 $35 PORT!
 $8000 1 MACHINE-WAIT 2 S" ALU waits like VRAM" CHECK
 1 $31 PORT! $8000 1 MACHINE-WAIT 0 S" graphics off ordinary memory timing" CHECK
 TRUE SR-EXTRA-READ-WAIT ! $8000 1 MACHINE-WAIT 1 S" graphics off extra read timing" CHECK
 FALSE SR-EXTRA-READ-WAIT ! FALSE WAIT-ENABLE ! $8000 0 MACHINE-WAIT 0 S" wait disabled" CHECK
 TRUE WAIT-ENABLE !
 \ Actual NOP executes through the machine wait hook.
 0 RAM $F000 + C! $F000 R.PC ! 0 CYCLES ! 4 RUN
 CYCLES @ 4 S" SR NOP cycles" CHECK
 0 $33 PORT! $F000 R.PC ! 0 CYCLES ! 4 RUN
 CYCLES @ 5 S" compatibility NOP cycles" CHECK ;
: TEST-EXPANSION ( -- )
 SR-TEST-RESET EXP-PC8012 EXPANSION!
 SR-BASIC-ROM 32768 $A1 FILL
 0 EXP-BANK RAM = TRUE S" bank0 internal" CHECK
 4 0 DO 1 I LSHIFT DUP 4 LSHIFT OR $E2 PORT!
  I 10 + $1234 WRITE I 10 + $7FFF WRITE
  $1234 READ I 10 + S" distinct read/write bank" CHECK
  $7FFF READ I 10 + S" each bank upper boundary" CHECK
 LOOP
 $F0 $E2 PORT! $55 $1234 WRITE $1234 READ $A1 S" broadcast writes retain ROM read" CHECK
 4 0 DO I EXP-BANK $1234 + C@ $55 S" broadcast physical banks" CHECK LOOP
 $22 $E2 PORT! $66 $1234 WRITE
 $33 $E2 PORT! $77 $1234 WRITE
 0 EXP-BANK $1234 + C@ $77 S" broadcast bank0" CHECK
 1 EXP-BANK $1234 + C@ $77 S" broadcast bank1" CHECK
 $22 $E2 PORT! 3 $31 PORT! $88 $1234 WRITE
 $1234 READ $88 S" RAM mode overrides expansion" CHECK
 1 EXP-BANK $1234 + C@ $77 S" RAM override preserves external" CHECK
 1 $31 PORT! $1234 READ $77 S" restoring bank overlay" CHECK
 $C0 $33 PORT! $80 $35 PORT! 0 $71 PORT! $1234 READ $77 S" ALU and ROM remaps preserve expansion" CHECK
 $33 $E2 PORT! $99 $1234 WRITE
 $10 $35 PORT! 0 $5E PORT! $80 $35 PORT!
 0 EXP-BANK $1234 + C@ $99 S" remaps retain bank0 broadcast" CHECK
 1 EXP-BANK $1234 + C@ $99 S" remaps retain bank1 broadcast" CHECK
 SR-TEST-RESET EXP-CONTROL @ 0 S" expansion reset control" CHECK
 $11 $E2 PORT! $1234 READ $99 S" reset preserves internal" CHECK
 $22 $E2 PORT! $1234 READ $99 S" reset preserves external" CHECK
 EXP-NONE EXPANSION! 0 $E2 PORT! $1234 READ $A1 S" detach rebuilds ROM" CHECK ;
VARIABLE RECEIVED
: CAPTURE-DMA ( byte channel -- ) DROP RECEIVED ! ;
: INPUT-DMA ( channel -- byte ) DROP $5A ;
' CAPTURE-DMA IS DMA-DELIVER ' INPUT-DMA IS DMA-SOURCE
: DMA-ONE { address kind -- }
 address 0 DMA-ADDRESS ! kind 14 LSHIFT 0 DMA-COUNT ! 1 DMA-MODE !
 1 0 DMA-TRANSFER 1 S" DMA byte transferred" CHECK ;
: TEST-DMA ( -- )
 SR-TEST-RESET $41 0 PHYSICAL-RAM!
 0 2 DMA-ONE RECEIVED @ $41 S" DMA physical RAM under SR ROM" CHECK
 0 1 DMA-ONE 0 PHYSICAL-RAM@ $5A S" DMA writes below SR ROM" CHECK
 $41 $8000 PHYSICAL-RAM! $22 GRAPHICS-RAM C! 0 $5C PORT!
 $8000 2 DMA-ONE RECEIVED @ $41 S" DMA bypasses plane window" CHECK
 $8000 1 DMA-ONE $8000 PHYSICAL-RAM@ $5A S" DMA writes behind plane" CHECK
 GRAPHICS-RAM C@ $22 S" DMA preserves plane" CHECK
 $C0 $33 PORT! $80 $35 PORT!
 $8000 2 DMA-ONE RECEIVED @ $5A S" DMA bypasses ALU" CHECK
 SR-ALU-LATCH C@ 0 S" DMA does not latch ALU" CHECK
 $8000 VIDEO-MEMORY@ $5A S" text uses physical RAM" CHECK
 MODEL-MK2 MODE-N80 MODEL! RESET-DEVICES
 ACTION-OF MACHINE-IN ['] MK2-PORT@ = TRUE S" mkII IO restored" CHECK
 DMA-BYTE-T @ 4 S" mkII keeps nominal DMA hold" CHECK
 ACTION-OF MACHINE-MEMORY-MAP ['] MK2-MEMORY-MAP = TRUE S" mkII map restored" CHECK
 MODEL-SR MODE-SR MODEL! SR-TEST-RESET ;
TEST-WAIT TEST-EXPANSION TEST-DMA FINISH BYE
