"""Kaiju do Mapa 6, a partir do conceito do Ian (conceito/conceito_ian.jpg): corpo liso e denso, com facetas so nos cristais, textura propria. Uso: blender -b --factory-startup --python kaiju.py -- <pasta>
Gera Kaiju.fbx, KJ_KaijuSkin.png e kaiju_joints.txt. Frente = -Y aqui, +Z na Unity: Unity = (-x, z, -y).

O corpo e uma superficie matematica (distancia ate elipsoides e membros conicos, fundidos com suavidade): a malha sai
dela, e as normais tambem, placas e escamas sao relevo de verdade na malha. A pintura e calculada por pixel a partir da posicao no corpo.
Ossos: UV1 = (osso A, osso B), UV2.x = peso do osso B. O KaijuModel.cs monta a malha com esqueleto na Unity."""
import bpy,math,sys,os,random,time
import numpy as np
from mathutils import Vector,Euler,Matrix
import openvdb
HERE=os.path.abspath(sys.argv[-1]);T0=time.time()
bpy.ops.wm.read_factory_settings(use_empty=True)
F=np.float32;A=lambda *v:np.array(v,F)
BONES=['Root','Body','Head','Lids','Jaw','ArmUpL','ArmLoL','ArmUpR','ArmLoR','LegL','LegR']+['Tail%d'%i for i in range(1,7)]
B={n:i for i,n in enumerate(BONES)}
TY=[14,26,37.2,47.6,57.2,66,75];TR=[9.6,8.0,6.5,5.1,3.8,2.6,1.1]
EYE=(5.0,-8.3,57.6);ER=3.2
JOINT={'Body':(0,0,20),'Head':(0,0,50),'Lids':(0,EYE[1],EYE[2]),'Jaw':(0,-1,51),'ArmUpL':(15,0,41),'ArmLoL':(21.8,0,31),'ArmUpR':(-15,0,41),'ArmLoR':(-21.8,0,31),'LegL':(13,1,20),'LegR':(-13,1,20)}
for i in range(6):JOINT['Tail%d'%(i+1)]=(0,TY[i],17)
# ---------------------------------------------------------------- superficie
def ell(c,r,rot=None):
    c,r=A(*c),A(*r);R=np.array(Euler([math.radians(a) for a in rot]).to_matrix(),F) if rot else None
    def f(p):
        q=p-c
        if R is not None:q=q@R
        k0=np.linalg.norm(q/r,axis=-1);k1=np.linalg.norm(q/(r*r),axis=-1);return k0*(k0-1)/np.maximum(k1,1e-6)
    return f
def cone(a,b,r1,r2):
    a,b=A(*a),A(*b);ab=b-a;L=float(ab@ab)
    def f(p):
        t=np.clip(((p-a)@ab)/L,0,1);return np.linalg.norm(p-a-t[...,None]*ab,axis=-1)-(r1+(r2-r1)*t)
    return f
def smin(a,b,k):h=np.maximum(k-np.abs(a-b),0)/k;return np.minimum(a,b)-h*h*k*.25
def smax(a,b,k):return -smin(-a,-b,k)
def union(fs,k):
    def f(p):
        d=fs[0](p)
        for g in fs[1:]:d=smin(d,g(p),k)
        return d
    return f
lip=lambda p:51.6+.024*np.minimum(p[...,0]**2,110)     # linha da boca: sobe nos cantos
torso=union([ell((0,-.4,25),(17,15,15)),ell((0,.8,37.5),(13.6,10.6,10.5)),ell((0,3.5,44),(12.2,9,9)),ell((0,8.5,20),(11,10,9.5)),ell((5.7,-5.8,38.6),(6.7,5,5.2)),ell((-5.7,-5.8,38.6),(6.7,5,5.2))],3.5)
_h=union([ell((0,1,55.5),(10.4,10.6,8.8)),ell((0,3.4,47.5),(11,8.8,8)),ell((0,-9.6,54.2),(9.0,7.2,3.9)),ell((7,-2.5,54),(4.2,6.2,4))],3)
_br=union([f for s in(-1,1) for f in(cone((s*2.0,-11.0,58.9),(s*6.6,-8.9,61.1),1.45,1.95),cone((s*6.6,-8.9,61.1),(s*9.4,-4.2,60.6),1.95,1.1))],.2)
_nz=union([ell((s*2.9,-14.9,56.2),(1.9,1.9,1.55)) for s in(-1,1)]+[cone((0,.6,62.5),(0,2.2,69),2.7,.15)],.6)
_ns=union([ell((s*3.1,-17.0,56.3),(.95,1.5,.6),(0,s*-25,0)) for s in(-1,1)],.1)
_rim=union([ell((s*EYE[0],EYE[1]+1.0,EYE[2]-.35),(3.95,3.4,3.7)) for s in(-1,1)],.2)
def head(p):
    q=p.copy();q[...,0]=np.abs(q[...,0]);d=smin(smin(smin(_h(q),_nz(p),1.2),_rim(p),.7),_br(p),1.3);d=smax(d,-_ns(p),.25)
    cut=lip(p)-p[...,2];mouth=smin(cut,-(p[...,1]+2.5),1.5);return smax(d,mouth,.6)
