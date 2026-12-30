\ SPDX-License-Identifier: GPL-3.0-or-later
INCLUDE src/machine.fs
INCLUDE src/wait.fs
INCLUDE src/disk.fs
ALSO DISK-Z80
: DISK-WAIT-DEFAULT? ( -- flag ) MEMORY-WAIT-XT @ ['] NO-MEMORY-WAIT = ;
PREVIOUS
ALSO Z80 ALSO PC8001 DEFINITIONS DECIMAL
VARIABLE CHECKS VARIABLE FAILURES
: CHECK { actual expected a n -- }
 1 CHECKS +! actual expected <> IF
  1 FAILURES +! ." FAIL " a n TYPE ." : got " actual . ." expected " expected . CR
 THEN ;
: FRESH-WAIT ( -- )
 BUS-RESET PORTS-RESET RAM 65536 ERASE POWER-ON
 $8000 R.PC ! $9000 R.SP ! TRUE WAIT-ENABLE ! ;
: TEST-DEFAULT ( -- )
 FRESH-WAIT RAM $8000 + $3E SWAP C! RAM $8001 + $42 SWAP C!
 7 RUN CYCLES @ 7 S" default unchanged LD A,n timing" CHECK
 R.A @ $42 S" default unchanged LD value" CHECK
 1234 0 NO-MEMORY-WAIT 0 S" default hook returns zero" CHECK ;
: TEST-READS ( -- )
 FRESH-WAIT WAIT-RESET
 RAM $8000 + $3E SWAP C! RAM $8001 + $42 SWAP C!
 1 RUN CYCLES @ 8 S" RAM LD A,n waits only the opcode" CHECK
 R.A @ $42 S" waited operand value" CHECK
 FRESH-WAIT WAIT-RESET RAM $8000 + $21 SWAP C! RAM $8001 + $34 SWAP C! RAM $8002 + $12 SWAP C!
 1 RUN CYCLES @ 11 S" RAM LD HL,nn waits only the opcode" CHECK
 R.HL @ $1234 S" waited 16bit operand" CHECK
 FRESH-WAIT WAIT-RESET OPCODE CYCLES @ 5 S" waited NOP fetch5T" CHECK
 0 S" opcode fetch byte" CHECK ;
: TEST-WRITES ( -- )
 FRESH-WAIT WAIT-RESET $42 $9000 WR CYCLES @ 3 S" data write adds no wait" CHECK
 RAM $9000 + C@ $42 S" waited write data" CHECK
 $9000 RD $42 S" waited read data" CHECK CYCLES @ 6 S" RAM data read adds no wait" CHECK
 FRESH-WAIT WAIT-RESET $7FFF RD DROP CYCLES @ 4 S" last lower-half data read adds1T" CHECK
 $8000 RD DROP CYCLES @ 7 S" first upper-half data read adds no wait" CHECK
 $0000 0 PC8001-MEMORY-WAIT 1 S" lower-half fetch wait" CHECK
 $FFFF 0 PC8001-MEMORY-WAIT 1 S" upper-half fetch wait" CHECK
 $0000 1 PC8001-MEMORY-WAIT 1 S" lower-half read wait" CHECK
 $FFFF 1 PC8001-MEMORY-WAIT 0 S" upper-half read wait" CHECK
 $0000 2 PC8001-MEMORY-WAIT 0 S" lower-half write wait" CHECK
 $FFFF 2 PC8001-MEMORY-WAIT 0 S" upper-half write wait" CHECK
 FRESH-WAIT WAIT-RESET $22 RAM $8000 + C! $00 RAM $8001 + C! $90 RAM $8002 + C!
 $1234 R.HL ! 1 RUN CYCLES @ 17 S" RAM LD(nn),HL waits only the opcode" CHECK
 RAM $9000 + LE16@ $1234 S" LD(nn),HL value" CHECK ;
: TEST-INTERNAL ( -- )
 FRESH-WAIT WAIT-RESET $9000 7 IDLE CYCLES @ 7 S" IDLE receives no memory wait" CHECK
 0 IR-IDLE CYCLES @ 7 S" zero internal cycles unchanged" CHECK
 $12 PORT-IN DROP CYCLES @ 11 S" I/O receives no memory wait" CHECK
 $34 $12 PORT-OUT CYCLES @ 15 S" I/O write receives no memory wait" CHECK
 FRESH-WAIT WAIT-RESET FALSE WAIT-ENABLE !
 OPCODE DROP CYCLES @ 4 S" disabled policy removes waits" CHECK
 TRUE WAIT-ENABLE ! OPCODE DROP CYCLES @ 9 S" enabled policy adds waits" CHECK ;
: TEST-IO ( -- )
 FRESH-WAIT WAIT-RESET ['] PORT@ PORT-IN-XT !
 $0009 PORT-IN DROP CYCLES @ 5 S" low-A15 I/O read adds1T" CHECK
 $8009 PORT-IN DROP CYCLES @ 9 S" high-A15 I/O read adds no wait" CHECK
 FRESH-WAIT WAIT-RESET ['] PORT@ PORT-IN-XT ! $DB RAM $8000 + C! $09 RAM $8001 + C! 0 R.A !
 1 RUN CYCLES @ 13 S" RAM IN A,(n) waits fetch and I/O when A bit7 is0" CHECK
 FRESH-WAIT WAIT-RESET ['] PORT@ PORT-IN-XT ! $DB RAM $8000 + C! $09 RAM $8001 + C! $80 R.A !
 1 RUN CYCLES @ 12 S" RAM IN A,(n) waits only fetch when A bit7 is1" CHECK
 FALSE WAIT-ENABLE ! CYCLES @ $0009 PORT-IN DROP CYCLES @ SWAP - 4 S" disabled policy removes I/O wait" CHECK
 TRUE WAIT-ENABLE ! ;
: TEST-HALT ( -- )
 FRESH-WAIT WAIT-RESET $76 RAM $8000 + C! 21 RUN
 CYCLES @ 25 S" waited HALT uses five clocks per fetch" CHECK
 R-REG 5 S" HALT refreshes once per waited M1" CHECK
 HALTED @ 1 S" HALT remains halted" CHECK
 FRESH-WAIT $76 RAM $8000 + C! 21 RUN
 CYCLES @ 24 S" default HALT retains four clocks" CHECK
 R-REG 6 S" default HALT refreshes" CHECK ;
VARIABLE HOOK-READS VARIABLE HOOK-WRITES VARIABLE HOOK-FETCHES VARIABLE LAST-ADDRESS
: COUNT-WAITS { address kind -- wait }
 address LAST-ADDRESS !
 kind CASE 0 OF 1 HOOK-FETCHES +! ENDOF 1 OF 1 HOOK-READS +! ENDOF 2 OF 1 HOOK-WRITES +! ENDOF ENDCASE 2 ;
: TEST-HOOK ( -- )
 FRESH-WAIT 0 HOOK-READS ! 0 HOOK-WRITES ! 0 HOOK-FETCHES !
 ['] COUNT-WAITS MEMORY-WAIT-XT ! $00 RAM $8000 + C!
 1 RUN CYCLES @ 6 S" custom opcode wait" CHECK
 LAST-ADDRESS @ $8000 S" fetch callback address" CHECK
 $9000 RD DROP CYCLES @ 11 S" custom read wait" CHECK
 LAST-ADDRESS @ $9000 S" read callback address" CHECK
 $34 $9010 WR CYCLES @ 16 S" custom write wait" CHECK
 LAST-ADDRESS @ $9010 S" write callback address" CHECK
 $9010 5 IDLE 2 PORT-IN DROP
 HOOK-FETCHES @ 1 S" only real fetch calls hook" CHECK
 HOOK-READS @ 1 S" only real read calls hook" CHECK
 HOOK-WRITES @ 1 S" only real write calls hook" CHECK
 PORTS-RESET MEMORY-WAIT-XT @ ['] NO-MEMORY-WAIT = TRUE S" ports reset restores zero-wait default" CHECK ;
: TEST-PREFIX ( -- )
 FRESH-WAIT WAIT-RESET $DD RAM $8000 + C! $21 RAM $8001 + C! $34 RAM $8002 + C! $12 RAM $8003 + C!
 1 RUN CYCLES @ 16 S" RAM DD LD IX,nn waits only two M1" CHECK
 R.IX @ $1234 S" waited prefix value" CHECK
 FRESH-WAIT WAIT-RESET $CB RAM $8000 + C! $00 RAM $8001 + C!
 1 RUN CYCLES @ 10 S" CB register operation waits both fetches" CHECK ;
: TEST-CPUS ( -- )
 FRESH-WAIT WAIT-RESET
 DISK-WAIT-DEFAULT? TRUE S" disk CPU has no board wait" CHECK
 DISK-RESET DISK-WAIT-DEFAULT? TRUE S" disk reset keeps independent zero-wait policy" CHECK
 MEMORY-WAIT-XT @ ['] PC8001-MEMORY-WAIT = TRUE S" disk reset preserves main wait hook" CHECK ;
TEST-DEFAULT TEST-READS TEST-WRITES TEST-INTERNAL TEST-IO TEST-HALT TEST-HOOK TEST-PREFIX TEST-CPUS
[DEFINED] WAIT-ROM-TEST [IF]
INCLUDE src/keyboard.fs
: TEST-WAIT-ROM ( -- )
 POWER WAIT-RESET 120 FRAMES-RUN
 VRAM MEMORY@ [CHAR] N S" waited ROM boot banner" CHECK
 VRAM 360 + MEMORY@ [CHAR] O S" waited ROM Ok prompt" CHECK
 S" PRINT 2+3" TYPE-LINE 30 FRAMES-RUN
 VRAM 602 + MEMORY@ [CHAR] 5 S" waited ROM arithmetic through keyboard" CHECK ;
TEST-WAIT-ROM
[THEN]
DEPTH 0 S" data stack balanced" CHECK
: FINISH-WAIT ( -- ) CHECKS @ . ." wait checks, " FAILURES @ . ." failures" CR FAILURES @ IF -4599 THROW THEN ;
FINISH-WAIT BYE
