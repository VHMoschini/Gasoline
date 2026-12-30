# Desenho 2D so com numpy + Blender (sem Pillow). y cresce para cima, imagens em float 0..1 (linha 0 embaixo).
import os,bpy,numpy as np
def fbm(rng,h,w,fy,fx,o=4):
    r=np.zeros((h,w));a=1
    for k in range(o):
        gy,gx=fy*2**k,fx*2**k;g=rng.random((gy,gx));y=np.arange(h)/h*gy;x=np.arange(w)/w*gx;i=y.astype(int);j=x.astype(int);t=(y-i)[:,None];s=(x-j)[None];t=t*t*(3-2*t);s=s*s*(3-2*s);i1=(i+1)%gy;j1=(j+1)%gx
        r+=a*((g[i][:,j]*(1-s)+g[i][:,j1]*s)*(1-t)+(g[i1][:,j]*(1-s)+g[i1][:,j1]*s)*t);a*=.5
    return (r-r.min())/(r.max()-r.min())
def hx(s):return np.array([int(s[i:i+2],16) for i in(0,2,4)])/255
def over(a,c,m):return a*(1-m[...,None])+np.asarray(c)*m[...,None]
def ss(a,b,x):t=np.clip((x-a)/(b-a),0,1);return t*t*(3-2*t)
def poly(img,p,c,wrap=False):
    """Poligono convexo com borda suave (pixels)."""
    h,w=img.shape[:2];p=np.array(p,float);A=sum(p[i][0]*p[(i+1)%len(p)][1]-p[(i+1)%len(p)][0]*p[i][1] for i in range(len(p)))
    if A<0:p=p[::-1]
    x0,y0=np.floor(p.min(0)-1).astype(int);x1,y1=np.ceil(p.max(0)+1).astype(int);xs=np.arange(x0,x1+1);ys=np.arange(y0,y1+1)
    if not wrap:xs=xs[(xs>=0)&(xs<w)];ys=ys[(ys>=0)&(ys<h)]
    if len(xs)==0 or len(ys)==0:return
    X,Y=np.meshgrid(xs+.5,ys+.5);d=np.full(X.shape,9e9)
    for i in range(len(p)):
        a=p[i];e=p[(i+1)%len(p)]-a;l=np.hypot(*e)
        if l<1e-6:continue
        d=np.minimum(d,(e[0]*(Y-a[1])-e[1]*(X-a[0]))/l)
    m=np.clip(d+.5,0,1)[...,None];I=np.ix_(ys%h,xs%w);img[I]=img[I]*(1-m)+np.asarray(c)*m
def ellipse(img,cx,cy,rx,ry,c,rot=0,wrap=False):
    q=np.arange(0,2*np.pi,.22);x=rx*np.cos(q);y=ry*np.sin(q);poly(img,np.stack([cx+x*np.cos(rot)-y*np.sin(rot),cy+x*np.sin(rot)+y*np.cos(rot)],1),c,wrap)
def text(img,s,cx,cy,h,c,font='ariblk.ttf',rot90=False):
    """Texto centrado; h = altura da maiuscula em pixels. rot90 = transposto: topo da letra para +x, leitura para +y (muro visto da esquerda)."""
    cu=bpy.data.curves.new('t','FONT');cu.body=s;cu.font=bpy.data.fonts.load('C:/Windows/Fonts/'+font if os.path.exists('C:/Windows/Fonts/'+font) else '/System/Library/Fonts/Supplemental/Arial Black.ttf',check_existing=True);cu.size=1;cu.align_x='CENTER';cu.resolution_u=4
    o=bpy.data.objects.new('t',cu);bpy.context.scene.collection.objects.link(o);g=bpy.context.evaluated_depsgraph_get();me=o.evaluated_get(g).to_mesh()
    v=np.array([q.co[:2] for q in me.vertices]);k=h/.72;v=(v-np.array([(v[:,0].max()+v[:,0].min())/2,.36]))*k
    if rot90:v=np.stack([v[:,1],v[:,0]],1)
    v+=np.array([cx,cy]);H,W=img.shape[:2];m=np.zeros((H,W,1));me.calc_loop_triangles()
    for t in me.loop_triangles:
        T=np.zeros((H,W,1));P=v[list(t.vertices)];x0,y0=np.maximum(0,np.floor(P.min(0)-1)).astype(int);x1,y1=np.ceil(P.max(0)+1).astype(int);x1=min(x1,W);y1=min(y1,H)
        if x1<=x0 or y1<=y0:continue
        sub=np.zeros((y1-y0,x1-x0,1));e=P.mean(0);poly(sub,(P-[x0,y0]-(e-[x0,y0]))*(1+.6/max(1.,np.ptp(P,0).max()))+(e-[x0,y0]),[1.]);m[y0:y1,x0:x1]=np.maximum(m[y0:y1,x0:x1],sub)
    m=np.clip(m*1.7,0,1);img[:]=img*(1-m)+np.asarray(c)*m;bpy.data.objects.remove(o)
def save(path,a):
    h,w=a.shape[:2];b=bpy.data.images.new('t',w,h,alpha=a.shape[2]==4);px=np.ones((h,w,4),np.float32);px[...,:a.shape[2]]=np.clip(a,0,1);b.pixels.foreach_set(px.ravel());b.filepath_raw=path;b.file_format='PNG';b.save()
