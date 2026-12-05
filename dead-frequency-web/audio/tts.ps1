# Genera las voces en bruto (WAV) con las voces españolas de Windows (OneCore).
# Uso: powershell -File audio/tts.ps1   (desde la raíz del proyecto web)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$rawDir = Join-Path $PSScriptRoot 'raw'
New-Item -ItemType Directory -Force $rawDir | Out-Null

Add-Type -AssemblyName System.Runtime.WindowsRuntime
$asTaskGeneric = ([System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object {
    $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' })[0]
function Await($op, [Type]$type) {
  $task = $asTaskGeneric.MakeGenericMethod($type).Invoke($null, @($op))
  try { $task.Wait(-1) | Out-Null } catch { throw ("WinRT: " + $_.Exception.InnerException.InnerException.Message) }
  $task.Result
}
[Windows.Media.SpeechSynthesis.SpeechSynthesizer, Windows.Media.SpeechSynthesis, ContentType = WindowsRuntime] | Out-Null
[Windows.Storage.Streams.DataReader, Windows.Storage.Streams, ContentType = WindowsRuntime] | Out-Null
$synth = New-Object Windows.Media.SpeechSynthesis.SpeechSynthesizer
$voices = @{}
foreach ($v in [Windows.Media.SpeechSynthesis.SpeechSynthesizer]::AllVoices) {
  foreach ($n in 'Pablo', 'Helena', 'Laura') { if ($v.DisplayName -like "*$n*") { $voices[$n] = $v } }
}

# Personaje -> lista de pasadas (voz, velocidad, tono). El Coro son tres voces a la vez.
$cast = @{
  'locutor'   = 'Pablo|-12%|-20%'
  'loquendo'  = 'Pablo|-6%|-10%'
  'raul'      = 'Pablo|+0%|+0%'
  'fake'      = 'Pablo|+4%|-6%'
  'tape'      = 'Pablo|+8%|+10%'
  'coro'      = 'Helena|-18%|+10%;Laura|-14%|-5%;Pablo|-18%|+25%'
  'kilo'      = 'Helena|+5%|+45%'
  'w_locutor' = 'Pablo|-20%|-25%'
  'w_coro'    = 'Helena|-25%|+0%;Laura|-22%|-10%'
}
function Cast-Of($caller) {
  switch -Wildcard ($caller) {
    'loquendo' { 'loquendo' } 'locutor_*' { 'locutor' } 'boss1_intro' { 'locutor' } 'coro_*' { 'coro' } 'fantasma_*' { 'fake' }
    'cinta_*' { 'tape' } 'whisper_locutor' { 'w_locutor' } 'whisper_mascota' { 'kilo' } 'whisper_coro' { 'w_coro' }
    'interlude:SEÑAL*' { 'coro' } 'interlude:TRANSMISOR*' { 'locutor' } default { 'raul' }
  }
}
function Clean($t) {
  $t = $t -replace '\[[^\]]*\]', ' ' -replace '\([^\)]*\)', ' ' -replace '[«»]', ''
  $t = $t -replace '\s+', ' '
  $t.Trim()
}

$lines = Get-Content (Join-Path $PSScriptRoot 'lines.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$jobs = @()
foreach ($l in $lines) {
  $text = Clean $l.text
  if ($text.Length -lt 2 -or $text -notmatch '[A-Za-zÁÉÍÓÚáéíóúÑñ]') { continue }
  $castKey = Cast-Of $l.caller
  $i = 0
  foreach ($passStr in $cast[$castKey].Split(';')) {
    $pass = $passStr.Split('|')
    $out = Join-Path $rawDir ("{0}__{1}.wav" -f $l.id, $i)
    $jobs += [pscustomobject]@{ id = $l.id; cast = $castKey; pass = $i; voice = $pass[0]; rate = $pass[1]; pitch = $pass[2]; text = $text; out = $out }
    $i++
  }
}

foreach ($j in $jobs) {
  if (Test-Path $j.out) { continue }
  $synth.Voice = $voices[$j.voice]
  $esc = [System.Security.SecurityElement]::Escape($j.text)
  $ssml = "<speak version='1.0' xmlns='http://www.w3.org/2001/10/synthesis' xml:lang='es-ES'><prosody rate='$($j.rate)' pitch='$($j.pitch)'>$esc</prosody></speak>"
  $stream = Await ($synth.SynthesizeSsmlToStreamAsync($ssml)) ([Windows.Media.SpeechSynthesis.SpeechSynthesisStream])
  $reader = New-Object Windows.Storage.Streams.DataReader($stream.GetInputStreamAt(0))
  $size = [uint32]$stream.Size
  Await ($reader.LoadAsync($size)) ([uint32]) | Out-Null
  $bytes = New-Object byte[] $size
  $reader.ReadBytes($bytes)
  [IO.File]::WriteAllBytes($j.out, $bytes)
}
$jobs | Select-Object id, cast, pass, text | ConvertTo-Json | Set-Content (Join-Path $PSScriptRoot 'jobs.json') -Encoding UTF8
"{0} pasadas de voz en {1}" -f $jobs.Count, $rawDir
