# Biblioteca das pecas de cenario (cor por vertice com oclusao assada, sem textura).
# UV = (brilho especular ou balanco do vento, luz propria). Frente das pecas = -Y no Blender = +Z na Unity.
# Tirada de ArtSource/Island/kit.py; usada por ArtSource/Cozinha e ArtSource/Avalanche.
import bpy,bmesh,math,random,sys,os
from mathutils import Vector,Matrix,noise
from mathutils.bvhtree import BVHTree
bpy.ops.wm.read_factory_settings(use_empty=True)
mat=bpy.data.materials.new('Kit');mat.use_nodes=True
nt=mat.node_tree;vc=nt.nodes.new('ShaderNodeVertexColor');vc.layer_name='Col'
bs=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED');nt.links.new(vc.outputs[0],bs.inputs['Base Color']);bs.inputs['Roughness'].default_value=.6
def H(s):
    s=s.lstrip('#');return tuple(int(s[i:i+2],16)/255 for i in(0,2,4))
def mix(a,b,t):t=max(0,min(1,t));return tuple(a[i]+(b[i]-a[i])*t for i in range(3))
def mul(a,k):return tuple(x*k for x in a)
# Acabamento fino: perfis e canos ganham curvas de verdade e mais lados. Liga com fino(1); pecas pequenas repetidas ficam com 0.
HQ=0
def fino(v):
    global HQ;HQ=v
def _soft(P,it=2,mx=.30,keep=22):
    """Corta quinas (Chaikin): curva suave que nunca passa do contorno. Quinas acima de `keep` graus so perdem a ponta."""
    P=[tuple(p) for p in P]
    for _ in range(it):
        o=[P[0]]
        for i in range(1,len(P)-1):
            a,b,c=Vector(P[i-1]),Vector(P[i]),Vector(P[i+1]);d,e=b-a,c-b
            if d.length<1e-5 or e.length<1e-5:o.append(P[i]);continue
            g=math.degrees(d.angle(e))
            if g<11:o.append(P[i]);continue
            q=mx if g<75 else mx*.45;o+=[tuple(b-d*q),tuple(b+e*q)]
        P=o+[P[-1]]
    return P
