# Gelo da pista: AV_IceRoad.png (1024, 24 m de largura x 24 m, repete em V). U 0-.9 gelo com rachaduras, .92-1 borda de neve.
# Uso: blender --background --python gelo.py -- <pasta de saida>
import sys,os,numpy as np
sys.path.insert(0,os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','Comum'))
import raster as Q
from raster import hx,over,ss
out=os.path.abspath(sys.argv[-1]);rng=np.random.default_rng(8);N=1024
f=lambda *a:Q.fbm(rng,N,N,*a)
Y,X=np.meshgrid((np.arange(N)+.5)/N,(np.arange(N)+.5)/N,indexing='ij');wx=X+(f(6,6,4)-.5)*.10;wy=Y+(f(6,6,4)-.5)*.10
def cracks(n,seed):
    r=np.random.default_rng(seed);p=r.random((n,2));a=np.full((N,N),9.);b=a.copy();c=np.zeros((N,N))
    for i,(px,py) in enumerate(p):
        for o in(-1,0,1):
            d=np.hypot(wx-px,wy-py-o);m=d<a;b=np.where(m,a,np.minimum(b,d));c=np.where(m,r.random() if o==-1 else c,c);a=np.minimum(a,d)
    return b-a,a
e1,_=cracks(16,3);e2,_=cracks(60,5);a=f(3,3,5);b=f(8,8,4)
t=hx('4fb4e4')*(.88+.2*a[...,None]);t=over(t,hx('2c86c4'),ss(.52,.82,a)*.75);t=over(t,hx('a6e4fa'),ss(.55,.85,b)*.55)
t=over(t,hx('d8f5ff'),ss(.035,.0,e2)*ss(.35,.65,a)*.55);t=over(t,hx('1f6fae'),ss(.040,.012,e1)*.35);t=over(t,hx('f4fdff'),ss(.013,.003,e1)*.95)
for i in range(90):        # riscos de lamina, quase no sentido da pista
    x=rng.random()*N;y=rng.random()*N;L=rng.uniform(60,260);k=rng.uniform(-.25,.25);Q.poly(t,[(x-.9,y),(x+.9,y),(x+k*L+.4,y+L),(x+k*L-.4,y+L)],hx('c9effc'),True)
for i in range(240):       # bolhas presas
    s=rng.uniform(1.2,4.5);Q.ellipse(t,rng.random()*N,rng.random()*N,s,s,hx('bdeaf9'),0,True)
t=over(t,hx('f3f9ff'),ss(.66,.86,f(5,5,5))*.75)      # neve varrida pelo vento
t=over(t,hx('f7fbff')*np.ones_like(t),ss(.905,.915,X));Q.save(os.path.join(out,'AV_IceRoad.png'),t)
