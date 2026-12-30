# Kit da Base na Lua, todo procedural. Uso: blender --background --python lua.py -- <saida.fbx> <saida.blend> <previas ou ->
# Frente = -Y, pe no chao. uv.x = brilho do metal, uv.y = luz propria + 2 x material.
import sys,os
sys.path.insert(0,os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','Comum'))
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from novolib import *
abertas()
OUT,BL,PREV=[os.path.abspath(a) if a!='-' else a for a in sys.argv[-3:]]
WH,GR,GRD,DK,OR,ORD,GOLD,CY,AMB,RED,BLUE,GLASS,INK=map(H,'eef0f6 a9b0c2 6f778c 2b2f3d ff7a2f b8481c e2a83c 6fe3ff ffd27a ff4a38 2a4fa8 16324a 14161f'.split())
R=random.Random(77)
def P(n,ao=.55,g=True,tx=0):
    k=K('LU_'+n,g,ao,tx);k.seg=1;k.livre=True;return k
def nz(v,s,o=0):return noise.noise(Vector(v)*s+Vector((o,o*1.7,o*.3)))
def rot(ax,a,c=(0,0,0)):return Matrix.Translation(c)@Matrix.Rotation(a,4,ax)
# ---------- cometas: rocha com crateras, casca escura e fendas de lava ----------
def cometa(n,rad,sub,seed,crat):
    k=P(n,.35,False,tx=ROCHA);Q=random.Random(seed)
    b=bmesh.new();bmesh.ops.create_icosphere(b,subdivisions=sub,radius=1);C=[]
    for i in range(crat):
        a=i*2.39996+seed;z=1-2*(i+.5)/crat;q=math.sqrt(1-z*z);C.append((Vector((math.cos(a)*q,math.sin(a)*q,z)),Q.uniform(.2,.5)))
    H0={}
    for v in b.verts:
        d=v.co.normalized();h=1+.26*nz(d,1.3,seed)+.13*nz(d,3.1,seed)+.05*nz(d,7,seed)
        for c,r in C:
            t=d.angle(c)/r
            if t<1.35:h+=(-.17*(1-t*t) if t<1 else 0)*r*2.2+.10*math.exp(-((t-1)/.17)**2)*r*2
        # nariz mais gordo na frente (-Y) e rabo afinando
        v.co=d*h*rad;H0[v.index]=h
    b.verts.ensure_lookup_table()
    vs=[v.co.copy() for v in b.verts];fs=[tuple(v.index for v in f.verts) for f in b.faces];b.free()
    # fenda e brasa ficam no shader Gasoline/Comet; aqui so a casca, com o fundo das crateras mais escuro
    k.add(vs,fs,lambda v,t:mix(H('57484a'),H('b09a8c'),max(0,min(1,(v.length/rad-.72)*1.5+nz(v/rad,3,seed)*.5))),tex=ROCHA);k.done(75)
cometa('Cometa',3.0,4,3,7);cometa('CometaGrande',20,5,11,15)
# lasca em brasa, para espalhar na borda da cratera
k=P('Lasca',.5,tx=ROCHA);k.blob((0,0,.5),(1.2,1,1),lambda v,t:mix(H('c2401a'),H('5d4b48'),max(0,min(1,t*1.6))),2,.35,1.1);k.blob((.1,-.2,.1),(1.05,.9,.45),H('ff7a22'),1,.2,emit=.95,tex=LISO);k.done(20)
# ---------- base ----------
def janela(k,c,r,a):   # escotilha acesa com aro
    M=Matrix.Translation(c)@Matrix.Rotation(a,4,'Z')@Matrix.Rotation(math.pi/2,4,'X')
    k.lathe([(r*1.25,-.1),(r*1.25,.16),(r*.95,.2)],GRD,12,M=M,sway=.6);k.lathe([(r*.98,.12),(0,.14)],AMB,12,M=M,emit=.95)
k=P('Domo',.55)
k.lathe([(13,-3),(13,1.6),(12.4,2.2),(11.4,2.4)],lambda v,t:mix(GRD,GR,t),24,sway=.3)
def casca(v,t):
    a=math.atan2(v.y,v.x);return mul(WH,.94+.06*math.cos(round(a*12/math.pi)*2.1))
prof=[(11.2,2.2)]+[(11.2*math.cos(a),2.2+8.6*math.sin(a)) for a in(.25,.5,.75,1.0,1.2)];k.lathe(prof,casca,24,sway=.35)
for i in range(12):   # nervuras
    a=i*math.pi/6;k.tube([(math.cos(a)*(q[0]+.05),math.sin(a)*(q[0]+.05),q[1]) for q in prof],.2,GR,4,cap=False,sway=.4)
k.lathe([(4.7,9.6),(4.9,10.4),(4.3,11.0),(0,11.6)],GLASS,20,sway=1.4);k.lathe([(4.85,10.2),(5.05,10.35),(4.85,10.5)],CY,20,emit=.95)
for i in range(12):
    a=i*math.pi/6+math.pi/12
    if i in(8,9):continue
    janela(k,(math.cos(a)*11.0,math.sin(a)*11.0,3.9),.75,a+math.pi/2)
k.lathe([(13.1,.7),(13.25,.9),(13.1,1.1)],OR,24,emit=.8)
M=Matrix.Translation((0,-12.2,0));k.rbox((0,0,2.2),(5.6,4.4,5.2),WH,.5,M=M,sway=.3);k.rbox((0,-2.25,2),(3.2,.2,3.8),DK,.1,M=M,sway=.6)
for x in(-1,1):k.rbox((x*2.1,-2.3,2.4),(.3,.16,3.9),AMB,.05,M=M,emit=1);k.rbox((x*.62,-2.38,2),(1.05,.1,3.4),OR,.05,M=M,sway=.4)
k.rbox((0,-4.6,-.2),(4.4,4,.8),GRD,.1,M=M)
k.tube([(3,2,10.8),(3,2,16)],.12,GR,5);k.blob((3,2,16.2),(.5,.5,.5),RED,1,0,emit=1)
k.done()
k=P('Tubo',.5);k.tube([(0,-10,2.2),(0,10,2.2)],2.1,WH,14,sway=.35)   # 20 m de corredor
for i in range(6):y=-9.2+i*3.68;k.tube([(0,y-.25,2.2),(0,y+.25,2.2)],2.35,GR,14,sway=.5)
for i in range(5):
    for s in(-1,1):janela(k,(s*2.05,-7.36+i*3.68,2.7),.55,s*math.pi/2)
for y in(-7.4,0,7.4):k.rbox((0,y,.1),(3.4,.7,1.6),GRD,.1)
k.done()
k=P('Antena',.5);k.lathe([(3.2,-1),(3.2,.6),(2.4,1)],GRD,10);k.lathe([(1.1,1),(.8,8)],WH,10,sway=.3)
D=rot('X',-.95,(0,0,8.6));k.lathe([(0,-.35),(3.4,.35),(6.2,2.0),(7.75,3.75),(7.6,3.7),(6.2,2.3),(3.4,.7),(0,0)],lambda v,t:WH,22,M=D,sway=.35)
k.lathe([(7.6,3.68),(7.85,3.8),(7.6,3.92)],CY,22,M=D,emit=.9)
for i in range(3):a=i*2.094;k.tube([D@Vector((math.cos(a)*5.4,math.sin(a)*5.4,1.7)),D@Vector((0,0,6.2))],.14,GR,5)
k.blob(D@Vector((0,0,6.2)),(.6,.6,.6),RED,2,0,emit=1);k.rbox((0,.4,8.2),(2,1.6,1.8),GRD,.2);k.done()
k=P('Foguete',.5);pr=[(2.6,3),(3.6,4.4),(4.6,8),(4.9,13),(4.6,19),(3.7,24),(2.4,28)]
def faixa(v,t):return RED if 20<v.z<21.6 or v.z<4.4 else WH
zz=[(2.6,3),(3.6,4.4),(3.62,4.41),(4.6,8),(4.9,13),(4.55,19.98),(4.5,20.02),(4.2,21.58),(4.18,21.62),(3.7,24),(2.4,28)];k.lathe(zz,faixa,20,sway=.6);k.lathe([(2.4,28),(1.3,31),(.35,33.4),(0,33.6)],RED,20,sway=.6);k.tube([(0,0,33.4),(0,0,37)],.14,GR,5)
k.lathe([(1.7,3.2),(2.5,1.0),(2.7,.9),(1.9,3)],DK,16,sway=.5);k.lathe([(2.3,1.6),(0,2.4)],OR,14,emit=.9)
for i in range(3):
    M=Matrix.Rotation(i*2.094+.5,4,'Z');k.add([M@Vector(q) for q in((3.8,-.22,11),(3.8,.22,11),(8.4,-.18,2.4),(8.4,.18,2.4),(8.6,-.18,-.4),(8.6,.18,-.4),(7.4,-.18,-.4),(7.4,.18,-.4),(3.2,-.22,4.6),(3.2,.22,4.6))],[(0,2,4,6,8),(9,7,5,3,1),(0,1,3,2),(2,3,5,4),(4,5,7,6),(6,7,9,8)],RED,sway=.5)
    k.lathe([(1,-.6),(1,-.2),(.4,0)],GRD,10,c=M@Vector((8,0,0)))
for z,r in((16.5,1.25),(11.5,.9)):janela(k,(0,-4.75,z),r,0)
k.done()
k=P('Pouso',.5)   # modulo de pouso
k.lathe([(4.2,3.2),(4.7,3.8),(4.7,6.2),(4.2,6.8)],lambda v,t:mix(GOLD,H('8a5a1c'),max(0,nz(v,1.1)+.3)),8,sway=1);k.lathe([(1.2,3.2),(2,1.4),(1.7,1.5),(1,3.1)],DK,12)
k.lathe([(3.4,6.8),(3.7,8),(3.3,10.6),(2,11.8),(0,12)],WH,10,sway=.4);k.rbox((0,-3.45,8.3),(2.2,.5,2.8),GRD,.15);k.rbox((0,-3.74,8.3),(1.7,.1,2.3),OR,.1);janela(k,(3.2,-1.2,9.4),.6,1.2)
for i in range(4):
    a=math.pi/4+i*math.pi/2;c,s=math.cos(a),math.sin(a);k.tube([(c*4.3,s*4.3,5.6),(c*7.6,s*7.6,.3)],.24,GOLD,6);k.tube([(c*4,s*4,3.6),(c*6.6,s*6.6,1.9)],.15,GR,5);k.lathe([(1.2,-.3),(1.2,.1),(.3,.45)],GR,10,c=(c*7.7,s*7.7,0))
k.tube([(1.8,1,11.6),(1.8,1,13.4)],.1,GR,5);k.blob((1.8,1,13.5),(.35,.35,.35),RED,1,0,emit=1);k.lathe([(0,0),(1.2,.4),(1.5,.8)],WH,10,M=rot('X',-.7,(-1.6,.6,12.6)));k.done()
k=P('Poste',.4)   # torre de refletor: tres lampadas viradas para a pista (-Y)
for i in range(3):a=i*2.094+.5;k.tube([(math.cos(a)*1.3,math.sin(a)*1.3,-1),(math.cos(a)*.4,math.sin(a)*.4,12.5)],.17,GR,5,sway=.4)
for z in(2.5,5.5,8.5,11):
    r=1.3-.9*(z+1)/13.5;q=[(math.cos(i*2.094+.5)*r,math.sin(i*2.094+.5)*r,z) for i in range(3)]
    for i in range(3):k.tube([q[i],q[(i+1)%3]],.09,GRD,4)
k.rbox((0,-.2,12.9),(5.4,.5,.4),GRD,.08)
for x in(-1.9,0,1.9):k.rbox((x,-.7,13.3),(1.6,1,1.3),DK,.12,rot=(.5,0,0));k.rbox((x,-1.2,13.02),(1.35,.12,1.05),H('fff3d0'),.05,rot=(.5,0,0),emit=1)
k.done()
k=P('Baliza',.4);k.lathe([(.75,-.6),(.75,.3),(.4,.5)],GRD,8);k.lathe([(.28,.5),(.28,2.2)],WH,8);k.lathe([(.5,2.2),(.6,2.5),(.5,3.3),(0,3.5)],CY,8,emit=1);k.done()
k=P('Painel',.5);k.tube([(0,0,-1),(0,0,4.4)],.35,GR,7,sway=.4);M=rot('X',.62,(0,0,5));k.rbox((0,0,0),(12.4,7.4,.25),WH,.05,M=M,sway=.4)
for i in range(6):
    for j in range(3):k.rbox((-5+i*2,-2.35+j*2.35,.16),(1.86,2.2,.08),lambda v,t,i=i,j=j:mix(H('1c3f96'),H('3f78e0'),((i*7+j*5)%6)/7),.02,M=M,sway=1.6)
k.done()
k=P('Rover',.5)
for x in(-1.7,1.7):
    for y in(-2.4,0,2.4):k.lathe([(.55,-.35),(1.05,-.35),(1.15,-.2),(1.15,.2),(1.05,.35),(.55,.35)],DK,14,M=rot('Y',math.pi/2,(x,y,1)));k.lathe([(.55,-.3),(0,-.36)],GR,10,M=rot('Y',math.pi/2,(x,y,1)));k.lathe([(.55,.3),(0,.36)],GR,10,M=rot('Y',math.pi/2,(x,y,1)))
k.rbox((0,0,1.7),(2.4,6.2,.7),WH,.2,sway=.3);k.rbox((0,.9,2.6),(2.3,3,1.2),GOLD,.2,sway=.8);k.rbox((0,-1.8,2.5),(1.9,1.4,1),OR,.2,sway=.4);k.tube([(0,-2.6,2),(0,-2.9,4.4)],.12,GR,6);k.rbox((0,-3,4.7),(1.1,.6,.6),WH,.12)
k.rbox((.15,-3.32,4.7),(.5,.1,.28),CY,.04,emit=1)
for x in(-.8,.8):k.rbox((x,-3.12,1.8),(.5,.1,.35),H('fff3d0'),.04,emit=1)
k.done()
for n,sd,c0,c1 in(('Cristal_A',4,'2fb8ff','b8f6ff'),('Cristal_B',9,'9a4dff','eac8ff')):
    k=P(n,.3);Q=random.Random(sd)
    for i in range(7):
        a=i*2.4;t=Q.uniform(.1,.6) if i else 0;h=(5.2 if i==0 else Q.uniform(1.8,3.6));r=h*.17;M=Matrix.Translation((math.cos(a)*(.9 if i else 0),math.sin(a)*(.9 if i else 0),-.4))@Matrix.Rotation(a,4,'Z')@Matrix.Rotation(t,4,'Y')
        k.lathe([(r*.75,0),(r,h*.62),(0,h)],lambda v,t:mix(H(c0),H(c1),t),6,M=M,emit=.72)
    k.blob((0,0,-.2),(2.2,2,.7),H('6d7284'),1,.3,tex=ROCHA);k.done(15)
# ---------- vaca astronauta ----------
k=P('Vaca',.5,False);PK=H('f2a3ad')
def pelo(v,t):return INK if nz(v,.42,3)>.16 else WH
escultura(k,[((0,.3,0),(3.0,4.8,2.9)),((0,3.4,.2),(2.8,2.6,2.8)),((0,-3.0,.3),(2.6,2.6,2.6)),((0,-4.8,1.7),(1.6,2.0,1.7),(.6,0,0))]+[((x*1.8,y,-2.7),(.75,.8,2.2),(y*.05,x*.14,0)) for x in(-1,1) for y in(-2.7,3.3)],pelo,1500,.3,sway=.15)
escultura(k,[((0,-6.4,3.0),(1.55,1.75,1.7)),((0,-7.6,2.35),(1.25,1.1,.95))],lambda v,t:PK if v.y<-7.35 else INK if v.x>.5 and v.z>2.9 else WH,700,.2,sway=.15)
for s in(-1,1):
    k.lathe([(.68,-.2),(.86,.25),(.8,.7),(0,.72)],GRD,10,M=rot('X',math.pi,(s*2.1,-2.85,-4.6)));k.lathe([(.68,-.2),(.86,.25),(.8,.7),(0,.72)],GRD,10,M=rot('X',math.pi,(s*2.1,3.45,-4.6)))
    k.blob((s*1.75,-5.9,3.9),(.95,.35,.5),INK if s>0 else WH,2,.05);k.tube([(s*.7,-5.9,4.4),(s*1.1,-5.9,5.1),(s*.95,-6,5.6)],[.26,.2,.06],H('e8d9b0'),6)
    k.blob((s*.72,-7.55,3.65),(.34,.22,.42),WH,2,0);k.blob((s*.72,-7.76,3.65),(.18,.1,.24),INK,1,0);k.blob((s*.42,-8.62,2.55),(.17,.1,.13),H('b8606c'),1,0)
k.blob((0,2.6,-3.0),(1.3,1.4,.8),PK,2,.04);k.tube([(0,6,.8),(0,7.4,1.6),(.6,8.2,.6),(1,8.6,1.6)],[.24,.2,.16,.14],WH,6);k.blob((1.05,8.7,1.8),(.4,.4,.6),INK,1,.1)
k.rbox((0,.9,3.6),(3.4,3.6,2),GR,.35,sway=.4);k.rbox((0,.9,4.7),(2.4,2.4,.4),OR,.15,sway=.4)
for s in(-1,1):k.lathe([(.7,-1.5),(.8,-1.2),(.8,1.2),(.5,1.6),(0,1.7)],WH,10,M=rot('X',-math.pi/2,(s*1.2,1.1,4.9)),sway=.5);k.tube([(s*1.2,-.7,4.6),(s*1.8,-3,4),(s*1.5,-4.7,2.4)],.2,OR,6)
k.lathe([(2.15,-.35),(2.6,-.1),(2.6,.25),(2.15,.4)],GR,18,M=rot('X',.9,(0,-5.2,1.9)),sway=.7);k.lathe([(2.7,.0),(2.8,.1),(2.7,.2)],CY,18,M=rot('X',.9,(0,-5.2,1.9)),emit=1)
k.done()
finish('LU_',OUT,BL,PREV,[['Cometa','CometaGrande','Lasca','Vaca','Rover','Cristal_A','Cristal_B','Baliza'],['Domo','Tubo','Antena','Foguete','Pouso','Poste','Painel']],'Kit da Base na Lua')
