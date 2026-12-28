# folha com todas as miniaturas da garagem
Add-Type -A System.Drawing
$f=Get-ChildItem "$PSScriptRoot/../../Assets/Textures/UI/Pecas/*.png";$b=New-Object Drawing.Bitmap 2048,([int][math]::Ceiling($f.Count/8)*172);$g=[Drawing.Graphics]::FromImage($b);$g.Clear([Drawing.Color]::FromArgb(150,146,120));$i=0
$n=New-Object Drawing.Font 'Arial',9
foreach($x in $f){$m=[Drawing.Image]::FromFile($x.FullName);$X0=($i%8)*256;$Y0=[int][math]::Floor($i/8)*172;$g.DrawImage($m,$X0,$Y0,[int](152*$m.Width/$m.Height),152);$g.DrawString($x.BaseName,$n,[Drawing.Brushes]::Black,$X0,$Y0+154);$m.Dispose();$i++}
$b.Save("$PSScriptRoot/previa/icones.png")
