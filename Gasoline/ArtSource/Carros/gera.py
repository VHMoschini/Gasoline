# blender -b --factory-startup --python gera.py -- <pasta de saida> [ids] [--previa]
import sys,os;sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import bpy,math,json
from carros import *
a=sys.argv[sys.argv.index('--')+1:];OUT=a[0];PV='--previa' in a;ids=[x for x in a[1:] if x[0]!='-'] or list(ALL)
HERE=os.path.dirname(os.path.abspath(__file__));TEX=os.path.join(HERE,'../../Assets/External Assets/Toon Vehicles Free/Textures/Gradient/')
def wipe():
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
def export(path):
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(filepath=path,use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',bake_space_transform=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='OFF',use_tspace=False,add_leaf_bones=False,bake_anim=False)
def mat(tex):
    m=bpy.data.materials.get(tex)
    if m: return m
    m=bpy.data.materials.new(tex);m.use_nodes=True;n=m.node_tree;t=n.nodes.new('ShaderNodeTexImage');t.image=bpy.data.images.load(os.path.join(TEX,tex+'.png'));t.interpolation='Closest'
    b=n.nodes['Principled BSDF'];b.inputs['Roughness'].default_value=.55;n.links.new(t.outputs[0],b.inputs['Base Color'])
    # face virada aparece rosa: na Unity ela sumiria
    g=n.nodes.new('ShaderNodeNewGeometry');x=n.nodes.new('ShaderNodeMixShader');e=n.nodes.new('ShaderNodeEmission');e.inputs[0].default_value=(1,0,.6,1);n.links.new(g.outputs['Backfacing'],x.inputs[0]);n.links.new(b.outputs[0],x.inputs[1]);n.links.new(e.outputs[0],x.inputs[2]);n.links.new(x.outputs[0],n.nodes['Material Output'].inputs[0]);return m
def studio(res=(1200,660)):
    s=bpy.context.scene;w=bpy.data.worlds.get('w') or bpy.data.worlds.new('w');s.world=w;w.use_nodes=True
    bg=w.node_tree.nodes.get('Background') or w.node_tree.nodes.new('ShaderNodeBackground');bg.inputs[0].default_value=(.75,.82,1,1);bg.inputs[1].default_value=.75
    l=bpy.data.lights.new('sun','SUN');l.energy=2.8;l.angle=.05;o=bpy.data.objects.new('sun',l);o.rotation_euler=(.7,.25,.6);s.collection.objects.link(o)
    c=bpy.data.objects.new('cam',bpy.data.cameras.new('cam'));s.collection.objects.link(c);s.camera=c
    s.render.engine='CYCLES';s.cycles.samples=6;s.cycles.device='CPU';s.cycles.use_denoising=False;s.render.resolution_x,s.render.resolution_y=res;s.view_settings.view_transform='Standard'
    return c
def look(c,at,frm,ortho=None,lens=45):
    c.location=frm;c.rotation_euler=(V(at)-V(frm)).to_track_quat('-Z','Y').to_euler();c.data.type='ORTHO' if ortho else 'PERSP';c.data.lens=lens
    if ortho: c.data.ortho_scale=ortho
def ground():
    bpy.ops.mesh.primitive_plane_add(size=60);o=bpy.context.object;m=bpy.data.materials.new('g');m.use_nodes=True;m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.10,.12,.15,1);o.data.materials.append(m)
def put(o,tex,loc=(0,0,0),rot=0,scale=(1,1,1)):
    if not o.data.materials: o.data.materials.append(mat(tex))
    o.location=loc;o.rotation_euler=(0,0,rot);o.scale=scale;return o
def wheels(C,mesh,tex,off):
    for f in C.ax:
        for sg in(1,-1):
            o=bpy.data.objects.new('r',mesh);bpy.context.scene.collection.objects.link(o);x=C.track
            put(o,tex,(off[0]-sg*x,off[1]-f,C.R),0 if sg>0 else math.pi,(C.ww/.4,C.R/.5,C.R/.5))
def dress(C,parts,tex,off,wh):
    for p in parts:
        if p: put(p.build(),tex,off)
    wheels(C,wh,tex,off)
def shot(cam,path): bpy.context.scene.render.filepath=path;bpy.ops.render.render(write_still=True)

