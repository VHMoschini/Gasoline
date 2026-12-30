# Kit da Cozinha Gigante. Uso: blender --background --python kit.py -- <saida.fbx> <saida.blend> <pasta das previas ou vazio>
import sys,os
sys.path.insert(0,os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','Comum'))
from kitlib import *
from kitlib import _soft as _s
OUT,BL,PREV=[os.path.abspath(a) if a!='-' else a for a in sys.argv[-3:]]
CREAM,MINT,TEAL,TEALD,TOM,TOMD,MUS,WOOD,WOODD,WOODL,INK,WHITE,STEEL,STEELD=map(H,'fff0d2 7fd0ba 2f9a94 17605f ec4a30 a82518 f7b92c c98848 7d4a26 eab877 2a2230 fffaf0 c3ced8 6f7f8f'.split())
PINK,SKYB,GREEN,GREEND,YOLK,BROWN,CHOC,CRUST,ORANGE,PURP=map(H,'ff86a4 58b7e8 6cbc4a 2f7a36 ffb81f a4632f 5b3020 dd9a4e ff8a2a 7a58c8'.split())
G=.55   # brilho de esmalte
R=random.Random(3)
fino(1)
def P(n,ao=.55,ground=True):return K('CZ_'+n,ground,ao)
# nada escrito e nenhum objeto com rosto: palavra vira desenho (icones.py) e so bicho tem olho
from icones import icon
from kitlib import eyes as _eyes,smile as _smile
FACE=False
def eyes(*a,**k):
    if FACE:_eyes(*a,**k)
def smile(*a,**k):
    if FACE:_smile(*a,**k)
SWAP={'BRILHA':('gota',1.3),'TURBO':('raio',.62),'CROC':('estrela',.62),'LEITE':('gota',1.0),'GELEIA':('folha',.8),'MEL':('gota',.8),'CAFE':('fogo',.8),'TOMATE':('estrela',.85),'ERVILHA':('folha',.85),'SARDINHA':('gota',.85),'CHEFE':('pata',.7),
 'A':('estrela',.46),'B':('raio',.46),'C':('folha',.46),'GELADONA':('floco',.5),'G':('roda',.42),'S':('raio',.42),'O':('estrela',.42),'L':('gota',.42),'I':('fogo',.42),'N':('folha',.42)}
def text(k,s,size,c,col,depth=.3,M=None,width=None,**kw):
    q=SWAP.get(s)
    if q:icon(k,q[0],size*q[1],c,col,max(.09,size*.075),M=M,**kw)
# ---------- torradeira: o carro entra pela boca (vao de 17 x 13), com rosto por cima ----------
k=P('Toaster');W=23;D=20;Ht=25;S=28
def arco(P,n=S+1):
    q=[Vector((x,z)) for x,z in _s(P)];L=[0]
    for i in range(1,len(q)):L.append(L[-1]+(q[i]-q[i-1]).length)
    o=[]
    for i in range(n):
        t=L[-1]*i/(n-1);j=max(0,min(len(L)-2,next((h for h in range(len(L)-1) if L[h+1]>=t),0)));p=q[j].lerp(q[j+1],(t-L[j])/max(1e-5,L[j+1]-L[j]));o.append((p.x,p.y))
    return o
arc=[(-8.6,0),(-8.6,9.5),(-7,12.3),(-3.5,13.6),(0,13.9),(3.5,13.6),(7,12.3),(8.6,9.5),(8.6,0)]
out=[(-11.4,0),(-12.2,9),(-11.8,17),(-9,22.8),(0,24.6),(9,22.8),(11.8,17),(12.2,9),(11.4,0)]
arc=arco(arc);out=arco(out)
vs=[];fs=[];ys=[(-D/2,.955),(-D/2+.35,.985),(-D/2+1.2,1)]+[(-D/2+1.2+(D-2.4)*i/6,1) for i in range(1,6)]+[(D/2-1.2,1),(D/2-.35,.985),(D/2,.955)];m=S+1
for y,q in ys:
    for x,z in out:vs.append((x*q,y,z*q))
for r in range(len(ys)-1):
    for i in range(S):a=r*m+i;fs.append((a,a+1,a+m+1,a+m))
k.add(vs,fs,lambda v,t:mix(TOMD,TOM,.35+.65*t),sway=.9)
for y,s in((-D/2,1),(D/2,-1)):       # molduras cromadas da boca e da saida
    vs=[(x*.955,y,z*.955) for x,z in out]+[(x*.5+u*.4775,y-.35*s,z*.5+w*.4775) for (x,z),(u,w) in zip(arc,out)]+[(x,y,z) for x,z in arc];k.add(vs,[(r*m+i,r*m+i+1,r*m+m+i+1,r*m+m+i) for r in(0,1) for i in range(S)],STEEL,sway=1)
    k.tube([(x,y-.25*s,z) for x,z in arc[::2]],.55,STEEL,8,sway=1);k.tube([(x*.957,y-.05*s,z*.957) for x,z in out[::2]],.28,mul(TOMD,.8),6,sway=.6)
vs=[(x,y,z) for y in(-D/2,-3,3,D/2) for x,z in arc];fs=[(r*m+i,r*m+i+m,r*m+i+m+1,r*m+i+1) for r in range(3) for i in range(S)]
k.add(vs,fs,lambda v,t:mix(H('5a1a10'),H('3b2420'),t))
for s_ in(-1,1):                      # rebites e regulador de tostagem
    for y in(-7.6,7.6):
        for z in(2.2,7.5):k.blob((s_*11.75,y,z),(.32,.42,.42),STEEL,1,0,sway=1)
k.lathe([(2.1,0),(2.0,.8),(1.5,1.1),(0,1.15)],STEEL,16,M=Matrix.Translation((12.0,-4.2,12.4))@Matrix.Rotation(math.pi/2,4,'Y'),sway=1);k.rbox((13.25,-4.2,13.1),(.2,.35,1.3),TOM,.05)
for y in(-6.5,-2.2,2.2,6.5):         # resistencias acesas
    k.tube([(x*.965,y,z*.975) for x,z in arc[1:-1]],.28,H('ff7a22'),5,emit=1)
for s in(-1,1):
    k.rbox((s*10.6,0,-.3),(3,18,1.4),INK,.4);k.rbox((s*12.6,0,8),(.6,14,.7),STEEL,.2,sway=1);k.rbox((s*12.8,0,12),(.6,14,.7),STEEL,.2,sway=1)
for x in(-4.6,0,4.6):k.lathe([(1.75,-.5),(1.75,.35),(1.3,.6),(1.2,.25),(0,.2)],lambda v,t:INK if v.x*0+t>.9 else STEELD,18,M=Matrix.Translation((x,-10.2,18.2))@Matrix.Rotation(math.pi/2,4,'X'),sway=1)   # tres lampadas: contagem
k.rbox((12.5,-4,11),(.5,1.1,9.5),INK,.2)     # trilho da alavanca
for y in(-4.6,4.6):k.rbox((0,y,24),(13.4,3.6,2),STEEL,.5,sway=1);k.rbox((0,y,24.9),(11.6,2,.5),H('38211c'),.1)
k.done()
k=P('ToasterLever',.2,False);k.rbox((13.6,-4,0),(3.4,3.4,1.9),INK,.6,sway=.8);k.rbox((15.1,-4,0),(.7,3.6,2.1),TOM,.3,sway=1);k.done()
k=P('ToasterHot',.1,False)      # resistencias em brasa por cima das apagadas
for y in(-6.5,-2.2,2.2,6.5):k.tube([(x*.955,y,z*.965) for x,z in arc[1:-1]],.42,lambda v,t:mix(H('ff5a14'),H('ffd060'),t),6,emit=1)
k.done()
k=P('ToasterLamp',.1,False);k.blob((0,-.3,0),(1.25,.65,1.25),H('ff8a24'),2,0,emit=1);k.done()
k=P('ToasterTray',.4,False);k.rbox((0,0,-.25),(10.5,13,.5),STEELD,.2,sway=1)
for i in range(6):k.rbox((0,-5.5+i*2.2,.06),(9.6,.7,.24),STEEL,.1,sway=1)
for s in(-1,1):k.rbox((s*5.1,0,.35),(.5,13,.9),TOM,.2,sway=1)
k.done()
def toast(n,face):
    k=P(n,.4,False);pr=[(-4.6,0),(-4.9,6.2),(-5.6,7.2),(-5.2,9.1),(-3.4,10),(3.4,10),(5.2,9.1),(5.6,7.2),(4.9,6.2),(4.6,0)];pr=_s([(0,0)]+pr+[(0,0)],3)[1:-1];m=len(pr);c0=(0,5)
    rings=[(-.80,.0),(-.82,.45),(-.80,.86),(-.98,.93),(-.88,1),(.88,1),(.98,.93),(.80,.86),(.82,.45),(.80,.0)];vs=[(c0[0]+(x-c0[0])*q,y,c0[1]+(z-c0[1])*q) for y,q in rings for x,z in pr]
    fs=[(r*m+i,r*m+(i+1)%m,(r+1)*m+(i+1)%m,(r+1)*m+i) for r in range(len(rings)-1) for i in range(m)]
    def cor(v,t):
        a=noise.noise(v*.8)*.5+.5;q=max(abs(v.x)/5.4,abs(v.z-5)/5);return mix(BROWN,H('8a4a22'),a*.6) if abs(v.y)<.80 or q>.93 else mix(H('f3cd8c'),CRUST,min(1,max(0,q*1.5-.62)+a*.35))
    k.add(vs,fs,cor)
    for i in range(26):
        x,z=R.uniform(-4,4),R.uniform(.8,9)
        if face and abs(x)<3.4 and 1.8<z<8:continue
        for s in(-1,1):k.blob((x,s*.83,z),(R.uniform(.12,.34),.06,R.uniform(.12,.30)),mul(CRUST,.78),1,0)
    if face:
        eyes(k,(0,-1,6.2),1.7,.95,(0,.6));smile(k,(0,-1.1,3.2),1.3,1.1,.18,CHOC,open_=H('7a2018'));k.rbox((0,-1.2,6.2),(4.2,.7,3.4),H('ffe272'),.3,(0,.3,0),sway=1)
        for x,l in((-1.2,2.5),(0,3.6),(1.2,2.2)):k.tube([(x,-1.12,5.4),(x+.05,-1.2,5.2-l*.5),(x,-1.1,5.0-l)],[.42,.36,.26],H('ffd84a'),7,sway=1)
    k.done()
toast('Toast',1);toast('ToastPlain',0)
# ---------- pia e bancada ----------
k=P('Tap');k.lathe([(4,0),(4,.9),(2.7,1.5),(2.2,3),(2.1,13)],STEEL,16,sway=1);pt=[(0,-10.5*(1-math.cos(q))/2*2,13+9*math.sin(q)) for q in[math.pi*i/10 for i in range(11)]];k.tube(pt+[(0,-21,9.5)],[2]*11+[2.2],lambda v,t:mix(STEELD,STEEL,.4+.6*t),14,sway=1);k.lathe([(2.6,9),(2.7,10.4),(2.2,10.8)],STEELD,14,c=(0,-21,-1),sway=1)
for s in(-1,1):k.lathe([(1.7,0),(1.5,4),(2.4,4.6),(2.4,6.4),(1.4,7.2),(0,7.3)],STEEL,12,c=(s*9,0,0),sway=1);k.blob((s*9,-2.1,5.5),(.8,.4,.8),TOM if s<0 else SKYB,1,0,sway=.8)
k.done()
k=P('Duck');Y=H('ffd02e');YD=H('e79a10');k.blob((0,0,2.6),(3.6,4.6,2.8),grad(YD,Y),3,.02,flat=-2.2,sway=.7);k.blob((0,3.7,4.2),(1.6,2,1.6),Y,2,0,sway=.7);k.blob((0,-2.3,6.9),(2.6,2.6,2.5),grad(YD,Y,.5),3,0,sway=.7)
k.blob((0,-5,6.3),(1.5,1.4,.55),ORANGE,2,0,sway=.6);k.blob((0,-4.7,5.8),(1.2,1.1,.4),H('d95f14'),2,0);[k.blob((s*1.5,-4.35,7.7),(.42,.3,.55),INK,2,0,sway=1.4) for s in(-1,1)]
for s in(-1,1):k.blob((s*3.3,.6,3.3),(.7,2.4,1.5),YD,2,0,sway=.7)
k.done()
k=P('Sponge');k.rbox((0,0,1.6),(11,6.5,3),Y,.6,rough=.12);k.rbox((0,0,3.6),(11,6.5,1.1),GREEN,.35,rough=.1)
for i in range(16):k.blob((R.uniform(-4.8,4.8),-3.25,R.uniform(.7,2.6)),R.uniform(.18,.4),YD,1,0)
for i in range(9):k.blob((R.uniform(-5,5),R.uniform(-3,3),4.3),R.uniform(.5,1.2),WHITE,2,0,sway=1)
k.done()
k=P('Soap');k.rbox((0,0,8),(9,5,16),lambda v,t:mix(H('128a5c'),H('44cf86'),t),1.8,taper=.82,sway=.8);k.lathe([(1.6,16),(1.6,17.4),(2.2,17.4),(2.2,18.6),(.9,19.6),(.7,22)],WHITE,12,sway=.6);k.rbox((0,-2.55,7.6),(7.2,.4,8),WHITE,.15,(.04,0,0))
text(k,'BRILHA',2.4,(0,-2.85,9.6),TEALD,.15,width=6);text(k,'TUDO!',2.6,(0,-2.95,7),TOM,.15,width=5.4);k.done()
k=P('Dishes')
for i in range(7):k.lathe([(3.2,0),(3.6,.5),(7.6,1.7),(8,2),(7.4,2),(3.4,.9),(0,.8)],[WHITE,H('cfe9f2'),WHITE,H('ffd9a0')][i%4],22,c=(R.uniform(-.6,.6),R.uniform(-.6,.6),i*1.15),sway=.9)
k.lathe([(2.4,0),(3.6,1.8),(4.4,5.6),(4.1,5.6),(3.2,1.9),(0,1.5)],TOM,18,c=(.4,.3,8.8),sway=.9);k.done()
k=P('Mug');k.lathe([(0,.25),(3.4,.2),(3.7,0),(4.1,.05),(4.55,.5),(4.7,1.4),(4.72,1.9),(4.7,2.0),(4.7,9.4),(4.62,9.85),(4.42,10),(4.24,9.8),(4.2,8.2),(0,8.1)],lambda v,t:(mix(CHOC,H('8a5a3c'),.5+.5*math.sin(v.x*1.3+v.y)) if v.z<8.4 else mix(SKYB,WHITE,.35)) if v.x**2+v.y**2<18 and v.z>7 else (mix(SKYB,WHITE,.8) if 1.3<v.z<1.93 else SKYB),30,sway=1);k.tube([(4.4,0,8.4),(6.6,0,8.7),(8.2,0,7.4),(8.3,0,4.4),(6.9,0,2.6),(4.4,0,2.6)],[.95,.75,.7,.7,.75,.95],SKYB,12,sway=1)
eyes(k,(0,-4.6,6.3),1.6,1.0,(.7,0),lid=SKYB);smile(k,(0,-4.75,3.4),1.2,-.5,.2,INK)
for i in range(4):k.rbox((R.uniform(-2.2,2.2),R.uniform(-2,2),8.5),(1.7,1.7,1.2),mix(WHITE,PINK,.25*(i%2)),.45,(R.random(),R.random(),R.random()))
k.done()
k=P('Kettle');k.lathe([(8,0),(9.4,1),(9.8,4),(8.6,9),(5.4,12.4),(3.4,13.4),(3.4,13.8),(4.4,14),(3,15.4),(0,15.8)],lambda v,t:mix(H('1f7d86'),H('4cc7c0'),t),26,sway=1);k.blob((0,0,16.6),1.2,INK,2,0,sway=.6);k.tube([(8,0,4.4),(12,0,6.4),(14,0,10.6),(15.4,0,11.4)],[2.1,1.6,1.1,1.2],lambda v,t:mix(H('1f7d86'),H('4cc7c0'),t),10,sway=1)
k.tube([(-6.6,0,11),(-6.4,0,18),(-3,0,21.4),(3,0,21.4),(6.4,0,18),(6.6,0,11)],.8,INK,9,sway=.5);k.done()
k=P('Pan');k.lathe([(9,0),(10,.6),(13,5.4),(13.4,5.6),(12.6,5.6),(9.4,1.4),(0,1.3)],lambda v,t:mix(H('26242c'),H('4c4a56'),t),28,sway=.6);k.rbox((-23,0,5.6),(21,2.4,1.5),WOODD,.6,(0,.06,0),sway=.3)
b=[];n=26
for r,z in((0,2.3),(4.4,2.2),(8.6,1.7)):
    for j in range(n):q=2*math.pi*j/n;d=1+.16*math.sin(q*3)+.09*math.sin(q*5+1);b.append((r*d*math.cos(q),r*d*math.sin(q),z))
k.add(b,[(r*n+j,r*n+(j+1)%n,(r+1)*n+(j+1)%n,(r+1)*n+j) for r in(0,1) for j in range(n)],lambda v,t:mix(H('f3c890'),WHITE,min(1,t*2.2)),sway=.7);k.blob((0,0,2.5),(3.5,3.5,2),YOLK,3,0,sway=1.4)
for i in range(16):q=i*2.4;r=9.6+.7*math.sin(i*3);k.blob((math.cos(q)*r,math.sin(q)*r,1.75),(.45,.45,.14),H('ffe49a'),1,0,sway=1.6)      # gordura estalando
for x in(-31.2,):k.tube([(x,-.9,5.0),(x-1.2,-.9,4.9),(x-1.2,.9,4.9),(x,.9,5.0)],.28,STEEL,7,sway=1)
k.rbox((-13.2,0,5.5),(3.2,2.9,1.0),STEEL,.3,(0,.06,0),sway=1);k.done()
k=P('Pot');k.lathe([(10,0),(11,.6),(11.4,3),(11.4,14),(12,14.4),(11,14.4),(10.8,12),(0,11.8)],lambda v,t:H('d8482f') if v.z>12.5 or v.x**2+v.y**2>118 else H('ff9b3a'),28,sway=.9)
for s in(-1,1):k.tube([(s*11,-2.6,11),(s*14,-2.2,11.4),(s*14,2.2,11.4),(s*11,2.6,11)],.8,INK,8)
for i in range(9):q=i*.7;k.blob((math.cos(q)*6*(i%3)/2,math.sin(q)*6*(i%3)/2,11.9),(1.9,1.9,1.2),[H('ffb45a'),ORANGE,GREEN][i%3],2,.05,sway=.8)
k.tube([(3,2,11),(9,5,25)],[.6,.8],WOODL,8);k.done()
k=P('KnifeBlock');k.rbox((0,0,8),(11,9,16),grad(WOODD,WOOD),.8,(.3,0,0))
for i in range(5):x=(i%3-1)*3.2;y=-2.2-1.9*(i//3);k.rbox((x,y+.6*0-1.2,19.5-(i//3)*1.4),(1.7,1.7,7),INK,.5,(.3,0,0),sway=.4);k.rbox((x,y-.15,15.9-(i//3)*1.4),(1.8,1.8,.9),STEEL,.2,(.3,0,0),sway=1)
k.done()
k=P('CuttingBoard')
def veio(a,b,f=.55):return lambda v,t:mix(a,b,.5+.5*math.sin(v.y*f*3+noise.noise(Vector((v.x*.12,v.y*.5,0)))*5))
b=bmesh.new();bmesh.ops.create_grid(b,x_segments=26,y_segments=18,size=1)
for v in b.verts:v.co=Vector((v.co.x*14.7,v.co.y*8.7,1.43))
k.bm(b,veio(WOOD,WOODL),sway=.4);k.rbox((0,0,.7),(30,18,1.4),grad(WOODD,WOOD),.6,sway=.3);k.rbox((16.8,0,.7),(6,6,1.4),WOOD,.65,sway=.3);k.lathe([(1.1,-.1),(1.1,.1)],INK,16,c=(18,0,1.4));k.lathe([(1.0,1.42),(0,1.42)],INK,16,c=(18,0,0));k.tube([(-14,-8,1.45),(14,-8,1.45),(14,8,1.45),(-14,8,1.45),(-14,-8,1.45)],.16,mul(WOODD,.9),5)
CH=H('ffd24a');n=9;vs=[];fs=[]           # cunha de queijo com casca e buracos
prf=[(-8,-5),(6.4,-.5),(6.4,.5),(-8,5)]
for z in range(5):
    for x,y in prf:vs.append((x+(.25 if z in(0,4) and x<0 else 0),y*(.97 if z in(0,4) else 1),1.45+z*1.75))
for z in range(4):
    for i in range(4):fs.append((z*4+i,z*4+(i+1)%4,z*4+4+(i+1)%4,z*4+4+i))
fs+=[(3,2,1,0),(16,17,18,19)];k.add(vs,fs,lambda v,t:mix(H('f2ab2c'),CH,.35+.65*t),sway=.4);k.rbox((-8.05,0,4.95),(.5,10.2,7.3),H('e2572f'),.2,sway=.6)
for x,z,r in((-5,4.4,1.35),(-1,3.2,.9),(-6,7,.7),(1.6,5.6,.75),(-2.6,6.6,.55),(3.4,3,.5)):
    y=5-(x+8)*4.5/14.4;[k.blob((x,q*y,z),(r,.3,r),H('c9780f'),2,0) for q in(-1,1)]
for x,y in((10,-4),(11.6,.6),(9.4,4.6)):
    k.lathe([(0,1.45),(2.3,1.45),(2.5,1.7),(2.4,2),(2.1,2.05),(0,2.05)],lambda v,t:TOM if (v.x-x)**2+(v.y-y)**2>4.1 else H('ff8f74'),18,c=(x,y,0),sway=1)
    for i in range(6):q=i*1.047;k.blob((x+math.cos(q)*1.25,y+math.sin(q)*1.25,2.05),(.42,.26,.07),H('ffd98a'),1,0)
k.done()
# ---------- doces, frutas e luzinhas da beira da pista ----------
def rosca(k,R0,r,z,col,sq=.82,n=30,m=14,wob=0,top=False,**kw):
    vs=[];fs=[];js=list(range(m//2+1)) if top else list(range(m));L=len(js)
    for i in range(n):
        q=2*math.pi*i/n;w=1+(wob*math.sin(q*7+1)+wob*.6*math.sin(q*11) if wob else 0)
        for j in js:
            p=(math.pi*j/(m//2) if top else 2*math.pi*j/m);d=w if top and j in(0,L-1) else 1
            rr=R0+math.cos(p)*r*d;zz=z+math.sin(p)*r*sq-(.35*r*(w-1)*3 if top and j in(0,L-1) else 0);vs.append((rr*math.cos(q),rr*math.sin(q),zz))
    for i in range(n):
        for j in range(L-1 if top else L):a=i*L+j;b=i*L+(j+1)%L;c=((i+1)%n)*L+(j+1)%L;d=((i+1)%n)*L+j;fs.append((a,d,c,b))
    k.add(vs,fs,col,**kw)
def donut(n,ic,cores,seed):
    k=P(n);Q=random.Random(seed);rosca(k,4.6,2.7,2.3,lambda v,t:mix(mul(CRUST,.78),CRUST,min(1,t*1.4)) if abs(t-.5)>.07 else H('ffe6b4'));rosca(k,4.6,2.82,2.42,lambda v,t:mix(mul(ic,.85),ic,t),wob=.10,top=True,sway=1.7)
    for i in range(46):
        q=Q.uniform(0,6.283);p=Q.uniform(.45,2.6);rr=4.6+math.cos(p)*2.86;z=2.42+math.sin(p)*2.38;a=Q.uniform(0,3.14);d=Vector((math.cos(a),math.sin(a),0))*.42;c=Vector((rr*math.cos(q),rr*math.sin(q),z));k.tube([c-d,c+d],.17,cores[i%len(cores)],5,sway=1)
    k.done()
donut('Donut_A',H('ff7fb0'),[WHITE,MUS,SKYB,GREEN],1);donut('Donut_B',CHOC,[MUS,PINK,WHITE,ORANGE],2)
fino(0);k=P('Macaron')
for i,(c,x,y) in enumerate(((H('f58fb2'),0,0),(H('8fd6b4'),.35,-.2),(H('c9a2ea'),-.3,.25),(H('ffd06a'),.15,.1))):
    z=i*3.9
    k.lathe([(0,.0),(3.4,.02),(4.0,.5),(4.05,1.15),(3.7,1.3)],lambda v,t:mix(mul(c,.8),c,t),24,c=(x,y,z),sway=.8);k.lathe([(3.75,1.25),(3.8,1.6),(3.75,2.2),(3.7,2.3)],mix(c,WHITE,.7),24,c=(x,y,z),sway=.4);k.lathe([(3.7,2.2),(4.1,2.3),(4.05,2.9),(3.2,3.7),(1.6,3.95),(0,4.0)],lambda v,t:mix(mul(c,.9),c,t),24,c=(x,y,z),sway=.8)
    for j in range(18):q=j*.349;k.blob((x+math.cos(q)*3.95,y+math.sin(q)*3.95,z+2.35),(.55,.55,.27),mul(c,.92),0,0)
k.done()
fino(1);k=P('Strawberry');k.lathe([(0,0),(.9,.15),(2.4,2.2),(3.7,4.8),(4.0,6.6),(3.3,8.1),(1.6,8.7),(0,8.6)],lambda v,t:mix(H('ff6a4a'),H('e3203a'),min(1,t*1.3)),26,sway=1.5)
for i in range(6):
    z=1.5+i*1.05;r=[1.9,2.75,3.45,3.85,4.0,3.7][i]
    for j in range(6+i):q=(j+.5*(i%2))*6.283/(6+i);k.blob((math.cos(q)*r,math.sin(q)*r,z),(.2,.2,.3),H('ffd97a'),1,0)
for i in range(8):q=i*.785;k.leaf([(0,0,8.7),(math.cos(q)*2,math.sin(q)*2,9.2),(math.cos(q)*4,math.sin(q)*4,7.9)],[.7,1.0,.05],GREEN,.2)
k.tube([(0,0,8.6),(.2,0,9.9),(.9,.2,10.9)],[.45,.35,.4],GREEND,8);k.done()
k=P('Lemon');Y1=H('ffd92e');k.lathe([(0,-5.2),(.7,-5),(1.1,-4.2),(3.0,-3),(3.9,0)],lambda v,t:Y1,26,M=Matrix.Translation((0,.4,3.7))@Matrix.Rotation(math.pi/2,4,'Y'),sway=1)
D=Matrix.Translation((0,.4,3.7))@Matrix.Rotation(math.pi/2,4,'Y');k.lathe([(3.9,0),(3.85,.12),(3.3,.14)],H('fff6c8'),26,M=D);k.lathe([(3.3,.1),(0,.1)],H('fff0a0'),26,M=D)
for i in range(8):
    q=i*.785+.2;a=[D@Vector((math.cos(q+d)*r,math.sin(q+d)*r,.22)) for r,d in((.35,0),(3.1,-.32),(3.2,0),(3.1,.32))];k.add(a,[(0,1,2,3),(3,2,1,0)],H('ffd23a'),sway=1.4)
k.done()
for n,c in(('Bulb_A','ffcf6a'),('Bulb_B','ff7a5a'),('Bulb_C','7fe0ff')):
    fino(0);k=P(n,.1,False);k.lathe([(.32,0),(.36,-.5)],INK,7);k.blob((0,0,-1.15),(.62,.62,.78),H(c),1,0,emit=1);k.done();fino(1)
def shaker(n,c,l,hol):
    k=P(n);k.lathe([(3.4,0),(3.7,.5),(3.4,3),(2.7,8.5),(3,9)],lambda v,t:mix(mul(c,.8),c,t),20,sway=.8);k.lathe([(3.1,9),(3.1,10.6),(2.2,12),(0,12.5)],STEEL,20,sway=1)
    for i in range(5):q=i*1.257;k.blob((math.cos(q)*1.2,math.sin(q)*1.2,12.25),.24,INK,1,0)
    eyes(k,(0,-3.05,6.4),1.05,.75,(l,0));smile(k,(0,-3.3,4),.9,.7,.14,INK if hol else WHITE);k.done()
shaker('Salt',WHITE,.6,1);shaker('Pepper',H('3a3440'),-.6,0)
# ---------- comida e despensa ----------
def cereal(n,c,c2,t1,t2,kind):
    k=P(n);k.rbox((0,0,15),(21,6.5,30),grad(mul(c,.8),c),.5,sway=.3);k.rbox((0,-3.3,9.5),(18.6,.3,16),c2,.1);text(k,t1,6,(0,-3.5,25),WHITE,.5,width=18);text(k,t2,3.4,(0,-3.5,20.4),MUS,.4,width=17)
    k.lathe([(6.5,2.5),(8,6.2),(7.4,6.2),(0,6)],WHITE,16,c=(0,-3.4,0),a0=math.pi,sway=.6)
    for i in range(12):q=math.pi+R.uniform(.15,3);r=R.uniform(1,6.6);p=(math.cos(q)*r,-3.6-R.uniform(.2,1.2),6.4+R.uniform(0,2));k.blob(p,(1.1,.7,1.1),[MUS,TOM,GREEN,PINK][i%4] if kind else CRUST,1,0)
    if kind:   # mascote: carrinho sorridente
        k.rbox((0,-4,13.5),(9,1.6,3),TOM,.7,sway=.6);k.rbox((.4,-4,15.7),(5,1.4,2.4),TOM,.7,taper=.8);eyes(k,(-.2,-4.9,15.8),1.1,.8,(-.5,0))
        for s in(-1,1):k.lathe([(1.5,-.5),(1.5,.5),(0,.6)],INK,12,M=Matrix.Translation((s*2.8,-4.6,11.9))@Matrix.Rotation(math.pi/2,4,'X'))
    else:k.blob((0,-3.8,13.6),(4.4,1.2,4.4),YOLK,2,0,sway=.5);eyes(k,(0,-4.9,14.4),1.4,.95);smile(k,(0,-5,12.2),1.5,1,.2,INK)
    k.done()
cereal('Cereal_A',H('2b7fd0'),H('bfe6ff'),'TURBO','FLOCOS',1);cereal('Cereal_B',H('e2522c'),H('ffe2a0'),'CROC','DE MILHO',0)
k=P('Milk');MI=H('f4f8ff');k.rbox((0,0,9),(9.5,9.5,18),lambda v,t:SKYB if v.z<4 or v.z>16.5 else MI,.3,sway=.3);k.add([(-4.7,-4.7,18),(4.7,-4.7,18),(4.7,4.7,18),(-4.7,4.7,18),(-4.7,0,22.5),(4.7,0,22.5)],[(0,1,5,4),(2,3,4,5),(0,4,3),(1,2,5)],SKYB);k.rbox((0,0,23.2),(9.4,.6,2.2),MI,.1);text(k,'LEITE',4,(0,-4.9,13.3),H('1c63a8'),.3,width=8)
k.blob((0,-4.72,6.6),(3.4,.3,1.5),SKYB,2,.1);k.done()
def jar(n,c,lid,fill):
    k=P(n);k.lathe([(0,.1),(4.2,0),(5.0,.35),(5.3,1.3),(5.3,8.6),(5.0,9.8),(4.35,10.6),(4.3,11.2)],lambda v,t:mix(mul(c,.80),mul(c,1.18),min(1,t*1.15)) if v.z<9.3 else mix(c,WHITE,.62),24,sway=1.5)
    k.lathe([(4.7,10.9),(4.95,11.1),(4.95,13.0),(4.6,13.45),(0,13.5)],lid,28,sway=.7)
    for i in range(26):q=i*2*math.pi/26;k.rbox((math.cos(q)*4.98,math.sin(q)*4.98,12.0),(.16,.34,1.5),mul(lid,.88),0,(0,0,q))
    k.lathe([(5.36,2.6),(5.40,2.75),(5.40,8.1),(5.36,8.25)],lambda v,t:CREAM if .10<t<.90 else mul(lid,.9) if lid!=WHITE else TOM,16,a0=-math.pi*.82,a1=-math.pi*.18,sway=.1);text(k,fill,2.1,(0,-5.62,6.1),INK,.14,width=5.6)
    for x in(-1.6,0,1.6):k.blob((x,-5.45,3.9),(.55,.14,.55),c,2,0,sway=.4)
    k.lathe([(5.45,2.0),(5.45,9.0)],mix(c,WHITE,.75),4,a0=-math.pi*.12,a1=-math.pi*.06,sway=1.8);k.done()
jar('Jar_A',H('d23a4a'),WHITE,'GELEIA');jar('Jar_B',H('e9a52c'),TOM,'MEL');jar('Jar_C',H('7b4a2a'),MUS,'CAFE')
def can(n,c,t):
    fino(0);k=P(n);pr=[(0,.2),(3.6,.25),(3.75,0),(4.0,.12),(4.0,.4),(3.82,.6)]
    for i in range(3):pr+=[(3.82,1.0+i*.5),(3.70,1.22+i*.5)]
    pr+=[(3.82,2.6),(3.82,7.2)]
    for i in range(3):pr+=[(3.70,7.55+i*.5),(3.82,7.8+i*.5)]
    pr+=[(3.82,9.2),(4.0,9.4),(4.0,9.65),(3.8,9.78),(3.6,9.6),(3.55,9.35),(2.4,9.35),(2.3,9.25),(0,9.25)];k.lathe(pr,lambda v,q:STEEL if v.z<2.5 or v.z>7.3 else c,22,sway=1.1)
    k.lathe([(3.88,2.55),(3.90,2.7),(3.90,7.1),(3.88,7.25)],lambda v,q:c if v.z<3.3 or v.z>6.5 else CREAM,22,sway=.35);text(k,t,2.0,(0,-4.02,4.9),mul(c,.8),.12,width=5.0);k.tube([(0,-1.0,9.4),(-.9,-1.9,9.55),(0,-2.8,9.55),(.9,-1.9,9.55),(0,-1.0,9.4)],.16,STEEL,6,sway=1);k.done();fino(1)
can('Can_A',TOM,'TOMATE');can('Can_B',GREEN,'ERVILHA');can('Can_C',H('2b7fd0'),'SARDINHA')
k=P('Cake')          # bolo no centro da mesa: raio 11
k.lathe([(0,0),(11.6,0),(12.6,.7),(12.4,.9),(0,.9)],WHITE,30,sway=.8);k.lathe([(9.6,.9),(9.8,1.2),(9.8,6),(9.2,6.8),(6.6,7),(6.5,7.2),(6.6,11.4),(6,12.2),(0,12.4)],lambda v,t:PINK if v.z>5 and v.z<7.1 or v.z>11 else CREAM,30,sway=.35)
for r,z,n in((9.6,6.2,16),(6.4,11.7,11)):
    for i in range(n):q=2*math.pi*i/n;l=R.uniform(.9,2.2);k.blob((math.cos(q)*r,math.sin(q)*r,z-l*.4),(.95,.95,l),PINK,1,0,sway=.6)
for i in range(12):q=2*math.pi*i/12;k.blob((math.cos(q)*9.5,math.sin(q)*9.5,1.6),(1.1,1.1,.9),WHITE,1,.05,sway=.4)
for i in range(5):q=2*math.pi*i/5;p=Vector((math.cos(q)*4,math.sin(q)*4,12.2));k.tube([p,p+Vector((0,0,3.4))],.36,[SKYB,MUS,GREEN][i%3],7);k.blob(p+Vector((0,0,4.2)),(.4,.4,.8),H('ffc04a'),1,0,emit=1)
k.blob((0,0,13.4),(1.7,1.7,1.7),TOM,2,0,sway=1);k.tube([(0,0,14.6),(.8,0,16.8)],.14,GREEND,5)
for i in range(30):q=R.uniform(0,6.28);r=R.uniform(7,9.2);k.rbox((math.cos(q)*r,math.sin(q)*r,7.05),(.75,.22,.22),[TOM,MUS,SKYB,GREEN][i%4],0,(0,0,R.uniform(0,3)))
k.done()
k=P('Cookie');n=26;vs=[];fs=[];pr=[(0,.05),(3.9,.05),(4.45,.45),(4.4,.95),(3.7,1.5),(2.4,1.75),(1.1,1.85),(0,1.86)]
for r,z in pr:
    for j in range(n):q=2*math.pi*j/n;d=1+noise.noise(Vector((math.cos(q)*1.6,math.sin(q)*1.6,1)))*.13;vs.append((r*d*math.cos(q),r*d*math.sin(q),z+(noise.noise(Vector((r*math.cos(q),r*math.sin(q),4))*.9)*.32 if z>1 else 0)))
k.add(vs,[(i*n+j,i*n+(j+1)%n,i*n+n+(j+1)%n,i*n+n+j) for i in range(len(pr)-1) for j in range(n)],lambda v,t:mix(BROWN,mix(CRUST,H('f0bd74'),.5+noise.noise(v*1.1)),min(1,t*1.4)))
for i in range(12):q=i*2.4;r=.7+i*.27;k.blob((math.cos(q)*r,math.sin(q)*r,1.75),(.52,.48,.34),CHOC,2 if i%3==0 else 1,.12,sway=1)
k.done()
k=P('Cupcake');n=32;vs=[];fs=[]           # forminha plissada e creme em espiral
for r,z in((0,0),(2.9,0),(3.35,1.5),(3.8,3.0),(4.25,4.5),(3.7,4.5)):
    for j in range(n):q=2*math.pi*j/n;d=1+(.045 if j%2 else -.045)*(1 if z>0 and r>3 else .3);vs.append((r*d*math.cos(q),r*d*math.sin(q),z))
k.add(vs,[(i*n+j,i*n+(j+1)%n,i*n+n+(j+1)%n,i*n+n+j) for i in range(5) for j in range(n)],lambda v,t:mix(TEALD,MINT,t) if t<.86 else WHITE);k.blob((0,0,4.4),(4.0,4.0,1.5),CRUST,2,.03)
pt=[];rd=[];N=58
for i in range(N+1):t=i/N;q=t*2*math.pi*3.5;r=3.35*(1-t)**.85;pt.append((math.cos(q)*r,math.sin(q)*r,5.2+5.2*t**.92));rd.append(1.35*(1-t*.62))
fino(0);k.tube(pt,rd,lambda v,t:mix(H('ff6f98'),mix(PINK,WHITE,.55),t),9,sway=.8);fino(1)
for i in range(34):q=R.uniform(0,6.28);t=R.random();r=(4.1*(1-t)+.6);k.rbox((math.cos(q)*r,math.sin(q)*r,6.0+4.2*t),(.62,.18,.18),[TOM,MUS,SKYB,GREEN,WHITE][i%5],0,(R.random()*3,R.random()*3,q))
k.blob((0,0,11.2),1.15,H('d81f2c'),2,0,sway=1.6);k.tube([(0,0,12.1),(.3,0,13.1),(1.1,0,13.9)],.12,GREEND,5);k.done()
k=P('Banana');YB=H('ffd93b')
for j in(-1,0,1):
    pts=[];rr=[.55,.62,1.25,1.7,1.95,2.05,2.0,1.75,1.3,.6,.5]
    for i in range(11):u=i/10;pts.append((j*(1.0+1.9*math.sin(math.pi*min(1,u*.95))),-9+18*u,1.9+(5.6+abs(j)*.4)*(2*u-1)**2+(1.2 if u>.94 else 0)))
    vs=[];fs=[];n=10;fin=[Vector(p) for p in _s(pts,1,.25)];m=len(fin)
    for i,p in enumerate(fin):
        t=(fin[min(i+1,m-1)]-fin[max(i-1,0)]).normalized();a=t.cross(Vector((1,0,0))).normalized();b=t.cross(a);q=i/(m-1)*10;h=min(9,int(q));r=rr[h]+(rr[h+1]-rr[h])*(q-h)
        for e in range(n):w=2*math.pi*e/n;f=r*(1.0 if e%2==0 else .93);vs.append(p+(b*math.cos(w)+a*math.sin(w))*f)      # gomos
    fs=[(i*n+e,i*n+(e+1)%n,i*n+n+(e+1)%n,i*n+n+e) for i in range(m-1) for e in range(n)]+[tuple(range(n))[::-1],tuple((m-1)*n+e for e in range(n))]
    k.add(vs,fs,lambda v,t:H('5b3a1c') if v.y<-8.7 else mix(H('9bb53a'),YB,min(1,(8.9-v.y)/2.6)) if v.y>5 else mix(YB,H('a86c22'),max(0,noise.noise(v*1.1)-.42)*2.2),sway=.7)
k.blob((0,8.9,8.6),(2.3,1.0,1.0),H('6b5a24'),2,.08);k.rbox((1.9,-1.2,3.4),(1.5,1.9,.12),SKYB,.05,(0,.72,0),sway=1);k.done()
k=P('Apple');n=30;vs=[];pr=_s([(0,1.0),(.8,.7),(1.7,.05),(3.1,.35),(4.3,1.9),(4.85,4.2),(4.7,6.0),(3.9,7.6),(2.5,8.35),(1.3,8.1),(.55,7.1),(0,6.7)],2)
for r,z in pr:
    for j in range(n):q=2*math.pi*j/n;d=1+.035*math.cos(5*q)*(1-z/9)+.02*math.cos(2*q+1);vs.append((r*d*math.cos(q),r*d*math.sin(q),z+.16*math.cos(5*q)*(1 if z<1.5 else 0)))
k.add(vs,[(i*n+j,i*n+(j+1)%n,i*n+n+(j+1)%n,i*n+n+j) for i in range(len(pr)-1) for j in range(n)],lambda v,t:mix(mix(H('a5141f'),H('ef3a2c'),t),H('ffc04a'),max(0,.55*math.sin(math.atan2(v.y,v.x)*1.0+.6)+noise.noise(Vector((math.atan2(v.y,v.x)*6,v.z*.25,1)))*.5-.12)),sway=1.5)
k.tube([(0,0,6.6),(.15,0,8.4),(.8,0,10.0)],[.2,.22,.32],WOODD,7);k.leaf([(.3,0,8.8),(1.6,.3,10.1),(3.2,.5,10.4),(4.8,.4,9.6)],[.08,.95,.95,.05],lambda v,t:mix(GREEND,GREEN,t),.35,sway=.6);k.done()
k=P('Sugar')
for x,y,z,a in((-3.2,0,0,.1),(1.4,1.2,0,.6),(5.7,-1,0,.2),(-.8,.4,3.62,.4),(1.2,-3.6,0,1.1)):
    b=bmesh.new();bmesh.ops.create_cube(b,size=3.5);bmesh.ops.subdivide_edges(b,edges=b.edges[:],cuts=5,use_grid_fill=True)
    for v in b.verts:
        d=Vector([max(-1.38,min(1.38,c)) for c in v.co]);e=v.co-d;v.co=d+(e.normalized()*.36 if e.length>1e-4 else e)+noise.noise_vector(v.co*2.3+Vector((x,y,z)))*.09
    k.bm(b,lambda v,t:mix(H('dfe6f2'),WHITE,.5+noise.noise(v*3)*1.2+t*.3),Matrix.Translation((x,y,z+1.75))@Matrix.Rotation(a,4,'Z'),sway=.7)
for i in range(22):k.blob((R.uniform(-5,7),R.uniform(-5,3),.12),R.uniform(.10,.24),WHITE,1,.1,sway=1)
k.done()
k=P('Cactus');k.lathe([(2.6,0),(3.8,5),(4.2,5),(4.2,6.4),(3.6,6.4),(3.4,5.6),(0,5.5)],grad(H('b5532c'),H('e8804a')),16);vs=[];n=28;pr=_s([(0,4.9),(2.2,5.2),(3.0,7.6),(3.15,10.6),(2.7,13.6),(1.5,15.3),(0,15.8)],2)
for r,z in pr:
    for j in range(n):q=2*math.pi*j/n;d=1+.055*math.cos(q*14/1);vs.append((r*d*math.cos(q),r*d*math.sin(q),z))
k.add(vs,[(i*n+j,i*n+(j+1)%n,i*n+n+(j+1)%n,i*n+n+j) for i in range(len(pr)-1) for j in range(n)],lambda v,t:mix(GREEND,GREEN,t*.7+(.4 if v.x**2+v.y**2>8.6 else 0)),sway=.3)
for i in range(44):
    q=i*2.4;z=6+8.4*i/44;r=3.1-(max(0,z-11)*.28)
    if math.sin(q)<-.55 and 8<z<13.5:continue
    k.tube([(math.cos(q)*r*.96,math.sin(q)*r*.96,z),(math.cos(q)*(r+.75),math.sin(q)*(r+.75),z+.2)],[.07,.01],CREAM,3,cap=False)
k.lathe([(3.3,5.35),(0,5.7)],CHOC,16);k.tube([(2.4,0,9.6),(5,0,10),(5.4,0,13.4)],[1.1,1.2,1],GREEN,9);k.blob((0,0,15.8),(1.3,1.3,.8),PINK,2,.2);eyes(k,(0,-2.8,11.6),1.1,.8,(.4,.2));smile(k,(0,-3.1,9),.8,.7,.15,INK);k.done()
# ---------- moveis ----------
def quadro(k,x,y,z,w,h,b,d,c,inn=0,M=None,sway=.35):
    """Moldura chanfrada virada para -Y: quatro lados de largura b e altura d."""
    o=[(-w/2,-h/2),(w/2,-h/2),(w/2,h/2),(-w/2,h/2)];vs=[]
    for q,dy in((0,0),(.12*b,-d),(.62*b,-d),(b,-d*.25)):vs+=[(x+a-math.copysign(q,a),y+dy,z+e-math.copysign(q,e)) for a,e in o]
    k.add(vs,[(r*4+i,r*4+(i+1)%4,r*4+4+(i+1)%4,r*4+4+i) for r in range(3) for i in range(4)],c,M,sway=sway)
def door(k,x,z,w,h,c,knob=1,y=0):
    k.rbox((x,y-.35,z),(w-1,.9,h-1),grad(mul(c,.86),c),.3,sway=.45)
    b=min(3.2,w*.16);quadro(k,x,y-.72,z,w-1.3,h-1.3,b,.5,grad(mul(c,.94),mul(c,1.06)));k.rbox((x,y-.62,z),(w-2*b-1.2,.5,h-2*b-1.2),grad(mul(c,.82),mul(c,.94)),0,sway=.35)
    if h>9:quadro(k,x,y-.84,z,w-2*b-3.2,h-2*b-3.2,1.1,.55,mul(c,1.04));k.rbox((x,y-.78,z),(w-2*b-5,.6,h-2*b-5),grad(mul(c,.95),mul(c,1.08)),.12,sway=.45)
    if knob:
        k.lathe([(1.0,0),(1.0,.18),(.45,.3),(.42,.9),(1.0,1.25),(1.25,1.7),(1.05,2.15),(0,2.35)],MUS,12,M=Matrix.Translation((x+(w/2-b*.55-.7)*knob,y-1.0,z+h*.28))@Matrix.Rotation(math.pi/2,4,'X'),sway=1.4)
        for e in(-.33,.33):k.rbox((x-(w/2-.35)*knob,y-.75,z+h*e),(.7,.6,1.7),MUS,.12,sway=1)
k=P('Cabinet',.5)     # modulo de armario: 24 de largura, 12.3 de altura; costas em y=0
k.rbox((0,2,.7),(24,3,1.4),INK,.1);door(k,-6,6.9,12,11,MINT,1);door(k,6,6.9,12,11,MINT,-1);k.done()
k=P('Drawers',.5);k.rbox((0,2,.7),(24,3,1.4),INK,.1)
for i in range(2):
    z=4+i*5.6;k.rbox((0,-.35,z),(23,.9,5),grad(mul(MINT,.86),MINT),.3,sway=.45);quadro(k,0,-.72,z,22.4,4.5,.9,.45,grad(mul(MINT,.94),mul(MINT,1.06)));k.rbox((0,-.62,z),(20.8,.5,2.8),mul(MINT,.90),0,sway=.4)
    k.tube([(-3.4,-.8,z),(-3.3,-2.1,z),(3.3,-2.1,z),(3.4,-.8,z)],.42,MUS,9,sway=1.4);[k.lathe([(.9,0),(.8,.3),(0,.35)],MUS,10,M=Matrix.Translation((s*3.4,-.8,z))@Matrix.Rotation(math.pi/2,4,'X'),sway=1.4) for s in(-1,1)]
k.done()
k=P('UpperCabinet',.5);k.rbox((0,9,15),(48,18,30),grad(mul(TEAL,.8),TEAL),.5,sway=.3)
for s in(-1,1):door(k,s*12,15,23,28,MINT,-s)
k.rbox((0,8.5,30.6),(50,20,1.4),CREAM,.4);k.done()
k=P('Fridge',.5);FC=H('ffe9c4')
k.rbox((0,22,46),(58,42,88),grad(mul(FC,.86),FC),5,sway=.7);k.rbox((0,.2,31),(56,3.4,54),grad(mul(FC,.9),FC),1.6,sway=.7);k.rbox((0,.2,74),(56,3.4,28),FC,1.6,sway=.7);k.rbox((0,2,1.6),(52,6,3),INK,.4)
for z,h in((42,16),(70,10)):k.tube([(23,-1,z+h/2),(23,-4,z+h/2-1),(23,-4,z-h/2+1),(23,-1,z-h/2)],.9,STEEL,9,sway=1)
text(k,'GELADONA',7,(-6,-1.9,82),STEELD,.8,width=34,sway=1)
for i,(c,x,z,a) in enumerate(zip('GASOLINA',[-19,-14,-8.6,-3,2,7,11.5,16.4],[52,50.6,52.6,51,52.2,50.4,52,51],[.2,-.1,.15,-.2,.1,-.12,.2,-.15])):text(k,c,7.4,(0,0,0),[TOM,SKYB,MUS,GREEN][i%4],1.1,Matrix.Translation((x,-2,z))@Matrix.Rotation(a,4,'Y'),sway=.8)
k.rbox((-15,-1.8,33),(17,.2,21),WHITE,0,(0,.06,0));k.rbox((-15,-2,43),(4,.6,4),TOM,.2,sway=.6)   # desenho de crianca
k.lathe([(3,-.05),(0,-.05)],YOLK,12,M=Matrix.Translation((-19,-2,39))@Matrix.Rotation(math.pi/2,4,'X'));k.rbox((-15,-2,30),(9,.25,3.4),TOM,.1);k.rbox((-14.6,-2,32.6),(5,.25,2.4),TOM,.1)
for s in(-1,1):k.lathe([(1.5,-.2),(0,-.2)],INK,10,M=Matrix.Translation((-15+s*2.8,-2.1,28))@Matrix.Rotation(math.pi/2,4,'X'))
k.rbox((-15,-2,25.4),(15,.25,.8),GREEN,.1)
for x,z,c in((6,38,H('fff27a')),(13,26,PINK)):k.rbox((x,-1.95,z),(9,.2,9),c,0,(0,-.08,0));[k.rbox((x,-2.1,z+2-i*2),(6-i,.15,.5),STEELD,0,(0,-.08,0)) for i in range(3)]
k.done()
k=P('Stove',.5);EN=H('fff4df');k.rbox((0,13,7),(46,26,14),grad(H('d9d2c6'),EN),1.1,sway=1);k.rbox((0,13,14.05),(45,25,.35),STEEL,.15,sway=1.2);k.rbox((0,24.8,15.4),(46,1.6,3.4),EN,.5,sway=1)
k.rbox((0,-.3,5.6),(36,1.3,9.4),EN,.6,sway=1);k.rbox((0,-.9,5.2),(31,.5,6.8),H('2a2024'),.5,sway=1.8);k.rbox((0,-1.12,5.2),(27.5,.3,4.9),lambda v,t:mix(H('ff7a26'),H('ffc45e'),t),.3,emit=.8)
for z in(3.9,5.6):k.rbox((0,-1.3,z),(27.5,.10,.16),H('5a2a14'),0)
k.blob((0,-1.3,5.9),(5.2,.25,1.7),H('8a4218'),2,.06);k.rbox((0,-1.34,4.6),(9.4,.25,1.5),H('4a3640'),.1)
k.tube([(-15,-.8,10.9),(-15,-2.6,10.9),(15,-2.6,10.9),(15,-.8,10.9)],.55,STEEL,10,sway=1.5);k.rbox((0,-.5,13.0),(45,.7,2.4),H('e9dfcc'),.3,sway=1)
for i in range(5):
    M=Matrix.Translation((-17+i*8.5,-.8,13.0))@Matrix.Rotation(math.pi/2,4,'X');k.lathe([(1.35,0),(1.35,.25),(1.1,.35),(1.0,1.1),(.85,1.25),(0,1.3)],TOM,16,M=M,sway=1);k.rbox((0,.5,1.32),(.22,1.0,.15),WHITE,0,M=M@Matrix.Rotation(i*.5-.9,4,'Z'))
for s in(-1,1):
    c=(s*11,12.5,0);k.lathe([(7.4,14.2),(7.4,14.5),(6.8,14.55),(5.4,14.3),(0,14.3)],lambda v,t:STEELD,26,c=c,sway=1.2);k.lathe([(3.4,14.3),(3.4,14.9),(2.9,15.15),(0,15.2)],INK,20,c=c,sway=.6);k.lathe([(3.7,14.6),(4.3,15.2),(3.9,15.3)],H('49b7ff'),20,c=c,emit=1)
    for a in range(4):M=Matrix.Translation((s*11,12.5,15.45))@Matrix.Rotation(a*math.pi/2+.785,4,'Z');k.tube([(1.6,0,0),(7.0,0,0),(7.2,0,-1.2)],.34,INK,7,M=M,sway=.6)
    k.tube([(s*11+7.0*math.cos(q),12.5+7.0*math.sin(q),15.4) for q in[2*math.pi*i/20 for i in range(21)]],.32,INK,6,sway=.6)
k.done()
k=P('Chair',.5);CR=H('e8483a')   # assento a 17 de altura; vao livre embaixo; pernas nos 4 cantos ficam de fora (peca ChairLeg)
k.rbox((0,0,17),(66,52,3.4),grad(mul(CR,.75),CR),1.5,sway=.7);n=24;vs=[];cs=[]
for i in range(n+1):
    for j in range(n+1):
        x,y=(i/n-.5)*2,(j/n-.5)*2;e=max(0,(1-abs(x)**6)*(1-abs(y)**6))**.35;d=min(math.hypot(x*29-a*14,y*22-b*11) for a in(-1,0,1) for b in(-1,0,1));vs.append((x*29*(1-.05*y*y),y*22.4*(1-.05*x*x),18.4+e*3.0-1.5*math.exp(-d*d/7)*e))
xadrez=lambda v,t:mix(CREAM,H('ff9c86'),.75) if (int((v.x+101)/7.25)+int((v.y+101)/7.25))%2 else CREAM
for i in range(n):
    for j in range(n):a=i*(n+1)+j;q=[vs[a],vs[a+n+1],vs[a+n+2],vs[a+1]];c=sum((Vector(p) for p in q),Vector())/4;k.add(q,[(0,1,2,3)],mix(CREAM,H('ff8f78'),.8) if (i//4+j//4)%2 else CREAM,sway=.15)
for a in(-1,0,1):
    for b in(-1,0,1):k.blob((a*14,b*11,19.8),(1.2,1.2,.5),TOM,2,0,sway=.7)
for s in(-1,1):
    k.tube([(s*29,23.2,17),(s*29,24,30),(s*29,26.2,48),(s*29.6,28.4,66)],[2.7,2.4,2.3,2.1],grad(mul(CR,.8),CR),14,sway=.8);k.blob((s*29.7,28.7,67.6),(2.7,2.7,2.7),CR,2,0,sway=1)
    for z,y in((24,23.6),(44,25.6)):k.lathe([(2.4,-1),(3.2,-.4),(3.2,.4),(2.4,1)],MUS,14,c=(s*29,y,z),sway=1.2)
for i in range(3):
    z=36+i*12.5;vs=[];m=14
    for q in range(m+1):x=-28+56*q/m;y=24.4+i*1.35+3.2*(1-(x/28)**2);h=3.6+1.0*(1-(x/28)**2);vs+=[(x,y-1.0,z-h),(x,y-1.35,z),(x,y-1.0,z+h),(x,y+1.0,z+h),(x,y+1.35,z),(x,y+1.0,z-h)]
    k.add(vs,[(q*6+e,q*6+(e+1)%6,q*6+6+(e+1)%6,q*6+6+e) for q in range(m) for e in range(6)],grad(mul(CR,.85),mul(CR,1.05)),sway=.8)
k.done(55)
k=P('ChairLeg',.4);k.lathe([(1.7,0),(1.9,.4),(1.5,1.6),(1.7,4),(2.2,8),(2.0,10.4),(2.9,11.2),(2.9,12.2),(2.1,12.9),(2.5,15),(2.6,16.6)],lambda v,t:MUS if 11<v.z<12.4 else mix(mul(CR,.65),CR,t),14,sway=.8);k.lathe([(2.4,-.05),(2.5,.6),(2.0,1.1)],INK,14);k.done()
k=P('Table',.5)      # tampo 104 x 92 x 1.5, topo em z=0
for i in range(7):
    y=-46+92*(i+.5)/7;nx=26;vs=[];tom=R.uniform(-.12,.16)
    for a in range(nx+1):
        x=-52+104*a/nx
        for yy,zz in((-6.45,-1.5),(-6.45,-.16),(-6.2,0),(-3.1,0),(0,0),(3.1,0),(6.2,0),(6.45,-.16),(6.45,-1.5)):vs.append((x,y+yy,zz))
    k.add(vs,[(a*9+e,a*9+9+e,a*9+10+e,a*9+1+e) for a in range(nx) for e in range(8)],lambda v,t,tom=tom,i=i:mul(WOODD,.8) if v.z<-.1 else mix(WOOD,WOODL,.45+tom+.75*noise.noise(Vector((v.x*.045+i*9,v.y*.55,i*3)))),sway=.7)
k.rbox((-51.6,0,-.8),(1.6,92,1.75),WOOD,.4,sway=.7);k.rbox((51.6,0,-.8),(1.6,92,1.75),WOOD,.4,sway=.7);k.rbox((0,0,-2.6),(96,84,2.4),WOODD,.4,sway=.4)
for sx in(-1,1):
    for sy in(-1,1):k.lathe([(1.5,-10.9),(2.2,-10.5),(2.3,-9.9),(1.6,-9),(2.0,-7.4),(3.3,-5.6),(3.4,-4.6),(2.6,-4),(3.5,-3.4),(3.5,-2)],grad(WOODD,WOOD),16,c=(sx*45,sy*39,0),sway=.6)
k.done(35)
# toalha xadrez na mesa e quadro na parede
k=P('Napkin',.3);n=10
vs=[((i/n-.5)*20,(j/n-.5)*20,.12+.35*math.sin(i*1.3)*math.sin(j*1.1)**2) for i in range(n+1) for j in range(n+1)]
for i in range(n):
    for j in range(n):a=i*(n+1)+j;k.add([vs[a],vs[a+n+1],vs[a+n+2],vs[a+1]],[(0,1,2,3)],[WHITE,mix(TOM,WHITE,.45),TOM][(i%2)+(j%2)])
k.done()
k=P('Lamp',.3,False);k.tube([(0,0,34),(0,0,9)],.35,INK,6);k.lathe([(1.6,9.6),(3,8),(9,3.6),(12,-.4),(11.4,-.4),(8.6,3),(0,7)],lambda v,t:TOM if v.z>-.2 else MUS,26,sway=.8);k.blob((0,0,.6),(3.2,3.2,3.4),H('fff1c0'),2,0,emit=1);k.done()
k=P('Clock',.4,False);k.lathe([(13,0),(14,1.4),(13,2.8),(12,2.4),(0,2.2)],lambda v,t:TOM if v.x**2+v.y**2>150 else CREAM,36,M=Matrix.Rotation(math.pi/2,4,'X'),sway=.7)
for i in range(12):q=i*math.pi/6;k.rbox((math.sin(q)*10,-2.4,math.cos(q)*10),(1,.4,2.4 if i%3==0 else 1.3),INK,0,(0,q,0))
k.rbox((1.8,-2.8,2.6),(1.1,.4,7),INK,.1,(0,.6,0));k.rbox((-2.6,-2.9,1.2),(.9,.4,9),INK,.1,(0,-1.1,0));k.blob((0,-3,0),1,TOM,1,0)
for s in(-1,1):k.blob((s*9,-.8,14),(4.2,1.4,3.6),STEEL,2,0,sway=1)
k.done()
def frame(n,kind):
    k=P(n,.4,False);k.rbox((0,-1,0),(34,2,26),WOODD,.6,sway=.4);k.rbox((0,-1.9,0),(29,.6,21),H('bfe3e8') if kind==0 else H('ffd9a8'),0)
    if kind==0:   # retrato do gato
        k.blob((0,-2.2,-1),(7,1,5.8),ORANGE,2,0);icon(k,'pata',4.2,(0,-3.3,-1),CREAM,.45);[k.add([(s*2,-2.4,3.6),(s*6.6,-2.4,2.6),(s*5.2,-2.4,8)],[(0,1,2)],ORANGE) for s in(-1,1)];eyes(k,(0,-3,0),2.6,1.5,(0,-.2),lid=ORANGE);text(k,'O CHEFE',3,(0,-2.4,-8.4),INK,.2,width=15)
    else:
        for i in range(3):k.lathe([(0,-4),(1.8,-3.6),(3,-1),(2.2,2),(0,3.4)],[TOM,MUS,GREEN][i],12,c=((i-1)*8,-2.4,0),sway=.5);k.tube([((i-1)*8,-2.4,3),((i-1)*8+.8,-2.4,5.4)],.35,GREEND,5)
        text(k,'COMA FRUTA',3,(0,-2.4,-7.6),INK,.2,width=20)
    k.done()
frame('Frame_A',0);frame('Frame_B',1)
k=P('Window',.35,False)     # janelao: vao 150 x 76 centrado em (0,0); so moldura, travessas e peitoril
for z in(-39,39):k.rbox((0,-1,z),(160,5,4),WHITE,.8,sway=.4)
for x in(-78,78):k.rbox((x,-1,0),(4,5,80),WHITE,.8,sway=.4)
for x in(-26,26):k.rbox((x,-1,0),(2.6,3.4,76),WHITE,.5,sway=.4)
k.rbox((0,-1,10),(152,3.2,2.4),WHITE,.5,sway=.4);k.rbox((0,-4,-42),(170,12,2.6),CREAM,.8,sway=.4)
k.tube([(-96,-6,46),(96,-6,46)],1.1,MUS,8,sway=1)
for s in(-1,1):k.blob((s*97,-6,46),2.4,MUS,2,0,sway=1)
k.done()
k=P('Curtain',.45,False);nx=28;nz=8;vs=[];fs=[]
for j in range(nz+1):
    t=j/nz
    for i in range(nx+1):u=i/nx;w=30-14*math.sin(min(1,t*1.35)*math.pi*.5)+(8*max(0,t-.74)/.26 if t>.74 else 0);vs.append((u*w,-4-1.7*math.sin(u*nx*.9)*(1-.3*t),-t*88))
for j in range(nz):
    for i in range(nx):a=j*(nx+1)+i;fs.append((a,a+1,a+nx+2,a+nx+1))
k.add(vs,fs,lambda v,t:mix(TOM,H('ff8f6a'),.5+.5*math.sin(v.z*.55)) if int((v.z+200)/6)%2 else CREAM);k.rbox((8,-4,-65),(18,5,2.4),MUS,.8);k.done()
k=P('Garden',.1,False)      # vista da janela, meio lavada pela luz
def hill(y,z0,a,f,c,ph):
    n=24;vs=[];[vs.extend([(-110+220*i/n,y,-60),(-110+220*i/n,y,z0+a*math.sin(i*f+ph)+a*.4*math.sin(i*f*2.3))]) for i in range(n+1)];k.add(vs,[(2*i,2*i+2,2*i+3,2*i+1) for i in range(n)],c,emit=1)
k.add([(-120,30,-60),(120,30,-60),(120,30,60),(-120,30,60)],[(0,1,2,3)],lambda v,t:mix(H('ffb25e'),H('d98ab0'),t),emit=1);k.blob((38,28,14),(13,.6,13),H('fff0b8'),2,0,emit=1)
hill(26,-6,6,.45,H('c98a6a'),0);hill(22,-17,5,.6,H('8f7a5c'),2)
for x,z,r in((-62,-6,12),(-46,-10,9),(66,-8,13),(84,-12,9)):k.blob((x,18,z),(r,1,r),H('5f6a4e'),2,.12,emit=1)
for i in range(3):
    x=-34+i*34
    for j in range(4):k.blob((x+(j-1.5)*6,27,30+(j%2)*2+i*2),(6,.5,3.6),H('ffd2b0'),1,.05,emit=1)
k.done()
# ---------- livros, lapis, blocos ----------
def book(n,c,t):
    k=P(n,.4)
    for z in(.22,3.78):k.rbox((0,0,z),(22,15,.44),c,.15,sway=.7)
    k.rbox((0,-.4,2),(21,14.2,3.2),CREAM,.05);[k.rbox((0,-.45,.75+i*.5),(21.1,14.3,.07),mul(CREAM,.80),0) for i in range(6)]
    pr=[(7.2+1.1*math.cos(q),2+2.0*math.sin(q)) for q in[-math.pi/2+math.pi*i/8 for i in range(9)]];k.add([(x,y,z) for x in(-11,11) for y,z in pr],[(i,i+1,i+10,i+9) for i in range(8)]+[tuple(range(9)),tuple(range(9,18))],mul(c,.88),sway=.7)
    for x in(-8.8,8.8):k.add([(x+d,7.2+(y-7.2)*1.05+.03,2+(z-2)*1.03) for d in(-.35,.35) for y,z in pr],[(i,i+1,i+10,i+9) for i in range(8)],MUS,sway=1.4)
    text(k,t,2.1,(0,0,0),CREAM,.12,Matrix.Translation((0,8.38,2))@Matrix.Rotation(math.pi,4,'Z'),width=15);k.done()
book('Book_A',H('7a4fb0'),'RECEITAS');book('Book_B',H('d64a3a'),'DRIFT PARA OVOS');book('Book_C',H('2c86a8'),'MIL PUDINS');book('Book_D',H('e39a28'),'A ARTE DO PIT STOP')
def pencil(n,c):
    k=P(n,.4);X=Matrix.Rotation(math.pi/2,4,'Y')
    k.lathe([(1.2,-11),(1.2,9)],c,6,M=X,sway=.5);k.lathe([(1.2,9),(.45,12.4)],WOODL,6,M=X);k.lathe([(.45,12.4),(0,13.6)],INK,6,M=X);k.lathe([(1.25,-13),(1.25,-11)],STEEL,10,M=X,sway=1);k.lathe([(0,-15.2),(1.1,-14.9),(1.15,-13)],PINK,10,M=X);k.done()
pencil('Pencil_A',MUS);pencil('Pencil_B',TOM)
def block(n,l,c):
    k=P(n,.4);k.rbox((0,0,3.2),(6.4,6.4,6.4),WOODL,.5,sway=.2);k.rbox((0,-3.1,3.2),(5,.5,5),c,.2);text(k,l,5,(0,-3.45,3.2),CREAM,.2,width=4);k.rbox((0,3.1,3.2),(5,.5,5),c,.2)
    for s in(-1,1):k.rbox((s*3.1,0,3.2),(.5,5,5),c,.2)
    k.done()
for a,l,c in(('A','A',TOM),('B','B',SKYB),('C','C',GREEN)):block('Block_'+a,l,c)
# placa de curva: colher de pau com seta
k=P('Arrow',.4);k.tube([(0,.3,0),(0,.3,3.4)],.42,WOODL,7);k.rbox((0,0,5.2),(7.4,.9,3.8),MUS,.4,sway=.4)
for x in(-1.7,1.3):k.add([(x-1,-.6,6.6),(x+.3,-.6,6.6),(x+1.6,-.6,5.2),(x+.3,-.6,3.8),(x-1,-.6,3.8),(x+.3,-.6,5.2)],[(0,5,2,1),(5,4,3,2)],INK)
k.done()
# portico de largada: dois garfos e um pano com letras; vao livre 24
k=P('StartArch',.4)
for s in(-1,1):
    k.tube([(s*14.4,0,-1),(s*14.4,0,11),(s*14.4,0,14)],[.9,.75,1],lambda v,t:mix(STEELD,STEEL,.3+.7*t),10,sway=1);k.blob((s*14.4,0,15),(2.4,.7,1.9),STEEL,2,0,sway=1)
    for i in range(4):x=s*14.4+(i-1.5)*1.25;k.tube([(x,0,15.6),(x,0,19.5),(x,0,21)],[.42,.4,.12],STEEL,7,sway=1)
    k.lathe([(2.8,-1),(3,1.6),(2,2.6)],TOM,14,c=(s*14.4,0,0),sway=.6)
vs=[];n=16
for i in range(n+1):x=-14+28*i/n;z=13.9-1.1*(1-(x/14)**2);vs+=[(x,-.5-.25*math.sin(i*1.4),z),(x,-.5-.4*math.sin(i*1.4),z-5.2)]
for i in range(n):k.add([vs[2*i],vs[2*i+1],vs[2*i+3],vs[2*i+2]],[(0,1,2,3)],TOM if (i//1)%2 else mix(TOM,WHITE,.12))
[icon(k,n,1.75,(x,-1.15,10.15-.018*(196-x*x)*.3),c,.2,sway=1) for n,x,c in(('estrela',-10,MUS),('gota',-5,CREAM),('pata',0,CREAM),('fogo',5,CREAM),('estrela',10,MUS))];k.done()
# ---------- bichos ----------
OR,ORD,ORL=H('f59a3c'),H('c4601e'),H('ffe3b8')
CI,CIL=H('27b98c'),H('d8ffb4')
def faixa(a,b,w):return mix(a,b,max(0,min(1,w)))
def lombo(v,t):
    """Tigrado: listras finas que nascem na espinha e afinam na barriga creme."""
    alto=max(0,min(1,(v.z-9)/11));c=faixa(ORL,mix(ORD,OR,.75+.25*t),(v.z-4.5)/5)
    w=math.sin(v.y*.62+abs(v.x)*.16+noise.noise(v*.11)*1.3)-(1.0-.62*alto);return faixa(c,ORD,w*4*alto)
def membro(v,t):return faixa(OR,ORD,(math.sin(v.z*1.15)-.45)*3.5) if v.z>5.5 else faixa(ORL,OR,(v.z-4.2)/1.3)
def pelo(k,c,r,col,sub=4,amp=.012,M=None,**q):k.blob(c,r,col,sub-(1 if max(r)<14 else 0),amp,.5,M=M,**q)
def loft(k,an,col,n=36,**q):
    """an = (y, meia largura, meia altura, altura do centro): corpo unico, sem emenda de bolas."""
    o=[]
    for i in range(len(an)-1):
        for h in range(4):
            u=h/4;p0,p1,p2,p3=[an[max(0,min(len(an)-1,i+d))] for d in(-1,0,1,2)];o.append([.5*((2*b)+(c-a)*u+(2*a-5*b+4*c-d)*u*u+(3*b-a-3*c+d)*u**3) for a,b,c,d in zip(p0,p1,p2,p3)])
    o.append(list(an[-1]));vs=[(rx*math.cos(2*math.pi*j/n),y,cz+rz*math.sin(2*math.pi*j/n)) for y,rx,rz,cz in o for j in range(n)]
    k.add(vs,[(i*n+j,i*n+n+j,i*n+n+(j+1)%n,i*n+(j+1)%n) for i in range(len(o)-1) for j in range(n)]+[tuple(range(n)),tuple(range((len(o)-1)*n,len(o)*n))[::-1]],col,**q)
def pata(k,c,s=1):
    x,y,z=c;pelo(k,(x,y,z+2.6*s),(3.9*s,4.9*s,2.7*s),ORL,3)
    for d in(-2.3,-.8,.8,2.3):pelo(k,(x+d*s,y-3.9*s+abs(d)*.35*s,z+1.9*s),(1.05*s,1.7*s,1.75*s),ORL,2)
# agachado para o bote: peito baixo na frente, anca alta atras. Origem no chao, embaixo do peito
k=P('CatBody',.55)
loft(k,[(-13,5.5,6,15),(-11,8,8.5,14.6),(-5,11.5,11,13),(4,13.2,11.8,12.2),(14,13.6,11.8,12.4),(24,13.8,12.6,13.6),(33,13,13,15),(40,9.5,10,16.5),(43,5,6,17)],lombo)
for s in(-1,1):pelo(k,(s*9.6,-3,10.5),(5.4,8.6,8.6),lombo,3)
k.tube([(9.6,-6,9),(9.8,-11,5),(9.8,-16,3.2)],[4.7,4.1,3.5],membro,18);pata(k,(9.8,-19,0))
# pescoco cheio ate dentro da cabeca, peito fofo, coleira justa e guizo
k.blob((0,-9.5,18.5),(8.6,7.6,8.4),lombo,4,.01,.5);pelo(k,(0,-12.2,12.2),(6.6,4.6,6.4),ORL,4)
for i in range(7):q=(i-3)*.42;k.blob((math.sin(q)*5.6,-14.2+abs(i-3)*.75,8.6+abs(i-3)*.9),(1.7,1.6,2.6),ORL,3,0,.5)
k.tube([(9.4*math.cos(a),-9.8-7.4*math.sin(a),16.2+1.5*math.sin(-a)) for a in[2*math.pi*h/28 for h in range(29)]],1.15,TOM,10,cap=False,sway=1)
k.blob((0,-18.2,13.2),(2.1,2.0,2.1),MUS,3,0,sway=1.8);k.tube([(-2.05,-18.3,13.2),(0,-20.3,13.2),(2.05,-18.3,13.2)],.24,mul(MUS,.72),6);k.done(60)
k=P('CatRump',.5,False)      # origem no quadril: rebola antes do bote
loft(k,[(-12,11,11.5,1.5),(-5,13.8,13.6,2.6),(3,14,13.6,3),(9,11,11,2.6),(13,6,6.4,2)],lombo)
for s in(-1,1):pelo(k,(s*11.5,-1.5,-5),(6.4,11.5,10.2),lombo,4);pata(k,(s*13.2,-12.5,-16.4),1.05)
k.done(60)
k=P('CatArm',.2,False);k.tube([(0,0,0),(0,-.33,0),(0,-.66,0),(0,-1,0)],[4.9,4.3,3.9,3.5],lambda v,t:faixa(OR,ORD,(math.sin(v.y*19)-.35)*3.5),18,cap=True);k.done(60)      # comprimento 1: o jogo estica
k=P('CatPaw',.35,False);pelo(k,(0,.6,3.2),(4.5,4.7,3.6),OR,4);pata(k,(0,-1.2,0),1.28)
k.blob((0,-1.6,.15),(2.3,1.9,.5),PINK,3,0)
for d in(-2.8,-1,1,2.8):k.blob((d,-5.6+abs(d)*.35,.35),(.8,1.0,.45),PINK,2,0)
k.done(60)
k=P('CatClaws',.05,False)      # garras: saltam quando o alvo trava
for d in(-2.95,-1.02,1.02,2.95):k.tube([(d,-6.6+abs(d)*.45,2.6),(d,-8.6+abs(d)*.45,2.3),(d,-9.9+abs(d)*.45,1.0),(d,-10.1+abs(d)*.45,-.4)],[.62,.5,.3,.05],WHITE,8,sway=1)
k.done()
k=P('CatHead',.45,False)
def cara(v,t):
    c=mix(ORD,OR,.7+.3*t);x=abs(v.x)
    if v.z>14 and v.y<5 and x<6.4:c=faixa(c,ORD,(math.cos(v.x*1.75)-.45)*3*min(1,(v.z-14)/1.5))      # listras da testa
    if x>10 and v.y>-9:c=faixa(c,ORD,(math.sin(v.z*1.25+.6)-.4)*3)
    return faixa(c,ORL,(6.8-v.z-max(0,x-6)*.35)/2.2 if v.y<-3 else 0)
b=bmesh.new();bmesh.ops.create_icosphere(b,subdivisions=5,radius=1)
for v in b.verts:
    p=v.co.copy();bo=math.exp(-((p.z+.32)/.42)**2);v.co=Vector((p.x*15.2*(1+.10*bo),p.y*12.4,p.z*11.6+9.5));      # bochecha larga
k.bm(b,cara)
for s in(-1,1):
    pelo(k,(s*3.6,-11.2,4.9),(4.7,3.7,3.5),ORL,4)
    n=10;vs=[]
    for i in range(n+1):
        u=i/n;w=(1-u**2.2)*.97+.03;b0=Vector((s*(8.6+3.2*u),1.0+.8*u,15.4+12.4*u))
        for a,dy in((-1,0),(-.7,1.5),(0,2.3),(.7,1.5),(1,0),(.6,-.1),(0,.95),(-.6,-.1)):vs.append(b0+Vector((a*5.6*w,dy*w-1.1,-a*s*2.0*w)))
    k.add(vs,[(i*8+e,i*8+(e+1)%8,i*8+8+(e+1)%8,i*8+8+e) for i in range(n) for e in range(8)],lambda v,t:faixa(OR,ORD,(t-.72)*5));k.add([p+Vector((0,-.14,0)) for i in range(n) for p in(vs[i*8+7],vs[i*8+6],vs[i*8+5])],[(i*3+e,i*3+3+e,i*3+4+e,i*3+1+e) for i in range(n-1) for e in(0,1)],PINK)
    for j in(-1,0,1):k.tube([(s*7,-13.4,5.2+j*.8),(s*14,-15,6.2+j*2.0),(s*21,-13.8,5+j*3.6)],[.2,.15,.04],WHITE,5)
    for j in range(3):k.blob((s*(3+j*1.5),-14.7+j*.32,5.2-(j%2)*1.1),.24,ORD,1,0)
    # olho: contorno, iris com anel e palpebra; a pupila e peca separada
    k.blob((s*6.1,-9.35,11.9),(4.55,2.95,4.35),INK,4,0);k.blob((s*6.1,-9.75,11.8),(4.15,2.95,3.95),lambda v,t,s=s:mix(CIL,CI,max(0,min(1,(math.hypot(v.x-s*6.1,(v.z-11.8)*1.05)-1.2)/2.6))),4,0,sway=2.2)
    k.blob((s*6.2,-9.1,13.1),(4.75,3.0,3.55),OR,3,0,flat=.62,M=Matrix.Translation((s*6.2,-9.1,13.1))@Matrix.Rotation(-s*.13,4,'Y')@Matrix.Translation((-s*6.2,9.1,-13.1)))
k.blob((0,-15.0,7.3),(1.75,1.1,1.15),H('e8607e'),3,0,sway=1.5);k.tube([(0,-15.2,6.4),(0,-15.1,5)],.2,ORD,6)
for s in(-1,1):k.tube([(0,-15.1,5),(s*1.4,-15.1,4.1),(s*3,-14.8,4.1),(s*4.2,-14.2,4.9)],[.22,.24,.22,.1],ORD,6)
pelo(k,(0,-11.4,1.7),(3.2,2.4,2.0),ORL,3);k.done(60)
k=P('CatPupil',.1,False)      # uma por olho, centrada: abre quando vai atacar
k.blob((0,0,0),(1.0,.5,3.0),INK,3,0,sway=1);k.blob((.34,-.42,1.25),(.34,.16,.62),WHITE,2,0,emit=1);k.done()
k=P('CatTail',.3,False);k.tube([(0,0,0),(1,4,1.4),(3,8.5,2.6),(6,13,3.8),(9.5,17,6),(12,19.5,9.5),(12.5,20,13.5),(10.5,19.5,17),(7.6,19,18.4)],[3.6,3.5,3.4,3.35,3.3,3.2,3.1,2.8,1.5],lambda v,t:faixa(OR,ORD,(math.sin(v.y*.95+v.z*.55)-.25)*3.5) if v.z<14.5 else ORL,18);k.done(60)
fino(1);k=None
k=P('CatBowl');k.lathe([(9,0),(9.6,.5),(7.4,5),(7,5),(7,3.6),(0,3.4)],lambda v,t:SKYB if v.z<4.9 and v.x**2+v.y**2>50 else WHITE,24,sway=.9)
for i in range(14):q=i*2.4;r=i**.5*1.55;k.blob((math.cos(q)*r,math.sin(q)*r,4),(1.1,1.1,.9),BROWN,1,.05)
text(k,'CHEFE',2.6,(0,-9,2.4),WHITE,.8,width=9);k.done()
k=P('Yarn');k.blob((0,0,5),5,H('e85a9a'),3,0)
for i in range(9):
    A=Matrix.Translation((0,0,5))@Matrix.Rotation(i*.7,4,'Z')@Matrix.Rotation(i*1.1,4,'X');k.tube([(5*math.cos(q),5*math.sin(q),(i%3-1)*1.1) for q in[2*math.pi*j/16 for j in range(17)]],.34,H('ff8fc0') if i%2 else H('c43a7a'),4,cap=False,M=A)
k.tube([(4,0,.5),(9,2,.35),(12,-2,.35),(17,1,.35),(20,-1,.35)],.34,H('ff8fc0'),5);k.done()
GY,GYD=H('a9a4b8'),H('6d687e')
FACE=True;k=P('Mouse',.4);k.blob((0,0,2.7),(2.3,2,2.9),grad(GYD,GY),3,.02);k.blob((0,-1.4,2.3),(1.4,1.2,1.9),CREAM,2,0);k.blob((0,-.5,6.2),(2,2.1,1.8),GY,3,0);k.blob((0,-2.6,5.8),(.9,1.1,.8),CREAM,2,0);k.blob((0,-3.7,6),(.42,.35,.35),PINK,1,0)
for s in(-1,1):k.blob((s*1.9,.2,8),(1.5,.4,1.5),GY,2,0);k.blob((s*1.9,-.15,8),(1,.35,1),PINK,2,0);k.blob((s*1.1,-.9,.5),(.9,1.5,.5),PINK,1,0)
eyes(k,(0,-2.1,6.9),.8,.6,(0,0));FACE=False;k.tube([(-1.9,-.6,3.8),(-3.2,-1,4.4),(-3.6,-1,6)],.32,GY,6)
k.tube([(0,1.8,1),(1.4,3.4,.6),(3.8,3.2,1),(5,2,2.4)],[.35,.3,.22,.1],PINK,6);k.done()
k=P('MouseFlag',.2,False);k.tube([(0,0,-1.4),(0,0,7)],.2,WOODD,5)     # bandeira quadriculada (balanca)
for i in range(4):
    for j in range(3):x=.2+i*1.5;k.add([(x,.25*math.sin(i),7-j*1.4),(x+1.5,.25*math.sin(i+1),7-j*1.4),(x+1.5,.25*math.sin(i+1),5.6-j*1.4),(x,.25*math.sin(i),5.6-j*1.4)],[(0,1,2,3)],INK if (i+j)%2 else WHITE)
k.done()
k=P('MouseHole',.3,False);pr=[(5*math.cos(q),4.8+5.2*math.sin(q)) for q in[math.pi*i/16 for i in range(17)]];pr=[(5,0)]+pr+[(-5,0)];k.add([(x,-.1,z) for x,z in pr],[tuple(range(len(pr)))],H('1c1420'));k.tube([(x*1.06,-.3,z*1.04) for x,z in pr],.75,WOODL,8,sway=.5)
for s in(-1,1):k.blob((s*1.5,-.35,3.4),(.55,.2,.7),H('ffe07a'),2,0,emit=1);k.blob((s*1.5,-.52,3.4),(.2,.1,.45),INK,1,0)
k.rbox((0,-.5,12.9),(9,.6,3),WOODL,.35,sway=.5);quadro(k,0,-.8,12.9,8.8,2.8,.35,.2,WOODD);icon(k,'chave',1.0,(0,-.95,12.9),TOMD,.14);k.done()
# talher solto e formigas em fila com uma migalha
k=P('Spoon',.4);k.blob((0,-11,.9),(3.2,5,.8),STEEL,3,0,sway=1);k.tube([(0,-6.6,1.1),(0,2,1.6),(0,13,.7)],[.7,.6,1],STEEL,8,sway=1);k.done()
k=P('Ants',.3)
for i in range(6):
    x=i*3.1
    for d,r in((-.8,.55),(0,.42),(.8,.5)):k.blob((x+d,0,.8),(r,r*.8,r*.8),H('5a2424'),1,0,sway=.5)
    for s in(-1,1):
        for d in(-.4,0,.4):k.tube([(x+d,0,.8),(x+d*2,s*.9,.9),(x+d*2.4,s*1.2,0)],.07,INK,3)
k.blob((3.1,0,2.2),(1.9,1.4,1.1),CRUST,1,.15);k.blob((12.4,0,2),(1.4,1.2,.9),PINK,1,.1);k.done()
finish('CZ_',OUT,BL,PREV if PREV!='-' else '',[['Toaster','Toast','ToastPlain','Tap','Duck','Sponge','Soap','Dishes','Mug','Kettle','Pan','Pot','KnifeBlock','CuttingBoard'],['Donut_A','Donut_B','Macaron','Strawberry','Lemon','Bulb_A','Bulb_B','Salt','Pepper','Cereal_A','Cereal_B','Milk','Cake','Cookie','Cupcake','Banana','Apple','Sugar','Cactus','Jar_A'],['CatBody','CatHead','CatPupil','CatTail','CatRump','CatArm','CatPaw','CatClaws','CatBowl','Yarn','Mouse','MouseFlag','MouseHole','Spoon','Ants','StartArch','ToasterLever','ToasterHot','ToasterTray','Arrow','Book_B','Pencil_A','Block_A','Can_A'],['Fridge','Stove','Chair','Table','Window','Curtain','Garden','Lamp','Clock','Frame_A','Frame_B','Napkin','Cabinet','Drawers','UpperCabinet']],'Kit da Cozinha Gigante (Gasoline), gerado por ArtSource/Cozinha/kit.py')
