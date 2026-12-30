# Kit da Avalanche na Serra. Uso: blender --background --python kit.py -- <saida.fbx> <saida.blend> <pasta das previas ou ->
# Nas arvores e bandeiras uv.x e o balanco do vento; no resto tambem (o material nao usa brilho).
import sys,os
sys.path.insert(0,os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','Comum'))
from kitlib import *
OUT,BL,PREV=[os.path.abspath(a) if a!='-' else a for a in sys.argv[-3:]]
SNOW,SNOWB,PINE,PINEL,TRUNK,WOOD,WOODD,WOODL,ROCK,ROCKD,INK,RED,REDD,ORANGE,YEL,BLUE,GLOW,CREAM,PINK,GREEN,PURP=map(H,'fbfdff c4dcf6 1f5a52 34806c 5a3a2c a8693c 62391f d99b5c 7b86a0 4d5670 231d2c e8432f 9c2219 ff8a26 ffc62e 3f8fe0 ffd37a fff2da ff86a4 5cb85a 7a58c8'.split())
R=random.Random(5)
def P(n,ao=.5,ground=True):
    k=K('AV_'+n,ground,ao);_e=k.eyes=lambda *a,**q:eyes0(k,*a,**q);return k
def eyes0(k,c,gap,r,look=(0,0),brow=None,lid=None):
    n=len(k.u);eyes(k,c,gap,r,look,brow=brow,lid=lid)
    k.u[n:]=[(0,u[1]) for u in k.u[n:]]      # olho nao balanca com o vento
# ---------- pinheiros carregados de neve ----------
def pine(n,h,r,tiers,seg,lean,face=False):
    k=P(n,.55);k.tube([(0,0,-1),(lean*.2,0,h*.25)],[r*.16,r*.12],TRUNK,6)
    for i in range(tiers):
        t=i/tiers;z=h*(.14+.80*t);rr=r*(1-t*.80);hh=h*(1.45/tiers)*(1-t*.25);cx=lean*(t+.1)
        vs=[];m=seg*2
        for j in range(m):
            q=math.pi*2*j/m+i*.7;o=rr*(1.0 if j%2==0 else .74);vs.append((cx+math.cos(q)*o,math.sin(q)*o,z-(.10*h/tiers if j%2==0 else -.05*h/tiers)))
        a=len(vs);vs.append((cx,0,z+hh*.10));k.add(vs,[(j,(j+1)%m,a) for j in range(m)],mul(PINE,.6),sway=.25+.6*t)
        mid=[]
        for j in range(m):
            q=math.pi*2*j/m+i*.7;o=rr*(.74 if j%2==0 else .52);mid.append((cx+math.cos(q)*o,math.sin(q)*o,z+hh*(.20 if j%2==0 else .30)))
        k.add(vs[:m]+mid,[(j,(j+1)%m,m+(j+1)%m,m+j) for j in range(m)],lambda v,t2:mix(PINE,PINEL,t2),sway=.25+.6*t)
        cap=[(x+(x-cx)*.06,y*1.06,zz+.06*hh) for x,y,zz in mid]+[(cx+lean*.1,0,z+hh)]
        k.add(cap,[(j,(j+1)%m,m) for j in range(m)],lambda v,t2:mix(SNOWB,SNOW,.4+t2),sway=.25+.6*t)
    k.done(30)
pine('Pine_A',13,4.0,4,6,.3);pine('Pine_B',9.5,3.5,3,6,-.4);pine('Pine_C',17,4.6,5,6,.7);pine('Pine_S',5,2.1,2,5,.1)
# de longe: 3 andares, 54 triangulos
k=P('Pine_Far',.4)
for i in range(3):
    z=1.2+i*3.6;r=3.9-i*1.05;k.lathe([(r,z),(r*.55,z+1.9)],lambda v,t:mix(mul(PINE,.8),PINEL,t),6,a0=i*.5,a1=i*.5+2*math.pi,sway=.2+.2*i);k.lathe([(r*.62,z+1.75),(.02,z+4.4)],lambda v,t:mix(SNOWB,SNOW,.4+t),6,a0=i*.5,a1=i*.5+2*math.pi,sway=.2+.2*i)
k.done(30)
# ---------- pedras ----------
for n,s,c in(('Rock_A',(3.4,2.6,2.9),1),('Rock_B',(5.4,3.6,2.4),2),('Rock_C',(2,1.8,1.5),3)):
    k=P(n,.55);k.blob((c*3,0,s[2]*.35),s,lambda v,t:mix(ROCKD,ROCK,t),2,.34,.7);k.blob((c*3,0,s[2]*.35+s[2]*.13),tuple(x*.985 for x in s),SNOW,2,.34,.7)
    k.v=[Vector(((v.x-c*3)*(1.25-.42*max(0,min(1,v.z/s[2]))),v.y*(1.25-.42*max(0,min(1,v.z/s[2]))),v.z)) for v in k.v]
    k.done(35)
k=P('Mound',.3);k.blob((0,0,-.6),(3.2,3.0,2.6),lambda v,t:mix(SNOWB,SNOW,t*1.4),2,.05,flat=-.9);k.done()
# ---------- chales ----------
def chalet(n,w,d,h,c,shut,sign=None):
    k=P(n,.5);k.seg=1;k.rbox((0,0,.6),(w+.6,d+.6,2.6),lambda v,t:mix(ROCKD,ROCK,t),.3)
    k.rbox((0,0,1.6+h/2),(w,d,h),lambda v,t:mix(mul(c,.72),c,t),.15)
    for i in range(int(h/1.1)):k.rbox((0,-d/2-.05,2.2+i*1.1),(w+.1,.12,.12),mul(c,.6),0)
    e=1.6+h;rise=w*.40
    for y in(-d/2,d/2):k.add([(-w/2,y,e),(w/2,y,e),(0,y,e+rise)],[(0,1,2)],mul(c,.92))
    a=math.atan2(rise,w/2);L=math.hypot(rise,w/2)+2.0
    for s in(-1,1):
        x=s*(w/4+.62);z=e+rise/2-.45;k.rbox((x,0,z+.2),(L,d+3.2,.35),WOODD,.08,(0,s*a,0));k.rbox((x+s*.05,-.1,z+.85),(L+.3,d+3.5,1.1),lambda v,t:mix(SNOWB,SNOW,.4+t),.45,(0,s*a,0))
    k.blob((0,-.1,e+rise+.55),(1.0,d/2+1.7,.75),SNOW,2,.05)
    k.rbox((w*.28,d*.2,e+rise*.75+1),(1.5,1.5,3.4),lambda v,t:mix(REDD,H('b5684c'),t),.12);k.blob((w*.28,d*.2,e+rise*.75+2.9),(1.1,1.1,.5),SNOW,1,0)
    # porta e janelas acesas
    k.rbox((0,-d/2-.1,3),(2,.3,3.2),WOODD,.12);k.blob((.6,-d/2-.35,3),.16,YEL,1,0)
    for s in(-1,1):
        x=s*w*.31;k.rbox((x,-d/2-.12,3.5),(2.0,.25,1.9),CREAM,.08);k.rbox((x,-d/2-.27,3.5),(1.6,.1,1.5),GLOW,0,emit=1);k.rbox((x,-d/2-.34,3.5),(.14,.06,1.5),CREAM,0);k.rbox((x,-d/2-.34,3.5),(1.6,.06,.14),CREAM,0)
        for q in(-1,1):k.rbox((x+q*1.45,-d/2-.18,3.5),(.8,.16,1.9),shut,.06)
        k.rbox((x,-d/2-.4,2.35),(2.4,.7,.5),WOODD,.1);k.blob((x,-d/2-.4,2.72),(1.2,.4,.25),SNOW,1,.1)
    if h>4.6:
        k.rbox((0,-d/2-.9,5.25),(w+.4,1.9,.25),WOODD,.06);k.rbox((0,-d/2-1.8,6.5),(w+.4,.16,.2),WOODD,0)
        for i in range(9):k.rbox((-w/2+(w)*i/8,-d/2-1.8,5.9),(.18,.12,1.2),WOODL,0)
        k.rbox((0,-d/2-.14,7),(2.4,.2,2),GLOW,0,emit=1);k.rbox((0,-d/2-.2,7),(.16,.2,2),CREAM,0)
    if sign:k.rbox((0,-d/2-1.95,e+.2),(w*.8,.3,1.9),RED,.12);text(k,sign,1.3,(0,-d/2-2.15,e+.2),CREAM,.2,width=w*.72)
    k.done(40)
chalet('Chalet_A',11,9,6.4,H('b8743f'),RED);chalet('Chalet_B',9,8,4.2,H('d9a066'),BLUE);chalet('Chalet_C',12,8,4.4,H('a95f3a'),GREEN,'CHOCOLATE QUENTE')
# cabra que nao liga
k=P('Goat',.45);k.blob((0,0,2.5),(1.0,1.9,1.05),CREAM,2,.05);k.blob((0,-2.1,3.8),(.62,.85,.68),CREAM,2,0);k.eyes((0,-2.55,4.0),.4,.26,(0,0),lid=CREAM);k.blob((0,-2.95,3.55),(.3,.12,.16),PINK,1,0);k.tube([(0,-2.5,3.2),(0,-2.7,2.5)],[.22,.03],SNOW,6)
for s in(-1,1):
    k.tube([(s*.3,-1.9,4.3),(s*.6,-1.3,5.3),(s*.7,-.5,5.2)],[.2,.15,.03],WOODD,6);k.blob((s*.85,-1.95,3.95),(.5,.16,.2),CREAM,1,0)
    for y in(-1.2,1.2):k.tube([(s*.55,y,2),(s*.55,y,0)],[.26,.2],WOODD if 0 else CREAM,6);k.blob((s*.55,y,.12),(.26,.3,.2),INK,1,0)
k.done()
# ---------- teleferico ----------
k=P('Pylon',.45);k.tube([(0,0,-3),(0,0,17)],[.75,.45],ROCKD,8);k.rbox((0,0,17),(9,.7,.7),RED,.12);k.rbox((0,0,17.6),(8.6,.6,.4),SNOW,.18)
for s in(-1,1):k.rbox((s*4,0,16.4),(.4,2.6,.5),INK,.1)
for z in range(1,15,2):k.rbox((0,.7,z),(.9,.1,.12),YEL,0)
k.done()
k=P('Chair',.4,False);k.tube([(0,0,0),(0,.5,-1),(0,.5,-4.2)],.12,ROCKD,6);k.rbox((0,0,-4.6),(4.4,1.4,.25),RED,.08);k.rbox((0,.7,-3.7),(4.4,.22,1.7),RED,.08);k.done()
# ---------- placas e porticos ----------
def arch(n,t,c,cd):
    k=P(n,.4)
    for s in(-1,1):
        k.tube([(s*15,0,-1),(s*15,0,12.5)],[1.0,.85],lambda v,t2:mix(WOODD,WOOD,t2),10);k.blob((s*15,0,.2),(2.6,2.2,1.2),SNOW,2,.1);k.blob((s*15,0,12.8),(1.3,1.3,.8),SNOW,2,.05)
        k.tube([(s*15,0,8),(s*11.6,0,11.2)],.45,WOODD,7)
    k.rbox((0,0,11.2),(32,1.3,4.2),lambda v,t2:mix(cd,c,t2),.4);k.rbox((0,-.75,11.2),(30.4,.2,3.3),mix(c,cd,.35),.15);text(k,t,3.6,(0,-1.1,11.2),CREAM,.35,width=26);text(k,t,3.6,(0,-1.1,11.2),CREAM,.35,M=Matrix.Rotation(math.pi,4,'Z'),width=26)
    vs=[];m=24
    for i in range(m+1):x=-16.3+32.6*i/m;q=.5+.35*math.sin(i*1.9)+.2*math.sin(i*3.1);vs+=[(x,-.95,13.0),(x,-1.0,13.2-q*1.1-.2),(x,0,13.9+q*.3),(x,.95,13.0)]
    fs=[]
    for i in range(m):a=i*4;fs+=[(a+1,a+5,a+4,a),(a,a+4,a+6,a+2),(a+2,a+6,a+7,a+3)]
    k.add(vs,fs,SNOW);
    for i in range(14):
        x=-15+i*2.3;k.lathe([(.16,0),(.02,-.9-.7*((i*7)%5)/5)],H('bfe4ff'),5,c=(x,-.6,9.2))
    k.done()
arch('StartArch','LARGADA',RED,REDD);arch('FinishArch','CHEGADA',ORANGE,H('c4501a'))
k=P('Arrow',.4)
for s in(-1,1):k.tube([(s*1.9,0,-1),(s*1.9,0,3)],.2,WOODD,6)
k.rbox((0,0,3.1),(6.4,.4,3),ORANGE,.18)
for q in(-1.5,1.1):k.add([(q+1.1,-.26,4.2),(q+.1,-.26,4.2),(q-1,-.26,3.1),(q+.1,-.26,2),(q+1.1,-.26,2),(q,-.26,3.1)],[(0,1,2,5),(5,2,3,4)],INK)
k.blob((0,0,4.65),(3.3,.55,.4),SNOW,2,.08);k.done()
def sign(n,l1,l2,c):
    k=P(n,.4)
    for s in(-1,1):k.tube([(s*3,.3,-1),(s*3,.3,5)],.26,WOODD,6)
    k.rbox((0,0,5.2),(9.6,.5,5),WOODL,.25);k.rbox((0,-.28,5.2),(8.8,.15,4.2),c,.1);text(k,l1,1.7,(0,-.45,6.1),CREAM,.2,width=8);text(k,l2,1.5,(0,-.45,4.2),YEL,.2,width=8);k.blob((0,0,7.8),(5,.8,.6),SNOW,2,.08);k.done()
sign('Sign_Bola','CUIDADO','BOLA NA PISTA',REDD);sign('Sign_Silencio','SILENCIO','NEVE DORMINDO',H('27527f'));sign('Sign_Dias','DIAS SEM AVALANCHE','0',H('2f6b46'));sign('Sign_Multa','PROIBIDO','ROLAR',PURP)
k=P('Gate_R',.3);[k.tube([(s*1.6,0,-.6),(s*1.6,0,4.4)],.12,RED,5,sway=.2) for s in(-1,1)];k.add([(-1.6,0,4.2),(1.6,0,4.2),(1.6,0,2.4),(-1.6,0,2.4)],[(0,1,2,3)],RED,sway=.5);k.done()
k=P('Gate_B',.3);[k.tube([(s*1.6,0,-.6),(s*1.6,0,4.4)],.12,BLUE,5,sway=.2) for s in(-1,1)];k.add([(-1.6,0,4.2),(1.6,0,4.2),(1.6,0,2.4),(-1.6,0,2.4)],[(0,1,2,3)],BLUE,sway=.5);k.done()
k=P('Fence',.35)
for i in range(4):k.tube([(-4.5+i*3,0,-1),(-4.5+i*3,0,2.4)],.2,WOODD,5);k.blob((-4.5+i*3,0,2.5),(.34,.34,.24),SNOW,1,0)
for z in(1,1.9):k.rbox((0,-.2,z),(11,.18,.32),WOOD,.05)
k.done()
k=P('Banners',.3,False)
for i in range(12):x=-15+i*2.7;k.add([(x,0,0-.6*math.sin(i/11*math.pi)),(x+2.1,0,0-.6*math.sin((i+.8)/11*math.pi)),(x+1.05,0,-1.9)],[(0,1,2)],[RED,YEL,BLUE,GREEN][i%4],sway=.6)
k.done()
finish('AV_',OUT,BL,PREV if PREV!='-' else '',[['Pine_A','Pine_B','Pine_C','Pine_S','Rock_A','Rock_B','Rock_C','Goat'],['Chalet_A','Chalet_B','Chalet_C','StartArch','FinishArch','Arrow','Sign_Bola','Sign_Silencio','Sign_Dias','Sign_Multa','Pylon','Chair','Gate_R','Gate_B','Fence','Banners']],'Kit da Avalanche na Serra (Gasoline), gerado por ArtSource/Avalanche/kit.py')
