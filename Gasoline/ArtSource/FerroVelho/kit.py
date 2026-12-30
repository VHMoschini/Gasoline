# Kit do Ferro-Velho em 8. Uso: blender --background --python kit.py -- <saida.fbx> <saida.blend> <pasta das previas ou ->
# uv.x = brilho (metal, vidro, tinta), uv.y = luz propria. Escala: carro de 8,4 m, igual aos da corrida.
import sys,os
sys.path.insert(0,os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','Comum'))
from kitlib import *
OUT,BL,PREV=[os.path.abspath(a) if a!='-' else a for a in sys.argv[-3:]]
RED,BLUE,YEL,CREAM,GREEN,TEAL,ORANGE,WHITE,PURP=map(H,'d8402c 2f6fa8 f2b32a f3e2bd 5f8f4e 3f9c93 e8772a ece7db 7a5a94'.split())
RUST,RUSTD,RUSTL,STEEL,STEELD,INK,GLASS,RUB,WOOD,WOODD,DIRT,GLOW=map(H,'a8522a 6b3220 c97a3e a9adb2 5f656e 26222a 2c3b46 2b2830 b88650 6e4a2c 8a6545 ffd27a'.split())
R=random.Random(8)
# nada escrito no mapa: cada palavra virou um desenho (icones.py)
from icones import icon
SWAP={'SUCATA':'roda','NÃO ABRA':'raio','FRÁGIL':'seta','ESCOLAR':None,'ÍMÃ 2000':'ima','OFICINA DO ZÉ':'chave','CONSERTA QUASE TUDO':None,'PRENSA':None,'ÁGUA?':'gota','NITRO':'raio'}
def text(k,s,size,c,col,depth=.3,M=None,width=None,**kw):
    n=SWAP.get(s)
    if n:icon(k,n,size*.62,c if s!='OFICINA DO ZÉ' else (0,c[1],c[2]-.55),col,max(.07,size*.07),M=M,**kw)
def P(n,ao=.55,ground=True):return K('FV_'+n,ground,ao)
def rusty(c,amt=.5,seed=0,s=.55):
    """Tinta gasta: manchas de ferrugem maiores embaixo."""
    def f(v,t):
        q=noise.noise(Vector((v.x*s+seed,v.y*s,v.z*s*1.3)))+.45*noise.noise(Vector((v.x*s*3+seed,v.y*s*3,v.z*s*3)))+(amt-.5)+(.22-.34*t)
        b=mix(mul(c,.9),mul(c,1.06),t)
        return b if q<.10 else mix(b,RUSTL,(q-.10)/.08) if q<.18 else mix(RUSTL,RUST,(q-.18)/.12) if q<.30 else mix(RUST,RUSTD,(q-.30)/.3)
    return f
def rotY(a):return Matrix.Rotation(a,4,'Y')
def T(*p):return Matrix.Translation(p)
XAX=Matrix.Rotation(math.pi/2,4,'Y')      # eixo do torno deitado em X
FRONT=Matrix.Rotation(math.pi/2,4,'X')    # disco virado para -Y
# ---------- rodas ----------
def tyre(k,M,r=.95,w=.62,n=14,rim=STEEL,low=False):
    if low:k.lathe([(r*.5,w*.42),(r*.95,w*.5),(r*.97,-w*.5)],RUB,8,M=M);k.lathe([(0,w*.3),(r*.55,w*.36)],rim,6,M=M,sway=.6);return
    if rim is None:k.lathe([(r*.58,-w*.38),(r*.90,-w*.50),(r,-w*.20),(r,w*.20),(r*.90,w*.50),(r*.58,w*.38)],lambda v,t:RUB,n,M=M,sway=.12);return
    k.lathe([(r*.56,-w*.40),(r*.80,-w*.52),(r*.97,-w*.40),(r,-w*.18),(r*.955,0),(r,w*.18),(r*.97,w*.40),(r*.80,w*.52),(r*.56,w*.40)],lambda v,t:RUB,n,M=M,sway=.12)
    if rim:
        k.lathe([(0,w*.16),(r*.20,w*.30),(r*.24,w*.12),(r*.50,w*.20),(r*.58,w*.42)],rim,n,M=M,sway=.8)
        for i in range(5):q=i*1.2566;k.blob((math.cos(q)*r*.34,math.sin(q)*r*.34,w*.2),(r*.07,r*.07,.05),INK,1,0,M=M)
# ---------- carros batidos ----------
SHAPES={ # estacoes (y, meia largura, altura do capo) da frente para tras; teto (y0 base do para-brisa, y1, y2, y3, altura)
 'sedan':([(-4.2,1.62,1.35),(-3.9,1.86,1.62),(-2.6,1.95,1.80),(-1.5,1.98,1.94),(0,2.0,1.98),(1.6,1.98,1.98),(2.6,1.94,1.92),(3.8,1.84,1.78),(4.15,1.62,1.5)],(-1.75,-.75,1.35,2.45,3.15)),
 'hatch':([(-3.8,1.60,1.3),(-3.5,1.86,1.62),(-2.4,1.95,1.86),(-1.4,1.98,2.02),(0,2.0,2.06),(1.8,1.98,2.08),(3.2,1.92,2.06),(3.6,1.74,1.8)],(-1.9,-.8,2.3,3.35,3.4)),
 'pickup':([(-4.3,1.7,1.5),(-4.0,1.94,1.86),(-2.7,2.02,2.02),(-1.6,2.05,2.12),(.4,2.05,2.14),(.9,2.05,2.14),(2.6,2.05,2.12),(4.1,2.0,2.1),(4.3,1.9,1.9)],(-1.75,-.95,.55,.95,3.55)),
 'kombi':([(-4.0,1.7,1.7),(-3.85,1.96,2.2),(-2.6,2.05,2.32),(-1.2,2.06,2.34),(.4,2.06,2.34),(2.2,2.06,2.34),(3.7,1.98,2.3),(3.95,1.8,2.0)],(-3.75,-3.1,3.45,3.8,4.35)),
 'fusca':([(-3.7,1.0,1.05),(-3.3,1.5,1.55),(-2.5,1.78,1.88),(-1.5,1.92,2.02),(0,1.95,2.05),(1.4,1.92,2.05),(2.5,1.75,1.95),(3.3,1.45,1.5),(3.7,1.0,1.0)],(-1.7,-.75,1.0,2.7,3.35))}
def car(n,kind,c,seed,low=False,open_hood=False,roofless=False):
    k=P(n,.5);k.seg=1;st,(y0,y1,y2,y3,zr)=SHAPES[kind];paint=rusty(c,.42+.10*(seed%3),seed*7.3)
    if low:st=st[::2] if len(st)%2 else st[::2]+[st[-1]]
    zb=.62;vs=[];cols=[(-.90,0),(-1,.32),(-.985,.80),(-.86,1),(-.45,1.05),(0,1.07),(.45,1.05),(.86,1),(.985,.80),(1,.32),(.90,0)]
    if low:cols=[(-.92,0),(-1,.5),(-.88,1),(0,1.06),(.88,1),(1,.5),(.92,0)]
    m=len(cols)
    for y,hw,zt in st:vs+=[(hw*a,y,zb+(zt-zb)*b) for a,b in cols]
    fs=[(i*m+j,i*m+j+1,(i+1)*m+j+1,(i+1)*m+j) for i in range(len(st)-1) for j in range(m-1)]+[tuple(range(m)),tuple((len(st)-1)*m+j for j in range(m))]
    k.add(vs,fs,paint,sway=.5);k.add([(-1.7,st[0][0]+.3,zb),(1.7,st[0][0]+.3,zb),(1.7,st[-1][0]-.3,zb),(-1.7,st[-1][0]-.3,zb)],[(0,1,2,3)],INK)
    wb=2.02;hwb=max(s[1] for s in st);zt=[s[2] for s in st if s[0]>=y0-.4][0];be=zt-.05
    # cabine: vidro escuro, colunas e teto na cor do carro
    if not roofless:
        a=[(-hwb*.86,y0,be),(hwb*.86,y0,be),(hwb*.86,y3,be),(-hwb*.86,y3,be)];b=[(-hwb*.70,y1,zr-.1),(hwb*.70,y1,zr-.1),(hwb*.70,y2,zr-.1),(-hwb*.70,y2,zr-.1)]
        k.add([(x*.97,y,z) for x,y,z in a+b],[(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],lambda v,t:mix(GLASS,mul(GLASS,1.5),t),sway=.9)
        if low:k.add(b+[(x*.9,y*.92,zr+.1) for x,y,z in b],[(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7),(4,5,6,7)],paint,sway=.5)
        else:
            k.rbox((0,(y1+y2)/2,zr),(hwb*1.46,y2-y1+.24,.24),paint,.1,sway=.5)
            for i in range(4):k.tube([a[i],b[i]],[.13,.10],paint,5,sway=.4)
            mids=[-.1+(y1+y2)/2] if kind!='kombi' else [-1.3,.5,2.3]
            for y in mids:
                for s in(-1,1):k.tube([(s*hwb*.865,y,be),(s*hwb*.705,y,zr-.1)],.11,paint,4,sway=.4)
    else:k.rbox((0,(y0+y3)/2,be-.1),(3,y3-y0,.3),INK,.1);[k.rbox((s*.8,(y0+y3)/2+.2,be+.35),(1.2,1.1,1.1),WOODD,.2,(.2,0,0)) for s in(-1,1)]
    # rodas, algumas faltando
    miss=(seed*3)%5
    for i,(sx,y) in enumerate(((-1,-wb-.35),(1,-wb-.35),(-1,wb+.2),(1,wb+.2))):
        M=T(sx*(hwb-.22),y,.82)@(XAX if sx>0 else Matrix.Rotation(-math.pi/2,4,'Y'))
        k.lathe([(1.16,.10),(1.10,.26),(0,.26)],mul(INK,.9),7 if low else 14,M=M)
        if i==miss:k.lathe([(.5,.2),(.5,.42),(0,.42)],RUST,6 if low else 10,M=M);continue
        tyre(k,M@T(0,0,.12),.94,.56,14,[STEEL,RUSTL,STEELD][(seed+i)%3],low)
    y=st[0][0];ye=st[-1][0]
    if low:
        for yy,s in((y,-1),(ye,1)):k.rbox((0,yy+s*.02,.95),(3.5,.35,.36),STEELD,0,sway=.6)
        k.done(40);return
    # para-choques, grade, farois (um quebrado), lanternas, frisos das portas
    k.rbox((0,y-.12,.92),(3.7,.34,.40),lambda v,t:mix(STEELD,STEEL,t),.12,(0,.05*(1 if seed%2 else -1),0),sway=1);k.rbox((.1,ye+.12,.95),(3.6,.34,.38),STEELD,.12,(0,-.04,0),sway=1)
    zf=min(1.32,st[0][2]*.93);w0=st[0][1]
    k.rbox((0,y-.03,zf),(w0*1.0,.14,.34),INK,.04)
    for i in range(3):k.rbox((0,y-.11,zf-.11+i*.11),(w0*.96,.05,.04),STEEL,0,sway=1)
    for s in(-1,1):
        M=T(s*w0*.76,y-.02,zf)@FRONT;k.lathe([(.27,0),(.29,.12),(.24,.16)],STEEL,10,M=M,sway=1);k.lathe([(.23,.13),(0,.2)],(CREAM if s!=(1 if seed%2 else -1) else INK),10,M=M,sway=1)
        k.rbox((s*st[-1][1]*.78,ye+.03,1.32),(.46,.12,.26),mul(RED,.85),.04,sway=.8)
        for yy in(-1.45,.15,1.55) if kind!='kombi' else (-2.7,-.9,1.2):k.rbox((s*(hwb-.004),yy,1.32),(.05,.05,1.05),mul(c,.35),0)
        k.rbox((s*(hwb+.02),-.05,1.62),(.10,.34,.08),STEEL,.02,sway=1)
        k.tube([(s*hwb*.9,y0+.25,be),(s*(hwb+.28),y0+.15,be+.22)],.05,INK,4);k.blob((s*(hwb+.34),y0+.15,be+.28),(.12,.10,.19),paint,1,0)
    if open_hood:
        k.rbox((0,(st[1][0]+y0)/2-.1,be-.05),(2.9,y0-st[1][0]-.5,.18),INK,.04);k.rbox((0,(st[1][0]+y0)/2,be+.1),(1.4,1.3,.5),STEELD,.12,sway=.7);k.blob((0,(st[1][0]+y0)/2,be+.45),(.55,.55,.18),RUSTL,2,0,sway=.5)
        k.rbox((0,y0-.5,be+1.05),(3.2,.14,2.3),paint,.06,(-.35,0,0),sway=.5)
    if kind=='pickup':
        k.rbox((0,2.55,2.16),(3.5,3.0,.16),INK,0)
        for i in range(5):k.rbox((R.uniform(-1.1,1.1),1.6+i*.5,2.5+R.uniform(0,.3)),(R.uniform(.5,1.3),R.uniform(.4,1),R.uniform(.4,.9)),rusty([STEELD,TEAL,YEL][i%3],.6,i),.1,(R.uniform(-.5,.5),0,R.uniform(0,3)),sway=.4)
        tyre(k,T(.8,3.3,2.7)@Matrix.Rotation(.5,4,'X'),.85,.5,12)
    if kind=='kombi':
        k.rbox((0,0,2.34),(4.18,7.3,.14),CREAM,.04,sway=.5);k.lathe([(.42,0),(.42,.08),(.32,.08),(.32,.03)],STEEL,14,M=T(0,y-.04,2.05)@FRONT,sway=1)
    if kind=='fusca':
        for s in(-1,1):
            for yy in(-2.35,2.2):k.blob((s*1.72,yy,1.12),(.42,1.12,.78),paint,2,0,sway=.5)
    # amassados
    for v in k.v:v+=noise.noise_vector(v*.55+Vector((seed*3.1,0,0)))*.16
    k.done(38)
MODELS=[('A','sedan',RED),('B','hatch',BLUE),('C','pickup',YEL),('D','kombi',TEAL),('E','fusca',GREEN),('F','sedan',CREAM),('G','hatch',ORANGE),('H','fusca',WHITE)]
for i,(l,kind,c) in enumerate(MODELS):
    car('Car_'+l,kind,c,i+1,open_hood=i in(0,6),roofless=False);car('CarL_'+l,kind,c,i+1,low=True)
car('CarOpen','sedan',PURP,11,roofless=True)
# ---------- fardos prensados, pneus, tambores ----------
for i,(l,cs) in enumerate((('A',(RED,YEL,STEELD)),('B',(BLUE,WHITE,RUST)),('C',(GREEN,ORANGE,TEAL)))):
   for far in(0,1):
    k=P(('BaleL_' if far else 'Bale_')+l,.6);b=bmesh.new();bmesh.ops.create_cube(b,size=1);bmesh.ops.subdivide_edges(b,edges=b.edges[:],cuts=2 if far else 5,use_grid_fill=True)
    for v in b.verts:
        d=noise.noise(v.co*5.5+Vector((i*9,0,0)))*.07+noise.noise(v.co*11+Vector((i*5,3,0)))*.055;v.co=Vector((v.co.x*3.6,v.co.y*3.6,v.co.z*3.0+1.5))*1+v.co.normalized()*d*3.4
    def cc(v,t,cs=cs,i=i):
        q=noise.noise(Vector((v.x*.5,v.y*.5,v.z*2.1+i*4)));e=noise.noise(v*2.4+Vector((i,0,0)));c=cs[0] if q<-.12 else cs[1] if q<.14 else cs[2];return mix(c,RUSTD if e>.2 else INK,.75 if abs(e)>.22 else .12)
    k.bm(b,cc,sway=.35)
    for z in(.8,2.1):k.rbox((0,0,z),(3.78,3.78,.10),STEELD,0,sway=.8)
    if not far:tyre(k,T(1.0-i*.8,-1.7,1.5)@Matrix.Rotation(1.2,4,'X'),.8,.5,9,None)
    k.done(28)
k=P('Tyre');tyre(k,T(0,0,.34),1.0,.68,16,None);k.done(50)
k=P('TyreStack',.6)
for i in range(5):tyre(k,T(R.uniform(-.14,.14),R.uniform(-.14,.14),.34+i*.62),1.02,.66,10,None)
k.done(50)
k=P('TyreWall',.55)                     # 4 colunas pintadas, para fora das curvas
for j in range(4):
    for i in range(3):
        c=[RUB,WHITE,RUB][i] if j%2 else [WHITE,RED,WHITE][i];o=len(k.v);tyre(k,T((j-1.5)*2.06,0,.36+i*.68),1.02,.70,8,None);k.c[o:]=[mix(c,DIRT,.18)]*(len(k.c)-o)
k.done(50)
def barrel(n,c,down=False):
    k=P(n,.5);M=T(0,0,.82)@Matrix.Rotation(math.pi/2,4,'X')@T(0,0,-1.2) if down else None
    k.lathe([(0,.04),(.80,.04),(.84,.0),(.84,.10),(.80,.14),(.80,.78),(.85,.84),(.80,.90),(.80,1.55),(.85,1.61),(.80,1.67),(.80,2.30),(.84,2.34),(.84,2.44),(.80,2.40),(0,2.38)],rusty(c,.5,len(n)*3),14,M=M,sway=.55);k.blob((.45,0,2.42),(.12,.12,.06),INK,1,0,M=M)
    if down:k.lathe([(0,.03),(1.0,.03),(1.5,.02)],lambda v,t:INK,12,c=(.2,-2.2,0),sway=1)
    k.done(40)
barrel('Barrel_A',BLUE);barrel('Barrel_B',ORANGE);barrel('BarrelDown',TEAL,True)
k=P('Cone',.4);k.rbox((0,0,.08),(1.3,1.3,.16),INK,.06);k.lathe([(.50,.16),(.36,.72)],ORANGE,12,sway=.3);k.lathe([(.36,.72),(.27,1.08)],WHITE,12,sway=.4);k.lathe([(.27,1.08),(.10,1.75),(0,1.76)],ORANGE,12,sway=.3);k.done()
# ---------- tralha domestica ----------
k=P('Washer',.5);k.rbox((0,0,1.6),(2.6,2.5,3.2),rusty(WHITE,.35,3),.18,sway=.6);k.rbox((0,-1.27,2.85),(2.3,.08,.5),STEEL,.04,sway=.8);k.lathe([(.92,0),(.98,.14),(.78,.18)],STEEL,18,M=T(0,-1.24,1.45)@FRONT,sway=1);k.lathe([(.78,.10),(0,.20)],GLASS,18,M=T(0,-1.24,1.45)@FRONT,sway=1);[k.lathe([(.14,0),(.12,.14),(0,.15)],INK,8,M=T(-.8+i*.4,-1.3,2.85)@FRONT) for i in range(3)];k.done()
k=P('OldFridge',.5);k.rbox((0,0,2.9),(2.9,2.6,5.8),rusty(H('8fc4bd'),.4,9),.42,sway=.7);k.rbox((0,-1.32,3.95),(2.7,.12,.08),INK,0);k.tube([(1.0,-1.3,3.5),(1.0,-1.55,3.4),(1.0,-1.55,2.5),(1.0,-1.3,2.4)],.09,STEEL,6,sway=1);k.tube([(1.0,-1.3,5.2),(1.0,-1.55,5.1),(1.0,-1.55,4.6),(1.0,-1.3,4.5)],.09,STEEL,6,sway=1);k.done()
k=P('Toilet',.5);k.lathe([(.75,0),(.6,.5),(.8,1.2),(1.15,1.75),(1.2,1.95),(.95,1.95),(.7,1.4),(0,1.1)],WHITE,18,sway=.9);k.rbox((0,1.15,2.3),(2.1,.8,1.6),WHITE,.2,sway=.9);k.blob((.3,-.1,1.9),(.6,.6,.7),GREEN,2,.25);[k.tube([(.3+math.cos(q)*.2,-.1+math.sin(q)*.2,2.3),(.3+math.cos(q)*.7,-.1+math.sin(q)*.7,3.0+.3*math.sin(q*3))],[.08,.03],GREEN,4) for q in(0,1.2,2.5,3.9,5.1)];k.done()
k=P('OldTV',.5);k.rbox((0,0,1.3),(3.0,1.9,2.3),grad(WOODD,WOOD),.2,sway=.4);k.rbox((-.35,-.96,1.35),(2.0,.12,1.7),lambda v,t:mix(H('24434a'),H('4f8a8c'),t),.3,sway=1);[k.lathe([(.17,0),(.15,.14),(0,.15)],STEEL,8,M=T(1.1,-.95,1.8-i*.5)@FRONT,sway=1) for i in range(2)]
for s in(-1,1):k.tube([(s*.15,0,2.45),(s*1.1,0,4.0)],.05,STEEL,4,sway=1);k.tube([(s*1.0,0,.2),(s*1.2,0,0)],.12,INK,5)
k.done()
k=P('Engine',.55);k.rbox((0,0,.95),(1.7,2.3,1.3),rusty(STEELD,.5,4),.18,sway=.5)
for s in(-1,1):
    k.rbox((s*.75,0,1.75),(.75,2.2,.6),RUST,.14,(0,s*.5,0),sway=.4);[k.tube([(s*1.0,-.8+i*.53,1.6),(s*1.5,-.8+i*.53,1.3),(s*1.55,-.6+i*.4,.6)],.13,STEELD,6,sway=.6) for i in range(4)]
k.lathe([(.7,0),(.7,.3),(0,.32)],RED,14,c=(0,0,2.05),sway=.6);k.lathe([(.62,0),(.62,.16),(0,.17)],STEEL,14,M=T(0,-1.2,.9)@FRONT,sway=.8);k.done()
k=P('Pipes',.55)
for i in range(6):x=(i%3-1)*.95+(.47 if i>2 else 0);z=.45+(i//3)*.8;k.tube([(x,-3.4+R.uniform(-.5,.5),z),(x+.1,3.3+R.uniform(-.5,.5),z)],.44,rusty([STEELD,RUST,TEAL][i%3],.55,i),9,cap=False,sway=.4)
k.done(45)
# ---------- montes de sucata ----------
def heap(n,r,h,seed,bits):
    k=P(n,.6);rr=random.Random(seed);seg=22;rings=7;vs=[];hh=lambda q,t:h*(1-t)**1.25*(1+.35*noise.noise(Vector((math.cos(q)*2.2+seed,math.sin(q)*2.2,t*3))))
    for j in range(rings+1):
        t=j/rings
        for i in range(seg):q=2*math.pi*i/seg;d=r*t*(1+.18*noise.noise(Vector((math.cos(q)*1.6,math.sin(q)*1.6+seed,0))));vs.append((math.cos(q)*d,math.sin(q)*d,hh(q,t)-(.6 if j==rings else 0)+.5*noise.noise(Vector((math.cos(q)*d*.6,math.sin(q)*d*.6,seed)))))
    k.add(vs,[(j*seg+i,(j+1)*seg+i,(j+1)*seg+(i+1)%seg,j*seg+(i+1)%seg) for j in range(rings) for i in range(seg)],lambda v,t:mix(mix(DIRT,RUSTD,.5+noise.noise(v*.5)),mix(RUST,STEELD,.5+noise.noise(v*.8)),.4+noise.noise(v*1.7)),sway=.15)
    for i in range(bits):
        q=rr.uniform(0,6.28);t=rr.uniform(.05,.92);p=(math.cos(q)*r*t,math.sin(q)*r*t,hh(q,t)*.96+.15);c=rr.choice([RED,BLUE,YEL,TEAL,ORANGE,WHITE,STEELD,STEELD,RUST,RUSTL]);w=rr.choice([0,0,0,1,2,3]);rot=(rr.uniform(-.9,.9),rr.uniform(-.9,.9),rr.uniform(0,6))
        if w==0:k.rbox(p,(rr.uniform(.8,2.8),rr.uniform(.6,2),rr.uniform(.12,.7)),rusty(c,.55,i),0 if bits>30 else .06,rot,sway=.4)
        elif w==1:tyre(k,T(*p)@Matrix.Rotation(rot[0],4,'X')@Matrix.Rotation(rot[1],4,'Y'),.95,.6,8,None)
        elif w==2:k.tube([p,Vector(p)+Vector((rr.uniform(-1.6,1.6),rr.uniform(-1.6,1.6),rr.uniform(.6,2.4)))],.16,rusty(STEELD,.6,i),5,sway=.5)
        else:k.lathe([(1.2,0),(1.2,.25),(.9,.25),(.85,.1),(0,.12)],rusty(c,.5,i),10,M=T(*p)@Matrix.Rotation(rot[0],4,'X')@Matrix.Rotation(rot[1],4,'Y'),sway=.6)
    k.done(34)
heap('Heap_A',7,5.5,3,26);heap('Heap_B',5,3.4,7,18);heap('Heap_C',16,13,12,34);heap('Heap_Far',16,13,31,9)
# ---------- conteineres, onibus, cercas ----------
def corr(k,a,b,z0,z1,col,ribs,dep=.16,M=None,**q):
    """Chapa ondulada de a ate b (plano XY), com a onda para o lado direito de quem vai de a para b."""
    a=Vector((a[0],a[1],0));b=Vector((b[0],b[1],0));d=(b-a);nn=Vector((d.y,-d.x,0)).normalized();vs=[]
    for i in range(ribs*2+1):
        for e,u in((0,0),(1,.28)) if i<ribs*2 else ((0,0),):
            p=a+d*min(1,(i+u)/(ribs*2));o=dep if (i%2==0)==(e==1) else 0;vs+=[(p.x+nn.x*o,p.y+nn.y*o,z0),(p.x+nn.x*o,p.y+nn.y*o,z1)]
    m=len(vs)//2;k.add(vs,[(2*i,2*i+2,2*i+3,2*i+1) for i in range(m-1)],col,M,**q)
def container(n,c,t1,seed):
    k=P(n,.5);k.seg=1;w,l,h=5.2,13,5.4;pc=rusty(c,.36,seed*5,.3)
    for s in(-1,1):corr(k,(s*w/2,-l/2*s),(s*w/2,l/2*s),.3,h-.25,pc,15,.18,sway=.35)
    corr(k,(w/2-.2,l/2),(-w/2+.2,l/2),.3,h-.25,pc,6,.18,sway=.35)
    k.add([(-w/2,-l/2,h-.1),(w/2,-l/2,h-.1),(w/2,l/2,h-.1),(-w/2,l/2,h-.1)],[(0,1,2,3)],mul(c,.85))
    for x in(-1,1):
        for y in(-1,1):k.rbox((x*w/2,y*l/2,h/2),(.42,.42,h),mul(c,.72),.06,sway=.4)
        for z in(.2,h-.12):k.rbox((x*w/2,0,z),(.36,l,.36),mul(c,.72),.05,sway=.4)
    for y in(-1,1):
        for z in(.2,h-.12):k.rbox((0,y*l/2,z),(w,.36,.36),mul(c,.72),.05,sway=.4)
    for s in(-1,1):
        k.rbox((s*w*.24,-l/2-.02,h/2),(w*.45,.16,h-.7),pc,.05,sway=.4)
        for q in(.12,.36):k.tube([(s*w*q,-l/2-.2,.4),(s*w*q,-l/2-.2,h-.4)],.07,STEEL,6,sway=.9);k.rbox((s*w*q,-l/2-.26,2.2),(.5,.1,.14),STEELD,0,sway=.8)
    for s in(-1,1):
        M=Matrix.Rotation(s*math.pi/2,4,'Z');k.rbox((0,-w/2-.20,h*.55),(len(t1)*1.15+1.2,.1,2.3),mul(c,.62),.05,M=M);text(k,t1,2.0,(0,-w/2-.28,h*.55),CREAM,.08,M=M,width=l-2.4)
    k.done(34)
container('Cont_A',H('c4482e'),'SUCATA',1);container('Cont_B',H('2f7f8f'),'NÃO ABRA',2);container('Cont_C',H('d99a2b'),'FRÁGIL',3)
k=P('Bus',.5);k.seg=2;Yb=H('f0a51e');pb=rusty(Yb,.36,21,.3);k.rbox((0,.6,3.0),(5.0,17,4.4),pb,.5,sway=.5);k.rbox((0,-8.7,2.0),(4.4,3.4,2.4),pb,.45,sway=.5);k.rbox((0,.6,5.25),(4.6,16.4,.3),H('d9cfae'),.12,sway=.3)
for s in(-1,1):
    for i in range(7):k.rbox((s*2.5,-6+i*2.2,3.95),(.14,1.7,1.35),GLASS if (i*3+s)%4 else INK,.12,sway=.9)
    for z in(1.5,2.6):k.rbox((s*2.52,.6,z),(.1,16.4,.16),INK,0)
    for y in(-8.4,5.6):M=T(s*2.15,y,1.0)@(XAX if s>0 else Matrix.Rotation(-math.pi/2,4,'Y'));k.lathe([(1.55,.2),(1.45,.36),(0,.36)],INK,14,M=M);tyre(k,M@T(0,0,.2),1.2,.7,14,RUSTL)
    k.lathe([(.36,0),(.38,.14),(0,.2)],CREAM if s<0 else INK,12,M=T(s*1.55,-10.4,2.2)@FRONT,sway=1);text(k,'ESCOLAR',1.1,(0,-2.56,2.05),INK,.06,M=Matrix.Rotation(s*math.pi/2,4,'Z'),width=6)
k.rbox((0,-7.95,4.1),(4.2,.16,1.5),GLASS,.1,sway=.9);k.rbox((0,-10.42,1.9),(2.4,.12,1.2),INK,.06);[k.rbox((0,-10.5,1.5+i*.26),(2.3,.06,.1),STEEL,0,sway=1) for i in range(4)];k.rbox((0,-10.5,1.0),(4.6,.35,.45),STEELD,.12,(0,.05,0),sway=.9)
k.done(40)
def fence(n,seed):
    k=P(n,.45);rr=random.Random(seed);x=-7
    for i in range(6):
        w=rr.uniform(2.1,2.7);h=rr.uniform(4.4,6.2);c=rr.choice([RUST,RUSTL,STEELD,TEAL,STEEL,BLUE]);tilt=rr.uniform(-.05,.05);corr(k,(x,0),(x+w,0),-.4,h,rusty(c,.55,seed*3+i,.5),5,.12,M=T(0,-.05*(i%2),0)@rotY(tilt),sway=.35);x+=w-.12
    for i in range(3):k.tube([(-6.6+i*6.4,.35,-1),(-6.6+i*6.4,.35,5.4)],.2,WOODD,6)
    for z in(1.4,4):k.rbox((0,.25,z),(14.2,.16,.3),WOOD,0)
    k.done(30)
fence('Fence_A',1);fence('Fence_B',5)
# ---------- guindaste do ima ----------
CY=H('f2ae1c')
k=P('CraneBase',.55)
for s in(-1,1):
    pr=[(-4.6,1.0),(-4.2,.25),(-3.4,0),(3.4,0),(4.2,.25),(4.6,1.0),(4.2,1.8),(3.4,2.1),(-3.4,2.1),(-4.2,1.8)];m=len(pr);vs=[(s*3.2+x,y,z) for x in(-.85,.85) for y,z in pr];k.add(vs,[tuple(range(m)),tuple(m+i for i in range(m))]+[(i,(i+1)%m,m+(i+1)%m,m+i) for i in range(m)],INK,sway=.2)
    for i in range(17):q=-3.8+i*.475;[k.rbox((s*3.2,q,z),(1.9,.2,.16),STEELD,0,sway=.5) for z in(2.12,.02)]
    for i in range(6):k.lathe([(.55,-.95),(.55,.95),(.2,1.0),(0,1.0)],RUSTL,10,M=T(s*3.2,-3.2+i*1.28,.85)@(XAX if s>0 else Matrix.Rotation(-math.pi/2,4,'Y')),sway=.6)
k.rbox((0,0,1.9),(5,5,1.0),rusty(CY,.4,2),.2,sway=.5);k.lathe([(2.3,2.3),(2.3,3.0),(0,3.0)],STEELD,20,sway=.7);k.done(40)
k=P('CraneTurret',.55,False)            # gira com a lanca; frente = -Y; mastro ate z=23
k.rbox((0,1.6,1.7),(5.6,8.2,3.2),rusty(CY,.32,6),.35,sway=.6);k.rbox((0,5.4,1.8),(6.2,1.8,3.4),rusty(STEELD,.5,3),.3,sway=.5);k.rbox((1.6,-2.6,2.5),(2.5,3.2,4.0),rusty(CY,.3,8),.3,sway=.6);k.rbox((1.6,-4.22,3.0),(2.0,.12,2.2),GLASS,.1,sway=1);[k.rbox((1.6+s*1.27,-2.7,3.0),(.12,2.3,2.0),GLASS,.1,sway=1) for s in(-1,1)]
for s in(-1,1):
    for i in range(8):k.rbox((s*2.85,.0+i*.42,1.9),(.1,.2,1.5),INK,0)
text(k,'ÍMÃ 2000',1.1,(0,-6.35,2.0),INK,.08,M=Matrix.Rotation(math.pi,4,'Z'),width=5.2)
def lattice(k,p0,p1,w0,w1,n,r,c,M=None):
    p0=Vector(p0);p1=Vector(p1);d=(p1-p0).normalized();a=d.cross(Vector((1,0,0)) if abs(d.x)<.8 else Vector((0,1,0))).normalized();b=d.cross(a);C=[a+b,a-b,-a-b,-a+b];at=lambda i,j:p0.lerp(p1,i/n)+C[j%4]*(w0+(w1-w0)*i/n)*.5
    for j in range(4):k.tube([at(0,j),at(n,j)],r,c,5,M=M,sway=.5)
    for i in range(n):
        for j in range(4):
            q=(at(i,j),at(i+1,j+1)) if (i+j)%2 else (at(i,j+1),at(i+1,j));k.tube(q,r*.6,c,3,cap=False,M=M,sway=.4)
    for i in(0,n):
        for j in range(4):k.tube([at(i,j),at(i,j+1)],r*.8,c,4,M=M,sway=.4)
lattice(k,(0,0,3),(0,0,22.5),3.0,1.8,8,.17,rusty(CY,.3,1));k.lathe([(.9,-.5),(.9,.5)],STEELD,14,M=T(0,0,23)@XAX,sway=.8);k.rbox((0,0,22.7),(2.4,2.4,.5),STEELD,.1);k.tube([(0,0,23.2),(0,6,4)],.08,INK,4);k.blob((0,0,24.1),(.32,.32,.4),RED,2,0,emit=1);k.done(40)
k=P('CraneBoom',.3,False)               # comprimento 1 em Y (esticada pelo script), secao de 1,9 m
n=9;c=rusty(CY,.3,5)
for j in range(4):x=(1,1,-1,-1)[j]*.85;z=(1,-1,-1,1)[j]*.85;k.rbox((x,0,z),(.30,1,.30),CY,0,sway=.5)
for i in range(n):
    y0=-.5+i/n;y1=y0+1/n;s=1 if i%2 else -1
    for z in(-.85,.85):k.add([(-.85*s,y0,z),(-.85*s,y0+.006,z),(.85*s,y1,z),(.85*s,y1-.006,z)],[(0,1,2,3)],mul(CY,.8))
    for x in(-.85,.85):k.add([(x,y0,-.85*s),(x,y0+.006,-.85*s),(x,y1,.85*s),(x,y1-.006,.85*s)],[(0,1,2,3)],mul(CY,.8))
k.done(30)
k=P('Magnet',.5,False)                  # disco; origem no centro, face de baixo em z=-1,7
k.lathe([(0,-1.7),(3.3,-1.7),(3.5,-1.55),(3.5,-1.35)],STEELD,28,sway=.9);k.lathe([(3.5,-1.35),(4.5,-1.7),(4.65,-1.5),(4.65,-1.05),(4.4,-.8)],lambda v,t:mix(mul(RED,.8),RED,t),28,sway=.7);k.lathe([(4.4,-.8),(3.6,-.35),(1.5,.0),(1.3,.5),(0,.55)],rusty(H('4a4550'),.35,4),28,sway=.6)
for i in range(14):q=i*2*math.pi/14;k.blob((math.cos(q)*4.0,math.sin(q)*4.0,-.62),(.16,.16,.12),STEEL,1,0,sway=1)
for i in range(3):q=i*2.094+.5;k.tube([(math.cos(q)*3.2,math.sin(q)*3.2,-.3),(0,0,3.4)],.11,INK,5,sway=.5)
k.lathe([(.5,3.2),(.55,3.6),(.3,3.9),(0,3.9)],STEELD,12,sway=.8);k.tube([(0,0,3.8),(0,0,11)],.14,INK,6)
for i in range(8):q=i*math.pi/4;k.rbox((math.cos(q)*4.62,math.sin(q)*4.62,-1.27),(.12,.8,.3),YEL,0,(0,0,q),emit=.8)
k.done(35)
# ---------- predios ----------
k=P('Shack',.5);w,d,h=13,9,6.4;sc=rusty(H('4f8f88'),.40,12,.3)
for a,b in(((-w/2,-d/2),(w/2,-d/2)),((w/2,-d/2),(w/2,d/2)),((w/2,d/2),(-w/2,d/2)),((-w/2,d/2),(-w/2,-d/2))):corr(k,a,b,0,h,sc,12,.14,sway=.3)
k.rbox((0,-.4,h+.55),(w+1.8,d+2.6,.3),rusty(RUST,.6,2,.4),.05,(.10,0,0),sway=.3);[k.rbox((-w/2+.4+i*1.25,-.4,h+.74),(.18,d+2.6,.14),RUSTL,0,(.10,0,0),sway=.3) for i in range(11)]
k.rbox((-3.2,-d/2-.25,2.9),(5.0,.3,4.8),rusty(STEELD,.45,5),.06,sway=.4);[k.rbox((-3.2,-d/2-.44,1+i*.8),(4.8,.08,.1),INK,0) for i in range(6)];k.rbox((3.6,-d/2-.2,3.6),(3.6,.25,2.2),WOODD,.08);k.rbox((3.6,-d/2-.34,3.6),(3.1,.1,1.7),GLOW,0,emit=1);[k.rbox((3.6+q,-d/2-.42,3.6),(.12,.06,1.7),WOODD,0) for q in(-.5,.5)]
k.rbox((0,-d/2-1.2,h+2.2),(11.6,.4,2.9),WOODD,.12);k.rbox((0,-d/2-1.44,h+2.2),(11,.12,2.4),H('f7d98a'),.05);text(k,'OFICINA DO ZÉ',1.5,(0,-d/2-1.6,h+2.75),mul(RED,.85),.1,width=10);text(k,'CONSERTA QUASE TUDO',.8,(0,-d/2-1.6,h+1.55),INK,.08,width=9.6);[k.tube([(s*4.6,-d/2-1.1,h-.2),(s*4.6,-d/2-1.1,h+1)],.14,WOODD,5) for s in(-1,1)]
k.lathe([(.5,0),(.5,2.6),(.8,2.7),(0,3.4)],rusty(STEELD,.5,1),10,c=(4.4,2,h+.6),sway=.5);k.done(34)
k=P('Press',.55);pc=rusty(H('d8632a'),.36,31,.3)        # prensa
k.rbox((0,0,1),(10,8,2),STEELD,.25,sway=.5);[k.rbox((x*4.2,y*3.2,7.5),(1.3,1.3,13),pc,.2,sway=.5) for x in(-1,1) for y in(-1,1)];k.rbox((0,0,14.4),(10.6,8.4,2.6),pc,.4,sway=.6);k.rbox((0,0,8.3),(7.0,6.6,1.5),rusty(STEELD,.45,7),.2,sway=.8)
for x in(-2,2):k.tube([(x,0,9),(x,0,13.4)],.62,STEEL,12,sway=1);k.tube([(x,0,11),(x,0,13.4)],.95,STEELD,12,sway=.7)
for i in range(9):k.add([(-5+i*1.12,-4.24,13.5),(-4.5+i*1.12,-4.24,13.5),(-3.9+i*1.12,-4.24,14.3),(-4.4+i*1.12,-4.24,14.3)],[(0,1,2,3)],INK)
text(k,'PRENSA',1.0,(0,-4.3,15.0),CREAM,.12,width=6);b=len(k.v);k.rbox((0,0,3.4),(4.6,5.4,2.8),rusty(BLUE,.45,3),.5,rough=.35,sway=.4);tyre(k,T(1.2,-2.8,3)@Matrix.Rotation(1.3,4,'X'),.85,.5,12);k.done(36)
k=P('WaterTower',.5);[k.tube([(x*3.4,y*3.4,-.5),(x*2.4,y*2.4,15)],.3,rusty(STEELD,.5,1),6,sway=.4) for x in(-1,1) for y in(-1,1)]
for z in(4,9):
    f=3.4-z/15.5
    for j in range(4):a=j*math.pi/2+math.pi/4;b=a+math.pi/2;q=f*1.414;k.tube([(math.cos(a)*q,math.sin(a)*q,z),(math.cos(b)*q,math.sin(b)*q,z)],.13,STEELD,4);q2=(3.4-(z+4.5)/15.5)*1.414;k.tube([(math.cos(a)*q,math.sin(a)*q,z),(math.cos(b)*q2,math.sin(b)*q2,z+4.5)],.07,STEELD,3)
k.lathe([(0,15),(4.4,15),(4.5,15.4),(4.4,18),(4.5,18.2),(4.4,18.4),(4.4,21),(4.6,21.2),(3.2,23),(.4,24.4),(0,24.5)],rusty(H('b9c4bd'),.5,14,.3),20,sway=.5);k.rbox((0,0,14.8),(10,10,.3),WOODD,.05);text(k,'ÁGUA?',2.2,(0,-4.55,18),mul(BLUE,.8),.3,width=6);k.done(40)
k=P('Pole',.4);k.tube([(0,0,-1),(.15,0,14)],[.34,.22],WOODD,8);k.rbox((.15,0,12.6),(5,.3,.35),WOODD,.05);[k.blob((.15+s*2.2,0,13),(.2,.2,.32),TEAL,1,0,sway=1) for s in(-1,1)];k.tube([(.1,0,10.5),(.1,-2.4,11.2)],.12,STEELD,6);k.lathe([(.9,-.35),(.5,.1),(.2,.35),(0,.4)],TEAL,12,c=(.1,-2.6,11),sway=.6);k.blob((.1,-2.6,10.7),.42,GLOW,2,0,emit=1);k.done()
k=P('Tanker',.55);k.lathe([(0,-6),(1.6,-5.9),(2.3,-5.4),(2.4,-5),(2.4,5),(2.3,5.4),(1.6,5.9),(0,6)],rusty(H('dfe6e4'),.36,17,.3),18,M=T(0,0,3.3)@FRONT,sway=.8);[k.lathe([(2.46,y-.18),(2.46,y+.18)],H('17c9b5'),18,M=T(0,0,3.3)@FRONT,sway=.7) for y in(-3.2,0,3.2)]
k.rbox((0,0,1.1),(3,11.4,.5),STEELD,.1);[tyre(k,T(s*1.9,y,.95)@(XAX if s>0 else Matrix.Rotation(-math.pi/2,4,'Y')),.98,.7,12,RUSTL) for s in(-1,1) for y in(2.4,4.5)];[k.tube([(s*1.2,-4.6,0),(s*1.2,-4.6,1.4)],.2,STEELD,6) for s in(-1,1)]
for s in(-1,1):text(k,'NITRO',2.0,(0,-2.52,3.5),H('0d8f86'),.3,M=Matrix.Rotation(s*math.pi/2,4,'Z'),width=8)
k.lathe([(.5,0),(.6,.5),(0,.6)],STEELD,12,c=(0,0,5.6),sway=.7);k.tube([(0,-6,1.8),(0,-6.8,1.5),(0,-6.9,.6)],[.3,.3,.4],STEELD,8,sway=.7);k.blob((0,-7,.25),(1.1,1.4,.25),H('26f0d8'),2,.1,emit=.7);k.done(38)
# ---------- placas, semaforo, portico ----------
k=P('Arrow',.45)                        # capo pintado em cima de pneus
for i in range(2):tyre(k,T(0,0,.34+i*.62),1.0,.66,12,None)
k.tube([(0,.1,1),(0,.1,3)],.2,STEELD,6);k.rbox((0,0,3.7),(6.6,.24,3.0),rusty(YEL,.28,4,.4),.35,(.05,0,0),sway=.6)
for q in(-1.6,1.2):k.add([(q+1.1,-.2,4.85),(q+.1,-.2,4.85),(q-1,-.14,3.7),(q+.1,-.08,2.55),(q+1.1,-.08,2.55),(q,-.14,3.7)],[(0,1,2,5),(5,2,3,4)],INK)
k.done(40)
def neon(n,ic,c,c2):
    k=P(n,.42);[k.tube([(s*2.4,.3,-1),(s*2.4,.3,8.6)],.2,STEELD,6,sway=.4) for s in(-1,1)]
    k.rbox((0,0,6.6),(6.6,.34,5.6),rusty(H('2a2433'),.2,len(ic),.4),.3,sway=.5);k.tube([(-2.95,-.3,4.15),(2.95,-.3,4.15),(2.95,-.3,9.05),(-2.95,-.3,9.05),(-2.95,-.3,4.15)],.09,c2,5,emit=1)
    icon(k,ic,1.95,(0,-.34,6.6),c,.13,emit=1);k.done(40)
neon('Neon_Ima','ima',H('ff3d5a'),H('38e8ff'));neon('Neon_Pata','pata',H('ffc23a'),H('ff4fa8'));neon('Neon_Pneu','pneu',H('38e8ff'),H('ff8a2a'));neon('Neon_Raio','raio',H('b6ff4a'),H('38e8ff'))
k=P('TrafficLight',.45);k.tube([(0,0,-1),(.2,0,7),(1.2,-.3,9.6),(3.4,-.8,10.6)],[.24,.2,.17,.15],rusty(STEELD,.5,2),7,sway=.4);k.rbox((3.6,-.9,8.7),(1.3,1.0,3.4),H('2f3336'),.2,(0,.25,0),sway=.4)
for i,c in enumerate((RED,YEL,GREEN)):k.lathe([(.42,0),(.44,.3),(.40,.3)],INK,10,M=T(3.6-.25*(1-i),-1.4,9.7-i*1.0)@FRONT);k.lathe([(.38,.06),(0,.16)],mix(c,INK,.0 if i==1 else .55),10,M=T(3.6-.25*(1-i),-1.4,9.7-i*1.0)@FRONT,emit=1 if i==1 else 0,sway=.8)
k.done()
k=P('StartArch',.45)                     # vao livre de 28 m; duas colunas de carros sao postas pela cena
A=rusty(H('4b4f57'),.42,3,.4)
for s in(-1,1):lattice(k,(s*15.4,0,-.5),(s*15.4,0,14.5),2.2,2.0,6,.17,A);k.rbox((s*15.4,0,.2),(3.6,3.6,1.0),H('8d8a86'),.2)
lattice(k,(-16,0,13.6),(16,0,13.6),2.0,2.0,13,.16,A)
for f in(0,math.pi):
    M=Matrix.Rotation(f,4,'Z');k.rbox((0,-1.35,13.4),(25,.3,4.4),rusty(H('c23a26'),.28,9,.25),.25,M=M,sway=.5);k.rbox((0,-1.52,13.4),(24,.08,3.6),H('3a1c1a'),.1,M=M);[icon(k,n,1.35,(x,-1.72,13.4),c,.13,M=M,emit=1) for n,x,c in(('chave',-8,H('38e8ff')),('pneu',-4,H('ff8a2a')),('raio',0,H('ffe05a')),('pneu',4,H('ff8a2a')),('ima',8,H('ff3d5a')))]
    for i in range(24):k.blob((-12.1+i*1.052,-1.62,15.35),.17,GLOW,1,0,M=M,emit=1);k.blob((-12.1+i*1.052,-1.62,11.45),.17,GLOW,1,0,M=M,emit=1)
k.done(38)
# ---------- caramelo, o vira-lata do ferro-velho (frente = -Y) ----------
CA,CAD,CAL=H('d9924a'),H('a8632c'),H('f7e0bd')
k=P('DogBody',.5);fur=lambda v,t:mix(CAD,CA,.35+.65*t)
k.lathe([(0,0),(3.3,0),(3.9,1.2),(3.7,3.2),(2.9,5.6),(2.3,7.6),(1.9,9),(0,9.4)],fur,22);k.blob((0,-2.0,5.0),(1.9,1.5,3.4),CAL,3,.03)
for s in(-1,1):k.blob((s*3.2,-.6,1.9),(1.6,2.8,2.1),fur,3,.02);k.tube([(s*1.5,-1.9,6),(s*1.6,-2.9,3),(s*1.6,-3.0,.7)],[1.05,.8,.75],fur,12);k.blob((s*1.6,-3.6,.55),(.95,1.3,.6),CAL,2,0);k.blob((s*3.2,-3.0,.6),(1.0,1.4,.6),CAL,2,0)
k.lathe([(2.15,8.0),(2.35,8.35),(2.15,8.7)],RED,20,sway=.5);k.lathe([(.55,0),(.55,.14),(0,.15)],YEL,12,M=T(0,-2.45,7.7)@FRONT,sway=1);k.done()
k=P('DogHead',.45,False);k.blob((0,0,1.6),(2.5,2.3,2.2),fur,3,.02);k.blob((0,-2.2,.9),(1.35,1.6,1.05),CAL,3,.02);k.blob((0,-3.65,1.45),(.55,.4,.42),INK,2,0,sway=1);smile(k,(-.45,-3.4,.55),.45,.35,.08,CAD);smile(k,(.45,-3.4,.55),.45,.35,.08,CAD);k.rbox((.25,-3.35,-.25),(.75,.35,1.3),H('f0707a'),.17,(.25,0,.08),sway=.5)
for s in(-1,1):k.blob((s*2.25,.1,1.7),(.55,1.1,1.75),CAD,3,.03);k.blob((s*.95,-1.95,2.4),(.72,.42,.78),(1,1,.97),2,0,sway=.8);k.rbox((s*.95,-2.0,3.4),(1.1,.4,.26),CAD,.12,(0,-s*.22,0))
k.done()
k=P('DogPupil',.1,False)
for s in(-1,1):k.blob((s*.95,-2.32,2.4),(.36,.16,.42),INK,2,0,sway=1);k.blob((s*.95+.13,-2.46,2.58),(.11,.05,.12),WHITE,1,0,emit=1)
k.done()
k=P('DogTail',.3,False);k.tube([(0,0,0),(.6,1.6,.6),(1.0,2.6,2.0),(.6,2.8,3.4)],[.6,.5,.4,.14],lambda v,t:mix(CA,CAL,max(0,t*2-1)),9);k.done()
finish('FV_',OUT,BL,PREV if PREV!='-' else '',[['Car_A','Car_B','Car_C','Car_D','Car_E','Car_F','CarOpen','CarL_A','CarL_D','Bale_A','Bale_B','Tyre','TyreStack','TyreWall','Barrel_A','BarrelDown','Cone','Engine'],['Washer','OldFridge','Toilet','OldTV','Pipes','Heap_A','Heap_B','Heap_C','Cont_A','Cont_B','Bus','Fence_A','CraneBase','CraneTurret','CraneBoom','Magnet','Shack','Press'],['WaterTower','Pole','Tanker','Arrow','Neon_Ima','Neon_Pata','Neon_Pneu','Neon_Raio','TrafficLight','StartArch','DogBody','DogHead','DogPupil','DogTail']],'Kit do Ferro-Velho em 8 (Gasoline), gerado por ArtSource/FerroVelho/kit.py')
