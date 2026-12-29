# De las 3 tomas de cada frase se queda con la que mejor entiende el dictado es-ES de Windows (palabras acertadas) y borra las otras.
param([string]$Dir, [string]$Solo = "")
Add-Type -AssemblyName System.Speech
$eng = New-Object System.Speech.Recognition.SpeechRecognitionEngine((New-Object System.Globalization.CultureInfo('es-ES')))
$eng.LoadGrammar((New-Object System.Speech.Recognition.DictationGrammar))
function Get-Words($s) { @([regex]::Matches($s.ToLower(), '\p{L}+') | ForEach-Object { $_.Value }) }
Get-Content (Join-Path $PSScriptRoot 'historia.tsv') -Encoding UTF8 | Where-Object { $_ -notlike "#*" -and $_.StartsWith($Solo) } | ForEach-Object {
  $n, $t, $o = $_ -split "`t"; $want = Get-Words $t; $best = -1; $file = $null
  foreach ($k in 0..2) {
    $f = Join-Path $Dir "${n}_t$k.wav"; if (-not (Test-Path $f)) { continue }
    $eng.SetInputToWaveFile($f); $got = @(); while ($true) { try { $r = $eng.Recognize() } catch { break }; if (-not $r) { break }; $got += Get-Words $r.Text }   # al acabar el archivo, Recognize da error
    $s = @($want | Where-Object { $got -contains $_ }).Count / $want.Count
    if ($s -gt $best) { $best = $s; $file = $f }
  }
  $eng.SetInputToNull()
  if ($file) { Copy-Item $file (Join-Path $Dir "$n.wav") -Force; "{0:N2} {1}" -f $best, $n }
}
$eng.Dispose()
