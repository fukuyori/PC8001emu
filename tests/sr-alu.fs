\ SPDX-License-Identifier: GPL-3.0-or-later
INCLUDE tests/sr-support.fs
: ENABLE-ALU ( -- ) $C0 $33 PORT! $80 $35 PORT! ;
: TEST-ENABLE ( -- )
 SR-TEST-START $11 RAM $8000 + C! $22 GRAPHICS-RAM C!
 0 $5C PORT! $8000 READ $22 S" normal plane" CHECK
 $C0 $33 PORT! $8000 READ $11 S" ALU disabled gives RAM" CHECK
 $5C PORT@ $F8 S" ALU selection clears ordinary plane" CHECK
 $80 $35 PORT! $5C PORT@ $F8 S" ALU active readback" CHECK
 $80 $33 PORT! $8000 READ $11 S" disabling ALU never restores old plane" CHECK
 0 $5D PORT! $33 $8000 WRITE
 $80 $35 PORT! $8000 READ $33 S" bit35 alone preserves normal selected plane" CHECK
 $C0 $33 PORT! $5C PORT@ $F8 S" bit33 enables ALU and clears selection" CHECK ;
: TEST-COMPARE ( -- )
 $AA GRAPHICS-RAM C! $CC GRAPHICS-RAM 16384 + C! $F0 GRAPHICS-RAM 32768 + C!
 \ Each pixel is a different color: expected bytes are disjoint one-bit masks.
 8 0 DO
  $80 I OR $35 PORT! $8000 READ 1 I LSHIFT S" comparison color mask" CHECK
  SR-ALU-LATCH C@ $AA S" B latched" CHECK
  SR-ALU-LATCH 1+ C@ $CC S" R latched" CHECK
  SR-ALU-LATCH 2 + C@ $F0 S" G latched" CHECK
 LOOP ;
\ Independent per-bit truth table, covering every command, plane, old byte and data byte.
: EXPECT-BYTE { old data command | result bit -- byte }
 0 TO result
 8 0 DO
  old 1 I LSHIFT AND 0<> TO bit
  data 1 I LSHIFT AND IF
   command CASE 0 OF FALSE TO bit ENDOF 1 OF TRUE TO bit ENDOF
    2 OF bit 0= TO bit ENDOF ENDCASE
  THEN bit IF result 1 I LSHIFT OR TO result THEN
 LOOP result ;
: CHECK-COMMAND { plane command old data | reg -- }
 $77 TO reg
 reg 1 plane LSHIFT INVERT AND 1 plane 4 + LSHIFT INVERT AND TO reg
 command 1 AND plane LSHIFT command 2 AND plane 3 + LSHIFT OR reg OR $34 PORT!
 old 7 plane SR-PLANE-ADDRESS C! data $8007 WRITE
 7 plane SR-PLANE-ADDRESS C@ old data command EXPECT-BYTE S" ALU command truth table" CHECK ;
: TEST-ONE-PLANE { plane -- }
 4 0 DO 256 0 DO 256 0 DO plane K J I CHECK-COMMAND LOOP LOOP LOOP ;
: TEST-HOLD { plane -- }
 3 0 DO I 40 + 7 I SR-PLANE-ADDRESS C! LOOP
 4 0 DO plane I $AA $5A CHECK-COMMAND
  3 0 DO I plane <> IF 7 I SR-PLANE-ADDRESS C@ I 40 + S" unaddressed planes preserved" CHECK THEN LOOP
 LOOP ;
: TEST-TRUTH ( -- )
 ENABLE-ALU 3 0 DO I TEST-ONE-PLANE LOOP
 3 0 DO I TEST-HOLD LOOP
 SR-ALU-LATCH C@ $AA S" logic writes preserve latch" CHECK ;
: TEST-COPY ( -- )
 ENABLE-ALU $AA GRAPHICS-RAM C! $CC GRAPHICS-RAM 16384 + C! $F0 GRAPHICS-RAM 32768 + C!
 $8000 READ DROP
 $90 $35 PORT! 0 $BFFF WRITE
 16383 0 SR-PLANE-ADDRESS C@ $AA S" copy all B" CHECK
 16383 1 SR-PLANE-ADDRESS C@ $CC S" copy all R" CHECK
 16383 2 SR-PLANE-ADDRESS C@ $F0 S" copy all G" CHECK
 $A0 $35 PORT! $FF $BFFF WRITE
 16383 0 SR-PLANE-ADDRESS C@ $CC S" copy R to B" CHECK
 16383 1 SR-PLANE-ADDRESS C@ $CC S" copy R to B preserves R" CHECK
 16383 2 SR-PLANE-ADDRESS C@ $F0 S" copy R to B preserves G" CHECK
 $B0 $35 PORT! $55 $BFFF WRITE
 16383 1 SR-PLANE-ADDRESS C@ $AA S" copy B to R uses original latch" CHECK
 SR-ALU-LATCH C@ $AA S" writes preserve B latch" CHECK
 SR-ALU-LATCH 1+ C@ $CC S" writes preserve R latch" CHECK
 $80 $33 PORT! 0 $5C PORT! $BFFF READ DROP
 SR-ALU-LATCH C@ $AA S" ordinary read preserves latch" CHECK
 ENABLE-ALU $87 $35 PORT!
 0 GRAPHICS-RAM 1+ C! $5A GRAPHICS-RAM 16385 + C! $A5 GRAPHICS-RAM 32769 + C!
 0 CYCLES ! $8001 R.PC ! 4 RUN
 SR-ALU-LATCH 1+ C@ $5A S" opcode fetch updates R latch" CHECK
 SR-ALU-LATCH 2 + C@ $A5 S" opcode fetch updates G latch" CHECK ;
TEST-ENABLE TEST-COMPARE TEST-TRUTH TEST-COPY FINISH BYE
