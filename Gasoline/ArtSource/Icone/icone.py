# Icone do app: o carro classico do menu atravessando a parede.
# blender -b --factory-startup -P icone.py -- <pasta de saida> [tamanho] [amostras]
# Sai em duas camadas (icone_fundo, icone_frente) para o icone adaptavel do Android.
import bpy,sys,math,random,os
from mathutils import Vector as V, noise
a=sys.argv[sys.argv.index('--')+1:];OUT=a[0];RES=int(a[1]) if len(a)>1 else 512;SPP=int(a[2]) if len(a)>2 else 24
TV=r"D:/PC/Projects/Gasoline/Gasoline/Assets/External Assets/Toon Vehicles Free/"
random.seed(7)
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene;col=sc.collection
def lin(h): return tuple((c/12.92 if c<=.04045 else ((c+.055)/1.055)**2.4) for c in (int(h[i:i+2],16)/255 for i in(0,2,4)))+(1,)
def mat(name,c,emit=0,rough=.8):
    m=bpy.data.materials.new(name);m.use_nodes=True;b=m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value=lin(c);b.inputs['Roughness'].default_value=rough;b.inputs['Specular IOR Level'].default_value=.2
    if emit: b.inputs['Emission Color'].default_value=lin(c);b.inputs['Emission Strength'].default_value=emit
    return m
NAVY=mat('parede','1B3350');EDGE=mat('quebra','E9D9A6');CREAM=mat('clarao','FFF3C8',1.25)
def mesh(name,v,f,ms,mi=None):
    me=bpy.data.meshes.new(name);me.from_pydata(v,[],f)
    for m in ms: me.materials.append(m)
    if mi:
        for p,i in zip(me.polygons,mi): p.material_index=i
    o=bpy.data.objects.new(name,me);col.objects.link(o);return o
# carro -----------------------------------------------------------------
cm=bpy.data.materials.new('carro');cm.use_nodes=True;n=cm.node_tree;t=n.nodes.new('ShaderNodeTexImage')
t.image=bpy.data.images.load(TV+"Textures/Gradient/Cars_Orange.png");t.interpolation='Closest'
b=n.nodes['Principled BSDF'];b.inputs['Roughness'].default_value=.6;b.inputs['Specular IOR Level'].default_value=.25
n.links.new(t.outputs[0],b.inputs['Base Color']);n.links.new(t.outputs[0],b.inputs['Emission Color']);b.inputs['Emission Strength'].default_value=.18
rig=bpy.data.objects.new('rig',None);col.objects.link(rig)
bpy.ops.import_scene.fbx(filepath=TV+"Models/City Cars/Hatchback.fbx")
body=[o for o in bpy.data.objects if o.name.startswith('Hatchback')][0]
import bmesh
bm=bmesh.new();bm.from_mesh(body.data);mw=body.matrix_world
# losango da grade: a mesma caixa do CarSetup.WithoutEmblem, em cm locais
kill=[f for f in bm.faces if all(abs(v.co.x)<9.5 and abs(v.co.y-62.2)<9.5 and abs(abs(v.co.z)-177.7)<3 for v in f.verts)]
front=1 if kill and kill[0].verts[0].co.z>0 else -1
print('ICONE losango',len(kill),'frente',front)
bmesh.ops.delete(bm,geom=kill,context='FACES');bm.to_mesh(body.data)
bpy.ops.import_scene.fbx(filepath=TV+"Models/Car Wheels/BaseM.fbx")
w0=[o for o in bpy.data.objects if o.name.startswith('BaseM')][0]
fy=(mw@V((0,0,front*100))-mw@V((0,0,0))).normalized().y   # para onde aponta a frente em Y do Blender
cars=[body]
for f in(1.097,-1.099):
    for s in(1,-1):
        o=bpy.data.objects.new('roda',w0.data);col.objects.link(o)
        o.matrix_world=w0.matrix_world.copy();o.location=(s*.885,f*fy,.353)
        if s<0: o.rotation_mode='XYZ';o.rotation_euler.rotate_axis('Y',math.pi)
        cars.append(o)
bpy.data.objects.remove(w0)
for o in cars:
    o.data.materials.clear();o.data.materials.append(cm)
flip=bpy.data.objects.new('flip',None);col.objects.link(flip)
for o in cars: o.parent=flip
flip.rotation_euler=(0,0,0 if fy<0 else math.pi);flip.location=(0,0,-.75);flip.parent=rig
rig.rotation_mode='ZXY'
rig.rotation_euler=(math.radians(-9),math.radians(-9),math.radians(-24));rig.location=(.36,-.62,1.12);rig.scale=(.98,)*3
# parede com buraco irregular -------------------------------------------
N=26;ring=[]
for i in range(N):
    q=2*math.pi*i/N;r=1+(.16 if i%2 else -.07)+random.uniform(-.07,.07)
    ring.append((.16+1.84*r*math.cos(q),1.12+1.5*r*math.sin(q)))
T=.42;B=9
def sq(p):
    d=V((p[0],p[1]-1.1));k=B/max(abs(d.x),abs(d.y));return (d.x*k,1.1+d.y*k)
vs=[];fs=[];mi=[]
for (x,z) in ring:
    X,Z=sq((x,z));vs+=[(x,0,z),(X,0,Z),(x*1.06,T,1.1+(z-1.1)*1.06)]
