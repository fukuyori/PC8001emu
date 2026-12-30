# SPDX-License-Identifier: GPL-3.0-or-later
"""Generate original 2x4 semigraphics tiles and assemble an N-BASIC MON tape."""
from pathlib import Path
from random import Random
from z80 import assemble
from wire import frames

root = Path(__file__).resolve().parent
font = dict(zip('ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789 -+:./', """
25755 65656 34443 65556 74647 74644 34553 55755 72227 11152 55655 44447
57755 57555 75557 65644 75573 65655 34216 72222 55557 55552 55775 55255 55222 71247
75557 26227 71247 71317 55711 74617 74757 71122 75757 75717 00000 00700 02720 02020 00002 11244
""".split()))
# Logo and landscape use a logical 160x100 canvas, one bit per pixel.
class Canvas:
    def __init__(self,w,h):
        self.w,self.h = w,h
        self.data = bytearray(w*h//8)

    def dot(self,x,y,on=True):
        if 0<=x<self.w and 0<=y<self.h:
            i = y//4*(self.w//2)+x//2
            mask = 1 << (y%4+4*(x%2))
            self.data[i] = self.data[i] & ~mask | (mask if on else 0)

    def bar(self,x,y,w,h=1,on=True):
        for dy in range(h):
            for dx in range(w):
                self.dot(x+dx,y+dy,on)

    def text(self,x,y,s,scale=1,italic=False,on=True):
        for letter in s:
            for j,row in enumerate(font[letter]):
                for i in range(3):
                    if int(row)&(4>>i):
                        self.bar(x+i*scale+((4-j)*scale//2 if italic else 0),
                                 y+j*scale,scale,scale,on)
            x += 4*scale

    def pattern(self,x,y,rows,scale=1):
        for j,row in enumerate(rows.split('/')):
            for i,v in enumerate(row):
                if v=='#':
                    self.bar(x+i*scale,y+j*scale,scale,scale)

def db(name,data):
    return name+':\nDB '+','.join(map(str,data))+'\n'

ship = '...##.../...##.../.#.##.#./.#.##.#./########/##.##.##/#..##..#/.#....#.'
sprites = {
    'powerup':'..####../.#....#./#..##..#/#.####.#/#..##..#/.#....#./..####..',
    'fighter':ship,
    'bolt': '......../.#....#./.#....#./.#....#.',
    'burst':'#..##..#/#..##..#/#......#',
    'drone':'#......#/.##..##./.######./##.##.##/.######./..#..#../.#....#.',
    'spinner':'..####../.#....#./##.##.##/#.#..#.#/##.##.##/.#....#./..####..',
    'armor':'..####../.######./##....##/##.##.##/##.##.##/##....##/.######./..####..',
    'broken':'..##.#../.#...##./#......#/.#.##.##/##.##.../#.....##/..##..#./...###..',
    'core':'########/##....##/#.####.#/#.#..#.#/#.####.#/##....##/.######./...##...',
    'wingl':'.....###/...#####/..###.../.##..###/##.#####/######../##..##../#.......',
    'wingr':'###...../#####.../...###../###..##./#####.##/..######/..##..##/.......#',
    'plasma':'......../......../...##.../..####../...##...',
    'flash':'...#..#./.#.#..../..#..#../#..##..#/...##.../..#..#../.#.#..#./...#....',
    'spark':'#......#/...#..../....#.../.#....#./......../...#..../#....#../..#....#',
}
# Custom slanted lettering. Each row is a five-bit mask.
letters = {
    'I':[31,4,4,4,4,4,31], 'O':[14,17,17,17,17,17,14],
    'N':[17,25,25,21,19,19,17], 'R':[30,17,17,30,20,18,17],
    'F':[31,16,16,30,16,16,16], 'T':[31,4,4,4,4,4,4],
}
def logo(canvas,x,y,word,sx,sy,advance):
    for ch in word:
        if ch!=' ':
            for j,row in enumerate(letters[ch]):
                for i in range(5):
                    if row & (16>>i):
                        canvas.bar(x+sx*i+(6-j)//2,y+sy*j,sx,sy)
        x += advance

def art():
    hud = Canvas(160,100)
    rng = Random(8001)
    for edge,d in [(46,-1),(113,1)]:
        hud.bar(edge,0,1,100)
        for y in range(0,100,4):
            size = 3 if y%20==0 else 1
            hud.bar(edge+d*size if d<0 else edge+1,y,size)
    logo(hud,4,3,'ION',2,2,12)
    logo(hud,5,21,'RIFT',1,1,8)
    for j in range(3):
        hud.bar(39-j,21+3*j,3)
    for y,label in [(36,'SCORE'),(56,'HULL'),(76,'POWER')]:
        hud.text(4,y,label)
        hud.bar(8+4*len(label),y+2,34-4*len(label))
    for x in range(4,42,4):
        for i in range(3):
            hud.dot(x+i,97-i)
    for _ in range(35):
        hud.dot(rng.randrange(117,159),rng.randrange(30))
    for y in range(-11,12):
        for x in range(-11,12):
            if x*x+y*y<=121:
                hud.dot(137+x,15+y, x*x+y*y>98 or
                        (x+y//2<-1 and (x+2*y)%5<3) or x+y//2<-7)
    for x in range(-20,21):
        y=15-x//3
        hud.bar(137+x,y-1,1,4,False)
        hud.bar(137+x,y,1,2)
    hud.text(119,34,'SECTOR')
    hud.text(132,44,'/ 3')
    hud.bar(119,54,36)
    for y,label in [(59,'WASD MOVE'),(68,'SPACE GUN'),(77,'P PAUSE')]:
        hud.text(119,y,label)
    # Jagged ridgeline.
    for x in range(117,160):
        h=max(1,13-abs(x-146),10-abs(x-133))+rng.randrange(3)
        for i in range(h):
            if i==h-1 or (x-i)%4==0:
                hud.dot(x,99-i)
    packed = bytearray()
    for y in range(25):
        row=hud.data[y*80:y*80+80]
        packed.extend(row[:24]+row[56:])
    out=db('panels',packed)
    for name,rows in sprites.items():
        pic=bytearray()
        for y in range(4):
            c=Canvas(8,12)
            c.pattern(0,y,rows)
            pic.extend(c.data)
        out+=db(name,pic)
    glyphs=bytearray()
    for i in range(10):
        c=Canvas(4,8)
        c.text(0,1,str(i))
        glyphs.extend(c.data)
    out+=db('digits',glyphs)
    # Four scroll phases of a 64-line repeating star strip.
    stars=[(rng.randrange(64),rng.randrange(64)) for _ in range(29)]
    for phase in range(4):
        c=Canvas(64,64)
        for x,y in stars:
            c.dot(x,(y+phase)%64)
        for x,y in [(6,6),(52,19),(26,36),(44,55)]:
            c.pattern(x,y+phase,'.#./#.#/.#.')
        out+=db('sky'+str(phase),c.data)
    for name,top,bottom in [('intro','ION RIFT','SPACE START'),('lost','GAME OVER','SPACE RETRY'),
                            ('win','ALL CLEAR','SPACE AGAIN'),('paused','PAUSED','P RESUME')]:
        c=Canvas(64,24)
        for y in (0,23):
            c.bar(1,y,62)
        if top=='ION RIFT':
            logo(c,4,5,top,1,1,7)
        else:
            c.text(32-len(top)*2,5,top)
        c.text(32-len(bottom)*2,16,bottom)
        out+=db(name,c.data)
    return out+db("wire",frames(Canvas))

def record(payload):
    return b':'+payload+bytes([-sum(payload)%256])

def build():
    source=(root/'rift.asm').read_text(encoding='ascii')+'\n'+art()
    base,code,names=assemble(source)
    assert base==0x8100 and base+len(code)<0xd000
    tape=record(base.to_bytes(2,'big'))
    for i in range(0,len(code),255):
        chunk=code[i:i+255]
        tape+=record(bytes([len(chunk)])+chunk)
    tape+=record(bytes([0]))
    (root/'ion-rift.cmt').write_bytes(tape)
    print(f'{len(code)} bytes at {base:04X}, {len(tape)} bytes CMT')
    return names

if __name__=='__main__':
    build()
