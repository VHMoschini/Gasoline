# Biblioteca dos carros: tudo sai de medidas (x direita, f frente, z cima) em metros, rodas no centro.
# A cor vem do atlas Cars_*.png que a garagem ja troca: quadrante de cima = pintura, colunas = cores fixas.
import bpy, math
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree

COLS=dict(white=0,black=1,amber=2,red=3,orange=4,blue=5,cream=6,gold=7,pink=8,green=9)
def uv(col,z,s=None):
    """cor -> uv. 'paint' clareia com a altura; as outras usam o tom s (0 escuro, 1 claro)."""
    if isinstance(col,tuple): return col
    if ':' in col: col,s=col.split(':');s=float(s)
    if col=='paint':
        k=s if s is not None else .30+.62*max(0,min(1,(z-.15)/1.25));return (.75,.5+.5*k)
    if col=='trim': return (.2,.8)
    if col=='glass': return (8/512,.5+.5*(.16 if s is None else s))
    if col=='steel': return (8/512,.5*(.38 if s is None else s))
    if col in('lamp','tail','blink','ice'): return ({'tail':484,'blink':492,'lamp':500,'ice':508}[col]/512,4/512)
    return ((COLS[col]*16+8)/512,.5*(.7 if s is None else s))

def clip(poly,conv,ax):
    """recorta um poligono 3D pelo convexo 2D (projecao nos eixos ax)."""
    a,b=ax;area=sum(conv[i][0]*conv[(i+1)%len(conv)][1]-conv[(i+1)%len(conv)][0]*conv[i][1] for i in range(len(conv)))
    if area<0: conv=conv[::-1]
    for i in range(len(conv)):
        p,q=conv[i],conv[(i+1)%len(conv)];ex,ey=q[0]-p[0],q[1]-p[1]
        d=[ex*(v[b]-p[1])-ey*(v[a]-p[0]) for v in poly];out=[]
        for j in range(len(poly)):
            k=(j+1)%len(poly)
            if d[j]>=-1e-9: out.append(poly[j])
            if (d[j]>1e-9 and d[k]<-1e-9) or (d[j]<-1e-9 and d[k]>1e-9): out.append(poly[j]+(poly[k]-poly[j])*(d[j]/(d[j]-d[k])))
        poly=out
        if len(poly)<3: return []
    return poly

def nrm(p):
    n=V((0,0,0))
    for i in range(len(p)): n+=p[i].cross(p[(i+1)%len(p)])
    return n.normalized() if n.length>1e-12 else V((0,0,1))