META={};PREV=os.path.join(HERE,'previa')
def full(id):
    q=list(ALL[id]());C,bp,sp,wh=q[:4];ex=q[4] if len(q)>4 else None;lv=q[5] if len(q)>5 else None;C.ww=getattr(C,'ww',.23);C.track=getattr(C,'track',C.W+C.flare-C.ww/2-.012);return C,bp,sp,wh,ex,lv
for id in ids:
    wipe();C,bp,sp,wh,ex,lv=full(id);C.body.name='Corpo'
    parts=[C.body,bp]+[p for p in(sp,ex,lv) if p]+[bumper(C,s) for s in BUMPERS]+[spoiler(C,s) for s in SPOILERS]+[extra(C,s) for s in EXTRAS]+[livery(C,s) for s in LIVERIES]
    print('CARRO',id,{p.name:p.tris() for p in parts})
    META[id]=dict(nome=C.name,R=C.R,wb=C.wb,track=C.track,ww=C.ww,W=C.W+C.flare,nose=C.nose,tail=C.tail,rz=C.rz,roda=wh,paint=C.paint,spoiler=bool(sp),tailz=getattr(C,'tailz',.72),hood=C.up(0,C.nose-.4),spf=C.sp[0],spz=C.deck(0,C.sp[0]),rack=C.rack)
    if '--so' in a and PV: pass
    elif not PV:
        if id=='antigo': parts=parts[2:]
        for p in parts: p.build()
        export(os.path.join(OUT,id+'.fbx'));json.dump(META[id],open(os.path.join(OUT,id+'.json'),'w'))
    else:
        wipe();cam=studio();ground();T=C.paint;w=wheel(wh).build();wm=w.data;bpy.data.objects.remove(w)
        dress(C,[C.body,bp,sp,ex,lv],T,(0,0,0),wm)
        look(cam,(0,0,.62),(-4.6,-5.2,2.3),lens=52);'--novas' in a or shot(cam,os.path.join(PREV,id+'_a.png'))
        look(cam,(0,0,.62),(4.9,5.0,2.5),lens=52);'--novas' in a or shot(cam,os.path.join(PREV,id+'_b.png'))
        if '--pecas' in a:
            wipe();cam=studio((1700,980));ground();P='Cars_%s'
            combos=[('Rua','AsaGT','BarraLuz','Faixas','Raiada','Blue'),('Drift','Rabeta','Scoop','Raio','Copo','Violet'),('Rali','Dupla','Snorkel','Lateral','Trilha','Orange'),('Cromado','Arco','Bagageiro','Bicolor','Calota','Turquoise'),('Drift','AsaGT','Mala','Lateral','Estrela','Red'),('Rua','Dupla','BarraLuz','Raio','Leque','Green')]
            if '--novas' in a: combos=[('Sorriso','Peixe','Pato','Chamas','Copo','Blue'),('Trem','Tabua','Prancha','Xadrez','Trilha','Yellow'),('Sorriso','Tabua','Pato','Joaninha','Estrela','Red'),('Trem','Peixe','Prancha','Chamas','Calota','Black'),('Sorriso','Peixe','Pato','Xadrez','Raiada','Pink'),('Trem','Tabua','Prancha','Joaninha','Leque','White')]
            for i,(b,s,e,l,h,t) in enumerate(combos):
                ob=wheel(h).build();m=ob.data;bpy.data.objects.remove(ob);m.materials.append(mat(P%t))
                off=((i%3-1)*3.3,(i//3)*6.0,0);dress(C,[C.body,bumper(C,b),spoiler(C,s),extra(C,e),livery(C,l)],P%t,off,m)
            look(cam,(0,2.4,.4),(-7.0,-11.5,6.6),lens=48);shot(cam,os.path.join(PREV,id+('_novas' if '--novas' in a else '_pecas')+'.png'))
            look(cam,(0,3.0,.4),(7.5,16.5,6.6),lens=48);shot(cam,os.path.join(PREV,id+('_novas_b' if '--novas' in a else '_pecas_b')+'.png'))
if not PV and 'tijolo' in ids:
    wipe()
    for s in WHEELS: wheel(s).build()
    export(os.path.join(OUT,'rodas.fbx'));None
