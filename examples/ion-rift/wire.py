# SPDX-License-Identifier: GPL-3.0-or-later
"""Orthographic roll of a twin-boom interceptor, oblique camera."""
from math import sin, cos, pi

def frames(canvas):
    verts = [(0,-16,0),(0,-4,4),(0,8,3),(0,11,-3),(0,-4,-3)]
    edges = [(0,1),(1,2),(2,3),(3,4),(4,0)]
    for sign in (-1,1):
        base=len(verts)
        verts.extend((x*sign,y,z) for x,y,z in [
            (3,-3,0),(4,10,0),(15,12,0),(13,4,1),
            (12,-5,0),(11,5,0),(9,10,-2),(4,11,6)])
        edges.extend((base+a,base+b) for a,b in [
            (0,1),(0,3),(1,2),(2,3),(3,4),(4,5),(5,2),(5,6),(6,1),(1,7)])
        edges.extend([(0,base),(1,base),(2,base+1),(3,base+1),(4,base),(2,base+7)])
    for frame in range(16):
        a=frame*pi/8
        c=canvas(40,32)
        pts=[(19+x*cos(a)-z*sin(a),15+.85*y+.34*(x*sin(a)+z*cos(a)))
             for x,y,z in verts]
        for i,j in edges:
            x,y=pts[i]
            dx,dy=pts[j][0]-x,pts[j][1]-y
            n=int(max(abs(dx),abs(dy)))+1
            for k in range(n+1):
                c.dot(round(x+k*dx/n),round(y+k*dy/n))
        yield from c.data
