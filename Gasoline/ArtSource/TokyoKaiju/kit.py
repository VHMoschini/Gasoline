"""Pecas da garagem, da ponte e do parque do Mapa 6 (o Kaiju fica em kaiju.py). Uso: blender -b --factory-startup --python kit.py -- <saida.fbx> <saida.blend>
A frente das pecas e -Y aqui e +Z na Unity: Unity = (-x, z, -y). """
import bpy,math,random,sys,os,bmesh
from mathutils import Vector,Euler,Matrix
OUT,BL=sys.argv[-2:];HERE=os.path.dirname(BL)
bpy.ops.wm.read_factory_settings(use_empty=True)
img=bpy.data.images.load(os.path.join(HERE,'KJ_Atlas.png'));img.alpha_mode='CHANNEL_PACKED'
mat=bpy.data.materials.new('KaijuKit');mat.use_nodes=True;nt=mat.node_tree
b=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED');t=nt.nodes.new('ShaderNodeTexImage');t.image=img
vc=nt.nodes.new('ShaderNodeVertexColor');vc.layer_name='Col';mx=nt.nodes.new('ShaderNodeMix');mx.data_type='RGBA';mx.blend_type='MULTIPLY';mx.inputs[0].default_value=1
nt.links.new(t.outputs['Color'],mx.inputs[6]);nt.links.new(vc.outputs['Color'],mx.inputs[7]);nt.links.new(mx.outputs[2],b.inputs['Base Color']);nt.links.new(t.outputs['Color'],b.inputs['Emission Color'])
em=nt.nodes.new('ShaderNodeMath');em.operation='MULTIPLY';em.inputs[1].default_value=1.4;nt.links.new(t.outputs['Alpha'],em.inputs[0]);nt.links.new(em.outputs[0],b.inputs['Emission Strength']);b.inputs['Roughness'].default_value=.75
def px(x,y,w,h,i=5):return ((x+i)/1024,1-(y+h-i)/1024,(x+w-i)/1024,1-(y+i)/1024)
WHITE,BLACK,CONC,DARK,ORANGE,RED,CREAM,BLUE=[px(i*128,0,128,128,20) for i in range(8)]
PINK,CYAN,AMBER,NRED,PURP,GREEN,NWHITE,NBLUE=[px(i*128,128,128,128,20) for i in range(8)]
PSIGN,F1,F2,FR=[px(i*256,256,256,256,2) for i in range(4)]
POSTER=px(0,512,512,256,2);WORK=px(512,512,512,256,2);TRAIN=px(0,768,512,128,2);HAZ,ARROW,CHECK,FREE=[px(512+i*128,768,128,128,3) for i in range(4)];EYE=px(0,896,128,128,2)
col=bpy.context.scene.collection
def link(name,me):
    o=bpy.data.objects.new(name,me);col.objects.link(o);return o
# ---------------------------------------------------------------- malha simples com atlas
class M:
    def __init__(s,n):s.n=n;s.v=[];s.f=[];s.uv=[];s.c=[]
    def poly(s,p,uv,c=(1,1,1)):
        i=len(s.v);s.v+=[tuple(q) for q in p];s.f.append(tuple(range(i,i+len(p))));u0,v0,u1,v1=uv
        k=[(u0,v0),(u1,v0),(u1,v1),(u0,v1)] if len(p)==4 else [(u0+(u1-u0)*(.5+.5*math.cos(6.283*j/len(p))),v0+(v1-v0)*(.5+.5*math.sin(6.283*j/len(p)))) for j in range(len(p))]
        s.uv+=k;s.c+=[(*c,1)]*len(p)
    def box(s,c,z,uv,front=None,back=None,side=None,top=None,col=(1,1,1),bot=True):
        x,y,w=c;a,b,h=[q/2 for q in z];P=lambda i,j,l:(x+i*a,y+j*b,w+l*h);k=lambda q:tuple(q*e for e in col)
        s.poly([P(-1,-1,-1),P(1,-1,-1),P(1,-1,1),P(-1,-1,1)],front or uv,k(1));s.poly([P(1,1,-1),P(-1,1,-1),P(-1,1,1),P(1,1,1)],back or uv,k(.85))
        s.poly([P(1,-1,-1),P(1,1,-1),P(1,1,1),P(1,-1,1)],side or uv,k(.8));s.poly([P(-1,1,-1),P(-1,-1,-1),P(-1,-1,1),P(-1,1,1)],side or uv,k(.8))
        s.poly([P(-1,-1,1),P(1,-1,1),P(1,1,1),P(-1,1,1)],top or uv,k(1))
        if bot:s.poly([P(-1,1,-1),P(1,1,-1),P(1,-1,-1),P(-1,-1,-1)],uv,k(.55))
    def beam(s,a,b,w,uv,c=(1,1,1)):
        a,b=Vector(a),Vector(b);d=(b-a).normalized();u=d.cross(Vector((0,1,0)) if abs(d.y)<.9 else Vector((1,0,0))).normalized()*w/2;v=d.cross(u).normalized()*w/2
        q=[u+v,-u+v,-u-v,u-v]
        for i in range(4):s.poly([a+q[i],a+q[(i+1)%4],b+q[(i+1)%4],b+q[i]],uv,c)
    def cone(s,c,r,h,uv,n=8,r2=0,c2=(1,1,1)):
        x,y,z=c
        for i in range(n):
            a,d=6.2832*i/n,6.2832*(i+1)/n;k=.8+.2*math.cos((a+d)/2+2);p=[(x+r*math.cos(a),y+r*math.sin(a),z),(x+r*math.cos(d),y+r*math.sin(d),z)]
            p+=[(x+r2*math.cos(d),y+r2*math.sin(d),z+h),(x+r2*math.cos(a),y+r2*math.sin(a),z+h)] if r2 else [(x,y,z+h)]
            s.poly(p,uv,tuple(k*e for e in c2))
        if r2:s.poly([(x+r2*math.cos(6.2832*i/n),y+r2*math.sin(6.2832*i/n),z+h) for i in range(n)],uv,c2)
    def mesh(s):
        me=bpy.data.meshes.new(s.n);me.from_pydata(s.v,[],s.f);u=me.uv_layers.new(name='UVMap');ca=me.color_attributes.new('Col','FLOAT_COLOR','CORNER')
        for i,l in enumerate(me.loops):u.data[i].uv=s.uv[l.vertex_index];ca.data[i].color=s.c[l.vertex_index]
        me.materials.append(mat);me.update();return me
    def done(s):return link(s.n,s.mesh())
