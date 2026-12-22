\ SPDX-License-Identifier: GPL-3.0-or-later
INCLUDE tests/sr-support.fs
: TEST-ROM ( -- )
 BASIC-ROM 24576 $A1 FILL BASIC-ROM 24576 + 8192 $B2 FILL
 SR-BASIC-ROM 24576 $C3 FILL SR-BASIC-ROM 24576 + 8192 $D4 FILL
 SR-BASIC-ROM 32768 + 8192 $E5 FILL
 SR-TEST-START
 $31 SR-REG@ 1 S" reset31" CHECK $32 PORT@ $98 S" reset32" CHECK
 $33 PORT@ $80 S" reset33" CHECK $34 SR-REG@ 0 S" reset34" CHECK
 $35 SR-REG@ 0 S" reset35" CHECK $71 PORT@ 255 S" reset71" CHECK
 $30 PORT@ $FD S" SR DIP1" CHECK $31 PORT@ $39 S" SR DIP2" CHECK
 0 READ $C3 S" SR base" CHECK $5FFF READ $C3 S" SR lower boundary" CHECK
 $6000 READ $D4 S" SR upper start" CHECK $7FFF READ $D4 S" SR upper end" CHECK
 0 $71 PORT! $5FFF READ $C3 S" switched lower unchanged" CHECK
 $6000 READ $E5 S" banked start" CHECK $7FFF READ $E5 S" banked end" CHECK
 0 $33 PORT! 0 READ $A1 S" compatibility base" CHECK $7FFF READ $B2 S" compatibility extension" CHECK
 0 $31 PORT! $6000 READ 255 S" compatibility empty socket" CHECK
 $5FFF READ $A1 S" empty socket leaves lower ROM" CHECK
 $AA 0 WRITE RAM C@ 0 S" disabled RAM write" CHECK
 $10 $E2 PORT! $55 0 WRITE $66 $7FFF WRITE
 0 READ $A1 S" independent RAM write keeps ROM read" CHECK
 1 $E2 PORT! 0 READ $55 S" internal RAM read" CHECK $7FFF READ $66 S" RAM end" CHECK
 $77 0 WRITE 0 READ $55 S" read-only RAM" CHECK
 2 $31 PORT! 0 $E2 PORT! $77 0 WRITE 0 READ $77 S" RAM mode override" CHECK
 $80 $33 PORT! 0 $71 PORT! $7FFF READ $66 S" RAM read overrides ROM bank" CHECK
 $AB $32 PORT! $32 PORT@ $AB S" latch32" CHECK
 $55 $70 PORT! $70 PORT@ 255 S" detection port ignores latch" CHECK
 $5A $71 PORT! $71 PORT@ $5A S" full latch71" CHECK
 $36 PORT@ 255 S" reserved input has no mkII alias" CHECK
 $DD $36 PORT! PORTS $30 + C@ 0 S" reserved output has no mkII alias" CHECK ;
: TEST-PLANES ( -- )
 SR-TEST-RESET $55 $8000 WRITE $66 $BFFF WRITE
 3 0 DO
  I 1 AND IF $FF ELSE 0 THEN I $5C + PORT!
  $5C PORT@ $F8 1 I LSHIFT OR S" plane selection readback" CHECK
  I 10 + $8000 WRITE I 20 + $BFFF WRITE
  0 I SR-PLANE-ADDRESS C@ I 10 + S" plane start" CHECK
  16383 I SR-PLANE-ADDRESS C@ I 20 + S" plane end" CHECK
 LOOP
 0 $5F PORT! $8000 READ $55 S" RAM under planes start" CHECK
 $BFFF READ $66 S" RAM under planes end" CHECK
 SR-TEST-RESET 0 2 SR-PLANE-ADDRESS C@ 12 S" warm reset retains planes" CHECK
 $8000 READ $55 S" warm reset retains RAM" CHECK
 3 0 DO SR-ALU-LATCH I + C@ 0 S" warm reset clears ALU latch" CHECK LOOP
 MODEL-SR MODE-N MODEL! SR-TEST-RESET $33 PORT@ 0 S" N reset mode" CHECK
 $30 PORT@ $FE S" N DIP1" CHECK $31 PORT@ $B9 S" N DIP2" CHECK
 MODEL-SR MODE-N80 MODEL! SR-TEST-RESET $30 PORT@ $FF S" N80 DIP1" CHECK
 MODEL-SR MODE-SR MODEL! SR-TEST-RESET
 MK2-POWER RAM $8000 + C@ 0 S" cold power clears RAM" CHECK
 GRAPHICS-RAM 49151 + C@ 0 S" cold power clears all planes" CHECK ;
TEST-ROM TEST-PLANES FINISH BYE