class K:
    def __init__(s,name,ground=True,ao=.62):s.n=name;s.v=[];s.f=[];s.c=[];s.u=[];s.g=ground;s.ao=ao;s.seg=2
    def add(s,vs,fs,col,M=None,sway=0,emit=0):
        o=len(s.v);vs=[Vector(v) for v in vs]
        if M is not None:vs=[M@v for v in vs]
        z0=min(v.z for v in vs);z1=max(v.z for v in vs)
        for v in vs:
            t=(v.z-z0)/max(.001,z1-z0);s.v.append(v);s.c.append(col(v,t) if callable(col) else col);s.u.append((sway(v,t) if callable(sway) else sway,emit))
        s.f+=[tuple(o+i for i in f) for f in fs]
    def bm(s,b,col,M=None,**k):
        b.verts.index_update();b.verts.ensure_lookup_table()
        s.add([v.co.copy() for v in b.verts],[[v.index for v in f.verts] for f in b.faces],col,M,**k);b.free()
    # caixa arredondada, com afunilamento e torcao opcionais
    def rbox(s,c,sz,col,bev=.15,rot=(0,0,0),taper=1,seg=2,rough=0,M=None,**k):
        b=bmesh.new();bmesh.ops.create_cube(b,size=1)
        for v in b.verts:
            q=taper if v.co.z>0 else 1;v.co=Vector((v.co.x*sz[0]*q,v.co.y*sz[1]*q,v.co.z*sz[2]))
        if bev>0:bmesh.ops.bevel(b,geom=b.edges[:],offset=min(bev,min(sz)*.45),segments=min(seg,s.seg),profile=.6,affect='EDGES')
        if rough:
            for v in b.verts:v.co+=noise.noise_vector((v.co+Vector(c))*(.9/max(.3,rough*3)))*rough
        T=Matrix.Translation(c)@Matrix.Rotation(rot[2],4,'Z')@Matrix.Rotation(rot[1],4,'Y')@Matrix.Rotation(rot[0],4,'X')
        s.bm(b,col,(M@T) if M is not None else T,**k)
    def blob(s,c,r,col,sub=2,amp=.12,fr=.8,flat=None,M=None,**k):
        if HQ and sub<4 and (max(r) if hasattr(r,'__len__') else r)>1.3:sub+=1
        b=bmesh.new();bmesh.ops.create_icosphere(b,subdivisions=sub,radius=1);r=(r,)*3 if not hasattr(r,'__len__') else r
        for v in b.verts:
            d=1+noise.noise(v.co*fr*2+Vector(c))*amp*2;v.co=Vector((v.co.x*r[0],v.co.y*r[1],v.co.z*r[2]))*d
            if flat is not None and v.co.z<flat:v.co.z=flat
        T=Matrix.Translation(c);s.bm(b,col,(M@T) if M is not None else T,**k)
    def tube(s,pts,rad,col,n=8,cap=True,M=None,**k):
        if HQ and len(pts)>2:
            L=[0]
            for i in range(1,len(pts)):L.append(L[-1]+(Vector(pts[i])-Vector(pts[i-1])).length)
            q=_soft([tuple(p) for p in pts],2 if len(pts)<9 else 1);l=0;rr=[]
            for i,p in enumerate(q):
                if i:l+=(Vector(p)-Vector(q[i-1])).length
                if hasattr(rad,'__len__'):
                    t=i/(len(q)-1)*L[-1] if 0 else min(L[-1],l*1.0);j=max(0,min(len(L)-2,next((h for h in range(len(L)-1) if L[h+1]>=t),len(L)-2)));f=max(0,min(1,(t-L[j])/max(1e-5,L[j+1]-L[j])));rr.append(rad[j]+(rad[j+1]-rad[j])*f)
            if rr:rr[-1]=rad[-1];rad=rr
            pts=q
        if HQ and n>6 and (max(rad) if hasattr(rad,'__len__') else rad)>.45:n=min(20,n+5)
        pts=[Vector(p) for p in pts];vs=[];fs=[]
        ref=Vector((0,1,0)) if abs((pts[-1]-pts[0]).normalized().y)<.9 else Vector((1,0,0))
        for i,p in enumerate(pts):
            t=(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]).normalized();a=t.cross(ref).normalized();b=t.cross(a);r=rad[i] if hasattr(rad,'__len__') else rad
            for j in range(n):q=2*math.pi*j/n;vs.append(p+(a*math.cos(q)+b*math.sin(q))*r)
        for i in range(len(pts)-1):
            for j in range(n):fs.append((i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j))
        if cap:fs.append(tuple(range(n))[::-1]);fs.append(tuple((len(pts)-1)*n+j for j in range(n)))
        s.add(vs,fs,col,M,**k)
    def lathe(s,prof,col,n=12,c=(0,0,0),M=None,a0=0,a1=2*math.pi,**k):
        if HQ and n>7:
            prof=_soft(prof,2,.26) if len(prof)>2 else prof;n=min(34,int(n*(1.45 if max(r for r,z in prof)>2 else 1.15)))
        full=abs(a1-a0-2*math.pi)<1e-4;m=n if full else n+1;vs=[];fs=[]
        for r,z in prof:
            for j in range(m):q=a0+(a1-a0)*j/n;vs.append((c[0]+r*math.cos(q),c[1]+r*math.sin(q),c[2]+z))
        for i in range(len(prof)-1):
            for j in range(n):fs.append((i*m+j,i*m+(j+1)%m,(i+1)*m+(j+1)%m,(i+1)*m+j))
        s.add(vs,fs,col,M,**k)
    # folha dobrada ao meio, seguindo uma curva
    def leaf(s,pts,wid,col,fold=.35,M=None,side=None,**k):
        pts=[Vector(p) for p in pts];vs=[];fs=[]
        for i,p in enumerate(pts):
            t=(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]).normalized();r=side or t.cross(Vector((0,0,1)))
            r=Vector(r).normalized();up=r.cross(t).normalized();w=wid[i]
            vs+=[p-r*w-up*w*fold,p+up*.02,p+r*w-up*w*fold]
        for i in range(len(pts)-1):
            a=i*3;fs+=[(a,a+1,a+4,a+3),(a+1,a+2,a+5,a+4)]
        s.add(vs,fs,col,M,**k)
    def done(s,smooth=48):
        me=bpy.data.meshes.new(s.n);me.from_pydata(s.v,[],s.f);me.update()
        b=bmesh.new();b.from_mesh(me);bmesh.ops.recalc_face_normals(b,faces=b.faces);b.to_mesh(me);b.free();me.update()
        nrm=[v.normal.copy() for v in me.vertices]
        tree=BVHTree.FromPolygons([v.co for v in me.vertices],[p.vertices[:] for p in me.polygons]);sz=max(max(v.co[i] for v in me.vertices)-min(v.co[i] for v in me.vertices) for i in range(3))
        L=min(sz*.45,9);dirs=[]
        for i in range(28):
            z=1-(2*i+1)/28;q=i*2.39996;r=math.sqrt(1-z*z);dirs.append(Vector((r*math.cos(q),r*math.sin(q),z)))
        cols=[]
        for i,v in enumerate(me.vertices):
            n=nrm[i];hit=0;tot=0
            for d in dirs:
                w=d.dot(n)
                if abs(w)<.12:continue
                if w<0:d=-d;w=-w
                o=v.co+n*.04+d*.03;tot+=w;h=tree.ray_cast(o,d,L)
                if h[0] is not None:hit+=w*(1-h[3]/L*.7)
                elif s.g and d.z<0 and o.z/-d.z<L:hit+=w*.55
            a=1-min(1,hit/max(.01,tot))*s.ao*1.25;a=max(.3,a);c=s.c[i]
            if s.u[i][1]>.5:a=1
            cols.append((c[0]*a**.85,c[1]*a,c[2]*a**.8,1))      # sombra puxa para o frio
        u=me.uv_layers.new(name='UVMap');ca=me.color_attributes.new('Col','FLOAT_COLOR','CORNER')
        for i,l in enumerate(me.loops):u.data[i].uv=s.u[l.vertex_index];ca.data[i].color=cols[l.vertex_index]
        me.shade_smooth();me.set_sharp_from_angle(angle=math.radians(smooth))
        me.materials.append(mat);o=bpy.data.objects.new(s.n,me);bpy.context.scene.collection.objects.link(o);return o
