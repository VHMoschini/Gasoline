"""Desenhos em tubo ou em relevo que entram no lugar das palavras (placa, letreiro, caixa).
Cada desenho e uma lista de linhas em (x,z), cabendo num quadrado de lado 2 centrado em zero."""
import math
def _arc(x,z,r,a,b,n=10):return [(x+r*math.cos(math.radians(a+(b-a)*i/n)),z+r*math.sin(math.radians(a+(b-a)*i/n))) for i in range(n+1)]
def _gear(r0,r1,n):
    p=[]
    for i in range(n):
        for f,r in((-.32,r0),(-.2,r1),(.2,r1),(.32,r0)):a=(i+f)*2*math.pi/n;p.append((r*math.cos(a),r*math.sin(a)))
    return p+[p[0]]
ICON={
 'chave':[_arc(.55,.55,.42,-10,-260,12),[(.97,.48),(.62,.55),(.55,.62),(.48,.97)],[(.22,.30),(-.80,-.72)],[(.32,.20),(-.70,-.82)],_arc(-.75,-.77,.09,45,-315,8)],
 'ima':[[(-.75,.9),(-.75,-.1)]+_arc(0,-.1,.75,180,360,14)+[(.75,.9),(.32,.9),(.32,-.1)]+_arc(0,-.1,.32,0,-180,10)+[(-.32,.9),(-.75,.9)],[(-.75,.5),(-.32,.5)],[(.32,.5),(.75,.5)]],
 'pata':[_arc(0,-.35,.5,0,360,16),_arc(-.68,.22,.2,0,360,10),_arc(-.25,.62,.22,0,360,10),_arc(.25,.62,.22,0,360,10),_arc(.68,.22,.2,0,360,10)],
 'pneu':[_arc(0,0,.92,0,360,24),_arc(0,0,.5,0,360,16),_arc(0,0,.14,0,360,8)]+[[(.5*math.cos(a),.5*math.sin(a)),(.16*math.cos(a),.16*math.sin(a))] for a in[i*2*math.pi/5+.3 for i in range(5)]],
 'raio':[[(.25,.95),(-.55,-.1),(-.05,-.1),(-.25,-.95),(.55,.18),(.05,.18),(.25,.95)]],
 'roda':[_gear(.66,.92,8),_arc(0,0,.3,0,360,12)],
 'seta':[[(-.7,.75),(.05,0),(-.7,-.75)],[(-.05,.75),(.7,0),(-.05,-.75)]],
 'gota':[[(0,.92)]+_arc(0,-.28,.6,35,-215,16)+[(0,.92)]],
 'fogo':[[(0,.95),(-.18,.45),(-.55,.1)]+_arc(0,-.32,.6,160,380,14)+[(.42,.35),(.24,.18),(0,.95)],[(0,.15),(-.22,-.35)]+_arc(0,-.5,.24,170,370,8)+[(0,.15)]],
 'estrela':[[(math.cos(math.pi/2+i*math.pi/5)*(.95 if i%2==0 else .42),math.sin(math.pi/2+i*math.pi/5)*(.95 if i%2==0 else .42)) for i in range(11)]],
 'floco':[[(.9*math.cos(a),.9*math.sin(a)),(-.9*math.cos(a),-.9*math.sin(a))] for a in(math.pi/2,math.pi/6,-math.pi/6)],
 'folha':[[(-.7,-.7)]+[(-.72,0),(-.35,.6),(.8,.8),(.6,-.35),(0,-.72),(-.7,-.7)],[(-.9,-.9),(.4,.4)]],
}
def icon(k,name,size,c,col,rad=.1,M=None,n=5,**kw):
    """size = meia altura; c = centro; de pe e virado para -Y, como o text do kitlib."""
    for l in ICON[name]:
        if len(l)>1:k.tube([(c[0]+x*size,c[1],c[2]+z*size) for x,z in l],rad,col,n,M=M,**kw)
