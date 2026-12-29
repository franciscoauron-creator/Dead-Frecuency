# Pasa el reconocedor es-ES de Windows (gramática de los 10 números) por todas las tomas y dice las mejores de cada número.
param([string]$Dir)
Add-Type -AssemblyName System.Speech
$ci = New-Object System.Globalization.CultureInfo('es-ES'); $words = 'cero','uno','dos','tres','cuatro','cinco','seis','siete','ocho','nueve'
$eng = New-Object System.Speech.Recognition.SpeechRecognitionEngine($ci); $ch = New-Object System.Speech.Recognition.Choices; foreach ($w in $words) { $ch.Add($w) }
$gb = New-Object System.Speech.Recognition.GrammarBuilder; $gb.Culture = $ci; $gb.Append($ch); $eng.LoadGrammar((New-Object System.Speech.Recognition.Grammar($gb)))
$eng.UpdateRecognizerSetting('CFGConfidenceRejectionThreshold', 0)
foreach ($i in 0..9) {
  $n = 0; $res = foreach ($f in Get-ChildItem $Dir -Filter "${i}_*.wav") { $n++; $eng.SetInputToWaveFile($f.FullName); $r = $eng.Recognize(); if ($r -and $r.Text -eq $words[$i]) { [pscustomobject]@{ f = $f.Name; c = $r.Confidence } } }
  $m = @($res | Sort-Object c -Descending | Select-Object -First 3)
  "$i $($words[$i]): $(@($res).Count)/$n  " + (($m | ForEach-Object { "{0} {1:N2}" -f $_.f, $_.c }) -join ' | ')
}
$eng.Dispose()
