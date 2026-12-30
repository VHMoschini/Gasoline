# kitlib + materiais: cada face leva um quadro da folha NV_Mats (materiais.py) e coordenadas em metros na segunda UV.
# uv.y = luz propria + 2 x material. O material sai da cor (tabela MATS), do padrao da peca (k.tx) ou de tex= na forma.
from kitlib import *
import kitlib
LISO,REBOCO,CANTARIA,TELHA,TABUA,GRAMA,ROCHA,AREIA,CALCADA,FOLHA,CONCRETO,CORAL,AZULEJO,PELE,MARMORE,CASCA=range(16)
MATS=[]      # (cor, material): vale para a cor mais clara ou mais escura tambem
def mats(m,*cs):
    for c in cs:MATS.append((H(c) if isinstance(c,str) else c,m))
def _chroma(c):q=max(max(c),.001);return tuple(x/q for x in c)
def _acha(c):
    a=_chroma(c);best=.045;r=None
    for q,m in MATS:
        b=_chroma(q);d=max(abs(a[i]-b[i]) for i in range(3))
        if d<best:best=d;r=m
    return r
class K(kitlib.K):
    def __init__(s,name,ground=True,ao=.62,tx=0):super().__init__(name,ground,ao);s.m=[];s.tx=tx;s.livre=False
    def add(s,vs,fs,col,M=None,sway=0,emit=0,tex=None):
        a=len(s.v);super().add(vs,fs,col,M,sway,emit)
        if tex is None:
            c=s.c[a+(len(s.v)-a)//2];e=s.u[a][1];w=max(u[0] for u in s.u[a:]);r=None if s.livre else _acha(c)
            tex=0 if e>.25 or w>.35 else r if r is not None else s.tx
        s.m+=[tex]*(len(s.v)-a)
    def done(s,smooth=48):
        o=super().done(smooth);me=o.data;u0=me.uv_layers[0];u1=me.uv_layers.new(name='Metros')
        for p in me.polygons:
            n=p.normal;t=s.m[p.vertices[0]];h=math.hypot(n.x,n.y);a=round(math.atan2(n.y,n.x)/(math.pi/4))*(math.pi/4) if h>.12 else -math.pi/2
            tx,ty=-math.sin(a),math.cos(a);ox,oy=math.cos(a),math.sin(a)
            for l in p.loop_indices:
                v=me.vertices[me.loops[l].vertex_index].co;u0.data[l].uv.y=min(1,u0.data[l].uv.y)+2*t
                u1.data[l].uv=(v.x*tx+v.y*ty,v.z if abs(n.z)<.35 else -(v.x*ox+v.y*oy) if h>.12 else v.y) if abs(n.z)<.9 or h>.12 else (v.x,v.y)
        return o
def loft(k,secs,col,n=10,caps=True,M=None,**kw):
    """Pele por cima de aneis (centro, eixo x, eixo y): corpo de bicho, casco, raiz."""
    vs=[];fs=[]
    for c,a,b in secs:
        c,a,b=Vector(c),Vector(a),Vector(b)
        for j in range(n):q=2*math.pi*j/n;vs.append(c+a*math.cos(q)+b*math.sin(q))
    for i in range(len(secs)-1):
        for j in range(n):fs.append((i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j))
    if caps:fs.append(tuple(range(n))[::-1]);fs.append(tuple((len(secs)-1)*n+j for j in range(n)))
    k.add(vs,fs,col,M,**kw)
def escultura(k,balls,col,alvo=900,res=.09,M=None,liso=2,**kw):
    """Junta elipsoides (centro, raios, rotacao z/x) numa pele unica (remesh) e reduz para 'alvo' triangulos: bicho sem emenda."""
    b=bmesh.new()
    for it in balls:
        c,r=it[0],it[1];rot=it[2] if len(it)>2 else (0,0,0)
        T=Matrix.Translation(c)@Matrix.Rotation(rot[2],4,'Z')@Matrix.Rotation(rot[1],4,'Y')@Matrix.Rotation(rot[0],4,'X')@Matrix.Diagonal((*r,1));bmesh.ops.create_icosphere(b,subdivisions=3,radius=1,matrix=T)
    me=bpy.data.meshes.new('t');b.to_mesh(me);b.free();o=bpy.data.objects.new('t',me);bpy.context.scene.collection.objects.link(o)
    m=o.modifiers.new('r','REMESH');m.mode='VOXEL';m.voxel_size=res
    m=o.modifiers.new('s','SMOOTH');m.factor=.6;m.iterations=liso*4
    m=o.modifiers.new('d','DECIMATE');bpy.context.view_layer.update();e=o.evaluated_get(bpy.context.evaluated_depsgraph_get());tot=sum(len(p.vertices)-2 for p in e.data.polygons);m.ratio=min(1,alvo/max(1,tot))
    bpy.context.view_layer.update();e=o.evaluated_get(bpy.context.evaluated_depsgraph_get());q=e.to_mesh();vs=[v.co.copy() for v in q.vertices];fs=[tuple(p.vertices) for p in q.polygons];e.to_mesh_clear();bpy.data.objects.remove(o)
    k.add(vs,fs,col,M,**kw);return len(fs)

class _Ops:
    """Pecas abertas (canos, saias, aros) guardam o lado de fora com que foram desenhadas; so as fechadas sao recalculadas."""
    def __getattr__(s,n):return getattr(bmesh.ops,n)
    def recalc_face_normals(s,b,faces):
        b.faces.ensure_lookup_table();seen=set()
        for f in b.faces:
            if f.index in seen:continue
            isl=[];pil=[f];seen.add(f.index);fechada=True
            while pil:
                g=pil.pop();isl.append(g)
                for e in g.edges:
                    if len(e.link_faces)!=2:fechada=False
                    for h in e.link_faces:
                        if h.index not in seen:seen.add(h.index);pil.append(h)
            if fechada:bmesh.ops.recalc_face_normals(b,faces=isl)
class _BM:
    ops=_Ops()
    def __getattr__(s,n):return getattr(bmesh,n)
def abertas():kitlib.bmesh=_BM()
