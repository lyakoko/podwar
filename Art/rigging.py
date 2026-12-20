"""Generate editable, metre-scale stage modules. OBJ +Z faces the room."""
from pathlib import Path
import math
import numpy as np
from collections import defaultdict
dest=Path(__file__).resolve().parents[1]/'Assets/Resources/Rig'
dest.mkdir(exist_ok=True)
mesh=defaultdict(list)
def emit(name):
    for mat,parts in mesh.items():
        with (dest/(name+mat+'.obj')).open('w',newline='\n') as f:
            f.write('o '+name+mat+'\n')
            base=1
            for verts,faces in parts:
                for v in verts: f.write('v %.5f %.5f %.5f\n'%tuple(v))
                for face in faces:f.write('f '+' '.join(str(base+i) for i in face)+'\n')
                base+=len(verts)
    mesh.clear()
def norm(x):return x/np.linalg.norm(x)
def rod(mat,a,b,r,n=10,end=None):
    a,b=np.array(a),np.array(b)
    d=norm(b-a)
    u=norm(np.cross(d,[0,1,0] if abs(d[1])<.95 else [1,0,0]))
    v=np.cross(d,u)
    ring=[u*math.cos(i*math.tau/n)+v*math.sin(i*math.tau/n) for i in range(n)]
    vs=[a+r*t for t in ring]+[b+(r if end is None else end)*t for t in ring]
    fs=[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)]
    mesh[mat].append((vs,fs+[tuple(reversed(range(n))),tuple(range(n,2*n))]))
def case(mat,x,y,z,w,h,d,c=.012):
    a=w/2;b=h/2;c=min(c,a*.6,b*.6)
    ring=[(-a+c,-b),(a-c,-b),(a,-b+c),(a,b-c),(a-c,b),(-a+c,b),(-a,b-c),(-a,-b+c)]
    vs=[(x+i,y+j,z+k*d/2) for k in (-1,1) for i,j in ring]
    mesh[mat].append((vs,[(i,(i+1)%8,8+(i+1)%8,8+i) for i in range(8)]+[tuple(reversed(range(8))),tuple(range(8,16))]))
def tube(mat,path,r,n=8):
    for a,b in zip(path,path[1:]):rod(mat,a,b,r,n)
for x in (-.15,.15):
    for z in (-.15,.15):
        rod('Alloy',(x,0,z),(x,2,z),.026,12)
        for y in (.04,1.96):rod('Steel',(x,y-.025,z),(x,y+.025,z),.036)
    for i in range(8):
        y=i*.25;t=.15*(-1)**i
        rod('Alloy',(x,y,t),(x,y+.25,-t),.013)
        rod('Alloy',(t,y,x),(-t,y+.25,x),.013)
for j in range(3):
    tube('Black',[(.06+j*.03+.06*math.sin(i*.27),i/14,.03*math.sin(i*.35+j)) for i in range(29)],.014)
emit('Truss')
case('Black',0,0,0,1.08,.332,.59,.04)
case('Steel',0,0,.298,1.045,.313,.025,.035)
for x in (-.337,.337):
    for z,r,r2,m in [(.313,.143,.143,'Alloy'),(.321,.134,.112,'Black'),(.329,.106,.064,'Steel'),(.337,.056,.04,'Black')]:
        rod(m,(x,0,z),(x,0,z+.008),r,32,r2)
    for j in range(8):
        a=j*math.tau/8
        X=x+.136*math.cos(a);Y=.136*math.sin(a)
        rod('Black',(X,Y,.322),(X,Y,.328),.007,6)
    for i in range(-10,11):
        case('Black',x+i*.013,0,.349,.003,.268,.004,.0005)
    for side in (-1,1):
        case('Alloy',x*1.6,.105*side,0,.025,.065,.5)
case('Black',0,0,.32,.325,.28,.05)
for i in range(13):case('Steel',0,(i-6)*.019,.351,.301,.007,.012)
case('Glow',0,-.085,.364,.084,.013,.008)
emit('Array')
case('Black',0,.19,0,.51,.123,.28,.026)
for x in [-.208,.208]:
    case('Steel',x,.04,0,.062,.36,.15)
    rod('Alloy',(x-.045,0,0),(x+.045,0,0),.064,20)
for z,r,r2,m in [(-.24,.104,.16,'Black'),(-.18,.16,.17,'Steel'),(-.12,.17,.17,'Black'),(-.06,.17,.17,'Black'),(0,.17,.174,'Black'),(.06,.174,.19,'Steel'),(.12,.19,.19,'Black'),(.18,.19,.203,'Alloy'),(.24,.204,.188,'Black')]:
    rod(m,(0,0,z),(0,0,z+.06),r,32,r2)
for i in range(16):
    t=i*math.tau/16
    x=.17*math.sin(t);y=.17*math.cos(t)
    rod('Steel',(x,y,-.13),(x,y,.092),.012)
for i in range(7):
    x=0 if not i else .097*math.cos(i*math.tau/6)
    y=0 if not i else .097*math.sin(i*math.tau/6)
    rod('Alloy',(x,y,.3),(x,y,.31),.049,20)
    rod('Glow',(x,y,.31),(x,y,.329),.043,20,.034)
tube('Black',[(.09*math.cos(i*.24),.135+.18*math.sin(i*.24),-.16-.19*math.sin(i*.24)) for i in range(15)],.012)
emit('Head')
# A curved crown of tapered forged ribs, built in two mirrored halves.
for s in [-1,1]:
    def arc(t,r):return (s*r*math.sin(t),r*math.cos(t),.042*math.sin(t*7))
    for r in [1.32,1.49]:
        tube('Alloy',[arc(i*math.pi/80,r) for i in range(81)],.024)
    tube('Glow',[arc(i*math.pi/80,1.401) for i in range(81)],.012)
    for i in range(24):
        t=i*math.pi/24
        length=.22+.51*math.cos(4*t)**8+.12*math.sin(i*7)
        rod('Steel',arc(t,1.32),arc(t+.095,1.49),.021)
        rod('Alloy',arc(t,1.46),arc(t+.043,1.46+length*.46),.065,8,.039)
        rod('Alloy',arc(t+.043,1.46+length*.46),arc(t+.022,1.46+length),.039,8,.001)
emit('Crown')
