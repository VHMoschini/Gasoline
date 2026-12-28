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
# pinheiro de olho arregalado, espiando a pista
k=P('PineScared',.5);k.esub=1;k.tube([(0,0,-1),(0,0,3)],[.7,.5],TRUNK,7)
for i in range(3):
    z=2.2+i*2.6;r=3.9-i*1.05;k.lathe([(r*.4,z-.1),(r,z-.5),(r*.62,z+1.3),(.25,z+3.2)],lambda v,t:mix(PINE,PINEL,t),10,sway=.3);k.lathe([(r*.66,z+1.25),(r*.4,z+2.3),(.05,z+3.5)],lambda v,t:mix(SNOWB,SNOW,.5+t),10,sway=.3)
k.eyes((0,-2.75,5.6),1.15,.95,(.2,.2),brow=(WOODD,-.35));k.blob((0,-3.2,3.1),(.7,.35,.95),INK,2,0)
for s in(-1,1):k.tube([(s*2.6,-1,3.6),(s*4.2,-1.6,5.4),(s*3.4,-2.4,6.6)],[.3,.24,.2],TRUNK,6)
k.done()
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
# iglu com placa de vende-se
k=P('Igloo',.55)
for i in range(6):
    a0=i*math.pi/12;a1=(i+1)*math.pi/12-.03;k.lathe([(4.6*math.cos(a0),4.6*math.sin(a0)),(4.72*math.cos((a0+a1)/2),4.72*math.sin((a0+a1)/2)),(4.6*math.cos(a1),4.6*math.sin(a1)),(4.35*math.cos(a1+.02),4.35*math.sin(a1+.02))],SNOW if i%2 else SNOWB,18)
k.tube([(0,-3.6,1),(0,-6.4,1)],2.1,SNOWB,14);k.blob((0,-6.35,1),(1.6,.3,1.6),INK,2,0);k.eyes((0,-6.6,1.3),.62,.36,(0,0))
k.tube([(4.8,-4.6,-.4),(4.8,-4.6,3)],.16,WOODD,6);k.rbox((4.8,-4.75,3.4),(4.4,.3,2.2),WOODL,.12,(0,.08,0));text(k,'VENDO',1.4,(4.8,-4.95,3.8),REDD,.15,width=3.6);text(k,'URGENTE',.8,(4.8,-4.95,2.8),INK,.15,width=3.2);k.done()
# ---------- personagens ----------
def snowman(n,scared):
    k=P(n,.45);k.esub=1;k.blob((0,0,1.5),(2,1.9,1.7),SNOW,2,.05);k.blob((0,0,3.9),(1.45,1.4,1.3),SNOW,2,.04);k.blob((0,0,5.8),(1.15,1.1,1.05),SNOW,2,.03)
    k.eyes((0,-.95,6.05),.42,.36 if not scared else .5,(0,0) if not scared else (.4,.1),brow=(INK,-.4) if scared else None);k.lathe([(.26,0),(.02,1.7)],ORANGE,8,M=Matrix.Translation((0,-1,5.6))@Matrix.Rotation(math.pi/2,4,'X'))
    if scared:k.blob((0,-1.12,5.05),(.34,.2,.42),INK,2,0)
    else:smile(k,(0,-1.1,5.25),.6,.5,.09,INK)
    for z in(3.5,4.1):k.blob((0,-1.42,z),.17,INK,1,0)
    k.lathe([(1.02,4.75),(1.25,5.0),(1.0,5.2)],RED,14);k.rbox((.7,-1.25,4.2),(.6,.25,1.5),RED,.1,(0,.15,0))
    if scared:   # chapeu voando e bracos para cima
        k.lathe([(0,8.0),(1.4,8.0),(1.4,8.2),(.9,8.25),(.85,9.7),(0,9.75)],INK,10);k.lathe([(.93,8.3),(.92,8.7)],YEL,14)
        for s in(-1,1):k.tube([(s*1.2,0,4.3),(s*2.6,-.2,5.8),(s*2.4,-.2,7.4)],.14,TRUNK,5);k.tube([(s*2.45,-.2,6.9),(s*3.1,-.2,7.6)],.1,TRUNK,4);k.tube([(s*2.45,-.2,6.9),(s*1.8,-.2,7.7)],.1,TRUNK,4)
    else:
        k.lathe([(0,6.6),(1.4,6.6),(1.4,6.8),(.9,6.85),(.85,8.3),(0,8.35)],INK,10);k.lathe([(.93,6.9),(.92,7.3)],RED,14)
        for s in(-1,1):k.tube([(s*1.2,0,4.2),(s*2.8,-.4,4.6+s*.8)],.14,TRUNK,5)
    k.done()
