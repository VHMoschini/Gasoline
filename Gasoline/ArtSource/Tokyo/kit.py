import bpy,math,random,sys,os
from mathutils import Vector
OUT=sys.argv[-2];BL=sys.argv[-1]
bpy.ops.wm.read_factory_settings(use_empty=True)
img=bpy.data.images.load(os.path.join(os.path.dirname(BL),'TokyoAtlas.png'));img.alpha_mode='CHANNEL_PACKED'
mat=bpy.data.materials.new('TokyoKit');mat.use_nodes=True
nt=mat.node_tree;t=nt.nodes.new('ShaderNodeTexImage');t.image=img
b=next((n for n in nt.nodes if n.type=='BSDF_PRINCIPLED'),None)
nt.links.new(t.outputs['Color'],b.inputs['Base Color']);nt.links.new(t.outputs['Color'],b.inputs['Emission Color']);nt.links.new(t.outputs['Alpha'],b.inputs['Emission Strength'])
R=random.Random(5)
def cell(x,y,w,h,i=3):return ((x+i)/2048,1-(y+h-i)/2048,(x+w-i)/2048,1-(y+i)/2048)
FAC=[cell(i%8*256,i//8*256,256,256,1) for i in range(16)]
SHOP=[cell(i*256,512,256,256) for i in range(8)]
VS=[cell(i*128,768,128,512) for i in range(16)]
HS=[cell(i%4*512,1280+i//4*128,512,128) for i in range(8)]
BIG=[cell(0,1536,512,512),cell(512,1536,512,512)]
def sm(i,row):return cell(1024+i*128,1536+row*128,128,128,8)
CONC,DARKC,BLACK,LIGHTC,RED,DRED,GREEN,WOOD=[sm(i,0) for i in range(8)]
NEON=[sm(i,1) for i in range(8)]
CHEV,HAZ,TILE,CHECK,VEND,LANT=[sm(i,2) for i in range(6)];HWY=cell(1792,1792,256,128)
LEAF,STONE,TORII,DWOOD,PINK,GREY,INK,PURP=[sm(i,3) for i in range(8)]
class M:
    def __init__(s,name):s.n=name;s.v=[];s.f=[];s.uv=[];s.c=[]
    def quad(s,p,uv,cols=None):
        # p: bl,br,tr,tl vistos de fora
        i=len(s.v);s.v+=[tuple(q) for q in p];s.f.append((i,i+1,i+2,i+3))
        u0,v0,u1,v1=uv;s.uv+=[(u0,v0),(u1,v0),(u1,v1),(u0,v1)];s.c+=cols or [(1,1,1,1)]*4
    def box(s,c,sz,uv,front=None,shade=1,bottom=False,back=None,side=None):
        x,y,z=c;a,b_,h=sz[0]/2,sz[1]/2,sz[2]/2
        k=lambda q:[(shade*q,)*3+(1,)]*4
        P=lambda i,j,l:(x+i*a,y+j*b_,z+l*h)
        s.quad([P(-1,-1,-1),P(1,-1,-1),P(1,-1,1),P(-1,-1,1)],front or uv,k(1))
        s.quad([P(1,1,-1),P(-1,1,-1),P(-1,1,1),P(1,1,1)],back or uv,k(.8))
        s.quad([P(1,-1,-1),P(1,1,-1),P(1,1,1),P(1,-1,1)],side or uv,k(.85))
        s.quad([P(-1,1,-1),P(-1,-1,-1),P(-1,-1,1),P(-1,1,1)],side or uv,k(.85))
        s.quad([P(-1,-1,1),P(1,-1,1),P(1,1,1),P(-1,1,1)],uv,k(1.15))
        if bottom:s.quad([P(-1,1,-1),P(1,1,-1),P(1,-1,-1),P(-1,-1,-1)],uv,k(.6))
    def cyl(s,c,r,h,uv,n=10,r2=None,shade=1,cap=True):
        r2=r if r2 is None else r2;x,y,z=c
        for i in range(n):
            a=2*math.pi*i/n;d=2*math.pi*(i+1)/n;k=shade*(.8+.25*math.cos((a+d)/2+2))
            p=[(x+r*math.cos(a),y+r*math.sin(a),z),(x+r*math.cos(d),y+r*math.sin(d),z),(x+r2*math.cos(d),y+r2*math.sin(d),z+h),(x+r2*math.cos(a),y+r2*math.sin(a),z+h)]
            s.quad(p,uv,[(k,k,k,1)]*4)
            if cap and i%2==0 and r2>0:
                e=2*math.pi*(i+2)/n;s.quad([(x,y,z+h),p[3],p[2],(x+r2*math.cos(e),y+r2*math.sin(e),z+h)],uv,[(k*1.1,)*3+(1,)]*4)
    def done(s):
        me=bpy.data.meshes.new(s.n);me.from_pydata(s.v,[],s.f)
        u=me.uv_layers.new(name='UVMap');ca=me.color_attributes.new('Col','FLOAT_COLOR','CORNER')
        for i,l in enumerate(me.loops):u.data[i].uv=s.uv[l.vertex_index];ca.data[i].color=s.c[l.vertex_index]
        me.materials.append(mat);me.update();o=bpy.data.objects.new(s.n,me);bpy.context.scene.collection.objects.link(o);return o
def glow(z,tint):
    # luz da rua subindo pela fachada
    k=math.exp(-z/11);return tuple(.62+tint[i]*k*1.15 for i in range(3))+(1,)
def shell(m,w,d,h,kinds,tint,tile=8,base=0):
    H=w/2;D=d/2
    faces=[((-H,-D),(H,-D)),((H,-D),(H,D)),((H,D),(-H,D)),((-H,D),(-H,-D))]
    for fi,(a,b_) in enumerate(faces):
        L=math.dist(a,b_);n=max(1,round(L/tile));nz=max(1,round((h-base)/tile));dz=(h-base)/nz
        for i in range(n):
            for j in range(nz):
                p0=[a[k]+(b_[k]-a[k])*i/n for k in(0,1)];p1=[a[k]+(b_[k]-a[k])*(i+1)/n for k in(0,1)];z0=base+j*dz;z1=z0+dz
                sh=1 if fi==0 else .82;c0=tuple(x*sh for x in glow(z0,tint)[:3])+(1,);c1=tuple(x*sh for x in glow(z1,tint)[:3])+(1,)
                m.quad([(*p0,z0),(*p1,z0),(*p1,z1),(*p0,z1)],FAC[R.choice(kinds)],[c0,c0,c1,c1])
    m.quad([(-H,-D,h),(H,-D,h),(H,D,h),(-H,D,h)],DARKC)
def parapet(m,w,d,h,uv,t=.5,hh=.9):
    m.box((0,-d/2+t/2-.15,h+hh/2-.2),(w+.3,t,hh),uv);m.box((0,d/2-t/2+.15,h+hh/2-.2),(w+.3,t,hh),uv)
    m.box((-w/2+t/2-.15,0,h+hh/2-.2),(t,d,hh),uv);m.box((w/2-t/2+.15,0,h+hh/2-.2),(t,d,hh),uv)
def vsign(m,x,y,z,hh,k,out=1.9):
    w=hh/4;m.box((x,y-w/2-.25,z+hh/2),(.35,w,hh),INK,side=VS[k],bottom=True);m.box((x,y-.12,z+hh*.8),(.15,.5,.15),DARKC);m.box((x,y-.12,z+hh*.2),(.15,.5,.15),DARKC)
def vflat(m,x,y,z,hh,k):
    m.box((x,y-.2,z+hh/2),(hh/4,.4,hh),INK,front=VS[k],bottom=True)
def hflat(m,x,y,z,ww,k):m.box((x,y-.25,z+ww/8),(ww,.5,ww/4),INK,front=HS[k],bottom=True)
def big(m,x,y,z,ww,k):m.box((x,y-.3,z+ww/2),(ww,.6,ww),INK,front=BIG[k],bottom=True)
def roofstuff(m,w,d,h):
    for i in range(3):m.box((R.uniform(-w*.3,w*.3),R.uniform(-d*.1,d*.35),h+.8),(R.uniform(1.2,2.4),R.uniform(1.2,2),1.6),GREY,shade=.8)
    if R.random()<.5:
        x=w*.25;m.cyl((x,d*.2,h+1.2),1.3,2.2,CONC,8);m.box((x,d*.2,h+.6),(1.8,1.8,1.2),DARKC)
T=[(1,.35,.65),(.3,.75,1),(1,.65,.3),(.75,.4,1)]
#      w  d  h  kinds  tint shops
BL_=[(16,12,20,[0,8,1],0),(16,14,28,[2,10],1),(8,12,16,[3,11],2),(16,12,36,[4,12],3),(24,14,24,[5,13,0],0),(8,10,24,[6,14],1),(16,14,44,[2,4,10],2),(24,14,16,[1,9],3),(16,12,32,[7,15,8],0),(8,12,32,[12,4],1)]
for n,(w,d,h,k,t) in enumerate(BL_):
    m=M('TK_Bld_%02d'%(n+1));tint=T[t]
    shell(m,w,d,h,k,tint,base=4.4)
    ns=w//8
    for i in range(ns):
        x0=-w/2+i*8;m.quad([(x0,-d/2,0),(x0+8,-d/2,0),(x0+8,-d/2,4.4),(x0,-d/2,4.4)],SHOP[(n*3+i*5)%8],[(1.1,1.1,1.1,1)]*4)
    for (a,b_) in [((w/2,-d/2),(w/2,d/2)),((w/2,d/2),(-w/2,d/2)),((-w/2,d/2),(-w/2,-d/2))]:m.quad([(*a,0),(*b_,0),(*b_,4.4),(*a,4.4)],DARKC)
    m.box((0,-d/2-.6,4.5),(w,1.3,.25),INK);m.box((0,-d/2-1.24,4.5),(w,.08,.3),NEON[(n*3)%8])
    parapet(m,w,d,h,CONC);roofstuff(m,w,d,h)
    sh=min(h-7,[10,14,8,16,10,12,18,8,14,16][n])
    vsign(m,w/2-.5,-d/2,6,sh,(n*5+1)%16)
    if w>=16:vsign(m,-w/2+.5,-d/2,7,sh*.7,(n*7+4)%16);hflat(m,0,-d/2,5.3,w*.55,(n*3+1)%8)
    if w>=16 and h>=24:vflat(m,-w*.2,-d/2,10,min(12,h-12),(n*3+2)%16)
    if n in(3,6,8):
        m.box((-w*.3,-d/2+1.5,h+1.5),(.4,.4,3),DARKC);m.box((w*.3,-d/2+1.5,h+1.5),(.4,.4,3),DARKC);big(m,0,-d/2+1.5,h+2,11,n%2)
    if n in(1,4,9):hflat(m,0,-d/2+1,h+1.6,w*.9,(n+2)%8)
    if n in(4,):big(m,5,-d/2,10,11,1)
    # filetes de neon nas quinas
    c=NEON[(n*3+1)%8]
    if n%2==0:
        for sx in(-1,1):m.box((sx*(w/2+.06),-d/2-.06,h/2+2),(.22,.22,h-4),c)
        m.box((0,-d/2-.1,h+.5),(w+.4,.2,.25),c)
    m.done()
for n,(w,d,h,k) in enumerate([(26,26,64,[2,4]),(22,22,88,[4,12]),(32,20,46,[0,5]),(20,28,72,[10,2]),(28,28,104,[12,4,2]),(24,24,38,[7,1,3])]):
    m=M('TK_Far_%02d'%(n+1));shell(m,w,d,h,k,(.12,.1,.2),tile=13);m.box((0,0,h+2.5),(w*.6,d*.6,5),DARKC)
    c=NEON[(n*3+1)%8]
    for s in(-1,1):m.box((0,s*(d/2+.1),h-.8),(w,.2,.7),c);m.box((s*(w/2+.1),0,h-.8),(.2,d,.7),c)
    m.box((w*.2,d*.2,h+9),(.5,.5,9),DARKC);m.box((w*.2,d*.2,h+13.8),(1.2,1.2,1.2),NEON[3])
    if n%2:m.box((0,-d/2-.3,h*.72),(w*.5,.6,w*.5),INK,front=BIG[n//2%2]);m.box((0,d/2+.3,h*.72),(w*.5,.6,w*.5),INK,back=BIG[(n//2+1)%2])
    m.done()
# torre-letreiro do evento (cai no cruzamento): pivo na base
m=M('TK_SignTower');
for sx in(-1,1):
    for sy in(-1,1):m.box((sx*3.6,sy*1.6,14),(.7,.7,28),DARKC)
for i in range(6):m.box((0,0,2.5+i*4.6),(7.6,3.6,.45),CONC,bottom=True)
for s in(-1,1):
    pass
m.box((0,0,18.5),(13,3.9,13),INK,front=BIG[0],back=BIG[0],bottom=True)
m.box((0,0,9.6),(13,3.7,3.25),INK,front=HS[2],back=HS[2],bottom=True)
m.box((0,0,27.6),(15,3.7,3.75),INK,front=HS[0],back=HS[0],bottom=True)
for sx in(-1,1):m.box((sx*6.7,0,18.5),(.3,4.2,13.6),NEON[1]);m.box((sx*7.7,0,27.6),(.3,4,4.1),NEON[0])
m.done()
# torii atravessando a pista (vao livre 29 m)
m=M('TK_Torii')
for s in(-1,1):m.cyl((s*15.6,0,0),1.15,13.2,TORII,10,1.0,1.5);m.cyl((s*15.6,0,0),1.5,1.4,INK,10)
m.box((0,0,10.2),(34.5,1.2,1.5),TORII,shade=1.4,bottom=True);m.box((0,0,13.6),(38,1.7,1.3),TORII,shade=1.5,bottom=True);m.box((0,0,14.6),(40,2.3,.8),INK,bottom=True)
for s in(-1,1):m.box((s*19.6,0,14.9),(2.6,2.3,.9),INK,bottom=True)
m.box((0,-.1,11.9),(2.6,1.5,2.2),INK,front=LANT,back=LANT);m.box((0,-.95,13.0),(37,.12,.18),NEON[2]);m.box((0,.95,13.0),(37,.12,.18),NEON[2])
m.done()
# portico rodoviario
m=M('TK_Gantry')
for s in(-1,1):m.box((s*15,0,4.6),(.7,.7,9.2),GREY)
m.box((0,0,9),(30.6,.6,.7),GREY,bottom=True);m.box((-6,-.5,9.2),(10,.3,5),INK,front=HWY,back=INK,bottom=True);m.box((6,-.5,8.6),(9,.3,2.25),INK,front=HS[5],bottom=True)
m.done()
# varal de lanternas
m=M('TK_Lanterns')
for s in(-1,1):m.box((s*14.8,0,4.2),(.35,.35,8.4),DWOOD)
for i in range(11):
    x=-14+i*2.8;z=8.1-1.5*(1-((x)/14.0)**2);m.cyl((x,0,z-1.35),.34,.3,LANT,8,.58,1.2,False);m.cyl((x,0,z-1.05),.58,.5,LANT,8,.58,1.25,False);m.cyl((x,0,z-.55),.58,.3,LANT,8,.34,1.2)
    if i<10:
        x2=x+2.8;z2=8.1-1.5*(1-(x2/14.0)**2);m.quad([(x,0,z-.06),(x2,0,z2-.06),(x2,0,z2+.03),(x,0,z+.03)],INK);m.quad([(x2,0,z2-.06),(x,0,z-.06),(x,0,z+.03),(x2,0,z2+.03)],INK)
m.done()
# poste, chevron, maquinas, lanterna de pedra, nucleo da garagem
m=M('TK_Lamp');m.box((0,0,4.2),(.28,.28,8.4),DARKC);m.box((0,-1.4,8.3),(.22,3,.22),DARKC);m.box((0,-2.1,8.12),(.5,1.7,.14),NEON[6],bottom=True);m.box((0,-.16,5),(.8,.12,1.8),INK,front=VS[14],back=VS[14]);m.done()
m=M('TK_Chevron')
for s in(-1,1):m.box((s*.9,.1,.7),(.14,.14,1.4),GREY)
m.box((0,0,1.75),(2.5,.16,2.1),INK,front=CHEV);m.done()
m=M('TK_Vending')
for i in range(3):m.box((-1.25+i*1.25,0,1),(1.15,.9,2),[RED,CONC,DRED][i],front=VEND,shade=1.1)
m.done()
m=M('TK_StoneLantern');m.box((0,0,.2),(1,1,.4),STONE);m.cyl((0,0,.4),.24,1.1,STONE,8);m.box((0,0,1.65),(.9,.9,.25),STONE);m.box((0,0,2.05),(.62,.62,.6),NEON[2]);m.cyl((0,0,2.35),.85,.5,STONE,8,.12);m.done()
m=M('TK_GarageCore');m.cyl((0,0,0),12.5,27,CONC,16,12.5,1)
for i in range(6):m.cyl((0,0,3+i*4.2),12.75,.5,NEON[[0,1,4][i%3]],16,12.75,1)
for i in range(8):
    a=2*math.pi*i/8;c,s=math.cos(a),math.sin(a);tx,ty=-s,c;r=13;q=[(r*c-tx*1.6,r*s-ty*1.6,8),(r*c+tx*1.6,r*s+ty*1.6,8),(r*c+tx*1.6,r*s+ty*1.6,20.8),(r*c-tx*1.6,r*s-ty*1.6,20.8)];m.quad(q,VS[[11,14,1,15][i%4]])
m.box((0,0,31),(15,3,8),INK,front=BIG[1],back=BIG[1]);m.done()
bpy.context.scene['nota']='Kit de Toquio do Gasoline, gerado por ArtSource/Tokyo/kit.py'
bpy.ops.wm.save_as_mainfile(filepath=BL)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=OUT,use_selection=True,axis_forward='-Z',axis_up='Y',bake_space_transform=True,apply_scale_options='FBX_SCALE_ALL',colors_type='LINEAR',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False)
for o in bpy.data.objects:print(o.name,len(o.data.polygons)*2)
# previa
x=0
for o in bpy.data.objects:
    w=o.dimensions.x+4;o.location=(x+w/2,0 if 'Far' not in o.name else 60,0);x+=w
bpy.context.scene.world=bpy.data.worlds.new('w')
cam=bpy.data.objects.new('c',bpy.data.cameras.new('c'));bpy.context.scene.collection.objects.link(cam);bpy.context.scene.camera=cam
s=bpy.context.scene;s.render.engine='BLENDER_WORKBENCH';s.display.shading.light='FLAT';s.display.shading.color_type='TEXTURE';s.render.resolution_x=1900;s.render.resolution_y=700
cam.location=(85,-150,25);cam.rotation_euler=(math.radians(88),0,0);cam.data.lens=28;s.render.filepath=os.path.join(os.path.dirname(BL),'kit_a.png');bpy.ops.render.render(write_still=True)
cam.location=(410,-110,20);cam.data.lens=22;s.render.filepath=os.path.join(os.path.dirname(BL),'kit_b.png');bpy.ops.render.render(write_still=True)
