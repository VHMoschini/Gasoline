# apaga o losango na previa do Neon Touge (original em original/neontouge_com_losango.png)
Add-Type -A System.Drawing
$b=New-Object Drawing.Bitmap "$PSScriptRoot\original\neontouge_com_losango.png"
$y0=612;$y1=662
for($x=1630;$x -le 1681;$x++){$a=$b.GetPixel($x,$y0);$c=$b.GetPixel($x,$y1)
 for($y=$y0+1;$y -lt $y1;$y++){$t=($y-$y0)/($y1-$y0);$b.SetPixel($x,$y,[Drawing.Color]::FromArgb($a.A,[int]($a.R+($c.R-$a.R)*$t),[int]($a.G+($c.G-$a.G)*$t),[int]($a.B+($c.B-$a.B)*$t)))}}
$b.Save("$PSScriptRoot\..\..\Assets\Textures\StagePreviews\neontouge.png",[Drawing.Imaging.ImageFormat]::Png)
