# Traçados dos 3 mapas de proposta (Avalanche na Serra, Ferro-Velho em 8, Cozinha Gigante).
# python tracks.py <pasta de saída>: confere raio, folga e tempo estimado, desenha a planta (SVG) e escreve os dados em C#.
# x = leste, z = norte, y = altura. Curva positiva = esquerda.
import math,sys,os
STEP=6.
def smooth(u): u=max(0.,min(1.,u)); return u*u*(3-2*u)
def ramp(u,e=.25):
    """Rampa reta com as pontas arredondadas (e = parte de cada ponta): menos íngreme que o smooth."""
    u=max(0.,min(1.,u));k=1/(1-e)
    return k*u*u/(2*e) if u<e else (1-k*(1-u)**2/(2*e) if u>1-e else k*(u-e/2))
def segs(start,heading,L):
    """Trechos ('st',metros) e ('arc',raio,graus)."""
    x,z=start;h=math.radians(heading);P=[(x,z)]
    for q in L:
        if q[0]=='st':
            n=max(1,round(q[1]/STEP))
            for _ in range(n): x+=q[1]/n*math.cos(h);z+=q[1]/n*math.sin(h);P.append((x,z))
        else:
            R=q[1];n=max(2,round(abs(math.radians(q[2]))*R/STEP));e=math.radians(q[2])/n
            for _ in range(n):
                c=2*R*math.sin(abs(e)/2);x+=c*math.cos(h+e/2);z+=c*math.sin(h+e/2);h+=e;P.append((x,z))
    return P
def poly(V,closed=True):
    """Vértices (x,z,raio) com canto arredondado. Fechado: começa no meio do lado que chega ao primeiro vértice."""
    n=len(V);C=[]
    for i,(x,z,r) in enumerate(V):
        if not closed and i in(0,n-1): C.append(((x,z),(x,z),None));continue
        ax,az,_=V[i-1];bx,bz,_=V[(i+1)%n]
        la=math.hypot(x-ax,z-az);lb=math.hypot(bx-x,bz-z);u=((x-ax)/la,(z-az)/la);v=((bx-x)/lb,(bz-z)/lb)
        a=math.atan2(u[0]*v[1]-u[1]*v[0],u[0]*v[0]+u[1]*v[1])
        if abs(a)<.01 or r<=0: C.append(((x,z),(x,z),None));continue
        t=r*math.tan(abs(a)/2)
        C.append(((x-u[0]*t,z-u[1]*t),(x+v[0]*t,z+v[1]*t),(u,a,r,t,la,lb)))
    for i in range(n if closed else n-1):
        j=(i+1)%n;L=math.dist(V[i][:2],V[j][:2]);t=sum(c[2][3] for c in(C[i],C[j]) if c[2])
        if t>L+.01: print('   !! cantos não cabem entre',V[i],V[j],'sobra',round(L-t,1))
    out=[]
    def line(a,b):
        L=math.dist(a,b);k=max(1,round(L/STEP))
        if L<.5: return
        for q in range(k): out.append((a[0]+(b[0]-a[0])*q/k,a[1]+(b[1]-a[1])*q/k))
    def arc(c):
        (x,z),_,q=c
        if not q: return
        u,a,r=q[:3];k=max(2,round(abs(a)*r/STEP));h=math.atan2(u[1],u[0]);e=a/k
        for _ in range(k):
            out.append((x,z));c2=2*r*math.sin(abs(e)/2);x+=c2*math.cos(h+e/2);z+=c2*math.sin(h+e/2);h+=e
    if closed:
        for i in range(n): line(C[i-1][1],C[i][0]);arc(C[i])
    else:
        for i in range(n):
            if i: line(C[i-1][1],C[i][0])
            arc(C[i])
        out.append(V[-1][:2])
    return out
def dist(P,closed):
    s=[0.]
    for i in range(1,len(P)): s.append(s[-1]+math.dist(P[i-1][:2],P[i][:2]))
    return s,s[-1]+(math.dist(P[-1][:2],P[0][:2]) if closed else 0)
