# Placa de aviso (NV_Placa.png): losango amarelo com a capivara, desenhada a partir da malha do kit. Uso: python3 placa.py <capivara_lado.json> <saida.png>
import sys,json
from PIL import Image,ImageDraw
T=json.load(open(sys.argv[1]));S=2048;im=Image.new('RGBA',(S,S),(0,0,0,0))
def los(r,c,q):
    m=Image.new('L',(S,S),0);d=ImageDraw.Draw(m);d.rounded_rectangle((S/2-r,S/2-r,S/2+r,S/2+r),q,fill=255);m=m.rotate(45,resample=Image.BICUBIC);im.paste(Image.new('RGBA',(S,S),c),(0,0),m)
los(700,(38,30,26,255),130);los(676,(255,196,33,255),112);los(626,(38,30,26,255),84);los(592,(255,196,33,255),66)
ys=[p[0] for t in T for p in t];zs=[p[1] for t in T for p in t];k=900/(max(ys)-min(ys));cx=(max(ys)+min(ys))/2;cz=(max(zs)+min(zs))/2
d=ImageDraw.Draw(im);f=lambda p:(S/2+(p[0]-cx)*k,S/2-60-(p[1]-cz)*k)
for t in T:d.polygon([f(p) for p in t],fill=(38,30,26,255))
for i in range(5):x=S/2-420+i*190;d.rounded_rectangle((x,S/2+330,x+110,S/2+362),12,fill=(38,30,26,255)) if abs(x+55-S/2)<430 else None
im=im.resize((512,512),Image.LANCZOS);im.save(sys.argv[2])
