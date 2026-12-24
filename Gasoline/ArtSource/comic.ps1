# Balões de quadrinho e estrelas dos efeitos de batida (Assets/Textures/FX). Rodar da pasta do projeto.
Add-Type -AssemblyName System.Drawing
$out = Join-Path (Get-Location) 'Assets/Textures/FX'
$fonts = New-Object Drawing.Text.PrivateFontCollection
$fonts.AddFontFile((Join-Path (Get-Location) 'Assets/UI/coolvetica condensed rg.otf'))
function New-Canvas($w, $h) {
  $script:bmp = New-Object Drawing.Bitmap $w, $h, ([Drawing.Imaging.PixelFormat]::Format32bppArgb)
  $script:g = [Drawing.Graphics]::FromImage($bmp)
  $g.SmoothingMode = 'AntiAlias'; $g.Clear([Drawing.Color]::Transparent)
}
function Get-Star($cx, $cy, $n, $r1, $r2, $rot, $sx, $jit) {
  $rnd = New-Object Random 7
  $pts = for ($i = 0; $i -lt $n * 2; $i++) {
    $a = $rot + [math]::PI * $i / $n
    $r = if ($i % 2) { $r2 } else { $r1 * (1 - $jit * $rnd.NextDouble()) }
    New-Object Drawing.PointF ($cx + [math]::Cos($a) * $r * $sx), ($cy + [math]::Sin($a) * $r)
  }
  ,[Drawing.PointF[]]$pts
}
function Col($h) { [Drawing.ColorTranslator]::FromHtml($h) }
function Paint-Star($pts, $fill, $line, $lw) {
  $pen = New-Object Drawing.Pen (Col $line), $lw; $pen.LineJoin = 'Round'
  $g.DrawPolygon($pen, $pts); $g.FillPolygon((New-Object Drawing.SolidBrush (Col $fill)), $pts)
}
# 2x2: 0 CABUM, 1 POU, 2 CRÁS, 3 TUM
New-Canvas 1024 1024
$cells = @(@("CABUM!", '#FF3B2F', '#FFD21F'), @("POU!", '#22D3FF', '#FFFFFF'), @(("CR" + [char]0xC1 + "S!"), '#FF2E88', '#FFE94A'), @("TUM!", '#FF9A1F', '#FFFFFF'))
for ($i = 0; $i -lt 4; $i++) {
  $cx = 256 + 512 * ($i % 2); $cy = 256 + 512 * [math]::Floor($i / 2)
  $c = $cells[$i]
  Paint-Star (Get-Star $cx $cy 13 218 142 0.2 1.08 0.22) $c[1] '#140A22' 22
  Paint-Star (Get-Star $cx $cy 13 176 118 0.2 1.1 0.22) $c[2] $c[2] 1
  $path = New-Object Drawing.Drawing2D.GraphicsPath
  $fmt = New-Object Drawing.StringFormat; $fmt.Alignment = 'Center'; $fmt.LineAlignment = 'Center'
  $size = if ($c[0].Length -gt 5) { 158 } else { 196 }
  $path.AddString($c[0], $fonts.Families[0], 0, $size, (New-Object Drawing.PointF 0, 0), $fmt)
  $b = $path.GetBounds(); $m = New-Object Drawing.Drawing2D.Matrix
  $m.Translate($cx, $cy); $m.Rotate(-9); $m.Translate(-($b.X + $b.Width / 2), -($b.Y + $b.Height / 2)); $path.Transform($m)
  $pen = New-Object Drawing.Pen (Col '#140A22'), 34; $pen.LineJoin = 'Round'
  $g.DrawPath($pen, $path); $g.FillPath((New-Object Drawing.SolidBrush (Col $c[1])), $path)
}
$bmp.Save("$out/FX_ComicWords.png"); $g.Dispose(); $bmp.Dispose()
New-Canvas 128 128
Paint-Star (Get-Star 64 67 5 48 22 (-[math]::PI / 2) 1 0) '#FFD93B' '#5A2A00' 9
$bmp.Save("$out/FX_Star.png"); $g.Dispose(); $bmp.Dispose()
New-Canvas 256 256
Paint-Star (Get-Star 128 128 12 118 62 0.1 1 0.3) '#FF8A1F' '#FF8A1F' 2
Paint-Star (Get-Star 128 128 12 92 48 0.1 1 0.3) '#FFE14A' '#FFE14A' 2
Paint-Star (Get-Star 128 128 12 58 32 0.1 1 0.3) '#FFFFFF' '#FFFFFF' 2
$bmp.Save("$out/FX_Burst.png"); $g.Dispose(); $bmp.Dispose()
