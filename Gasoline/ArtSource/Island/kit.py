# Kit da Ilha do Vulcao (pecas originais). Uso:
#   blender --background --python kit.py -- <saida.fbx> <saida.blend> <pasta das previas>
# Sem textura: cor por vertice com oclusao assada. UV = (balanco do vento, brilho proprio).
# Frente das pecas = -Y no Blender = +Z na Unity.
import bpy,bmesh,math,random,sys,os
from mathutils import Vector,Matrix,noise
from mathutils.bvhtree import BVHTree
OUT,BL,PREV=sys.argv[-3:]
bpy.ops.wm.read_factory_settings(use_empty=True)
R=random.Random(11)
mat=bpy.data.materials.new('IslandKit');mat.use_nodes=True
nt=mat.node_tree;vc=nt.nodes.new('ShaderNodeVertexColor');vc.layer_name='Col'
bs=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED');nt.links.new(vc.outputs[0],bs.inputs['Base Color']);bs.inputs['Roughness'].default_value=.8
def H(s):
    s=s.lstrip('#');return tuple(int(s[i:i+2],16)/255 for i in(0,2,4))
def mix(a,b,t):t=max(0,min(1,t));return tuple(a[i]+(b[i]-a[i])*t for i in range(3))
def mul(a,k):return tuple(x*k for x in a)
BARK,BARKD=H('b9824f'),H('6e4327');LEAF,LEAFL,LEAFD=H('3fae3a'),H('a5dc3f'),H('13705a')
STONE,STONED,MOSS=H('a9a08f'),H('5f5a66'),H('7fb83a');SAND=H('f4d79a')
WOOD,WOODD,WOODL=H('b8743a'),H('6b3d20'),H('e2a75c')
REDC,WHITE,YEL,TEAL,PINK,ORANGE,PURP,INK=H('e8402f'),H('fff4e0'),H('ffc62e'),H('14b8b0'),H('ff5d8f'),H('ff8a2a'),H('8a4fd8'),H('2a2230')
LAVA,LAVAH=H('ff5a14'),H('ffd34a');STRAW,STRAWD=H('e9bd5e'),H('a06a2c')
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
        b=bmesh.new();bmesh.ops.create_icosphere(b,subdivisions=sub,radius=1);r=(r,)*3 if not hasattr(r,'__len__') else r
        for v in b.verts:
            d=1+noise.noise(v.co*fr*2+Vector(c))*amp*2;v.co=Vector((v.co.x*r[0],v.co.y*r[1],v.co.z*r[2]))*d
            if flat is not None and v.co.z<flat:v.co.z=flat
        T=Matrix.Translation(c);s.bm(b,col,(M@T) if M is not None else T,**k)
    def tube(s,pts,rad,col,n=8,cap=True,M=None,**k):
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
def stone(base=STONE,dark=STONED,moss=.0,seed=0):
    def f(v,t):
        c=mix(dark,base,.25+.75*t);n=noise.noise(v*.55+Vector((seed,0,0)));c=mul(c,1+n*.22)
        return c
    return f
# ---------- vegetacao ----------
def palm(name,h,bend,nl,low=False,seed=0):
    k=K(name,ao=.5);rr=random.Random(seed);seg=5 if low else 9;pts=[];rad=[]
    for i in range(seg+1):
        t=i/seg;pts.append((bend*t*t,0,h*t));rad.append((.62-.3*t+.35*max(0,.18-t)*3))
    sw=lambda v,t:.35*t*t
    if low:k.tube(pts,rad,grad(BARKD,BARK),5,sway=sw)
    else:
        for i in range(seg):    # tronco em aneis encaixados
            a,b=Vector(pts[i]),Vector(pts[i+1]);k.tube([a,a.lerp(b,.85),b],[rad[i]*.86,rad[i]*1.16,rad[i]*.9],grad(mul(BARKD,.9+.1*(i%2)),mix(BARK,WOODL,.25*(i%2))),8,cap=False,sway=(i/seg)**2*.35)
    top=Vector(pts[-1])
    if not low:
        for i in range(4):q=i*1.6;k.blob(top+Vector((math.cos(q)*.55,math.sin(q)*.55,-.35)),.42,grad(H('5a3018'),H('a8683a')),1,.02,sway=.35)
    for i in range(nl):
        q=2*math.pi*i/nl+rr.uniform(-.15,.15);L=rr.uniform(4.6,5.8)*(h/11)**.4;up=rr.uniform(.9,1.7) if i%2 else rr.uniform(.2,.8);n=4 if low else 6;p=[];w=[]
        for j in range(n+1):
            t=j/n;r=L*(t-.12*t*t);z=up*2.3*t-3.6*t*t*(1.1 if i%2 else 1.45);p.append(top+Vector((math.cos(q)*r,math.sin(q)*r,z+.1)));w.append((.25+1.15*math.sin(math.pi*min(1,t*.86+.1))**.8)*(1 if j<n else .12))
        base=mix(LEAFD,LEAF,.75 if i%2 else .35);k.leaf(p,w,(lambda v,t,b=base,o=top,L=L:mix(b,LEAFL,((v-o).length/L)**2*.8)),.5,sway=(lambda v,t,o=top:.35+.65*min(1,(v-o).length/5)))
    return k.done(60)
palm('IS_Palm_A',11,2.6,11,seed=1);palm('IS_Palm_B',14,5.2,12,seed=2);palm('IS_Palm_C',7.5,1.2,10,seed=3);palm('IS_PalmLow',11.5,2.5,7,True,seed=4)
def tree(name,h,low=False,seed=0,a=LEAFD,b=LEAFL):
    k=K(name,ao=.6);rr=random.Random(seed);c=grad(a,b,1.2);sub=1 if low else 2
    k.tube([(0,0,-.5),(0,0,h*.08),(.2,0,h*.3),(-.1,.1,h*.62)],[1.7,1.0,.72,.6],grad(BARKD,BARK),6 if low else 9)
    if not low:
        for i in range(5):q=i*1.256+.3;k.tube([(math.cos(q)*2.3,math.sin(q)*2.3,-.4),(math.cos(q)*1.2,math.sin(q)*1.2,.4),(0,0,h*.2)],[.18,.42,.3],grad(BARKD,BARK),5)
        for i in range(3):q=i*2.1;k.tube([(0,0,h*.45),(math.cos(q)*h*.16,math.sin(q)*h*.16,h*.66)],[.4,.22],BARK,5)
    n=4 if low else 7
    for i in range(n):
        q=i*2.4;r=0 if i==0 else h*rr.uniform(.2,.29);z=h*(.88 if i==0 else rr.uniform(.6,.8));s_=h*(.3 if i==0 else rr.uniform(.18,.25))
        k.blob((math.cos(q)*r,math.sin(q)*r,z),(s_,s_,s_*.72),c,sub,.16,.9,flat=-s_*.35,sway=(lambda v,t:.3+.25*t))
    return k.done(55)