def arm(s):
    up=union([ell((s*14.8,.4,40.6),(6.4,6.2,6.4)),cone((s*16.8,.3,39.5),(s*21.6,.2,31.5),5.4,4.5)],3)
    lo=union([cone((s*21.8,0,31),(s*24.2,-3.4,22.5),4.6,4.3),ell((s*25,-4.4,19.6),(3.3,4.9,3.7))],2)
    fg=union([cone((s*25.6,y,19),(s*25.3,y-.5,15.2),1.75,1.5) for y in(-8,-4.7,-1.4)]+[cone((s*22.8,-7.6,21),(s*20.6,-10.6,18.8),1.7,1.4)],.4)
    return up,lambda p:smin(lo(p),fg(p),.9)
def leg(s):
    a=union([ell((s*12.9,.4,17.2),(7.4,9.2,8.8)),cone((s*13.4,.3,12),(s*13.8,0,4.6),6.3,6.2)],2.2)
    ft=union([ell((s*13.9,-2.2,2.7),(6.7,8,3.9))]+[ell((s*x,y,2.2),(2.35,3.2,2.5)) for x,y in((9.7,-8.1),(13.9,-9.3),(18.1,-8.1))],1)
    return lambda p:smax(smin(a(p),ft(p),1.4),-p[...,2],1)
aL,fL=arm(1);aR,fR=arm(-1)
G={'Body':torso,'Head':head,'ArmUpL':aL,'ArmLoL':fL,'ArmUpR':aR,'ArmLoR':fR,'LegL':leg(1),'LegR':leg(-1)}
for i in range(6):G['Tail%d'%(i+1)]=cone((0,TY[i]-(5 if i==0 else 0),17+(1.5 if i==0 else 0)),(0,TY[i+1],17),TR[i]+(1.2 if i==0 else 0),TR[i+1])
KS={'Head':3.5,'LegL':4,'LegR':4,'Tail1':6,'ArmUpL':3.5,'ArmUpR':3.5,'ArmLoL':1.6,'ArmLoR':1.6}
def smooth(p):
    d=G['Body'](p)
    for n in G:
        if n!='Body':d=smin(d,G[n](p),KS.get(n,1.5))
    return d
def onskin(p,d,f=None):
    f=f or smooth;p=np.array(p,F);d=unit(np.array(d,F))
    for _ in range(60):p=p+d*f(p[None])[0]*.9
    return p
def ss(a,b,v):t=np.clip((v-a)/(b-a),0,1);return t*t*(3-2*t)
# os bracos sao superficies separadas, encaixadas no ombro: levantam sem esticar a pele do tronco
ARMS=('ArmUpL','ArmLoL','ArmUpR','ArmLoR')
def trunk(p):
    d=G['Body'](p)
    for n in G:
        if n!='Body' and n not in ARMS:d=smin(d,G[n](p),KS.get(n,1.5))
    return d
def armbase(q):return lambda p:smin(G['ArmUp'+q](p),G['ArmLo'+q](p),1.6)
def armskin(q):
    f=armbase(q);return lambda p:f(p)-.42*ss(0,.24,scale_f(p))
# barriga: placas em V que se sobrepoem, com a borda de baixo saltada
PL=[60,34.2,26.6,18.2,9.5,-20]
def belly(p):
    """(distancia para dentro da barriga clara, distancia ate a borda da placa de cima, altura da placa)"""
    x=np.abs(p[...,0]);y,z=p[...,1],p[...,2]
    w=np.interp(z,[8.6,11,14,18,23,28,31.5,34,38,42,46,54],[0,6,10,13,14.2,13.4,11.8,11.6,12.3,10.6,8.6,8.2])
    e=np.minimum(w-x,(1.5-y)*1.2);e=np.minimum(e,(z-8.6)*2);s=z-np.where(z>31+.1*x,.10*x,.27*x)-1.5*ss(7.0,7.9,x)*(z<31+.1*x)
    h=np.zeros_like(z);under=np.full_like(z,9.)
    for a,b in zip(PL,PL[1:]):m=(s<=a)&(s>b);h=np.where(m,np.clip(1-(s-b)/7.5,0,1)*ss(0,.55,s-b),h);under=np.where(m,a-s,under)
    return e,under,h
# escamas: grupos de escudos nos ombros, antebracos, coxas, quadril e cabeca (lado, alvo, direcao, raio)
def _group(o,d,items):
    o,d=Vector(o),Vector(d).normalized();u=Vector((0,0,1));w=u.cross(d).normalized();u=d.cross(w);out=[]
    for a,b,rr in items:
        q=o+w*a+u*b
        for sd in(-1,1):out.append((onskin((q.x*sd,q.y,q.z),(d.x*sd,d.y,d.z)),rr))
    return out
def scale_f(p):
    k=np.zeros(p.shape[:-1],F)
    for c,rr in SCALES:
        q=p-c;m=(np.abs(q)<rr*1.5).all(-1)
        if m.any():
            v=q[m];dd=np.sqrt(v[:,0]**2+v[:,1]**2+(v[:,2]*.80+.16*np.hypot(v[:,0],v[:,1]))**2)/rr;k[m]=np.maximum(k[m],1.-dd+1e-3)
    return k          # >0 dentro da escama
def skin(p):
    d=trunk(p);n=np.abs(d)<2.5
    if n.any():
        q=p[n];e,un,h=belly(q);o=np.minimum(G['Body'](q),1e9);oth=np.minimum.reduce([G[k](q) for k in('LegL','LegR')]);b=ss(-.1,.35,e)*(oth>o-.6)*(q[:,2]<47)
        d[n]-=b*(.25+.75*h)+.42*ss(0,.24,scale_f(q))
    return d
