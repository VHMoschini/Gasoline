# junta, centraliza, escala e extrai a textura dos modelos do Tripo
import bpy,sys,os
src,dst,name,height=sys.argv[-4:];height=float(height)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)
ms=[o for o in bpy.data.objects if o.type=='MESH']
bpy.ops.object.select_all(action='DESELECT')
for o in ms:o.select_set(True)
bpy.context.view_layer.objects.active=ms[0]
if len(ms)>1:bpy.ops.object.join()
o=bpy.context.view_layer.objects.active;o.parent=None
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
vs=[v.co.copy() for v in o.data.vertices];lo=[min(v[i] for v in vs) for i in range(3)];hi=[max(v[i] for v in vs) for i in range(3)]
k=height/(hi[2]-lo[2]);cx=(lo[0]+hi[0])/2;cy=(lo[1]+hi[1])/2
for v in o.data.vertices:v.co=((v.co.x-cx)*k,(v.co.y-cy)*k,(v.co.z-lo[2])*k)
print('DIM',name,[(hi[i]-lo[i])*k for i in range(3)],'polys',len(o.data.polygons),'mats',len(o.data.materials),[ (i.name,i.size[:]) for i in bpy.data.images])
imgs=[i for i in bpy.data.images if i.size[0]>0]
def score(i):
    n=i.name.lower();return ('normal' in n or 'rough' in n or 'metal' in n, )
imgs.sort(key=score);im=imgs[0];im.scale(512,512);im.filepath_raw=os.path.join(dst,name+'.png');im.file_format='PNG';im.save()
o.name=name;o.data.name=name
for x in list(bpy.data.objects):
    if x is not o:bpy.data.objects.remove(x)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=os.path.join(dst,name+'.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',bake_space_transform=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',bake_anim=False,path_mode='STRIP')