grad=lambda a,b,p=1:(lambda v,t:mix(a,b,t**p))
_F={}
def _font(f):
    if f not in _F:
        w='C:/Windows/Fonts/'+f;_F[f]=bpy.data.fonts.load(w if os.path.exists(w) else '/System/Library/Fonts/Supplemental/Arial Black.ttf')      # PC ou Mac
    return _F[f]
def text(k,s,size,c,col,depth=.3,M=None,font='ariblk.ttf',width=None,**kw):
    """Letra em relevo, de pe, virada para -Y, centrada em c. width = largura maxima."""
    cu=bpy.data.curves.new('t','FONT');cu.body=s;cu.font=_font(font);cu.size=size;cu.extrude=depth/2;cu.align_x='CENTER';cu.align_y='CENTER';cu.resolution_u=2
    o=bpy.data.objects.new('t',cu);bpy.context.scene.collection.objects.link(o);bpy.context.view_layer.update()
    me=o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh();vs=[v.co.copy() for v in me.vertices];fs=[tuple(p.vertices) for p in me.polygons]
    w=max(v.x for v in vs)-min(v.x for v in vs);q=min(1,width/w) if width else 1
    T=Matrix.Translation(c)@Matrix.Rotation(math.pi/2,4,'X')@Matrix.Diagonal((q,q,1,1))
    k.add(vs,fs,col,(M@T) if M is not None else T,**kw);o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear();bpy.data.objects.remove(o)
def eyes(k,c,gap,r,look=(0,0),M=None,lid=None,brow=None,INK=(.09,.07,.12)):
    """Par de olhos de desenho virado para -Y. look = desvio da pupila (-1..1)."""
    c=Vector(c)
    for s in(-1,1):
        p=c+Vector((s*gap,0,0));k.blob(p,(r,r*.45,r*1.15),(1,1,.97),getattr(k,'esub',2),0,M=M,sway=.6)
        k.blob(p+Vector((look[0]*r*.38,-r*.33,look[1]*r*.45)),(r*.5,r*.22,r*.58),INK,1,0,M=M,sway=.9)
        k.blob(p+Vector((look[0]*r*.38+r*.16,-r*.53,look[1]*r*.45+r*.24)),(r*.14,r*.06,r*.14),(1,1,1),1,0,M=M,emit=1)
        if lid:k.blob(p+Vector((0,r*.05,r*.42)),(r*1.08,r*.5,r*.8),lid,2,0,M=M)
        if brow:k.rbox(p+Vector((0,-r*.3,r*1.5)),(r*1.7,r*.35,r*.36),brow[0],r*.12,(0,s*brow[1],0),M=M)