def knots(P,s,total,K,closed):
    """Altura por pontos (x,z,y), na ordem do percurso, com transição suave."""
    k=[];last=-1
    for x,z,y in K:
        i=min((i for i in range(len(P)) if i>last),key=lambda i:math.hypot(P[i][0]-x,P[i][1]-z));last=i;k.append((s[i],y))
    if closed: k=[(k[-1][0]-total,k[-1][1])]+k+[(k[0][0]+total,k[0][1])]
    else: k=[(-1,k[0][1])]+k+[(total+1,k[-1][1])]
    Y=[]
    for q in s:
        for (a,ya),(b,yb) in zip(k,k[1:]):
            if a<=q<=b: Y.append(ya+(yb-ya)*ramp((q-a)/max(.01,b-a)));break
    return Y
RT=[0,8,13,20,30,55,90,320,600];ST=[16,20,29,37,44,52,55,58,60]
def vr(r):
    if r>=600: return 60
    for i in range(1,9):
        if r<=RT[i]: return ST[i-1]+(ST[i]-ST[i-1])*(r-RT[i-1])/(RT[i]-RT[i-1])
def radius(P,i,closed,d=2):
    n=len(P)
    if not closed and(i<d or i>=n-d): return 9999
    a,b,c=P[i-d],P[i],P[(i+d)%n];A=abs((b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0]))
    return 9999 if A<.01 else math.dist(a[:2],b[:2])*math.dist(b[:2],c[:2])*math.dist(c[:2],a[:2])/(2*A)
def lap(P,s,total,closed):
    """Tempo de volta estimado: velocidade por raio, freio 24 m/s², aceleração do carro medido."""
    n=len(P);v=[vr(radius(P,i,closed))*.94 for i in range(n)];ds=[(s[(i+1)%n]-s[i])%total for i in range(n)]
    if not closed: v[0]=5
    for _ in range(2 if closed else 1):
        for i in range(n-1 if not closed else n):
            j=(i+1)%n;v[j]=min(v[j],math.sqrt(v[i]**2+2*max(.5,(62-v[i])*.95)*ds[i]))
        for i in range(n-1 if closed else n-2,-1,-1): v[i]=min(v[i],math.sqrt(v[(i+1)%n]**2+48*ds[i]))
    return sum(ds[i]/max(5,(v[i]+v[(i+1)%n])/2) for i in range(n if closed else n-1)),v
def clear(P,Y,s,total,closed,need,skip=None):
    m=None
    for i in range(len(P)):
        for j in range(i+1,len(P)):
            d=s[j]-s[i];d=min(d,total-d) if closed else d
            if d<90 or abs(Y[i]-Y[j])>7: continue
            if skip and skip(P[i]) and skip(P[j]): continue
            e=math.dist(P[i],P[j])
            if m is None or e<m[0]: m=(round(e,1),tuple(map(round,P[i])),tuple(map(round,P[j])))
    return m,('ok' if not m or m[0]>=need else '!! PERTO DEMAIS')
def check(name,P,Y,closed,width,skip=None,sh=2.5):
    s,total=dist(P,closed);t,v=lap(P,s,total,closed);r=[radius(P,i,closed) for i in range(len(P))]
    g=[(Y[(i+1)%len(P)]-Y[i])/max(.1,math.dist(P[i],P[(i+1)%len(P)])) for i in range(len(P) if closed else len(P)-1)]
    drift=sum(1 for q in r if q<70)/len(r)
    print(f'{name}: {total:.0f} m, ~{t:.0f} s, raio mín {min(r):.0f}, em curva de drift {drift:.0%}, rampa {min(g):+.0%}..{max(g):+.0%}, desnível {max(Y)-min(Y):.0f} m, folga {clear(P,Y,s,total,closed,width+2*sh+4,skip)}')
    return s,total,t
def branch(name,V,P,Y,K=None):
    """Rota alternativa aberta: os pontos do meio; as pontas são ligadas ao traçado pelo gerador."""
    B=poly(V,False);s,t=dist(B,False);y=knots(B,s,t,K,False)
    print(f'   rota {name}: {t:.0f} m');return [(x,yy,z) for (x,z),yy in zip(B,y)]