snowman('Snowman',0);snowman('SnowmanScared',1)
def penguin(n,kind):
    k=P(n,.42);k.esub=1;k.lathe([(0,.15),(1.15,.2),(1.5,1.1),(1.42,2.2),(1.0,3.2),(.9,3.8),(.62,4.4),(0,4.65)],H('2c3350'),10);k.blob((0,-.74,1.7),(1.08,1.0,1.4),CREAM,2,0);k.blob((0,-.42,3.6),(.72,.62,.6),CREAM,2,0)
    k.eyes((0,-.92,3.8),.34,.3,((-.3,.1),(.4,0),(0,.3))[kind]);k.lathe([(.27,0),(.02,.75)],ORANGE,8,M=Matrix.Translation((0,-.9,3.35))@Matrix.Rotation(math.pi/2,4,'X'))
    for s in(-1,1):
        k.blob((s*.6,-.45,.15),(.55,.85,.2),ORANGE,1,0)
        up=kind!=1 or s>0;k.blob((s*(1.75 if up else 1.5),-.1,2.9 if up else 1.9),(.24,.5,1.05),H('2c3350'),2,0) if not up else k.tube([(s*1.2,-.1,2.5),(s*2.2,-.2,3.4),(s*2.5,-.3,4.2)],[.36,.34,.16],H('2c3350'),7)
    if kind==0:k.lathe([(.98,2.95),(1.12,3.12),(.95,3.3)],RED,9);k.rbox((.6,-1,2.5),(.5,.22,1.1),RED,.08)
    elif kind==1:k.lathe([(.8,4.1),(.78,4.5),(.3,5.2),(0,5.3)],YEL,9);k.blob((0,0,5.4),.3,CREAM,1,.1)
    else:k.tube([(2.5,-.3,3.6),(2.5,-.3,7.2)],.09,WOODD,5);k.add([(2.5,-.3,7.2),(2.5,-.3,5.6),(4.6,-.5,5.6),(4.6,-.5,7.2)],[(0,1,2,3)],BLUE,sway=.2)
    k.done()
penguin('Penguin_A',0);penguin('Penguin_B',1);penguin('Penguin_C',2)
# esquiador em panico: corpo inclinado para a frente (-Y), bracos para cima, uma bota sem esqui
k=P('Skier',.4);J=H('ff5fa0');T=Matrix.Rotation(.28,4,'X')
for s in(-1,1):
    k.rbox((s*.75,-.3,.12),(.42,5.6,.14),YEL,.05);k.rbox((s*.75,-3.1,.35),(.42,.7,.12),YEL,.05,(-.7,0,0))
    k.rbox((s*.75,.1,.6),(.6,1.1,.8),INK,.18);k.tube([(s*.75,.1,.8),(s*.7,-.6,1.8),(s*.45,.1,2.7)],[.36,.42,.45],H('3a4a8c'),8)
k.blob((0,0,3.7),(1.05,.85,1.35),J,2,0,M=T);k.rbox((0,-.05,3.5),(2.16,1.75,.4),CREAM,.15,M=T)
k.blob((0,-.1,5.55),(.85,.82,.88),H('ffcfa3'),2,0,M=T);k.lathe([(.9,5.75),(.8,6.4),(.35,6.95),(0,7.05)],BLUE,14,M=T);k.blob((0,0,7.15),.32,CREAM,1,.1,M=T)
nn=len(k.v);k.eyes((0,-.78,5.65),.36,.34,(0,.1));k.v[nn:]=[T@v for v in k.v[nn:]];k.blob((0,-.85,5.05),(.26,.15,.34),H('7a2018'),2,0,M=T)
for s in(-1,1):k.tube([(s*.9,0,4.3),(s*1.9,-.1,5.3),(s*1.7,-.2,6.7)],[.34,.3,.26],J,7,M=T);k.blob((s*1.7,-.2,6.95),.34,INK,1,0,M=T);k.tube([(s*1.7,.6,7.6),(s*2.2,-1.9,5.6)],.07,ROCKD,5,M=T)
k.done()
# yeti com placa
k=P('Yeti',.45);F=H('e6f1ff');FD=H('9fc0e8')
k.blob((0,0,4.2),(3.2,2.6,3.9),lambda v,t:mix(FD,F,.25+t),3,.10,1.2);k.blob((0,-2.0,3.7),(2.0,1.0,2.5),SNOW,2,.05);k.blob((0,-.2,8.6),(2.2,1.95,2.0),lambda v,t:mix(FD,F,.4+t),3,.09,1.5)
k.blob((0,-1.55,8.3),(1.55,.75,1.25),H('8db4e2'),2,0);k.eyes((0,-2.2,8.8),.62,.55,(.3,.2),brow=(H('6f97c8'),-.2));smile(k,(0,-2.25,7.85),.95,.7,.11,INK,open_=H('7a2018'))
for s in(-1,1):k.rbox((s*.45,-2.35,7.95),(.26,.16,.34),CREAM,.05);k.lathe([(.42,0),(.3,.8),(.05,1.5)],H('c9a77a'),8,M=Matrix.Translation((s*1.55,0,10))@Matrix.Rotation(s*.5,4,'Y'));k.blob((s*1.5,-.6,.5),(1.2,1.7,.8),FD,2,.08)
k.tube([(-2.6,0,6.2),(-4.6,-.6,7.4),(-5,-.9,9.8)],[1.1,1,.85],F,9);k.blob((-5,-.9,10.5),(1,.9,1),F,2,.1)
k.tube([(2.6,0,6.2),(4.4,-1.2,5.6),(4.9,-2.2,6.4)],[1.1,1,.85],F,9);k.blob((4.9,-2.3,6.8),(.9,.9,.9),F,2,.1)
k.tube([(4.9,-2.6,2.5),(4.9,-2.6,12)],.2,WOODD,6);k.rbox((4.9,-2.8,11.6),(7,.4,3.4),WOODL,.2,(0,-.06,0));text(k,'CORRE!',2.4,(4.9,-3.1,11.6),REDD,.25,width=6);k.done()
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
# ---------- a bola: raio 5, com cara de brava e o que ja engoliu ----------
k=P('Ball',.35,False)
def lump(v):
    d=1+noise.noise(v*1.7)*.09+noise.noise(v*4.1+Vector((3,1,2)))*.045;return d
