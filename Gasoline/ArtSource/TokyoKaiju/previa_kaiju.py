"""Previa do Kaiju.blend em 4 angulos. blender -b Kaiju.blend --python previa_kaiju.py"""
import bpy,math,os,sys
ABRE=float(sys.argv[-1]) if sys.argv[-1].replace('.','').isdigit() else 3
from mathutils import Vector
H=os.path.dirname(bpy.data.filepath);im=bpy.data.images.load(os.path.join(H,'KJ_KaijuSkin.png'));im.alpha_mode='CHANNEL_PACKED'
m=bpy.data.materials['Kaiju'];m.use_nodes=True;n=m.node_tree;b=next(x for x in n.nodes if x.type=='BSDF_PRINCIPLED');t=n.nodes.new('ShaderNodeTexImage');t.image=im
n.links.new(t.outputs['Color'],b.inputs['Base Color']);n.links.new(t.outputs['Color'],b.inputs['Emission Color']);n.links.new(t.outputs['Alpha'],b.inputs['Emission Strength']);b.inputs['Roughness'].default_value=.45
me=bpy.data.objects['Kaiju'].data;bo=me.uv_layers['Bones'].data;nn=[Vector(c.vector) for c in me.corner_normals];done={}
for bone,ang,j in((3,-62,(0,-8.3,57.6)),(4,ABRE,(0,-1,51))):
    Rm=__import__('mathutils').Matrix.Rotation(math.radians(ang),3,'X');j=Vector(j)
    for l in me.loops:
        if round(bo[l.index].uv.x)==bone:
            nn[l.index]=Rm@nn[l.index]
            if l.vertex_index not in done:v=me.vertices[l.vertex_index];v.co=Rm@(v.co-j)+j;done[l.vertex_index]=1
me.normals_split_custom_set(nn)
s=bpy.context.scene;s.render.engine='CYCLES';s.cycles.device='CPU';s.cycles.samples=24;s.cycles.use_denoising=False;s.render.threads_mode='FIXED';s.render.threads=6;s.cycles.max_bounces=2;s.view_settings.view_transform='Standard'
def sun(e,c,pw):
    l=bpy.data.lights.new('l','SUN');l.color=c;l.energy=pw;l.angle=.3;q=bpy.data.objects.new('l',l);q.rotation_euler=[math.radians(a) for a in e];s.collection.objects.link(q)
sun((50,0,35),(1,.98,.95),2.6);sun((70,0,-140),(.7,.8,1),1.6)
w=bpy.data.worlds.new('w');s.world=w;w.color=(.55,.57,.62)
cam=bpy.data.objects.new('c',bpy.data.cameras.new('c'));s.collection.objects.link(cam);s.camera=cam;cam.data.clip_end=2000
for f,p,tg,lens in(('novo_frente',(38,-120,30),(0,2,35),40),('novo_rosto',(22,-75,60),(0,-6,57),62),('novo_lado',(-150,-20,40),(0,22,33),36),('novo_costas',(75,130,55),(0,18,33),36)):
    cam.location=p;cam.rotation_euler=(Vector(tg)-Vector(p)).to_track_quat('-Z','Y').to_euler();cam.data.lens=lens;s.render.resolution_x=s.render.resolution_y=800;s.render.filepath=os.path.join(H,'previa',f+'.png');bpy.ops.render.render(write_still=True)