tree('IS_Tree_A',13,seed=5);tree('IS_Tree_B',9.5,seed=9,a=H('1c7f4a'),b=H('d3e04a'));tree('IS_TreeLow',12,True,6)
tree('IS_Tree_Pink',10,seed=12,a=H('c03a86'),b=H('ffb0c8'))
k=K('IS_Bush',ao=.6)
for i in range(4):q=i*1.7;k.blob((math.cos(q)*.9*(i>0),math.sin(q)*.9*(i>0),.55),(1.05,1.0,.95),grad(LEAFD,LEAFL),1,.18,1.2,flat=-.6,sway=lambda v,t:.25*t)
k.done(50)
def plant(name,n,L,w,a,b,seed,rise=1.6):
    k=K(name,ao=.4);rr=random.Random(seed)
    for i in range(n):
        q=2*math.pi*i/n+rr.uniform(-.2,.2);l=L*rr.uniform(.8,1.1);z=rise*rr.uniform(.8,1.25);p=[(math.cos(q)*l*t,math.sin(q)*l*t,z*(2.4*t-1.9*t*t)) for t in(0,.25,.5,.75,1)]
        k.leaf(p,[.08,w*.8,w,w*.7,.04],lambda v,t:mix(a,b,(v.x**2+v.y**2)**.5/L),.3,sway=lambda v,t:.7*min(1,(v.x**2+v.y**2)**.5/L))
    k.done(60)
plant('IS_BigLeaf',8,2.6,.62,LEAFD,H('7bd64a'),3);plant('IS_Grass',9,1.1,.11,H('2f8f3a'),H('d2ea5a'),4,.95)
def flower(name,pet,pet2,h):
    k=K(name,ao=.45);k.tube([(0,0,0),(.25,0,h*.5),(0,0,h)],[.2,.15,.13],grad(LEAFD,LEAF),6,sway=lambda v,t:.6*t)
    for i in(0,1):q=i*2.8+.4;k.leaf([(0,0,h*.18),(math.cos(q)*.9,math.sin(q)*.9,h*.36),(math.cos(q)*1.9,math.sin(q)*1.9,h*.26)],[.05,.5,.05],grad(LEAF,LEAFL),.3,sway=.4)
    c=Vector((0,0,h));T=Matrix.Translation(c)@Matrix.Rotation(-.0,4,'Z')@Matrix.Rotation(.95,4,'X')
    for i in range(8):
        q=i*math.pi/4;d=Vector((math.cos(q),math.sin(q),0));k.leaf([d*.3,d*1.0+Vector((0,0,.32)),d*1.75+Vector((0,0,.3)),d*2.2+Vector((0,0,-.05))],[.2,.62,.66,.18],(lambda v,t,c=c:mix(pet2,pet,min(1,((v-c).length-.4)/1.1))),.22,T,sway=.6)
    k.blob((0,0,.22),(.62,.62,.42),grad(ORANGE,YEL),2,.03,M=T,sway=.6);k.done(60)
flower('IS_Flower_A',PINK,H('fff0c0'),4.2);flower('IS_Flower_B',H('ffb21e'),H('ff5a2a'),3.4);flower('IS_Flower_C',H('6f6bff'),H('d9f2ff'),5)
# ---------- pedra ----------
def rock(name,r,seed,sub=2,moss=True):
    k=K(name,ao=.55);b=bmesh.new();bmesh.ops.create_icosphere(b,subdivisions=sub,radius=1);S=Vector((seed*3.1,0,0))
    for v in b.verts:
        p=v.co.copy();cell=noise.cell_vector(p*1.4+S);d=1+(noise.noise(p*1.1+S))*.55+(cell.x-.5)*.18;v.co=Vector((p.x*r[0],p.y*r[1],max(-.3,p.z)*r[2]))*d
    nn=[noise.noise(v.co*.4+S) for v in b.verts]
    def c(v,t):
        a=mix(H('6d5a5c'),H('c9a98a'),t*.9+.1);a=mul(a,1+noise.noise(v*.5+S)*.25);return mix(a,H('86c23e'),(t-.72)*5+noise.noise(v*.7)) if moss else a
    k.bm(b,c);k.done(28)
rock('IS_Rock_A',(2.2,1.9,1.9),1);rock('IS_Rock_B',(3.6,2.8,2.6),2);rock('IS_Rock_C',(1.2,1.1,.9),3,1)
def stack(name,h,r,seed):
    k=K(name,ground=False,ao=.5);S=Vector((seed*7,0,0));n=14;prof=[(1.25,-4),(1.1,0),(.78,h*.18),(.86,h*.42),(.98,h*.62),(1.22,h*.82),(1.12,h*.94)];vs=[];fs=[]
    for a,z in prof:
        for j in range(n):q=2*math.pi*j/n;d=1+noise.noise(Vector((math.cos(q)*1.3,math.sin(q)*1.3,z*.12))+S)*.5;vs.append((math.cos(q)*a*r*d,math.sin(q)*a*r*d,z))
    for i in range(len(prof)-1):
        for j in range(n):fs.append((i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j))
    k.add(vs,fs,lambda v,t:mul(mix(H('7d5b50'),H('e0b183'),.5+.5*math.sin(v.z*1.3+noise.noise(v*.2)*2)),.8+.25*t));k.blob((0,0,h*.95),(r*1.28,r*1.28,h*.12),grad(H('3a9a3c'),H('b4e04a')),2,.12,flat=-h*.02);return k
