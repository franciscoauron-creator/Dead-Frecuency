# Junta varias fotos en una hoja: hoja_fotos.ps1 -Salida x.jpg -Fotos a.jpg,b.jpg [-Col 2] [-Ancho 960]
param([string]$Salida,[string]$Fotos,[int]$Col=2,[int]$Ancho=960)
Add-Type -AssemblyName System.Drawing
$l=$Fotos.Split(','); $h=[int]($Ancho*9/16); $f=[Math]::Ceiling($l.Count/$Col)
$b=New-Object Drawing.Bitmap ($Ancho*$Col),($h*$f); $g=[Drawing.Graphics]::FromImage($b); $g.InterpolationMode='HighQualityBicubic'
for($i=0;$i -lt $l.Count;$i++){ $m=[Drawing.Image]::FromFile($l[$i]); $g.DrawImage($m,($i%$Col)*$Ancho,[Math]::Floor($i/$Col)*$h,$Ancho,$h); $m.Dispose() }
$b.Save($Salida,[Drawing.Imaging.ImageFormat]::Jpeg); $g.Dispose(); $b.Dispose()
