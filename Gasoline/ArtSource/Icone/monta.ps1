# junta fundo e frente no icone quadrado e faz uma folha de conferencia nos tamanhos do celular
param([string]$d)
Add-Type -A System.Drawing
$b=New-Object Drawing.Bitmap "$d\icone_fundo.png";$f=New-Object Drawing.Bitmap "$d\icone_frente.png";$n=$b.Width;$m=[int]($n/6);$k=$n-2*$m
function Gfx($i){$g=[Drawing.Graphics]::FromImage($i);$g.InterpolationMode='HighQualityBicubic';$g.PixelOffsetMode='HighQuality';$g.SmoothingMode='AntiAlias';$g}
$full=New-Object Drawing.Bitmap $n,$n;$g=Gfx $full;$r=New-Object Drawing.Rectangle 0,0,$n,$n;$g.Clear([Drawing.Color]::Black);$g.DrawImage($b,$r);$g.DrawImage($f,$r);$g.Dispose()
$ic=New-Object Drawing.Bitmap $k,$k;$g=Gfx $ic;$g.DrawImage($full,(New-Object Drawing.Rectangle 0,0,$k,$k),$m,$m,$k,$k,'Pixel');$g.Dispose();$ic.Save("$d\icone.png")
$w=New-Object Drawing.Bitmap 1100,560;$g=Gfx $w;$g.Clear([Drawing.Color]::FromArgb(120,120,120));$g.DrawImage($full,0,0,560,560);$y=8
foreach($s in 256,128,72,48){$sm=New-Object Drawing.Bitmap $s,$s;$h=Gfx $sm;$h.DrawImage($ic,0,0,$s,$s);$h.Dispose()
 foreach($x in 0,1){$p=New-Object Drawing.Drawing2D.GraphicsPath;$X0=570+$x*($s+8);if($x -eq 0){$p.AddEllipse($X0,$y,$s,$s)}else{$q=$s*0.4;$p.AddArc($X0,$y,$q,$q,180,90);$p.AddArc($X0+$s-$q,$y,$q,$q,270,90);$p.AddArc($X0+$s-$q,$y+$s-$q,$q,$q,0,90);$p.AddArc($X0,$y+$s-$q,$q,$q,90,90)}
 $t=New-Object Drawing.TextureBrush $sm;$t.TranslateTransform($X0,$y);$g.FillPath($t,$p)};$y+=$s+8}
$g.Dispose();$w.Save("$d\folha.png");$b.Dispose();$f.Dispose()
