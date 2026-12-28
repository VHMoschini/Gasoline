# junta varias imagens numa folha: juntar.ps1 saida colunas largura altura img...
param([string]$out,[int]$cols,[int]$w,[int]$h,[string]$list)
Add-Type -A System.Drawing
$f=$list -split ','
$b=New-Object Drawing.Bitmap ($cols*$w),([int][math]::Ceiling($f.Count/$cols)*$h);$g=[Drawing.Graphics]::FromImage($b);$g.InterpolationMode='HighQualityBicubic';$i=0
foreach($x in $f){$m=[Drawing.Image]::FromFile((Resolve-Path $x));$g.DrawImage($m,($i%$cols)*$w,[int][math]::Floor($i/$cols)*$h,$w,$h);$m.Dispose();$i++}
$b.Save((Join-Path (Get-Location) $out))
