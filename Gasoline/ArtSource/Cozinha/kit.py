# Kit da Cozinha Gigante. Uso: blender --background --python kit.py -- <saida.fbx> <saida.blend> <pasta das previas ou vazio>
import sys,os
sys.path.insert(0,os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','Comum'))
from kitlib import *
OUT,BL,PREV=[os.path.abspath(a) if a!='-' else a for a in sys.argv[-3:]]
CREAM,MINT,TEAL,TEALD,TOM,TOMD,MUS,WOOD,WOODD,WOODL,INK,WHITE,STEEL,STEELD=map(H,'fff0d2 7fd0ba 2f9a94 17605f ec4a30 a82518 f7b92c c98848 7d4a26 eab877 2a2230 fffaf0 c3ced8 6f7f8f'.split())
PINK,SKYB,GREEN,GREEND,YOLK,BROWN,CHOC,CRUST,ORANGE,PURP=map(H,'ff86a4 58b7e8 6cbc4a 2f7a36 ffb81f a4632f 5b3020 dd9a4e ff8a2a 7a58c8'.split())
G=.55   # brilho de esmalte
R=random.Random(3)
def P(n,ao=.55,ground=True):return K('CZ_'+n,ground,ao)
# ---------- torradeira: o carro entra pela boca (vao de 17 x 13), com rosto por cima ----------
k=P('Toaster');W=23;D=20;Ht=25
arc=[(-8.6,0),(-8.6,9.5),(-7,12.3),(-3.5,13.6),(0,13.9),(3.5,13.6),(7,12.3),(8.6,9.5),(8.6,0)]
out=[(-11.4,0),(-12.2,9),(-11.8,17),(-9,22.8),(0,24.6),(9,22.8),(11.8,17),(12.2,9),(11.4,0)]
vs=[];fs=[]
for y in(-D/2,-D/2+1.2,D/2-1.2,D/2):
    q=.955 if abs(y)==D/2 else 1
    for x,z in out:vs.append((x*q,y,z*q))
for r in range(3):
    for i in range(8):a=r*9+i;fs.append((a,a+1,a+10,a+9))
k.add(vs,fs,lambda v,t:mix(TOMD,TOM,.35+.65*t),sway=.9)
for y,s in((-D/2,1),(D/2,-1)):       # molduras cromadas da boca e da saida
    vs=[(x*.955,y,z*.955) for x,z in out]+[(x,y,z) for x,z in arc];k.add(vs,[(i,i+1,i+10,i+9) for i in range(8)],STEEL,sway=1)
    k.tube([(x,y-.25*s,z) for x,z in arc],.55,STEEL,8,sway=1)
vs=[(x,y,z) for y in(-D/2,-3,3,D/2) for x,z in arc];fs=[(r*9+i,r*9+i+9,r*9+i+10,r*9+i+1) for r in range(3) for i in range(8)]
k.add(vs,fs,lambda v,t:mix(H('5a1a10'),H('3b2420'),t))
for y in(-6.5,-2.2,2.2,6.5):         # resistencias acesas
    k.tube([(x*.965,y,z*.975) for x,z in arc[1:-1]],.28,H('ff7a22'),5,emit=1)
for s in(-1,1):
    k.rbox((s*10.6,0,-.3),(3,18,1.4),INK,.4);k.rbox((s*12.6,0,8),(.6,14,.7),STEEL,.2,sway=1);k.rbox((s*12.8,0,12),(.6,14,.7),STEEL,.2,sway=1)
eyes(k,(0,-10.6,18.4),4.1,2.35,(.15,-.35),brow=(TOMD,.28));k.rbox((13.2,-4,14.5),(2.4,2.6,1.4),INK,.4)
for y in(-4.6,4.6):k.rbox((0,y,24),(13.4,3.6,2),STEEL,.5,sway=1);k.rbox((0,y,24.9),(11.6,2,.5),H('38211c'),.1)
k.done()
def toast(n,face):
    k=P(n,.4,False);pr=[(-4.6,0),(-4.9,6.2),(-5.4,7.4),(-5.1,9),(-3.6,10),(3.6,10),(5.1,9),(5.4,7.4),(4.9,6.2),(4.6,0)];m=len(pr)
    vs=[(x*q,y,z if z else (1-q)*4) for y,q in((-.95,.9),(-.7,1),(.7,1),(.95,.9)) for x,z in pr];fs=[tuple(range(m))[::-1],tuple(3*m+i for i in range(m))]
    for r in range(3):
        for i in range(m):fs.append((r*m+i,r*m+(i+1)%m,(r+1)*m+(i+1)%m,(r+1)*m+i))
    k.add(vs,fs,lambda v,t:CRUST if abs(v.y)>.9 else BROWN)
    if face:eyes(k,(0,-1,6.2),1.7,.95,(0,.6));smile(k,(0,-1.1,3.2),1.3,1.1,.18,CHOC,open_=H('7a2018'));k.rbox((1.6,-1.2,8.7),(2.6,.5,1.7),H('ffe272'),.3,(0,.3,0),sway=.6)
    k.done()
toast('Toast',1);toast('ToastPlain',0)
# ---------- pia e bancada ----------
k=P('Tap');k.lathe([(4,0),(4,.9),(2.7,1.5),(2.2,3),(2.1,13)],STEEL,16,sway=1);pt=[(0,-10.5*(1-math.cos(q))/2*2,13+9*math.sin(q)) for q in[math.pi*i/10 for i in range(11)]];k.tube(pt+[(0,-21,9.5)],[2]*11+[2.2],lambda v,t:mix(STEELD,STEEL,.4+.6*t),14,sway=1);k.lathe([(2.6,9),(2.7,10.4),(2.2,10.8)],STEELD,14,c=(0,-21,-1),sway=1)
for s in(-1,1):k.lathe([(1.7,0),(1.5,4),(2.4,4.6),(2.4,6.4),(1.4,7.2),(0,7.3)],STEEL,12,c=(s*9,0,0),sway=1);k.blob((s*9,-2.1,5.5),(.8,.4,.8),TOM if s<0 else SKYB,1,0,sway=.8)
k.done()
k=P('Duck');Y=H('ffd02e');YD=H('e79a10');k.blob((0,0,2.6),(3.6,4.6,2.8),grad(YD,Y),3,.02,flat=-2.2,sway=.7);k.blob((0,3.7,4.2),(1.6,2,1.6),Y,2,0,sway=.7);k.blob((0,-2.3,6.9),(2.6,2.6,2.5),grad(YD,Y,.5),3,0,sway=.7)
k.blob((0,-5,6.3),(1.5,1.4,.55),ORANGE,2,0,sway=.6);k.blob((0,-4.7,5.8),(1.2,1.1,.4),H('d95f14'),2,0);eyes(k,(0,-4.3,7.7),1.15,.72,(0,0))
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
k=P('Mug');k.lathe([(4,0),(4.5,.4),(4.7,1),(4.7,9.6),(4.4,10),(4.2,9.6),(4.2,8.2),(0,8.1)],lambda v,t:CHOC if (v.x**2+v.y**2)<17.7 and v.z<8.3 else SKYB,24,sway=.9);k.tube([(4.4,0,8.2),(7.2,0,8),(8,0,5.4),(6.8,0,2.8),(4.5,0,2.4)],.75,SKYB,9,sway=.9)
eyes(k,(0,-4.6,6.3),1.6,1.0,(.7,0),lid=SKYB);smile(k,(0,-4.75,3.4),1.2,-.5,.2,INK)
for i in range(3):k.blob((R.uniform(-2,2),R.uniform(-2,2),8.4),(1.2,1.2,.8),WHITE,2,.05)
k.done()
k=P('Kettle');k.lathe([(8,0),(9.4,1),(9.8,4),(8.6,9),(5.4,12.4),(3.4,13.4),(3.4,13.8),(4.4,14),(3,15.4),(0,15.8)],lambda v,t:mix(H('1f7d86'),H('4cc7c0'),t),26,sway=1);k.blob((0,0,16.6),1.2,INK,2,0,sway=.6);k.tube([(8,0,4.4),(12,0,6.4),(14,0,10.6),(15.4,0,11.4)],[2.1,1.6,1.1,1.2],lambda v,t:mix(H('1f7d86'),H('4cc7c0'),t),10,sway=1)
k.tube([(-6.6,0,11),(-6.4,0,18),(-3,0,21.4),(3,0,21.4),(6.4,0,18),(6.6,0,11)],.8,INK,9,sway=.5);k.done()
k=P('Pan');k.lathe([(9,0),(10,.6),(13,5.4),(13.4,5.6),(12.6,5.6),(9.4,1.4),(0,1.3)],lambda v,t:mix(H('26242c'),H('4c4a56'),t),28,sway=.6);k.rbox((-23,0,5.6),(21,2.4,1.5),WOODD,.6,(0,.06,0),sway=.3)
b=[];n=26
for r,z in((0,2.3),(4.4,2.2),(8.6,1.7)):
    for j in range(n):q=2*math.pi*j/n;d=1+.16*math.sin(q*3)+.09*math.sin(q*5+1);b.append((r*d*math.cos(q),r*d*math.sin(q),z))
k.add(b,[(r*n+j,r*n+(j+1)%n,(r+1)*n+(j+1)%n,(r+1)*n+j) for r in(0,1) for j in range(n)],lambda v,t:mix(H('f3c890'),WHITE,min(1,t*2.2)),sway=.7);k.blob((0,0,2.5),(3.5,3.5,2),YOLK,3,0,sway=1);k.done()
k=P('Pot');k.lathe([(10,0),(11,.6),(11.4,3),(11.4,14),(12,14.4),(11,14.4),(10.8,12),(0,11.8)],lambda v,t:H('d8482f') if v.z>12.5 or v.x**2+v.y**2>118 else H('ff9b3a'),28,sway=.9)
for s in(-1,1):k.tube([(s*11,-2.6,11),(s*14,-2.2,11.4),(s*14,2.2,11.4),(s*11,2.6,11)],.8,INK,8)
for i in range(9):q=i*.7;k.blob((math.cos(q)*6*(i%3)/2,math.sin(q)*6*(i%3)/2,11.9),(1.9,1.9,1.2),[H('ffb45a'),ORANGE,GREEN][i%3],2,.05,sway=.8)
k.tube([(3,2,11),(9,5,25)],[.6,.8],WOODL,8);k.done()
k=P('KnifeBlock');k.rbox((0,0,8),(11,9,16),grad(WOODD,WOOD),.8,(.3,0,0))
for i in range(5):x=(i%3-1)*3.2;y=-2.2-1.9*(i//3);k.rbox((x,y+.6*0-1.2,19.5-(i//3)*1.4),(1.7,1.7,7),INK,.5,(.3,0,0),sway=.4);k.rbox((x,y-.15,15.9-(i//3)*1.4),(1.8,1.8,.9),STEEL,.2,(.3,0,0),sway=1)
k.done()
k=P('CuttingBoard');k.rbox((0,0,.7),(30,18,1.4),grad(WOOD,WOODL),.6);k.rbox((16.5,0,.7),(5,6,1.4),WOOD,.6)
CH=H('ffd24a');k.add([(-8,-5,1.4),(6,-5,1.4),(6,5,1.4),(-8,5,1.4),(-8,-5,9),(-8,5,9),(6,-5,2.2),(6,5,2.2)],[(0,1,6,4),(3,5,7,2),(0,4,5,3),(1,2,7,6),(4,6,7,5),(0,3,2,1)],lambda v,t:mix(H('f0a82a'),CH,.3+.7*t),sway=.3)
for x,z,r in((-5,4.4,1.5),(-1,3.3,1),(-6,7,.8),(2.3,2.6,.7)):k.blob((x,-5,z),(r,.35,r),H('d98a1e'),2,0)
for x,y in((10,-3),(11.4,1.5),(9.6,5)):k.lathe([(2.3,1.4),(2.5,1.7),(2.3,2),(0,2)],lambda v,t:TOM,14,c=(x,y,0),sway=.8);k.lathe([(1.9,2.02),(0,2.04)],H('ff8a70'),14,c=(x,y,0),sway=.8)
k.done()
# ---------- plateia: ovos na caixa, saleiro, pimenteiro ----------
def egg(n,shell,look,hat,mouth):
    k=P(n,.45);k.lathe([(0,0),(1.2,.1),(2.1,.9),(2.45,2.2),(2.2,3.8),(1.5,5.2),(.7,5.9),(0,6.05)],lambda v,t:mix(mul(shell,.86),shell,t*1.4),18,sway=.45);eyes(k,(0,-2.15,3.5),.85,.62,look)
    if mouth==0:smile(k,(0,-2.42,1.75),.8,.8,.12,INK,open_=TOM)
    elif mouth==1:k.blob((0,-2.4,1.8),(.45,.2,.55),H('7a2018'),2,0)
    else:smile(k,(0,-2.42,1.9),.7,.4,.13,INK)
    if hat==0:                     # bone
        k.blob((0,.1,5.1),(1.95,1.95,1.5),TOM,2,0,flat=-.4,sway=.3);k.blob((0,-2,4.85),(1.3,1.3,.18),TOMD,2,0)
    elif hat==1:                   # chapeu de festa
        k.lathe([(1.35,5.1),(.05,8.6)],lambda v,t:mix(PURP,PINK,t),12);k.blob((0,0,8.7),.42,MUS,1,.1)
    elif hat==2:                   # faixa de torcedor e bandeirinha
        k.lathe([(1.98,4.35),(1.75,5)],MUS,16);k.tube([(2.2,-.4,2.6),(3.4,-.8,4),(3.5,-.8,8)],.13,WOODD,5);k.add([(3.5,-.8,8),(3.5,-.8,6),(6,-1,7)],[(0,1,2)],TOM)
    for s in(-1,1):k.tube([(s*2.1,-.4,2.6),(s*3.1,-.8,3.3+(s*.4)),(s*3.4,-.9,4.6)],.17,INK,5)
    k.done()
egg('Egg_A',H('ffe6c8'),(.3,0),0,0);egg('Egg_B',H('f0b98c'),(-.4,.1),1,1);egg('Egg_C',WHITE,(0,-.2),2,0);egg('Egg_D',H('ffd9b0'),(.5,.2),3,2)
k=P('EggBox');CB=H('a9a7b8');CD=H('6f6d84')
k.rbox((0,0,1.1),(31,12,2.2),grad(CD,CB),.6)
for i in range(6):
    for j in range(2):k.lathe([(2.7,1),(2.9,2.6),(2.4,2.6),(1.6,1.7)],CB,10,c=(-12.6+i*5.05,-2.8+j*5.6,0))
for i in range(5):k.lathe([(1.2,2),(.5,4.6),(0,4.7)],CB,6,c=(-10+i*5.05,0,0))
k.rbox((0,8.6,6.4),(31,1.6,11.5),grad(CD,CB),.6,(-.28,0,0));text(k,'TORCIDA',5,(0,7.2,7),TOM,.4,Matrix.Identity(4),width=26);k.done()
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
k.blob((0,-4.9,8),(3,.5,2.4),INK,2,.2);eyes(k,(0,-5.2,8.8),1.0,.7,(0,-.3));k.blob((0,-5.3,6.7),(1.5,.5,.8),PINK,2,0);k.done()
def jar(n,c,lid,fill):
    k=P(n);k.lathe([(4.6,0),(5.2,.6),(5.3,9.6),(4.4,11)],lambda v,t:mix(c,mul(c,1.12),t),18,sway=1);k.lathe([(4.9,11),(4.9,13),(4.4,13.5),(0,13.6)],lid,18,sway=.5);k.lathe([(5.36,3),(5.36,8)],CREAM,10,a0=-math.pi*.8,a1=-math.pi*.2);text(k,fill,2.3,(0,-5.45,5.6),INK,.2,width=6.4);k.done()
jar('Jar_A',H('d23a4a'),WHITE,'GELEIA');jar('Jar_B',H('e9a52c'),TOM,'MEL');jar('Jar_C',H('7b4a2a'),MUS,'CAFE')
def can(n,c,t):
    k=P(n);k.lathe([(3.9,0),(4,.3),(3.8,.6),(3.8,9.2),(4,9.5),(3.9,9.8),(3.6,9.5),(0,9.4)],lambda v,q:c if .8<v.z<9 else STEEL,18,sway=.8);k.lathe([(3.86,2.6),(3.86,7)],CREAM,18,sway=.3);text(k,t,2.2,(0,-3.98,4.8),mul(c,.8),.15,width=5.4);k.done()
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
k=P('Cookie');k.lathe([(0,0),(4,.1),(4.5,.8),(4,1.5),(0,1.8)],lambda v,t:mix(BROWN,CRUST,t),16)
for i in range(8):q=i*2.4;r=1.2+i*.35;k.blob((math.cos(q)*r,math.sin(q)*r,1.6),(.6,.6,.45),CHOC,1,.1,sway=.4)
k.done()
k=P('Cupcake');k.lathe([(3,0),(4.2,4.2),(3.6,4.2)],lambda v,t:mix(TEALD,MINT,t),20)
for i in range(4):k.lathe([(4.6-i*1.15,0),(4.9-i*1.2,.8),(4-i*1.15,1.8)],mix(PINK,WHITE,i*.2),18,c=(0,0,4+i*1.5),sway=.4)
k.blob((0,0,10.6),1.1,TOM,2,0,sway=1);k.done()
k=P('Banana');YB=H('ffd93b')
for j in(-1,0,1):pts=[(j*2.4*(1-abs(i/8-.5)),(-9+18*i/8),1.8+5.2*(2*i/8-1)**2) for i in range(9)];k.tube(pts,[.5,1.3,1.8,2,2.05,2,1.8,1.2,.55],lambda v,t:BROWN if abs(v.y)>8.6 else YB,7,sway=.4)
k.done()
k=P('Apple');k.lathe([(0,.5),(2,0),(4,1.6),(4.7,4.4),(4.1,7),(2,8),(.5,7.2),(0,6.9)],lambda v,t:mix(H('a81c22'),H('f0402e'),t),20,sway=.9);k.tube([(0,0,6.8),(.5,0,9.8)],.28,WOODD,5);k.leaf([(.3,0,8.6),(2,0,10),(4,0,9.6)],[.1,1,.1],GREEN,.3);k.done()
k=P('Sugar')
for x,y,z,a in((-3,0,0,.1),(1.6,1.2,0,.6),(5.5,-1,0,.2),(-.6,.4,3.6,.4)):k.rbox((x,y,z+1.8),(3.5,3.5,3.5),WHITE,.35,(0,0,a),rough=.06,sway=.5)
k.done()
k=P('Cactus');k.lathe([(2.6,0),(3.8,5),(4.2,5),(4.2,6.4),(3.6,6.4),(3.4,5.6),(0,5.5)],grad(H('b5532c'),H('e8804a')),16);k.blob((0,0,10.4),(3,3,5.4),grad(GREEND,GREEN),3,.03);k.tube([(2.4,0,9.6),(5,0,10),(5.4,0,13.4)],[1.1,1.2,1],GREEN,9);k.blob((0,0,15.8),(1.3,1.3,.8),PINK,2,.2);eyes(k,(0,-2.8,11.6),1.1,.8,(.4,.2));smile(k,(0,-3.1,9),.8,.7,.15,INK);k.done()
# ---------- moveis ----------
def door(k,x,z,w,h,c,knob=1,y=0):
    k.rbox((x,y-.35,z),(w-1,.9,h-1),grad(mul(c,.86),c),.3,sway=.35);k.rbox((x,y-.95,z),(w-6,.5,h-6),grad(mul(c,.95),mul(c,1.08)),.22,sway=.35)
    if knob:k.lathe([(.5,0),(.5,.8),(1.3,1.2),(1.2,2),(0,2.3)],MUS,12,M=Matrix.Translation((x+(w/2-3)*knob,y-.9,z+h*.28))@Matrix.Rotation(math.pi/2,4,'X'),sway=1)
k=P('Cabinet',.5)     # modulo de armario: 24 de largura, 12.3 de altura; costas em y=0
k.rbox((0,2,.7),(24,3,1.4),INK,.1);door(k,-6,6.9,12,11,MINT,1);door(k,6,6.9,12,11,MINT,-1);k.done()
k=P('Drawers',.5);k.rbox((0,2,.7),(24,3,1.4),INK,.1)
for i in range(2):
    z=4+i*5.6;k.rbox((0,-.35,z),(23,.9,5),grad(mul(MINT,.86),MINT),.3,sway=.35);k.tube([(-3.4,-.8,z),(-3.2,-2,z),(3.2,-2,z),(3.4,-.8,z)],.4,MUS,7,sway=1)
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
k=P('Stove',.5);k.rbox((0,13,7),(46,26,14),grad(H('d9d2c6'),CREAM),1,sway=.6);k.rbox((0,-.3,6),(34,1.2,8.4),H('3b2a2c'),.6,sway=1);k.rbox((0,-1,6),(29,.6,5.4),H('ff9a3c'),.4,emit=.8);k.tube([(-15,-.8,11.2),(-15,-2.4,11.2),(15,-2.4,11.2),(15,-.8,11.2)],.5,STEEL,8,sway=1)
for i in range(5):k.lathe([(1.1,0),(1,1.2),(0,1.3)],TOM,12,M=Matrix.Translation((-16+i*8,-.2,12.9))@Matrix.Rotation(math.pi/2,4,'X'),sway=.7)
for s in(-1,1):k.lathe([(7,14),(7,14.7),(5.4,14.7),(5.4,14.2),(0,14.2)],INK,18,c=(s*11,13,0));k.lathe([(4.6,14.4),(4.6,14.9),(4.1,14.9)],H('49b7ff'),16,c=(s*11,13,0),emit=1)
k.done()
k=P('Chair',.5);CR=H('e8483a')   # assento a 17 de altura; vao livre embaixo; pernas nos 4 cantos ficam de fora (peca ChairLeg)
k.rbox((0,0,17),(66,52,3.4),grad(mul(CR,.75),CR),1.4,sway=.4);k.rbox((0,0,19.2),(58,45,2.6),lambda v,t:CREAM if (int((v.x+100)/7)+int((v.y+100)/7))%2 else mul(CREAM,.93),1.2)
for s in(-1,1):k.rbox((s*29,24,42),(5,4,50),grad(mul(CR,.8),CR),1.2,(-.07,0,0),sway=.4)
for i in range(3):k.rbox((0,24.4+i*.9,36+i*12.5),(58,2.4,8),grad(mul(CR,.85),CR),1,(-.07,0,0),sway=.4)
k.done()
k=P('ChairLeg',.4);k.rbox((0,0,8),(4.4,4.4,16.5),grad(mul(CR,.65),CR),.8,sway=.4);k.rbox((0,0,.7),(5.2,5.2,1.4),INK,.4);k.done()
k=P('Table',.5)      # tampo 104 x 92 x 1.5, topo em z=0
k.rbox((0,0,-.8),(104,92,1.5),lambda v,t:mix(WOOD,WOODL,.5+.5*noise.noise(Vector((v.x*.02,v.y*.3,0)))),.5,sway=.3);k.rbox((0,0,-2.6),(96,84,2.4),WOODD,.3)
for sx in(-1,1):
    for sy in(-1,1):k.lathe([(1.8,-10.9),(2.2,-10.4),(1.7,-9),(2.6,-6),(3.4,-4),(3.4,-2)],grad(WOODD,WOOD),14,c=(sx*45,sy*39,0),sway=.3)
k.done()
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
        k.blob((0,-2.2,-1),(7,1,5.8),ORANGE,2,0);[k.add([(s*2,-2.4,3.6),(s*6.6,-2.4,2.6),(s*5.2,-2.4,8)],[(0,1,2)],ORANGE) for s in(-1,1)];eyes(k,(0,-3,0),2.6,1.5,(0,-.2),lid=ORANGE);k.blob((0,-3.3,-2.6),(.8,.4,.5),PINK,1,0);text(k,'O CHEFE',3,(0,-2.4,-8.4),INK,.2,width=15)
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
k.add([(-120,30,-60),(120,30,-60),(120,30,60),(-120,30,60)],[(0,1,2,3)],lambda v,t:mix(H('fff3c4'),H('9fdcf5'),t),emit=1);k.blob((38,28,24),(11,.6,11),H('fffbe0'),2,0,emit=1)
hill(26,-6,6,.45,H('a9d99a'),0);hill(22,-17,5,.6,H('7cc474'),2)
for x,z,r in((-62,-6,12),(-46,-10,9),(66,-8,13),(84,-12,9)):k.blob((x,18,z),(r,1,r),H('5aaa5e'),2,.12,emit=1)
for i in range(3):
    x=-34+i*34
    for j in range(4):k.blob((x+(j-1.5)*6,27,30+(j%2)*2+i*2),(6,.5,3.6),WHITE,1,.05,emit=1)
k.done()
# ---------- livros, lapis, blocos ----------
def book(n,c,t):
    k=P(n,.4);k.rbox((0,0,2),(22,15,4),lambda v,q:c,.35,sway=.4);k.rbox((0,-.5,2),(21.2,15,3),CREAM,.05);k.rbox((0,7.3,2),(22,.9,4.1),mul(c,.85),.4,sway=.4);text(k,t,2.4,(0,0,0),CREAM,.15,Matrix.Translation((0,7.85,2))@Matrix.Rotation(math.pi,4,'Z'),width=17);k.done()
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
text(k,'COZINHA GIGANTE',3.4,(0,-1.1,10.4),CREAM,.35,width=25);k.done()
for n,t,c in(('Sign_Pia','PIA',SKYB),('Sign_Atalho','ATALHO',GREEN),('Sign_Torradeira','TORRADEIRA',TOM)):
    k=P(n,.35);w=4+len(t)*2.9;[k.tube([(s*(w/2-1.6),.3,-3),(s*(w/2-1.6),.3,3)],.45,WOODL,7) for s in(-1,1)];k.rbox((0,0,5.2),(w,1,5.4),c,.6,sway=.4);k.rbox((0,-.4,5.2),(w-1.2,.6,4.2),mul(c,.82),.3);text(k,t,3.8,(0,-.85,5.2),CREAM,.4,width=w-2.4);k.done()
# ---------- bichos ----------
OR,ORD,ORL=H('f59a3c'),H('c4601e'),H('ffe3b8')
def stripes(v,t):
    c=mix(ORD,OR,.35+.65*t);return ORD if math.sin(v.z*.62+math.sin(v.x*.3)*.8)>.72 and v.y>-6 else c
k=P('CatBody',.5)     # sentado; altura do pescoco ~34
k.lathe([(0,0),(14,0),(17,4),(16.6,11),(13,20),(9.6,28),(8.6,34),(6,37),(0,38)],stripes,26);k.blob((0,-8.2,17),(8.4,6.4,13.5),ORL,3,.03)
for s in(-1,1):
    k.blob((s*13.4,-1,7),(7,11.5,8.4),stripes,3,.02);k.tube([(s*5.6,-8.4,21),(s*5.8,-12.4,10),(s*5.8,-13,2)],[4,3.4,3.2],lambda v,t:mix(ORL,OR,t*2.2),12);k.blob((s*5.8,-15,2),(4,4.8,2.6),ORL,2,0);k.blob((s*13,-12.5,2.2),(4.4,5,2.6),ORL,2,0)
k.lathe([(8.9,31),(9.4,32.4),(8.9,33.8)],TOM,22,sway=.4);k.blob((0,-9.8,30.6),(2.4,1.7,2.4),MUS,2,0,sway=1);k.done()
k=P('CatHead',.45,False)
k.blob((0,0,9),(14.4,11.6,11.6),stripes,3,.02)
for s in(-1,1):
    k.blob((s*4.3,-9.4,5.2),(5.2,4,3.9),ORL,2,0);k.add([(s*3.6,-1,18.4),(s*13,-1,14),(s*12.4,2,26),(s*8,5,17)],[(0,1,2),(1,3,2),(3,0,2)],OR);k.add([(s*5.4,-1.6,18.4),(s*11.6,-1.6,15.4),(s*11.6,.8,23.6)],[(0,1,2)],PINK)
    for j in(-1,0,1):k.tube([(s*8,-11.4,5.6+j),(s*20,-13,6+j*3.2)],[.2,.06],WHITE,4)
    k.blob((s*10,-6.2,5),(3.4,3.4,2.6),OR,2,0)
k.blob((0,-13,7.4),(1.9,1.2,1.3),PINK,2,0,sway=.8);smile(k,(-2.2,-13,4.4),2.1,1.7,.34,ORD);smile(k,(2.2,-13,4.4),2.1,1.7,.34,ORD);k.blob((0,-12,2.4),(2,1.2,1.8),H('e85a6a'),2,0)
for s in(-1,1):k.blob((s*5.8,-9.6,11.8),(4.5,2.6,4.6),H('eaf6a8'),3,0,sway=.8);k.rbox((s*5.8,-10,17.2),(7,2.2,1.4),ORD,.6,(0,s*.16,0))
k.done()
k=P('CatPupil',.1,False)
for s in(-1,1):k.blob((s*5.8,-11.9,11.7),(1.9,.8,3.2),INK,2,0,sway=1);k.blob((s*5.8+.8,-12.6,13.2),(.7,.3,.8),WHITE,1,0,emit=1)
k.done()
k=P('CatTail',.3,False);k.tube([(0,0,0),(6,2,.6),(13,1,2),(18,-3,5.5),(18.6,-4.4,10),(16,-3.4,13)],[3.4,3.2,3,2.8,2.6,1.2],lambda v,t:ORD if math.sin(v.x*.9+v.z*.8)>.4 else OR,11);k.done()
k=P('CatBowl');k.lathe([(9,0),(9.6,.5),(7.4,5),(7,5),(7,3.6),(0,3.4)],lambda v,t:SKYB if v.z<4.9 and v.x**2+v.y**2>50 else WHITE,24,sway=.9)
for i in range(14):q=i*2.4;r=i**.5*1.55;k.blob((math.cos(q)*r,math.sin(q)*r,4),(1.1,1.1,.9),BROWN,1,.05)
text(k,'CHEFE',2.6,(0,-9,2.4),WHITE,.8,width=9);k.done()
k=P('Yarn');k.blob((0,0,5),5,H('e85a9a'),3,0)
for i in range(9):
    A=Matrix.Translation((0,0,5))@Matrix.Rotation(i*.7,4,'Z')@Matrix.Rotation(i*1.1,4,'X');k.tube([(5*math.cos(q),5*math.sin(q),(i%3-1)*1.1) for q in[2*math.pi*j/16 for j in range(17)]],.34,H('ff8fc0') if i%2 else H('c43a7a'),4,cap=False,M=A)
k.tube([(4,0,.5),(9,2,.35),(12,-2,.35),(17,1,.35),(20,-1,.35)],.34,H('ff8fc0'),5);k.done()
GY,GYD=H('a9a4b8'),H('6d687e')
k=P('Mouse',.4);k.blob((0,0,2.7),(2.3,2,2.9),grad(GYD,GY),3,.02);k.blob((0,-1.4,2.3),(1.4,1.2,1.9),CREAM,2,0);k.blob((0,-.5,6.2),(2,2.1,1.8),GY,3,0);k.blob((0,-2.6,5.8),(.9,1.1,.8),CREAM,2,0);k.blob((0,-3.7,6),(.42,.35,.35),PINK,1,0)
for s in(-1,1):k.blob((s*1.9,.2,8),(1.5,.4,1.5),GY,2,0);k.blob((s*1.9,-.15,8),(1,.35,1),PINK,2,0);k.blob((s*1.1,-.9,.5),(.9,1.5,.5),PINK,1,0)
eyes(k,(0,-2.1,6.9),.8,.6,(0,0));k.tube([(-1.9,-.6,3.8),(-3.2,-1,4.4),(-3.6,-1,6)],.32,GY,6)
k.tube([(0,1.8,1),(1.4,3.4,.6),(3.8,3.2,1),(5,2,2.4)],[.35,.3,.22,.1],PINK,6);k.done()
k=P('MouseFlag',.2,False);k.tube([(0,0,-1.4),(0,0,7)],.2,WOODD,5)     # bandeira quadriculada (balanca)
for i in range(4):
    for j in range(3):x=.2+i*1.5;k.add([(x,.25*math.sin(i),7-j*1.4),(x+1.5,.25*math.sin(i+1),7-j*1.4),(x+1.5,.25*math.sin(i+1),5.6-j*1.4),(x,.25*math.sin(i),5.6-j*1.4)],[(0,1,2,3)],INK if (i+j)%2 else WHITE)
k.done()
k=P('MouseHole',.3,False);pr=[(-5,0),(-5,5.4),(-3.6,8.6),(0,10),(3.6,8.6),(5,5.4),(5,0)];k.add([(x,-.1,z) for x,z in pr],[tuple(range(7))],H('1c1420'));k.tube([(x,-.3,z) for x,z in pr],.7,WOODL,7);k.rbox((0,-.5,12.6),(9,.6,3),WOODL,.3);text(k,'BOX 1',2,(0,-.95,12.6),TOMD,.2,width=7);k.done()
# talher solto e formigas em fila com uma migalha
k=P('Spoon',.4);k.blob((0,-11,.9),(3.2,5,.8),STEEL,3,0,sway=1);k.tube([(0,-6.6,1.1),(0,2,1.6),(0,13,.7)],[.7,.6,1],STEEL,8,sway=1);k.done()
k=P('Ants',.3)
for i in range(6):
    x=i*3.1
    for d,r in((-.8,.55),(0,.42),(.8,.5)):k.blob((x+d,0,.8),(r,r*.8,r*.8),H('5a2424'),1,0,sway=.5)
    for s in(-1,1):
        for d in(-.4,0,.4):k.tube([(x+d,0,.8),(x+d*2,s*.9,.9),(x+d*2.4,s*1.2,0)],.07,INK,3)
k.blob((3.1,0,2.2),(1.9,1.4,1.1),CRUST,1,.15);k.blob((12.4,0,2),(1.4,1.2,.9),PINK,1,.1);k.done()
finish('CZ_',OUT,BL,PREV if PREV!='-' else '',[['Toaster','Toast','ToastPlain','Tap','Duck','Sponge','Soap','Dishes','Mug','Kettle','Pan','Pot','KnifeBlock','CuttingBoard'],['Egg_A','Egg_B','Egg_C','Egg_D','EggBox','Salt','Pepper','Cereal_A','Cereal_B','Milk','Cake','Cookie','Cupcake','Banana','Apple','Sugar','Cactus','Jar_A'],['CatBody','CatHead','CatPupil','CatTail','CatBowl','Yarn','Mouse','MouseFlag','MouseHole','Spoon','Ants','StartArch','Sign_Atalho','Arrow','Book_B','Pencil_A','Block_A','Can_A'],['Fridge','Stove','Chair','Table','Window','Curtain','Garden','Lamp','Clock','Frame_A','Frame_B','Napkin','Cabinet','Drawers','UpperCabinet']],'Kit da Cozinha Gigante (Gasoline), gerado por ArtSource/Cozinha/kit.py')
