; SIGMA STORM SR: the interrupt. It is above C000H, where neither the ROM nor the screen
; ever comes in the way, and so are the cells after it.
; The ROM's own routine at 0100H does the same, but the ROM may be off.
VIRQ:
PUSH AF
PUSH HL
LD HL,(CLOCK)
INC HL
LD (CLOCK),HL
LD A,(0E65BH)
OUT (0E4H),A
PUSH BC
PUSH DE
LD A,17
OUT (0E2H),A
CALL MUSIC
LD A,(BANK)
OUT (0E2H),A
POP DE
POP BC
POP HL
POP AF
EI
RET

