# Placas grabadas de los aparatos de la sala de control del Estudio A (noche 8). Texto claro sobre plástico oscuro gastado.
Add-Type -AssemblyName System.Drawing
$dir = Join-Path (Split-Path $PSScriptRoot) 'dead-frequency-unity\Assets\Textures\ControlA'
$mi = [string][char]0xD3
$t = @{ foco='FOCO'; micro="MICR$($mi)FONO"; telon="TEL$($mi)N"; aplausos='APLAUSOS'; coro='SALA DEL CORO'; sobrecarga='SOBRECARGA'; kilos='KILOS 2.1'; control='CONTROL  ESTUDIO A'; aire='EN EL AIRE' }
$rnd = New-Object Random 83
foreach ($k in $t.Keys) {
  $w = 512; $h = 96; $b = New-Object Drawing.Bitmap $w,$h; $g = [Drawing.Graphics]::FromImage($b); $g.SmoothingMode='AntiAlias'; $g.TextRenderingHint='AntiAlias'
  $rojo = $k -eq 'sobrecarga'
  $g.Clear($(if ($rojo) {[Drawing.Color]::FromArgb(112,24,18)} else {[Drawing.Color]::FromArgb(24,23,21)}))
  $claro = New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(205,198,176))
  $tam = 50; do { $f = New-Object Drawing.Font 'Arial Narrow',$tam,([Drawing.FontStyle]::Bold),([Drawing.GraphicsUnit]::Pixel); $m = $g.MeasureString($t[$k],$f); $tam -= 2 } while ($m.Width -gt 440)
  $g.DrawString($t[$k],$f,$claro,($w-$m.Width)/2,($h-$m.Height)/2+2)
  $p = New-Object Drawing.Pen ([Drawing.Color]::FromArgb(150,142,120)),3; $g.DrawRectangle($p,8,8,$w-17,$h-17)
  for ($i=0;$i -lt 90;$i++) { $q = New-Object Drawing.Pen ([Drawing.Color]::FromArgb($rnd.Next(20,90),40,34,26)),($rnd.Next(1,3)); $x=$rnd.Next($w); $y=$rnd.Next($h); $g.DrawLine($q,$x,$y,$x+$rnd.Next(-40,40),$y+$rnd.Next(-8,8)) }
  $b.Save("$dir\ca_$k.png"); $g.Dispose(); $b.Dispose()
}