stack('IS_SeaStack_A',16,4.5,1).done(35);stack('IS_SeaStack_B',24,6,2).done(35);stack('IS_SeaStack_C',9,3.6,3).done(35)
# ---------- totens: cara de pedra propria do jogo (sobrancelha em V, bochecha redonda, dentao separado) ----------
def face(k,w,h,d,M=None,mood=0,base=STONE,paint=None,eye=LAVAH,emit=1,body=True):
    st=stone(base,mul(base,.52),seed=w);F=-d/2;acc=paint or TEAL
    if body:
        k.rbox((0,0,h*.5),(w,d,h),st,w*.13,taper=.86,rough=w*.02,M=M);k.rbox((0,0,h*1.0),(w*.98,d*1.06,h*.13),st,w*.05,rough=w*.015,M=M)
    for s in(-1,1):
        tilt=[-.3,-.16,.2][mood]*s
        k.rbox((s*w*.235,F*.98,h*.755),(w*.44,d*.28,h*.115),st,w*.045,(0,tilt,0),rough=w*.01,M=M)          # sobrancelha
        k.blob((s*w*.225,F*.86,h*.615),(w*.145,d*.1,h*.085),INK,2,0,M=M)                                       # orbita
        k.blob((s*w*.225,F*.98-w*.02,h*.605),(w*.075,d*.055,h*.05),eye,1,0,M=M,emit=emit)                      # olho
        k.blob((s*w*.35,F*.93,h*.43),(w*.13,d*.12,h*.08),grad(mul(acc,.75),acc),2,.02,M=M)                     # bochecha pintada
        k.rbox((s*w*.55,0,h*.55),(w*.13,d*.5,h*.28),st,w*.05,(0,-s*.12,0),M=M)                                 # orelha
        k.lathe([(w*.0,0),(w*.055,0),(w*.055,w*.04),(0,w*.04)],YEL,8,M=(M or Matrix())@Matrix.Translation((s*w*.56,-d*.27,h*.42))@Matrix.Rotation(math.pi/2,4,'X'))
    k.rbox((0,F*1.06,h*.54),(w*.2,d*.36,h*.24),st,w*.06,taper=.6,rough=w*.008,M=M);k.rbox((0,F*1.1,h*.445),(w*.3,d*.34,h*.075),st,w*.035,M=M)
    if mood!=2:
        k.rbox((0,F*.95,h*.25),(w*.68,d*.16,h*.2),INK,w*.06,M=M);k.rbox((0,F*1.0,h*.13),(w*.78,d*.26,h*.08),st,w*.035,M=M)
        for x in([-.24,-.08,.1,.25] if mood==0 else[-.22,.0,.22]):k.rbox((x*w,F*1.04,h*(.305 if mood else .21)),(w*.115,d*.1,h*.09),grad(H('d9c79a'),WHITE),w*.02,M=M)
for i,(nm,w,h,m,p,b_) in enumerate([('IS_Totem_A',7,10,0,REDC,STONE),('IS_Totem_B',6.4,8.4,1,TEAL,H('b39a86')),('IS_Totem_C',5.4,12,0,YEL,H('9a94a2'))]):
    k=K(nm,ao=.7);face(k,w,h,w*.86,mood=m,base=b_,paint=p)
    for j in range(7):q=j*.9+i;k.blob((math.cos(q)*w*.34,math.sin(q)*w*.3,h*1.06),(w*.2,w*.18,w*.07),grad(LEAFD,MOSS),1,.15)
    for j in range(5):k.leaf([(-w*.4+j*w*.2,-w*.47,h*1.06),(-w*.4+j*w*.2,-w*.53,h*(.99-.05*(j%2))),(-w*.4+j*w*.2,-w*.5,h*(.9-.06*(j%3)))],[.25,.3,.05],grad(LEAF,MOSS),.2,side=(1,0,0),sway=.2)
    k.done(35)
k=K('IS_TotemPole',ao=.65);k.seg=1;z=0
for i,(w,h,m,c,p) in enumerate([(3,3,0,WOOD,REDC),(2.7,2.7,1,H('d08a44'),TEAL),(2.4,2.6,0,H('a85f34'),YEL)]):
    face(k,w,h,w*.86,Matrix.Translation((0,0,z)),m,c,p,WHITE,0);z+=h*1.03
for s in(-1,1):k.leaf([(s*.9,0,z*.8),(s*2.6,0,z*.93),(s*4.0,0,z*.86)],[.5,.75,.2],lambda v,t:REDC if int(abs(v.x)*1.4)%2 else YEL,.15,side=(0,0,1))
for i in range(5):q=-1.1+i*.55;k.leaf([(math.sin(q)*.4,0,z),(math.sin(q)*1.5,.1,z+math.cos(q)*1.7),(math.sin(q)*2.2,.2,z+math.cos(q)*2.6)],[.15,.34,.05],[REDC,YEL,TEAL,YEL,REDC][i],.15,side=(math.cos(q),0,-math.sin(q)))
k.done(35)
# ---------- boca do vulcao (portal do atalho): vao 21 x 12 ----------
k=K('IS_VolcanoMouth',ao=.75);rk=stone(H('8c6a62'),H('43333f'),seed=4)
def ringpts(rx,rz,z0,n=15):return [(math.cos(math.pi*i/(n-1))*rx,z0+math.sin(math.pi*i/(n-1))*rz) for i in range(n)]
A=ringpts(11.2,11.4,1.2);
for i in range(14):      # labio em aduelas grossas
    x0,z0=A[i];x1,z1=A[i+1];cx,cz=(x0+x1)/2,(z0+z1)/2;an=math.atan2(z1-z0,x1-x0);ln=math.hypot(x1-x0,z1-z0);nx,nz=-math.sin(an),math.cos(an)
    if nx*cx+nz*(cz-1)<0:nx,nz=-nx,-nz
    k.rbox((cx+nx*1.7,-.6,cz+nz*1.7),(ln*1.12,5.4,3.6),rk,.7,(0,-an,0),rough=.25)
