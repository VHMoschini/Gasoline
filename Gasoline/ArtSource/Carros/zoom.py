import sys;sys.argv+=['--','out','nada'];exec(open('gera.py',encoding='utf8').read().split("META={}")[0])
wipe()
C,bp,sp,wh=tijolo()[:4];C.ww=.23;C.track=C.W+C.flare-C.ww/2-.012
cam=studio((1600,900));bpy.context.scene.cycles.samples=12
w=wheel('Estrela').build();wm=w.data;bpy.data.objects.remove(w)
dress(C,[C.body,bp,sp],C.paint,(0,0,0),wm)
look(cam,(-.9,-.6,.65),(-4.6,-2.2,1.3),lens=75);shot(cam,os.path.join(HERE,'previa','zoom.png'))
