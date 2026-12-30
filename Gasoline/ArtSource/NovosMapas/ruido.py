# Ruído procedural dos mapas novos: NV_Noise.png, 512x512, emenda nos quatro lados.
# R = fBm largo, G = fBm médio, B = bordas de células (rachadura, escama), A = grão fino. Uso: blender --background --python ruido.py -- <pasta>
import sys,os,numpy as np
sys.path.insert(0,os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','Comum'))
import raster as Q
N=512;rng=np.random.default_rng(77)
def val(f):
    g=rng.random((f,f));x=np.arange(N)/N*f;i=x.astype(int);t=x-i;t=t*t*t*(t*(t*6-15)+10);j=(i+1)%f
    a=g[np.ix_(i,i)];b=g[np.ix_(i,j)];c=g[np.ix_(j,i)];d=g[np.ix_(j,j)];tx=t[None,:];ty=t[:,None]
    return (a*(1-tx)+b*tx)*(1-ty)+(c*(1-tx)+d*tx)*ty
def fbm(f,o,g=.55):
    s=0;w=1;t=0
    for k in range(o):s=s+w*val(f*2**k);t+=w;w*=g
    return s/t
def norm(a):lo,hi=np.percentile(a,1),np.percentile(a,99);return np.clip((a-lo)/(hi-lo),0,1)
def cells(n):
    p=rng.random((n,n,2));Y,X=np.mgrid[0:N,0:N]/N*n;ci=X.astype(int);cj=Y.astype(int);d1=np.full((N,N),9.);d2=d1.copy()
    for dj in(-1,0,1):
        for di in(-1,0,1):
            i,j=ci+di,cj+dj;q=p[j%n,i%n];d=np.hypot(i+q[...,0]-X,j+q[...,1]-Y);m=d<d1;d2=np.where(m,d1,np.minimum(d2,d));d1=np.where(m,d,d1)
    return np.clip((d2-d1)*2.2,0,1)
im=np.stack([norm(fbm(3,6)),norm(fbm(9,5)),cells(11),norm(fbm(48,3,.7))],2)
Q.save(os.path.join(os.path.abspath(sys.argv[-1]),'NV_Noise.png'),im)
