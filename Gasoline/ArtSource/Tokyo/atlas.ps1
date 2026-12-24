$src = @'
using System; using System.Drawing; using System.Drawing.Drawing2D; using System.Drawing.Imaging; using System.Drawing.Text;
public static class Atlas {
 static Graphics g; static Random r=new Random(77);
 static Color C(int a,int b,int c){return Color.FromArgb(255,Math.Min(255,Math.Max(0,a)),Math.Min(255,Math.Max(0,b)),Math.Min(255,Math.Max(0,c)));}
 static void R(Color c,float x,float y,float w,float h){using(var b=new SolidBrush(c))g.FillRectangle(b,x,y,w,h);}
 static readonly Color[] neon={C(255,45,120),C(30,225,255),C(255,185,40),C(255,60,50),C(190,80,255),C(70,255,150),C(255,255,245),C(60,120,255)};
 // parede com janelas 4x4 (cada peca = 8 m x 8 m)
 static void Facade(int x,int y,int kind){
  Color[] wall={C(46,48,66),C(62,52,60),C(38,50,62),C(70,62,58),C(34,34,48),C(56,58,72),C(74,54,48),C(42,42,54)};
  Color w=wall[kind%8]; R(w,x,y,256,256);
  bool strips=kind%8==2||kind%8==4; int n=kind%8==5?5:4; float cw=256f/n;
  for(int fy=0;fy<4;fy++){
   R(C(w.R-14,w.G-14,w.B-12),x,y+fy*64+56,256,8); R(C(w.R+16,w.G+16,w.B+20),x,y+fy*64+54,256,2);
   bool floorLit=r.NextDouble()<(kind>=8?.75:.45);
   for(int i=0;i<n;i++){
    bool lit=strips?floorLit&&r.NextDouble()<.9:r.NextDouble()<(kind>=8?.62:.4);
    Color[] on={C(255,214,140),C(255,232,180),C(200,232,255),C(255,196,110),C(255,150,190)};
    Color c=lit?on[r.Next(kind>=8?5:4)]:C(20+r.Next(10),26+r.Next(12),44+r.Next(16));
    float m=strips?2:cw*.16f; float wx=x+i*cw+m, wy=y+fy*64+12, ww=cw-2*m, wh=38;
    R(C(w.R-20,w.G-20,w.B-20),wx-2,wy-2,ww+4,wh+4);
    using(var lg=new LinearGradientBrush(new RectangleF(wx,wy-1,ww,wh+2),c,C((int)(c.R*.72),(int)(c.G*.66),(int)(c.B*.66)),90f))g.FillRectangle(lg,wx,wy,ww,wh);
    if(lit&&r.NextDouble()<.4)R(C((int)(c.R*.55),(int)(c.G*.5),(int)(c.B*.5)),wx,wy,ww*(.25f+.3f*(float)r.NextDouble()),wh);
    if(!strips)R(C(w.R-20,w.G-20,w.B-20),wx+ww/2-1,wy,2,wh);
    if(!lit&&r.NextDouble()<.35)R(C(110,114,122),wx+2,wy+wh-12,15,10);
   }}
 }
 static void Glow(string s,Font f,RectangleF q,Color c,StringFormat sf){
  using(var p=new GraphicsPath()){p.AddString(s,f.FontFamily,(int)f.Style,f.Size,q,sf);
   for(int k=5;k>0;k--)using(var pen=new Pen(Color.FromArgb(26,c),k*4)){pen.LineJoin=LineJoin.Round;g.DrawPath(pen,p);}
   using(var pen=new Pen(c,5)){pen.LineJoin=LineJoin.Round;g.DrawPath(pen,p);}
   using(var b=new SolidBrush(C(255,255,250)))g.FillPath(b,p);}
 }
 static void Center(string s,string fam,float size,RectangleF q,Color c,bool solid){ if(fam=="Yu Gothic")q.Y+=size*.13f;
  using(var f=new Font(fam,size,FontStyle.Bold,GraphicsUnit.Pixel)){var sf=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap|StringFormatFlags.NoClip};
   if(solid)using(var b=new SolidBrush(c))g.DrawString(s,f,b,q,sf);else Glow(s,f,q,c,sf);}
 }
 static void VSign(int x,int y,string s,int style){
  Color c=style%8==6?C(255,110,50):neon[style%8]; bool inv=style%3==1; R(inv?c:C(16,12,26),x,y,128,512);
  using(var p=new Pen(inv?C(255,255,240):c,8))g.DrawRectangle(p,x+9,y+9,110,494);
  float step=470f/s.Length; float sz=Math.Min(96,step*.86f);
  for(int i=0;i<s.Length;i++){ string ch=s[i]=='ー'?"｜":s[i].ToString();
   Center(ch,"Yu Gothic",sz,new RectangleF(x-20,y+24+i*step,168,step),inv?C(255,255,250):c,inv);}
 }
 static void HSign(int x,int y,string s,int style){
  Color c=style%8==6?C(255,110,50):neon[style%8]; bool inv=style%2==1; R(inv?c:C(16,12,26),x,y,512,128);
  using(var p=new Pen(inv?C(255,255,240):c,7))g.DrawRectangle(p,x+8,y+8,496,112);
  bool lat=s[0]<256; Center(s,lat?"Impact":"Yu Gothic",Math.Min(84,440f/s.Length*(lat?1.7f:1f)),new RectangleF(x,y+4,512,128),inv?C(255,255,250):c,inv);
 }
 static void Shop(int x,int y,int k,string s){
  R(C(30,26,38),x,y,256,256); Color c=k==6?C(255,60,50):neon[k%8]; R(c,x+4,y+20,248,62); Center(s,"Yu Gothic",44,new RectangleF(x,y+22,256,62),C(255,255,250),true);
  R(C(255,226,160),x+10,y+98,236,150);
  for(int i=0;i<9;i++){Color q=neon[r.Next(8)];R(C((int)(q.R*.8),(int)(q.G*.7),(int)(q.B*.7)),x+16+i*26,y+128+r.Next(20),16,60);}
  R(C(120,80,50),x+10,y+200,236,48);
  if(k%2==0)for(int i=0;i<6;i++)R(i%2==0?c:C(245,240,230),x+10+i*39.4f,y+92,39.4f,30);
  for(int i=0;i<4;i++)R(C(40,34,46),x+8+i*78,y+88,6,168);
 }
 public static void Make(string path){
  var bmp=new Bitmap(2048,2048,PixelFormat.Format32bppArgb); g=Graphics.FromImage(bmp);
  g.SmoothingMode=SmoothingMode.AntiAlias; g.TextRenderingHint=TextRenderingHint.AntiAlias; g.Clear(C(20,18,28));
  for(int i=0;i<16;i++)Facade(i%8*256,i/8*256,i);
  string[] sh={"ラーメン","コンビニ","居酒屋","ゲーム","くすり","カラオケ","寿司","喫茶店"}; for(int i=0;i<8;i++)Shop(i*256,512,i,sh[i]);
  string[] vs={"ラーメン","カラオケ","居酒屋","ホテル","焼肉","寿司","電気街","酒場","パチンコ","喫茶","麻雀","駐車場","横丁","夜遊び","ドリフト","東京"};
  for(int i=0;i<16;i++)VSign(i*128,768,vs[i],i);
  string[] hs={"DRIFT","東京横丁","GASOLINE","深夜営業","TURBO","峠最速","NITRO","二十四時間"}; for(int i=0;i<8;i++)HSign(i%4*512,1280+i/4*128,hs[i],i+1);
  // telao A
  using(var lg=new LinearGradientBrush(new Rectangle(0,1536,512,512),C(255,30,120),C(60,20,160),60f))g.FillRectangle(lg,0,1536,512,512);
  using(var b=new SolidBrush(C(255,190,40)))g.FillEllipse(b,120,1600,272,272);
  for(int i=0;i<6;i++)R(C(200,25,130),100,1760+i*20,312,6+i*2);
  Center("ドリフト","Yu Gothic",112,new RectangleF(0,1850,512,120),C(30,225,255),false); Center("GASOLINE","Impact",58,new RectangleF(0,1960,512,70),C(255,255,250),true);
  // telao B
  using(var lg=new LinearGradientBrush(new Rectangle(512,1536,512,512),C(10,30,90),C(0,170,220),90f))g.FillRectangle(lg,512,1536,512,512);
  for(int i=0;i<14;i++)using(var p=new Pen(Color.FromArgb(150,255,255,255),3))g.DrawLine(p,512+r.Next(512),1536,512+r.Next(512),2048);
  Center("峠","Yu Gothic",300,new RectangleF(512,1540,512,380),C(255,45,120),false); Center("TOUGE NIGHT","Impact",72,new RectangleF(512,1920,512,110),C(255,255,250),true);
  // bloco 1024..2048 x 1536..2048: celulas de 128 (8 x 4)
  Color[] solid={C(58,58,68),C(36,36,46),C(24,22,32),C(82,84,92), C(120,26,24),C(70,16,18),C(30,56,38),C(74,62,50)};
  for(int i=0;i<8;i++){int x=1024+i*128;R(solid[i],x,1536,128,128);for(int k=0;k<260;k++){int d=r.Next(-7,8);R(C(solid[i].R+d,solid[i].G+d,solid[i].B+d),x+r.Next(125),1536+r.Next(125),3,3);}}
  for(int i=0;i<8;i++)R(neon[i],1024+i*128,1664,128,128);
  // seta (chevron), faixa de perigo, calcada, xadrez, maquina de bebida, lanterna, cone de luz, placa azul
  int Y=1792; R(C(14,14,20),1024,Y,128,128); using(var p=new Pen(C(255,60,50),24)){p.LineJoin=LineJoin.Miter;g.DrawLines(p,new[]{new Point(1064,Y+14),new Point(1110,Y+64),new Point(1064,Y+114)});}
  R(C(235,180,30),1152,Y,128,128); g.SetClip(new Rectangle(1152,Y,128,128)); for(int i=-2;i<4;i++)using(var b=new SolidBrush(C(20,20,24)))g.FillPolygon(b,new[]{new Point(1152+i*64,Y+128),new Point(1184+i*64,Y+128),new Point(1312+i*64,Y),new Point(1280+i*64,Y)}); g.ResetClip();
  R(C(76,76,86),1280,Y,128,128); for(int i=0;i<4;i++){R(C(56,56,66),1280+i*32,Y,2,128);R(C(56,56,66),1280,Y+i*32,128,2);} 
  for(int i=0;i<4;i++)for(int j=0;j<4;j++)R((i+j)%2==0?C(250,250,250):C(18,18,22),1408+i*32,Y+j*32,32,32);
  R(C(210,40,40),1536,Y,128,128);R(C(235,245,255),1544,Y+8,112,62);for(int i=0;i<12;i++)R(neon[r.Next(8)],1550+i%6*18,Y+14+i/6*28,12,22);R(C(255,255,250),1552,Y+76,70,8);R(C(30,20,24),1552,Y+96,96,20);
  R(C(255,90,40),1664,Y,128,128);R(C(60,16,14),1664,Y,128,12);R(C(60,16,14),1664,Y+116,128,12);Center("祭","Yu Gothic",84,new RectangleF(1664,Y+4,128,128),C(255,245,220),true);
  R(C(16,60,150),1792,Y,256,128);using(var p=new Pen(C(235,240,250),5))g.DrawRectangle(p,1799,Y+7,242,114);Center("首都高 ↑","Yu Gothic",40,new RectangleF(1792,Y+14,256,56),C(250,250,250),true);Center("DRIFT  1.5 km","Arial",28,new RectangleF(1792,Y+62,256,50),C(250,250,250),true);
  // folhagem, pedra, vermelho torii, madeira...
  Color[] s2={C(28,46,36),C(52,50,56),C(170,40,28),C(64,44,34),C(210,120,160),C(120,120,130),C(18,16,24),C(48,36,60)};
  for(int i=0;i<8;i++){int x=1024+i*128;R(s2[i],x,1920,128,128);for(int k=0;k<400;k++){int d=r.Next(-14,15);R(C(s2[i].R+d,s2[i].G+d,s2[i].B+d),x+r.Next(123),1920+r.Next(123),5,5);}}
  g.Dispose();
  var bd=bmp.LockBits(new Rectangle(0,0,2048,2048),ImageLockMode.ReadWrite,PixelFormat.Format32bppArgb); byte[] d2=new byte[2048*2048*4]; System.Runtime.InteropServices.Marshal.Copy(bd.Scan0,d2,0,d2.Length);
  for(int i=0;i<d2.Length;i+=4){int px=(i/4)%2048,py=(i/4)/2048; float m=Math.Max(d2[i],Math.Max(d2[i+1],d2[i+2]))/255f; float e=(m-.42f)/.35f;
   if(py>=1536&&py<1664&&px>=1024)e=0; if(py>=1920&&px>=1024)e=0; if(py>=1792&&py<1920&&px>=1152&&px<1536)e*=.35f;
   d2[i+3]=(byte)(Math.Max(0,Math.Min(1,e))*254+1);}
  System.Runtime.InteropServices.Marshal.Copy(d2,0,bd.Scan0,d2.Length); bmp.UnlockBits(bd); bmp.Save(path,ImageFormat.Png);
 }}
'@
Add-Type -TypeDefinition $src -ReferencedAssemblies System.Drawing
[Atlas]::Make($args[0])