for s in(-1,1):
    k.rbox((s*13.2,-.4,1.2),(4.4,6,5.5),rk,.8,rough=.25)
    k.rbox((s*17.5,1.5,9),(9,7,22),rk,1.8,(0,s*.12,0),.7,rough=.5)
    k.rbox((s*6.8,-2.2,22.4),(11.5,5.6,3.4),rk,1.1,(0,-s*.34,0),rough=.25)
    k.blob((s*6.4,-2.7,18.9),(3.9,1.6,2.6),INK,2,0);k.blob((s*6.2,-3.6,18.6),(2.7,1.0,1.9),LAVA,2,0,emit=1);k.blob((s*5.9,-4.2,18.4),(1.5,.8,1.2),LAVAH,2,0,emit=1)
    k.blob((s*13.2,-2.4,13.6),(2.6,1.8,2.2),grad(mul(REDC,.7),REDC),2,.03)
    k.tube([(s*11,0,24),(s*15,-1,29),(s*15.5,-3,34)],[2.4,1.6,.25],grad(H('6b5560'),H('f1dfb8')),9)          # chifre
k.rbox((0,0,20),(25,7,16),rk,2.2,taper=.8,rough=.5);k.rbox((0,-3.4,17.2),(4.6,4.2,5.4),rk,1.2,taper=.55,rough=.2)
for x in(-7.6,-4.4,4.4,7.6):k.tube([(x,-2,14.2-abs(x)*.28),(x,-2.3,11.0-abs(x)*.42+(1.1 if abs(x)<5 else .6))],[.95,.12],grad(WHITE,H('e2cf9a')),7)   # presas do teto, fora da linha central
k.done(32)
k=K('IS_MouthGate',ao=.6)          # lingua de pedra que tampa a boca ate a volta 2
for i in range(7):x=-9.3+i*3.1;h=[7.5,9.6,10.8,11.2,10.8,9.6,7.5][i];k.rbox((x,0,h/2),(3.0,2.2,h),stone(H('b98a6a'),H('5c4046'),seed=i),.4,rough=.12)
for i in(1,3,5):k.rbox((-9.3+i*3.1,-1.15,5.2),(1.5,.3,1.5),LAVA,.2,(0,.785,0),emit=1)
k.done(32)
# arco natural (vao 30 x 13), tronco oco (vao 28), porticos
k=K('IS_RockArch',ao=.7);pts=[(-18.5,0,-4),(-18,0,4),(-15.5,0,11),(-9,0,16),(0,0,17.6),(9.5,0,16),(16,0,10.5),(18,0,3),(18.5,0,-4)]
k.tube(pts,[5,4.2,3.6,3.1,2.8,3.2,3.7,4.3,5],lambda v,t:mul(mix(H('7a5648'),H('e6b27e'),.5+.5*math.sin(v.z*1.1+noise.noise(v*.25)*2)),.85+.2*t),10)
o=len(k.v);
for i in range(o):k.v[i]+=noise.noise_vector(k.v[i]*.28)*1.3
for x in(-13,-6,0,6,12):k.blob((x,0,18.9-(x/8.5)**2*1.5),(4,3.2,1.2),grad(H('3a9a3c'),H('b4e04a')),1,.15)
for x in(-9,-3,4,10):
    z=14.0-abs(x)*.12;k.leaf([(x,-2.6,z+2),(x+.2,-2.9,z-.4),(x,-2.8,z-2.4)],[.4,.5,.06],grad(LEAF,MOSS),.2,side=(1,0,0),sway=.3)
k.done(38)
k=K('IS_LogTunnel',ao=.75);n=22;L=24
def ring(r,y,w=.0):return [Vector((math.cos(-.32+(math.pi+.64)*i/n)*r*(1+.05*math.sin(i*2.3+y)),y+w*math.sin(i*1.9),math.sin(-.32+(math.pi+.64)*i/n)*r*.86*(1+.05*math.sin(i*2.3+y))+.4)) for i in range(n+1)]
def sheet(rs,col,**q):
    m=n+1;k.add([v for r in rs for v in r],[(i*m+j,i*m+j+1,(i+1)*m+j+1,(i+1)*m+j) for i in range(len(rs)-1) for j in range(n)],col,**q)
ys=[-L/2+L*i/6 for i in range(7)]
bk=lambda v,t:mul(mix(BARKD,H('c98d55'),.45+.4*math.sin(math.atan2(v.z,v.x)*26)+.1*t),1);sheet([ring(18.2+.5*math.sin(y),y,.0 if 0<i<6 else .9) for i,y in enumerate(ys)],bk)
sheet([ring(15.9,y,.0 if 0<i<6 else .9) for i,y in enumerate(ys)],lambda v,t:mul(mix(H('8a5a34'),H('d89c5c'),.5+.5*math.sin(v.y*.9)),1))
for y in(-L/2,L/2):sheet([ring(15.9,y,.9),ring(17,y*1.02,.9),ring(18.2+.5*math.sin(y),y,.9)],lambda v,t:mix(H('e9bd7a'),H('b97b43'),.5+.5*math.sin(v.length*4)))
for i in range(9):y=-10+i*2.6;q=1.0+.5*math.sin(i*2.1)+.3;k.blob((math.cos(q+.3)*17.4,y,math.sin(q+.3)*15.6),(3,2.4,1.5),grad(LEAFD,MOSS),1,.2)
k.tube([(13,-4,11),(19,-5,16),(21,-5,21)],[1.8,1.2,.7],grad(BARKD,BARK),8);k.blob((21,-5,22.5),(4,3.6,2.8),grad(LEAFD,LEAFL),2,.15,sway=.3)
for i in range(4):q=.5+i*.7;k.lathe([(0,.9),(1.1,.7),(1.7,.1),(1.5,-.15),(.35,-.1),(.3,-1.2)],[H('ffd98a'),H('ff9a5a')][i%2],10,M=Matrix.Translation((math.cos(q)*16.8,-L/2+.2,math.sin(q)*14.6))@Matrix.Rotation(-.5,4,'X'))
k.done(40)
k=K('IS_StartArch',ao=.65);k.seg=1
for s in(-1,1):
    zz=0
    for w,h,m,c,p in[(4.4,5,0,WOOD,REDC),(3.9,4.6,1,H('d08a44'),TEAL)]:face(k,w,h,w*.86,Matrix.Translation((s*17,0,zz)),m,c,p,WHITE,0);zz+=h*1.03
    k.lathe([(.3,0),(1.3,.5),(1.5,1.3),(1.1,1.4)],WOODD,10,(s*17,0,zz+.2));k.blob((s*17,0,zz+2.3),(1.0,1.0,1.5),LAVA,2,.15,emit=1);k.blob((s*17,-.5,zz+2.1),(.6,.6,1.0),LAVAH,1,.1,emit=1)
    for i in range(3):q=math.pi*(.0 if s>0 else 1)+(i-1)*.7;k.leaf([(s*17,0,.2),(s*17+math.cos(q)*2.2,math.sin(q)*2.2,2.4),(s*17+math.cos(q)*3.8,math.sin(q)*3.8,1.4)],[.1,.8,.1],grad(LEAFD,LEAFL),.3)