_j=union([ell((0,-4.2,50.4),(10.9,9.6,6.6)),ell((0,-8.6,50),(7.4,4.5,4.4))],2.5)
def jaw(p):
    top=p[...,2]-(lip(p)-.30);d=smax(_j(p),top,.6)
    bowl=ell((0,-5.6,53.4),(8.6,7.4,4.6))(p);return smax(d,-bowl,.5)
def grad(f,p,e=.06):
    g=np.stack([f(p+A(*(e if i==k else 0 for i in range(3))))-f(p-A(*(e if i==k else 0 for i in range(3)))) for k in range(3)],-1)/(2*e);return g
def unit(v):return v/np.maximum(np.linalg.norm(v,axis=-1,keepdims=True),1e-8)
def surface(f,lo,hi,vx,tris,base=None):
    ax=[np.arange(lo[k],hi[k]+vx,vx,dtype=F) for k in range(3)];D=np.empty([len(a) for a in ax],F);Y,Z=np.meshgrid(ax[1],ax[2],indexing='ij')
    for i,x in enumerate(ax[0]):D[i]=f(np.stack([np.full_like(Y,x),Y,Z],-1))
    g=openvdb.FloatGrid(background=5.);g.copyFromArray(np.clip(D,-5,5));v,t,q=g.convertToPolygons(isovalue=0,adaptivity=0.)
    v=np.array(v,F)*vx+A(*lo);fc=[tuple(int(i) for i in r[::-1]) for r in t]+[tuple(int(i) for i in r[::-1]) for r in q]
    me=bpy.data.meshes.new('s');me.from_pydata(v.tolist(),[],fc);o=bpy.data.objects.new('s',me);bpy.context.scene.collection.objects.link(o)
    n=sum(len(p)-2 for p in fc);m=o.modifiers.new('d','DECIMATE');m.ratio=min(1,tris/n);m.use_collapse_triangulate=True
    dg=bpy.context.evaluated_depsgraph_get();me=bpy.data.meshes.new_from_object(o.evaluated_get(dg));bpy.data.objects.remove(o)
    v=np.empty(len(me.vertices)*3,F);me.vertices.foreach_get('co',v);v=v.reshape(-1,3)
    for _ in range(3):d=f(v);gr=grad(f,v,.1);v=v-np.clip(d/np.maximum((gr*gr).sum(-1),.5),-.15,.15)[:,None]*gr*.8
    fc=np.array([tuple(p.vertices) for p in me.polygons]);N=unit(grad(f,v,.16))
    if base:N=unit(.65*unit(grad(base,v,.3))+.35*N)     # relevo suave: borda de placa nao vira risco de brilho
    a,b,c=v[fc[:,0]],v[fc[:,1]],v[fc[:,2]];w=(np.cross(b-a,c-a)*N[fc[:,0]]).sum(-1)
    if (w<0).mean()>.5:fc=fc[:,::-1]
    print('superficie',n,'->',len(fc),round(time.time()-T0,1),'s');return v,fc,N
def ao(f,p,n,dist=(1,2.2,4,7,11)):
    o=np.zeros(len(p),F);w=1.;tot=0
    for d in dist:o+=w*np.clip(1-f(p+n*d)/d,0,1);tot+=w;w*=.72
    return np.clip(1-o/tot*1.25,0,1)
SCALES=(_group((40,1.5,41),(-1,-.05,-.12),[(0,2.6,2.0),(-3.1,.6,1.7),(2.9,.2,1.8),(-.3,-1.6,1.9),(-3.0,-3.0,1.35),(2.6,-3.4,1.4),(0,-5.0,1.1)])
 +_group((45,-1,28.5),(-1,.0,.0),[(0,2.0,1.35),(2.1,.2,1.1),(-1.9,.1,1.0),(.2,-1.8,1.0)])+_group((34,-6,16),(-1,.35,0),[(0,1.8,1.6),(-2.6,-.4,1.3),(2.5,-.6,1.2),(0,-2.6,1.1)])
 +_group((11,40,23),(0,-1,0),[(0,1.7,1.6),(-2.6,-.6,1.3),(2.6,-.6,1.4),(0,-2.8,1.05)])+_group((30,4,57.5),(-1,0,0),[(0,1.2,1.0),(2.0,-.3,.8),(-1.7,-.6,.75)])
 +_group((9.5,40,38),(-.1,-1,0),[(0,2.4,1.5),(-2.5,.6,1.2),(2.3,.2,1.3),(.2,-1.7,1.1),(-2.2,-2.4,.8)])+_group((40,14,20),(-1,-.25,0),[(0,2.0,1.6),(2.6,.3,1.3),(-2.4,0,1.2),(.4,-2.0,1.15),(3.0,-2.6,.9)])
 +_group((30,31,20),(-1,0,-.1),[(0,1.2,1.3),(2.6,.5,1.1),(-2.5,.4,1.2),(1.0,-1.5,.9)])+_group((30,47,19),(-1,0,-.1),[(0,.7,1.0),(2.2,.3,.85),(-2.1,.2,.9)])+_group((8,-20,8.5),(-.35,1,-.2),[(0,.9,.9),(-1.9,.2,.75),(1.8,0,.75)]))
