# Kit da Riviera. Uso: blender --background --python riviera.py -- <saida.fbx> <saida.blend> <pasta das previas ou ->
# Casas: frente = -Y, pe no chao, paredes descem 5 m abaixo do pe para assentar na ladeira. uv.x = brilho, uv.y = luz propria.
import sys,os
sys.path.insert(0,os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','Comum'))
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from novolib import *
OUT,BL,PREV=[os.path.abspath(a) if a!='-' else a for a in sys.argv[-3:]]
WHITE,CREAM,TILE,TILED,WOOD,WOODD,GLASS,INK,STONE,STONED,NAVY,RED,YEL,TEAL,CYP,LEAF,STEEL,RUB=map(H,'fbf7ee f2e2c2 cf6a3e a94f2d b98350 7a5236 3d5a70 26252c d8c7a2 b09c76 1f3a5f d9483b ffd23a 2f9c95 2f6b45 6f9a4c b5bac2 2b2830'.split())
mats(TELHA,TILE,TILED);mats(TABUA,WOOD,WOODD);mats(CANTARIA,STONE,STONED);mats(FOLHA,CYP,LEAF,'6fa055','8fb058')
def P(n,ao=.6,g=True,tx=0):
    k=K('RV_'+n,g,ao,tx);k.seg=1;return k
def q4(k,x0,x1,z0,z1,y,col,**kw):k.add([(x0,y,z0),(x1,y,z0),(x1,y,z1),(x0,y,z1)],[(0,1,2,3)],col,**kw)
SIDES=[(0,1),(math.pi/2,0),(math.pi,1),(-math.pi/2,0)]
def each(w,d):
    for a,f in SIDES:yield Matrix.Rotation(a,4,'Z')@Matrix.Translation((0,-(d if f else w)/2,0)),(w if f else d)/2,a
def paredes(k,w,d,zs,f,cols=2,**kw):
    """Caixa sem fundo, dividida em faixas: a luz assada por vertice precisa de pontos longe do chao e do beiral."""
    for a,s in SIDES:
        M=Matrix.Rotation(a,4,'Z')@Matrix.Translation((0,-(d if s else w)/2,0));hw=(w if s else d)/2;us=[-hw]+[-hw+.5+(hw*2-1)*i/cols for i in range(cols+1)]+[hw]
        vs=[(u,0,z) for z in zs for u in us];n=len(us);k.add(vs,[(j*n+i,j*n+i+1,(j+1)*n+i+1,(j+1)*n+i) for j in range(len(zs)-1) for i in range(n-1)],f,M,**kw)
    k.add([(-w/2,-d/2,zs[-1]),(w/2,-d/2,zs[-1]),(w/2,d/2,zs[-1]),(-w/2,d/2,zs[-1])],[(0,1,2,3)],f,**kw)
def arco(k,x,w,h,y,col,M=None,n=7,z0=0,**kw):
    p=[(x-w/2,y,z0),(x+w/2,y,z0)]+[(x+w/2*math.cos(math.pi*i/n),y,z0+h-w/2+w/2*math.sin(math.pi*i/n)) for i in range(n+1)];k.add(p,[tuple(range(len(p)))],col,M,**kw)
def telhado(k,w,d,h,rise,c=TILE):
    """Quatro aguas com beiral e fiadas de telha."""
    a,b=w/2+.7,d/2+.7;r=max(0,a-b)
    k.rbox((0,0,h+.1),(w+1.1,d+1.1,.35),CREAM,0);z=h+.28;N=4
    f=lambda i:(a+(r-a)*i/N,b*(1-i/N),z+rise*i/N)
    for i in range(N):
        A,B,Z=f(i);C,D,Y=f(i+1);Y-=.10;co=lambda v,t:mix(mul(c,.72),mul(c,1.12),t)
        k.add([(-A,-B,Z),(A,-B,Z),(C,-D,Y),(-C,-D,Y)],[(0,1,2,3)],co);k.add([(A,B,Z),(-A,B,Z),(-C,D,Y),(C,D,Y)],[(0,1,2,3)],co);k.add([(A,-B,Z),(A,B,Z),(C,D,Y),(C,-D,Y)],[(0,1,2,3)],co);k.add([(-A,B,Z),(-A,-B,Z),(-C,-D,Y),(-C,D,Y)],[(0,1,2,3)],co)
def casa(n,c,sh,w,d,fl,aw,seed,roof=1):
    simples(n,c,sh,w,d,fl,aw,seed);_casa(n,c,sh,w,d,fl,aw,seed,roof)
def simples(n,c,sh,w,d,fl,aw,seed):
    """A mesma casa para as fileiras de tras: janelas pintadas e telhado liso."""
    k=P(n+'_L',tx=REBOCO);h=4.4+3.5*(fl-1);paredes(k,w,d,[-5,0,h-1,h],lambda v,t:mix(mul(c,.88),mul(c,1.03),t),1)
    for M,hw,a in each(w,d):
        if abs(a)>3:continue
        m=max(1,round(hw*2/3.6));s=hw*2/m
        for i in range(m):
            for j in range(1,fl):x=-hw+s*(i+.5);z=5.3+3.5*(j-1);q4(k,x-1.15,x+1.15,z,z+1.8,-.05,sh,M=M);q4(k,x-.5,x+.5,z,z+1.8,-.09,GLASS,M=M,sway=.6)
    if aw:k.add([(-w*.38,-d/2-.1,3.6),(w*.38,-d/2-.1,3.6),(w*.38,-d/2-2.2,2.7),(-w*.38,-d/2-2.2,2.7)],[(0,1,2,3)],aw)
    a,b,q=w/2+.6,d/2+.6,w/2-d/2;q=max(0,q);R=[(-a,-b,h),(a,-b,h),(a,b,h),(-a,b,h),(-q,0,h+2.8),(q,0,h+2.8)];k.add(R,[(0,1,5,4),(2,3,4,5),(1,2,5),(3,0,4)],lambda v,t:mix(TILED,TILE,t));k.done()
def _casa(n,c,sh,w,d,fl,aw,seed,roof):
    k=P(n,tx=REBOCO);r=random.Random(seed);h=4.4+3.5*(fl-1);paredes(k,w,d,[-5,-.2,.9,h-1,h],lambda v,t:mix(mul(c,.88),mul(c,1.03),t))
    for M,hw,a in each(w,d):
        front=abs(a)<.1;m=max(1,round(hw*2/3.6));s=hw*2/m;k.rbox((0,-.06,.45),(hw*2+.1,.25,.9),mul(STONE,1.02),0,M=M);k.rbox((0,-.08,4.3),(hw*2+.16,.22,.3),CREAM,0,M=M)
        if front:
            for q in(-1,1):[k.rbox((q*(hw-.28),-.06,1.25+i*.95),(.8 if i%2 else .55,.2,.8),mix(STONE,CREAM,.4),0,M=M,tex=CANTARIA) for i in range(int((h-1.2)/.95))]
        for i in range(m):
            x=-hw+s*(i+.5)
            if front and i%2==seed%2:arco(k,x,2.0,3.2,-.08,WOODD if i else sh,M);k.rbox((x,-.12,3.45),(2.6,.24,.25),CREAM,0,M=M)
            elif front:arco(k,x,2.4,3.1,-.08,H('ffdf9a'),M,emit=.45,z0=.5);k.rbox((x,-.2,.95),(2.5,.4,.2),CREAM,0,M=M)
            for j in range(1,fl):
                z=4.4+3.5*(j-1)+.9;q4(k,x-.55,x+.55,z,z+1.75,-.07,GLASS,M=M,sway=.8);k.rbox((x,-.14,z-.12),(1.6,.35,.2),CREAM,0,M=M);front and k.rbox((x,-.1,z+1.86),(1.5,.24,.18),CREAM,0,M=M)
                if abs(a)>3:continue
                for q in(-1,1):k.rbox((x+q*.95,-.1,z+.87),(.68,.14,1.8),sh,0,M=M)
                if front and j==1 and i%2==0:
                    k.rbox((x,-.75,z-.32),(2.7,1.4,.18),CREAM,0,M=M);[k.rbox((x+e*.42,-1.38,z+.15),(.06,.06,.9),INK,0,M=M) for e in range(-3,4)];k.rbox((x,-1.38,z+.62),(2.7,.1,.08),INK,0,M=M)
                    for e in(-1,0,1):k.blob((x+e*.75,-1.3,z+.05),(.42,.34,.34),[H('e8487a'),H('ff7d4d'),H('f7c23c')][(e+seed)%3],1,.1,M=M)
    if aw:
        for i in range(6):
            x=-w*.38+w*.76*(i+.5)/6;k.add([(x-w*.0634,-d/2-.1,3.6),(x+w*.0634,-d/2-.1,3.6),(x+w*.0634,-d/2-2.4,2.75),(x-w*.0634,-d/2-2.4,2.75),(x+w*.0634,-d/2-2.4,2.35),(x-w*.0634,-d/2-2.4,2.35)],[(0,1,2,3),(3,2,4,5)],WHITE if i%2 else aw)
    if roof:telhado(k,w,d,h,2.6 if d<11 else 3.2,TILE if seed%2 else TILED)
    else:
        for M,hw,_ in each(w,d):k.rbox((0,.1,h+.4),(hw*2+.2,.35,.9),mul(c,1.04),0,M=M)
        for i in range(5):k.rbox((-w*.3+i*w*.15,0,h+3),(.18,d*.7,.18),WOOD,0)
        for x in(-1,1):
            for y in(-1,1):k.rbox((x*w*.32,y*d*.32,h+1.5),(.22,.22,3),WOOD,0)
        for i in range(5):k.blob((r.uniform(-w*.3,w*.3),r.uniform(-d*.25,d*.25),h+3.2),(1.3,1.1,.5),H('c83a8a') if i%2 else LEAF,2,.2)
    if seed%3!=0:k.rbox((w*.27,d*.1,h+2.4),(1,1,2.6),mul(c,.95),0);k.rbox((w*.27,d*.1,h+3.8),(1.3,1.3,.25),TILE,0)
    k.done()
G,B,V=H('2f7f62'),H('2c6a86'),H('7a4a2b')
casa('Casa_A',H('f2a65a'),G,11,9,3,RED,1);casa('Casa_B',H('f7d489'),B,13,10,4,None,2);casa('Casa_C',H('e5765a'),G,10,9,3,TEAL,3);casa('Casa_D',H('f8e3c6'),B,14,10,2,H('2f7fc0'),4,0)
casa('Casa_E',H('ee9c90'),V,12,10,4,None,5);casa('Casa_F',H('fbf3e2'),TEAL,12,11,3,YEL,6,0);casa('Casa_G',H('f4bf6c'),V,9,9,4,G,7);casa('Casa_H',H('d8695f'),H('f2e2c2'),12,9,3,None,8)
# ---------- igreja ----------
k=P('Igreja',tx=REBOCO);c=H('f8ead0');k.rbox((0,4,6),(16,26,17),lambda v,t:mix(mul(c,.82),c,t),.2)
for y in(-1,1):k.add([(y*8.7,-9.6,14.2),(y*8.7,17.6,14.2),(0,17.6,19.5),(0,-9.6,19.5)],[(0,1,2,3)],TILE)
k.add([(-8,-9.05,14),(8,-9.05,14),(0,-9.05,19.2)],[(0,1,2)],c);k.add([(-8,17.05,14),(8,17.05,14),(0,17.05,19.2)],[(0,1,2)],c)
arco(k,0,3.6,6,-9.12,WOODD);k.lathe([(0,0),(1.7,0),(1.7,.2),(0,.25)],H('6fb7d9'),16,M=Matrix.Translation((0,-9.0,11.6))@Matrix.Rotation(math.pi/2,4,'X'),sway=.8,emit=.3)
for x in(-1,1):arco(k,x*5,1.6,4.6,-9.12,GLASS,z0=2.4,sway=.8);k.rbox((x*7.6,-9.1,7),(.9,.5,14),CREAM,0)
k.rbox((0,-9.4,.4),(9,2,.8),STONE,0);k.rbox((0,-10.2,.15),(11,3,.4),STONE,0)
k.rbox((11.5,-5,13),(7,7,33),lambda v,t:mix(mul(c,.82),c,t),.2)
for M,hw,_ in each(7,7):
    T=Matrix.Translation((11.5,-5,0))@M;arco(k,0,3,6,-.08,INK,T,z0=22);k.rbox((0,-.2,20.6),(7.6,.5,.6),CREAM,0,M=T);k.rbox((0,-.2,29.6),(7.9,.6,.7),CREAM,0,M=T);k.lathe([(0,0),(1.4,0),(1.4,.15),(0,.2)],WHITE,14,M=T@Matrix.Translation((0,-.02,17))@Matrix.Rotation(math.pi/2,4,'X'));k.rbox((.0,-.26,17.4),(.16,.08,1),INK,0,M=T);k.rbox((.35,-.26,17),(.7,.08,.16),INK,0,M=T)
k.lathe([(3.4,0),(3.3,1.6),(2.4,3.6),(.9,4.8),(.3,5.4),(.12,7.6),(0,7.7)],H('5fa8a0'),14,c=(11.5,-5,30),sway=.3);k.done()
# ---------- plantas ----------
k=P('Cipreste',.5);k.tube([(0,0,-1),(0,0,2)],.3,WOODD,6);k.lathe([(.5,.6),(1.25,2.2),(1.35,4.6),(1.0,7.6),(.5,10),(0,11.6)],lambda v,t:mix(mul(CYP,.62),mul(CYP,1.25),t),9);k.done()
k=P('Pinheiro',.5);k.tube([(0,0,-1),(.4,0,3),(-.1,.2,6.4)],[.5,.38,.3],WOODD,7)
for x,y,z,s in((0,0,8,3.4),(2.4,.8,7.4,2.3),(-2.3,.5,7.6,2.5),(.3,-2.2,7.5,2.2)):k.blob((x,y,z),(s,s,s*.42),lambda v,t:mix(mul(CYP,.7),H('6fa055'),t),2,.14)
k.done()
k=P('Limoeiro',.5);k.tube([(0,0,-.6),(.1,0,2)],[.3,.2],WOODD,6);k.blob((0,0,3.6),(2.1,2.1,1.9),lambda v,t:mix(mul(LEAF,.65),mul(LEAF,1.15),t),2,.16)
for i in range(11):q=i*2.4;z=3+1.6*math.sin(i*1.7)*.6;k.blob((math.cos(q)*1.95,math.sin(q)*1.95,z),(.26,.26,.33),YEL,1,0,sway=.5)
k.done()
k=P('Arbusto',.5);[k.blob((x,y,.6),(s,s,s*.8),lambda v,t,c=c:mix(mul(c,.6),mul(c,1.1),t),1,.15) for x,y,s,c in((0,0,1.2,LEAF),(1.1,.3,.9,H('d84f98')),(-1,.2,.95,H('8fb058')))];k.done()
k=P('Palmeira',.45);k.tube([(0,0,-1),(.3,0,4),(0,0,8.4)],[.5,.36,.3],H('a08a68'),8)
for i in range(9):
    q=i*.698;c,s=math.cos(q),math.sin(q);k.leaf([(0,0,8.4),(c*2,s*2,9.6),(c*4,s*4,9),(c*5.2,s*5.2,7)],[.25,.85,.8,.1],H('4f9147') if i%2 else H('6faa52'),.4)
k.done()
# ---------- orla ----------
def sol(n,c):
    k=P(n,.5);k.tube([(0,0,0),(0,0,3)],.07,WOOD,5)
    for i in range(10):
        a,b=i*.6283,(i+1)*.6283;k.add([(0,0,3.35),(math.cos(a)*2,math.sin(a)*2,2.6),(math.cos(b)*2,math.sin(b)*2,2.6)],[(0,1,2)],c if i%2 else WHITE)
    for s in(-1,1):k.rbox((s*1.2,-.4,.42),(.9,2.2,.16),WHITE,0);k.rbox((s*1.2,.95,.75),(.9,.9,.14),WHITE,0,(.75,0,0));k.rbox((s*1.2,-.3,.53),(.8,1.7,.06),c,0)
    k.done()
sol('GuardaSol_A',RED);sol('GuardaSol_B',H('2f7fc0'));sol('GuardaSol_C',YEL)
k=P('Cafe',.5);k.lathe([(.06,0),(.06,1),(.75,1.02),(.75,1.1),(0,1.1)],WHITE,10);[k.rbox((math.cos(q)*1.15,math.sin(q)*1.15,.5),(.55,.55,.1),RED,0) or k.rbox((math.cos(q)*1.42,math.sin(q)*1.42,.85),(.12,.5,.7),RED,0,(0,0,q)) for q in(.4,2.5,4.6)];k.tube([(0,0,1),(0,0,3)],.05,WOOD,4);k.lathe([(1.7,2.5),(.9,2.95),(0,3.2)],H('2f9c95'),8);k.done()
k=P('Poste',.4);k.lathe([(.35,0),(.3,.5),(.12,.7),(.09,4.4),(.2,4.5)],INK,8);k.blob((0,0,4.95),.42,H('fff2c4'),2,0,emit=.9);k.lathe([(.45,5.2),(.1,5.55),(0,5.6)],INK,8);k.done()
k=P('Vespa',.5);k.seg=2;k.rbox((0,.55,.75),(.6,1.2,.65),TEAL,.25,sway=.7);k.rbox((0,-.6,.85),(.62,.16,1.1),TEAL,.07,(-.25,0,0),sway=.7);k.rbox((0,0,.4),(.5,1,.12),CREAM,.04);k.rbox((0,.5,1.16),(.42,1,.18),WOODD,.08);k.tube([(-.5,-.75,1.5),(.5,-.75,1.5)],.05,INK,5);k.blob((0,-.8,1.3),(.17,.12,.17),WHITE,1,0,emit=.7)
for y in(-.85,.85):k.lathe([(0,.1),(.18,.12),(.36,.08),(.36,-.08),(.18,-.12),(0,-.1)],RUB,10,M=Matrix.Translation((0,y,.36))@Matrix.Rotation(math.pi/2,4,'Y'))
k.done()
def barco(n,c,c2,vela):
    """Casco de verdade: secoes ao longo do comprimento."""
    k=P(n,.5,False);S=[(-5.4,.1,1.7),(-4.4,.85,1.45),(-2.6,1.45,1.25),(0,1.7,1.15),(2.6,1.6,1.15),(4.2,1.35,1.2)];vs=[]
    for y,w,z in S:vs+=[(0,y,-.7),(-w*.7,y,-.35),(-w,y,z),(w,y,z),(w*.7,y,-.35)]
    fs=[(i*5+j,i*5+(j+1)%5,(i+1)*5+(j+1)%5,(i+1)*5+j) for i in range(5) for j in range(5) if j!=2]+[(25,26,27,28,29)]
    k.add(vs,fs,lambda v,t:c2 if v.z<0 else c,sway=.5);k.add([(s*w*.92,y,z-.25) for y,w,z in S for s in(-1,1)],[(i*2,i*2+1,i*2+3,i*2+2) for i in range(5)],WOOD)
    if vela:
        k.tube([(0,-.6,.6),(0,-.6,13)],[.13,.07],STEEL,6);k.tube([(0,-.5,2),(0,4,1.8)],.08,WOOD,5)
        k.leaf([(0,-.45,2.2),(0,-.45,7),(0,-.5,12.6)],[0,0,0],WHITE)
        k.add([(0,-.45,2.2),(.35,1.8,2.2),(0,3.8,2.1),(.3,1.4,6),(0,2.2,6),(0,-.45,12.6),(0,-.45,6.2)],[(0,1,3,6),(1,2,4,3),(6,3,5),(3,4,5)],WHITE);k.add([(0,-.8,11),(0,-4.9,1.9),(.3,-1.8,2)],[(0,1,2)],vela)
    else:
        k.rbox((0,.6,1.75),(1.9,2.6,1.4),WHITE,.12);k.rbox((0,.3,2),(1.96,2.2,.6),GLASS,0,sway=.9);k.rbox((0,.6,2.55),(2.2,3,.16),c2,0)
    k.done()
barco('Barco_A',WHITE,H('2b6cb0'),0);barco('Barco_B',H('e7533f'),WHITE,0);barco('Veleiro_A',WHITE,NAVY,RED);barco('Veleiro_B',H('2f7fa8'),WHITE,YEL)
# ---------- iate gigante: 96 m, proa em -Y, linha d'agua em z=0. O conves reto (z=6) e a rampa do salto ----------
k=P('Iate',.5,False);k.seg=2;S=[(-48,.4,8.4),(-44,3.2,7.6),(-37,6.2,6.8),(-27,8.4,6.2),(-12,9.4,6),(10,9.6,6),(34,9.2,6),(46,8.6,6)];vs=[]
for y,w,z in S:vs+=[(0,y+(3 if y<-40 else 0),-4),(-w*.72,y+1,-2.6),(-w*.96,y,1),(-w,y,z+1.1),(w,y,z+1.1),(w*.96,y,1),(w*.72,y+1,-2.6)]
m=7;vs+=[(-S[-1][1],S[-1][0],S[-1][2]),(S[-1][1],S[-1][0],S[-1][2])];k.add(vs,[(i*m+j,i*m+(j+1)%m,(i+1)*m+(j+1)%m,(i+1)*m+j) for i in range(len(S)-1) for j in range(m) if j!=3]+[tuple([(len(S)-1)*m+j for j in(0,1,2)]+[len(S)*m,len(S)*m+1]+[(len(S)-1)*m+j for j in(5,6)])],lambda v,t:RED if v.z<-.5 else (NAVY if v.z<1.5 else WHITE),sway=.85)
k.add([(s*(w-.15),y,z) for y,w,z in S for s in(-1,1)],[(i*2+2,i*2+3,i*2+1,i*2) for i in range(len(S)-1)],mix(WOOD,CREAM,.3),tex=TABUA)
for i in range(23):k.rbox((0,-40+i*3.8,6.05+max(0,(-27-(-40+i*3.8))*.055)),(11.5 if i>4 else 7,.12,.04),WOODD,0)
for s in(-1,1):
    k.tube([(s*(w+.02),y,z+1.9) for y,w,z in S[1:]],.12,STEEL,5,sway=.9)
    # torres laterais: deixam o meio livre para os carros
    for y0,y1,z,h,x in((-12,42,6,3.2,8.0),(-6,38,9.2,3,7.9),(2,32,12.2,2.8,7.8)):
        L=y1-y0;k.rbox((s*x,(y0+y1)/2,z+h/2),(2.9,L,h),WHITE,.3,sway=.7);k.rbox((s*(x+.06),(y0+y1)/2-.6,z+h*.55),(2.92,L-3,h*.42),GLASS,.1,sway=1)
        for i in range(int(L/5)):k.rbox((s*(x-1.48),y0+3+i*5,z+h*.55),(.1,2,1),H('ffe7b0'),0,emit=.5)
    for i in range(7):k.blob((s*9.35,-8+i*8,3.2),(.25,.7,.7),GLASS,1,0,sway=1)
for y,z in((8,15.2),(24,15.2)):k.rbox((0,y,z+.35),(19,3.4,.7),WHITE,.25,sway=.7)
k.rbox((0,16,16.1),(18.6,20,.6),WHITE,.25,sway=.7);k.tube([(0,20,16),(0,21.5,25)],[.8,.25],WHITE,8);k.blob((2.4,18,18),(1.5,1.5,1.5),WHITE,2,0);k.blob((-2.4,18,18),(1.5,1.5,1.5),WHITE,2,0)
for i in range(3):k.rbox((0,20.4+i*.35,19+i*1.8),(5-i,.3,.25),WHITE,0)
k.done()
# ---------- farol, ponte de pedra, villa ----------
k=P('Farol',.55,tx=REBOCO);k.seg=2;k.lathe([(9,-6),(8.4,1.2),(8.4,1.6),(0,1.6)],STONE,16)
for i in range(6):k.lathe([(4.6-i*.42,1.6+i*4.4),(4.6-(i+1)*.42,6+i*4.4)],WHITE if i%2==0 else RED,18,sway=.3)
k.lathe([(2.1,28),(3.3,28.2),(3.3,28.7),(1.7,28.7)],WHITE,16);k.tube([(3.1*math.cos(i*.3927),3.1*math.sin(i*.3927),29.7) for i in range(17)],.08,INK,4);k.lathe([(1.6,28.7),(1.6,31.6)],H('ffefb0'),12,emit=.8);k.lathe([(2.1,31.6),(1.6,33),(.3,34.2),(0,35.4)],RED,14,sway=.3);k.rbox((8.5,3,3.4),(8,7,4),CREAM,.15)
for y in(-1,1):k.add([(4,3+y*4,5.4),(13,3+y*4,5.4),(13,3,7.6),(4,3,7.6)],[(0,1,2,3)],TILE)
k.done()
k=P('Vila',.6,tx=REBOCO);c=H('fbf3e4');k.rbox((0,0,-1),(22,12,14),lambda v,t:mix(mul(c,.8),c,t),.2);telhado(k,22,12,6,3);k.rbox((0,-9,.5),(26,8,1),STONE,.1);k.rbox((0,-9.6,1.02),(13,4.4,.14),H('49c5e0'),0,sway=.9)
for i in range(6):arco(k,-8.75+i*3.5,2.4,4.2,-6.1,GLASS if i%2 else H('ffe3a0'),sway=.7,emit=0 if i%2 else .4,z0=1)
for x in(-1,1):k.rbox((x*12.6,-12.7,1.8),(.4,.4,1.6),CREAM,0)
k.done()
k=P('Limao',.35,False);fino(1);k.lathe([(0,-2.35),(.34,-2.2),(.5,-1.85),(1.2,-1.35),(1.72,-.5),(1.75,.4),(1.35,1.25),(.6,1.8),(.42,2.1),(0,2.3)],lambda v,t:mix(H('f2b91f'),H('ffe24a'),t),14,sway=.45);k.leaf([(0,0,2.2),(.6,0,2.7),(1.5,0,2.5)],[.1,.42,.05],LEAF);k.done();fino(0)
k=P('Carroca',.5);k.rbox((0,0,1.4),(3.4,5.4,.3),WOOD,.05);[k.rbox((s*1.7,0,2),(.2,5.4,1.1),WOODD,.05) for s in(-1,1)]
for s in(-1,1):
    k.lathe([(1.0,-.12),(1.25,-.12),(1.25,.12),(1.0,.12)],WOODD,14,M=Matrix.Translation((s*2,.6,1.2))@Matrix.Rotation(math.pi/2,4,'Y'));[k.rbox((s*2,.6,1.2),(.1,.14,2.1),WOOD,0,(i*.785,0,0)) for i in range(4)]
R=random.Random(4)
for i in range(22):k.blob((R.uniform(-1.3,1.3),R.uniform(-2.3,2.3),1.9+R.random()*.9),(.42,.42,.55),YEL,1,0,sway=.4)
k.done()
finish('RV_',OUT,BL,PREV,[['Casa_A','Casa_B','Casa_C','Casa_D','Casa_E','Casa_F','Casa_G','Casa_H','Igreja','Vila','Farol','Cipreste'],['Iate','Veleiro_A','Barco_B','GuardaSol_A','Cafe','Vespa','Limoeiro','Pinheiro','Palmeira','Limao','Carroca','Poste']],'Kit da Riviera: ArtSource/NovosMapas/riviera.py')