def smile(k,c,w,h,r,col,M=None,n=7,open_=None):
    """Boca: curva de -w a w; h>0 sorri. open_ = cor de dentro, para boca aberta."""
    c=Vector(c);P=[c+Vector((w*(2*i/n-1),0,h*((2*i/n-1)**2)-h*.5)) for i in range(n+1)]
    if open_:
        vs=P+[c+Vector((0,-.01,h*.55))];k.add(vs,[(i,i+1,n+1) for i in range(n)],open_,M)
        k.tube(P+[P[0]],r,col,5,M=M)
    else:k.tube(P,r,col,5,M=M)
def finish(prefix,OUT,BL,PREV,groups,note):
    bpy.context.scene['nota']=note
    bpy.ops.wm.save_as_mainfile(filepath=BL);bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(filepath=OUT,use_selection=True,axis_forward='-Z',axis_up='Y',bake_space_transform=True,apply_scale_options='FBX_SCALE_ALL',colors_type='LINEAR',mesh_smooth_type='OFF',use_mesh_modifiers=False,add_leaf_bones=False,bake_anim=False)
    objs=[o for o in bpy.data.objects if o.name.startswith(prefix)]
    print('KIT','; '.join('%s %d'%(o.name[len(prefix):],sum(len(p.vertices)-2 for p in o.data.polygons)) for o in objs))
    if not PREV:return
    s=bpy.context.scene;w=bpy.data.worlds.new('w');s.world=w;w.use_nodes=True;bg=w.node_tree.nodes.get('Background') or w.node_tree.nodes.new('ShaderNodeBackground');bg.inputs[0].default_value=(.8,.85,1,1);bg.inputs[1].default_value=.8
    sun=bpy.data.objects.new('sun',bpy.data.lights.new('sun','SUN'));sun.data.energy=2.6;sun.rotation_euler=(.75,.2,-.5);s.collection.objects.link(sun)
    cam=bpy.data.objects.new('cam',bpy.data.cameras.new('cam'));s.collection.objects.link(cam);s.camera=cam
    s.render.engine='CYCLES';s.cycles.samples=6;s.cycles.device='CPU';s.render.resolution_x=1300;s.render.resolution_y=640;s.view_settings.view_transform='Standard'
    # cada peca vira uma celula do mesmo tamanho: normaliza a escala para comparar o desenho
    used=set();groups=[[prefix+n for n in g] for g in groups];rest=[o.name for o in objs if not any(o.name in g for g in groups)]
    for i in range(0,0 if len(groups)==1 else len(rest),18):groups.append(rest[i:i+18])
    for gi,g in enumerate(groups):
        cols=6 if len(g)>8 else 4;rows=math.ceil(len(g)/cols)
        for o in objs:o.hide_render=o.name not in g
        for i,n in enumerate(g):
            o=bpy.data.objects[n];q=9/max(o.dimensions.x,o.dimensions.z,o.dimensions.y*.8);bb=[Vector(c) for c in o.bound_box];mid=sum(bb,Vector())/8
            o.scale=(q,)*3;o.rotation_euler=(0,0,.35);o.location=Vector(((i%cols)*11,(i//cols)*7,(i//cols)*-10.5))-Matrix.Rotation(.35,3,'Z')@mid*q
        W=cols*11;Hh=rows*10.5;cam.data.type='ORTHO';cam.data.ortho_scale=max(W,Hh*2.03)+1;c=Vector((W/2-5.5,rows*3.5,-Hh/2+5.2));cam.location=c+Vector((0,-200,40));cam.rotation_euler=(c-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.clip_end=2000
        s.render.filepath=os.path.join(PREV,'kit_%d.png'%gi);bpy.ops.render.render(write_still=True)
