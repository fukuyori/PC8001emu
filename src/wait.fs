\ SPDX-License-Identifier: GPL-3.0-or-later
\ Original policy implementation; no CSCP source code is included.
\ CSCP-compatible first-generation PC-8001 profile: memory reads, including
\ M1 opcode fetches, add 1T; writes add 0T. Exact board-level WAIT phase and
\ address decoding have not yet been established from the schematic.
ALSO Z80 ALSO PC8001 DEFINITIONS DECIMAL
VARIABLE WAIT-ENABLE TRUE WAIT-ENABLE !
: PC8001-MEMORY-WAIT ( address kind -- additional-T-states )
 NIP 2 < WAIT-ENABLE @ AND IF 1 ELSE 0 THEN ;
DEFER MACHINE-WAIT ' PC8001-MEMORY-WAIT IS MACHINE-WAIT
: WAIT-RESET ( -- ) ACTION-OF MACHINE-WAIT MEMORY-WAIT-XT ! ;
WAIT-RESET
PREVIOUS PREVIOUS DEFINITIONS
