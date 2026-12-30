# Kit de Sao Paulo. Uso: blender --background --python saopaulo.py -- <saida.fbx> <saida.blend> <pasta das previas ou ->
# Predios: frente = -Y, pe no chao, 20 m de frente x 16 m de fundo. uv.x = brilho, uv.y = luz propria.
import sys,os
sys.path.insert(0,os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','Comum'))
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from novolib import *
OUT,BL,PREV=[os.path.abspath(a) if a!='-' else a for a in sys.argv[-3:]]
GLASS,GLASSD,CONC,CONCD,WHITE,INK,WOOD,GREEN,GREEND,YEL,RED,ORANGE,STEEL,RUB=map(H,'7fb0cc 4a6a84 c9c2b4 8d877c f4efe3 26252c 7a5638 6f9f4a 4c7a3a f5c02e d8402c ef7d2d a9adb2 2b2830'.split())
mats(CASCA,'7a5638','a08a68');mats(TELHA,'b5603c')
def P(n,ao=.6,g=True,tx=0):
    k=K('SP_'+n,g,ao,tx);k.seg=1;return k
def q4(k,x0,x1,z0,z1,y,col,**kw):k.add([(x0,y,z0),(x1,y,z0),(x1,y,z1),(x0,y,z1)],[(0,1,2,3)],col,**kw)
SIDES=[(0,1),(math.pi/2,0),(math.pi,1),(-math.pi/2,0)]
def each(w,d):
    """Matriz e largura de cada fachada: x ao longo dela, y=0 na parede, -y para fora."""
    for a,f in SIDES:yield Matrix.Rotation(a,4,'Z')@Matrix.Translation((0,-(d if f else w)/2,0)),(w if f else d)/2,a
def paredes(k,w,d,zs,f,cols=2,**kw):
    """Caixa sem fundo, dividida em faixas: a luz assada por vertice precisa de pontos longe do chao e do beiral."""
    for a,s in SIDES:
        M=Matrix.Rotation(a,4,'Z')@Matrix.Translation((0,-(d if s else w)/2,0));hw=(w if s else d)/2;us=[-hw]+[-hw+.5+(hw*2-1)*i/cols for i in range(cols+1)]+[hw]
        vs=[(u,0,z) for z in zs for u in us];n=len(us);k.add(vs,[(j*n+i,j*n+i+1,(j+1)*n+i+1,(j+1)*n+i) for j in range(len(zs)-1) for i in range(n-1)],f,M,**kw)
    k.add([(-w/2,-d/2,zs[-1]),(w/2,-d/2,zs[-1]),(w/2,d/2,zs[-1]),(-w/2,d/2,zs[-1])],[(0,1,2,3)],f,**kw)
def body(k,w,d,h,c,z0=0):paredes(k,w,d,[z0,z0+1.2,z0+h*.5,z0+h-1.5,z0+h],lambda v,t:mix(mul(c,.92),mul(c,1.04),t))
def topo(k,w,d,h,c,seed):
    """Laje: platibanda, casa de maquinas, caixa d'agua e antena."""
    r=random.Random(seed)
    for M,hw,_ in each(w,d):k.rbox((0,-.12,h+.45),(hw*2+.3,.5,.9),mul(c,1.05),.08,M=M)
    k.rbox((r.uniform(-3,3),r.uniform(-1,3),h+2),(6,5,4),mul(c,.86),.15)
    if seed%2:k.lathe([(0,0),(1.7,0),(1.7,2.6),(1.2,3.1),(0,3.2)],H('5f86b8'),10,c=(w*.28,-d*.2,h+.2))
    else:k.tube([(w*.3,d*.2,h),(w*.3,d*.2,h+9)],[.2,.08],STEEL,5)
def loja(k,w,d,cols,seed,z=4.6):
    """Terreo de comercio: vitrine acesa, toldo e testeira colorida."""
    r=random.Random(seed)
    for M,hw,a in each(w,d):
        n=max(1,int(hw*2/6));s=hw*2/n
        for i in range(n):
            x=-hw+s*(i+.5);c=cols[(i+seed)%len(cols)];q4(k,x-s*.40,x+s*.40,.4,3.1,-.06,H('ffe3a8') if r.random()<.7 else GLASSD,M=M,emit=.35)
            k.rbox((x,-.25,3.95),(s*.9,.55,1.1),c,.08,M=M,emit=.12)
            if (i+seed)%2==0:k.add([(x-s*.42,-.1,3.4),(x+s*.42,-.1,3.4),(x+s*.42,-1.9,2.7),(x-s*.42,-1.9,2.7),(x+s*.42,-1.9,2.35),(x-s*.42,-1.9,2.35)],[(0,1,2,3),(3,2,4,5)],mix(c,WHITE,.35),M=M)
def apto(n,c,tr,h,seed):
    k=P(n,tx=REBOCO);k.seg=1;w,d=20,16;body(k,w,d,h,c);loja(k,w,d,[RED,YEL,H('2f8f86'),H('3f6fb0')],seed);f=3.6
    for M,hw,a in each(w,d):
        back=abs(a)>3;front=abs(a)<.1 or back;m=4 if front else 3;s=hw*2/m;z=6.2
        while z<h-2.4:
            for i in range(m):
                x=-hw+s*(i+.5);bal=front and i in(1,2)
                if back:q4(k,x-1.05,x+1.05,z,z+1.75,-.05,GLASSD,M=M,sway=.7);continue
                if bal:
                    q4(k,x-1.7,x+1.7,z-.5,z+2,-.05,GLASS,M=M,sway=.7);k.rbox((x,-.85,z-.62),(4.1,1.7,.28),tr,0,M=M);k.rbox((x,-1.62,z+.05),(4.1,.14,1.15),mix(tr,GLASS,.35),0,M=M,sway=.3)
                else:
                    q4(k,x-1.05,x+1.05,z,z+1.75,-.05,GLASSD,M=M,sway=.7);front and z<24 and k.rbox((x,-.12,z-.14),(2.5,.34,.2),tr,0,M=M)
                    if (i*7+int(z)+seed)%5==0 and z<30:k.rbox((x+.2,-.4,z-.75),(1.2,.7,.75),WHITE,.06,M=M)
            z+=f
    topo(k,w,d,h,c,seed);k.done()
def vidro(n,c,fr,h,seed):
    k=P(n,.45);w,d=20,16;paredes(k,w,d,[0,1.5,h*.5,h-1.5,h],lambda v,t:mix(mul(c,.85),mul(c,1.15),t),sway=.95);f=4
    for M,hw,a in each(w,d):
        m=6 if hw>9 else 5
        for i in range(m+1):x=-hw+.35+(hw*2-.7)*i/m;k.rbox((x,-.16,h/2+2.5),(.34,.5,h-5),fr,0,M=M)
        z=9.
        while z<h-1:q4(k,-hw,hw,z,z+.6,-.06,mul(fr,.92),M=M);z+=f*2
        k.rbox((0,-.4,5),(hw*2+.8,1.2,.9),fr,.1,M=M);q4(k,-hw+1,hw-1,.3,4.3,-.07,H('ffe9bf'),M=M,emit=.3)
    k.rbox((0,0,h+1.4),(w*.7,d*.7,2.8),fr,.2);k.tube([(4,2,h+2),(4,2,h+15)],[.35,.1],RED if seed%2 else WHITE,6);k.done()
def deco(n,c,tr,h,seed):
    """Predio antigo do Centro: escalonado, pilastras e janelas em pe."""
    k=P(n,tx=CANTARIA);k.seg=1;w,d=20,16;z0=0;lv=[(w,d,h*.62),(w*.78,d*.78,h*.22),(w*.52,d*.52,h*.16)]
    for li,(a,b,hh) in enumerate(lv):
        body(k,a,b,hh,c,z0)
        for M,hw,_ in each(a,b):
            m=max(2,round(hw*2/3.4));s=hw*2/m
            for i in range(0,m+1,1 if abs(_)<.1 else m):k.rbox((-hw+s*i,-.14,z0+hh/2+(2.4 if li==0 else 0)),(.5,.42,hh-(5 if li==0 else .3)),mul(c,1.05),0,M=M)
            for i in range(m):
                x=-hw+s*(i+.5);z=z0+(6 if li==0 else 1.2)
                while z<z0+hh-2:q4(k,x-.75,x+.75,z,z+2.1,-.05,GLASSD,M=M,sway=.6);z+=3.6
            k.rbox((0,-.3,z0+hh-.2),(hw*2+.7,.8,.7),tr,.1,M=M)
        z0+=hh
    loja(k,w,d,[H('7b5ea7'),RED,YEL,H('2f8f86')],seed);k.lathe([(0,0),(2.2,0),(2,1.4),(.5,3),(.2,7),(0,7.2)],tr,10,c=(0,0,z0));k.done()
def sobrado(n,cs,seed):
    """Fileira de sobrados coloridos com comercio embaixo: 24 m de frente."""
    k=P(n,tx=REBOCO);r=random.Random(seed)
    for i,c in enumerate(cs):
        w=24/len(cs);x=-12+w*(i+.5);h=r.uniform(8,11.5);k.add([(x+a*w/2,y,z) for y in(-5.5,5.5) for z in(0,1,h-1.4,h) for a in(-1,-.8,.8,1)],[(o+j*4+i,o+j*4+i+1,o+j*4+i+5,o+j*4+i+4)[::e] for o,e in((0,1),(16,-1)) for j in range(3) for i in range(3)],c);[k.add([(x+a*w/2,-5.5,0),(x+a*w/2,5.5,0),(x+a*w/2,5.5,h),(x+a*w/2,-5.5,h)],[(0,1,2,3)[::a]],c) for a in((-1,) if i==0 else (1,) if i==len(cs)-1 else ())]
        q4(k,x-w*.38,x+w*.38,.3,2.9,-5.56,H('ffdca0') if i%2 else mul(c,.45),emit=.3 if i%2 else 0);k.rbox((x,-5.75,3.6),(w*.88,.6,1),mix(cs[(i+1)%len(cs)],WHITE,.2),.08)
        for s in(-1,1):
            q4(k,x+s*w*.22-.7,x+s*w*.22+.7,5.2,7.4,-5.56,GLASSD,sway=.6);k.rbox((x+s*w*.22,-5.62,5.0),(1.8,.3,.22),WHITE,.03);k.rbox((x+s*w*.22,-5.62,7.5),(1.8,.3,.22),WHITE,.03)
        k.rbox((x,-5.5,h),(w,.7,.6),mix(c,WHITE,.5),.08)
        for y in(-1,1):k.add([(x-w/2,y*5.2,h),(x+w/2,y*5.2,h),(x+w/2,0,h+2),(x-w/2,0,h+2)],[(0,1,2,3)],H('b5603c'))
        k.add([(x-w/2,-5.2,h),(x-w/2,5.2,h),(x-w/2,0,h+2)],[(0,1,2)],c);k.add([(x+w/2,-5.2,h),(x+w/2,5.2,h),(x+w/2,0,h+2)],[(0,1,2)],c)
        if i%2==0:k.lathe([(0,0),(1.1,0),(1.1,1.7),(.8,2),(0,2.1)],H('4f7fc0'),9,c=(x,2.5,h+1.2))
    k.done()
for i,(c,t,h) in enumerate([('d9c6a4','f3ead6',46),('c98f6e','f1e3cf',38),('b9bfc2','f4f1ea',56),('8fa79a','ece6d6',42)]):apto('Apto_'+'ABCD'[i],H(c),H(t),h,i+1)
for i,(c,t,h) in enumerate([('4f86a8','dfe3e4',62),('3f6f78','c9b27e',74),('6a7f9c','3a4452',54)]):vidro('Vidro_'+'ABC'[i],H(c),H(t),h,i+1)
for i,(c,t,h) in enumerate([('e3d3b2','b99a63',48),('cdb7a0','8f6f58',40),('d8d6cc','8b8f94',58)]):deco('Deco_'+'ABC'[i],H(c),H(t),h,i+1)
sobrado('Sobrado_A',[H(c) for c in('e8a23c','4f9aa8','d9664a','ecd9a8')],3);sobrado('Sobrado_B',[H(c) for c in('8bb174','e07a8b','f0d080','6b83b5')],5)
# ---------- rua ----------
def ipe(n,cols,seed):
    k=P(n,.5,tx=FOLHA);r=random.Random(seed);k.tube([(0,0,0),(.15,0,1.6),(-.1,.1,3.4),(.1,0,5)],[.5,.36,.32,.25],WOOD,7)
    for i in range(3):q=i*2.1+seed;k.tube([(0,0,3.2),(math.cos(q)*1.3,math.sin(q)*1.3,4.8)],[.22,.12],WOOD,5)
    for i,(x,y,z,s) in enumerate([(0,0,6.6,2.5),(1.8,.5,5.6,1.8),(-1.7,.7,5.8,1.9),(.2,-1.7,5.5,1.7),(-.3,1.7,5.9,1.6)]):
        c=cols[i%len(cols)];k.blob((x,y,z),(s,s,s*.78),lambda v,t,c=c:mix(mul(c,.72),mul(c,1.1),t),2,.16,1.1)
    k.done()
ipe('Ipe_Amarelo',[H('f6c21f'),H('ffd84a')],1);ipe('Ipe_Rosa',[H('e36fae'),H('f39ac6')],2);ipe('Arvore',[H('5f9a45'),H('78b052')],3)
k=P('Palmeira',.45);k.tube([(0,0,0),(.2,0,5),(0,0,11)],[.5,.36,.3],H('a08a68'),8)
for i in range(9):
    q=i*.698;c,s=math.cos(q),math.sin(q);k.leaf([(0,0,11),(c*2,s*2,12.3),(c*4,s*4,11.8),(c*5.4,s*5.4,9.8)],[.25,.85,.8,.1],H('5d9a44') if i%2 else H('77b04f'),.4)
k.done()
k=P('Poste',.4);k.tube([(0,0,0),(0,0,8),(0,-.6,9),(0,-2.6,9.4)],[.2,.13,.11,.09],H('4a4f58'),6);k.rbox((0,-2.9,9.35),(.7,1.5,.25),H('4a4f58'),.06);q4(k,-.28,.28,9.1,9.2,-2.9,H('fff0c0'),emit=1);k.rbox((0,0,.3),(.7,.7,.6),CONCD,.08);k.done()
def onibus(n,c,c2):
    k=P(n,.5);k.seg=2;k.rbox((0,0,2),(2.9,12.4,3),lambda v,t:mix(c2,c,(t-.2)/.12),.35,sway=.45);k.rbox((0,0,2.6),(2.98,11.6,1.2),GLASSD,.12,sway=.9);k.rbox((0,-6.05,2.5),(2.5,.5,1.7),GLASSD,.15,sway=.9);k.rbox((0,-6.2,3.35),(1.9,.24,.5),INK,.05);q4(k,-.8,.8,3.18,3.52,-6.35,H('ffb22e'),emit=1)
    for y in(-4,3.6):
        for s in(-1,1):k.lathe([(0,.1),(.3,.2),(.36,.05),(.62,.12),(.62,-.4)],RUB,12,M=Matrix.Translation((s*1.38,y,.62))@Matrix.Rotation(s*math.pi/2,4,'Y'))
    for s in(-1,1):k.rbox((s*.95,-6.24,1),(.5,.2,.35),WHITE,.06,emit=.6)
    k.done()
onibus('Onibus_A',H('d8402c'),WHITE);onibus('Onibus_B',H('2f7fc0'),WHITE)
def carro(n,c,taxi=0):
    k=P(n,.5);k.seg=2;k.rbox((0,0,.85),(1.95,4.5,.9),c,.28,sway=.6);k.rbox((0,.25,1.55),(1.7,2.5,.85),GLASSD,.3,taper=.8,sway=.95);k.rbox((0,.25,1.98),(1.35,1.7,.12),c,.05,sway=.6)
    for y in(-1.4,1.4):
        for s in(-1,1):k.lathe([(0,.1),(.16,.16),(.2,.03),(.38,.1),(.38,-.3)],RUB,10,M=Matrix.Translation((s*.93,y,.4))@Matrix.Rotation(s*math.pi/2,4,'Y'))
    for s in(-1,1):k.rbox((s*.65,-2.24,.95),(.4,.12,.22),WHITE,.04,emit=.6);k.rbox((s*.65,2.24,.95),(.4,.12,.22),RED,.04,emit=.4)
    if taxi:k.rbox((0,.25,2.16),(.7,.35,.26),YEL,.05,emit=.5)
    k.done()
carro('Carro_A',H('d9d9d6'));carro('Carro_B',H('c23b32'));carro('Carro_C',H('3b5f8c'));carro('Taxi',H('f3f1ea'),1)
k=P('Orelhao',.5);k.seg=2;k.tube([(0,.35,0),(0,.35,2.1)],.1,STEEL,6);k.lathe([(.95,0),(1.0,.5),(.85,1.05),(.5,1.4),(0,1.5)],ORANGE,16,c=(0,0,1.45),a0=math.radians(-20),a1=math.radians(200),sway=.5);k.rbox((0,.45,1.9),(.5,.3,.7),H('3a62a8'),.06);k.done()
k=P('Banca',.55);k.rbox((0,0,1.5),(5,2.6,3),H('3f7f5a'),.12);q4(k,-2.2,2.2,.9,2.5,-1.36,H('ffe9b8'),emit=.35);k.rbox((0,-.5,3.1),(5.6,3.8,.25),H('2f6246'),.06)
for i in range(9):k.rbox((-2+i*.5,-1.4,1.7+(i%2)*.45),(.4,.06,.55),[RED,YEL,WHITE,H('3f6fb0')][i%4],.01)
k.rbox((0,-2.42,3.12),(5.2,.1,.5),YEL,.02);k.done()
k=P('Ponto',.5);[k.tube([(x,.7,0),(x,.7,2.8)],.08,INK,5) for x in(-2.4,2.4)];k.rbox((0,0,2.9),(5.6,2.2,.16),INK,.05);q4(k,-2.3,2.3,.7,2.6,.7,H('9cc6d8'),sway=.9);k.rbox((0,.35,.75),(4,.5,.14),RED,.04);k.done()
k=P('Semaforo',.45);k.tube([(0,0,0),(0,0,6.4),(0,-.5,7),(0,-5.6,7.2)],[.18,.14,.12,.1],INK,6);k.rbox((0,-5.4,6.3),(.85,.5,2.3),INK,.12)
for i,c in enumerate(('ff4a3d','ffc42e','4fe07a')):k.blob((-.0,-5.7,7.05-i*.72),(.27,.12,.27),H(c),1,0,emit=1)
k.done()
k=P('Cavalete',.5);[k.tube([(s*1.3,y,0),(s*1.3,0,1.3)],.07,WHITE,4) for s in(-1,1) for y in(-.4,.4)]
for i in range(6):k.rbox((-1.5+i*.6,-.08,1.05),(.6,.1,.42),RED if i%2 else WHITE,.01)
k.done()
k=P('Cone',.5);k.rbox((0,0,.06),(.8,.8,.12),INK,.03);k.lathe([(.32,.1),(.06,1.05),(0,1.07)],lambda v,t:WHITE if .4<t<.62 else ORANGE,10);k.done()
# Capivara: corpo, cabeca e pata separados (a pata se repete nas quatro juntas). Frente = -Y. Pele esculpida: elipsoides fundidos.
PELO,PE2,FOC=H('9c6a3e'),H('c2925c'),H('6b4529')
def pelo(v,t):
    c=mix(PE2,PELO,(v.z-.55)/.75);return mix(c,mul(PELO,.82),max(0,(v.z-1.55)/.5)) if v.z<3 else c
k=P('Capivara',.45,True,GRAMA);k.livre=True
escultura(k,[((0,.95,1.22),(.70,.70,.74)),((0,.35,1.24),(.80,.95,.80)),((0,-.35,1.26),(.72,.85,.76)),((0,-.95,1.42),(.54,.62,.66),(.5,0,0)),((.42,1.0,.92),(.36,.52,.52)),((-.42,1.0,.92),(.36,.52,.52)),((.40,-.72,.95),(.30,.42,.50)),((-.40,-.72,.95),(.30,.42,.50)),((0,-1.35,1.74),(.42,.45,.46))],pelo,1000,.075);k.done()
k=P('CapivaraCabeca',.4,False,GRAMA);k.livre=True      # junta em (0,-1.3,1.75)
cab=lambda v,t:mix(mix(PELO,PE2,max(0,(-.1-v.z)*2.2)),FOC,max(0,min(1,(-v.y-1.02)*3.2))*(.55 if v.z<-.18 else 1))
escultura(k,[((0,-.10,.10),(.42,.52,.42)),((0,-.48,.16),(.40,.48,.36)),((0,-.92,.12),(.33,.42,.30)),((0,-1.12,.20),(.31,.27,.23)),((0,-1.12,-.02),(.30,.26,.24)),((0,-.70,-.10),(.32,.50,.24)),((.20,-1.05,.05),(.17,.26,.26)),((-.20,-1.05,.05),(.17,.26,.26))],cab,760,.05)
for e in(-1,1):
    k.blob((e*.345,-.44,.36),(.10,.13,.125),(.07,.05,.05),2,0,sway=.9,tex=0);k.blob((e*.415,-.50,.42),(.028,.034,.036),(1,1,1),1,0,emit=1);k.blob((e*.335,-.42,.455),(.125,.17,.06),mul(PELO,.86),2,0)
    k.blob((e*.30,-.02,.50),(.075,.115,.15),mul(PELO,.72),2,.04);k.blob((e*.325,-.075,.50),(.045,.07,.10),H('d79a86'),1,0,tex=0)
    k.blob((e*.125,-1.375,.22),(.055,.035,.042),(.08,.05,.05),1,0,sway=.5,tex=0)
k.tube([(-.22,-1.26,-.075),(-.12,-1.345,-.12),(0,-1.362,-.09),(.12,-1.345,-.12),(.22,-1.26,-.075)],.022,(.12,.07,.06),5,tex=0)
for e in(-1,1):k.rbox((e*.042,-1.36,-.135),(.075,.04,.085),(.98,.94,.82),.012,tex=0)
k.done()
k=P('CapivaraPata',.35,False,GRAMA);k.livre=True       # junta no quadril
escultura(k,[((0,0,-.05),(.21,.25,.30)),((0,.02,-.38),(.145,.17,.28)),((0,-.03,-.66),(.165,.23,.11))],lambda v,t:mix(FOC,PELO,(v.z+.66)*1.9),170,.05)
for e in(-1,0,1):k.blob((e*.10,-.24,-.70),(.055,.10,.055),(.16,.10,.09),1,0,tex=0)
k.done()
# uma so malha para as que ficam de folga: deitada, olhos quase fechados
k=P('CapivaraDeitada',.5,True,GRAMA);k.livre=True
escultura(k,[((0,.75,.55),(.78,.78,.62)),((0,.1,.60),(.80,1.0,.64)),((0,-.6,.62),(.66,.72,.62)),((0,-1.15,.95),(.42,.52,.48)),((0,-1.6,1.10),(.40,.50,.37)),((0,-2.05,1.05),(.31,.38,.28)),((0,-2.2,1.0),(.29,.26,.25)),((.55,.9,.25),(.30,.62,.25)),((-.55,.9,.25),(.30,.62,.25)),((.36,-1.15,.16),(.17,.50,.15)),((-.36,-1.15,.16),(.17,.50,.15))],lambda v,t:mix(mix(PE2,PELO,v.z/.8),FOC,max(0,min(1,(-v.y-2.1)*3))),780,.075)
for e in(-1,1):k.blob((e*.36,-1.62,1.30),(.05,.13,.035),(.09,.06,.06),1,0,tex=0);k.blob((e*.29,-1.12,1.46),(.075,.115,.14),mul(PELO,.72),1,.04)
k.done()
k=P('Laranja',.4,False);k.blob((0,0,0),.4,ORANGE,2,.03,sway=.4);k.leaf([(0,0,.36),(.2,0,.5),(.42,0,.46)],[.05,.14,.02],GREEN);k.done()
# silhueta para a placa (placa.py): triangulos da capivara vistos de lado
import json
def lado(n,dy=0,dz=0):
    m=bpy.data.objects['SP_'+n].data;return [[(m.vertices[i].co.y+dy,m.vertices[i].co.z+dz) for i in p.vertices] for p in m.polygons]
json.dump(lado('Capivara')+lado('CapivaraCabeca',-1.3,1.75)+sum((lado('CapivaraPata',y,.78) for y in(-1.0,-.55,.75,1.2)),[]),open(os.path.join(os.path.dirname(OUT),'capivara_lado.json'),'w'))
finish('SP_',OUT,BL,PREV,[['Apto_A','Apto_B','Apto_C','Apto_D','Vidro_A','Vidro_B','Vidro_C','Deco_A','Deco_B','Deco_C','Sobrado_A','Sobrado_B'],['Ipe_Amarelo','Ipe_Rosa','Palmeira','Onibus_A','Carro_B','Taxi','Orelhao','Banca','Semaforo','Capivara','CapivaraCabeca','CapivaraDeitada']],'Kit de Sao Paulo: ArtSource/NovosMapas/saopaulo.py')
