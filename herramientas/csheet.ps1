param([string]$Dir, [string]$Out, [int]$Every = 40)
Add-Type -AssemblyName System.Drawing
$files = Get-ChildItem $Dir -Filter *.jpg | Sort-Object Name
$pick = @(); for ($i = 0; $i -lt $files.Count; $i += $Every) { $pick += $files[$i] }
$W = 427; $H = 240; $cols = 4; $rows = [math]::Ceiling($pick.Count / $cols)
$sheet = New-Object Drawing.Bitmap ($W * $cols), ($H * $rows)
$g = [Drawing.Graphics]::FromImage($sheet)
$font = New-Object Drawing.Font 'Consolas', 12, ([Drawing.FontStyle]::Bold)
$k = 0
foreach ($f in $pick) {
  $im = [Drawing.Image]::FromFile($f.FullName)
  $x = ($k % $cols) * $W; $y = [math]::Floor($k / $cols) * $H
  $g.DrawImage($im, $x, $y, $W, $H); $im.Dispose()
  $g.DrawString($f.BaseName, $font, [Drawing.Brushes]::Yellow, $x + 4, $y + 4)
  $k++
}
$sheet.Save($Out, [Drawing.Imaging.ImageFormat]::Jpeg)
"$($pick.Count) fotogramas -> $Out"
