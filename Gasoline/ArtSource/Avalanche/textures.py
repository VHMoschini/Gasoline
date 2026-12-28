# Textura da serra. Uso: blender --background --python textures.py -- <pasta de saida>
# AV_Road (repete em V a cada 12 m): 0-.5 asfalto com gelo, .5-.75 barranco de neve (0 = pe, 1 = topo), .75-.875 zebra, .875-1 neve lisa.
import sys,os,numpy as np
sys.path.insert(0,os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','Comum'))
import raster as Q
from raster import hx,over,ss
out=os.path.abspath(sys.argv[-1]);rng=np.random.default_rng(9);N=1024
def fbm(*a):return Q.fbm(rng,*a)
img=np.zeros((N,N,3));W=512
X,Y=np.meshgrid((np.arange(W)+.5)/W*20-10,(np.arange(N)+.5)/N*12);n=fbm(N,W,5,7,5);m=fbm(N,W,2,5,5)
r=hx('56688f')*(.90+.2*n[...,None])
r=over(r,hx('8fb2dc'),ss(.52,.72,m)*.45)                                   # manchas de gelo
for c in(-3.6,3.6):r=over(r,hx('44557b'),ss(1.1,.5,np.abs(np.abs(X-c)-1.0)*2)*.35*(.6+.4*n))   # trilhos
r=over(r,hx('f2f8ff'),ss(.17,.12,np.abs(X))*ss(1.35,1.27,np.abs((Y%4)-2))*(.75+.25*n))
r=over(r,hx('ffc93a'),ss(.18,.12,np.abs(np.abs(X)-8.7))*ss(.25,.45,n))
r=over(r,hx('eef6ff'),ss(8.3,9.9,np.abs(X)+(n-.5)*3.2))                      # neve entrando pela borda
img[:,:W]=r
U=np.arange(256)/256;b=fbm(N,256,8,3,4)
a=hx('a9c9ef')*(1-U[None,:,None])+hx('ffffff')*U[None,:,None];a=np.broadcast_to(a,(N,256,3)).copy()
a=over(a,hx('8fb5e4'),ss(.60,.75,b)*(1-U)[None]*.8);a=over(a,hx('ffffff'),ss(.45,.3,b)*.5);img[:,512:768]=a
u=np.arange(128)/128;k=((np.arange(N)//(N//6))%2)[:,None,None];a=np.where(k==0,hx('ef4a35'),hx('fbfdff'))*np.ones((N,128,3));s=fbm(N,128,9,2,4)
a=over(a,hx('f4f9ff'),ss(.50,.62,s+.22*np.abs(u-.5)[None]));img[:,768:896]=a
img[:,896:]=hx('eef5ff')*(.95+.06*fbm(N,128,8,2)[...,None]);Q.save(os.path.join(out,'AV_Road.png'),img)
M=512;a=fbm(M,M,4,4,6);c=fbm(M,M,30,30,2);t=np.ones((M,M,3))*(.93+.09*a[...,None])*(.985+.03*c[...,None]);t[...,0]*=.985;Q.save(os.path.join(out,'AV_Snow.png'),t)
