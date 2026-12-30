# probador.ps1 — el probador juega y explora solo (Assets/Scripts/Game/Probador.cs). Sin sonido y sin tocar la partida.
#   probador.ps1 -Plan mapa,sotano,sotano_vivo,noche3,noche6,noche7,noche8,noche9 [-Rapido 3] [-Paralelo 3] [-Vueltas 1]
# Resultados en Pruebas_probador\<plan>: estado.txt, hallazgos.txt, brillo.txt y fotos.
param([string[]]$Plan = @('mapa','sotano','sotano_vivo','noche3','noche6','noche7','noche8','noche9'), [double]$Rapido = 3, [int]$Paralelo = 3, [int]$Vueltas = 1, [int]$Ancho = 0,
      [string]$Exe = 'D:\Juego de cloud\dead-frequency-unity\Build\WindowsRapido\DeadFrequencyUnity.exe', [string]$Root = 'D:\Juego de cloud\dead-frequency-unity\Pruebas_probador')
. (Join-Path $PSScriptRoot 'ventanas.ps1'); $rep = Get-Reparto $Paralelo; if (-not $Ancho) { $Ancho = $rep.ancho }
$cola = New-Object System.Collections.Queue
for ($v = 1; $v -le $Vueltas; $v++) { foreach ($p in $Plan) { $cola.Enqueue(@{ p = $p; n = $(if ($Vueltas -gt 1) { "${p}_$v" } else { $p }) }) } }
$vivas = @()
function Resultado($e) {
  $r = @(Get-Content "$($e.d)\estado.txt" -Encoding UTF8 -ErrorAction SilentlyContinue)
  Write-Host "== $($e.n): PASS=$(@($r | Select-String '^PASS').Count) FAIL=$(@($r | Select-String '^FAIL').Count) ($([int]((Get-Date)-$e.t).TotalSeconds) s)"
  if (-not $r) { Write-Host '   sin resultado: mira player.log' }
  $r | Where-Object { $_ -notmatch '^(PASS|modo=|pruebas:)' } | Select-Object -First 25 | ForEach-Object { Write-Host "   $_" }
}
try {
  while ($cola.Count -gt 0 -or $vivas.Count -gt 0) {
    while ($cola.Count -gt 0 -and $vivas.Count -lt $Paralelo) {
      $x = $cola.Dequeue(); $d = Join-Path $Root $x.n
      New-Item -ItemType Directory -Force $d | Out-Null
      Remove-Item "$d\estado.txt","$d\hallazgos.txt","$d\orden.txt","$d\respuesta.txt" -ErrorAction SilentlyContinue
      $a = @('-screen-fullscreen','0','-screen-width',"$Ancho",'-screen-height',"$([int]($Ancho * 9 / 16))",'-dfmute','-dfprobador',"`"$d`"",'-dfplan',$x.p,'-dfrapido',"$Rapido",'-logFile',"`"$d\player.log`"")
      $p = Start-Process -FilePath $Exe -ArgumentList $a -PassThru; $null = $p.Handle
      $vivas += @{ n = $x.n; d = $d; p = $p; t = Get-Date; h = (Get-HuecoLibre $vivas) }; Start-Sleep -Milliseconds 1200
    }
    $siguen = @()
    foreach ($e in $vivas) {
      if (-not $e.p.HasExited -and ((Get-Date) - $e.t).TotalSeconds -gt 480) { $e.p.Kill(); Write-Host "$($e.n): TIEMPO AGOTADO" }
      if ($e.p.HasExited) { Resultado $e } else { Set-Hueco $rep $e; $siguen += $e }
    }
    $vivas = $siguen; Start-Sleep -Milliseconds 400
  }
} finally { foreach ($e in $vivas) { if (-not $e.p.HasExited) { $e.p.Kill() } } }
exit 0
