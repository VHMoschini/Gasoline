"""Traçado do Mapa 6 (Kaiju). Gera os pontos do BlueprintKaiju, confere vãos entre andares e desenha planta.svg.
Uso: python track.py > pontos.txt"""
import math,sys
P=[];M={}
x,z,h,s=-60.0,0.0,0.0,0.0
def put(d,tag):
    global s;s+=d;P.append([x,z,s,tag])
def st(L,tag):
    global x,z
    n=max(1,round(L/17))
    for i in range(n):x+=L/n*math.cos(h);z+=L/n*math.sin(h);put(L/n,tag)
def arc(R,deg,tag):            # deg > 0 = esquerda
    global x,z,h
    n=max(2,round(abs(math.radians(deg))*R/14));d=math.radians(deg)/n;c=2*R*math.sin(abs(d)/2)
    for i in range(n):x+=c*math.cos(h+d/2);z+=c*math.sin(h+d/2);h+=d;put(R*abs(d),tag)
def mk(k):M[k]=s
P.append([x,z,0,'largada'])
st(230,'avenida');arc(40,90,'esquina');st(70,'entrada');st(46,'terreo')
for f in '12':
    arc(28,180,'curva norte '+f);mk('r'+f);st(46,'rampa '+f);arc(28,180,'curva sul '+f);st(46,'andar '+f)
st(20,'telhado');arc(40,-90,'baia');st(40,'baia');mk('d0');arc(42,180,'retorno');st(40,'retorno');arc(40,-90,'retorno');mk('d1')
st(80,'pouso');arc(60,90,'ponte');st(60,'ponte');mk('e0');st(60,'ponte');arc(55,90,'descida');mk('e1');st(80,'descida')
arc(40,-90,'descida');st(45,'descida');arc(40,90,'descida');st(35,'ess');arc(50,45,'ess');arc(50,-90,'ess');arc(50,45,'ess');st(z-40,'ess');mk('f1')
arc(40,90,'ultima');st(-60-x,'chegada')
print('fim',round(x,1),round(z,1),round(math.degrees(h)),'volta',round(s),file=sys.stderr)
P.pop()
def ss(a,b,v):
    u=max(0,min(1,(v-a)/(b-a)));return u*u*(3-2*u)
C=28*math.pi
def Y(v):
    y=7*sum(ss(M['r'+f]-15,M['r'+f]+46+C*.5,v) for f in '12')
    y-=5*ss(M['d0'],M['d1'],v);y-=4*ss(M['e0'],M['e1'],v);y-=5*ss(M['e1']+40,M['f1'],v);return y
for p in P:p.append(Y(p[2]))
if __name__=='__main__':
    last=None
    for p in P:
        if p[3]!=last:print('                //',p[3]);last=p[3]
        print('                new Vector3(%7.1ff,%6.2ff,%7.1ff),'%(p[0],p[4],p[1]))
    # catmull-rom denso, como o TrackSpline
    D=[];n=len(P)
    for i in range(n):
        q=[P[(i+k)%n] for k in(-1,0,1,2)];q=[(a[0],a[4],a[1]) for a in q]
        for k in range(6):
            t=k/6;D.append(tuple(.5*(2*b+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t**3) for a,b,c,d in zip(*q)))
    L=[0]
    for i in range(1,len(D)):L.append(L[-1]+math.dist(D[i],D[i-1]))
    T=L[-1]+math.dist(D[-1],D[0]);bad=[];mn=99
    for i in range(len(D)):                      # cada ponto da largura contra o eixo dos outros trechos
        a,b=D[i],D[(i+1)%len(D)];l=math.hypot(b[0]-a[0],b[2]-a[2]);nx,nz=-(b[2]-a[2])/l,(b[0]-a[0])/l
        for w in(-13.5,-7,0,7,13.5):
            q=(a[0]+nx*w,a[2]+nz*w);best={}
            for j in range(len(D)):
                g=abs(L[i]-L[j]);g=min(g,T-g)
                if g<60:continue
                dh=math.hypot(q[0]-D[j][0],q[1]-D[j][2])
                if dh<13.6:
                    k=int(L[j]//120)
                    if k not in best or dh<best[k][0]:best[k]=(dh,abs(a[1]-D[j][1]),j)
            for dh,dy,j in best.values():
                mn=min(mn,dy)
                if dy<5.9:bad.append((round(dy,1),[round(c) for c in a],[round(c) for c in D[j]]))
    sl=max((abs(D[i+1][1]-D[i][1])/math.dist(D[i],D[i+1]),i) for i in range(len(D)-1))
    print('comprimento',round(T),'menor vao',round(mn,2),'conflitos',len(bad),bad[:6],'rampa max %.1f%%'%(sl[0]*100),D[sl[1]],file=sys.stderr)
    det=[(210,385),(205,405),(191,425),(170,437),(145,440),(95,440),(45,440),(15,432),(-10,412),(-22,385)]
    col=lambda y:'hsl(%d,90%%,60%%)'%(190+y*9)
    o=['<svg xmlns="http://www.w3.org/2000/svg" viewBox="-230 -540 640 610" font-family="Arial" font-size="13"><rect x="-230" y="-540" width="640" height="610" fill="#171226"/>',
       '<rect x="10" y="-462" width="182" height="250" rx="18" fill="#12375c"/><rect x="138" y="-200" width="88" height="134" fill="#3a3358"/>']
    pl=lambda q,c,w,e='':'<polyline points="%s" fill="none" stroke="%s" stroke-width="%s" %s/>'%(' '.join('%.1f,%.1f'%(a,-b) for a,b in q),c,w,e)
    o.append(pl(det,'#39ff9a',9,'stroke-dasharray="7 5"'))
    G=[list(range(i,min(i+13,len(D)+1))) for i in range(0,len(D),12)]
    for g in sorted(G,key=lambda g:sum(D[i%len(D)][1] for i in g)/len(g)):
        q=[(D[i%len(D)][0],D[i%len(D)][2]) for i in g];o.append(pl(q,'#0d0a18',25));o.append(pl(q,col(D[g[0]%len(D)][1]),19))
    o.append(pl([(210,184),(210,350)],'#ffd21f',5,'stroke-dasharray="10 6"'))
    for tx,ty,t,c in[(20,28,'AVENIDA / LARGADA','#fff'),(100,-130,'GARAGEM','#fff'),(100,-115,'2 andares','#fff'),(222,-255,'ATALHO SECRETO','#ffd21f'),(222,-240,'salto do telhado','#ffd21f'),(45,-500,'PONTE (o Kaiju quebra)','#fff'),(35,-412,'rota entre as pernas','#39ff9a'),(60,-330,'KAIJU NA BAIA','#ff5aa8'),(-215,-240,'DESCIDA','#fff')]:
        o.append('<text x="%d" y="%d" fill="%s" stroke="#000" stroke-width="3" paint-order="stroke" font-weight="bold">%s</text>'%(tx,ty,c,t))
    o.append('<circle cx="110" cy="-300" r="17" fill="#ff5aa8"/></svg>')
    open('planta.svg','w',encoding='utf8').write('\n'.join(o))
