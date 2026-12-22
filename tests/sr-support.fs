\ SPDX-License-Identifier: GPL-3.0-or-later
INCLUDE src/all.fs
ALSO Z80 ALSO PC8001 DEFINITIONS DECIMAL
VARIABLE CHECKS VARIABLE FAILURES
: CHECK { got expected a n -- }
 1 CHECKS +! got expected <> IF 1 FAILURES +! ." FAIL " a n TYPE ."  got=" got . ." expected=" expected . CR THEN ;
\ Test-only reset of an incomplete board. Always restore the production guard.
: SR-TEST-EXECUTE ( xt -- )
 ['] NOOP IS CHECK-MODEL-RUNNABLE CATCH
 ['] REQUIRE-RUNNABLE-MODEL IS CHECK-MODEL-RUNNABLE THROW ;
: SR-TEST-RESET ( -- ) ['] RESET-DEVICES SR-TEST-EXECUTE ;
: SR-TEST-POWER ( -- ) ['] POWER-DEVICES SR-TEST-EXECUTE ;
: SR-TEST-START ( -- )
 EXP-NONE EXPANSION! MODEL-SR MODE-SR MODEL!
 RAM 65536 ERASE GRAPHICS-RAM 49152 ERASE SR-TEST-RESET ;
: FINISH ( -- )
 MODEL-RUNNABLE? FALSE S" SR remains unavailable for normal startup" CHECK
 ['] RESET-DEVICES CATCH -4660 S" production guard restored" CHECK
 MODEL-PC8001 MODE-N MODEL! EXP-NONE EXPANSION! RESET-DEVICES
 DEPTH 0 S" stack balanced" CHECK
 CHECKS @ . ." SR checks, " FAILURES @ . ." failures" CR
 FAILURES @ IF -4699 THROW THEN ;