# ---------------------------------------------------------------- pecas
m=M('KJ_Train');m.box((0,0,0),(18,3.2,3.6),WHITE,front=TRAIN,back=TRAIN,side=WHITE,col=(.95,.95,1));m.box((0,0,2),(16,2.2,.5),CONC);m.box((0,0,-2),(14,2.6,.5),DARK)
for s in(-1,1):m.box((s*9.02,0,.5),(.08,2.6,1.3),BLACK);m.box((s*9.05,-1,-1),(.08,.5,.4),NWHITE);m.box((s*9.05,1,-1),(.08,.5,.4),NWHITE)
m.done()
m=M('KJ_Column');m.box((0,0,3),(1.3,1.3,6),CONC,bot=False);m.box((0,0,.8),(1.42,1.42,1.5),HAZ,bot=False);m.box((0,0,4.6),(1.42,1.42,.28),CYAN);m.done()
m=M('KJ_CeilLight');m.box((0,0,0),(.5,5,.16),DARK);m.box((0,0,-.12),(.3,4.6,.14),NWHITE);m.done()
for nme,kind in(('KJ_CarA',0),('KJ_CarB',1),('KJ_CarC',2)):
    m=M(nme);L,W,H1,H2=[(4.4,1.8,.75,.62),(3.4,1.6,.95,.95),(4.6,1.9,.65,.5)][kind]
    m.box((0,0,.35+H1/2),(W,L,H1),WHITE,bot=False)
    a,b_=[(-.9,1.5),(-1.1,1.6),(-.7,1.4)][kind];zb=.35+H1;zt=zb+H2;w,w2=W/2*.96,W/2*.76;y0,y1=a,b_;t0,t1=a+(.25 if kind==1 else .75),b_-(.1 if kind==1 else .5)
    q=[(-w,y0,zb),(w,y0,zb),(w,y1,zb),(-w,y1,zb),(-w2,t0,zt),(w2,t0,zt),(w2,t1,zt),(-w2,t1,zt)]
    for f in((0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)):m.poly([q[i] for i in f],BLACK,(1.6,1.6,2))
    m.poly([q[4],q[5],q[6],q[7]],WHITE,(.95,)*3)
    for s in(-1,1):
        m.box((s*W*.34,-L/2,.35+H1*.6),(.42,.06,.18),NWHITE);m.box((s*W*.34,L/2,.35+H1*.62),(.46,.06,.16),NRED)
        for y in(-L*.31,L*.31):m.box((s*W*.46,y,.32),(.24,.64,.64),BLACK)
    if kind==2:m.box((0,L/2-.2,zb+.42),(W,.4,.08),WHITE,col=(.8,)*3);m.box((-.6,L/2-.2,zb+.2),(.08,.3,.4),BLACK);m.box((.6,L/2-.2,zb+.2),(.08,.3,.4),BLACK)
    m.done()
