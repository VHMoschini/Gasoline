import sys;sys.argv+=['--','out','nada'];exec(open('gera.py',encoding='utf8').read().split("META={}")[0])
d=json.load(open('hatch_malha.json'));vs=[V(p) for p in d['v']];F=[tuple(d['t'][i:i+3][::-1]) for i in range(0,len(d['t']),3)]
b=BVHTree.FromPolygons(vs,F)
z=lambda x,f:(b.ray_cast(V((x,f,5)),V((0,0,-1)))[0] or V((0,0,0))).z
sx=lambda f,h:(b.ray_cast(V((3,f,h)),V((-1,0,0)))[0] or V((0,0,0))).x
fr=lambda x,h,s:(b.ray_cast(V((x,6*s,h)),V((0,-s,0)))[0] or V((0,0,0))).y
fs=[2.0-.2*i for i in range(21)]
print('M f   ',*['%5.2f'%f for f in fs])
for x in(0,.4,.7,.8): print('M z%.1f '%x,*['%5.2f'%z(x,f) for f in fs])
for h in(.25,.4,.6,.8,.95,1.1,1.3,1.5): print('M x%.2f'%h,*['%5.2f'%sx(f,h) for f in fs])
for h in(.25,.35,.45,.55,.65,.75,.85,.95): print('M fr %.2f'%h,*['%5.2f'%fr(x,h,1) for x in(0,.3,.5,.7,.8)],' re',*['%5.2f'%fr(x,h,-1) for x in(0,.3,.5,.7,.8)])
n=nrm([vs[i] for i in F[0]]);print('M out',sum(vs[f[0]].dot(vs[f[1]].cross(vs[f[2]])) for f in F))
me=bpy.data.meshes.new('h');wipe();cam=studio((1500,800));me.from_pydata([(-p.x,-p.y,p.z) for p in vs],[],F);o=bpy.data.objects.new('h',me);bpy.context.scene.collection.objects.link(o)
look(cam,(0,0,.7),(-4.6,-5.2,2.3),lens=52);shot(cam,os.path.join(HERE,'previa','hatch.png'))
