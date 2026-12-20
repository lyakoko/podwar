"""Generate the skinned stage asset. See CREDITS.md for the two CC0 inputs."""
import sys, math, json, struct
from math import sin,cos,pi
from pathlib import Path
import numpy as np, os
obj=Path(sys.argv[1])/'mesh.obj'
verts=[]; parts={}
for line in obj.read_text().splitlines():
 if line.startswith('v '): verts.append(list(map(float,line.split()[1:])))
 if line.startswith('g '): g=line.split()[1];parts[g]=[]
 if line.startswith('f '):
  face=[int(p.split('/')[0])-1 for p in line.split()[1:]]
  for n in range(2,len(face)):parts[g].append([face[0],face[n-1],face[n]])
v=np.array(verts);f=np.array(parts['body'])
p=v[np.unique(f)]
delta=np.loadtxt(obj.with_name("male.target"))
v[delta[:,0].astype(int)]+=delta[:,1:]*.88
def joint(name):return v[np.unique(parts['joint-'+name])].mean(0)

rng=np.random.default_rng(216)
surface=0; tags=[]
V=[]; F=[]; C=[]; J=[]; W=[]
bones={}
def bone(name,parent,p):
    bones[name]=(len(bones),parent,np.array(p,float))
bone('Root',None,[0,-8.18,0])
bone('Hips','Root',[0,.48,0])
bone('Chest','Hips',[0,1.52,0])
bone('Neck','Chest',[0,6.17,.23])
bone('Head','Neck',[0,7.27,.45])
bone('Glasses','Head',[0,8.1,1.54])
for s,name in [(-1,'Left'),(1,'Right')]:
    bone(name+'Thigh','Hips',[s, .65,0])
    bone(name+'Shin',name+'Thigh',[1.48*s,-3.39,.31])
    bone(name+'Foot',name+'Shin',[1.85*s,-7.28,0])
    bone(name+'Arm','Chest',[2.01*s,5.63,0])
    bone(name+'Elbow',name+'Arm',[2.85*s,2.95,.79])
    bone(name+'Hand',name+'Elbow',[-1.95,1.61,2.99] if s<0 else [1.32,4.59,2.74])
bone('Mic','RightHand',[1.22,4.87,2.69])

def rgb(color):
    if isinstance(color,str):return np.array(list(bytes.fromhex(color)))/255.
    return np.array(color)
def unit(vec):
    return vec/max(np.linalg.norm(vec),1e-10)
def add(points,faces,color,joint,blend=None):
    points=np.array(points)
    F.extend(np.array(faces,dtype=int)+len(V))
    tags.extend([surface]*len(points))
    V.extend(points)
    C.extend(np.broadcast_to(rgb(color),(len(points),3)))
    j=np.zeros((len(points),4),np.uint16)
    w=np.zeros((len(points),4))
    j[:,0]=bones[joint][0];w[:,0]=1
    if blend:
        other,t=blend
        j[:,1]=bones[other][0]
        w[:,1]=np.clip(t,0,1)
        w[:,0]=1-w[:,1]
    j[w==0]=0
    J.extend(j);W.extend(w)

