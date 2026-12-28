"""Previa leve (Workbench) do KaijuKit.blend. blender -b KaijuKit.blend --python previa.py"""
import bpy,math,os
from mathutils import Vector
H=os.path.dirname(bpy.data.filepath);im=bpy.data.images[0]
J={l.split()[0]:[float(v) for v in l.split()[1:]] for l in open(os.path.join(H,'kaiju_joints.txt'))}
x=60
for o in list(bpy.data.objects):
    me=o.data;c=me.color_attributes['Col'];u=me.uv_layers[0]
    if o.name in J:p=J[o.name];o.location=(-p[0],-p[2],p[1])
    else:
        w=max(o.dimensions.x,3);z=min(v.co.z for v in me.vertices);o.location=(x+w/2,0,-z);x+=w+3
R=lambda n,*e:setattr(bpy.data.objects[n],'rotation_euler',[math.radians(a) for a in e])
R('KJ_Jaw',16,0,0);R('KJ_Lids',-42,0,0);t=bpy.data.objects['KJ_Train'];t.location=(-22.6,-19,33.5);t.rotation_euler=(0,.25,.17)
s=bpy.context.scene;col=s.collection;s.render.engine='CYCLES';s.cycles.device='CPU';s.cycles.samples=40;s.cycles.use_denoising=False;s.render.threads_mode='FIXED';s.render.threads=6;s.cycles.max_bounces=1;s.view_settings.view_transform='Standard'
def sun(e,c,pw):
    l=bpy.data.lights.new('l','SUN');l.color=c;l.energy=pw;q=bpy.data.objects.new('l',l);q.rotation_euler=[math.radians(a) for a in e];col.objects.link(q)
sun((50,0,35),(.85,.9,1),4);sun((70,0,-140),(1,.4,.8),3)
w=bpy.data.worlds.new('w');s.world=w;w.color=(.16,.10,.3)
cam=bpy.data.objects.new('c',bpy.data.cameras.new('c'));col.objects.link(cam);s.camera=cam;cam.data.clip_end=2000
def shot(p,tg,lens,f,rx=600,ry=600):
    cam.location=p;cam.rotation_euler=(Vector(tg)-Vector(p)).to_track_quat('-Z','Y').to_euler();cam.data.lens=lens;s.render.resolution_x=rx;s.render.resolution_y=ry;s.render.filepath=os.path.join(H,'previa',f);bpy.ops.render.render(write_still=True)
shot((38,-120,30),(0,5,33),40,'kaiju_frente.png',900,900);shot((25,-75,62),(0,-6,57),60,'kaiju_rosto.png')
shot((x/2+10,-150,30),(x/2+10,0,12),26,'pecas.png',1500,500)