b=bmesh.new();bmesh.ops.create_icosphere(b,subdivisions=4,radius=5)
for v in b.verts:v.co*=lump(v.co/5)
k.bm(b,lambda v,t:mix(H('a9cdf2'),SNOW,.55+noise.noise(v*.55)*1.3))
def at(d,out=0):d=Vector(d).normalized();return Matrix.Translation(d*(5+out))@d.to_track_quat('Z','Y').to_matrix().to_4x4()
for s in(-1,1):
    k.blob((s*1.75,-4.6,1.3),(1.15,.7,1.25),(1,1,.97),2,0);k.blob((s*1.55,-5.2,1.15),(.5,.28,.58),INK,2,0);k.rbox((s*1.8,-5.1,2.75),(2.9,.8,.75),H('5f83b8'),.25,(0,-s*.42,0))
M0=Matrix.Translation((0,-4.75,-1.5));k.blob((0,0,0),(2.2,.55,1.15),H('5a1626'),2,0,M=M0)
for i in range(5):x=-1.5+i*.75;k.add([(x-.36,-.45,.95-.12*abs(i-2)),(x+.36,-.45,.95-.12*abs(i-2)),(x,-.75,.15)],[(0,1,2)],SNOW,M=M0)
for i in range(4):x=-1.1+i*.75;k.add([(x-.34,-.45,-.95),(x+.34,-.45,-.95),(x,-.75,-.25)],[(0,1,2)],SNOW,M=M0)
def tree(d):
    M=at(d,-.5);k.tube([(0,0,0),(0,0,1.2)],.2,TRUNK,5,M=M)
    for i in range(2):k.lathe([(1.15-i*.3,.7+i*1.0),(.05,2.4+i*.9)],lambda v,t:mix(PINE,PINEL,t),7,M=M)
for d in((1,.4,.9),(-1,.6,.2),(.2,1,-.6),(-.5,.2,1),(.9,-.1,-.9),(-.8,-.1,-1)):tree(d)
M=at((.4,1,.5),-.4)         # pernas do esquiador
for s in(-1,1):k.tube([(s*.45,0,0),(s*.6,.2,1.5)],.28,H('3a4a8c'),7,M=M);k.rbox((s*.6,.3,1.8),(.4,.9,.5),INK,.12,M=M);k.rbox((s*.62,.3,2.12),(.36,4,.12),YEL,.04,(0,.12*s,.2*s),M=M)
M=at((-.6,1,-.2),-.3);k.rbox((0,0,1.2),(3.4,.25,1.6),ORANGE,.1,M=M);k.tube([(0,.2,-.4),(0,.2,1)],.14,WOODD,5,M=M);text(k,'PARE',1.1,(0,-.2,1.2),INK,.15,M=M,width=2.8)
M=at((1,.9,-.2),-.2);k.blob((0,0,.6),1.0,SNOW,2,0,M=M);k.lathe([(.25,0),(.02,1.3)],ORANGE,7,M=M@Matrix.Translation((0,-.8,.7))@Matrix.Rotation(math.pi/2,4,'X'));k.blob((-.35,-.85,.95),.16,INK,1,0,M=M);k.blob((.35,-.85,.95),.16,INK,1,0,M=M)
M=at((-.1,-.5,1.0),-.2);k.rbox((0,0,.7),(1.1,3.2,.3),RED,.1,(.5,0,.4),M=M)      # treno
k.done(40)
finish('AV_',OUT,BL,PREV if PREV!='-' else '',[['Pine_A','Pine_B','Pine_C','Pine_S','PineScared','Rock_A','Rock_B','Rock_C','Snowman','SnowmanScared','Penguin_A','Penguin_B','Penguin_C','Skier','Yeti','Goat','Igloo','Ball'],['Chalet_A','Chalet_B','Chalet_C','StartArch','FinishArch','Arrow','Sign_Bola','Sign_Silencio','Sign_Dias','Sign_Multa','Pylon','Chair','Gate_R','Gate_B','Fence','Banners']],'Kit da Avalanche na Serra (Gasoline), gerado por ArtSource/Avalanche/kit.py')
