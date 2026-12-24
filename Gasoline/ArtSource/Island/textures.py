# Textura da pista da ilha: faixa de pedra (0-0.5), faixa de madeira (0.5-0.875) e zebra (0.875-1). Repete em V a cada 12 m.
import bpy,numpy as np,sys
out=sys.argv[-1];N=1024;rng=np.random.default_rng(3)
def fbm(n,f0,oct=4):
    r=np.zeros((n,n));a=1
    for o in range(oct):
        f=f0*2**o;g=rng.random((f,f));y=np.arange(n)/n*f;i=y.astype(int);t=y-i;t=t*t*(3-2*t);j=(i+1)%f
        A=g[i][:,i];B=g[i][:,j];C=g[j][:,i];D=g[j][:,j];tx=t[None];ty=t[:,None]
        r+=a*((A*(1-tx)+B*tx)*(1-ty)+(C*(1-tx)+D*tx)*ty);a*=.5
    return (r-r.min())/(r.max()-r.min())
n1=fbm(N,4);n2=fbm(N,16,3)
img=np.ones((N,N,3))
# pedra: voronoi relaxado, periodico em V, em metros (21 x 12)
W=512;X,Y=np.meshgrid((np.arange(W)+.5)/W*21,(np.arange(N)+.5)/N*12);P=[]
for r in range(6):
    for c in range(10):P.append(((c+.5+.5*(r%2)+rng.uniform(-.28,.28))*2.1-.5,(r+.5+rng.uniform(-.25,.25))*2.0))
P=np.array(P);d1=np.full(X.shape,9e9);d2=d1.copy();idx=np.zeros(X.shape,int)
for k,(px,py) in enumerate(P):
    dy=np.abs(Y-py);dy=np.minimum(dy,12-dy);d=np.sqrt((X-px)**2+dy**2)+(n2[:,:W]-.5)*.18
    m=d<d1;d2=np.where(m,d1,np.minimum(d2,d));idx=np.where(m,k,idx);d1=np.where(m,d,d1)
e=np.clip((d2-d1)/.34,0,1);e=e*e*(3-2*e)
tone=rng.uniform(.9,1.08,len(P))[idx];hue=rng.uniform(-1,1,len(P))[idx]
st=np.stack([.66+.035*hue,.58+.01*hue,.60-.03*hue],-1)*tone[...,None]*(.93+.14*n1[:,:W,None])
gr=np.array([.50,.43,.46])*(.9+.2*n2[:,:W,None]);road=gr*(1-e[...,None])+st*e[...,None]
road+=(np.clip((d2-d1-.3)/.2,0,1)*np.clip(1-(d2-d1-.5)/.25,0,1))[...,None]*.035
u=(np.arange(W)+.5)/W;edge=np.clip((np.abs(u-.5)-.36)/.13,0,1)[None,:]*1.15+(n1[:,:W]-.55)*1.1
sand=np.clip(edge*1.6-.25,0,1)[...,None]*.85;road=road*(1-sand)+np.array([.93,.78,.52])*(.94+.1*n2[:,:W,None])*sand
# faixa central tracejada, tinta gasta
v=(np.arange(N)+.5)/N;dash=((v*3)%1<.55)[:,None]&(np.abs(u-.5)<.011)[None,:];pt=(dash*(n2[:,:W]>.33))[...,None]*.85;road=road*(1-pt)+np.array([1,.95,.82])*pt
img[:,:W]=road
# madeira: tabuas atravessadas de 0,6 m
Wd=384;row=(v*20).astype(int);f=(v*20)%1;t=rng.uniform(.82,1.1,20)[row];gap=np.clip(np.minimum(f,1-f)/.07,0,1)
base=np.array([.80,.55,.31]);grain=.9+.2*np.repeat(fbm(N,8,4)[:,::4][:,:1],Wd,1)*0+.16*(np.sin((v[:,None]*20+n1[:,:Wd]*1.2)*26)*.5+.5)*.5
wood=base*(t*(.42+.58*gap))[:,None,None]*grain[...,None];ub=(np.arange(Wd)+.5)/Wd
nail=((np.abs(ub-.06)<.006)|(np.abs(ub-.94)<.006)|(np.abs(ub-.5)<.005))[None,:]&(np.abs(f-.5)<.12)[:,None];wood[nail]*=.45
wear=np.clip(1-np.abs(np.abs(ub-.5)-.2)/.12,0,1)[None,:,None]*.10;wood=wood*(1+wear)
img[:,512:896]=wood
k=((v*6).astype(int)%2)[:,None,None];zb=np.where(k==0,np.array([.93,.24,.18]),np.array([1.,.96,.88]))*(.95+.08*n2[:,896:,None]);img[:,896:]=zb
img=np.clip(img,0,1)
b=bpy.data.images.new('t',N,N);px=np.ones((N,N,4),np.float32);px[...,:3]=img;b.pixels.foreach_set(px.ravel());b.filepath_raw=out;b.file_format='PNG';b.save()
