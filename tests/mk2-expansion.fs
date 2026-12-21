\ SPDX-License-Identifier: GPL-3.0-or-later
INCLUDE src/all.fs
[UNDEFINED] MK2-CONTROL [IF] INCLUDE src/mk2.fs [THEN]
ALSO Z80 ALSO PC8001 DEFINITIONS DECIMAL
VARIABLE CHECKS VARIABLE FAILURES
: CHECK { got expected a n -- } 1 CHECKS +! got expected <> IF 1 FAILURES +! ." FAIL " a n TYPE ." got=" got . CR THEN ;
TRUE MK2-VIDEO-READY !
: TEST-CARDS ( -- )
 MODEL-MK2 MODE-N80 MODEL! EXP-PC8012 EXPANSION!
 BASIC-ROM 32768 $A1 FILL RESET-DEVICES
 0 EXP-BANK RAM = TRUE S" bank0 is built-in RAM" CHECK
 EXP-CONTROL @ 0 S" reset E2 disables RAM" CHECK
 $11 $E2 PORT! $55 $1234 WRITE RAM $1234 + C@ $55 S" bank0 write reaches built-in RAM" CHECK
 $22 $E2 PORT! $66 $1234 WRITE
 1 EXP-BANK $1234 + C@ $66 S" external bank1 independent" CHECK
 RAM $1234 + C@ $55 S" external write preserves bank0" CHECK
 $33 $E2 PORT! $77 $1234 WRITE
 RAM $1234 + C@ $77 S" broadcast includes internal bank0" CHECK
 1 EXP-BANK $1234 + C@ $77 S" broadcast includes external bank1" CHECK
 EXP-READ-CONFLICTS @ 0> TRUE S" simultaneous reads diagnosed" CHECK
 $20 $E2 PORT! $88 $1234 WRITE $1234 READ $A1 S" write-only reads ROM" CHECK
 $02 $E2 PORT! $1234 READ $88 S" read-only chooses bank1" CHECK
 $99 $1234 WRITE $1234 READ $88 S" read-only blocks writes" CHECK
 $11 $E2 PORT! $1234 READ $77 S" built-in bank0 data retained" CHECK
 $03 $E2 PORT! $1234 READ $77 S" multi-read lowest-bank priority" CHECK
 $22 $E2 PORT! 3 $31 PORT! $99 $1234 WRITE
 RAM $1234 + C@ $99 S" RAMmode overrides external write mask" CHECK
 1 EXP-BANK $1234 + C@ $88 S" RAMmode leaves external bank unchanged" CHECK
 $1234 READ $99 S" RAMmode reads built-in RAM" CHECK
 1 $31 PORT! $1234 READ $88 S" ROMmode restores external bank selection" CHECK
 RESET-DEVICES $11 $E2 PORT! $1234 READ $99 S" reset preserves built-in bank" CHECK
 $02 $E2 PORT! $1234 READ $88 S" reset preserves external bank" CHECK
 $E2 PORT@ $FD S" readback uses one shared E2 latch" CHECK
 4 1 DO
  1 I LSHIFT DUP 4 LSHIFT OR $E2 PORT!
  I $7FFF WRITE $7FFF READ I S" each external bank covers upper boundary" CHECK
 LOOP
 $FF $E2 PORT! $5A $7000 WRITE
 4 0 DO I EXP-BANK $7000 + C@ $5A S" full-mask broadcast covers all physical banks" CHECK LOOP
 EXP-NONE EXPANSION! $11 $E2 PORT! $1234 READ $99 S" detaching cards retains internal RAM" CHECK
 EXP-PC8012 EXPANSION! $1234 READ $A1 S" attaching cards rebuilds ROM base" CHECK
 MK2-POWER EXPANSION-POWER $11 $E2 PORT! $1234 READ 0 S" power clears built-in bank" CHECK
 $02 $E2 PORT! $1234 READ 0 S" power clears external bank" CHECK
 MODEL-PC8001 MODE-N MODEL! EXP-NONE EXPANSION! RESET-DEVICES
 0 EXP-BANK PC8012-RAM = TRUE S" initial model retains external bank0 buffer" CHECK ;
TEST-CARDS DEPTH 0 S" stack balanced" CHECK
: FINISH CHECKS @ . ." mkII expansion checks, " FAILURES @ . ." failures" CR FAILURES @ IF -4699 THROW THEN ; FINISH BYE