k.tube([(-16,0,10.2),(-8,0,11.2),(0,0,11.5),(8,0,11.2),(16,0,10.2)],.55,grad(WOODD,WOODL),8);k.tube([(-16,0,14.6),(-8,0,15.4),(0,0,15.7),(8,0,15.4),(16,0,14.6)],.5,grad(WOODD,WOODL),8)
for i in range(14):
    for j in range(2):
        x=-13+i*2;z=lambda q,b=11.6:b-(q/16)**2*1.25;a=[(x-1,-.35+0,z(x-1)+j*1.75),(x+1,-.35,z(x+1)+j*1.75),(x+1,-.35,z(x+1)+j*1.75+1.75),(x-1,-.35,z(x-1)+j*1.75+1.75)]
        for off in(0,.7):k.add([(p[0],p[1]+off,p[2]) for p in a],[(0,1,2,3)],INK if(i+j)%2 else WHITE)
k.done(35)
# ---------- pier: um modulo de 6 m, vao 27 ----------
k=K('IS_PierSide',ground=False,ao=.5)     # um lado (x=0 na borda interna); o outro e espelhado
for y in(-3,0):
    k.tube([(.55,y,-9),(.55+.12*(y==0),y,2.0 if y else 2.3)],[.46,.36],grad(H('3f5a4a'),WOODL,.6),8);k.lathe([(.42,0),(.46,.12),(.46,.34),(.42,.46)],WHITE,8,(.55,y,1.0))
k.rbox((.5,0,-.25),(.9,6.1,.5),WOOD,.1);k.tube([(.5,-3,1.5),(.5,-1.5,1.15),(.62,0,1.6)],.13,H('f0dcae'),5);k.tube([(.62,0,1.6),(.5,1.5,1.15),(.5,3,1.5)],.13,H('f0dcae'),5)
k.done(40)
k=K('IS_PierCross',ground=False,ao=.4)
for s in(-1,1):k.tube([(s*8,0,-9),(s*7.6,0,-.6)],[.6,.5],grad(H('3f5a4a'),WOOD),8)
k.rbox((0,0,-.75),(28,.8,.7),WOODD,.12);k.done(40)
# ---------- placas, tochas, bandeirinhas ----------
k=K('IS_Arrow',ao=.45)          # seta para +X (direita de quem olha a frente)
for s in(-1,1):k.tube([(s*1.25,.15,-.6),(s*1.2,.1,3.3)],[.17,.13],grad(WOODD,WOOD),6)
k.rbox((0,0,2.1),(3.9,.3,2.5),YEL,.18,rough=.05)
k.rbox((0,-.02,2.1),(4.2,.2,2.8),WOODD,.2,rough=.05)
for z,s in((2.62,1),(1.58,-1)):
    for x in(-.95,.35):k.rbox((x,-.24,z),(1.55,.16,.52),REDC,.08,(0,s*.72,0))
k.done(40)
k=K('IS_Torch',ao=.4);k.tube([(0,0,-.5),(.1,0,1.8),(0,0,3.6)],[.17,.13,.17],grad(WOODD,WOODL),6);k.lathe([(.12,0),(.5,.55),(.52,.8),(.3,.75)],grad(WOODD,WOOD),8,(0,0,3.4));k.blob((0,0,4.65),(.42,.42,.8),LAVA,1,.12,emit=1);k.blob((0,-.18,4.5),(.26,.26,.5),LAVAH,1,.1,emit=1);k.done(45)
k=K('IS_Bunting',ground=False,ao=.2)
for s in(-1,1):k.tube([(s*15,0,-1),(s*15.2,0,10)],[.32,.2],lambda v,t:REDC if int((v.z+2)*.7)%2 else WHITE,8);k.blob((s*15.2,0,10.3),.5,YEL,1,0)
zc=lambda x:9.6-2.0*(1-(x/15.2)**2);P_=[(x,0,zc(x)) for x in[-15.2+30.4*i/12 for i in range(13)]];k.tube(P_,.06,WHITE,4)
for i in range(18):x=-13.6+i*1.6;z=zc(x);k.add([(x-.62,0,z-.02),(x+.62,0,z-.02),(x,-.1,z-1.35)],[(0,1,2)],[REDC,YEL,TEAL,PINK,WHITE,PURP][i%6],sway=lambda v,t:.6*(1-t))
k.done(40)
# ---------- praia ----------
def umbrella(name,a,b):
    k=K(name,ao=.45);T=Matrix.Rotation(.16,4,'Y');k.tube([(0,0,-.5),(0,0,3.6)],.09,WHITE,6,M=T);n=16
    for i in range(8):
        c=a if i%2 else b;q0=i*math.pi/4;k.lathe([(2.5,2.75),(2.0,3.25),(1.1,3.65),(.05,3.85)],c,2,M=T,a0=q0,a1=q0+math.pi/4)
    k.blob((0,0,3.9),.16,YEL,1,0,M=T);k.rbox((1.6,-1.6,.32),(1.1,2.5,.16),a,.06,(-.0,0,.3));k.rbox((1.28,-.62,.75),(1.1,.16,1.0),a,.06,(-.6,0,.3));k.done(50)