# ------------------------------------------------------------------ mapas
def avalanche():
    L=[('st',170),
       ('arc',90,-45),('arc',70,85),('arc',60,-95),('arc',55,100),('arc',52,-90),('st',70),          # esses do alto
       ('arc',34,150),('st',110),('arc',34,-165),('st',95),('arc',36,160),('st',60),                  # grampos
       ('arc',50,-65),('arc',45,-80),('arc',45,105),('arc',45,-105),('arc',50,100),('st',150),        # pinheiros
       ('arc',85,-95),('arc',40,125),('arc',44,-115),('arc',60,90),('st',60),
       ('arc',34,-120),('st',80),('arc',34,150),('st',40),('arc',48,-100),('arc',42,110),('arc',42,-110),('arc',48,100), # fuga final
       ('arc',70,-70),('arc',90,40),('st',230),('st',130)]
    P=segs((0,0),-90,L);s,total=dist(P,False);fin=total-130
    y=0.;Y=[]
    for i,q in enumerate(s):
        if i:
            g=.02 if q<90 else .02+.07*smooth((q-90)/80)
            g*=1-smooth((q-fin+60)/110)
            y-=g*(q-s[i-1])
        Y.append(y)
    lo=Y[-1];Y=[a-lo for a in Y]
    return P,Y
def junk():
    V=[(105,0,42),(105,95,38),(0,95,38),(0,-90,32),(-115,-90,40),(-115,0,32)]
    P=poly(V);k=min(range(len(P)),key=lambda i:math.hypot(P[i][0]+42,P[i][1]));P=P[k:]+P[:k]
    return P,[0.]*len(P)
KV=[(150,-95,38),(150,95,34),(100,95,0),(62,72,40),(18,72,40),(-20,95,40),(-60,95,28),(-60,-22,30),(-122,-22,30),(-122,52,26),(-178,52,26),(-178,-72,32),(-104,-72,28),(-104,-140,28),(-34,-140,22),(-34,-95,22)]
def kitchen():
    V=[v for v in KV]
    P=poly(V);k=min(range(len(P)),key=lambda i:math.hypot(P[i][0]-34,P[i][1]+95));P=P[k:]+P[:k];s,t=dist(P,True)
    Y=knots(P,s,t,[(60,-95,0),(150,-60,0),(150,62,14),(-60,66,14),(-60,30,11),(-150,52,11),(-178,26,11),(-178,-52,0),(-34,-110,0)],True)
    return P,Y
# ------------------------------------------------------------------ saída
def svg(fn,title,maps):
    W=560;o=[];x0=0;H=620
    for name,sub,P,Y,closed,width,extra in maps:
        X=[p[0] for p in P];Z=[p[1] for p in P];pad=30;k=min((W-60)/(max(X)-min(X)+2*pad),(H-130)/(max(Z)-min(Z)+2*pad))
        f=lambda x,z:(x0+W/2+(x-(max(X)+min(X))/2)*k,110+(H-130)/2-(z-(max(Z)+min(Z))/2)*k)
        o.append(f'<text x="{x0+W/2}" y="44" text-anchor="middle" font-size="26" font-weight="700" fill="#1d2430">{name}</text><text x="{x0+W/2}" y="72" text-anchor="middle" font-size="15" fill="#586274">{sub}</text>')
        n=len(P);o.append(f'<g stroke-linecap="round" fill="none">')
        for i in sorted(range(n if closed else n-1),key=lambda i:Y[i]):
            a=f(*P[i]);b=f(*P[(i+1)%n]);u=(Y[i]-min(Y))/max(1,max(Y)-min(Y));c='#%02x%02x%02x'%tuple(int(p+(q-p)*u) for p,q in zip((58,72,96),(240,120,60)))
            o.append(f'<path d="M{a[0]:.1f} {a[1]:.1f}L{b[0]:.1f} {b[1]:.1f}" stroke="{c}" stroke-width="{width*k:.1f}"/>')
        o.append('</g>')
        for e in extra:
            if e[0]=='path': o.append('<path d="M'+'L'.join('%.1f %.1f'%f(x,z) for x,_,z in e[1])+f'" fill="none" stroke="{e[2]}" stroke-width="{e[3]*k:.1f}" stroke-dasharray="7 5"/>')
            elif e[0]=='dot': a=f(e[1],e[2]);o.append(f'<circle cx="{a[0]:.1f}" cy="{a[1]:.1f}" r="{e[3]*k:.1f}" fill="{e[4]}" fill-opacity=".55" stroke="{e[4]}" stroke-width="2"/>')
            elif e[0]=='txt': a=f(e[1],e[2]);o.append(f'<text x="{a[0]:.1f}" y="{a[1]:.1f}" font-size="14" font-weight="600" fill="#1d2430" stroke="#f4f1ea" stroke-width="4" paint-order="stroke" text-anchor="{e[4] if len(e)>4 else "middle"}">{e[3]}</text>')
        x0+=W
    open(fn,'w',encoding='utf-8').write(f'<svg xmlns="http://www.w3.org/2000/svg" width="{x0}" height="{H}" viewBox="0 0 {x0} {H}" font-family="Segoe UI,Arial"><rect width="100%" height="100%" fill="#f4f1ea"/>'+''.join(o)+'</svg>')
