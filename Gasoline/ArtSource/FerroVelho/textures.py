# Texturas do ferro-velho. Uso: blender --background --python textures.py -- <pasta de saida>
# FV_Road (repete em V a cada 12 m): 0-.5 asfalto remendado, .5-.75 muro de chapa (0 = pe, 1 = topo), .75-.875 zebra gasta, .875-1 terra.
import sys,os,numpy as np
sys.path.insert(0,os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','Comum'))
import raster as Q
from raster import hx,over,ss
out=os.path.abspath(sys.argv[-1]);rng=np.random.default_rng(21);N=1024
def fbm(*a):return Q.fbm(rng,*a)
def asphalt(h,w,X,Y,per):
    n=fbm(h,w,5,5,6);g=fbm(h,w,64,64,2);m=fbm(h,w,3,3,5)
    r=hx('55505a')*(.86+.22*n[...,None])*(.93+.14*g[...,None])
    r=over(r,hx('8d7257'),ss(.56,.80,m)*.55)                              # poeira
    v=np.abs(fbm(h,w,4,4,5)-.5);r=r*(1-.45*(ss(.012,.002,v)*ss(.40,.60,fbm(h,w,3,3,3)))[...,None])     # rachaduras
    return r
img=np.zeros((N,N,3));W=512
X,Y=np.meshgrid((np.arange(W)+.5)/W*20-10,(np.arange(N)+.5)/N*12);r=asphalt(N,W,X,Y,12);n=fbm(N,W,8,6,4)
for x0,y0,x1,y1 in((-7.4,1.0,-3.6,3.4),(2.2,6.4,5.4,9.2),(-2.6,9.6,-.8,11.4)):       # remendos
    d=np.minimum(np.minimum(X-x0,x1-X),np.minimum(Y-y0,y1-Y))+(n-.5)*.5;r=over(r,hx('38353f')*(.95+.1*n[...,None]),ss(0,.12,d)*.8);r=over(r,hx('25232b'),ss(.16,.04,np.abs(d))*.6)
for c in(-3.6,3.6):r=over(r,hx('2c2a32'),ss(1.0,.3,np.abs(np.abs(X-c)-1.0)*2)*.36*(.5+.5*n))         # marca de pneu
for cx,cy,q in((4.6,3.0,1.1),(-5.2,7.8,.8),(.9,5.2,.6)):r=over(r,hx('1d1b22'),ss(q,q*.45,np.hypot(X-cx,Y-cy)+(n-.5)*1.1)*.62)     # oleo
r=over(r,hx('f4c544'),ss(.20,.13,np.abs(X))*ss(1.5,1.42,np.abs((Y%4)-2))*ss(.30,.48,n))
r=over(r,hx('efe3c8'),ss(.19,.12,np.abs(np.abs(X)-8.8))*ss(.32,.5,n))
r=over(r,hx('9b7a58'),ss(8.7,10.1,np.abs(X)+(n-.5)*2.4));img[:,:W]=r
# muro: chapas onduladas de cores diferentes, ferrugem descendo, faixa preta e amarela em cima
U=(np.arange(256)+.5)/256;V=(np.arange(N)+.5)/N*12;a=np.zeros((N,256,3));cols=['b4532f','6f8f94','c98a3a','a3452c','4f7f86','8c8f92'];q=(V//2).astype(int);ru=fbm(N,256,20,2,4);bl=fbm(N,256,5,5,5)
for i in range(6):a[q==i]=hx(cols[i])
wave=.5+.5*np.sin(V*2*np.pi*3);a=a*(.74+.34*wave[:,None,None]);a=over(a,hx('7a3c20'),ss(.50,.78,bl*.6+ru*.4+.14*(1-U)[None])*.85);a=over(a,hx('c4793a'),(ss(.44,.5,bl)*ss(.56,.5,bl))*.35)
a=a*(1-.55*ss(.07,.0,np.abs((V%2)-0)[:,None]*np.ones((1,256)))[...,None]);a=over(a,hx('6b5038'),ss(.20,.0,U[None]+(ru-.5)*.12)*.8)
hz=(((V[:,None]*1.0+U[None]*1.6)%1.0)<.5);cap=np.where(hz[...,None],hx('f2b42a'),hx('2b2830'));cap=over(cap,hx('8a5030'),ss(.52,.72,bl)*.7);a=over(a,cap,ss(.795,.80,U)[None]*np.ones((N,1)))
for yy in np.arange(.25,12,.5):Q.ellipse(a,256*.70,yy/12*N,3,3,hx('d6cfc4'));Q.ellipse(a,256*.16,yy/12*N,3,3,hx('d6cfc4'))
img[:,512:768]=a
u=np.linspace(-1,1,128)[None,:];k=((V[:,None]/1.5).astype(int)%2)*np.ones((1,128),int);s=fbm(N,128,9,2,4);a=np.where(k[...,None]==0,hx('f0b02c'),hx('34313a'))*(.9+.2*fbm(N,128,30,4,2)[...,None]);a=over(a,hx('8f7052'),ss(.50,.68,s+.10*np.abs(u)));img[:,768:896]=a
img[:,896:]=hx('8a6a4b')*(.78+.42*fbm(N,128,10,2,4)[...,None]);Q.save(os.path.join(out,'FV_Road.png'),img)
# chao de terra batida, 26 m por repeticao
M=512;a=fbm(M,M,4,4,6);b=fbm(M,M,3,3,4);t=hx('a07a54')*(.80+.36*a[...,None]);t=over(t,hx('6f5641'),ss(.58,.80,b)*.7);t=over(t,hx('c49a6c'),ss(.60,.8,1-b)*.45)
for i in range(520):
    cx,cy=rng.random(2)*M;s=rng.uniform(1,4.2);c=np.array([(118,104,96),(150,128,104),(92,78,70),(168,92,52)][i%4])/255;Q.poly(t,[(cx+np.cos(z)*s*rng.uniform(.7,1.1),cy+np.sin(z)*s*rng.uniform(.7,1.1)) for z in np.arange(0,6.2,1.05)],c,True)
Q.save(os.path.join(out,'FV_Ground.png'),t)
# cruzamento, 25 x 25 m: remendo grande, faixas nas quatro bocas e borracha queimada
X,Y=np.meshgrid((np.arange(M)+.5)/M*25-12.5,(np.arange(M)+.5)/M*25-12.5);r=asphalt(M,M,X,Y,25);n=fbm(M,M,9,9,4)
for A,B in((X,Y),(Y,X)):
    r=over(r,hx('2a2830'),ss(.55,.2,np.abs(np.abs(np.abs(A)-3.6)-1.0))*.34*(.5+.5*n))
    r=over(r,hx('f2e6cc'),(ss(11.9,11.7,np.abs(B))*ss(9.1,9.3,np.abs(B)))*(((A+20)%2.4)<1.3)*ss(9.4,9.2,np.abs(A))*ss(.30,.46,n))
for cx,cy,q,w in((-6,7,8,.32),(-6,7,9.6,.3),(9,-8,10,.3),(9,-8,11.7,.34),(8,9,7,.26)):r=over(r,hx('1f1d24'),ss(w,w*.3,np.abs(np.hypot(X-cx,Y-cy)-q))*.6*(.4+.6*n))
e=ss(11.6,12.5,np.maximum(np.abs(X),np.abs(Y)))*ss(9.8,10.6,np.minimum(np.abs(X),np.abs(Y)));r=over(r,hx('9b7a58'),e*.8);Q.save(os.path.join(out,'FV_Cross.png'),r)
