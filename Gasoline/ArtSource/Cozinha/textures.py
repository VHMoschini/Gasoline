# Texturas da cozinha. Uso: blender --background --python textures.py -- <pasta de saida>
# CZ_Road (repete em V a cada 12 m): 0-.5 pista de plastico, .5-.75 regua (muro), .75-.875 zebra, .875-1 madeira.
import sys,os,numpy as np
sys.path.insert(0,os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','Comum'))
import raster as Q
from raster import hx,over,ss
out=os.path.abspath(sys.argv[-1]);rng=np.random.default_rng(4);N=1024
def fbm(*a):return Q.fbm(rng,*a)
def save(n,a):Q.save(os.path.join(out,n),a)
img=np.zeros((N,N,3))
# --- pista: 18 m x 12 m em 512 x 1024
W=512;X,Y=np.meshgrid((np.arange(W)+.5)/W*18-9,(np.arange(N)+.5)/N*12);n=fbm(N,W,6,4)
r=hx('4b5478')*(.95+.10*n[...,None])
lane=ss(.35,0,np.abs(np.abs(X)-3)-.1);r=r*(1+.05*lane[...,None])
scr=(fbm(N,W,3,90,2)>.80)*np.clip(1-np.abs(np.abs(X)-3)/1.7,0,1)*.10;r=r+scr[...,None]
def joint(y0):          # encaixe de quebra-cabeca
    dy=(Y-y0+6)%12-6;d=np.abs(dy)
    for cx,s in((-4.6,1),(4.6,-1)):
        k=np.hypot(X-cx,dy-s*1.05)-.95;neck=np.abs(X-cx)<.55;line=np.where(neck&(np.abs(dy)<.5),9,d);d=np.minimum(line,np.where((dy*s>.18),np.abs(k),9))
    return d
d=joint(0);r=over(r,hx('2b3050'),ss(.13,.07,d));r=over(r,hx('8a95bd'),ss(.09,.03,np.abs(d-.17))*.7)
dash=ss(.17,.13,np.abs(X))*ss(1.35,1.28,np.abs((Y%4)-2));r=over(r,hx('fff0c8'),dash*(.86+.14*n))
edge=ss(.17,.12,np.abs(np.abs(X)-8.35));r=over(r,hx('ffc93a'),edge*.95)
img[:,:W]=r
# --- regua: 12 m em V, altura do muro em U (0 = base, 1 = topo)
a=np.ones((N,256,3))*hx('fac43e')
for i in range(12):
    y=i*N/12
    for j in range(10):l=112 if j==0 else 78 if j==5 else 48;q=y+j*N/120;w=3.4 if j==0 else 2;Q.poly(a,[(256-l,q-w),(256,q-w),(256,q+w),(256-l,q+w)],hx('46281e'))
    Q.text(a,str(i+1),84,y+N/24+4,62,hx('c43422'),rot90=True)
a*=(.92+.14*fbm(N,256,3,24)[...,None]);a[:,-10:]*=1.12;a[:,:10]*=.8;img[:,512:768]=a
# --- zebra arredondada
k=((Y[:,:128]/1.5).astype(int)%2)[...,None];u=np.linspace(-1,1,128)[None,:,None];g=np.abs((Y[:,:128]/1.5)%1-.5)[...,None]
img[:,768:896]=np.where(k==0,hx('ee4630'),hx('fff4dc'))*(1.04-.16*u**2)*(1-.22*ss(.44,.5,g))
w=fbm(N,128,5,30,3)[...,None];img[:,896:]=hx('c4864a')*(.72+.5*w)
save('CZ_Road.png',img)
# --- piso: 2 x 2 ladrilhos
M=512;x,y=np.meshgrid(np.arange(M)/M*2,np.arange(M)/M*2);c=(x.astype(int)+y.astype(int))%2;n=fbm(M,M,5,5);v=np.abs(fbm(M,M,4,4)-.5)
t=np.where(c[...,None]==0,hx('fff2d8'),hx('5fb8ae'));t=t*(.93+.10*n[...,None]);t=t*(1-.13*ss(.05,0,v)[...,None])
e=np.minimum(np.minimum(x%1,1-x%1),np.minimum(y%1,1-y%1));t=t*(1-.10*ss(.05,.018,e)[...,None])+.05*(ss(.035,.022,e)*ss(.012,.02,e))[...,None];t=over(t,hx('b9a68c'),ss(.014,.009,e));save('CZ_Floor.png',t)
# --- bancada: granilite
t=hx('f6ead6')*(.96+.07*fbm(M,M,4,4)[...,None]);
for i in range(420):
    cx,cy=rng.random(2)*M;s=rng.uniform(1.5,8);col=np.array([(226,120,92),(98,170,160),(232,178,80),(150,134,128),(255,255,250)][i%5])/255;Q.poly(t,[(cx+np.cos(q)*s*rng.uniform(.75,1.1),cy+np.sin(q)*s*rng.uniform(.75,1.1)) for q in np.arange(0,6.2,1.05)],col,True)
save('CZ_Counter.png',t)
# --- papel de parede: listras e limoes
t=np.where(((np.arange(M)*8//M)%2)[None,:,None]==0,hx('ffd98a'),hx('ffe2a2'))*np.ones((M,M,1));
Y1,Y2,GR=hx('ffbe28'),hx('ffde78'),hx('5ca86e')
for cx,cy,r in((128,128,.5),(384,384,-.45)):
    P=lambda x,y:(cx+x*np.cos(r)-y*np.sin(r),cy+x*np.sin(r)+y*np.cos(r))
    Q.ellipse(t,*P(-78,22),26,12,GR,r+.6);Q.ellipse(t,*P(0,0),56,38,Y1,r);Q.ellipse(t,*P(56,0),18,11,Y1,r);Q.ellipse(t,*P(-54,0),18,11,Y1,r);Q.ellipse(t,*P(-14,17),22,8,Y2,r+.2)
save('CZ_Wall.png',t)
# --- azulejo da bancada
x,y=np.meshgrid(np.arange(M)/M*4,np.arange(M)/M*8);x=x+.5*(y.astype(int)%2);cell=(x.astype(int)%4)*8+y.astype(int);tone=rng.uniform(.93,1.05,64)[cell]
t=hx('dff3ec')*tone[...,None];ex=np.minimum(x%1,1-x%1);ey=np.minimum(y%1,1-y%1)*.5;e=np.minimum(ex,ey);t=t*(1-.1*ss(.07,.03,e))[...,None];t=t+.06*(ss(.8,.9,y%1)*ss(.05,.09,e))[...,None];t=over(t,hx('9fb8b4'),ss(.026,.016,e));save('CZ_Tile.png',t)