for i in range(N):
    j=(i+1)%N;p,q=3*i,3*j
    fs+=[(p,q,q+1,p+1),(p,p+2,q+2,q)];mi+=[0,1]
wall=mesh('parede',vs,fs,[NAVY,EDGE],mi)
# lascas claras na borda e rachaduras
for i in range(0,N,1):
    x,z=ring[i];d=V((x,z-1.1)).normalized();k=random.uniform(.10,.34) if i%2 else random.uniform(.05,.14);s=V((-d.y,d.x))
    A,Bb=ring[i-1],ring[(i+1)%N];m1=V((x,z)).lerp(V(A),.5);m2=V((x,z)).lerp(V(Bb),.5);tip=V((x,z))+d*k
    mesh('lasca',[(m1.x,-.012,m1.y),(x,-.012,z),(m2.x,-.012,m2.y),(tip.x,-.012,tip.y)],[(0,1,2,3)],[EDGE])
DARK=mat('rachadura','0B1828')
for i in range(1,N,4):
    x,z=ring[i];d=V((x,z-1.1)).normalized();p=V((x,z))+d*.05;w=.075;L=[]
    for k in range(4):
        s=V((-d.y,d.x));L.append((p+s*w,p-s*w));w*=.62;d=(d+s*random.uniform(-.55,.55)).normalized();p=p+d*.34
    v=[(e.x,-.008,e.y) for l in L for e in l];v.append((p.x,-.008,p.y))
    mesh('rachadura',v,[(0,1,3,2),(2,3,5,4),(4,5,7,6),(6,7,8)],[DARK])
glow=mesh('clarao',[(-14,3.2,-9),(14,3.2,-9),(14,3.2,12),(-14,3.2,12)],[(0,1,2,3)],[CREAM])
# pedacos voando --------------------------------------------------------
chunks=[]
def chunk(p,s,rot):
    base=[V(c) for c in((-1,-1,-1),(1,-1,-1),(1,1,-1),(-1,1,-1),(-1,-1,1),(1,-1,1),(1,1,1),(-1,1,1))]
    v=[tuple(V((c.x*random.uniform(.6,1.2),c.y*random.uniform(.5,.8),c.z*random.uniform(.6,1.2)))*s) for c in base]
    f=[(0,3,2,1),(4,5,6,7),(0,1,5,4),(2,3,7,6),(1,2,6,5),(0,4,7,3)]
    o=mesh('pedaco',v,f,[NAVY,EDGE],[1,1,0,0,1,1]);o.location=p;o.rotation_euler=rot;chunks.append(o)
for p,s in(((-1.55,-1.2,2.25),.20),((-1.95,-.6,1.35),.13),((1.72,-1.1,2.35),.17),((1.95,-.5,1.5),.12),((-.75,-.8,2.72),.12),((.75,-.6,2.78),.15),((-1.62,-1.5,.25),.15),((1.62,-1.3,.15),.19),((-2.1,-.6,.55),.10),((2.15,-.7,.75),.09),((.1,-.9,2.95),.07)):
    chunk(p,s,[random.uniform(0,6) for _ in range(3)])
# luz e camera ----------------------------------------------------------
def light(kind,loc,at,e,c,size=1):
    l=bpy.data.lights.new('l',kind);l.energy=e;l.color=lin(c)[:3]
    if kind=='AREA': l.size=size
    o=bpy.data.objects.new('l',l);col.objects.link(o);o.location=loc;o.rotation_euler=(V(at)-V(loc)).to_track_quat('-Z','Y').to_euler();return o
light('AREA',(-3.2,-6.5,5.2),(0,-1.5,.9),900,'FFF1D6',1.6)
light('AREA',(4.5,-4.5,1.2),(0,-1.5,.8),190,'8FC4FF',2.5)
light('AREA',(0,2.6,3.6),(0,-1.3,1.2),420,'FFE9A8',2)
wd=bpy.data.worlds.new('w');sc.world=wd;wd.use_nodes=True;bg=wd.node_tree.nodes.get('Background');bg.inputs[0].default_value=lin('9FB8E0');bg.inputs[1].default_value=.35
c=bpy.data.objects.new('cam',bpy.data.cameras.new('cam'));col.objects.link(c);sc.camera=c
c.data.lens=28;c.location=(0,-5.75,1.45);c.rotation_euler=(V((0,0,1.18))-c.location).to_track_quat('-Z','Y').to_euler()
r=sc.render;r.engine='CYCLES';sc.cycles.samples=SPP;sc.cycles.use_denoising=True;sc.cycles.device='CPU';r.threads_mode='FIXED';r.threads=6
r.resolution_x=r.resolution_y=RES;sc.view_settings.view_transform='Standard';r.film_transparent=True;r.image_settings.file_format='PNG';r.image_settings.color_mode='RGBA'
wallset=[o for o in bpy.data.objects if o.type=='MESH' and o not in cars and o not in chunks];fgset=cars+chunks
# fundo: parede com a sombra do carro, carro invisivel para a camera
for o in fgset: o.visible_camera=False
r.filepath=os.path.join(OUT,'icone_fundo.png');bpy.ops.render.render(write_still=True)
for o in fgset: o.visible_camera=True
# frente: a parede recorta o que ainda esta atras dela
for o in wallset: o.is_holdout=o.name.startswith(('parede','lasca','rachadura'));
glow.visible_camera=False
r.filepath=os.path.join(OUT,'icone_frente.png');bpy.ops.render.render(write_still=True)
print('ICONE ok')
