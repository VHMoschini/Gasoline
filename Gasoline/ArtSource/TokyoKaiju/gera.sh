B=/d/PC/Blender/blender.exe
timeout 60 $B -b --factory-startup --python-exit-code 1 --python kaiju.py -- "$(cygpath -m $PWD)" 2>&1 | grep -E "KAIJU|Error|line" 
timeout 115 $B -b Kaiju.blend --python-exit-code 1 --python previa_kaiju.py 2>&1 | grep -E "Error|line"
cp Kaiju.fbx KJ_KaijuSkin.png ../../Assets/Art/TokyoKaiju/
powershell -NoProfile -Command "Add-Type -A System.Drawing;\$b=New-Object Drawing.Bitmap 1600,1600;\$g=[Drawing.Graphics]::FromImage(\$b);\$i=0;foreach(\$n in 'frente','rosto','lado','costas'){\$m=[Drawing.Image]::FromFile((Resolve-Path \"previa/novo_\$n.png\"));\$g.DrawImage(\$m,(\$i%2)*800,[math]::Floor(\$i/2)*800,800,800);\$m.Dispose();\$i++};\$b.Save(\"\$pwd/previa/novo_folha.png\")"
