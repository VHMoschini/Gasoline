# junta as previas em folhas: folha.ps1 <sufixo> <colunas> <larg> <alt>
param([string]$v,[int]$c,[int]$w,[int]$h)
Add-Type -A System.Drawing
$n='tijolo','trovao','serra','brutal','cacamba','fumaca','marmita','cunha','turbina'
$b=New-Object Drawing.Bitmap ($c*$w),([int][math]::Ceiling($n.Count/$c)*$h);$g=[Drawing.Graphics]::FromImage($b);$i=0
foreach($x in $n){$p="$PSScriptRoot/previa/${x}_$v.png";if(Test-Path $p){$m=[Drawing.Image]::FromFile($p);$g.DrawImage($m,($i%$c)*$w,[int][math]::Floor($i/$c)*$h,$w,$h);$m.Dispose()};$i++}
$b.Save("$PSScriptRoot/previa/todos_$v.png")