sv,sf,sn=surface(skin,(-31,-20,-1),(31,78,71),.33,24000,trunk)
ARM={q:surface(armskin(q),*((( 6,-15,11),(32,9,49)) if q=='L' else ((-32,-15,11),(-6,9,49))),.28,6500,armbase(q)) for q in 'LR'}
jv,jf,jn=surface(jaw,(-12,-17,42),(12,7,57),.26,5500)
whole=lambda p:np.minimum(smooth(p),jaw(p))
sa=ao(whole,sv+sn*.15,sn);ja=ao(whole,jv+jn*.15,jn)
# pesos: quanto mais perto do volume do osso, mais ele manda; dois ossos por vertice
names=list(G);DD=np.stack([G[n](sv)+(99 if n in ARMS else 0) for n in names],-1);W=np.exp(-np.maximum(DD-DD.min(-1,keepdims=True),0)/1.2);od=np.argsort(-W,-1);r=np.arange(len(sv))
w0,w1=W[r,od[:,0]],W[r,od[:,1]];ids=np.array([B[n] for n in names]);b0,b1=ids[od[:,0]],ids[od[:,1]];sw=w1/(w0+w1);sw[sw<.05]=0
# ---------------------------------------------------------------- malha final
V=[];FC=[];LN=[];LS=[];FLAT=0.;LUV=[];KIND=[];BA=[];BB=[];BW=[]     # KIND: 0 pele, 1 mandibula, 2 palpebra, 9 faixa pronta
S=2048;STRIP=1640   # pele usa as linhas 0..STRIP da textura (de baixo para cima); o resto e faixa de peca
def addmesh(v,f,vn,kind,a,b,w,uv=None):
    i=len(V);V.extend(map(tuple,v));FC.extend(tuple(int(j)+i for j in q) for q in f)
    for k,q in enumerate(f):
        fn=unit(np.cross(np.subtract(v[q[1]],v[q[0]]),np.subtract(v[q[2]],v[q[0]]))) if kind in(0,1,3,4) else 0;LN.extend(tuple(unit(np.array(vn[j])*(1-FLAT)+fn*FLAT)) if kind in(0,1,3,4) else tuple(vn[j]) for j in q);LS.extend(tuple(vn[j]) for j in q);LUV.extend([(0,0)]*len(q) if uv is None else [uv[k][m] for m in range(len(q))]);KIND.append(kind)
    a,b,w=[np.broadcast_to(np.asarray(x),(len(v),)) for x in(a,b,w)];BA.extend(a.tolist());BB.extend(b.tolist());BW.extend(w.tolist())
addmesh(sv,sf,sn,0,b0,b1,sw);addmesh(jv,jf,jn,1,B['Jaw'],B['Jaw'],0);AA=[sa,ja]
for k,q in((3,'L'),(4,'R')):
    v,f,n_=ARM[q];k0,k1=G['ArmUp'+q](v),G['ArmLo'+q](v);t=1/(1+np.exp(np.clip((k1-k0)/.8,-20,20)));t[t<.05]=0;t[t>.95]=1
    addmesh(v,f,n_,k,B['ArmUp'+q],B['ArmLo'+q],t);a=ao(whole,v+n_*.15,n_);AA.append(a)
AA=np.concatenate(AA)
# faixa da textura: colunas de 96 px; v 0..1 = degrade de baixo para cima
COLS=['crystal','crystal2','claw','tooth','tongue','orange','white','horn'];cu=lambda n:(420+COLS.index(n)*100+48)/S
cv=lambda t:(STRIP+24+(S-STRIP-48)*t)/S
def lathe(p,d,prof,col,bone,n=8,sq=1.,bend=(0,0,0),flat=False,seed=0.):
    """peca torneada: prof = [(t, raio, v)], t em metros ao longo de d; bend curva a ponta"""
    p=Vector(p);d=Vector(d).normalized();u=d.cross(Vector((1,0,0)) if abs(d.x)<.8 else Vector((0,1,0))).normalized();w=d.cross(u);bend=Vector(bend);L=prof[-1][0]
    rg=[[p+d*t+bend*(max(t,0)/L)**2+(u*math.cos(6.2832*i/n+seed)+w*sq*math.sin(6.2832*i/n+seed))*r for i in range(n)] for t,r,_ in prof]
    ctr=[p+d*t+bend*(max(t,0)/L)**2 for t,_,_ in prof]
    for k in range(len(prof)-1):
        for i in range(n):
            j=(i+1)%n;last=prof[k+1][1]<.02;q=[rg[k][i],rg[k][j],rg[k+1][j],rg[k+1][i]];vv=[prof[k][2]]*2+[prof[k+1][2]]*2
            if last:q=q[:3];vv=vv[:3];q[2]=ctr[k+1]
            fn=(q[1]-q[0]).cross(q[2]-q[0]).normalized();mid=sum(q,Vector())/len(q)-(ctr[k]+ctr[k+1])/2
            if fn.dot(mid)<0:q=q[::-1];vv=vv[::-1];fn=-fn
            sl=(prof[k][1]-prof[k+1][1])/max(1e-3,prof[k+1][0]-prof[k][0])
            if flat:ns=[fn]*len(q)
            else:
                ns=[]
                for x in q:
                    c=min(ctr[k:k+2],key=lambda c:abs((x-c).dot(d)));e=x-c;e=e-d*e.dot(d);ns.append(((e.normalized() if e.length>.05 else Vector())+d*sl).normalized() if e.length>.05 else (fn+d*.3).normalized())
            i0=len(V);V.extend(tuple(x) for x in q);FC.append(tuple(range(i0,i0+len(q))));LN.extend(tuple(x) for x in ns);LS.extend(tuple(x) for x in ns);LUV.extend((cu(col)+(((i%2)-.5)*30/S if flat else 0),cv(x)) for x in vv);KIND.append(9)
            BA.extend([B[bone]]*len(q));BB.extend([B[bone]]*len(q));BW.extend([0]*len(q))
