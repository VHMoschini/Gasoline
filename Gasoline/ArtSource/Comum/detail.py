# Grao que repete, usado pelo shader Gasoline/ToyFine. Uso: blender --background --python detail.py -- <Toy_Detail.png>
# R = grao fino, G = manchas de desgaste, B = riscos (metal escovado, veio de madeira). Media 0,5 em cada canal.
import sys,os,numpy as np
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import raster as Q
rng=np.random.default_rng(12);N=256
def n(a):a=a-a.mean();return np.clip(.5+a/(a.std()*5),0,1)
f=lambda *a:Q.fbm(rng,*a)
r=n(.6*f(N,N,24,24,3)+.4*f(N,N,6,6,4));g=n(f(N,N,3,3,5));b=n(f(N,N,40,2,3))
Q.save(os.path.abspath(sys.argv[-1]),np.stack([r,g,b],-1))