umbrella('IS_Umbrella_A',REDC,WHITE);umbrella('IS_Umbrella_B',TEAL,H('ffe27a'));umbrella('IS_Umbrella_C',PINK,WHITE)
k=K('IS_Surfboards',ao=.45)
for i,(c,d) in enumerate([(TEAL,YEL),(PINK,WHITE),(ORANGE,INK)]):
    T=Matrix.Translation((i*1.35-1.35,0,-.3))@Matrix.Rotation((i-1)*.13,4,'Y')@Matrix.Rotation(-.12,4,'X');b=bmesh.new();bmesh.ops.create_icosphere(b,subdivisions=2,radius=1)
    for v in b.verts:v.co=Vector((v.co.x*.52,v.co.y*.1,v.co.z*2.1+2.0))
    k.bm(b,(lambda v,t,c=c,d=d,i=i:d if abs(t-.5)<.09 or abs(t-.72)<.05 else c),T)
k.done(50)
def barrel(k,c,col=WOOD,M=None,h=1.5):
    k.lathe([(0,0),(.5,0),(.62,h*.28),(.66,h*.5),(.62,h*.72),(.5,h),(.44,h),(.42,h*.93),(0,h*.93)],lambda v,t:mul(col,.8+.3*t),12,c,M)
    for z in(.2,.74):k.lathe([(.6,h*z),(.68,h*z+.02),(.69,h*z+.13),(.61,h*z+.15)],H('5a5560'),12,c,M)
k=K('IS_Barrels',ao=.6);barrel(k,(-.72,0,0));barrel(k,(.72,.05,0),REDC);barrel(k,(0,1.2,0),TEAL);barrel(k,(0,.4,1.5),YEL);k.done(40)
k=K('IS_Shell',ao=.6)
for i in range(11):q=math.pi*(i/10);p0=Vector((0,0,.1));d=Vector((math.cos(q),0,math.sin(q)*.95));k.tube([p0+d*.3,p0+d*1.6+Vector((0,-.55,0)),p0+d*2.7+Vector((0,-.25,0))],[.12,.36,.44],(lambda v,t:mix(H('ff7f9f'),H('ffe6d6'),v.length/2.8)),6)
k.rbox((0,.1,.25),(1.5,.7,.55),H('ff9fb0'),.2);k.done(50)
k=K('IS_Starfish',ao=.3)
for i in range(5):q=i*1.2566;k.tube([(0,0,.12),(math.cos(q)*.6,math.sin(q)*.6,.14),(math.cos(q)*1.15,math.sin(q)*1.15,.05)],[.34,.24,.06],ORANGE,6)
k.done(50)
k=K('IS_Hut',ao=.7);k.seg=1
for x in(-3,3):
    for y in(-2.4,2.4):k.tube([(x*1.08,y*1.08,-3),(x,y,5)],[.3,.22],grad(WOODD,WOOD),7)
k.rbox((0,0,1.5),(7.4,6.2,.35),WOODL,.1)
for i in range(8):x=-2.98+i*.85;k.rbox((x,2.2,3.1),(.8,.18,3.0),mul([WOOD,WOODL][i%2],1),.05)
for s in(-1,1):
    for i in range(6):k.rbox((s*2.95,-2.0+i*.8,2.6 if i<4 else 3.1),(.18,.76,2.0 if i<4 else 3),mul([WOODL,WOOD][i%2],1),.05)
k.rbox((0,-2.6,2.75),(6.2,.7,.25),WOODD,.08)
for i in range(5):k.lathe([(.0,0),(.26,.02),(.34,.3),(.3,.5)],[YEL,PINK,TEAL,ORANGE,REDC][i],8,(-2.2+i*1.1,-2.6,2.88))
def roof(z,r,h,n=14):
    vs=[];fs=[]
    for a,b_ in((1,0),(.62,.36),(.3,.74),(.02,1)):
        for j in range(n*2):q=math.pi*j/n;rr=r*a*(1+.07*(j%2)*(a>.5));vs.append((math.cos(q)*rr*1.12,math.sin(q)*rr,z+h*b_-(.35*(j%2) if a==1 else 0)))
    m=n*2;k.add(vs,[(i*m+j,i*m+(j+1)%m,(i+1)*m+(j+1)%m,(i+1)*m+j) for i in range(3) for j in range(m)],lambda v,t:mix(STRAWD,STRAW,t*.8+.2))
roof(4.3,5.2,2.6);roof(5.6,3.7,2.6);k.blob((0,0,8.3),.35,REDC,1,0);k.done(30)
# ---------- tucano torcedor ----------
def bird(name,body,bk):
    k=K(name,ao=.5);k.blob((0,0,.85),(.62,.6,.8),body,2,.02);k.blob((0,-.25,.7),(.46,.42,.55),WHITE,2,0);k.blob((0,-.05,1.65),(.5,.48,.46),body,2,0)
    k.tube([(0,-.35,1.62),(0,-.95,1.72),(0,-1.35,1.45)],[.24,.22,.05],lambda v,t:mix(bk,YEL,-v.y-.4),8)
    for s in(-1,1):k.blob((s*.27,-.38,1.82),.15,WHITE,1,0);k.blob((s*.3,-.5,1.83),.075,INK,1,0);k.leaf([(s*.5,.05,1.15),(s*1.0,.1,1.35),(s*1.35,.15,1.85)],[.2,.32,.06],grad(body,mix(body,WHITE,.3)),.1,side=(0,.3,1));k.rbox((s*.2,-.2,.06),(.2,.42,.12),ORANGE,.05)
    k.leaf([(0,.5,.5),(0,1.0,.35),(0,1.35,.5)],[.2,.3,.25],bk,.1);k.done(50)
