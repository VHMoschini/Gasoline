param([string]$i,[string]$o,[int]$x,[int]$y,[int]$w,[int]$h,[int]$k)
Add-Type -A System.Drawing
$m=[Drawing.Image]::FromFile((Resolve-Path $i));"$($m.Width)x$($m.Height)"
$b=New-Object Drawing.Bitmap ($w*$k),($h*$k);$g=[Drawing.Graphics]::FromImage($b);$g.InterpolationMode='NearestNeighbor'
$g.DrawImage($m,(New-Object Drawing.Rectangle 0,0,($w*$k),($h*$k)),(New-Object Drawing.Rectangle $x,$y,$w,$h),'Pixel');$b.Save((Join-Path (Get-Location) $o))
