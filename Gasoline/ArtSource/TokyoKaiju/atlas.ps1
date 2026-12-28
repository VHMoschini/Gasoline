param([string]$out)
Add-Type -AssemblyName System.Drawing
$src=@'
using System; using System.Drawing; using System.Drawing.Drawing2D; using System.Drawing.Imaging;
public static class KJ {
 static Graphics g; static Color C(int a,int b,int c){return Color.FromArgb(255,a,b,c);}
 static void R(Color c,float x,float y,float w,float h){using(var b=new SolidBrush(c))g.FillRectangle(b,x,y,w,h);}
 static void T(string s,string fam,float size,float x,float y,float w,float h,Color c){using(var f=new Font(fam,size,FontStyle.Bold,GraphicsUnit.Pixel))using(var b=new SolidBrush(c)){var sf=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap|StringFormatFlags.NoClip,Trimming=StringTrimming.None};g.DrawString(s,f,b,new RectangleF(x,y+(fam=="Yu Gothic"?size*.12f:0),w,h),sf);}}
 static void Stripes(int x,int y,int w,int h,int step){var st=g.Save();g.SetClip(new Rectangle(x,y,w,h));R(C(20,18,22),x,y,w,h);using(var b=new SolidBrush(C(255,190,30)))for(int i=-h;i<w+h;i+=step*2)g.FillPolygon(b,new[]{new Point(x+i,y+h),new Point(x+i+step,y+h),new Point(x+i+step+h,y),new Point(x+i+h,y)});g.Restore(st);}
 static void Floor(int x,int y,string s,string sub,Color c){R(C(14,12,24),x,y,256,256);using(var p=new Pen(c,10))g.DrawRectangle(p,x+10,y+10,236,236);T(s,"Impact",150,x,y-10,256,220,C(255,255,250));T(sub,"Yu Gothic",40,x,y+178,256,60,c);}
 public static void Make(string path){
  var bmp=new Bitmap(1024,1024,PixelFormat.Format32bppArgb);g=Graphics.FromImage(bmp);g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;g.Clear(C(20,20,28));
  Color[] a={C(255,255,255),C(16,14,22),C(120,118,130),C(58,56,72),C(255,120,30),C(210,40,40),C(250,238,205),C(90,150,215)};
  Color[] n={C(255,60,150),C(40,230,255),C(255,190,50),C(255,60,45),C(190,90,255),C(80,255,150),C(255,252,240),C(70,130,255)};
  for(int i=0;i<8;i++){R(a[i],i*128,0,128,128);R(n[i],i*128,128,128,128);}
  R(C(20,70,220),0,256,256,256);using(var p=new Pen(C(255,255,255),12))g.DrawRectangle(p,14,268,228,228);T("P","Arial Black",170,0,240,256,220,C(255,255,255));T("駐車場","Yu Gothic",46,0,434,256,60,C(255,255,255));
  Floor(256,256,"1F","ドリフト可",n[1]);Floor(512,256,"2F","ドリフト可",n[0]);Floor(768,256,"RF","屋上",n[2]);
  // cartaz do kaiju
  using(var lg=new LinearGradientBrush(new Rectangle(0,512,512,256),C(255,70,60),C(255,190,50),90f))g.FillRectangle(lg,0,512,512,256);
  using(var b=new SolidBrush(C(40,20,50))){g.FillEllipse(b,30,560,170,170);g.FillEllipse(b,14,680,200,120);g.FillPolygon(b,new[]{new Point(52,585),new Point(50,530),new Point(90,562)});g.FillPolygon(b,new[]{new Point(178,585),new Point(182,530),new Point(140,562)});}
  R(C(20,20,28),0,768,512,40);
  using(var b=new SolidBrush(C(255,255,240))){g.FillEllipse(b,62,605,44,44);g.FillEllipse(b,124,605,44,44);for(int i=0;i<5;i++)g.FillPolygon(b,new[]{new Point(66+i*20,700),new Point(86+i*20,700),new Point(76+i*20,678)});}
  using(var b=new SolidBrush(C(20,10,20))){g.FillEllipse(b,80,618,18,22);g.FillEllipse(b,132,618,18,22);}
  T("怪獣注意","Yu Gothic",66,195,520,316,110,C(255,255,250));T("KAIJU!","Impact",92,205,630,300,120,C(40,20,50));
  // tapume de obra
  R(C(235,232,225),512,512,512,256);Stripes(512,512,512,46,34);Stripes(512,722,512,46,34);T("工事中","Yu Gothic",96,512,560,512,100,C(200,30,30));T("立入禁止  KEEP OUT","Yu Gothic",36,512,662,512,50,C(40,36,46));
  // trem
  R(C(222,226,230),0,768,512,128);R(C(110,205,60),0,850,512,20);for(int i=0;i<4;i++){R(C(30,40,60),12+i*128,788,46,52);R(C(255,226,150),16+i*128,792,38,44);R(C(170,176,184),70+i*128,784,50,104);R(C(255,226,150),76+i*128,792,17,44);R(C(255,226,150),97+i*128,792,17,44);}
  Stripes(512,768,128,128,24);
  R(C(14,12,24),640,768,128,128);using(var p=new Pen(n[2],20)){p.LineJoin=LineJoin.Miter;g.DrawLines(p,new[]{new Point(662,840),new Point(704,796),new Point(746,840)});g.DrawLines(p,new[]{new Point(662,882),new Point(704,838),new Point(746,882)});}
  for(int i=0;i<4;i++)for(int j=0;j<4;j++)R((i+j)%2==0?C(245,245,240):C(18,18,22),768+i*32,768+j*32,32,32);
  R(C(10,30,16),896,768,128,128);T("空","Yu Gothic",92,896,768,128,128,n[5]);
  // olho
  R(C(255,252,235),0,896,128,128);using(var b=new SolidBrush(n[2]))g.FillEllipse(b,16,912,96,96);using(var b=new SolidBrush(C(14,10,20)))g.FillEllipse(b,36,926,56,68);using(var b=new SolidBrush(C(255,255,255)))g.FillEllipse(b,44,930,22,22);
  g.Dispose();
  // alfa = neon: linhas de brilho proprio
  for(int y=0;y<1024;y++)for(int x=0;x<1024;x++){Color c=bmp.GetPixel(x,y);int m=0;int l=Math.Max(c.R,Math.Max(c.G,c.B));
   if(y>=128&&y<512)m=l>70?255:l*2;else if(y>=512&&y<768&&x<512)m=110;else if(y>=768&&y<896){if(x<512)m=(c.R>240&&c.B<170)?230:0;else if(x>=640&&x<768||x>=896)m=l>70?255:l;}else if(y>=896&&x<128)m=150;
   bmp.SetPixel(x,y,Color.FromArgb(m,c));}
  bmp.Save(path,ImageFormat.Png);}
}
'@
Add-Type -TypeDefinition $src -ReferencedAssemblies System.Drawing
[KJ]::Make($out)