bird('IS_Bird_A',H('2b3a8c'),ORANGE);bird('IS_Bird_B',H('e0433a'),TEAL);bird('IS_Bird_C',H('1f9f6a'),PINK)
# ---------- caranguejo gigante: corpo e garra separados (as garras abrem por cima da pista) ----------
SH,SHD,BEL=H('ff5b35'),H('b3243a'),H('ffd9a0')
k=K('IS_CrabBody',ground=False,ao=.6);k.blob((0,0,6),(9.5,7,4.6),lambda v,t:mix(SHD,SH,t*1.15),3,.05);k.blob((0,-2.1,4.4),(7.8,5.5,3.3),BEL,2,.02)
for i in range(9):q=i*.7+.2;k.blob((math.cos(q)*5.4,math.sin(q)*3.4+.6,10.0-(i%2)*.4-.12*(i%3)),(.9,.9,.55),H('ffb03a'),1,.05)
for s in(-1,1):
    k.tube([(s*2.6,-4.6,9),(s*3.0,-5.6,12),(s*3.1,-5.9,13)],[.65,.55,.7],SH,8);k.blob((s*3.1,-6.0,14.4),(1.9,1.8,2.0),WHITE,2,0);k.blob((s*2.8,-7.45,14.4),(.95,.55,1.1),INK,2,0);k.blob((s*3.05,-7.95,14.9),(.32,.2,.36),WHITE,1,0)
    k.rbox((s*3.1,-6.1,16.4),(3.6,3.2,.8),SHD,.25,(0,-s*.32,0))
    for i in range(3):
        y=-1.5+i*3;k.tube([(s*7.5,y,5.5),(s*12.5,y*1.3,8.4-i*.6),(s*15.8,y*1.6,1.5),(s*17,y*1.7,-5)],[1.3,1.15,.8,.2],lambda v,t:mix(SHD,SH,t*1.1),8)
k.tube([(-3.4,-6.35,6.2),(-1.7,-7.15,5.2),(0,-7.4,4.9),(1.7,-7.15,5.2),(3.4,-6.35,6.2)],[.12,.4,.45,.4,.12],INK,7)
for x in(-1.2,1.2):k.rbox((x,-7.55,5.05),(.85,.4,.8),WHITE,.12)
k.done(50)
k=K('IS_CrabArm',ground=False,ao=.5)   # pivo no ombro, estende para -Y e sobe
k.tube([(0,0,0),(2,-4,4.5),(1.5,-9,8.5)],[1.6,1.5,1.3],grad(SHD,SH),9);k.blob((1.2,-12.2,10.4),(3.9,3.8,2.9),grad(SHD,SH),2,.03)
CL=lambda v,t:mix(H('ffd9a0'),SH,min(1,max(0,(v.y+24.5)/6)))
k.tube([(-1.2,-13.5,10.4),(-5.4,-16.5,10.6),(-6.0,-20.5,10.4),(-1.6,-24.2,10)],[2.3,2.3,1.7,.2],CL,9)
k.tube([(3.4,-13.5,10.4),(6.6,-16.6,10.6),(6.6,-20.2,10.4),(2.6,-23.6,10)],[1.9,1.7,1.2,.2],CL,9)
for x,y in((-3.6,-18.2),(-3.4,-20.4)):k.blob((x,y,10.4),(.8,.8,.8),WHITE,1,0)
k.done(50)
k=K('IS_CrabPincer',ground=False,ao=.4);k.tube([(0,0,0),(-1.8,-4,.4),(-.3,-7.6,.6)],[1.5,1.3,.2],grad(SHD,H('ff7a45')),9);k.done(50)
# ---------- naufragio ----------
k=K('IS_Wreck',ground=False,ao=.7);n=9
def hull(r,y,z0,h):return [Vector((math.cos(math.pi+math.pi*i/n)*r*(1+.12*abs(math.cos(math.pi*i/n))),y,z0+h+math.sin(math.pi+math.pi*i/n)*h)) for i in range(n+1)]
st=[(-15,.8,3.4,5.6),(-12,3.0,1.6,6.2),(-7,4.9,.3,6.2),(0,5.6,0,5.8),(7,5.2,.2,6.0),(12,4.2,1.0,7.2)]
rs=[hull(r,y,z,h) for y,r,z,h in st];m=n+1
k.add([v for r in rs for v in r],[(i*m+j,i*m+j+1,(i+1)*m+j+1,(i+1)*m+j) for i in range(5) for j in range(n) if not(i==2 and j in(1,2))],lambda v,t:YEL if .83<t<.93 else mix(WOODD,H('c07b45'),.5+.5*math.sin(v.z*4.2)))
k.add([v*.97+Vector((0,0,.25)) for r in rs for v in r],[(i*m+j,(i+1)*m+j,(i+1)*m+j+1,i*m+j+1) for i in range(5) for j in range(n) if not(i==2 and j in(1,2))],WOODD)
k.rbox((0,1,5.0),(9.6,21,.35),WOODL,.1);k.rbox((0,9.6,7.6),(8.6,5,4.6),WOOD,.3,taper=1.12);k.rbox((0,9.6,10.1),(10,6,.5),WOODD,.15)
for s in(-1,0,1):k.rbox((s*2.5,12.25,8),(1.5,.3,1.7),LAVAH,.1,emit=1)
k.tube([(0,-1,3),(.3,-1.4,14),(.9,-2,22)],[.6,.5,.32],grad(WOODD,WOODL),8);k.tube([(-7,-1.6,17.5),(8,-1.6,18.6)],.28,WOODD,6);k.tube([(0,-13,7),(0,-20,11)],[.45,.2],WOODD,6)
sv=[];g=7
for i in range(g+1):
    for j in range(g+1):
        x=-6.6+13.4*i/g;t=j/g;z=17.6+x*.07-t*10.5+(1.4*math.sin(i*2.1) if j==g else 0);sv.append((x*(1-.1*t),-1.8-2.6*math.sin(math.pi*t*.8)*(1-(x/9)**2),z))
