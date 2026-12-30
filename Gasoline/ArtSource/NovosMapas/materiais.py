# Folha de materiais dos mapas novos: NV_Mats.png, 4x4 quadros de 512, cada um emenda nos quatro lados.
# rgb = multiplicador da cor da peca (0,5 = nao muda), a = altura (relevo). A Unity importa como Texture2DArray; ordem = de cima para baixo, da esquerda para a direita.
# Uso: blender --background --python materiais.py -- <pasta de saida>
import sys,os,numpy as np
sys.path.insert(0,os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','Comum'))
import raster as Q
from raster import ss
N=512;rng=np.random.default_rng(1961);X,Y=np.meshgrid((np.arange(N)+.5)/N,(np.arange(N)+.5)/N)
def f(fy,fx=None,o=4):return Q.fbm(rng,N,N,fy,fx or fy,o)
def z(a):return a-a.mean()
def tile(v,h,tint=None):
    """v = claro/escuro em torno de 0; tint = desvio de cor (n,n,3)."""
    c=.5+np.repeat(v[...,None],3,2)*.5
    if tint is not None:c=c+tint*.5
    c=c-c.reshape(-1,3).mean(0)+.5
    return np.concatenate([np.clip(c,.04,.98),np.clip(h,0,1)[...,None]],2)
def warm(m,k):return m[...,None]*np.array([1,.1,-1])*k
def hsh(i,j,s=0):h=np.sin(i*12.9898+j*78.233+s*37.7)*43758.5453;return h-np.floor(h)
def cells(n,sy=1,seed=3):
    r=np.random.default_rng(seed);p=r.random((n,n,2));x=X*n;y=Y*n;ci=x.astype(int);cj=y.astype(int);d1=np.full((N,N),9.);d2=d1.copy();idd=np.zeros((N,N))
    for dj in(-1,0,1):
        for di in(-1,0,1):
            i,j=ci+di,cj+dj;q=p[j%n,i%n];d=np.hypot(i+.15+q[...,0]*.7-x,j+.15+q[...,1]*.7-y);m=d<d1;d2=np.where(m,d1,np.minimum(d2,d));idd=np.where(m,hsh(i%n,j%n,seed),idd);d1=np.where(m,d,d1)
    return d1,d2-d1,idd
def bricks(nx,ny,gap,shift=.5,jit=.0):
    row=np.floor(Y*ny);x=X*nx+(row%2)*shift;ix=np.floor(x)%nx;fx=np.abs(x-np.floor(x)-.5)/nx;fy=np.abs(Y*ny-row-.5)/ny
    d=np.minimum(.5/nx-fx,.5/ny-fy);return ss(gap*.4,gap,d+(f(24,24,3)-.5)*jit),hsh(ix,row),d
L=[]
# 0 liso (quase nada)
L.append(tile(z(f(8))*.12+z(f(60,60,2))*.08,.5+z(f(30))*.3))
# 1 reboco: desempenadeira, manchas de sol, tinta gasta, escorrido
a=f(5);b=f(40,40,3);dr=f(3,28,4);sc=ss(.66,.78,f(6,6,5));fine=f(90,90,2)
L.append(tile(z(a)*.42+z(b)*.22+z(fine)*.16-ss(.55,.85,dr)*.13+sc*.16,.5+z(b)*.5+z(fine)*.3-sc*.22,warm(z(a),.10)-warm(sc,.05)))
# 2 cantaria: blocos com junta
m,h,d=bricks(4,6,.012,.5,.010);g=f(36,36,4);L.append(tile((h-.5)*.42*m+z(g)*.34-(1-m)*.62,m*(.62+z(g)*.7)+(ss(.0,.04,d)*.25)*m,warm((h-.5)*m,.14)))
# 3 telha capa e canal
nx,ny=10,6;row=np.floor(Y*ny);v=Y*ny-row;ix=np.floor(X*nx);u=X*nx-ix;arc=np.sqrt(np.clip(1-(2*u-1)**2,0,1));h=hsh(ix,row);sh=ss(.0,.16,v);L.append(tile((arc-.7)*.62+(h-.5)*.46-(1-sh)*.55+z(f(30))*.18,arc*.6+v*.3,warm(h-.5,.20)))
# 4 tabua
nx=6;ix=np.floor(X*nx);u=np.abs(X*nx-ix-.5);h=hsh(ix,0);grain=Q.fbm(rng,N,N,4,64,4);w=np.sin((Y*2+h*3+z(f(3,18,3))*2.5)*6.283*3)*.5;e=ss(.5,.465,u);L.append(tile((h-.5)*.34+z(grain)*.52+w*.07-(1-e)*.8,e*(.6+z(grain)*.5),warm(h-.5,.10)))
# 5 grama: tufos e laminas
def blades(n,ln,seed,wd=1.6):
    r=np.random.default_rng(seed);im=np.zeros((N,N));o=np.arange(ln)
    for k in range(n):
        x,y=r.random(2)*N;q=r.normal(0,.45)+np.pi/2;l=int(ln*r.uniform(.5,1));t=o[:l];bx=x+np.cos(q)*t+r.normal(0,.004)*t*t;by=y+np.sin(q)*t;s=r.uniform(.35,1)
        for a in range(int(np.ceil(wd))+1):
            I=(by.astype(int)%N,(bx.astype(int)+a)%N);im[I]=np.maximum(im[I]*.6,s*(.35+.65*t/l))
    return im
bl=blades(5200,30,4);L.append(tile(z(bl)*.75+z(f(5))*.36,bl,warm(z(f(6)),.22)+warm(z(bl),.07)))
# 6 rocha em camadas
a=f(4,2,5);st=np.sin((Y*7+a*2.2)*6.283)*.5+.5;d1,e,i=cells(7,1,9);cr=1-ss(.0,.10,e+z(f(20))*.12);g=f(30,30,4);L.append(tile(z(st)*.26+(i-.5)*.36+z(g)*.42-cr*.45,.5+(i-.5)*.4+z(g)*.5+z(st)*.2-cr*.4,warm(z(st),.10)))
# 7 areia: ondas e graos
w=np.sin((Y*14+z(f(3,3,3))*3.4+X*2)*6.283);g=f(128,128,1);sp=(rng.random((N,N))>.994)*1.;L.append(tile(w*.13+z(g)*.26+z(f(5))*.2-sp*.4,.5+w*.3+z(g)*.12))
# 8 calcamento de pedra
d1,e,i=cells(12,1,21);m=ss(.05,.22,e);g=f(48,48,3);L.append(tile((i-.5)*.44*m+z(g)*.26-(1-m)*.6,m*(.85-d1*.45),warm((i-.5)*m,.12)))
# 9 folhagem: folhas sobrepostas
im=np.full((N,N),.12);hh=np.zeros((N,N));r=np.random.default_rng(8)
for k in range(1500):
    cx,cy=r.random(2)*N;q=r.random()*6.283;l=r.uniform(11,23);w=l*.44;t=.25+.75*k/1500*r.uniform(.6,1);R=int(l)+1;yy,xx=np.mgrid[-R:R+1,-R:R+1];a=xx*np.cos(q)+yy*np.sin(q);b=-xx*np.sin(q)+yy*np.cos(q);d=(a/l)**2+(b/(w*(1-.35*a/l)))**2;k2=d<1
    I=np.ix_((int(cy)+np.arange(-R,R+1))%N,(int(cx)+np.arange(-R,R+1))%N);s=im[I];s[k2]=(t*(.72+.3*(1-d))+.12*(np.abs(b)<.9))[k2];im[I]=s
L.append(tile(z(im)*1.05,im,warm(z(im),.10)+warm(z(f(8)),.12)))
# 10 concreto: formas, escorridos e furos
m,h,d=bricks(2,2,.005,0);dr=f(2,40,5);g=f(50,50,3);ho=np.zeros((N,N))
for a in(.12,.38,.62,.88):
    for b in(.1,.4,.6,.9):ho=np.maximum(ho,ss(.010,.006,np.hypot(X-a,Y-b)))
L.append(tile((h-.5)*.14-ss(.5,.9,dr)*.34+z(f(6))*.26+z(g)*.16-(1-m)*.32-ho*.5,m*(.6+z(g)*.4)-ho*.4,warm(z(dr),.05)))
# 11 coral poroso
d1,e,i=cells(18,1,31);p=ss(.42,.14,d1);g=f(40,40,3);L.append(tile(-p*.66+(1-p)*(.18+(i-.5)*.24)+z(g)*.24+z(f(4))*.22,(1-p)*(.55+.45*ss(.0,.35,e)),warm(1-p,.05)))
# 12 azulejo
nx=8;fx=np.abs(X*nx-np.floor(X*nx)-.5);fy=np.abs(Y*nx-np.floor(Y*nx)-.5);d=.5-np.maximum(fx,fy);h=hsh(np.floor(X*nx),np.floor(Y*nx),2);m=ss(.02,.06,d);L.append(tile((h-.5)*.22*m-(1-m)*.55+z(f(4))*.24-ss(.6,.9,f(2,20,4))*.12,m*ss(.0,.16,d)*.8))
# 13 pele: escamas macias e pintas
d1,e,i=cells(16,1,41);m=ss(.0,.28,e);sp=ss(.55,.75,f(7,7,3));L.append(tile(z(m)*.30+(i-.5)*.20-sp*.26+z(f(5))*.2,m*(.8-d1*.4),-warm(sp,.05)))
# 14 marmore gasto com veios e limo
a=f(5,5,5);ve=ss(.05,.0,np.abs(a-.5))*ss(.35,.6,f(3));g=f(60,60,3);pit=ss(.70,.82,f(34,34,3));mo=ss(.52,.78,f(4,4,5));gr=mo[...,None]*np.array([-.13,.01,-.07]);L.append(tile(-ve*.30-pit*.42+z(g)*.18+z(a)*.24-mo*.12,.7-pit*.5+z(g)*.3-ve*.2,gr))
# 15 casca de arvore e corda
a=Q.fbm(rng,N,N,3,18,5);r1=1-np.abs(a*2-1);cr=ss(.80,.97,r1);L.append(tile(-cr*.62+z(Q.fbm(rng,N,N,8,60,3))*.42+z(f(4))*.2,(1-cr)*.8+z(f(40))*.2))
S=np.zeros((N*4,N*4,4))
for k,t in enumerate(L):r,c=k//4,k%4;S[(3-r)*N:(4-r)*N,c*N:(c+1)*N]=t
o=os.path.abspath(sys.argv[-1]);Q.save(os.path.join(o,'NV_Mats.png'),S)
# ---------- lente suja: poeira, digital, riscos e halos ----------
M=512;im=np.zeros((M,M));x,y=np.meshgrid((np.arange(M)+.5)/M*2-1,(np.arange(M)+.5)/M*2-1);r=np.random.default_rng(12)
def fb(a,b,o=4):return Q.fbm(r,M,M,a,b,o)
for k in range(150):
    cx,cy=r.uniform(-1,1,2);s=abs(r.normal(0,.030))+.007;d=np.hypot(x-cx,y-cy)/s;a=r.uniform(.12,.5)*(.5 if s>.05 else 1);im+=a*ss(1,.82,d)*(.45+.55*ss(.55,1,d))
for k in range(420):cx,cy=r.uniform(-1,1,2);im+=r.uniform(.3,1)*ss(1,.2,np.hypot(x-cx,y-cy)/r.uniform(.003,.008))
sm=ss(.45,.9,fb(3,3,5));im+=sm*.26*(.5+.5*fb(4,50,3))
for k in range(16):
    cx,cy=r.uniform(-1,1,2);q=r.uniform(0,3.14);u=(x-cx)*np.cos(q)+(y-cy)*np.sin(q);v=-(x-cx)*np.sin(q)+(y-cy)*np.cos(q)+u*u*r.uniform(-.6,.6);im+=.35*ss(.004,.001,np.abs(v))*ss(.36,.0,np.abs(u))
for cx,cy,q in((.55,-.45,.5),(-.62,.5,-.7)):
    u=(x-cx)*np.cos(q)+(y-cy)*np.sin(q);v=-(x-cx)*np.sin(q)+(y-cy)*np.cos(q);d=np.hypot(u/.15,v/.22);im+=.30*ss(1,.6,d)*(.5+.5*np.sin(np.hypot(u*1.3,v+.05)*230+fb(4,4,3)*3))
im=np.clip(im+.10*fb(2,2,4),0,1);ray=np.zeros((M,M));Q.save(os.path.join(o,'NV_Lens.png'),np.repeat(im[...,None],3,2))
