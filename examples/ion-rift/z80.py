# SPDX-License-Identifier: GPL-3.0-or-later
"""Two-pass assembler for the Z80 instruction subset used in Ion Rift."""
import re



ops = {}
def op(code, text):
    if text != '-':
        ops[bytes([code]) if isinstance(code, int) else bytes(code)] = text

for i, row in enumerate([
    'NOP|LD BC,@|LD (BC),A|INC BC|INC B|DEC B|LD B,#|RLCA|EX AF,AF\'|ADD HL,BC|LD A,(BC)|DEC BC|INC C|DEC C|LD C,#|RRCA',
    'DJNZ ~|LD DE,@|LD (DE),A|INC DE|INC D|DEC D|LD D,#|RLA|JR ~|ADD HL,DE|LD A,(DE)|DEC DE|INC E|DEC E|LD E,#|RRA',
    'JR NZ,~|LD HL,@|LD (@),HL|INC HL|INC H|DEC H|LD H,#|DAA|JR Z,~|ADD HL,HL|LD HL,(@)|DEC HL|INC L|DEC L|LD L,#|CPL',
    'JR NC,~|LD SP,@|LD (@),A|INC SP|INC (HL)|DEC (HL)|LD (HL),#|SCF|JR C,~|ADD HL,SP|LD A,(@)|DEC SP|INC A|DEC A|LD A,#|CCF',
    'RET NZ|POP BC|JP NZ,@|JP @|CALL NZ,@|PUSH BC|ADD A,#|RST 00H|RET Z|RET|JP Z,@|-|CALL Z,@|CALL @|ADC A,#|RST 08H',
    'RET NC|POP DE|JP NC,@|OUT (#),A|CALL NC,@|PUSH DE|SUB #|RST 10H|RET C|EXX|JP C,@|IN A,(#)|CALL C,@|-|SBC A,#|RST 18H',
    'RET PO|POP HL|JP PO,@|EX (SP),HL|CALL PO,@|PUSH HL|AND #|RST 20H|RET PE|JP (HL)|JP PE,@|EX DE,HL|CALL PE,@|-|XOR #|RST 28H',
    'RET P|POP AF|JP P,@|DI|CALL P,@|PUSH AF|OR #|RST 30H|RET M|LD SP,HL|JP M,@|EI|CALL M,@|-|CP #|RST 38H']):
    for j, name in enumerate(row.split('|')):
        op((i if i<4 else i+8)*16+j, name)

regs = 'B C D E H L (HL) A'.split()
for i, r in enumerate(regs):
    for j, s in enumerate(regs):
        op(64+i*8+j, 'HALT' if i==j==6 else f'LD {r},{s}')
        op(128+i*8+j, ['ADD A,','ADC A,','SUB ','SBC A,','AND ','XOR ','OR ','CP '][i]+s)
        op([203,i*8+j], 'RLC RRC RL RR SLA SRA SLL SRL'.split()[i]+' '+s)
        for k, inst in enumerate(['BIT','RES','SET']):
            op([203,64*(k+1)+i*8+j], f'{inst} {i},{s}')
for i,r in enumerate(['BC','DE','HL','SP']):
    for j,inst in [(0x42,'SBC HL,'+r),(0x4a,'ADC HL,'+r),(0x43,'LD (@),'+r),(0x4b,'LD '+r+',(@)')]:
        if i!=2 or j%2==0:
            op([237,j+16*i],inst)
for code,name in [(0x44,'NEG'),(0xa0,'LDI'),(0xb0,'LDIR'),(0xb8,'LDDR'),(0xb1,'CPIR')]:
    op([237,code],name)
for p,r in [(221,'IX'),(253,'IY')]:
    for k in [9,25,33,34,35,41,42,43,57,225,227,229,233,249]:
        op([p,k],ops[bytes([k])].replace('HL',r))
    for k in [0x86,0x96,0xb6,0x34,0x35,0x36,0x46,0x4e,0x56,0x5e,0x66,0x6e,0x7e,0x70,0x71,0x72,0x73,0x74,0x75,0x77,0xbe]:
        op([p,k],ops[bytes([k])].replace('(HL)',f'({r}%)'))

def value(s, names):
    if s.endswith('H') and s[0].isdigit():
        return int(s[:-1],16)
    return int(s) if s.isdecimal() else names[s]

def shape(s):
    return re.sub(r'\s+', ' ', s.upper().strip())

fixed = {shape(v): k for k,v in ops.items() if not re.search('[@#~%]',v)}
patterns = []
for key,fmt in ops.items():
    fields = re.findall('[@#~%]',fmt)
    if fields:
        regex = ''.join('([+-][0-9]+)' if c=='%' else '([A-Z_0-9]+)' if c in '@#~' else re.escape(c) for c in shape(fmt))
        patterns.append((re.compile(regex),key,fields))

patterns.sort(key=lambda item: len(item[2]))

def assemble(source):
    names = {}
    for first in [True,False]:
        out = bytearray()
        base = None
        for no,line in enumerate(source.splitlines(),1):
            try:
                line = re.sub(r"('[^']*')|;.*",lambda m:m[1] or '',line).strip()
                if not line:
                    continue
                pc = (base or 0)+len(out)
                label = re.match(r'^(\w+):',line)
                if label:
                    name = label[1].upper()
                    if first and name in names:
                        raise ValueError('duplicate '+name)
                    names[name] = pc
                    line = line[label.end():].strip()
                    if not line:
                        continue
                if ' EQU ' in line:
                    name,expr = line.split(' EQU ')
                    names[name.upper()] = value(expr.strip(),names)
                    continue
                if line.startswith('ORG '):
                    base = value(line[4:].strip(),names)
                    continue
                if line.startswith(('DB ','DW ')):
                    width = 1 if line.startswith('DB') else 2
                    for part in re.findall(r"'[^']*'|[^,\s]+",line[3:]):
                        if part.startswith("'"):
                            out.extend(part[1:-1].encode('ascii'))
                        else:
                            out.extend((0 if first else value(part.upper(),names)).to_bytes(width,'little'))
                    continue
                s = shape(line)
                if s in fixed:
                    out.extend(fixed[s])
                    continue
                for pattern,code,fields in patterns:
                    m = pattern.fullmatch(s)
                    if m:
                        out.extend(code)
                        for kind,arg in zip(fields,m.groups()):
                            val = 0 if first else int(arg) if kind=='%' else value(arg,names)
                            if kind=='~' and not first:
                                val -= pc+2
                            out.extend(val.to_bytes(2 if kind=='@' else 1,'little',signed=kind in '~%'))
                        break
                else:
                    raise ValueError('unknown instruction')
            except Exception as exc:
                raise ValueError(f'line {no}: {line} ({exc})') from exc
    return base,bytes(out),names