class Part:
    """monte de faces com cor. Espelha em x quando pedido."""
    def __init__(s,name): s.name=name;s.F=[]
    def face(s,pts,col,mirror=False):
        pts=[V(p) for p in pts];s.F.append((pts,col))
        if mirror: s.F.append(([V((-p.x,p.y,p.z)) for p in pts][::-1],col))
    def grid(s,rows,col,mirror=False,flip=False,loop=False):
        for i in range(len(rows)-1):
            A,B=rows[i],rows[i+1];n=len(A)
            for j in range(n if loop else n-1):
                k=(j+1)%n;q=[A[j],A[k],B[k],B[j]]
                u=[]
                for p in q:
                    if all((V(p)-V(o)).length>1e-5 for o in u): u.append(p)
                if len(u)<3: continue
                if flip: u=u[::-1]
                s.face(u,col(i,j) if callable(col) else col,mirror)
    def box(s,c,sz,col,bev=.012,rot=None,mirror=False,top=1.0,topf=1.0):
        """caixa chanfrada; top/topf afinam a face de cima em x e f."""
        hx,hy,hz=[a/2 for a in sz];b=min(bev,hx*.9,hy*.9,hz*.9);R=[]
        for z,ins in((-hz,b),(-hz+b,0),(hz-b,0),(hz,b)):
            t=(z+hz)/(2*hz);kx=1+(top-1)*t;ky=1+(topf-1)*t;x,y=hx*kx,hy*ky
            R.append([V(p) for p in((x-ins,y-ins-b,z),(x-ins-b,y-ins,z),(-x+ins+b,y-ins,z),(-x+ins,y-ins-b,z),(-x+ins,-y+ins+b,z),(-x+ins+b,-y+ins,z),(x-ins-b,-y+ins,z),(x-ins,-y+ins+b,z))])
        s._place(R,c,rot,col,mirror)
    def cyl(s,c,r,h,col,n=12,axis='z',r2=None,rot=None,mirror=False,bev=0,caps=None):
        r2=r if r2 is None else r2;pr=[(r-bev,-h/2),(r,-h/2+bev),(r2,h/2-bev),(r2-bev,h/2)] if bev else [(r,-h/2),(r2,h/2)]
        R=[]
        for q,z in pr:
            ring=[]
            for i in range(n):
                a=2*math.pi*(i+.5)/n;x,y=q*math.cos(a),q*math.sin(a)
                ring.append(V((x,y,z)) if axis=='z' else V((z,x,y)) if axis=='x' else V((y,z,x)))
            R.append(ring)
        s._place(R,c,rot,col,mirror,caps)
    def _place(s,R,c,rot,col,mirror,caps=None):
        c=V(c)
        if rot:
            from mathutils import Euler
            m=Euler([math.radians(a) for a in rot]).to_matrix();R=[[m@p for p in r] for r in R]
        R=[[p+c for p in r] for r in R]
        s.grid(R,col,mirror,loop=True)
        s.face(R[0][::-1],caps or col,mirror);s.face(R[-1],caps or col,mirror)
    def tube(s,pts,r,col,n=6,mirror=False):
        pts=[V(p) for p in pts];R=[]
        for i,p in enumerate(pts):
            d=(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]).normalized()
            a=d.cross(V((0,0,1)) if abs(d.z)<.9 else V((0,1,0))).normalized();b=a.cross(d)
            k=1
            if 0<i<len(pts)-1: k=1/max(.5,math.cos((pts[i+1]-p).angle(p-pts[i-1])/2))
            R.append([p+(a*math.cos(2*math.pi*j/n)+b*math.sin(2*math.pi*j/n))*r*k for j in range(n)])
        s.grid(R,col,mirror,loop=True,flip=True);s.face(R[0],col,mirror);s.face(R[-1][::-1],col,mirror)
    def stamp(s,src,axis,poly,out,col,mirror=False,wall=None,flat=None,bev=0,thr=.12,min_=None):
        """copia a superficie 'src' dentro do convexo 'poly', afastada 'out': adesivo, vidro, farol, vinco.
        axis: '+x' (f,z)  '+f' '-f' (x,z)  '+z' (x,f). flat: plano fixo no eixo (bloco de face reta)."""
        k={'x':0,'f':1,'z':2}[axis[1]];sg=1 if axis[0]=='+' else -1
        ax={0:(1,2),1:(0,2),2:(0,1)}[k];D=V([sg if i==k else 0 for i in range(3)]);got=[]
        for pts,_ in src:
            n=nrm(pts)
            if n.dot(D)<thr: continue
            if min_ is not None and max(p[k]*sg for p in pts)<min_: continue
            q=clip(pts,poly,ax)
            if q and len(q)>=3:
                a=sum((q[i]-q[0]).cross(q[i+1]-q[0]).length for i in range(1,len(q)-1))
                if a>1e-7: got.append((q,n))
        key=lambda p:(round(p.x,4),round(p.y,4),round(p.z,4));acc={}
        for q,n in got:
            for p in q: acc.setdefault(key(p),V((0,0,0)));acc[key(p)]+=n
        def lift(p):
            if flat is not None: r=p.copy();r[k]=flat;return r
            n=acc[key(p)].normalized();return p+(D*out if out>.02 else n*out)
        E={}
        for q,n in got:
            for i in range(len(q)):
                a,b=key(q[i]),key(q[(i+1)%len(q)])
                if a!=b: E[(a,b)]=(q[i],q[(i+1)%len(q)])
        for q,n in got: s.face([lift(p) for p in q],col,mirror)
        if out>.006 or flat is not None:
            for (a,b),(p,q) in E.items():
                if (b,a) not in E: s.face([p-D*.01,q-D*.01,lift(q),lift(p)],wall or col,mirror)
        return got
    def line(s,src,axis,pts,w,col='black:.12',out=.004,mirror=False,closed=False,**k):
        n=len(pts)
        for i in range(n if closed else n-1):
            a=V((*pts[i],0));b=V((*pts[(i+1)%n],0));d=(b-a).normalized()*(w/2);e=V((-d.y,d.x,0))
            s.stamp(src,axis,[tuple((p)[:2]) for p in(a-d-e,b+d-e,b+d+e,a-d+e)],out,col,mirror,**k)
    def closed(s,n0):
        """vira para fora as faces de um solido fechado criado desde n0."""
        v=0;o=s.F[n0][0][0]
        for p,_ in s.F[n0:]:
            for i in range(1,len(p)-1): v+=(p[0]-o).dot((p[i]-o).cross(p[i+1]-o))
        if v<0: s.F[n0:]=[(p[::-1],c) for p,c in s.F[n0:]]
    def tris(s): return sum(len(p)-2 for p,_ in s.F)
    def build(s,smooth=32):
        vs=[];ix={};fs=[];cs=[]
        for pts,col in s.F:
            f=[]
            for p in pts:
                k=(round(p.x,4),round(p.y,4),round(p.z,4))
                if k not in ix: ix[k]=len(vs);vs.append((-p.x,-p.y,p.z))
                if ix[k] not in f: f.append(ix[k])
            if len(f)>2: fs.append(f);cs.append((col,pts))
        me=bpy.data.meshes.new(s.name);me.from_pydata(vs,[],fs);L=me.uv_layers.new(name='UVMap')
        i=0
        for p,(col,_) in zip(me.polygons,cs):
            for li in p.loop_indices: L.data[li].uv=uv(col,me.vertices[me.loops[li].vertex_index].co.z)
        # quina: angulo forte ou troca de cor
        me.update();ed={}
        for p in me.polygons:
            p.use_smooth=True
            for e in p.edge_keys: ed.setdefault(e,[]).append(p.index)
        for e in me.edges:
            q=ed.get(tuple(sorted(e.vertices)),[])
            e.use_edge_sharp=len(q)!=2 or cs[q[0]][0]!=cs[q[1]][0] or me.polygons[q[0]].normal.angle(me.polygons[q[1]].normal,0)>math.radians(smooth)
        o=bpy.data.objects.new(s.name,me);bpy.context.scene.collection.objects.link(o);return o

def lerp(a,b,t): return a+(b-a)*t
def pl(pts,f):
    """linha quebrada (f,z) ordenada."""
    pts=sorted(pts)
    if f<=pts[0][0]: return pts[0][1]
    for a,b in zip(pts,pts[1:]):
        if f<=b[0]: return lerp(a[1],b[1],(f-a[0])/max(1e-6,b[0]-a[0]))
    return pts[-1][1]
