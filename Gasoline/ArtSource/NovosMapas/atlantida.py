# Kit de Atlantida, todo procedural (sementes fixas: mude o numero e sai outra peca). Uso: blender --background --python atlantida.py -- <saida.fbx> <saida.blend> <previas ou ->
# Frente = -Y, pe no chao. uv.x = balanco da corrente (o material do mapa liga o vento), uv.y = luz propria + 2 x material.
import sys,os
sys.path.insert(0,os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','Comum'))
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from novolib import *
OUT,BL,PREV=[os.path.abspath(a) if a!='-' else a for a in sys.argv[-3:]]
MARB,MARD,GOLD,MOSS,MOSSD,VERD,SAND,ROCK,ROCKD,WOOD,WOODD,INK,WHITE=map(H,'f1e6c8 b9ab88 e8b53a 4f9d86 2f6f66 5fc2a8 d8c493 8f8a78 565a5c 7a553a 4a3428 1a1420 fdf8ea'.split())
def P(n,ao=.6,g=True,tx=0):
    k=K('AT_'+n,g,ao,tx);k.seg=1;return k
def nz(v,s):return noise.noise(Vector(v)*s)
def musgo(c,z0=0,alt=5,s=.35):
    """Pedra com limo: mais verde perto do chao e nas manchas do ruido."""
    def f(v,t):
        q=max(0,1-(v.z-z0)/alt)*.55+nz(v,s)*.7+.05;return mix(mix(mul(c,.8),mul(c,1.06),t),MOSS,max(0,min(.75,q)))
    return f
# ---------- arquitetura ----------
def coluna(k,x,y,z,r,h,seed=0,quebra=None,base=True):
    """Coluna canelada com base e capitel; quebra = altura onde partiu (topo irregular)."""
    n=14;H1=quebra or h;R=random.Random(seed);Z=[0,1.15,H1*.5]+([] if quebra else [H1-.75])+[H1];vs=[];L=len(Z)-1   # aneis fora da base e do capitel: dentro deles a oclusao assada daria preto
    for i,zz in enumerate(Z):
        q=r*(1-.16*zz/h)*(1+.03*math.sin(zz/h*3.1))
        for j in range(n):
            a=2*math.pi*j/n;f=q*(1 if j%2 else .87);dz=(R.uniform(-.9,.5) if quebra and i==L else 0);vs.append((x+math.cos(a)*f,y+math.sin(a)*f,z+zz+dz))
    vs.append((x,y,z+H1-(.8 if quebra else 0)))
    k.add(vs,[(i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j) for i in range(L) for j in range(n)]+[(L*n+j,L*n+(j+1)%n,(L+1)*n) for j in range(n)],musgo(MARB,z,h*.22),tex=MARMORE)
    if base:k.lathe([(r*1.45,-.1),(r*1.45,.4),(r*1.02,.95)],musgo(MARB,z,2),10,c=(x,y,z),tex=MARMORE)
    if not quebra:k.lathe([(r*.86,-.6),(r*1.22,-.05),(r*1.25,.1)],MARB,10,c=(x,y,z+h),tex=MARMORE);k.rbox((x,y,z+h+.3),(r*2.7,r*2.7,.45),MARB,0,tex=MARMORE)
def degraus(k,w,d,n=3,h=.75,s=1.1):
    for i in range(n):k.rbox((0,0,-.4+i*h+h/2-(1 if i==0 else 0)),(w-i*s*2,d-i*s*2,h+(2 if i==0 else 0)),musgo(mul(MARB,.94+.03*i),0,3),.12,tex=MARMORE)
def templo(n,ruina,seed):
    k=P(n,.6,tx=MARMORE);w,d,h=17,22,10;R=random.Random(seed);degraus(k,w+3.5,d+3.5);z=1.7
    xs=[-w/2+1.2+i*(w-2.4)/3 for i in range(4)];ys=[-d/2+1.2+i*(d-2.4)/4 for i in range(5)]
    for i,x in enumerate(xs):
        for j,y in enumerate(ys):
            if 0<i<3 and 0<j<4:continue
            if ruina and R.random()<.42:
                if R.random()<.8:coluna(k,x,y,z,.95,h,R.random()*99,R.uniform(1.6,7))
                continue
            coluna(k,x,y,z,.95,h)
    t=z+h+.5
    k.rbox((0,1,z+4),(w*.46,d*.5,8),musgo(mul(MARB,.86),z,4),.1,tex=CANTARIA);k.add([(-1.5,1-d*.25-.06,z),(1.5,1-d*.25-.06,z),(1.5,1-d*.25-.06,z+5.4),(-1.5,1-d*.25-.06,z+5.4)],[(0,1,2,3)],H('0f3a4a'))
    if not ruina:
        k.rbox((0,0,t+.6),(w,d,1.2),musgo(MARB,t-3,4),.1,tex=MARMORE);k.rbox((0,0,t+1.5),(w+1,d+1,.6),MARB,.12,tex=MARMORE)
        for s in(-1,1):
            for i in range(9):k.rbox((s*0+(-w/2+1+i*(w-2)/8),s*(d/2+.05),t+.6),(.7,.16,.9),GOLD,0,sway=0)
        a,b,q=w/2+.7,d/2+.7,t+1.8;ap=q+4.4
        for s in(-1,1):
            for i in range(4):
                x0,x1=a*(1-i/4),a*(1-(i+1)/4);z0,z1=q+4.4*i/4,q+4.4*(i+1)/4-.1;k.add([(s*x0,-b,z0),(s*x0,b,z0),(s*x1,b,z1),(s*x1,-b,z1)],[(0,1,2,3)],lambda v,t:mix(mul(VERD,.62),mul(VERD,1.05),t),tex=TELHA)
            k.add([(-a,s*(b-.5),q),(a,s*(b-.5),q),(0,s*(b-.5),ap-.2)],[(0,1,2)],mul(MARB,.96),tex=MARMORE)
            k.lathe([(0,0),(1.25,0),(1.25,.18),(0,.3)],GOLD,16,M=Matrix.Translation((0,s*(b-.5),q+1.7))@Matrix.Rotation(-s*math.pi/2+math.pi if s<0 else -math.pi/2,4,'X'));k.tube([(-a,s*(b-.3),q),(0,s*(b-.3),ap),(a,s*(b-.3),q)],.28,MARB,6,tex=MARMORE)
        k.blob((0,-b,ap+.5),(.7,.5,.9),GOLD,2,.1)
    else:
        k.rbox((-w*.2,-d/2+1.2,t+.6),(w*.55,2.4,1.2),musgo(MARB,t-3,4),.12,(0,.03,0),rough=.12,tex=MARMORE);k.rbox((w/2-1.2,d*.2,t+.6),(2.4,d*.5,1.2),musgo(MARB,t-3,4),.12,rough=.12,tex=MARMORE)
        for i in range(7):k.rbox((R.uniform(-w*.6,w*.6),-d/2-R.uniform(1.5,5),.3),(R.uniform(1,2.6),R.uniform(1,2),R.uniform(.8,1.5)),musgo(MARB,0,2),.15,(R.uniform(-.4,.4),R.uniform(-.4,.4),R.random()*3),rough=.18,tex=MARMORE)
        T=Matrix.Translation((w*.62,-2,1))@Matrix.Rotation(1.5,4,'X');s0=len(k.v);coluna(k,0,0,0,.95,7.5,5,7.5);
        for i in range(s0,len(k.v)):k.v[i]=T@k.v[i]
    k.done()
templo('Templo_A',0,1);templo('Templo_B',1,7);templo('Templo_C',1,23)
def torre(n,h,r,teto,seed):
    """Torre com cupula: aneis dourados, janelas acesas em arco e limo subindo."""
    k=P(n,.55,tx=REBOCO);c=MARB;Z=[-3,0,1.2,h*.22,h*.31,h*.39,h*.55,h*.63,h*.71,h*.85,h-1.4];q=[1.35,1.3,1.12,1.06,1.02,.99,.96,.94,.92,.90,.88]   # os aneis dourados ficam entre os pontos: dentro deles a oclusao assada daria preto
    k.lathe([(r*q[i],z) for i,z in enumerate(Z)],musgo(c,0,h*.6,.2),16,tex=CANTARIA)
    for z,s in((h*.35,1.06),(h*.67,.98),(h-.5,.98)):k.lathe([(r*s*.94,-.35),(r*s*1.08,-.3),(r*s*1.1,.2),(r*s*.94,.35)],GOLD,16,c=(0,0,z))
    for l,(z,m) in enumerate(((h*.14,4),(h*.46,6),(h*.76,6))):
        for i in range(m):
            a=2*math.pi*(i+.5*(l%2))/m;rr=r*(1.09,.985,.915)[l];T=Matrix.Rotation(a,4,'Z')@Matrix.Translation((0,-rr-.04,z));w=r*.22;pt=[(-w,0,0),(w,0,0)]+[(w*math.cos(math.pi*j/6),0,w*2.2+w*math.sin(math.pi*j/6)) for j in range(7)]
            k.add(pt,[tuple(range(9))],H('ffe08a'),T,emit=.85);k.tube([(-w*1.15,-.05,0)]+[(-w*1.15*math.cos(math.pi*j/4),-.05,w*2.2+w*1.15*math.sin(math.pi*j/4)) for j in range(5)]+[(w*1.15,-.05,0)],w*.24,MARB,3,cap=False,M=T,tex=MARMORE);k.rbox((0,-.15,-.15),(w*3,.6,.3),MARB,0,M=T,tex=MARMORE)
    if teto==0:  # cupula canelada
        n2=16;vs=[];pr=[(1.05,0),(1.12,.22),(1.02,.55),(.72,.95),(.34,1.25),(.1,1.5)]
        for rr,zz in pr:
            for j in range(n2):a=2*math.pi*j/n2;f=1+.05*(1 if j%2 else -1);vs.append((r*rr*f*math.cos(a),r*rr*f*math.sin(a),h+zz*r))
        k.add(vs,[(i*n2+j,i*n2+(j+1)%n2,(i+1)*n2+(j+1)%n2,(i+1)*n2+j) for i in range(5) for j in range(n2)]+[tuple(5*n2+j for j in range(n2))],lambda v,t:mix(mul(VERD,.6),mul(VERD,1.12),t));k.tube([(0,0,h+1.45*r),(0,0,h+1.45*r+3)],[.35,.08],GOLD,6);k.blob((0,0,h+1.62*r),(.7,.7,.7),GOLD,1,0)
    else:  # telhado de concha em espiral
        vs=[];n2=14;T=30
        for i in range(T+1):
            u=i/T;a=u*math.pi*5;R0=r*1.08*(1-u)**.9;cc=Vector((math.cos(a)*R0*.42,math.sin(a)*R0*.42,h+u*r*3.4));rr=R0*.72+.06
            for j in range(8):b=2*math.pi*j/8;vs.append(cc+Vector((math.cos(a)*math.cos(b)*rr,math.sin(a)*math.cos(b)*rr,math.sin(b)*rr*.75)))
        k.add(vs,[(i*8+j,i*8+(j+1)%8,(i+1)*8+(j+1)%8,(i+1)*8+j) for i in range(T) for j in range(8)],lambda v,t:mix(H('ffd9b0'),H('f08fa8'),abs(math.sin(t*16))))
    k.done()
torre('Torre_A',20,4.4,0,1);torre('Torre_B',27,3.8,1,2);torre('Torre_C',14,5.0,0,3)
k=P('Coluna_A',tx=MARMORE);k.rbox((0,0,.1),(4,4,1.4),musgo(MARB,0,2),.12,tex=MARMORE);coluna(k,0,0,.8,1.3,14);k.done()
k=P('Coluna_B',tx=MARMORE);k.rbox((0,0,.1),(4,4,1.4),musgo(MARB,0,2),.12,tex=MARMORE);coluna(k,0,0,.8,1.3,14,3,6.5);k.rbox((3.4,-1,.4),(1.6,2,1.4),musgo(MARB,0,2),.2,(.3,.2,.6),rough=.2,tex=MARMORE);k.done()
def arco_pedra(n,seed,w,h):
    """Arco natural: tubo grosso deformado por ruido, com coral pendurado."""
    k=P(n,.55,tx=ROCHA);b=[];N=15
    for i in range(N):
        a=math.pi*i/(N-1);x=-math.cos(a)*w;z=math.sin(a)*h-1;r=3.4-1.3*math.sin(a)+nz((x+seed*9,z,0),.2)*1.4;b.append(((x,nz((x,seed*5,z),.12)*2.4,z),(r,r*1.05,r)))
    escultura(k,b,lambda v,t:mix(mix(ROCKD,mul(ROCK,1.12),t),MOSS,max(0,min(.7,nz(v,.22)*1.5+.1))),900,.6,tex=ROCHA)
    k.done()
arco_pedra('Arco_A',1,11,14);arco_pedra('Arco_B',4,8,9)
def rocha(n,seed,s):
    k=P(n,.55,tx=ROCHA);R=random.Random(seed);b=[((R.uniform(-1,1)*s,R.uniform(-1,1)*s*.8,R.uniform(0,.5)*s),(s*R.uniform(.6,1),s*R.uniform(.6,1),s*R.uniform(.5,1.1)),(0,0,R.random()*3)) for _ in range(5)]
    escultura(k,b,lambda v,t:mix(mix(ROCKD,mul(ROCK,1.15),t),MOSS,max(0,min(.8,nz(v,.4)*1.4+.15))),260,.25*s/2,tex=ROCHA);k.done()
rocha('Rocha_A',2,2.2);rocha('Rocha_B',9,3.4)
# ---------- coral: cresce por regras ----------
def galho(n,c,c2,seed,alt=4.6,gr=4,ab=.62):
    """Coral ramificado: cada galho se divide em dois ou tres, mais fino e mais aberto, com ponta clara."""
    k=P(n,.5);R=random.Random(seed)
    def cresce(p,d,r,l,g):
        q=p+d*l+Vector((0,0,l*.12));m=(p+q)/2+Vector((R.uniform(-.1,.1),R.uniform(-.1,.1),0))*l
        k.tube([p,q],[r,r*.76],lambda v,t:mix(mix(mul(c,.62),c,min(1,v.z/alt*1.4)),c2,max(0,v.z/alt-.62)*1.9),5,cap=False,tex=CORAL)
        if g==0:k.blob(q,(r*.98,)*3,c2,1,0,tex=CORAL);return
        a0=R.random()*6.3;m=3 if g==gr or R.random()<.25 else 2
        for i in range(m):
            a=a0+i*2*math.pi/m+R.uniform(-.4,.4);x=d.orthogonal().normalized();y=d.cross(x);e=(d+(x*math.cos(a)+y*math.sin(a))*ab*R.uniform(.8,1.25)).normalized();e.z=max(e.z,.12);cresce(q-d*r*.4,e.normalized(),r*.76,l*R.uniform(.7,.9),g-1)
    cresce(Vector((0,0,-.5)),Vector((0,0,1)),alt*.105,alt*.30,gr);k.blob((0,0,-.1),(alt*.24,alt*.24,alt*.09),mul(c,.55),1,.2,tex=ROCHA);k.done()
galho('Galho_A',H('ff5f57'),H('ffd9c2'),3,gr=3);galho('Galho_B',H('b45cf2'),H('f1d2ff'),8,5.4,3,.5);galho('Galho_C',H('ff9f3e'),H('fff0b8'),14,3.8,3,.8)
def leque(n,c,seed,s=4.2):
    """Gorgonia: lamina rendada em leque, com nervuras de verdade."""
    k=P(n,.45,False);R=random.Random(seed);N=15;M=5;vs=[];w=lambda v,t:t*.5
    for i in range(M+1):
        for j in range(N+1):
            a=math.pi*(.5+(j/N-.5)*.92);r=s*(.08+.92*i/M)*(1 if i<M else 1+.10*math.sin(j*2.3+seed)+R.uniform(-.05,.05));vs.append((math.cos(a)*r,math.sin(j*.9+i*.5)*.16*i/M*s*.25,math.sin(a)*r+.2))
    k.add(vs,[(i*(N+1)+j,i*(N+1)+j+1,(i+1)*(N+1)+j+1,(i+1)*(N+1)+j) for i in range(M) for j in range(N)],lambda v,t:mix(mul(c,.6),mix(c,WHITE,.22),t),sway=w,tex=CORAL)
    for j in range(0,N+1,3):k.tube([(vs[i*(N+1)+j][0],vs[i*(N+1)+j][1]-.03,vs[i*(N+1)+j][2]) for i in range(M+1)],[.16,.12,.09,.07,.05,.03],mul(c,.62),4,cap=False,sway=w,tex=CORAL)
    k.tube([(0,0,-.6),(0,0,.5)],[.32,.2],mul(c,.5),6,tex=CORAL);k.done()
leque('Leque_A',H('ff4f8f'),1);leque('Leque_B',H('ffb52e'),5,5.2);leque('Leque_C',H('7c6bff'),9,3.6)
def esponja(n,c,seed):
    k=P(n,.6,tx=CORAL);R=random.Random(seed);m=5
    for i in range(m):
        a=i*2.4;d=.9+R.random()*.8 if i else 0;h=R.uniform(1.8,5) if i else 5.2;r=R.uniform(.42,.75);x,y=math.cos(a)*d,math.sin(a)*d;lx,ly=math.cos(a)*h*.14,math.sin(a)*h*.14;T=Matrix.Translation((x,y,-.3))@Matrix(((1,0,lx/h,0),(0,1,ly/h,0),(0,0,1,0),(0,0,0,1)))
        k.lathe([(r*.7,0),(r*.92,h*.3),(r*.86,h*.6),(r*1.12,h*.92),(r*1.18,h),(r*.92,h+.05),(r*.72,h*.9),(0,h*.72)],lambda v,t,z=h:mix(mul(c,.55),mix(c,WHITE,.35),t) if (v.x-x-lx)**2+(v.y-y-ly)**2>(r*.8)**2 or v.z<z*.6 else mul(c,.3),9,M=T,tex=CORAL)
    k.done()
esponja('Esponja_A',H('ffce3a'),2);esponja('Esponja_B',H('ef6bc0'),6)
def cerebro(n,c,seed):
    k=P(n,.55);b=bmesh.new();bmesh.ops.create_icosphere(b,subdivisions=3,radius=1)
    for v in b.verts:
        s=v.co.copy();g=math.sin((noise.noise(s*2.2+Vector((seed,0,0)))*3+noise.noise(s*4.4)*1.2)*7);v.co=Vector((s.x*2.4,s.y*2.2,s.z*1.8))*(1+.045*g)
        if v.co.z<-.4:v.co.z=-.4
    def f(v,t):
        s=Vector((v.x/2.4,v.y/2.2,v.z/1.8)).normalized();g=math.sin((noise.noise(s*2.2+Vector((seed,0,0)))*3+noise.noise(s*4.4)*1.2)*7);return mix(mul(c,.45),mix(c,WHITE,.25),(g*.5+.5)*(.45+.55*t))
    k.bm(b,f);k.done()
cerebro('Cerebro_A',H('37c9a4'),1);cerebro('Cerebro_B',H('f07f5a'),5)
k=P('Mesa',.6,tx=CORAL);R=random.Random(3)
for i,(z,r,x,y) in enumerate(((1.5,2.8,0,0),(2.5,2.2,1.2,.4),(3.4,1.5,-.3,-.5))):
    k.tube([(x*.2,y*.2,-.4),(x*.6,y*.6,z*.6),(x,y,z)],[.42,.32,.6],mul(H('4fb0d8'),.6),7,cap=False,tex=CORAL);vs=[];N=18
    for q,h in((.18,-.28),(1,.0),(.96,.16),(0,.02)):
        for j in range(N):a=2*math.pi*j/N;w=1+.10*math.sin(j*1.7+i)+.06*math.sin(j*4.1);vs.append((x+math.cos(a)*r*q*w,y+math.sin(a)*r*q*w,z+h))
    k.add(vs,[(a*N+j,a*N+(j+1)%N,(a+1)*N+(j+1)%N,(a+1)*N+j) for a in range(3) for j in range(N)],lambda v,t:mix(mul(H('3f8fd0'),.6),H('a9ecf5'),t),tex=CORAL)
k.done()
def anemona(n,c,c2):
    k=P(n,.5,False);k.lathe([(1.2,-.3),(1.05,.5),(1.25,1.0),(.8,1.15),(0,1.05)],lambda v,t:mix(mul(c2,.55),c2,t),14,tex=PELE)
    for i in range(16):
        a=i*2.39996;d=.25+.85*math.sqrt(i/16);x,y=math.cos(a),math.sin(a);k.tube([(x*d,y*d,1),(x*d*1.35,y*d*1.35,1.9),(x*d*1.9,y*d*1.9,2.5+.3*math.sin(i))],[.13,.12,.07],lambda v,t:mix(c,WHITE,t*.7),4,sway=lambda v,t:t*.8,tex=PELE)
    k.done()
anemona('Anemona_A',H('ff7fb8'),H('8a3fb0'));anemona('Anemona_B',H('7ef0c0'),H('e8683f'))
def kelp(n,seed,m,h):
    """Floresta de alga: fitas torcidas com nervura e folhas alternadas."""
    k=P(n,.4,False);R=random.Random(seed);G=[H('2f9a5c'),H('4fb35a'),H('8fae3f')]
    for i in range(m):
        x,y=R.uniform(-1.8,1.8),R.uniform(-1.8,1.8);H1=h*R.uniform(.65,1.05);a=R.random()*6.3;N=8;vs=[];c=G[i%3];w=R.uniform(.45,.7)
        for j in range(N+1):
            u=j/N;t=a+u*2.6;cx=x+math.sin(u*5+i)*.55*u;cy=y+math.cos(u*4+i)*.55*u;ww=w*(1-u**3)*(1+.18*math.sin(j*2.4));vs+=[(cx-math.cos(t)*ww,cy-math.sin(t)*ww,u*H1-.4),(cx+math.cos(t)*ww,cy+math.sin(t)*ww,u*H1-.4)]
        f=lambda v,t:mix(mul(c,.42),mix(c,H('e6f07a'),.35),t);k.add(vs,[(j*2,j*2+1,j*2+3,j*2+2) for j in range(N)],f,sway=lambda v,t:t,tex=FOLHA)
        for j in range(1,N-1):
            u=j/N;s=1 if j%2 else -1;cx=x+math.sin(u*5+i)*.55*u;cy=y+math.cos(u*4+i)*.55*u;q=a+u*2.6+1.2*s;z=u*H1;L=1.5*(1-u*.4);k.add([(cx,cy,z),(cx+math.cos(q-.25)*L*.6,cy+math.sin(q-.25)*L*.6,z+.75),(cx+math.cos(q)*L*1.25,cy+math.sin(q)*L*1.25,z+1.15),(cx+math.cos(q+.25)*L*.6,cy+math.sin(q+.25)*L*.6,z+.45)],[(0,1,2,3)],mix(mul(c,.7),c,u),sway=u,tex=FOLHA)
    k.done()
kelp('Alga_A',1,5,13);kelp('Alga_B',4,4,8);kelp('Alga_C',8,6,18)
k=P('Concha',.55)
for s,a in((-1,0),(1,-.95)):
    vs=[];N=17;M=5;T=Matrix.Translation((0,1.5,.35))@Matrix.Rotation(a,4,'X')
    for i in range(M+1):
        u=i/M
        for j in range(N):q=math.pi*(j/(N-1));f=(1+.07*(1 if j%2 else -1)*u)*2.6*u;vs.append((math.cos(q)*f,-math.sin(q)*f*1.05,s*(math.sin(u*math.pi*.5)*.0+.75*math.sin(u*math.pi)*.9+.05*(j%2))))
    k.add(vs,[(i*N+j,i*N+j+1,(i+1)*N+j+1,(i+1)*N+j) for i in range(M) for j in range(N-1)],lambda v,t:mix(H('c98fd0'),H('fff0f4'),min(1,math.hypot(v.x,v.y-1.5)/2.6)),T,tex=LISO)
k.blob((0,-.1,.75),(.62,.62,.62),WHITE,3,0,sway=.0,emit=.55);k.done()
k=P('Estrela',.4)
for i in range(5):
    a=i*1.2566;k.tube([(0,0,.22),(math.cos(a)*.8,math.sin(a)*.8,.2),(math.cos(a)*1.6,math.sin(a)*1.6,.08)],[.42,.3,.08],lambda v,t:mix(H('ff7a3a'),H('ffc06a'),t),7,tex=CORAL)
k.done()
# ---------- bichos ----------
def peixe(n,c,c2,c3,alto=1):
    k=P(n,.35,False);S=[(-1.5,.06,.10),(-1.25,.26,.42),(-.7,.42,.78),(0,.42,.90),(.7,.26,.62),(1.25,.10,.26),(1.45,.07,.2)];N=10
    def f(v,t):
        b=math.sin(v.y*4.2+1.2);return mix(mix(c2,c,min(1,t*1.5)),WHITE if b>.55 else c,.9 if b>.55 else 0) if v.y>-1.0 else mix(c,c2,.35)
    loft(k,[((0,y,0),(w,0,0),(0,0,h*alto)) for y,w,h in S],f,N,tex=0,sway=.18)
    k.add([(0,1.35,.1),(0,2.35,1.0*alto),(0,2.05,0),(0,2.35,-1.0*alto),(0,1.35,-.1)],[(0,1,2),(0,2,4),(4,2,3)],c3);k.add([(0,-.6,.72*alto),(0,.1,1.45*alto),(0,1.0,1.1*alto),(0,1.1,.4*alto)],[(0,1,2,3)],c3);k.add([(0,-.1,-.8*alto),(0,.6,-1.3*alto),(0,.9,-.5*alto)],[(0,1,2)],c3)
    for s in(-1,1):k.add([(s*.40,-.55,-.05),(s*.95,.05,-.35),(s*.75,.25,.1)],[(0,1,2)],c3);k.blob((s*.30,-1.02,.18),(.10,.17,.17),WHITE,1,0);k.blob((s*.37,-1.07,.18),(.06,.10,.10),INK,1,0)
    k.done()
peixe('Peixe_A',H('ff8a1f'),H('ffd77a'),H('e2541a'));peixe('Peixe_B',H('2f8fe8'),H('bfeaff'),H('ffd23a'),1.35);peixe('Peixe_C',H('f04f6a'),H('ffc6cf'),H('a8265a'),.8)
k=P('Baleia',.45,False,tx=PELE);BL1,BL2=H('3f74a6'),H('e2eef0')
S=[(-24,1.2,.8,-1.0),(-22.5,5.0,3.6,-.6),(-18,8.0,6.4,0),(-10,9.2,7.8,.2),(0,8.2,7.2,.3),(9,5.6,5.2,.8),(16,3.0,3.0,1.6),(22,1.5,1.4,2.4),(25,.9,.6,2.8)]
loft(k,[((0,y,z),(w,0,0),(0,0,h)) for y,w,h,z in S],lambda v,t:mix(BL2,BL1,max(0,min(1,(v.z+2.2-nz(v,.2)*2+max(0,v.y)*.05)*1.1))),22,tex=PELE)
for i in range(9):  # sulcos da garganta
    x=(i-4)*1.5;k.tube([(x*.75,-22.3,-3.0+abs(i-4)*.35),(x,-17,-5.9+abs(i-4)**2*.12),(x*1.05,-9,-7.2+abs(i-4)**2*.13),(x*.9,-2,-6.5+abs(i-4)**2*.12)],[.05,.16,.16,.04],mul(BL2,.72),5,tex=PELE)
for s in(-1,1):
    loft(k,[((s*7,-11,-2.5),(0,3,0),(0,.0,.9)),((s*12,-8,-5),(0,2.8,0),(0,0,.55)),((s*17,-4,-7),(0,1.6,0),(0,0,.3)),((s*19,-2,-7.6),(0,.4,0),(0,0,.1))],lambda v,t:BL1,8,tex=PELE)
    loft(k,[((s*.6,24,2.7),(0,1.8,0),(0,0,.6)),((s*5,26.5,3.2),(0,2.2,0),(0,0,.4)),((s*9.5,29.5,3.8),(0,.9,0),(0,0,.15))],lambda v,t:BL1,8,tex=PELE)
    k.blob((s*7.55,-17.6,-.8),(.7,1.0,1.0),mul(BL1,.6),2,0);k.blob((s*8.1,-17.7,-.8),(.35,.55,.55),INK,2,0,sway=0);k.blob((s*8.35,-17.95,-.5),(.12,.18,.18),WHITE,1,0,emit=.9)
    k.tube([(s*1.0,-24.3,-1.2),(s*5.2,-22.2,-1.9),(s*8.0,-18.2,-2.6)],[.1,.16,.1],mul(BL1,.55),5)
loft(k,[((0,8,5.5),(.5,0,0),(0,2.2,0)),((0,9.5,7.6),(.3,0,0),(0,1.4,0)),((0,11,9),(.1,0,0),(0,.4,0))],lambda v,t:BL1,8,tex=PELE);k.done()
# ---------- naufragio: casco de tabuas rasgado, com mastro caido. 46 m, proa em -Y ----------
k=P('Naufragio',.55,tx=TABUA);R=random.Random(11);Ns=13;Mr=6
def cav(i,j):
    u=i/(Ns-1);y=-23+46*u;w=8.2*math.sin(math.pi*min(1,(u*.92+.10)))**.55;a=j/Mr;q=a*math.pi*.5;return Vector((math.sin(q)*w,y,-math.cos(q)*6+6+a**3*4.5+(max(0,.25-u)*18+max(0,u-.8)*16)*a))
for s in(-1,1):
    for i in range(Ns-1):
        for j in range(Mr):
            buraco=(s>0 and 4<=i<=7 and j>=2 and R.random()<.8) or R.random()<.10
            if buraco:continue
            for e in range(2):
                a,b=j+e*.5,j+e*.5+.46;q=[cav(i,a),cav(i+1,a),cav(i+1,b),cav(i,b)];o=R.uniform(-.12,.12);k.add([(s*(v.x+o),v.y,v.z) for v in q],[(0,1,2,3)],mix(mix(WOODD,WOOD,R.random()),MOSS,max(0,.5-j*.12)*R.random()),tex=TABUA)
    for i in range(1,Ns-1):k.tube([(s*(cav(i,j).x-.35),cav(i,j).y,cav(i,j).z+.1) for j in range(Mr+1)],[.5]*Mr+[.3],mul(WOODD,.9),5,tex=TABUA)
k.tube([cav(i,0)+Vector((0,0,-.3)) for i in range(Ns)],.6,WOODD,6,tex=TABUA)
for i in range(9):
    if R.random()<.7:y=-14+i*3.6;k.rbox((R.uniform(-1.5,1.5),y,7.4),(9,1.5,.35),mix(WOOD,MOSS,.25),0,(0,R.uniform(-.2,.2),R.uniform(-.1,.1)),tex=TABUA)
k.rbox((0,18,13),(11,7.5,5),mix(WOOD,MOSS,.2),.2,tex=TABUA)
for x in(-3.4,0,3.4):k.rbox((x,21.8,13.2),(1.8,.2,2),H('ffd98a'),0,emit=.55);k.rbox((x,21.9,13.2),(.2,.3,2.2),WOODD,0)
k.tube([(0,-2,1),(1,-3,14),(3.4,-5,27)],[.9,.75,.5],WOOD,8,tex=TABUA);k.tube([(-6.5,-4.5,19),(9,-4.6,22.5)],.35,WOOD,6,tex=TABUA);k.tube([(0,9,1),(7,12,8),(17,16,2)],[.8,.7,.5],WOOD,7,tex=TABUA)
k.add([(-5.5,-4.8,19),(-1.5,-5.1,19.9),(-2,-4.2,12.5),(-4.8,-3.8,14.5)],[(0,1,2,3)],H('d9cfa8'),sway=lambda v,t:(1-t)*.7);k.add([(3,-5,21),(8.4,-5,22.2),(7.4,-4,15),(5.6,-4.4,13),(3.4,-4,16.5)],[(0,1,2,3,4)],H('d9cfa8'),sway=lambda v,t:(1-t)*.7)
k.done()
# ---------- polvo ----------
SK,SKD,SPOT,BEL=H('ff5596'),H('c42c80'),H('d8307c'),H('ffb0d0')
def couro(v,t):
    d=nz(v,.32)+nz(v,.9)*.35;c=mix(mul(SKD,.95),SK,min(1,t*1.5+.12));c=mix(c,SPOT,max(0,min(1,(d-.12)*7))*.8);return mix(c,mix(SK,H('ffd0a0'),.55),max(0,min(1,(nz(v+Vector((9,3,1)),.42)-.30)*9))*.75)
def anel(k,c,r,e,col,M=None):k.lathe([(r-e,.0),(r-e*.4,e*.6),(r+e*.4,e*.6),(r+e,.0)],col,16,M=Matrix.Translation(c)@(M or Matrix()),tex=PELE)
k=P('PolvoCabeca',.45,False,tx=PELE)
B=[((0,6.5,22),(13.2,15.5,14.5),(-.55,0,0)),((0,13,29),(10,11,10)),((0,1,10),(12.6,11.5,9)),((0,0,3),(11.5,11,5.5)),((0,-5,17),(8.5,7,7))]
for s in(-1,1):B+=[((s*7.0,-7.0,12.6),(5.5,4.9,6.0)),((s*7.4,-7.8,18.4),(5.2,3.4,2.4),(0,s*.34,0)),((s*4.6,-9.0,5.6),(4.4,3.0,3.2)),((s*11.5,2,8),(3.6,5,5))]
escultura(k,B,couro,3000,.55,liso=3,tex=PELE)
for s in(-1,1):
    k.blob((s*7.2,-9.6,12.6),(4.2,3.6,4.9),lambda v,t:mix(H('f4d9a0'),H('fff9e2'),t),3,0,sway=0,emit=.24)          # olho
    k.lathe([(4.6,.4),(4.95,-.3),(4.3,-.9)],mul(SPOT,.8),22,M=Matrix.Translation((s*7.2,-10.6,12.6))@Matrix.Diagonal((.98,1,1.16,1))@Matrix.Rotation(math.pi/2,4,'X'),tex=PELE)
    loft(k,[((s*2.4,-11.6,15.4),(0,.4,0),(0,0,.5)),((s*5,-13.4,17.2),(0,1.3,0),(0,0,1.3)),((s*8.6,-13.0,18.6),(0,1.4,0),(0,0,1.4)),((s*12.0,-9.6,19.2),(0,.6,0),(0,0,.7))],lambda v,t:mul(SKD,.75),9,tex=PELE)   # sobrancelha brava
k.tube([(-4.6,-11.2,3.6),(-2.4,-12.4,4.9),(0,-12.9,5.3),(2.4,-12.4,4.9),(4.6,-11.2,3.6)],[.3,.8,1.0,.8,.3],H('5a1440'),7)                              # boca virada para baixo
k.tube([(11,3,7),(15,1,6.2),(17.6,-2.4,7.4)],[2.6,2.1,1.7],SK,12,cap=False,tex=PELE);k.lathe([(1.7,0),(2.2,.3),(2.2,.8),(1.3,.6),(0,-.4)],lambda v,t:mix(H('5a1440'),BEL,t),12,M=Matrix.Translation((17.5,-2.3,7.4))@Matrix.Rotation(1.1,4,'Z')@Matrix.Rotation(math.pi/2,4,'X'),tex=PELE)
R=random.Random(5);bv=BVHTree.FromPolygons([v[:] for v in k.v],k.f)
for i in range(46):   # verrugas claras na testa e nas costas
    a=i*2.39996;e=R.uniform(.12,1.25);d=Vector((math.cos(a)*math.cos(e),math.sin(a)*math.cos(e),math.sin(e)));h=bv.ray_cast(Vector((0,6,20))+d*40,-d)
    if h[0] is None or (h[0].y<-5 and h[0].z<21):continue
    r=R.uniform(.5,1.35);k.blob(h[0],(r,r,r),mix(SK,H('ffd0a0'),.7),1,.05,tex=PELE)
# cone de transito: esta la desde sempre e ele nunca notou
T=Matrix.Translation((2.2,13.5,37.2))@Matrix.Rotation(.23,4,'Y')@Matrix.Rotation(-.18,4,'X');OR=H('f26a1b')
k.rbox((0,0,0),(14,14,1.3),OR,.4,M=T);k.lathe([(5.4,.6),(4.5,4.6)],OR,18,M=T);k.lathe([(4.5,4.6),(3.6,8.4)],WHITE,18,M=T);k.lathe([(3.6,8.4),(2.7,12)],OR,18,M=T);k.lathe([(2.7,12),(2.1,14.4)],WHITE,18,M=T);k.lathe([(2.1,14.4),(1.2,17.6),(.7,17.9),(0,17.9)],OR,18,M=T);k.u=[(.34,.16) if u[1]==0 else u for u in k.u];k.done()
# bau do tesouro: tabuas curvas, ferragem de bronze com rebites, moedas transbordando, meio enterrado na areia. Tampa separada (gira na dobradica)
BW,BD,BH=1.5,.98,1.45;BRZ=H('b8862f');BRZD=H('7d5520')
def madeira(v,t):return mix(mul(H('9a5f34'),.72+.3*t),H('c98a4e'),max(0,min(.6,nz((v.x*.5,v.y*3,v.z*3.5),1.0)+.25)))
k=P('Bau',.5,tx=TABUA)
for i in range(4):
    z=.02+i*BH/4;h=BH/4-.03
    for y in(-1,1):k.rbox((0,y*(BD-.07),z+h/2),(BW*2,.16,h),madeira,.03)
    for x in(-1,1):k.rbox((x*(BW-.07),0,z+h/2),(.16,BD*2-.2,h),madeira,.03)
k.rbox((0,0,.1),(BW*2-.1,BD*2-.1,.2),mul(WOODD,.8),.02)
for x in(-BW+.16,-.62,.62,BW-.16):
    k.rbox((x,-BD-.02,BH/2),(.22,.1,BH-.2),BRZ,.03,tex=LISO);k.rbox((x,BD+.02,BH/2),(.22,.1,BH-.2),BRZ,.03,tex=LISO)
    for z in(.3,.72,1.14):k.lathe([(.075,0),(.05,.05),(0,.06)],mix(BRZ,WHITE,.35),6,M=Matrix.Translation((x,-BD-.07,z))@Matrix.Rotation(math.pi/2,4,'X'),tex=LISO)
for y in(-1,1):k.rbox((0,y*(BD+.02),BH-.06),(BW*2+.1,.12,.18),BRZ,.03,tex=LISO);k.rbox((0,y*(BD+.02),.09),(BW*2+.1,.12,.2),BRZD,.03,tex=LISO)
for x in(-1,1):
    k.rbox((x*(BW+.02),0,BH-.06),(.12,BD*2+.1,.18),BRZ,.03,tex=LISO);k.rbox((x*(BW+.02),0,.09),(.12,BD*2+.1,.2),BRZD,.03,tex=LISO)
    k.tube([(x*(BW+.08),-.32,.95),(x*(BW+.26),-.3,.72),(x*(BW+.3),0,.62),(x*(BW+.26),.3,.72),(x*(BW+.08),.32,.95)],.06,BRZ,6,tex=LISO)
k.rbox((0,-BD-.1,1.02),(.62,.14,.62),mix(BRZ,GOLD,.6),.08,tex=LISO);k.blob((0,-BD-.19,1.08),(.1,.05,.1),INK,1,0,tex=LISO);k.rbox((0,-BD-.19,.93),(.07,.05,.2),INK,.01,tex=LISO)
R=random.Random(12);k.blob((0,0,1.02),(BW-.2,BD-.2,.5),lambda v,t:mix(H('c98a1c'),GOLD,t),1,.12,2.2,tex=LISO,emit=.12)
for i in range(30):
    a=R.uniform(0,6.28);r=R.random()**.5;x,y=math.cos(a)*r*(BW-.3),math.sin(a)*r*(BD-.28);z=1.12+.42*(1-r*r)
    k.lathe([(.17,-.03),(.17,.03),(0,.035)],mix(GOLD,H('fff0a0'),R.random()*.7),9,M=Matrix.Translation((x,y,z))@Matrix.Rotation(R.uniform(-.7,.7),4,'X')@Matrix.Rotation(R.uniform(-.7,.7),4,'Y'),tex=LISO,emit=.14)
for x,y,c in((-.7,-.35,'e23b52'),(.45,-.5,'2fc48f'),(.85,.1,'3f8ff0')):k.blob((x,y,1.5),(.17,.17,.15),H(c),1,0,tex=LISO,emit=.2)
k.blob((0,.2,-.12),(2.5,1.9,.42),lambda v,t:mix(SAND,H('efe0b4'),t),2,.14,.9,tex=AREIA);k.blob((-1.5,-1.0,.05),(.6,.5,.35),SAND,1,.1,tex=AREIA)
k.blob((1.75,-.95,.16),(.34,.3,.26),mix(ROCK,MOSS,.4),1,.2,tex=ROCHA)
for i in range(7):k.lathe([(.17,0),(.17,.05),(0,.055)],GOLD,9,M=Matrix.Translation((R.uniform(-1.6,1.4),-1.25-R.random()*.5,.24))@Matrix.Rotation(R.uniform(-.5,.5),4,'X'),tex=LISO,emit=.14)
k.done()
k=P('BauTampa',.45,False,tx=TABUA)   # origem na dobradica (fundo do bau); frente em -Y
def arco(r,x0,x1,col,n=8,**kw):
    vs=[]
    for x in(x0,x1):
        for j in range(n+1):a=math.pi*j/n;vs.append((x,-BD+math.cos(a)*r,.05+math.sin(a)*r*.82))
    m=n+1;fs=[(j,j+1,m+j+1,m+j) for j in range(n)]+[tuple(range(m))[::-1],tuple(range(m,2*m))]
    k.add(vs,[f[::-1] for f in fs],col,**kw)
for j in range(6):
    a0,a1=math.pi*j/6+.02,math.pi*(j+1)/6-.02;vs=[]
    for x in(-BW,BW):
        for a,r in((a0,BD),(a1,BD),(a1,BD-.14),(a0,BD-.14)):vs.append((x,-BD+math.cos(a)*r,.05+math.sin(a)*r*.82))
    k.add(vs,[(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7),(3,2,1,0),(4,5,6,7)],madeira)
for x in(-1,1):arco(BD-.05,x*(BW-.12)-.04,x*(BW-.12)+.04,madeira)
for x in(-BW+.16,-.62,.62,BW-.16):
    pts=[(x,-BD+math.cos(math.pi*j/9)*(BD+.03),.05+math.sin(math.pi*j/9)*(BD+.03)*.82) for j in range(10)];k.tube(pts,.1,BRZ,6,tex=LISO)
    for j in(2,4,6,8):a=math.pi*j/9;k.lathe([(.075,0),(.05,.05),(0,.06)],mix(BRZ,WHITE,.35),6,M=Matrix.Translation((x,-BD+math.cos(a)*(BD+.11),.05+math.sin(a)*(BD+.11)*.82))@Matrix.Rotation(math.pi/2-a,4,'X').inverted(),tex=LISO)
for y in(0,-2*BD):k.rbox((0,y,.04),(BW*2+.1,.14,.14),BRZ,.03,tex=LISO)
k.rbox((0,-2*BD-.06,-.02),(.34,.12,.4),GOLD,.05,tex=LISO)
k.done()
# saia: a membrana que liga a cabeca aos bracos. Angulos (Unity, graus, x para z) iguais aos do BlueprintAtlantida
k=P('PolvoSaia',.5,False,tx=PELE);ANG=(150,95,40,-20,-75,-130,190);B=[((0,0,1.5),(12.5,12.5,6))]
for a in ANG:
    q=math.radians(a);x,y=-math.cos(q),-math.sin(q)
    for r,z,w,h in((9,3.4,6.4,5.4),(14,3.0,6.0,4.9),(19,2.8,5.3,4.6),(24,2.4,4.7,4.4)):B.append(((x*r,y*r,z),(3.6,w,h),(0,0,math.atan2(y,x))))
escultura(k,B,lambda v,t:mix(couro(v,.25+t*.75),BEL,max(0,min(1,(-1.2-v.z)*.5))),3200,.6,liso=3,tex=PELE);k.u=[(.34,.16)]*len(k.u);k.done()
finish('AT_',OUT,BL,PREV,[['Templo_A','Templo_B','Torre_A','Torre_B','Torre_C','Coluna_A','Coluna_B','Arco_A','Rocha_B','Naufragio'],['Galho_A','Galho_B','Leque_A','Esponja_A','Cerebro_A','Mesa','Anemona_A','Alga_A','Concha','Estrela','Peixe_A','Peixe_B']],'Kit de Atlantida: ArtSource/NovosMapas/atlantida.py')
