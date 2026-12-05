# Comprueba si los WAV de los dígitos se entienden: reconocedor es-ES de Windows con gramática cerrada (los 10 dígitos).
param([string]$Dir, [string]$Ext = 'wav')
Add-Type -AssemblyName System.Speech
$ci = New-Object System.Globalization.CultureInfo('es-ES')
$words = 'cero','uno','dos','tres','cuatro','cinco','seis','siete','ocho','nueve'
$ok = 0
for ($i = 0; $i -lt 10; $i++) {
  $f = Join-Path $Dir ("code_$i.$Ext")
  if (-not (Test-Path $f)) { "code_$i : falta"; continue }
  $eng = New-Object System.Speech.Recognition.SpeechRecognitionEngine($ci)
  $ch = New-Object System.Speech.Recognition.Choices
  foreach ($w in $words) { $ch.Add($w) }
  $gb = New-Object System.Speech.Recognition.GrammarBuilder; $gb.Culture = $ci; $gb.Append($ch)
  $eng.LoadGrammar((New-Object System.Speech.Recognition.Grammar($gb)))
  try { $eng.UpdateRecognizerSetting("CFGConfidenceRejectionThreshold", 0) } catch {}
  $eng.SetInputToWaveFile($f)
  $r = $eng.Recognize()
  $got = if ($r) { "{0} ({1:N2})" -f $r.Text, $r.Confidence } else { '(nada)' }
  if ($r -and $r.Text -eq $words[$i]) { $ok++ }
  "code_$i ($($words[$i])) -> $got"
  $eng.Dispose()
}
"ACIERTOS: $ok/10"
