; SIGMA STORM SR: the way to the code under the ROM, and the enemies, whose movement is in
; Forth. It takes the place of the body of PAINT, a word the game has no use for, and must
; not be needed while the screen is at 8000H-BFFFH.
; Positions are 8.8 fixed point with a bias: x+48 and y+28, so that the high
; byte alone is an unsigned pixel position, on or around the 152x200 field.

; A word whose code is under the ROM is CALL LOWCALL and the address.
LOWCALL:
POP HL
LD A,(HL)
INC HL
LD H,(HL)
LD L,A
LD A,17
LD (BANK),A
OUT (0E2H),A
CALL JPHL
XOR A
LD (BANK),A
OUT (0E2H),A
RET

; ---- Start and finish ----
XGINIT:
PUSH DE
LD HL,STATE
LD DE,STATE1
LD BC,STATELEN
LD (HL),0
LDIR
LD HL,(0F302H)
LD (OLDVEC),HL
LD HL,VIRQ
LD (0F302H),HL
LD A,2
LD (0E65CH),A
OUT (0E6H),A
LD A,1
LD (GBACK),A
INC A
LD (WIPES),A
POP DE
RET
XGEXIT:
LD HL,(OLDVEC)
LD (0F302H),HL
RET
; A = type 1.. -> HL = its row of the table
TYPEP:
DEC A
ADD A,A
ADD A,A
ADD A,A
LD L,A
LD H,0
LD DE,TYPES
ADD HL,DE
RET

; Every enemy: its delay, its Forth word, its speed, and whether it has left.
XENEMS:
PUSH IX
LD IX,FOES
LD B,MAXFOE
EFOE:
PUSH BC
LD A,(IX+0)
OR A
JR Z,EFNEXT
LD A,(IX+1)
OR A
JR Z,EACT
DEC (IX+1)
JR EFNEXT
EACT:
LD (ME),IX
INC (IX+10)
JR NZ,ETIME
INC (IX+11)
ETIME:
LD A,(IX+0)
PUSH DE
CALL TYPEP
POP DE
LD A,(HL)
INC HL
LD H,(HL)
LD L,A
PUSH IX
CALL JPHL
POP IX
LD L,(IX+2)
LD H,(IX+3)
LD C,(IX+6)
LD B,(IX+7)
ADD HL,BC
LD (IX+2),L
LD (IX+3),H
LD A,H
SUB 20
CP 216
JR NC,EGONE
LD L,(IX+4)
LD H,(IX+5)
LD C,(IX+8)
LD B,(IX+9)
ADD HL,BC
LD (IX+4),L
LD (IX+5),H
LD A,H
CP 238
JR C,EFNEXT
EGONE:
LD (IX+0),0
EFNEXT:
LD BC,18
ADD IX,BC
POP BC
DJNZ EFOE
POP IX
RET
JPHL:
JP (HL)

; Fields of ME
XT:
LD IX,(ME)
LD L,(IX+10)
LD H,(IX+11)
JP PUT
XXF:
LD IX,(ME)
LD A,(IX+3)
SUB 48
JR SIGNED
XYF:
LD IX,(ME)
LD A,(IX+5)
SUB 28
; the carry of the subtraction is the sign
SIGNED:
LD L,A
SBC A,A
LD H,A
JP PUT
XAF:
LD IX,(ME)
LD L,(IX+12)
JR UBYTE
XBF:
LD IX,(ME)
LD L,(IX+13)
UBYTE:
LD H,0
JP PUT
XXS:
CALL TAKE
LD IX,(ME)
LD (IX+2),L
LD A,H
ADD A,48
LD (IX+3),A
RET
XVXS:
CALL TAKE
LD IX,(ME)
LD (IX+6),L
LD (IX+7),H
RET
XVYS:
CALL TAKE
LD IX,(ME)
LD (IX+8),L
LD (IX+9),H
RET
XAS:
CALL TAKE
LD IX,(ME)
LD (IX+12),L
RET
XBS:
CALL TAKE
LD IX,(ME)
LD (IX+13),L
RET
XWS:
CALL TAKE
LD IX,(ME)
LD (IX+1),L
RET
XPIC:
CALL TAKE
LD IX,(ME)
LD (IX+17),L
RET
XMC:
LD IX,(ME)
LD L,(IX+16)
JP UBYTE
XMCS:
CALL TAKE
LD IX,(ME)
LD (IX+16),L
RET
XMVY:
LD IX,(ME)
LD L,(IX+8)
LD H,(IX+9)
JP PUT
XMVX:
LD IX,(ME)
LD L,(IX+6)
LD H,(IX+7)
JP PUT
XYS:
CALL TAKE
LD IX,(ME)
LD (IX+4),L
LD A,H
ADD A,28
LD (IX+5),A
RET
XTS:
CALL TAKE
LD IX,(ME)
LD (IX+10),L
LD (IX+11),H
RET