m=M('KJ_SignP');m.box((0,0,8),(11,1.1,11),DARK,front=PSIGN,back=PSIGN);[m.box((s*3.6,0,1.2),(.6,.6,2.6),DARK) for s in(-1,1)];m.box((0,-.7,14),(11.6,.3,.35),CYAN);m.box((0,-.7,2.2),(11.6,.3,.35),PINK);m.done()
for i,c in enumerate((F1,F2,FR)):m=M('KJ_Floor%d'%(i+1));m.box((0,0,0),(2.6,.3,2.6),DARK,front=c,back=c);m.done()
m=M('KJ_Free');m.box((0,0,0),(1.6,.3,1.6),DARK,front=FREE,back=FREE);m.done()
u0,v0,u1,v1=POSTER;w0,x0,w1,x1=WORK
for i in range(5):
    f=lambda a,b:a+(b-a);p=M('KJ_Poster%d'%(i+1));p.box((0,0,2.6),(4.6,.18,5.2),WHITE,front=(u0+(u1-u0)*i/5,v0,u0+(u1-u0)*(i+1)/5,v1),back=(w0+(w1-w0)*i/5,x0,w0+(w1-w0)*(i+1)/5,x1),col=(1,1,1));p.box((-1.9,.3,2.3),(.2,.3,4.6),ORANGE);p.box((1.9,.3,2.3),(.2,.3,4.6),ORANGE);p.done()
m=M('KJ_Kicker');n=8;W=8.5;LL=18;Hh=3.4;pz=lambda t:Hh*t*t*(1.6-.6*t)
for i in range(n):
    a,b_=i/n,(i+1)/n;ya,yb=LL/2-a*LL,LL/2-b_*LL
    m.poly([(-W,ya,pz(a)),(-W,yb,pz(b_)),(W,yb,pz(b_)),(W,ya,pz(a))],DARK if i%2 else CONC,(.9,)*3)
    if i%2:m.poly([(-2.2,ya,pz(a)+.05),(-2.2,yb,pz(b_)+.05),(2.2,yb,pz(b_)+.05),(2.2,ya,pz(a)+.05)],AMBER)
    for s in(-1,1):
        q=[(s*W,ya,-.4),(s*W,yb,-.4),(s*W,yb,pz(b_)),(s*W,ya,pz(a))];m.poly(q if s<0 else q[::-1],HAZ)
        q=[(s*W,ya,pz(a)),(s*W,yb,pz(b_)),(s*W,yb,pz(b_)+.3),(s*W,ya,pz(a)+.3)];m.poly(q if s<0 else q[::-1],PINK)
m.poly([(-W,-LL/2,-.4),(W,-LL/2,-.4),(W,-LL/2,Hh),(-W,-LL/2,Hh)],HAZ);m.done()
m=M('KJ_Gate');m.box((-6,0,.8),(1,1,1.7),ORANGE);m.box((6,0,.8),(1,1,1.7),ORANGE)
for s in(-1,1):m.beam((s*6,0,1.5),(s*8.6,0,6.6),.35,HAZ)
m.done()
m=M('KJ_BridgeTower')
for s in(-1,1):m.box((s*15.4,0,12),(2.6,3.4,52),CONC,col=(1.1,1.1,1.25));m.box((s*15.4,-1.78,12),(.35,.1,50),CYAN);m.box((s*15.4,1.78,12),(.35,.1,50),CYAN);m.cone((s*15.4,0,38),1.1,3,NRED,6)
for z_ in(12,24,36):m.box((0,0,z_),(30,2.2,2.4),CONC,col=(1,1,1.2));m.box((0,-1.2,z_-1.3),(28,.12,.3),PINK);m.box((0,1.2,z_-1.3),(28,.12,.3),PINK)
m.done()
R=27;m=M('KJ_Wheel');N=24
for i in range(N):
    a,b_=6.2832*i/N,6.2832*(i+1)/N
    for y_ in(-1.6,1.6):m.beam((R*math.cos(a),y_,R*math.sin(a)),(R*math.cos(b_),y_,R*math.sin(b_)),.55,[PINK,CYAN,PURP][i//2%3])
    if i%2==0:
        m.beam((0,0,0),(R*math.cos(a),0,R*math.sin(a)),.3,[CYAN,PINK][i//2%2]);m.cone(((R+.2)*math.cos(a),0,(R+.2)*math.sin(a)-1.7),1.5,3,[AMBER,GREEN,NBLUE][i//2%3],6,1.1)
m.done()
m=M('KJ_WheelBase')
for y_ in(-3,3):
    for s in(-1,1):m.beam((s*13,y_*1.5,-32),(0,y_,0),1.1,CONC)
m.box((0,0,0),(3,7,3),DARK);m.box((0,0,-32),(30,12,1.6),CONC,front=HAZ);m.done()
m=M('KJ_Boat');m.box((0,0,.5),(4,13,1.4),RED,col=(.6,.4,.4));m.box((0,.5,2.2),(3.4,9,2),AMBER);m.box((0,.5,3.4),(4.2,10.4,.5),DARK)
for i in range(6):
    for s in(-1,1):m.cone((s*2,-4+i*1.8,2.5),.3,.7,NRED,6,.3)
m.done()
bpy.ops.wm.save_as_mainfile(filepath=BL)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=OUT,use_selection=True,axis_forward='-Z',axis_up='Y',bake_space_transform=True,apply_scale_options='FBX_SCALE_ALL',colors_type='LINEAR',mesh_smooth_type='OFF',add_leaf_bones=False,bake_anim=False)
for o in bpy.data.objects:
    n=sum(len(p.vertices)-2 for p in o.data.polygons);print('TRI',o.name,n,[round(d,1) for d in o.dimensions])