k.add(sv,[(i*(g+1)+j,i*(g+1)+j+1,(i+1)*(g+1)+j+1,(i+1)*(g+1)+j) for i in range(g) for j in range(g) if(i,j) not in((2,5),(5,3),(1,6))],lambda v,t:REDC if int((v.x+20)/1.92)%2 else WHITE,sway=.25)
k.add([(.9,-2,22),(.9,1.5,21.3),(.9,-2,19.8)],[(0,1,2)],PURP,sway=.6);k.done(40)
# ---------- ceu ----------
def balloon(name,a,b):
    k=K(name,ground=False,ao=.3);pr=[(.6,0),(2.2,2),(4.2,5),(4.8,8),(4.1,11),(2.2,13),(.05,13.7)]
    for i in range(12):q=i*math.pi/6;k.lathe(pr,a if i%2 else b,1,a0=q,a1=q+math.pi/6)
    k.rbox((0,0,-3),(1.7,1.7,1.3),WOOD,.2)
    for x in(-.7,.7):
        for y in(-.7,.7):k.tube([(x,y,-2.5),(x*.8,y*.8,.2)],.05,INK,3)
    k.done(70)
balloon('IS_Balloon_A',REDC,YEL);balloon('IS_Balloon_B',TEAL,WHITE);balloon('IS_Balloon_C',PURP,PINK)
for j in range(3):
    k=K('IS_Cloud_%s'%'ABC'[j],ground=False,ao=.35);rr=random.Random(40+j)
    for i in range(7):x=(i-3)*7;s_=rr.uniform(6,10)*(1.25-abs(i-3)*.22);k.blob((x,rr.uniform(-3,3),s_*.35),(s_,s_*.8,s_*.72),grad(H('c9d9ff'),H('ffffff'),.7),2,.06,flat=-s_*.28,emit=.45)
    k.done(70)
# ---------- cristais, bloco de lava ----------
def crystal(name,a,b):
    k=K(name,ao=.3)
    for i in range(6):q=i*1.05;l=[4.2,2.6,3.2,2.0,2.9,1.7][i];d=Vector((math.cos(q)*.45*(i>0),math.sin(q)*.45*(i>0),1)).normalized();k.tube([d*-.3,d*l*.72,d*l],[.5-.04*i,.62-.05*i,.02],grad(a,b),6,emit=.6)
    k.done(20)
crystal('IS_Crystal_A',H('0f7fd8'),H('8ff6ff'));crystal('IS_Crystal_B',H('b0289a'),H('ffb8f0'))
k=K('IS_LavaBoulder',ground=False,ao=.4);b=bmesh.new();bmesh.ops.create_icosphere(b,subdivisions=3,radius=1)
hot=[]
for v in b.verts:
    c=noise.voronoi(v.co*1.7)[0];e=c[1]-c[0];hot.append(e);v.co*=4.6*(1+min(.16,e*.5)+noise.noise(v.co*1.5)*.15)
vs=[v.co.copy() for v in b.verts];b.verts.index_update();fs=[[v.index for v in f.verts] for f in b.faces];b.free()
k.add(vs,fs,H('5a3b3c'));
for i,e in enumerate(hot):
    if e<.13:k.c[i]=mix(LAVAH,LAVA,e/.13);k.u[i]=(0,1)
    else:k.c[i]=mix(H('3a2530'),H('8a5a4c'),e)
k.done(30)
bpy.context.scene['nota']='Kit da Ilha do Vulcao (Gasoline), gerado por ArtSource/Island/kit.py'
bpy.ops.wm.save_as_mainfile(filepath=BL)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=OUT,use_selection=True,axis_forward='-Z',axis_up='Y',bake_space_transform=True,apply_scale_options='FBX_SCALE_ALL',colors_type='LINEAR',mesh_smooth_type='OFF',add_leaf_bones=False,bake_anim=False)
tot=0
for o in bpy.data.objects:
    t=sum(len(p.vertices)-2 for p in o.data.polygons);print('KIT',o.name,t,len(o.data.vertices),[round(d,1) for d in o.dimensions])
# ---------- previas (opcionais: ISLAND_PREVIEW=1) ----------
if not os.environ.get('ISLAND_PREVIEW'):sys.exit(0)
s=bpy.context.scene;w=bpy.data.worlds.new('w');s.world=w;w.use_nodes=True;bg=w.node_tree.nodes.get('Background') or w.node_tree.nodes.new('ShaderNodeBackground');bg.inputs[0].default_value=(.55,.75,1,1);bg.inputs[1].default_value=.7
sun=bpy.data.objects.new('sun',bpy.data.lights.new('sun','SUN'));sun.data.energy=3.2;sun.rotation_euler=(.75,.2,-.5);s.collection.objects.link(sun)
cam=bpy.data.objects.new('cam',bpy.data.cameras.new('cam'));s.collection.objects.link(cam);s.camera=cam
s.render.engine='CYCLES';s.cycles.samples=6;s.cycles.device='CPU';s.render.resolution_x=1200;s.render.resolution_y=600;s.view_settings.view_transform='Standard'
objs=[o for o in bpy.data.objects if o.name.startswith('IS_')]
groups=[[o for o in objs if any(q in o.name for q in g)] for g in(('Palm','Tree','Bush','Leaf','Grass','Flower'),('Rock_','SeaStack','Totem','Barrels','Umbrella','Surf','Shell','Star','Hut','Bird','Torch','Arrow'),('Mouth','RockArch','LogTunnel','StartArch','Bunting'),('Crab','Wreck','Balloon','Cloud','Pier','Crystal','Lava'))]
for gi,g in enumerate(groups):
    for o in objs:o.hide_render=o not in g
    tot=sum(o.dimensions.x+2 for o in g);rows=2;W=tot/rows;x=0;y=0;hm=max(o.dimensions.z for o in g);
    for o in g:
        if x>W:x=0;y+=1
        bb=[Vector(c) for c in o.bound_box];mx=min(b.x for b in bb);o.location=(x-mx,y*(max(o.dimensions.y for o in g)+hm*.9),0);x+=o.dimensions.x+2
    dy=max(o.location.y for o in g);cx=W*.52;D=W*1.05
    cam.data.lens=32;cam.location=(cx,-D*.95,D*.42+hm*.3);cam.rotation_euler=(Vector((cx,dy*.45,hm*.25))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.clip_end=2000
    s.render.filepath=os.path.join(PREV,'kit_%d.png'%gi);bpy.ops.render.render(write_still=True)