def cs(fn,data):
    o=['using UnityEngine;\n\nnamespace Gasoline.EditorTools\n{\n    /// <summary>Traçados dos mapas de proposta. Gerado por ArtSource/NovosMapas/tracks.py: ajuste lá e gere de novo.</summary>\n    public static class ProposalTrackData\n    {\n']
    for n,p in data:
        o.append(f'        public static readonly Vector3[] {n} =\n        {{\n')
        for i in range(0,len(p),4): o.append('            '+' '.join('new Vector3(%.2ff, %.2ff, %.2ff),'%q for q in p[i:i+4])+'\n')
        o.append('        };\n\n')
    o.append('    }\n}\n');open(fn,'w',encoding='utf-8',newline='\n').write(''.join(o))
if __name__=='__main__':
    out=sys.argv[1];sys.stdout.reconfigure(encoding='utf-8');os.makedirs(out,exist_ok=True)
    A=avalanche();sa,ta,la=check('Avalanche',*A,False,20)
    J=junk();sj,tj,lj=check('Ferro-Velho',*J,True,20,lambda p:math.hypot(*p)<60)
    cr=[round(sj[i]) for i in range(len(J[0])) if math.hypot(*J[0][i])<4];print('   cruzamento em s =',cr)
    K=kitchen();sk,tk,lk=check('Cozinha',*K,True,18)
    pia=branch('pia',[(108,91,0),(84,95,0),(40,97,0),(0,96,0),(-18,95,0)],*K,K=[(108,91,14),(80,95,11),(0,96,11),(-18,95,14)])
    cad=branch('cadeira',[(-148,-72,0),(-104,-73,60),(-34,-93,60),(-14,-95,0)],*K,K=[(-148,-72,0),(-14,-95,0)])
    pra=branch('prateleira',[(-118,95,0),(-150,95,0),(-178,95,26),(-178,20,0)],*K,K=[(-140,95,19),(-178,22,14.2)])
    xyz=lambda M:[(p[0],y,p[1]) for p,y in zip(*M)]
    ball=A[0][24]
    svg(out+'/planta.svg','',[
      ('Avalanche na Serra',f'{ta/1000:.1f} km de descida, sem voltas, ~{la:.0f} s',*A,False,20,[('dot',*ball,26,'#3b8fd6'),('txt',ball[0]+45,ball[1],'bola de neve','start'),('txt',A[0][0][0]+22,A[0][0][1]-6,'largada','start'),('txt',A[0][-20][0]+25,A[0][-20][1],'chegada','start')]),
      ('Ferro-Velho em 8',f'volta de {tj:.0f} m, ~{lj:.0f} s, 5 voltas',*J,True,20,[('dot',0,0,13,'#d63b3b'),('txt',34,-22,'ímã e cruzamento','start'),('txt',-60,18,'largada')]),
      ('Cozinha Gigante',f'volta de {tk:.0f} m, ~{lk:.0f} s, 3 voltas',*K,True,18,[('path',pia,'#2a9fc9',11),('path',cad,'#3a9a57',11),('path',pra,'#a04cc9',11),('dot',-84,95,9,'#d63b3b'),('txt',-92,116,'torradeira'),('txt',50,112,'pia'),('txt',-70,-60,'embaixo da cadeira'),('txt',-128,78,'prateleira'),('txt',34,-116,'largada')])])
    cs(out+'/ProposalTrackData.cs',[('Avalanche',xyz(A)),('Junkyard',xyz(J)),('Kitchen',xyz(K)),('KitchenSink',pia[1:-1]),('KitchenChair',cad[1:-1]),('KitchenShelf',pra)])
