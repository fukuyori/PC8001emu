\ SPDX-License-Identifier: GPL-3.0-or-later
\ Original policy implementation; no CSCP source code is included.
\ First-generation PC-8001 board, from the 1WAIT circuit (IC51, IC35, IC43):
\ M1 opcode fetches add 1T everywhere; other memory reads add 1T only below
\ $8000 (A15 low); writes add 0T. I/O reads add 1T when A15 is low. See docs/wait.md.
ALSO Z80 ALSO PC8001 DEFINITIONS DECIMAL
VARIABLE WAIT-ENABLE TRUE WAIT-ENABLE !
: PC8001-MEMORY-WAIT { address kind -- additional-T-states }
 WAIT-ENABLE @ 0= IF 0 EXIT THEN
 kind 0= IF 1 EXIT THEN
 kind 1 = address $8000 < AND IF 1 ELSE 0 THEN ;
: PC8001-PORT-IN ( port -- byte ) \ port holds the full 16-bit I/O address
 DUP $8000 AND 0= WAIT-ENABLE @ AND IF 1 CYCLES +! THEN PC8001-PORT@ ;
' PC8001-PORT-IN IS MACHINE-IN
DEFER MACHINE-WAIT ' PC8001-MEMORY-WAIT IS MACHINE-WAIT
: WAIT-RESET ( -- ) ACTION-OF MACHINE-WAIT MEMORY-WAIT-XT ! ;
WAIT-RESET
PREVIOUS PREVIOUS DEFINITIONS
