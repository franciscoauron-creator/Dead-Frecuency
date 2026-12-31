# Dictado es-ES de Windows (libre, sin gramática del guion) sobre los WAV de una carpeta. Salida: nombre<TAB>confianza<TAB>texto
param([string]$Dir, [string]$Filtro = '*.wav')
Add-Type -AssemblyName System.Speech; [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding $false
$e = New-Object System.Speech.Recognition.SpeechRecognitionEngine((New-Object System.Globalization.CultureInfo('es-ES'))); $e.LoadGrammar((New-Object System.Speech.Recognition.DictationGrammar))
$tmp = Join-Path $env:TEMP ("dicta_" + $PID + ".wav")
foreach ($f in Get-ChildItem $Dir -Filter $Filtro | Sort-Object Name) {
  $b = [IO.File]::ReadAllBytes($f.FullName); $sr = [BitConverter]::ToInt32($b, 24); $s = New-Object byte[] ($sr); $n = $b.Length - 44 + 2 * $s.Length   # 0,5 s de silencio por lado (copia temporal)
  $h = New-Object byte[] 44; [Array]::Copy($b, $h, 44); [BitConverter]::GetBytes([int]($n + 36)).CopyTo($h, 4); [BitConverter]::GetBytes([int]$n).CopyTo($h, 40)
  $o = [IO.File]::Create($tmp); $o.Write($h, 0, 44); $o.Write($s, 0, $s.Length); $o.Write($b, 44, $b.Length - 44); $o.Write($s, 0, $s.Length); $o.Close()
  $e.SetInputToWaveFile($tmp); $t = @(); $c = @(); while ($true) { try { $r = $e.Recognize() } catch { break }; if (-not $r) { break }; $t += $r.Text; $c += $r.Confidence }
  "{0}`t{1:N2}`t{2}" -f $f.BaseName, (($c | Measure-Object -Average).Average), ($t -join ' '); $e.SetInputToNull()
}
$e.Dispose(); Remove-Item $tmp -ErrorAction SilentlyContinue