def spike(p,d,h,r,col,bone,bend=(0,0,0),n=14,sq=1.):lathe(p,d,[(-r*.6,r*.95,0),(h*.12,r,.10),(h*.32,r*.90,.28),(h*.55,r*.70,.5),(h*.76,r*.44,.74),(h*.92,r*.18,.92),(h,.01,1)],col,bone,n,sq,bend)
def gem(p,d,h,r,col,bone,seed):lathe(p,d,[(-h*.12,r*.7,0),(h*.42,r,.45),(h*.62,r*.78,.65),(h,.01,1)],col,bone,6,.5,(0,h*.10,0),True,seed)
# projeta a base das pecas na pele
# cristais: uma fileira que cresce na nuca, manda nas costas e morre na ponta da cauda
def cluster(q,up,h,r,bn,seed,main=True):
    """cristal gordo com lascas em volta: silhueta de estrela, como no conceito"""
    up=Vector(up).normalized();sd=Vector((1,0,0));v=up.cross(sd).normalized();q=Vector(q)
    gem(q,up,h,r,'crystal',bn,seed)
    for a,k in((.75,.70),(-.75,.64)):gem(q+v*a*r*.55,up+v*a,h*k,r*.62,'crystal2',bn,seed+a)
    if main:
        for a in(-1,1):gem(q+sd*a*r*.35,up+sd*a*.75,h*.55,r*.5,'crystal2',bn,seed+a)
rows=[('Head',(0,24,60),(0,-1,-.25),(0,.75,1),5.2,2.0,0),('Body',(0,30,53),(0,-1,-.15),(0,.9,.8),6.6,2.5,0),('Body',(0,30,46),(0,-1,-.1),(0,1,.55),8.6,3.3,5.8),('Body',(0,30,37.5),(0,-1,-.05),(0,1,.4),11,4.1,7.0),('Body',(0,34,28.5),(0,-1,-.1),(0,1,.55),9,3.6,6.4)]
for i in range(6):
    for t in((.18,.72) if i<3 else (.4,)):
        y=TY[i]+(TY[i+1]-TY[i])*t;k=1-(y-14)/60;rows.append(('Tail%d'%(i+1),(0,y,40),(0,0,-1),(0,.45,1),2.2+5.6*k,1.0+2.2*k,1.3+4.2*k))
for i,(bn,s,d,up,h,r,sx) in enumerate(rows):
    cluster(onskin(s,d),up,h,r,bn,.5+i)
    if sx:
        for sd in(-1,1):cluster(onskin((sd*sx,s[1],s[2]-.4),d),(sd*.45,up[1],up[2]),h*.68,r*.86,bn,i+sd,False)
for s in(-1,1):
    q='L' if s>0 else 'R'
    for y in(-8.6,-5.2,-1.8):spike((s*25.3,y,15),(-s*.12,-.08,-1),2.9,1.3,'claw','ArmLo'+q,(-s*.9,0,0))
    spike((s*20.4,-10.9,18.5),(-s*.45,-.6,-.7),2.6,1.2,'claw','ArmLo'+q,(0,0,-.6))
    for x,y in((9.4,-10.4),(13.9,-11.7),(18.4,-10.4)):spike((s*x,y,2.0),(s*(x-13.9)*.03,-1,-.12),2.9,1.75,'claw','Leg'+q,(0,0,-1.0))
    # presas de cima saindo do labio e os dois colmilhos de baixo; os outros so aparecem no rugido
    def rim(x,a,b,c):return c-b*math.sqrt(max(0,1-(x/a)**2))
    for x,h,r,y in((1.7,1.9,.8,-14.3),(4.7,3.9,1.35,-12.9),(7.0,1.8,.8,-10.2),(8.6,1.4,.7,-7.0)):
        z=float(lip(A(x,y,0)[None])[0]);spike((s*x,y+.1,z+2.3),(0,-.05,-1),h+2.3,r*1.08,'tooth','Head',(0,.35,0),14,.85)
    for x,h,r in((1.6,1.5,.75),(4.0,2.0,.9),(8.0,3.8,1.4)):
        y=rim(x,11,9.6,-4.0)+(1.7 if x<8 else 2.6);z=float(lip(A(x,y,0)[None])[0])-.5;spike((s*x,y,z-.8),(s*.03,-.08,1),h+.9,r,'tooth','Jaw',(-s*.2,.3,0),14,.85)
# lingua
n=10;lv=[];lf=[];lnn=[]
for i in range(9):
    for j in range(n):
        a=math.pi*i/8;b=6.2832*j/n;e=Vector((math.sin(a)*math.cos(b),-math.cos(a),math.sin(a)*math.sin(b)));lv.append((e.x*5.2,-6.4+e.y*5.6,49.9+e.z*1.3-.35*math.exp(-(e.x*3)**2)*(e.z>0)));lnn.append(tuple(Vector((e.x/5.2,e.y/5.6,e.z/1.3)).normalized()))
for i in range(8):
    for j in range(n):lf.append((i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j))