def grid(m,n,closed=True):
    ix=np.arange((m-1)*n)
    nxt=(ix//n)*n+(ix+1)%n
    faces=np.vstack((np.stack((ix,nxt,ix+n),1),np.stack((nxt,nxt+n,ix+n),1)))
    if closed:
        k=np.arange(1,n-1);z=k*0
        faces=np.vstack((faces,np.stack((z,k+1,k),1),np.stack((z,k,k+1),1)+(m-1)*n))
    return faces

def loft(rows,color,j,n=24,wrinkle=0,blend=None):
    pts=[];colors=[]
    for i,(y,x,z,rx,rz) in enumerate(rows):
        for k in range(n):
            a=k*2*pi/n
            q=sin(5*a+i*.68)+.58*sin(9*a-i)
            r=1+wrinkle*q
            pts.append([x+r*rx*sin(a),y+wrinkle*.84*sin(3*a+i*.6),z+r*rz*cos(a)])
            colors.append(rgb(color)*(1+wrinkle*2.7*q))
    add(pts,grid(len(rows),n),colors,j,blend and (blend[0],blend[1](np.asarray(pts))))

def tube(path,radii,color,j,n=10,aspect=1,blend=None):
    path=np.array(path,float)
    radii=np.broadcast_to(radii,len(path))
    tan=np.gradient(path,axis=0)
    ref=np.eye(3)[np.argmin(np.abs(tan[0]))]
    pts=[]
    for pos,t,r in zip(path,tan,radii):
        t=unit(t); u=unit(np.cross(t,ref));ref=unit(np.cross(u,t))
        for k in range(n):
            a=k*2*pi/n
            pts.append(pos+r*(ref*cos(a)+u*sin(a)*aspect))
    add(pts,grid(len(path),n),color,j,blend and (blend[0],blend[1](np.asarray(pts))))

def ball(p,r,color,j,n=16):
    x,y,z=p; a,b,c=r
    loft([(y+b*sin(t),x,z,a*cos(t),c*cos(t)) for t in np.linspace(-1.555,1.555,n//2+2)],color,j,n)
def bez(a,b,c,d,steps=10):
    t=np.linspace(0,1,steps)[:,None]
    return (1-t)**3*a+3*(1-t)**2*t*b+3*(1-t)*t*t*c+t**3*d

skin='D7A18B';black='16151D';coal='25242A';silver='C1BDBC';white='F6EFE5'
def fabric(pts,columns,color,boneName,blend=None):
    rows=len(pts)//columns
    faces=grid(rows,columns,False)
    faces=faces[(np.arange(len(faces))%columns)!=columns-1]
    add(pts,faces[:,::-1] if columns==2 else faces,color,boneName,blend and (blend[0],blend[1](np.asarray(pts))))
host='--host' in sys.argv
if host:
    # Original club MC. A stitched balaclava, silver wraparound visor and shell jacket.
    skin='975940'
    coal='242337'
    crimson='B2203B'
    loft([(5.82,0,.15,.78,.74),(6.44,0,.18,.66,.68),(7.11,0,.32,.639,.75),
          (7.41,0,.45,.754,.934),(7.75,0,.54,.833,1.14),(8.24,0,.55,.852,1.081),
          (8.64,0,.52,.756,.94),(8.94,0,.49,.59,.79),(9.145,0,.467,.36,.48),
          (9.22,0,.47,.12,.17)],'16151E','Head',40,.012,
          ('Neck',lambda pts:(7.8-pts[:,1])/1.4))
    # Seam ridges and vent slots sit above the fabric.
    for side in (-1,1):
        tube([[.18*side,7.15,1.12],[.36*side,7.48,1.437],[.46*side,7.73,1.518],
              [.71*side,7.95,1.186],[.78*side,8.42,.97],[.48*side,8.96,.97]],
             .018,'525164','Head',8)
        for k in range(3):
            y=7.49+.089*k
            tube([[.045*side,y,1.64+.03*k],[.284*side,y+.056,1.589+.03*k]],
                 .024,'77747C','Head',6)
    def visorPoint(t,h):
        return [.928*sin(t),8.163+h+.113*abs(sin(t)),.585+1.204*cos(t)]
    arc=np.linspace(-1.59,1.59,52)
    for lower,upper,color in [(-.207,.21,'838DAB'),(-.11,.16,'292343'),(-.07,.08,'504883'),
                              (.085,.107,'AABEFF'),(-.196,-.158,'E0DDD9')]:
        strip=[visorPoint(t,h) for h in [lower,upper] for t in arc]
        fabric(strip,len(arc),color,'Glasses')
    for h in [-.226,.229]:
        tube([visorPoint(t,h) for t in arc],.037,'D0CDCA','Glasses',9)
    for s in (-1,1):
        tube([visorPoint(1.5*s,0),[s*.94,8.18,-.21]],.088,black,'Head')
        for d in [0,.16]:
            ball([s*(.87+d),8.128,.33],[.169,.482,.414],coal if d==0 else black,'Head',24)
        ball([s*1.155,8.128,.33],[.054,.29,.26],crimson,'Head')
    tube([[1.04*cos(t),8.19+1.293*sin(t),.332] for t in np.linspace(0,pi,32)],.092,black,'Head',12,1.9)
    hipBlend=('Hips',lambda pts:(2.72-pts[:,1])/1.86)
    torso=[(-.06,2.01,1.24),(.22,2.06,1.28),(.37,2.26,1.44),(.94,2.28,1.46),
           (1.66,2.15,1.42),(2.28,2.19,1.45),(3.24,2.18,1.43),(4.15,2.34,1.49),
           (5.33,2.49,1.385),(5.74,2.35,1.243),(6.09,1.78,1.129),(6.28,1.16,.986)]
    loft([(y,0,.08,w,d) for y,w,d in torso],coal,'Chest',48,.019,hipBlend)
    loft([(5.87,0,.19,1.75,1.38),(6.22,0,.2,1.46,1.25),(6.92,0,.26,1.24,1.117),
          (7.02,0,.26,1.22,1.09),(6.83,0,.26,.997,.97)],crimson,'Chest',44,.026)
    for s in (-1,1):
        for y,w,c in [(4.73,.184,crimson),(4.46,.036,white)]:
            tube([[s*.04,y,1.634],[s*1.23,y+.31,1.411],[s*2.08,y+.61,.918],
                  [s*2.313,y+.66,.41]],w,c,'Chest',10)
        tube([[s*.85,1.42,1.46],[s*1.78,2.59,1.049]],.084,black,'Chest')
    tube([[0,.12,1.46],[0,.5,1.6],[0,2.23,1.59],[0,4.36,1.649],[0,5.77,1.46],
          [0,6.15,1.533],[0,6.95,1.43]],.047,silver,'Chest',10,blend=hipBlend)
    for k in range(2):
        chain=bez([-1.38,6.024,1.13],[-.96,3.8-.61*k,1.946],
                  [.96,3.8-.61*k,1.946],[1.38,6.024,1.13],38)
        for i,point in enumerate(chain):
            ball(point,[.082,.098,.052],silver if i%2 else '959081','Chest',8)
else:
    surface=1
    # Keep the connected neck and unmodified edge loops around eyes and mouth.
    ff=f[(v[f,1].min(axis=1)>6.12)&(abs(v[f,0]).max(axis=1)<.869)]
    idx,tri=np.unique(ff,return_inverse=True)
    points=v[idx].copy();tri=tri.reshape(-1,3)
    # Split triangles before sculpting lip edges, lid shadows and cheek planes.
    edges=np.concatenate([tri[:,[0,1]],tri[:,[1,2]],tri[:,[2,0]]])
    pairs,rev=np.unique(np.sort(edges,axis=1),axis=0,return_inverse=True)
    ab,bc,ca=(rev+len(points)).reshape(3,-1)
    a,b,c=tri.T
    tri=np.vstack([np.stack(t,1) for t in [(a,ab,ca),(ab,b,bc),(ca,bc,c),(ab,bc,ca)]])
    points=np.vstack((points,points[pairs].mean(1)))
    # Smooth triangulation ridges, retaining the lid and lip borders.
    edges=np.vstack((tri[:,[0,1]],tri[:,[1,2]],tri[:,[2,0]]))
    degree=np.bincount(edges[:,0],minlength=len(points))
    for _ in range(3):
        avg=np.zeros_like(points)
        np.add.at(avg,edges[:,0],points[edges[:,1]])
        points+=.32*(avg/np.maximum(1,degree[:,None])-points)
    x,y,z=points.T
    x*=1.012
    y+=.046*np.exp(-((y-7.03)/.24)**2)
    z-=.028*np.exp(-((y-7.32)/.22)**2)*np.clip(z,0,1)
    x*=1-.19*np.clip((6.95-y)*2,0,1)
    def spot(cx,cy,w,h):
        return np.exp(-((abs(x)-cx)/w)**2-((y-cy)/h)**2)*np.clip((z-.7)*2,0,1)
    x*=1+.105*spot(.43,7.33,.4,.32)+.038*spot(.52,7.82,.35,.32)
    z+=.055*spot(.42,7.83,.24,.25)-.043*spot(.0,7.74,.13,.14)+.053*spot(.15,7.41,.2,.13)
    y+=.044*spot(.24,7.38,.12,.08)-.035*spot(.36,8.19,.25,.088)
    x*=1-.063*spot(.53,7.44,.36,.33)
    y-=.013*spot(.19,7.38,.11,.08)
    colors=np.tile(rgb(skin),(len(points),1))
    def glaze(tint,alpha):
        colors[:]+= (rgb(tint)-colors)*np.clip(alpha,0,1)[:,None]
    glaze('955E55',.67*np.clip((7.14-y)*2,0,1))
    glaze('C36658',.26*spot(.44,7.83,.26,.17)+.29*spot(0,7.73,.14,.12))
    glaze('633A32',.48*spot(.321,8.115,.23,.105)+.25*spot(.295,8.01,.22,.11))
    glaze('7E4136',.4*spot(.1,7.63,.15,.042))
    glaze('452426',.85*spot(.078,7.65,.042,.023))
    glaze('C07770',np.clip((.232-abs(x))*45,0,1)*np.exp(-((y-7.395)/.082)**4)*np.clip((z-1.42)*12,0,1))
    glaze('774243',.69*spot(.04,7.395,.19,.014))
    glaze('FCBCAD',.63*spot(.054,7.342,.126,.024))
    glaze('784C42',.38*spot(.37,8.225,.21,.062)+.27*spot(.57,7.63,.18,.2))
    glaze('EECDBE',.27*spot(.24,7.91,.175,.057)+.28*spot(.025,7.9,.064,.175))
    glaze('844942',.39*spot(.0,7.286,.177,.034))
    glaze('5C3730',.38*spot(.18,7.396,.065,.016))
    colors+=rng.normal(0,.007,(len(points),1))
    add(points,tri,colors,'Head',('Neck',np.clip((7.32-y)/.58,0,1)*np.clip((1.28-z)*2,0,1)))
    for s in [-1,1]:
        surface=4
        ex=s*.30
        ball([ex,8.098,1.307],[.162,.154,.166],'C8B2A6','Head',32)
        ball([ex,8.095,1.467],[.068,.068,.011],'394346','Head',24)
        ball([ex,8.095,1.476],[.033,.033,.007],'18151C','Head')
        ball([ex+.015,8.116,1.484],[.01,.01,.004],'FFFFFF','Head')
        for i in range(32):
            a=i*pi/16
            tip=np.array([cos(a),sin(a),0])
            p=np.array([ex,8.095,1.479])
            tube([p+tip*.034,p+tip*.061],[.002,.001],'806553' if i%3 else '99A7A2','Head',4)
        surface=2
        for i in range(48):
            t=i/48;px=.112+t*.412
            py=8.241+.059*sin(t*3)-.014*t+rng.normal(0,.011)
            pz=1.596-.236*t**2
            tube([[px*s,py,pz],[(px+.066)*s,py+.036-t*.063,pz-.062*t]],[.009,.001],'564038','Head',5)
        for i in range(14):
            t=i/13
            p0=[s*(.164+.27*t),8.097+.044*sin(t*pi),1.454-.044*(t-.4)**2]
            tube([p0,np.array(p0)+[s*.009,.011,.014]],[.004,.0005],'49372C','Head',4)
    surface=3
    # Separate steel septum ring and beads
    arc=[[.057*cos(t),7.612+.059*sin(t),1.66-.03*sin(t)] for t in np.linspace(2.17,7.24,32)]
    tube(arc,.009,silver,'Head')
    for p in [arc[0],arc[-1]]:
        tube([p,[p[0],7.66,1.564]],.009,silver,'Head')
        ball(p,[.013]*3,'E9E4DF','Head')


    surface=2
    # Asymmetrical layered hair. Locks run from the crown to the temple or nape.
    loft([(7.2,0,-.17,.54,.32),(7.81,0,.03,.795,.554),(8.44,0,.47,.839,.971),
          (8.76,0,.535,.746,.905),(9.05,0,.5,.516,.65),(9.252,0,.48,.12,.19)],'AD906F','Head',40,.022)
    for i in range(1710):
        az=i*2.39996;sn=sin(az);cs=cos(az)
        front=cs>.61
        fringe=.5+.3*sin(az*8)
        end=(8.08+.27*fringe if front else 7.15+.39*cs+.187*sin(az*5))+rng.normal(0,.124)
        extra=rng.uniform(-.03,.095)+.045*sin(az*5)
        out=np.array([sn,0,cs])
        side=np.array([cs,0,-sn])
        root=np.array([-.1,9.223+extra,.48])+out*rng.uniform(.015,.23)
        mid=np.array([.0,9.325+extra,.535])+out*np.array([.855,0,1.08])+side*(.13*sin(az*4))
        bend=np.array([0,(end+9.2)*.5,.543])+out*[.84+extra,0,1.15+extra]
        tip=np.array([0,end,.586])+out*[.88+extra,0,1.04+extra]
        if front:
            tip[2]=1.635-.24*sn**2+rng.uniform(-.02,.054)
            tip[0]+=sin(az*9)*.055
            bend[2]+=.11
        else:
            tip+=out*rng.uniform(-.13,.14)
            if cs>.28:tip[2]-=.19
        drift=side*(rng.normal(.0,.052)+sin(az*6)*.09)
        curve=bez(root,mid,bend,tip+drift,12)
        curve+=np.sin(np.linspace(0,pi*2,12))[:,None]*drift*.68
        if not front:
            u=np.linspace(0,1,12)
            curl=.045*sin(az*8)+rng.uniform(-.034,.06)
            radius=np.interp(u,[0,.15,.29,.45,.6,.78,.9,1],[.08,.54,.815,.9,.905,.861,.82,.83+curl])
            radius+=extra*.65*np.sin(u*pi*.85)
            curve[:,0]=sn*radius+drift[0]*np.sin(u*4)
            curve[:,2]=.50+cs*radius*1.225+drift[2]*np.sin(u*5)
            curve[:,1]=np.interp(u,[0,.18,.33,.5,1],[9.245+extra,9.108+extra,8.805+extra,8.42+extra,end])
            curve[-3:]+=out*np.array([.005,.014,.068])[:,None]
        else:
            curve+=np.linspace(0,1,12)[:,None]*[.113*sin(az*4+.91),0,.017]
        u=np.linspace(0,1,12)
        curve+=side*np.sin(u[:,None]*7+az*9)*u[:,None]*rng.uniform(.016,.09)
        curve+=out*u[:,None]**3*rng.uniform(-.041,.103)
        if front:
            curve[:,0]+=.09*np.sin(az*6+.5)*u**2
            curve[:,2]-=.067*u**4
        w=rng.uniform(.021,.048) if i<490 else rng.uniform(.005,.013)
        shade=rng.choice(['B39F88','CABCA7','D5C9B6','E2D9CA','CEBDA4','A99784'])
        k0=len(C)
        tube(curve,w*np.array([.19,.67,.91,1,1,.97,.94,.89,.83,.62,.34,.018]),shade,'Head',5,.5)
        C[k0:]=np.asarray(C[k0:])*np.repeat(.71+.31*np.sin(u*2.35),5)[:,None]
    surface=3
    # Oversized acetate frames, smoky amber lenses.
    for s in [-1,1]:
        def rim(t,r):
            a,b=cos(t),sin(t)
            x=.414+.382*r*np.sign(a)*abs(a)**.75
            y=8.09+.301*r*np.sign(b)*abs(b)**.8-.06*a
            return [s*x,y,1.685-.33*x*x]
        tube([rim(t,1) for t in np.linspace(0,2*pi,54)],.044,black,'Glasses',10)
        pts=[rim(t,r) for r in np.linspace(.001,.99,7) for t in np.arange(48)*pi/24]
        triangles=grid(7,48,False)
        add(pts,triangles[:,::s],np.array([rgb('8F4D1B')*(1.13+.65*(p[1]-7.75)) for p in pts]),'Glasses')
        tube([[s*.778,8.16,1.48],[s*.834,8.14,1.24],[s*.823,8.102,.53],[s*.792,8.02,.33]],.039,black,'Glasses')
        ball([s*.757,8.16,1.535],[.024]*3,silver,'Glasses')
    tube([[-.17,8.26,1.678],[0,8.27,1.71],[.17,8.26,1.678]],.048,black,'Glasses')

    # Fitted shirt, overlapping open leather panels, seams and double rows of snaps.
    torso=[(-.25,2.01,1.19),(-.12,2.014,1.19),(.6,1.92,1.12),(1.2,1.87,1.13),
           (1.55,1.96,1.14),(2.25,1.82,1.04),(2.7,1.77,1.05),(3.36,1.79,1.14),
           (4.38,1.955,1.28),(5.16,2.12,1.26),(5.66,2.165,1.065),
           (6.08,1.8,1.04),(6.46,.805,.78)]
    hipBlend=('Hips',lambda pts:(2.72-pts[:,1])/1.86)
    surface=0
    loft([(y,0,.15,w,d) for y,w,d in torso],white,'Chest',48,.024,hipBlend)
    panel=[]
    surface=5
    pattern=np.asarray(torso[2:])
    for i,y in enumerate(np.linspace(pattern[0,0],pattern[-1,0],64)):
        w,d=[np.interp(y,pattern[:,0],pattern[:,k]) for k in (1,2)]
        for t in np.linspace(.44,2*pi-.44,58):
            q=.036*sin(11*t+y*.97)+.021*sin(22*t-y*1.6)+.047*sin(12*y+5*cos(3*t))*np.exp(-((y-1.6)/1.18)**2)
            panel.append([(w+.198+q)*sin(t),y+.043*cos(4*t+i*.072),.148+(d+.23+q)*cos(t)])
    fabric(panel,58,coal,'Chest',hipBlend)
    for s in [-1,1]:
        edge=np.array(panel[::58])*[s,1,1]
        tube(edge,.037,black,'Chest',8,blend=hipBlend)
        tube(edge+[s*.085,0,-.021],.012,'605754','Chest',6,blend=hipBlend)
        for k in range(2,61,2):
            p=edge[k]
            tube([p+[0,0,.026],p+[s*.049,0,.026]],.011,'8B8180','Chest',5)
        for k in (3,15,27,39,51,59):
            xyz=edge[k]+[s*.17,0,-.054]
            ball(xyz,[.063,.063,.029],silver,'Chest',12)
            ball(xyz+[0,0,.024],[.032,.032,.016],black,'Chest',10)
        lapel=[[s*.803,6.28,1.231],[s*.06,5.83,1.54],[s*.615,5.06,1.63],[s*.176,5.57,1.64]]
        add(lapel,np.array([[0,2,1],[1,2,3]])[:,::-s],white,'Chest')
        tube([[s*.73,5.96,1.135],[s*.661,5.56,1.46],[s*.615,5.06,1.63]],.017,'C5C3C0','Chest')
        tube([[s*1.65,2.25,1.08],[s*1.235,1.55,1.32]],.046,black,'Chest')
    loft([(5.78,0,.2,.915,.92),(6.36,0,.195,.869,.814),(6.58,0,.18,.777,.786)],white,'Chest')
    for s in [-1,1]:
        flap=[(s*.83,6.42,.84),(s*.14,5.64,1.66),(s*.72,5.12,1.66),(s*1.03,5.71,1.39)]
        add(flap,np.array([[0,1,2],[0,2,3]])[:,::s],white,'Chest')
        tube(flap[1:],.012,'C1B5A9','Chest',6)
    surface=0
    pink='B85366'
    loft([(5.08,0,1.534,.149,.12),(5.42,0,1.51,.318,.156),(5.54,0,1.478,.28,.133)],pink,'Chest')

for s in [-1,1]:
    if not host:
        stripe=[]
        for i in range(31):
            t=i/30; y=5.24-4.42*t
            z=1.665-.194*sin(t*pi)+.1*t
            x=s*(.11+.42*t+.105*sin(t*pi))
            w=(.157+.12*t)*(1 if i<29 else (30.01-i)/2)
            stripe.extend([[x-w,y-.113,z],[x+w,y+.113,z]])
            if i%2==1:tube([[x-w,y-.113,z+.012],[x+w,y+.113,z+.012]],.011,'F8DAD5','Chest',6)
        fabric(stripe,2,pink,'Chest')
    # Sewn trousers with creased knees, boot shafts, welts and lacing.
    name='Right' if s>0 else 'Left'
    thigh=name+'Thigh'; shin=name+'Shin';foot=name+'Foot'
    def legX(y):return s*(1.025-.114*y)
    rows=[(-7.12,.747),(-6.9,.883),(-6.72,.811),(-6.57,.936),(-6.4,.833),
          (-5.85,.89),(-4.46,.794),(-4.05,.86),(-3.76,.827),(-3.54,.898),(-3.35,.96),
          (-3.15,.924),(-2.87,.984),(-2.06,1.008),(-.77,1.086),(.46,1.072),(.88,.996)]
    loft([(y,legX(y),.16+.2*sin(-y*.42),r,r*1.1) for y,r in rows],
         '24242A',thigh,32,.05,(shin,lambda pts:(-pts[:,1]-2.9)/1.1))
    loft([(-.98,0,0,1.55,1.02),(-.57,0,0,1.91,1.066),(.73,0,0,1.84,1.064)],'24242A','Hips') if s<0 else None
    x=s*1.85
    loft([(y,x,z,w,d) for y,z,w,d in [(-8.14,.65,.722,1.53),(-7.84,.65,.718,1.49),
        (-7.66,.58,.699,1.433),(-7.47,.34,.682,1.169),(-7.244,.098,.709,.936),
        (-6.77,0,.752,.84),(-6.47,0,.79,.849)]],black,foot,32,.012)
    loft([(-8.18,x,.65,.731,1.55),(-8.025,x,.65,.735,1.54)],'0A0B0E',foot,32)
    for i in range(6):
        a=np.array([x,-7.49+i*.122,1.496-.116*i])
        tube([a+[-.367,0,0],a+[0,.015,.057],a+[.367,.094,-.077]],.026,'55535A',foot,7)


# Continuous sleeves with a blended elbow, gathered cuff and a rolled seam.
for s,name in [(-1,'Left'),(1,'Right')]:
    upper,lower,hand=[name+p for p in ['Arm','Elbow','Hand']]
    a,b,c=[bones[key][2] for key in [upper,lower,hand]]
    blend=(lower,lambda pts:np.clip(.5+(pts-b)@unit(c-a)/1.44,0,1))
    path=[a+(b-a)*t for t in [-.151,-.122,-.077,.025,.13,.33,.62,.75,.81,.876]]
    path+=[b+(c-b)*t for t in [.086,.161,.21,.33,.5,.72,.76,.812,.874,.94,.966]]
    radii=[.105,.453,.627,.767,.792,.771,.69,.66,.719,.661,.673,.615,.69,.617,.592,.552,.591,.543,.574,.546,.548]
    surface=5
    q=np.arange(len(path))
    curve=np.array([np.interp(np.linspace(0,q[-1],63),q,v) for v in np.asarray(path).T]).T
    t=np.linspace(0,1,len(curve))
    rr=np.interp(t*q[-1],q,radii)+.054*np.sin(t*112)*np.exp(-((t-.58)/.19)**2)+.019*np.sin(t*48)
    tube(curve,rr,coal,upper,32,1.035,blend)
    tube(curve+np.column_stack((s*rr,np.zeros(len(rr)),np.zeros(len(rr)))),.018,'504B49',upper,6,1,blend)
    surface=0
    if host:
        tube(path[3:7],np.array(radii[3:7])+.033,crimson,upper,28,1.035,blend)
        tube(path[13:15],np.array(radii[13:15])+.022,'D1CFBE',upper,28,1.034,blend)
    tube([c+.18*(b-c),c+.04*(b-c)],.569,black,lower,28)
    tube([c+.16*(b-c),c+.152*(b-c)],.579,'4C4548',lower,24)
    tube([c+.09*(b-c),c+.015*(b-c)],.467,white,lower,24)
    surface=1
    tube([c+.096*(b-c),c,c-.105*(b-c)],[.36,.325,.302],skin,hand,20)
    if s<0:
        # Keep the original connected fingers, rotate into a relaxed stage pose.
        axis=unit(joint('l-finger-3-1')-joint('l-hand'))
        src=joint('l-hand')
        inds=((v[:,0]>3.7)&(((v-src)@axis)>-.28))
        keep=f[np.all(inds[f],1)]
        vi,ft=np.unique(keep,return_inverse=True)
        local=(v[vi]-src)
        right=unit(np.cross(axis,[1,0,0]))
        basis=np.array([right,np.cross(axis,right),axis])
        if not host:
            # Hands in centimetres converted to metres, fingertips along local Y.
            across=unit(joint('l-finger-2-1')-joint('l-finger-5-1'))
            normal=unit(np.cross(across,axis))
            handpoints=local@np.array([np.cross(axis,normal),axis,normal]).T*.092
            directory=Path(__file__).resolve().parents[1]/'Assets/Resources/People'
            for sign,label in [(-1,'LeftPalm'),(1,'RightPalm')]:
                with (directory/(label+'.obj')).open('w',newline='\n') as file:
                    file.write('# MakeHuman hm08 derivative, CC0. See CREDITS.md\n')
                    for p0 in handpoints: file.write('v %.6f %.6f %.6f\n'%tuple(p0*[sign,1,1]))
                    for tri0 in ft.reshape(-1,3)[:,::sign]:file.write('f %d %d %d\n'%tuple(tri0+1))
        down=unit(np.array([.22,-.42,.88]))
        across=unit(np.cross(down,[0,1,0]))
        dest=np.array([across,np.cross(down,across),down])
        pts=local@basis.T@dest*.858
        pts[:,0]*=-1
        add(pts+c,ft.reshape(-1,3)[:,::-1],skin,hand)
    else:
        ball(c+[0,.153,.045],[.376,.445,.296],skin,hand)
        for k in range(4):
            q=c+[.137-k*.113,.417-.14*k,.117+.093*k]
            curve=bez(q+[.08,0,-.08],q+[.11,.12,.43],q+[-.41,.03,.426],q+[-.49,-.162,.069])
            tube(curve,np.linspace(.108,.076,len(curve)),skin,hand)
            ball(curve[-1],[.077]*3,skin,hand,10)
            if k==1:tube(curve[3:5],.115,silver,hand)
        tube([c+[-.034,-.09,.058],c+[-.305,.03,.013],c+[-.435,.358,.07]],[.17,.142,.103],skin,hand)
micTip=np.array([.22,6.42,2.093]); micEnd=np.array([2.11,3.737,3.821])
tube([micEnd,micTip],[.142,.198],black,'Mic',24)
for t in [.03,.08,.834,.873]:
    tube([micEnd+t*(micTip-micEnd),micEnd+(t+.014)*(micTip-micEnd)],.202,silver,'Mic',24)
surface=3
ball(micTip,[.33,.33,.33],'46434A','Mic',24)
for i in range(-4,5):
    r=.333*cos(.22*i)
    tube([[micTip[0]+r*cos(t),micTip[1]+.33*sin(i*.22),micTip[2]+r*sin(t)] for t in np.linspace(0,2*pi,32)],.009,'717075','Mic',5)
# Export standard glTF binary with linear vertex colours, joints and inverse binds.
vertices=(np.asarray(V)+[0,8.18,0])*.1
faces=np.asarray(F)
normals=np.zeros_like(vertices)
a,b,c=vertices[faces].transpose(1,0,2)
faceNormals=np.cross(b-a,c-a)
for k in range(3):np.add.at(normals,faces[:,k],faceNormals)
lengths=np.linalg.norm(normals,axis=1)
normals[lengths<1e-10]=[0,1,0]
normals/=np.linalg.norm(normals,axis=1)[:,None]
colors=np.clip(C,0,1)**2.2
doc={'asset':{'version':'2.0','generator':'Podwar / Stage atelier'},'scene':0,'scenes':[{'nodes':[0,len(bones)]}],
     'accessors':[],'bufferViews':[],'nodes':[],'meshes':[{'name':'madk1d','primitives':[]}],
     'materials':[{'name':'Vertex paint','doubleSided':True,'pbrMetallicRoughness':{'metallicFactor':0,'roughnessFactor':.57}}]}
blob=bytearray()
def acc(data,kind,typ=5126):
    d=np.array(data,dtype={5126:'<f4',5125:'<u4',5123:'<u2'}[typ])
    k=len(doc['accessors'])
    desc={'bufferView':k,'componentType':typ,'count':len(d),'type':kind}
    if k==0:desc.update(min=d.min(0).tolist(),max=d.max(0).tolist())
    doc['bufferViews'].append({'buffer':0,'byteOffset':len(blob),'byteLength':d.nbytes})
    if k<=5:doc['bufferViews'][-1]['target']=34963 if k==5 else 34962
    doc['accessors'].append(desc)
    blob.extend(d.tobytes());blob.extend(bytes(-len(blob)%4))
    return k
attrs={'POSITION':acc(vertices,'VEC3'),'NORMAL':acc(normals,'VEC3'),'COLOR_0':acc(colors,'VEC3'),
       'JOINTS_0':acc(J,'VEC4',5123),'WEIGHTS_0':acc(W,'VEC4')}
doc['meshes'][0]['primitives'].append({'attributes':attrs,'indices':acc(faces.flatten(),'SCALAR',5125),'material':0})
bind=[]
for key,(i,parent,p) in bones.items():
    center=(p+[0,8.18,0])*.1
    t=center if not parent else (p-bones[parent][2])*.1
    node={'name':key,'translation':t.tolist()}
    if parent:doc['nodes'][bones[parent][0]].setdefault('children',[]).append(i)
    doc['nodes'].append(node)
    mat=np.eye(4);mat[3,:3]=-center
    bind.append(mat)
doc['nodes'].append({'name':'madk1d','mesh':0,'skin':0})
doc['skins']=[{'joints':list(range(len(bones))),'skeleton':0,'inverseBindMatrices':acc(bind,'MAT4')}]
if not host:
    attrs['_SURFACE']=acc(tags,'SCALAR')
    doc['bufferViews'][-1]['target']=34962
doc['buffers']=[{'byteLength':len(blob)}]
js=json.dumps(doc,separators=(',',':'),allow_nan=False).encode()
js+=b' '*(-len(js)%4)
assert np.allclose(np.sum(W,1),1) and np.isfinite(vertices).all() and faces.max()<len(vertices)
if host:
    doc['nodes'][-1]['name']='MC'
    doc['meshes'][0]['name']='MC'
out=Path(__file__).with_name('host.glb' if host else 'madk1d.glb')
out.write_bytes(struct.pack('<4sIIII',b'glTF',2,28+len(js)+len(blob),len(js),0x4e4f534a)+js+struct.pack('<II',len(blob),0x004e4942)+blob)
print(len(vertices),len(faces),len(bones),vertices.min(0),vertices.max(0))