lf=[f if Vector(lnn[f[0]]).dot((Vector(lv[f[1]])-Vector(lv[f[0]])).cross(Vector(lv[f[2]])-Vector(lv[f[0]])))>=0 else f[::-1] for f in lf]
addmesh(lv,lf,lnn,9,B['Jaw'],B['Jaw'],0,[[(cu('tongue'),cv(min(1,max(0,.5+(lv[k][2]-49.9)/2.6)))) for k in f] for f in lf])
# olhos: calota com a iris desenhada na textura (disco de 400 px)
EC=(205/S,(STRIP+204)/S);EPX=196/S
for s in(-1,1):
    c=Vector((s*EYE[0],EYE[1],EYE[2]));f=Vector((s*.12,-1,-.04)).normalized();u=Vector((0,0,1)).cross(f).normalized();v=f.cross(u);n=36;rings=[0,14,28,44,60,78,96]
    vs=[];ns=[];uvv=[]
    for a in rings:
        for j in range(n):
            b=6.2832*j/n;e=f*math.cos(math.radians(a))+(u*math.cos(b)+v*math.sin(b))*math.sin(math.radians(a));vs.append(tuple(c+e*ER));ns.append(tuple(e));uvv.append((EC[0]-s*0+EPX*a/96*math.cos(b),EC[1]+EPX*a/96*math.sin(b)))
    fs=[(i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j) for i in range(len(rings)-1) for j in range(n)]
    ok=lambda q:Vector(ns[q[0]]).dot((Vector(vs[q[1]])-Vector(vs[q[2]])).cross(Vector(vs[q[3]])-Vector(vs[q[2]])))
    fs=[(q[0],q[2],q[3]) if q[0]//n==0 else q for q in fs];fs=[q if Vector(ns[q[-1]]).dot((Vector(vs[q[1]])-Vector(vs[q[0]])).cross(Vector(vs[q[-1]])-Vector(vs[q[0]])))>0 else q[::-1] for q in fs]
    addmesh(vs,fs,ns,9,B['Head'],B['Head'],0,[[uvv[k] for k in q] for q in fs])
    # palpebra: casca que gira em X em volta do olho; fechada aqui, o script abre. Borda grossa, mais baixa por dentro (bravo)
    R=ER+.16;nx=16;vs=[];ns=[]
    def lp(ph,th,r):return c+Vector((math.cos(th),-math.cos(ph)*math.sin(th),math.sin(ph)*math.sin(th)))*r
    prof=[(-1,R-.12),(0,R-.04),(2.5,R+.10),(7,R+.12),(13,R),(35,R),(60,R),(85,R),(110,R-.05),(140,R-.4)]
    for k,(ph,r_) in enumerate(prof):
        for j in range(nx+1):
            th=math.pi*(.02+.96*j/nx);x=math.cos(th)*s;e0=-30+x*9
            q=lp(math.radians(e0+ph),th,r_);vs.append(tuple(q));nn=(q-c).normalized();dn=lp(math.radians(e0+ph-90),th,1)-c
            ns.append(tuple((nn+dn*[2.5,1.1,.35,-.25,0,0,0,0,0,0][k]).normalized()))
    fs=[(k*(nx+1)+j,k*(nx+1)+j+1,(k+1)*(nx+1)+j+1,(k+1)*(nx+1)+j) for k in range(len(prof)-1) for j in range(nx)]
    fs=[q if Vector(ns[q[0]]).dot((Vector(vs[q[1]])-Vector(vs[q[0]])).cross(Vector(vs[q[2]])-Vector(vs[q[0]])))>0 else q[::-1] for q in fs]
    addmesh(vs,fs,ns,2,B['Lids'],B['Lids'],0)
# ---------------------------------------------------------------- malha + UV
me=bpy.data.meshes.new('Kaiju');me.from_pydata(V,[],FC);ob=bpy.data.objects.new('Kaiju',me);bpy.context.scene.collection.objects.link(ob)
uv=me.uv_layers.new(name='UVMap');kind=np.array(KIND);bpy.context.view_layer.objects.active=ob;ob.select_set(True)
me.polygons.foreach_set('select',(kind<9));bpy.context.tool_settings.mesh_select_mode=(False,False,True)
bpy.ops.object.mode_set(mode='EDIT');bpy.ops.uv.smart_project(angle_limit=math.radians(62),island_margin=.0035,area_weight=.3,scale_to_bounds=False);bpy.ops.object.mode_set(mode='OBJECT')
uv=me.uv_layers['UVMap'];U=np.empty(len(me.loops)*2,F);uv.data.foreach_get('uv',U);U=U.reshape(-1,2)
lk=np.repeat(kind,[len(f) for f in FC]);sk=lk<9;mx=U[sk].max(0);print('uv max',mx)
U[sk]=U[sk]/mx*A((S-8)/S,(STRIP-10)/S)+4/S;U[~sk]=np.array(LUV,F)[~sk]
uv.data.foreach_set('uv',U.ravel());ld=np.empty(len(me.loops),np.int64);me.loops.foreach_get('vertex_index',ld)
for nm,x,y in(('Bones',BA,BB),('Weight',BW,[0]*len(BW))):
    l=me.uv_layers.new(name=nm);q=np.stack([np.array(x,F)[ld],np.array(y,F)[ld]],-1);l.data.foreach_set('uv',q.ravel())
for p in me.polygons:p.use_smooth=True
me.normals_split_custom_set([tuple(n) for n in LN])
# ---------------------------------------------------------------- pintura
Vn=np.array(V,F);AOv=np.ones(len(V),F);AOv[:len(AA)]=AA
LNn=np.array(LS,F);FID=np.zeros((S,S),np.int32);H=S;PX=np.zeros((H,S,3),F);PN=np.zeros((H,S,3),F);PA=np.zeros((H,S),F);PK=np.full((H,S),-1,np.int8);st=0
for fi,f in enumerate(FC):
    m=len(f)
    if kind[fi]<9:
        for a in range(1,m-1):
            li=[st,st+a,st+a+1];t=U[li]*S-.5;x0,y0=np.floor(t.min(0)).astype(int)-1;x1,y1=np.ceil(t.max(0)).astype(int)+2;x0=max(x0,0);y0=max(y0,0)
            gx,gy=np.meshgrid(np.arange(x0,min(x1,S)),np.arange(y0,min(y1,S)));d0=t[1]-t[0];d1=t[2]-t[0];de=d0[0]*d1[1]-d0[1]*d1[0]
            if abs(de)<1e-9:continue
            ex,ey=gx-t[0,0],gy-t[0,1];b1=(ex*d1[1]-ey*d1[0])/de;b2=(d0[0]*ey-d0[1]*ex)/de;b0_=1-b1-b2;e=.75/max(1,math.sqrt(abs(de)));ins=(b0_>=-e)&(b1>=-e)&(b2>=-e)
            if not ins.any():continue
            w=np.stack([b0_,b1,b2],-1)[ins];yy,xx=gy[ins],gx[ins];vi=ld[li];PX[yy,xx]=w@Vn[vi];PN[yy,xx]=w@LNn[li];PA[yy,xx]=w@AOv[vi];PK[yy,xx]=kind[fi];FID[yy,xx]=fi
    st+=m
print('raster',round(time.time()-T0,1))
mk=PK>=0;P=PX[mk];N=unit(PN[mk]);O=np.clip(PA[mk],0,1);K=PK[mk];x,y,z=P.T;nx_,ny_,nz_=N.T;ax_=np.abs(x)
step=lambda a,b,v:(lambda t:t*t*(3-2*t))(np.clip((v-a)/(b-a),0,1))
mix=lambda a,b,t:a*(1-t[:,None])+b*t[:,None]
SKIN=A(.22,.53,.64);LIGHT=A(.36,.69,.78);NAVY=A(.12,.32,.46);BEL=A(.97,.87,.66);BSH=A(.80,.62,.45);LINE=A(.52,.36,.30);INK=A(.04,.07,.14)
w_leg=lambda z:np.interp(z,[8,14,22],[3,9.5,14.5])
DD=np.stack([G[n](P) for n in names],-1);DD+=np.array([n in ARMS for n in names])*99.;own=ids[DD.argmin(-1)];own[K==3]=B['ArmUpL'];own[K==4]=B['ArmUpR'];own[K==1]=B['Jaw'];own[K==2]=B['Lids']
tail=own>=B['Tail1'];isleg=(own==B['LegL'])|(own==B['LegR']);isarm=(own>=B['ArmUpL'])&(own<=B['ArmLoR']);ishead=own==B['Head'];tor=own==B['Body']
C=np.broadcast_to(SKIN,P.shape).copy()
# mais claro embaixo/na frente, mais escuro no dorso
back=np.where(tail,nz_,np.where(ishead,.6*nz_+.5*ny_,ny_));full=lambda c:np.broadcast_to(c,P.shape)
C=mix(C,LIGHT,step(.25,1,nz_)*.45);C=mix(C,A(.17,.44,.57),step(.1,-.9,nz_)*.6)
sf_=scale_f(P);C=mix(C,NAVY,step(-.13,-.03,sf_)*(sf_<.02)*.55);C=mix(C,LIGHT*1.02,step(.0,.10,sf_)*.4)
C=mix(C,NAVY*1.15,step(.35,.0,_br(P)*0+np.abs(_br(P)-_rim(P)))*ishead*(_br(P)<.6)*.5)     # vinco entre sobrancelha e olho
e_,un_,h_=belly(P);cream=(tor|isleg|(ishead&(z<48)))&(y<2)&~((isleg)&(ax_>w_leg(z)))
plate=mix(full(BEL),full(BSH),step(2.6,.1,un_)*.62);plate=mix(plate,full(LINE),step(.42,.12,un_)*.75);plate=mix(plate,full(BEL*1.06),step(1.0,.2,(1-h_)*7.5)*.8)
plate=mix(plate,full(BSH),step(.30,.05,ax_)*step(33,36,z)*step(45,42,z)*.9)
C=mix(C,plate,step(-.06,.10,e_)*cream)
te=np.where(tail|((y>7)&(z<17)&tor),-nz_-.45,-9);k_=(y*.24)%1;C=mix(C,mix(full(BEL),full(BSH),(step(.75,1,k_)+step(.06,0,k_))*.7),step(-.03,.03,te))
jw=K==1;C=np.where(jw[:,None],mix(full(BEL),full(BSH),step(-.5,-1,nz_)*.45),C);ishead_=ishead
# boca por dentro
lz=lip(P);inn=(ishead&(nz_<-.45)&(y<-3)&(np.abs(z-lz)<1.4))|(jw&(z>lz-.75)&(nz_>.45)&(np.hypot(x/10.3,(y+4.2)/9.0)<.97))|(jw&(ell((0,-5.6,53.4),(8.75,7.55,4.75))(P)<0));g=A(.80,.25,.36);deep=A(.30,.05,.16)
_gum=np.where(ishead,step(-.62,-.85,nz_)*step(1.6,1.2,np.abs(z-lz))*(y<-3),inn.astype(F));C=mix(C,mix(np.broadcast_to(g,P.shape),np.broadcast_to(deep,P.shape),step(8.6,6.8,np.hypot(x,(y+5.6)*1.1))),_gum)
# narinas
C=mix(C,INK,step(.22,.02,_ns(P))*ishead)
# palpebra: pele escura com borda
lid=K==2;ang=np.degrees(np.arctan2(z-EYE[2],-(y-EYE[1])));C=np.where(lid[:,None],mix(full(SKIN*.92),full(NAVY),step(8,0,ang-(-30+np.clip((ax_-EYE[0])/ER,-1,1)*9))*.7),C)
# sombra de contato puxada para o roxo, nunca cinza
o_=step(0,.95,O);C=C*mix(np.broadcast_to(A(.42,.40,.60),P.shape),np.ones(P.shape,F),o_)
IMG=np.zeros((S,S,4),F);IMG[mk,:3]=np.clip(C,0,1)
fill=mk.copy();tmp=IMG[...,:3].copy()
for _ in range(10):
    ac=np.zeros_like(tmp);cn=np.zeros((S,S),F)
    for dy,dx in((0,1),(0,-1),(1,0),(-1,0)):
        ac+=np.roll(tmp*fill[...,None],(dy,dx),(0,1));cn+=np.roll(fill,(dy,dx),(0,1))
    nw=(~fill)&(cn>0);tmp[nw]=ac[nw]/cn[nw][:,None];fill|=nw
tmp[~fill]=SKIN*.8;IMG[...,:3]=tmp
# faixa das pecas
IMG[STRIP:,:,3]=0;yy=np.clip((np.arange(STRIP,S)-STRIP-24)/(S-STRIP-48),0,1).astype(F)
def ramp(n,pts,al=None):
    a=420+COLS.index(n)*100
    for c in range(3):IMG[STRIP:,a-2:a+98,c]=np.interp(yy,[p[0] for p in pts],[p[1][c] for p in pts])[:,None]
    if al:IMG[STRIP:,a-2:a+98,3]=np.interp(yy,[p[0] for p in al],[p[1] for p in al])[:,None]
ramp('crystal',[(0,(.04,.34,.46)),(.3,(.08,.66,.78)),(.65,(.18,.88,.94)),(1,(.72,1.,1.))],[(0,.10),(.3,.35),(.65,.65),(1,.9)])
ramp('crystal2',[(0,(.04,.30,.44)),(.35,(.07,.58,.74)),(1,(.55,.97,1.))],[(0,.10),(.4,.35),(1,.8)])
for n in('crystal','crystal2'):a=420+COLS.index(n)*100;IMG[STRIP:,a-2:a+48,:3]*=.82
ramp('claw',[(0,(.42,.30,.38)),(.18,(.75,.60,.52)),(.5,(.98,.92,.78)),(1,(1,.98,.92))]);ramp('tooth',[(0,(.93,.80,.66)),(.2,(1.,.96,.86)),(1,(1,1,.96))]);ramp('horn',[(0,(.35,.22,.38)),(.35,(.80,.62,.52)),(.7,(1,.92,.75)),(1,(1,.97,.88))])
ramp('tongue',[(0,(.70,.20,.34)),(.6,(.95,.42,.52)),(1,(1,.55,.62))]);ramp('orange',[(0,(1,.42,.06)),(1,(1,.50,.10))]);ramp('white',[(0,(.95,.95,.98)),(1,(1,1,1))])
# olho: esclera, iris em degrade, fenda redonda e dois brilhos
gy,gx=np.mgrid[STRIP:STRIP+408,0:410];q=np.hypot(gx-204.5,gy-(STRIP+203.5))/196;an=np.arctan2(gy-(STRIP+203.5),gx-204.5);dx=(gx-204.5)/196;dy=(gy-(STRIP+203.5))/196
sc=np.ones((*q.shape,3),F)*A(1,.84,.22);e=step(.45,.95,q)[...,None];sc=sc*(1-e)+A(.93,.52,.08)*e
pu=np.hypot(dx,dy)/.27;e=step(1.04,.96,pu)[...,None];sc=sc*(1-e)+A(.03,.02,.10)*e
for hx,hy,hr in((-.09,.12,.085),(.10,-.11,.035)):e=step(hr+.012,hr-.012,np.hypot(dx-hx,dy-hy))[...,None];sc=sc*(1-e)+e
IMG[STRIP:STRIP+408,0:410,:3]=sc;IMG[STRIP:STRIP+408,0:410,3]=.28*step(.96,1.04,pu)*step(.98,.8,q)
im=bpy.data.images.new('KJ_KaijuSkin',S,S,alpha=True);im.alpha_mode='CHANNEL_PACKED';im.pixels.foreach_set(np.clip(IMG,0,1).astype(F).ravel());im.filepath_raw=os.path.join(HERE,'KJ_KaijuSkin.png');im.file_format='PNG';im.save()
# ---------------------------------------------------------------- saida
mt=bpy.data.materials.new('Kaiju');me.materials.append(mt)
with open(os.path.join(HERE,'kaiju_joints.txt'),'w') as f:
    for k,j in JOINT.items():f.write('%s %.2f %.2f %.2f\n'%(k,-j[0],j[2],-j[1]))
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE,'Kaiju.blend'))
bpy.ops.export_scene.fbx(filepath=os.path.join(HERE,'Kaiju.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',bake_space_transform=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='OFF',add_leaf_bones=False,bake_anim=False)
print('KAIJU',sum(len(f)-2 for f in FC),'tris',len(V),'verts',round(time.time()-T0,1),'s')
